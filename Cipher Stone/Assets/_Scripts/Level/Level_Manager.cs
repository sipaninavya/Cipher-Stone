using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Everything the "Level Complete" screen needs, calculated once when the player reaches the exit.
/// Stars: 1 = level completed, +1 = all gems and coins collected, +1 = finished within par moves.
/// </summary>
public struct LevelResult
{
    public int LevelIndex;
    public int Moves;
    public int ParMoves;
    public int Gems, TotalGems;
    public int Coins, TotalCoins;
    public bool CollectedAll;   // earns the 2nd star
    public bool UnderPar;       // earns the 3rd star
    public int Stars;           // 1 to 3
    public bool HasNextLevel;
}

/// <summary>
/// Lives in the Game scene. Loads one level prefab at a time, hands the level's data to the player and
/// camera, restarts the level when the player dies, and moves to the next level when the exit is reached.
///
/// Replaces Level_Restarter (delete that one from the scene).
/// </summary>
public class Level_Manager : MonoBehaviour
{
    // ------------------------------------------------------------------ Menu -> Game hand-off

    /// <summary>The level select screen sets this, then loads the Game scene. -1 = not set.</summary>
    public static int RequestedLevel = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => RequestedLevel = -1;

    // ------------------------------------------------------------------ Saved progress

    private const string UnlockedKey = "CipherStone_UnlockedLevel";

    /// <summary>Highest level index the player may play (0 = only the first level is open).</summary>
    public static int UnlockedLevel
    {
        get => PlayerPrefs.GetInt(UnlockedKey, 0);
        set { PlayerPrefs.SetInt(UnlockedKey, value); PlayerPrefs.Save(); }
    }

    private const string StarsKeyPrefix = "CipherStone_Stars_";

    /// <summary>Best star count (0-3) ever earned on a level. 0 = not completed yet. Use it on the level select screen.</summary>
    public static int GetBestStars(int levelIndex) => PlayerPrefs.GetInt(StarsKeyPrefix + levelIndex, 0);

    private static void SaveBestStars(int levelIndex, int stars)
    {
        if (stars <= GetBestStars(levelIndex)) return; // only ever improve
        PlayerPrefs.SetInt(StarsKeyPrefix + levelIndex, stars);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ Inspector

    [SerializeField] private Level_Database database;
    [SerializeField] private Player_Controller player;
    [Tooltip("Auto-found (Camera.main) if left empty.")]
    [SerializeField] private Camera mainCamera;

    [Header("Testing")]
    [Tooltip("Level loaded when you press Play directly in the Game scene (menu not used). 0 = first level.")]
    [SerializeField, Min(0)] private int firstLevelIndex = 0;

    [Header("Flow")]
    [Tooltip("Seconds between dying and the level restarting.")]
    [SerializeField, Min(0f)] private float restartDelay = 0.8f;

    [Tooltip("Go straight to the next level after finishing one. KEEP THIS OFF when you use the Level Complete screen: " +
             "its Next button moves on instead.")]
    [SerializeField] private bool autoAdvance = false;

    [SerializeField, Min(0f)] private float completeDelay = 0.5f;

    [Header("Performance")]
    [Tooltip("Frame rate for the phone. Many Android builds default to 30, which looks choppy.")]
    [SerializeField, Min(30)] private int targetFrameRate = 60;

    [Header("Camera Fit")]
    [Tooltip("Empty space (in tiles) kept around the level so it doesn't touch the screen edges. " +
             "Raise it if your Restart button or HUD overlaps the level.")]
    [SerializeField, Min(0f)] private float fitPadding = 0.5f;

    [Tooltip("Smallest camera size allowed. Stops tiny levels from being zoomed in so far that tiles look huge. " +
             "Lower number = more zoom allowed.")]
    [SerializeField, Min(0.5f)] private float minCameraSize = 3.5f;

    [Tooltip("Fraction of the screen height kept free at the TOP for your HUD (restart, pause, key count). " +
             "0.1 = top 10% of the screen. The level is fitted into the remaining area below it.")]
    [SerializeField, Range(0f, 0.4f)] private float topReserve = 0.12f;

    // ------------------------------------------------------------------ Public API

    public event Action<int> LevelLoaded;      // level index
    public event Action<LevelResult> LevelCompleted;   // moves, collectibles and stars for the finished level
    public event Action<int> MovesChanged;             // new move count (also fires with 0 when a level loads)
    public event Action GameFinished;                  // the last level was completed

    public int CurrentIndex { get; private set; } = -1;
    public Level CurrentLevel { get; private set; }
    public Level_Database Database => database;

    /// <summary>Steps the player has taken since this attempt of the level began.</summary>
    public int Moves { get; private set; }

    public void RestartLevel() => LoadLevel(CurrentIndex);

    public void NextLevel()
    {
        int next = CurrentIndex + 1;
        if (database == null || next >= database.LevelCount)
        {
            GameFinished?.Invoke();
            return;
        }
        LoadLevel(next);
    }

    public void LoadLevel(int index)
    {
        if (database == null || player == null)
        {
            Debug.LogError("Level_Manager: assign the Level Database and the Player in the Inspector.", this);
            return;
        }

        Level prefab = database.GetLevel(index);
        if (prefab == null)
        {
            Debug.LogError($"Level_Manager: there is no level at index {index}.", this);
            return;
        }

        loadVersion++;       // cancels any pending restart / advance coroutine
        completing = false;

        UnloadCurrent();

        CurrentLevel = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        CurrentLevel.name = prefab.name;

        if (!CurrentLevel.Validate())
        {
            Destroy(CurrentLevel.gameObject);
            CurrentLevel = null;
            return;
        }

        CurrentIndex = index;
        ApplyLevel(CurrentLevel);
        LevelLoaded?.Invoke(index);
    }

    // ------------------------------------------------------------------ Internals

    private int loadVersion;
    private bool completing;

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;              // otherwise targetFrameRate is ignored
        Application.targetFrameRate = targetFrameRate;

        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (player == null) return;
        player.Died += OnPlayerDied;
        player.StepFinished += OnPlayerStepFinished;
    }

    private void OnDisable()
    {
        if (player == null) return;
        player.Died -= OnPlayerDied;
        player.StepFinished -= OnPlayerStepFinished;
    }

    private void Start()
    {
        int start = RequestedLevel >= 0 ? RequestedLevel : firstLevelIndex;
        RequestedLevel = -1;
        LoadLevel(start);
    }

    /// <summary>
    /// Everything the Game scene takes from a freshly loaded level happens here.
    /// To pass a new thing from the level to the scene later, add one line to this method.
    /// </summary>
    private void ApplyLevel(Level level)
    {
        level.Bind(player);

        player.SetLevel(level.Grid, level.FloorTilemap, level.BlockingTilemaps);
        player.TeleportToCell(level.SpawnCell);
        player.Revive();

        FitCamera(level);

        Moves = 0;
        MovesChanged?.Invoke(Moves);
    }

    /// <summary>
    /// Zooms and centers the camera so the whole level fits the screen.
    /// Small level = camera zooms in (tiles and player look bigger). Big level = zooms out.
    /// The level itself is never changed, so the distance the player walks stays exactly as designed.
    /// </summary>
    private void FitCamera(Level level)
    {
        if (mainCamera == null) return;

        if (level.AutoFitCamera && level.TryGetWorldBounds(out Bounds b))
        {
            float halfWidth = b.extents.x + fitPadding;
            float halfHeight = b.extents.y + fitPadding;

            // Only (1 - topReserve) of the screen height is available to the level; the top strip belongs to the HUD.
            float usable = 1f - Mathf.Clamp(topReserve, 0f, 0.4f);

            // Orthographic size is half the visible HEIGHT. Height must fit into the usable part of it,
            // and wide levels on narrow screens need the width converted through the aspect ratio.
            float sizeForHeight = halfHeight / usable;
            float sizeForWidth = halfWidth / mainCamera.aspect;
            float size = Mathf.Max(Mathf.Max(sizeForHeight, sizeForWidth), minCameraSize);
            mainCamera.orthographicSize = size;

            // Raise the camera by topReserve * size so the level sits centered in the area BELOW the HUD strip.
            float y = b.center.y + (1f - usable) * size;
            mainCamera.transform.position = new Vector3(b.center.x, y, mainCamera.transform.position.z);
            return;
        }

        // Manual mode (Auto Fit Camera unticked on the Level).
        if (level.CameraAnchor != null)
        {
            Vector3 p = level.CameraAnchor.position;
            mainCamera.transform.position = new Vector3(p.x, p.y, mainCamera.transform.position.z);
        }
        if (level.CameraSize > 0f) mainCamera.orthographicSize = level.CameraSize;
    }

    private int lastScreenWidth, lastScreenHeight;

    private void Update()
    {
        // Re-fit if the screen shape changes (editor Game view resized, device rotated).
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            if (CurrentLevel != null) FitCamera(CurrentLevel);
        }
    }

    private void UnloadCurrent()
    {
        if (CurrentLevel == null) return;

        // Destroy() only takes effect at the end of the frame, so switch the old level off first:
        // nothing inside it can be found, triggered or updated while the new level is being created.
        CurrentLevel.gameObject.SetActive(false);
        Destroy(CurrentLevel.gameObject);
        CurrentLevel = null;
    }

    private void OnPlayerStepFinished(Vector3Int cell)
    {
        // A "move" = one tile stepped (a swipe or each tile of a hold). Bumping a wall or unlocking a door is free.
        Moves++;
        MovesChanged?.Invoke(Moves);

        if (completing || CurrentLevel == null || !CurrentLevel.HasExit || player.IsDead) return;
        if (cell == CurrentLevel.ExitCell) CompleteLevel();
    }

    private void CompleteLevel()
    {
        completing = true;
        player.SetInputEnabled(false);

        LevelResult result = BuildResult();

        int highestIndex = Mathf.Max(0, database.LevelCount - 1);
        int unlock = Mathf.Min(CurrentIndex + 1, highestIndex);
        if (unlock > UnlockedLevel) UnlockedLevel = unlock;

        SaveBestStars(CurrentIndex, result.Stars);

        LevelCompleted?.Invoke(result);

        if (autoAdvance) StartCoroutine(AdvanceAfterDelay());
    }

    /// <summary>Works out the stars: 1 for finishing, +1 for everything collected, +1 for finishing within par.</summary>
    private LevelResult BuildResult()
    {
        LevelResult r = new LevelResult
        {
            LevelIndex = CurrentIndex,
            Moves = Moves,
            ParMoves = CurrentLevel.ParMoves,
            Gems = player.GemCount,
            TotalGems = CurrentLevel.TotalGems,
            Coins = player.CoinCount,
            TotalCoins = CurrentLevel.TotalCoins,
            HasNextLevel = CurrentIndex + 1 < database.LevelCount
        };

        // A level with nothing to collect counts as "collected everything".
        r.CollectedAll = r.Gems >= r.TotalGems && r.Coins >= r.TotalCoins;

        // Par 0 means no par was set on the Level, so the moves star can't be earned.
        r.UnderPar = r.ParMoves > 0 && r.Moves <= r.ParMoves;

        r.Stars = 1 + (r.CollectedAll ? 1 : 0) + (r.UnderPar ? 1 : 0);
        return r;
    }

    private IEnumerator AdvanceAfterDelay()
    {
        int version = loadVersion;
        yield return new WaitForSecondsRealtime(completeDelay);
        if (version == loadVersion) NextLevel();
    }

    private void OnPlayerDied()
    {
        StartCoroutine(RestartAfterDelay());
    }

    private IEnumerator RestartAfterDelay()
    {
        int version = loadVersion;
        yield return new WaitForSecondsRealtime(restartDelay);
        if (version == loadVersion) RestartLevel();
    }
}
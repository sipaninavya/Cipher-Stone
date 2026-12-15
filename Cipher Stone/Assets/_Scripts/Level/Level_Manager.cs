using System;
using System.Collections;
using UnityEngine;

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

    [Tooltip("Go straight to the next level after finishing one. Untick when you add a 'Level Complete' screen.")]
    [SerializeField] private bool autoAdvance = true;

    [SerializeField, Min(0f)] private float completeDelay = 0.5f;

    // ------------------------------------------------------------------ Public API

    public event Action<int> LevelLoaded;      // level index
    public event Action<int> LevelCompleted;   // level index
    public event Action GameFinished;          // the last level was completed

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

        if (mainCamera != null)
        {
            if (level.CameraAnchor != null)
            {
                Vector3 p = level.CameraAnchor.position;
                mainCamera.transform.position = new Vector3(p.x, p.y, mainCamera.transform.position.z);
            }
            if (level.CameraSize > 0f) mainCamera.orthographicSize = level.CameraSize;
        }

        Moves = 0;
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
        Moves++;

        if (completing || CurrentLevel == null || !CurrentLevel.HasExit || player.IsDead) return;
        if (cell == CurrentLevel.ExitCell) CompleteLevel();
    }

    private void CompleteLevel()
    {
        completing = true;
        player.SetInputEnabled(false);

        int highestIndex = Mathf.Max(0, database.LevelCount - 1);
        int unlock = Mathf.Min(CurrentIndex + 1, highestIndex);
        if (unlock > UnlockedLevel) UnlockedLevel = unlock;

        LevelCompleted?.Invoke(CurrentIndex);

        if (autoAdvance) StartCoroutine(AdvanceAfterDelay());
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
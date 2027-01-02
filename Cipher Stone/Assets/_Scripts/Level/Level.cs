using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Put this on the ROOT object of EVERY level prefab.
///
/// It is the level's "contract" with the rest of the game: everything the Game scene
/// needs to know about this level (grid, walls, where the player starts, where the exit is...)
/// lives here. Level_Manager reads it right after loading the level.
///
/// Need to share something new from a level in the future (a timer, a music track, a
/// background colour...)? Add a field + property here, and one line in Level_Manager.ApplyLevel().
/// </summary>
public class Level : MonoBehaviour
{
    [Header("Grid (needed by the player)")]
    [SerializeField] private Grid grid;
    [Tooltip("Optional. If set, the player can only walk on cells that have a tile here.")]
    [SerializeField] private Tilemap floorTilemap;
    [Tooltip("Walls, rocks... any tile here blocks the player.")]
    [SerializeField] private Tilemap[] blockingTilemaps;

    [Header("Points")]
    [Tooltip("Empty object placed on the tile where the player starts.")]
    [SerializeField] private Transform playerSpawn;
    [Tooltip("Empty object placed on the exit tile. The level completes when the player stops on it.")]
    [SerializeField] private Transform exitPoint;

    [Header("Camera")]
    [Tooltip("Zooms and centers the camera so the whole level fits the screen, whatever its size. " +
             "When ticked, Camera Anchor and Camera Size below are ignored.")]
    [SerializeField] private bool autoFitCamera = true;
    [Tooltip("Manual mode only: the camera is moved to this object's X/Y when the level loads.")]
    [SerializeField] private Transform cameraAnchor;
    [Tooltip("Manual mode only: orthographic size for this level. 0 = leave the camera as it is.")]
    [SerializeField, Min(0f)] private float cameraSize = 0f;

    [Header("Scoring")]
    [Tooltip("Target number of moves for a perfect score. 0 = none.")]
    [SerializeField, Min(0)] private int parMoves = 0;

    public Grid Grid => grid;
    public Tilemap FloorTilemap => floorTilemap;
    public Tilemap[] BlockingTilemaps => blockingTilemaps;

    public Vector3Int SpawnCell => grid.WorldToCell(playerSpawn.position);
    public bool HasExit => exitPoint != null && grid != null;
    public Vector3Int ExitCell => grid.WorldToCell(exitPoint.position);

    public bool AutoFitCamera => autoFitCamera;
    public Transform CameraAnchor => cameraAnchor;
    public float CameraSize => cameraSize;
    public int ParMoves => parMoves;

    /// <summary>
    /// World-space rectangle covered by this level's tiles (floor + walls together).
    /// Used to zoom and center the camera. Returns false if the tilemaps are empty.
    /// </summary>
    public bool TryGetWorldBounds(out Bounds bounds)
    {
        Bounds total = default;
        bool has = false;

        AddTilemapBounds(floorTilemap, ref total, ref has);
        if (blockingTilemaps != null)
        {
            foreach (Tilemap tm in blockingTilemaps)
                AddTilemapBounds(tm, ref total, ref has);
        }

        bounds = total;
        return has;
    }

    private static void AddTilemapBounds(Tilemap tm, ref Bounds total, ref bool has)
    {
        if (tm == null) return;

        tm.CompressBounds(); // shrink to the tiles that really exist (erased tiles can leave empty margins)
        BoundsInt cells = tm.cellBounds;
        if (cells.size.x <= 0 || cells.size.y <= 0) return;

        Vector3 min = tm.CellToWorld(new Vector3Int(cells.xMin, cells.yMin, 0));
        Vector3 max = tm.CellToWorld(new Vector3Int(cells.xMax, cells.yMax, 0));

        Bounds b = new Bounds((min + max) * 0.5f, max - min);
        if (!has) { total = b; has = true; }
        else total.Encapsulate(b);
    }

    /// <summary>
    /// The player, set by Level_Manager right after the level is created.
    /// Objects inside the level can use GetComponentInParent&lt;Level&gt;().Player.
    /// Use it from Start(), not Awake(): Awake runs before the manager has bound the player.
    /// </summary>
    public Player_Controller Player { get; private set; }

    public void Bind(Player_Controller player) => Player = player;

    /// <summary>Checks the required references. Level_Manager refuses to load a level that fails this.</summary>
    // ------------------------------------------------------------------ Collectibles

    /// <summary>How many objects tagged "Gem" / "Coin" this level contains. Counted once, when the level is created.</summary>
    public int TotalGems { get; private set; }
    public int TotalCoins { get; private set; }

    private void Awake()
    {
        CountCollectibles();
    }

    private void CountCollectibles()
    {
        TotalGems = 0;
        TotalCoins = 0;

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.CompareTag("Gem")) TotalGems++;
            else if (t.CompareTag("Coin")) TotalCoins++;
        }
    }

    /// <summary>Right-click the Level component in the Inspector to check a level's totals while editing it.</summary>
    [ContextMenu("Log Collectible Totals")]
    private void LogCollectibleTotals()
    {
        CountCollectibles();
        Debug.Log($"Level '{name}': {TotalGems} gems, {TotalCoins} coins, par {parMoves} moves.", this);
    }

    public bool Validate()
    {
        if (parMoves <= 0)
            Debug.LogWarning($"Level '{name}': Par Moves is 0, so the moves star can never be earned on this level.", this);

        if (grid == null)
        {
            Debug.LogError($"Level '{name}': the Grid is not assigned.", this);
            return false;
        }
        if (playerSpawn == null)
        {
            Debug.LogError($"Level '{name}': Player Spawn is not assigned.", this);
            return false;
        }
        return true;
    }

    private void Reset()
    {
        // Runs when the component is first added in the editor: auto-fill the obvious one.
        grid = GetComponentInChildren<Grid>();
    }

    private void OnDrawGizmos()
    {
        Vector3 size = grid != null
            ? new Vector3(grid.cellSize.x * 0.8f, grid.cellSize.y * 0.8f, 0.01f)
            : new Vector3(0.8f, 0.8f, 0.01f);

        if (playerSpawn != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(playerSpawn.position, size);
        }

        if (exitPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(exitPoint.position, size);
        }
    }
}
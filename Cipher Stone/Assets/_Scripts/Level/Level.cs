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

    [Header("Camera (optional)")]
    [Tooltip("The camera is moved to this object's X/Y when the level loads.")]
    [SerializeField] private Transform cameraAnchor;
    [Tooltip("Orthographic size for this level. 0 = leave the camera as it is.")]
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

    public Transform CameraAnchor => cameraAnchor;
    public float CameraSize => cameraSize;
    public int ParMoves => parMoves;

    /// <summary>
    /// The player, set by Level_Manager right after the level is created.
    /// Objects inside the level can use GetComponentInParent&lt;Level&gt;().Player.
    /// Use it from Start(), not Awake(): Awake runs before the manager has bound the player.
    /// </summary>
    public Player_Controller Player { get; private set; }

    public void Bind(Player_Controller player) => Player = player;

    /// <summary>Checks the required references. Level_Manager refuses to load a level that fails this.</summary>
    public bool Validate()
    {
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
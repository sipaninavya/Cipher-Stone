using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class Enemy_Patrol : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private Grid grid;

    [Header("Patrol (tile coordinates)")]
    [SerializeField] private Vector3Int pointA;
    [SerializeField] private Vector3Int pointB;
    [SerializeField] private bool startAtB;
    [SerializeField, Min(0f)] private float startDelay;
    [SerializeField, Min(0f)] private float endPause = 0.4f;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.5f;
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField, Min(0f)] private float stepPause;

    [Header("Player Contact")]
    [SerializeField] private bool killsPlayer = true;

    [Header("Optional")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private Tilemap[] blockingTilemaps;

    public event System.Action<Vector3Int> StepFinished;
    public Vector3Int CurrentCell => currentCell;
    public Vector2Int Facing => facing;
    public bool IsPaused => paused;
    public void SetPaused(bool value) => paused = value;

    private Grid cachedGrid;
    private Vector2Int pathAxis, facing = Vector2Int.right;
    private Vector3Int currentCell;
    private int pathLength, pathIndex, direction = 1;
    private bool patrolActive, paused, isMoving;
    private Vector3 stepStart, stepEnd;
    private float stepElapsed, stepDuration, waitUntil;

    private void Awake()
    {
        grid = GetGrid();
        if (grid == null)
        {
            Debug.LogError("Enemy_Patrol: no Grid found. Assign it in the Inspector.", this);
            return;
        }
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (stepCurve == null || stepCurve.length == 0)
            stepCurve = AnimationCurve.Linear(0, 0, 1, 1);
        if (!BuildPath()) return;

        pathIndex = startAtB ? pathLength : 0;
        direction = startAtB ? -1 : 1;
        currentCell = CellAt(pathIndex);
        Vector3 position = grid.GetCellCenterWorld(currentCell);
        position.z = transform.position.z;
        transform.position = position;
        SetFacing(pathAxis * direction);
        patrolActive = pathLength > 0;
        if (!patrolActive) Debug.LogWarning("Enemy_Patrol: Point A and Point B are the same tile.", this);
        WarnAboutBlockedTiles();
    }

    private void Start() => waitUntil = Time.time + startDelay;

    private void Update()
    {
        if (!patrolActive || paused) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < 4 && dt > 0; i++)
        {
            if (!isMoving)
            {
                if (Time.time < waitUntil) return;
                BeginStep();
            }
            float remaining = stepDuration - stepElapsed;
            if (dt >= remaining)
            {
                dt -= remaining;
                FinishStep();
            }
            else
            {
                stepElapsed += dt;
                transform.position = Vector3.LerpUnclamped(stepStart, stepEnd, stepCurve.Evaluate(stepElapsed / stepDuration));
                return;
            }
        }
    }

    private bool BuildPath()
    {
        if (pointA.x != pointB.x && pointA.y != pointB.y || pointA.z != pointB.z)
        {
            Debug.LogError($"Enemy_Patrol '{name}': Point A and Point B must share the same X or Y and Z.", this);
            return false;
        }
        Vector3Int delta = pointB - pointA;
        pathLength = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        pathAxis = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
        return true;
    }

    private Vector3Int CellAt(int index) => pointA + new Vector3Int(pathAxis.x * index, pathAxis.y * index, 0);

    private void BeginStep()
    {
        int next = Mathf.Clamp(pathIndex + direction, 0, pathLength);
        stepStart = transform.position;
        stepEnd = grid.GetCellCenterWorld(CellAt(next));
        stepEnd.z = stepStart.z;
        stepDuration = 1f / moveSpeed;
        stepElapsed = 0;
        isMoving = true;
    }

    private void FinishStep()
    {
        transform.position = stepEnd;
        isMoving = false;
        pathIndex = Mathf.Clamp(pathIndex + direction, 0, pathLength);
        currentCell = CellAt(pathIndex);
        if (pathIndex == 0 || pathIndex == pathLength)
        {
            direction = -direction;
            SetFacing(pathAxis * direction);
            waitUntil = Time.time + endPause;
        }
        else waitUntil = Time.time + stepPause;
        StepFinished?.Invoke(currentCell);
    }

    private void SetFacing(Vector2Int dir)
    {
        facing = dir;
        if (spriteRenderer != null && dir.x != 0)
            spriteRenderer.flipX = spriteFacesRight ? dir.x < 0 : dir.x > 0;
    }

    private void WarnAboutBlockedTiles()
    {
        if (blockingTilemaps == null) return;
        for (int i = 0; i <= pathLength; i++)
            foreach (Tilemap tilemap in blockingTilemaps)
                if (tilemap != null && tilemap.HasTile(CellAt(i)))
                {
                    Debug.LogWarning($"Enemy_Patrol '{name}': patrol tile {CellAt(i)} is inside a wall tile on '{tilemap.name}'.", this);
                    return;
                }
    }

    private void OnTriggerEnter2D(Collider2D other) => TryKill(other);
    private void OnTriggerStay2D(Collider2D other) => TryKill(other);

    private void TryKill(Collider2D other)
    {
        if (!killsPlayer) return;
        Player_Controller player = other.GetComponentInParent<Player_Controller>();
        if (player == null || player.IsDead) return;
        player.Die();
        paused = true;
    }

    private Grid GetGrid()
    {
        if (grid != null) return grid;
        if (cachedGrid != null) return cachedGrid;
#if UNITY_2023_1_OR_NEWER
        cachedGrid = FindFirstObjectByType<Grid>();
#else
        cachedGrid = FindObjectOfType<Grid>();
#endif
        return cachedGrid;
    }

    [ContextMenu("Set Point A = Current Cell")]
    private void SetPointAFromPosition()
    {
        Grid g = GetGrid();
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(this, "Set Point A");
#endif
        pointA = g.WorldToCell(transform.position);
    }

    [ContextMenu("Set Point B = Current Cell")]
    private void SetPointBFromPosition()
    {
        Grid g = GetGrid();
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(this, "Set Point B");
#endif
        pointB = g.WorldToCell(transform.position);
    }

    [ContextMenu("Snap To Point A")]
    private void SnapToPointA()
    {
        Grid g = GetGrid();
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(transform, "Snap To Point A");
#endif
        Vector3 position = g.GetCellCenterWorld(pointA);
        position.z = transform.position.z;
        transform.position = position;
    }

    private void OnDrawGizmosSelected()
    {
        Grid g = GetGrid();
        if (g == null) return;
        Vector3 a = g.GetCellCenterWorld(pointA), b = g.GetCellCenterWorld(pointB);
        Vector3 size = new Vector3(g.cellSize.x * 0.8f, g.cellSize.y * 0.8f, 0.01f);
        Gizmos.color = Color.red;
        Gizmos.DrawLine(a, b);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(a, size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(b, size);
    }
}

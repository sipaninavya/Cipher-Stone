using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Real-time patrol enemy for Cipher Stone.
///
/// Walks tile by tile in a straight line from Point A to Point B, waits a moment,
/// turns around, walks back to Point A, and repeats forever (ping-pong).
/// Touching the player kills the player (Player_Controller.Die()).
///
/// Point A and Point B are TILE (cell) coordinates and must share the same X or the same Y.
/// </summary>
[DisallowMultipleComponent]
public class Enemy_Patrol : MonoBehaviour
{
    // ------------------------------------------------------------------ Inspector

    [Header("Grid")]
    [Tooltip("The same Grid the player uses. Auto-found if left empty.")]
    [SerializeField] private Grid grid;

    [Header("Patrol (tile coordinates)")]
    [Tooltip("One end of the patrol. Easiest way to set: put the enemy on the tile, right-click this component's header -> 'Set Point A = Current Cell'.")]
    [SerializeField] private Vector3Int pointA;

    [Tooltip("Other end of the patrol. Must share X or Y with Point A (straight line only).")]
    [SerializeField] private Vector3Int pointB;

    [Tooltip("Start the level standing on Point B (heading to A) instead of Point A.")]
    [SerializeField] private bool startAtB = false;

    [Tooltip("Seconds to wait before the very first step. Offset enemies from each other for timing puzzles.")]
    [SerializeField, Min(0f)] private float startDelay = 0f;

    [Tooltip("Seconds the enemy stands still at each end before turning around.")]
    [SerializeField, Min(0f)] private float endPause = 0.4f;

    [Header("Movement")]
    [Tooltip("Tiles per second. Keep this slower than the player so enemy timing is learnable.")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.5f;

    [Tooltip("Straight line = smooth constant-speed walk. Ease In/Out = each tile feels like its own step.")]
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Tooltip("Optional pause between every tile (0 = continuous walk).")]
    [SerializeField, Min(0f)] private float stepPause = 0f;

    [Header("Player Contact")]
    [SerializeField] private bool killsPlayer = true;

    [Header("Optional")]
    [Tooltip("Flipped left/right to face the walking direction. Auto-found in children if empty.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Tick if your sprite artwork faces RIGHT by default. Untick if it faces LEFT.")]
    [SerializeField] private bool spriteFacesRight = true;

    [Tooltip("Only used to warn you if a patrol tile is inside a wall. Drag in your Walls tilemap.")]
    [SerializeField] private Tilemap[] blockingTilemaps;

    // ------------------------------------------------------------------ Public API

    /// <summary>Fired when the enemy arrives on a new tile (footstep sounds, etc.).</summary>
    public event Action<Vector3Int> StepFinished;

    public Vector3Int CurrentCell => currentCell;
    public Vector2Int Facing => facing;
    public bool IsPaused => paused;

    /// <summary>Freeze or resume the patrol (cutscenes, switches that stop enemies, etc.).</summary>
    public void SetPaused(bool value) => paused = value;

    // ------------------------------------------------------------------ State

    private readonly List<Vector3Int> path = new List<Vector3Int>();
    private Vector2Int pathAxis;          // unit direction from A toward B
    private int pathIndex;                // index in 'path' of the tile we are on
    private int direction = 1;            // +1 = heading toward B, -1 = heading toward A

    private Vector3Int currentCell;
    private Vector2Int facing = Vector2Int.right;

    private bool patrolActive;
    private bool paused;
    private bool isMoving;
    private Vector3 stepStart, stepEnd;
    private float stepElapsed, stepDuration;
    private float waitUntil;

    [NonSerialized] private Grid cachedGrid;

    // ------------------------------------------------------------------ Unity

    private void Awake()
    {
        grid = GetGrid();
        if (grid == null)
        {
            Debug.LogError("Enemy_Patrol: no Grid found. Assign it in the Inspector.", this);
            return;
        }

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (stepCurve == null || stepCurve.length == 0) stepCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        if (!BuildPath()) return; // error already logged

        pathIndex = startAtB ? path.Count - 1 : 0;
        direction = startAtB ? -1 : 1;
        currentCell = path[pathIndex];

        Vector3 center = grid.GetCellCenterWorld(currentCell);
        center.z = transform.position.z;
        transform.position = center;

        SetFacing(new Vector2Int(pathAxis.x * direction, pathAxis.y * direction));

        patrolActive = path.Count >= 2;
        if (!patrolActive)
            Debug.LogWarning("Enemy_Patrol: Point A and Point B are the same tile, so this enemy will stand still.", this);

        WarnAboutBlockedTiles();
    }

    private void Start()
    {
        waitUntil = Time.time + startDelay;
    }

    private void Update()
    {
        if (!patrolActive || paused) return;

        float dt = Time.deltaTime;

        // Loop so leftover time carries into the next tile (smooth walking, no per-tile hitch).
        for (int guard = 0; guard < 4 && dt > 0f; guard++)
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

    // ------------------------------------------------------------------ Patrol logic

    private bool BuildPath()
    {
        path.Clear();

        if (pointA.x != pointB.x && pointA.y != pointB.y)
        {
            Debug.LogError($"Enemy_Patrol '{name}': Point A {pointA} and Point B {pointB} must share the same X or the same Y " +
                           "(patrol is a straight line).", this);
            return false;
        }

        Vector3Int delta = pointB - pointA;
        int length = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        pathAxis = new Vector2Int(Math.Sign(delta.x), Math.Sign(delta.y));

        for (int i = 0; i <= length; i++)
            path.Add(new Vector3Int(pointA.x + pathAxis.x * i, pointA.y + pathAxis.y * i, pointA.z));

        return true;
    }

    private void BeginStep()
    {
        int next = Mathf.Clamp(pathIndex + direction, 0, path.Count - 1);

        stepStart = transform.position;
        stepEnd = grid.GetCellCenterWorld(path[next]);
        stepEnd.z = stepStart.z;
        stepDuration = 1f / moveSpeed;
        stepElapsed = 0f;
        isMoving = true;
    }

    private void FinishStep()
    {
        transform.position = stepEnd; // land exactly on the tile center
        isMoving = false;

        pathIndex = Mathf.Clamp(pathIndex + direction, 0, path.Count - 1);
        currentCell = path[pathIndex];

        bool atEnd = pathIndex == 0 || pathIndex == path.Count - 1;
        if (atEnd)
        {
            direction = -direction; // ping-pong: turn around
            SetFacing(new Vector2Int(pathAxis.x * direction, pathAxis.y * direction));
            waitUntil = Time.time + endPause;
        }
        else
        {
            waitUntil = Time.time + stepPause;
        }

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

        foreach (Vector3Int cell in path)
        {
            foreach (Tilemap tm in blockingTilemaps)
            {
                if (tm != null && tm.HasTile(cell))
                {
                    Debug.LogWarning($"Enemy_Patrol '{name}': patrol tile {cell} is inside a wall tile on '{tm.name}'.", this);
                    return;
                }
            }
        }
    }

    // ------------------------------------------------------------------ Player contact

    private void OnTriggerEnter2D(Collider2D other) => TryKill(other);
    private void OnTriggerStay2D(Collider2D other) => TryKill(other);

    private void TryKill(Collider2D other)
    {
        if (!killsPlayer) return;

        Player_Controller player = other.GetComponentInParent<Player_Controller>();
        if (player == null || player.IsDead) return;

        player.Die();
        paused = true; // the killer freezes so the cause of death stays visible
    }

    // ------------------------------------------------------------------ Editor helpers

    private Grid GetGrid()
    {
        if (grid != null) return grid;
        if (cachedGrid != null) return cachedGrid;

        // Prefer the grid of the level prefab this enemy sits inside.
        Level level = GetComponentInParent<Level>();
        if (level != null && level.Grid != null) { cachedGrid = level.Grid; return cachedGrid; }

        cachedGrid = GetComponentInParent<Grid>();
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
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found in the scene.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(this, "Set Point A");
#endif
        pointA = g.WorldToCell(transform.position);
    }

    [ContextMenu("Set Point B = Current Cell")]
    private void SetPointBFromPosition()
    {
        Grid g = GetGrid();
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found in the scene.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(this, "Set Point B");
#endif
        pointB = g.WorldToCell(transform.position);
    }

    [ContextMenu("Snap To Point A")]
    private void SnapToPointA()
    {
        Grid g = GetGrid();
        if (g == null) { Debug.LogWarning("Enemy_Patrol: no Grid found in the scene.", this); return; }
#if UNITY_EDITOR
        Undo.RecordObject(transform, "Snap To Point A");
#endif
        Vector3 center = g.GetCellCenterWorld(pointA);
        center.z = transform.position.z;
        transform.position = center;
    }

    private void OnDrawGizmosSelected()
    {
        Grid g = GetGrid();
        if (g == null) return;

        Vector3 a = g.GetCellCenterWorld(pointA);
        Vector3 b = g.GetCellCenterWorld(pointB);
        Vector3 size = new Vector3(g.cellSize.x * 0.8f, g.cellSize.y * 0.8f, 0.01f);

        Gizmos.color = Color.red;
        Gizmos.DrawLine(a, b);

        Gizmos.color = Color.green;          // A = green
        Gizmos.DrawWireCube(a, size);

        Gizmos.color = Color.cyan;           // B = cyan
        Gizmos.DrawWireCube(b, size);
    }
}
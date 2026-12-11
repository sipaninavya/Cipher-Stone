using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class Player_Controller : MonoBehaviour
{
    [Header("Grid & Collision")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap[] blockingTilemaps;
    [SerializeField] private LayerMask blockingLayers;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
    [SerializeField, Min(1f)] private float holdSpeedMultiplier = 1.4f;
    [SerializeField, Min(0f)] private float holdDelay = 0.1f;
    [SerializeField, Min(0f)] private float inputBufferTime = 0.25f;
    [SerializeField, Min(0f)] private float holdStepPause = 0.03f;

    [Header("Step Feel")]
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private Transform visual;
    [SerializeField, Min(0f)] private float hopHeight = 0.08f;

    [Header("Swipe")]
    [SerializeField, Min(0.01f)] private float swipeDistanceInches = 0.12f;
    [SerializeField] private bool ignoreSwipesStartingOnUI = true;

    [Header("Editor / Desktop Testing")]
    [SerializeField] private bool enableKeyboard = true;
    [SerializeField] private bool enableMouseSwipe = true;

    public event Action<Vector2Int> StepStarted;
    public event Action<Vector3Int> StepFinished;
    public event Action<Vector2Int> MoveBlocked;
    public event Action Died;

    public Vector3Int CurrentCell => currentCell;
    public bool IsMoving => isMoving;
    public Vector2Int Facing => facing;
    public bool IsDead { get; private set; }

    private enum HoldSource { None, Pointer, Keyboard }
    private static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    private Vector3Int currentCell, stepTargetCell;
    private Vector3 stepStart, stepEnd, visualBaseLocalPos;
    private float stepElapsed, stepDuration, nextHoldStepTime;
    private bool isMoving, inputEnabled = true;
    private Vector2Int facing = Vector2Int.down, queuedDir, holdDir;
    private float queuedTime, holdStartTime;
    private HoldSource holdSource;
    private bool pointerWasDown, pointerTracking;
    private Vector2 swipeAnchor;

    private void Awake()
    {
        if (grid == null && blockingTilemaps != null)
            foreach (Tilemap tilemap in blockingTilemaps)
                if (tilemap != null) { grid = tilemap.layoutGrid; break; }
        if (grid == null && floorTilemap != null) grid = floorTilemap.layoutGrid;
        if (grid == null)
        {
            Debug.LogError("Player_Controller: assign a Grid or Tilemap in the Inspector.", this);
            enabled = false;
            return;
        }

        if (stepCurve == null || stepCurve.length == 0)
            stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        if (visual != null) visualBaseLocalPos = visual.localPosition;
        SnapToGrid();
    }

    private void Update()
    {
        if (inputEnabled)
        {
            if (enableKeyboard) PollKeyboard();
            PollPointer();
        }
        UpdateMovement(Time.deltaTime);
    }

    public void SetInputEnabled(bool value)
    {
        inputEnabled = value;
        if (!value) ClearInput();
    }

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        SetInputEnabled(false);
        Died?.Invoke();
    }

    public void Revive()
    {
        IsDead = false;
        SetInputEnabled(true);
    }

    public void ClearInput()
    {
        queuedDir = Vector2Int.zero;
        ReleaseHold();
        pointerTracking = false;
        pointerWasDown = true;
    }

    public void TeleportToCell(Vector3Int cell)
    {
        ClearInput();
        isMoving = false;
        if (visual != null) visual.localPosition = visualBaseLocalPos;
        currentCell = cell;
        Vector3 position = grid.GetCellCenterWorld(cell);
        position.z = transform.position.z;
        transform.position = position;
    }

    [ContextMenu("Snap To Grid")]
    public void SnapToGrid()
    {
        if (grid != null) TeleportToCell(grid.WorldToCell(transform.position));
    }

    private void RegisterCommand(Vector2Int dir, HoldSource source)
    {
        queuedDir = dir;
        queuedTime = Time.time;
        holdDir = dir;
        holdSource = source;
        holdStartTime = Time.time;
    }

    private void ReleaseHold()
    {
        holdDir = Vector2Int.zero;
        holdSource = HoldSource.None;
    }

    private void PollPointer()
    {
        bool down = ReadPointer(out Vector2 position);
        if (down && !pointerWasDown)
        {
            pointerTracking = !(ignoreSwipesStartingOnUI && IsPointerOverUI());
            swipeAnchor = position;
        }
        else if (down && pointerTracking)
        {
            Vector2 delta = position - swipeAnchor;
            if (delta.magnitude >= SwipeThresholdPixels)
            {
                Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? (delta.x > 0 ? Vector2Int.right : Vector2Int.left)
                    : (delta.y > 0 ? Vector2Int.up : Vector2Int.down);
                swipeAnchor = position;
                if (holdSource != HoldSource.Pointer || holdDir != dir)
                    RegisterCommand(dir, HoldSource.Pointer);
            }
        }
        else if (!down)
        {
            if (pointerWasDown && holdSource == HoldSource.Pointer) ReleaseHold();
            pointerTracking = false;
        }
        pointerWasDown = down;
    }

    private void PollKeyboard()
    {
        foreach (Vector2Int dir in Directions)
            if (Key(dir, true)) RegisterCommand(dir, HoldSource.Keyboard);

        if (holdSource == HoldSource.Keyboard && !Key(holdDir, false))
        {
            Vector2Int other = Vector2Int.zero;
            foreach (Vector2Int dir in Directions)
                if (Key(dir, false)) { other = dir; break; }
            if (other == Vector2Int.zero) ReleaseHold();
            else holdDir = other;
        }
    }

    private float SwipeThresholdPixels => Mathf.Max(12f, swipeDistanceInches * (Screen.dpi > 0 ? Screen.dpi : 160f));

    private void UpdateMovement(float dt)
    {
        for (int i = 0; i < 4 && dt > 0; i++)
        {
            if (!isMoving && !TryBeginStep()) return;
            float remaining = stepDuration - stepElapsed;
            if (dt >= remaining)
            {
                dt -= remaining;
                FinishStep();
            }
            else
            {
                stepElapsed += dt;
                ApplyStepProgress(stepElapsed / stepDuration);
                return;
            }
        }
    }

    private bool TryBeginStep()
    {
        Vector2Int dir = Vector2Int.zero;
        bool fromHold = false;
        if (queuedDir != Vector2Int.zero)
        {
            if (Time.time - queuedTime <= inputBufferTime) dir = queuedDir;
            queuedDir = Vector2Int.zero;
        }
        if (dir == Vector2Int.zero && holdDir != Vector2Int.zero &&
            Time.time - holdStartTime >= holdDelay && Time.time >= nextHoldStepTime)
        {
            dir = holdDir;
            fromHold = true;
        }
        if (dir == Vector2Int.zero) return false;

        facing = dir;
        Vector3Int target = currentCell + new Vector3Int(dir.x, dir.y, 0);
        if (IsBlocked(target))
        {
            ReleaseHold();
            MoveBlocked?.Invoke(dir);
            return false;
        }

        stepTargetCell = target;
        stepStart = transform.position;
        stepEnd = grid.GetCellCenterWorld(target);
        stepEnd.z = stepStart.z;
        stepDuration = 1f / (moveSpeed * (fromHold ? holdSpeedMultiplier : 1f));
        stepElapsed = 0;
        isMoving = true;
        StepStarted?.Invoke(dir);
        return true;
    }

    private void ApplyStepProgress(float t)
    {
        transform.position = Vector3.LerpUnclamped(stepStart, stepEnd, stepCurve.Evaluate(Mathf.Clamp01(t)));
        if (visual != null)
            visual.localPosition = visualBaseLocalPos + Vector3.up * (Mathf.Sin(t * Mathf.PI) * hopHeight);
    }

    private void FinishStep()
    {
        transform.position = stepEnd;
        if (visual != null) visual.localPosition = visualBaseLocalPos;
        isMoving = false;
        currentCell = stepTargetCell;
        nextHoldStepTime = Time.time + holdStepPause;
        StepFinished?.Invoke(currentCell);
    }

    private bool IsBlocked(Vector3Int cell)
    {
        if (floorTilemap != null && !floorTilemap.HasTile(cell)) return true;
        if (blockingTilemaps != null)
            foreach (Tilemap tilemap in blockingTilemaps)
                if (tilemap != null && tilemap.HasTile(cell)) return true;
        return blockingLayers.value != 0 &&
               Physics2D.OverlapPoint(grid.GetCellCenterWorld(cell), blockingLayers) != null;
    }

    private bool ReadPointer(out Vector2 position)
    {
#if ENABLE_INPUT_SYSTEM
        Touchscreen touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            position = touch.primaryTouch.position.ReadValue();
            return true;
        }
        Mouse mouse = Mouse.current;
        if (enableMouseSwipe && mouse != null && mouse.leftButton.isPressed)
        {
            position = mouse.position.ReadValue();
            return true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            position = touch.position;
            return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
        }
        if (enableMouseSwipe && Input.GetMouseButton(0))
        {
            position = Input.mousePosition;
            return true;
        }
#endif
        position = default;
        return false;
    }

    private static bool Key(Vector2Int dir, bool down)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        if (dir == Vector2Int.up) return down ? keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame : keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
        if (dir == Vector2Int.down) return down ? keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame : keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        if (dir == Vector2Int.left) return down ? keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame : keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
        if (dir == Vector2Int.right) return down ? keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame : keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (dir == Vector2Int.up) return down ? Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) : Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        if (dir == Vector2Int.down) return down ? Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) : Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (dir == Vector2Int.left) return down ? Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) : Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        if (dir == Vector2Int.right) return down ? Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) : Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
        return false;
    }

    private static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
#if ENABLE_INPUT_SYSTEM
        return EventSystem.current.IsPointerOverGameObject();
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.touchCount > 0
            ? EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
            : EventSystem.current.IsPointerOverGameObject();
#else
        return false;
#endif
    }
}

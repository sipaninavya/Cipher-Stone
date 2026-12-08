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
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private Transform visual;
    [SerializeField, Min(0f)] private float hopHeight = 0.08f;

    [Header("Input")]
    [SerializeField, Min(0.01f)] private float swipeDistanceInches = 0.12f;
    [SerializeField] private bool ignoreSwipesStartingOnUI = true;
    [SerializeField] private bool enableKeyboard = true;
    [SerializeField] private bool enableMouseSwipe = true;

    public event Action<Vector2Int> StepStarted;
    public event Action<Vector3Int> StepFinished;
    public event Action<Vector2Int> MoveBlocked;

    public Vector3Int CurrentCell => currentCell;
    public bool IsMoving => isMoving;
    public Vector2Int Facing => facing;

    private enum HoldSource { None, Pointer, Keyboard }
    private static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    private Vector3Int currentCell, stepTargetCell;
    private Vector3 stepStart, stepEnd, visualBaseLocalPos;
    private float stepElapsed, stepDuration, nextHoldStepTime;
    private Vector2Int facing = Vector2Int.down, queuedDir, holdDir;
    private float queuedTime, holdStartTime;
    private HoldSource holdSource;
    private bool inputEnabled = true, isMoving, pointerWasDown, pointerTracking;
    private Vector2 swipeAnchor;

    public void SetInputEnabled(bool value)
    {
        inputEnabled = value;
        if (!value) ClearInput();
    }

    public void ClearInput()
    {
        queuedDir = holdDir = Vector2Int.zero;
        holdSource = HoldSource.None;
        pointerTracking = false;
        pointerWasDown = true;
    }

    public void TeleportToCell(Vector3Int cell)
    {
        if (grid == null) return;
        ClearInput();
        isMoving = false;
        if (visual != null) visual.localPosition = visualBaseLocalPos;
        currentCell = cell;
        Vector3 pos = grid.GetCellCenterWorld(cell);
        pos.z = transform.position.z;
        transform.position = pos;
    }

    [ContextMenu("Snap To Grid")]
    public void SnapToGrid()
    {
        if (grid != null) TeleportToCell(grid.WorldToCell(transform.position));
    }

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

    private void RegisterCommand(Vector2Int direction, HoldSource source)
    {
        queuedDir = holdDir = direction;
        queuedTime = holdStartTime = Time.time;
        holdSource = source;
    }

    private void ReleaseHold()
    {
        holdDir = Vector2Int.zero;
        holdSource = HoldSource.None;
    }

    private void PollPointer()
    {
        bool down = ReadPointer(out Vector2 pos);
        if (down && !pointerWasDown)
        {
            pointerTracking = !ignoreSwipesStartingOnUI || !IsPointerOverUI();
            swipeAnchor = pos;
        }
        else if (down && pointerTracking)
        {
            Vector2 delta = pos - swipeAnchor;
            if (delta.magnitude >= SwipeThresholdPixels)
            {
                Vector2Int direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? (delta.x > 0 ? Vector2Int.right : Vector2Int.left)
                    : (delta.y > 0 ? Vector2Int.up : Vector2Int.down);
                swipeAnchor = pos;
                if (holdSource != HoldSource.Pointer || holdDir != direction)
                    RegisterCommand(direction, HoldSource.Pointer);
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
        foreach (Vector2Int direction in Directions)
            if (KeyDown(direction)) RegisterCommand(direction, HoldSource.Keyboard);

        if (holdSource != HoldSource.Keyboard || KeyHeld(holdDir)) return;
        foreach (Vector2Int direction in Directions)
            if (KeyHeld(direction)) { holdDir = direction; return; }
        ReleaseHold();
    }

    private float SwipeThresholdPixels =>
        Mathf.Max(12f, swipeDistanceInches * (Screen.dpi > 0 ? Screen.dpi : 160f));

    private void UpdateMovement(float dt)
    {
        for (int i = 0; i < 4 && dt > 0; i++)
        {
            if (!isMoving && !TryBeginStep()) return;
            float remaining = stepDuration - stepElapsed;
            if (dt < remaining)
            {
                stepElapsed += dt;
                ApplyStepProgress(stepElapsed / stepDuration);
                return;
            }
            dt -= remaining;
            FinishStep();
        }
    }

    private bool TryBeginStep()
    {
        Vector2Int direction = Vector2Int.zero;
        bool repeating = false;

        if (queuedDir != Vector2Int.zero)
        {
            if (Time.time - queuedTime <= inputBufferTime) direction = queuedDir;
            queuedDir = Vector2Int.zero;
        }
        if (direction == Vector2Int.zero && holdDir != Vector2Int.zero &&
            Time.time - holdStartTime >= holdDelay && Time.time >= nextHoldStepTime)
        {
            direction = holdDir;
            repeating = true;
        }
        if (direction == Vector2Int.zero) return false;

        facing = direction;
        Vector3Int target = currentCell + new Vector3Int(direction.x, direction.y, 0);
        if (IsBlocked(target))
        {
            ReleaseHold();
            MoveBlocked?.Invoke(direction);
            return false;
        }

        stepTargetCell = target;
        stepStart = transform.position;
        stepEnd = grid.GetCellCenterWorld(target);
        stepEnd.z = stepStart.z;
        stepDuration = 1f / (moveSpeed * (repeating ? holdSpeedMultiplier : 1f));
        stepElapsed = 0;
        isMoving = true;
        StepStarted?.Invoke(direction);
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

    private bool ReadPointer(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        Touchscreen touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            pos = touch.primaryTouch.position.ReadValue();
            return true;
        }
        Mouse mouse = Mouse.current;
        if (enableMouseSwipe && mouse != null && mouse.leftButton.isPressed)
        {
            pos = mouse.position.ReadValue();
            return true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            pos = touch.position;
            return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
        }
        if (enableMouseSwipe && Input.GetMouseButton(0))
        {
            pos = Input.mousePosition;
            return true;
        }
#endif
        pos = default;
        return false;
    }

    private static bool ReadKey(Vector2Int direction, bool down)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        if (direction == Vector2Int.up) return down ? keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame : keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
        if (direction == Vector2Int.down) return down ? keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame : keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        if (direction == Vector2Int.left) return down ? keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame : keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
        if (direction == Vector2Int.right) return down ? keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame : keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (direction == Vector2Int.up) return down ? Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) : Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        if (direction == Vector2Int.down) return down ? Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) : Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (direction == Vector2Int.left) return down ? Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) : Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        if (direction == Vector2Int.right) return down ? Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) : Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
        return false;
    }

    private static bool KeyDown(Vector2Int direction) => ReadKey(direction, true);
    private static bool KeyHeld(Vector2Int direction) => ReadKey(direction, false);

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

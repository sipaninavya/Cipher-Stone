using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Grid-based swipe controller for Cipher Stone (top-down, tile-by-tile movement).
///
/// SWIPE  : swipe in a direction -> player moves exactly one tile.
/// HOLD   : swipe and keep the finger down -> player keeps moving tile by tile
///          in that direction at a slightly higher speed until the finger lifts
///          or a wall is hit. Dragging the finger in a new direction while holding
///          changes direction.
/// EDITOR : Arrow keys / WASD (tap = one tile, hold = continuous) and
///          mouse click-drag in the Game view behave exactly like touch.
///
/// Works with the old Input Manager, the new Input System, or both.
/// </summary>
[DisallowMultipleComponent]
public class Player_Controller : MonoBehaviour
{
    // ------------------------------------------------------------------ Inspector

    [Header("Grid & Collision")]
    [Tooltip("The Grid that holds your tilemaps. Auto-found from the tilemaps below if left empty.")]
    [SerializeField] private Grid grid;

    [Tooltip("Optional. If set, the player can only walk on cells that have a tile here.")]
    [SerializeField] private Tilemap floorTilemap;

    [Tooltip("Any tile on these tilemaps blocks the player (walls, rocks...).")]
    [SerializeField] private Tilemap[] blockingTilemaps;

    [Tooltip("GameObjects with a 2D collider on these layers block the player (closed doors, barriers...).")]
    [SerializeField] private LayerMask blockingLayers;

    [Header("Movement")]
    [Tooltip("Tiles per second for a normal single step.")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 5f;

    [Tooltip("Speed multiplier while swipe-and-hold is repeating steps.")]
    [SerializeField, Min(1f)] private float holdSpeedMultiplier = 1.4f;

    [Tooltip("Minimum time the finger/key must be down before hold-repeat can begin. " +
             "Raise this if quick flicks sometimes move two tiles.")]
    [SerializeField, Min(0f)] private float holdDelay = 0.1f;

    [Tooltip("A swipe made while the player is mid-step is remembered for this long.")]
    [SerializeField, Min(0f)] private float inputBufferTime = 0.25f;

    [Tooltip("Tiny pause between repeated steps while holding, so each tile reads as its own step instead of one long glide.")]
    [SerializeField, Min(0f)] private float holdStepPause = 0.03f;

    [Header("Step Feel")]
    [Tooltip("How a single step moves. Ease In/Out makes every tile a distinct step (speeds up, then settles). A straight line = constant-speed glide.")]
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Optional: the CHILD object that holds the sprite. It hops slightly on every step.")]
    [SerializeField] private Transform visual;

    [SerializeField, Min(0f)] private float hopHeight = 0.08f;

    [Header("Swipe")]
    [Tooltip("Finger travel (in inches, so it feels the same on every phone) needed to count as a swipe.")]
    [SerializeField, Min(0.01f)] private float swipeDistanceInches = 0.12f;

    [Tooltip("Ignore swipes that start on top of a UI element (pause button, etc.).")]
    [SerializeField] private bool ignoreSwipesStartingOnUI = true;

    [Header("Editor / Desktop Testing")]
    [SerializeField] private bool enableKeyboard = true;
    [SerializeField] private bool enableMouseSwipe = true;

    // ------------------------------------------------------------------ Public API

    /// <summary>Fired when a step begins. Argument = direction.</summary>
    public event Action<Vector2Int> StepStarted;

    /// <summary>Fired when a step ends. Argument = the cell the player is now on. Good for footsteps, move counter, tile effects.</summary>
    public event Action<Vector3Int> StepFinished;

    /// <summary>Fired when the player tries to move into a blocked cell. Good for a bump sound/animation.</summary>
    public event Action<Vector2Int> MoveBlocked;

    public Vector3Int CurrentCell => currentCell;
    public bool IsMoving => isMoving;
    public Vector2Int Facing => facing;

    /// <summary>Disable on death / pause / cutscene. A step already in progress finishes so the player stays on the grid.</summary>
    public void SetInputEnabled(bool value)
    {
        inputEnabled = value;
        if (!value) ClearInput();
    }

    /// <summary>Fired once when the player dies (enemy, spikes, fireball...). Hook your death screen / level restart here.</summary>
    public event Action Died;

    public bool IsDead { get; private set; }

    /// <summary>Kills the player: input is switched off and Died is raised. Safe to call many times.</summary>
    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        SetInputEnabled(false);
        Died?.Invoke();
    }

    /// <summary>Brings the player back (e.g. after a rewarded-ad revive).</summary>
    public void Revive()
    {
        IsDead = false;
        SetInputEnabled(true);
    }

    /// <summary>Drops any buffered swipe and stops hold-repeat.</summary>
    public void ClearInput()
    {
        queuedDir = Vector2Int.zero;
        ReleaseHold();
        pointerTracking = false;
        pointerWasDown = true; // a finger already down must lift and press again to count as a new swipe
    }

    /// <summary>Instantly places the player on a cell (level start, respawn, spawning in front of a door).</summary>
    public void TeleportToCell(Vector3Int cell)
    {
        if (grid == null) return;
        ClearInput();
        isMoving = false;
        if (visual != null) visual.localPosition = visualBaseLocalPos;
        currentCell = cell;
        Vector3 center = grid.GetCellCenterWorld(cell);
        center.z = transform.position.z;
        transform.position = center;
    }

    [ContextMenu("Snap To Grid")]
    public void SnapToGrid()
    {
        if (grid == null) return;
        TeleportToCell(grid.WorldToCell(transform.position));
    }

    // ------------------------------------------------------------------ State

    private enum HoldSource { None, Pointer, Keyboard }

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    private Vector3Int currentCell;
    private Vector3Int stepTargetCell;
    private Vector3 stepStart, stepEnd;
    private float stepElapsed, stepDuration;
    private bool isMoving;
    private float nextHoldStepTime;
    private Vector3 visualBaseLocalPos;
    private Vector2Int facing = Vector2Int.down;

    private bool inputEnabled = true;
    private Vector2Int queuedDir;
    private float queuedTime;
    private Vector2Int holdDir;
    private HoldSource holdSource = HoldSource.None;
    private float holdStartTime;

    private bool pointerWasDown;
    private bool pointerTracking;
    private Vector2 swipeAnchor;

    private int gemCount;
    private int coinCount;

    /// <summary>Fired whenever the gem / coin count changes. Argument = new count.</summary>
    public event Action<int> GemCountChanged;
    public event Action<int> CoinCountChanged;
    public int GemCount => gemCount;
    public int CoinCount => coinCount;

    private void SetGemCount(int value)
    {
        gemCount = Mathf.Max(0, value);
        GemCountChanged?.Invoke(gemCount);
    }

    private void SetCoinCount(int value)
    {
        coinCount = Mathf.Max(0, value);
        CoinCountChanged?.Invoke(coinCount);
    }

    private int keyCount;
    public bool hasKey => keyCount > 0;

    public event Action<int> KeyCountChanged;
    public int KeyCount => keyCount;

    private void SetKeyCount(int value)
    {
        keyCount = Mathf.Max(0, value);
        KeyCountChanged?.Invoke(keyCount);
    }
    // ------------------------------------------------------------------ Unity

    private void Start()
    {
        Debug.Log(keyCount);
        Debug.Log(hasKey);
    }

    private void Awake()
    {
        if (grid == null && blockingTilemaps != null)
        {
            foreach (Tilemap tm in blockingTilemaps)
            {
                if (tm != null) { grid = tm.layoutGrid; break; }
            }
        }
        if (grid == null && floorTilemap != null) grid = floorTilemap.layoutGrid;

        if (stepCurve == null || stepCurve.length == 0)
            stepCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        if (visual != null) visualBaseLocalPos = visual.localPosition;

        // With level prefabs the grid is not known yet: Level_Manager calls SetLevel() after loading a level.
        // If a grid IS assigned here (testing a single level scene), the player works standalone as before.
        if (grid != null) SnapToGrid();
    }

    /// <summary>
    /// Called by Level_Manager every time a level is loaded: hands the player that level's grid and walls.
    /// Follow it with TeleportToCell(spawnCell).
    /// </summary>
    public void SetLevel(Grid newGrid, Tilemap newFloor, Tilemap[] newBlockers)
    {
        SetKeyCount(0);
        SetGemCount(0);   // the level is rebuilt on restart, so what was collected this attempt starts again too
        SetCoinCount(0);
        grid = newGrid;
        floorTilemap = newFloor;
        blockingTilemaps = newBlockers;
        isMoving = false;
        ClearInput();
    }

    private void Update()
    {
        if (grid == null) return; // no level loaded yet

        if (inputEnabled)
        {
            if (enableKeyboard) PollKeyboard();
            PollPointer();
        }
        UpdateMovement(Time.deltaTime);
    }

    // ------------------------------------------------------------------ Input -> commands

    private void RegisterCommand(Vector2Int dir, HoldSource source)
    {
        queuedDir = dir;               // guarantees one step (buffered if we're mid-step)
        queuedTime = Time.time;
        holdDir = dir;                 // keeps repeating while the finger/key stays down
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
        bool down = ReadPointer(out Vector2 pos);

        if (down && !pointerWasDown)
        {
            // Finger just touched the screen.
            pointerTracking = !(ignoreSwipesStartingOnUI && IsPointerOverUI());
            swipeAnchor = pos;
        }
        else if (down && pointerTracking)
        {
            Vector2 delta = pos - swipeAnchor;
            if (delta.magnitude >= SwipeThresholdPixels)
            {
                Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? (delta.x > 0f ? Vector2Int.right : Vector2Int.left)
                    : (delta.y > 0f ? Vector2Int.up : Vector2Int.down);

                swipeAnchor = pos; // re-anchor so a direction change needs a fresh swipe from here

                // Same direction as the current hold = the same long swipe continuing, not a new command.
                if (!(holdSource == HoldSource.Pointer && holdDir == dir))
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
        foreach (Vector2Int d in Directions)
        {
            if (KeyDown(d)) RegisterCommand(d, HoldSource.Keyboard);
        }

        if (holdSource == HoldSource.Keyboard && !KeyHeld(holdDir))
        {
            Vector2Int other = Vector2Int.zero;
            foreach (Vector2Int d in Directions)
            {
                if (KeyHeld(d)) { other = d; break; }
            }

            if (other == Vector2Int.zero) ReleaseHold();
            else holdDir = other;
        }
    }

    private float SwipeThresholdPixels
    {
        get
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            return Mathf.Max(12f, swipeDistanceInches * dpi);
        }
    }

    // ------------------------------------------------------------------ Movement

    private void UpdateMovement(float dt)
    {
        // Loop so leftover time carries into the next tile -> continuous movement has no stutter.
        for (int guard = 0; guard < 4 && dt > 0f; guard++)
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

        // 1) A fresh (possibly buffered) swipe/key press -> normal speed.
        if (queuedDir != Vector2Int.zero)
        {
            if (Time.time - queuedTime <= inputBufferTime) dir = queuedDir;
            queuedDir = Vector2Int.zero;
        }

        // 2) Otherwise, finger/key still held -> repeat with boosted speed.
        if (dir == Vector2Int.zero && holdDir != Vector2Int.zero
            && Time.time - holdStartTime >= holdDelay && Time.time >= nextHoldStepTime)
        {
            dir = holdDir;
            fromHold = true;
        }

        if (dir == Vector2Int.zero) return false;

        facing = dir;
        Vector3Int target = currentCell + new Vector3Int(dir.x, dir.y, 0);

        if (IsBlocked(target))
        {
            ReleaseHold(); // stop repeating into a wall; a new swipe is needed
            if (!TryUnlockDoor(target)) MoveBlocked?.Invoke(dir);
            return false;
        }

        stepTargetCell = target;
        stepStart = transform.position;
        stepEnd = grid.GetCellCenterWorld(target);
        stepEnd.z = stepStart.z;
        stepDuration = 1f / (moveSpeed * (fromHold ? holdSpeedMultiplier : 1f));
        stepElapsed = 0f;
        isMoving = true;

        StepStarted?.Invoke(dir);
        return true;
    }

    private void ApplyStepProgress(float t)
    {
        t = Mathf.Clamp01(t);

        // Eased position: each tile speeds up then settles, so it reads as a step, not a glide.
        float eased = stepCurve.Evaluate(t);
        transform.position = Vector3.LerpUnclamped(stepStart, stepEnd, eased);

        // Small hop on the sprite (visual child) once per step.
        if (visual != null)
            visual.localPosition = visualBaseLocalPos + Vector3.up * (Mathf.Sin(t * Mathf.PI) * hopHeight);
    }

    private void FinishStep()
    {
        transform.position = stepEnd; // always land exactly on the tile center
        if (visual != null) visual.localPosition = visualBaseLocalPos;

        isMoving = false;
        currentCell = stepTargetCell;
        nextHoldStepTime = Time.time + holdStepPause; // brief beat before the next repeated step

        StepFinished?.Invoke(currentCell);
    }

    private bool IsBlocked(Vector3Int cell)
    {
        if (floorTilemap != null && !floorTilemap.HasTile(cell)) return true;

        if (blockingTilemaps != null)
        {
            foreach (Tilemap tm in blockingTilemaps)
            {
                if (tm != null && tm.HasTile(cell)) return true;
            }
        }

        if (blockingLayers.value != 0)
        {
            Vector3 center = grid.GetCellCenterWorld(cell);
            if (Physics2D.OverlapPoint(center, blockingLayers) != null) return true;
        }

        return false;
    }

    // ------------------------------------------------------------------ Raw input (supports old + new Input System)

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Debug.Log(collision.name);
        if (collision.gameObject.tag == "Key")
        {
            SetKeyCount(keyCount + 1);
            Destroy(collision.gameObject);

            Debug.Log(keyCount);
            Debug.Log(hasKey);
        }
        if (collision.gameObject.tag == "Gem")
        {
            SetGemCount(gemCount + 1);
            Destroy(collision.gameObject);
        }
        if (collision.gameObject.tag == "Coin")
        {
            SetCoinCount(coinCount + 1);
            Destroy(collision.gameObject);
        }
    }
    private bool TryUnlockDoor(Vector3Int targetCell)
    {
        if (keyCount <= 0) return false;

        Collider2D hit = Physics2D.OverlapPoint(grid.GetCellCenterWorld(targetCell), blockingLayers);
        if (hit == null || !hit.CompareTag("Door")) return false;

        SetKeyCount(keyCount - 1);
        hit.enabled = false;        // stop blocking immediately
        Destroy(hit.gameObject);    // or play an open animation first, then destroy
        return true;
    }

    private bool ReadPointer(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        Touchscreen ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            pos = ts.primaryTouch.position.ReadValue();
            return true;
        }

        Mouse mouse = Mouse.current;
        if (enableMouseSwipe && mouse != null && mouse.leftButton.isPressed)
        {
            pos = mouse.position.ReadValue();
            return true;
        }

        pos = default;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            pos = t.position;
            return t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
        }

        if (enableMouseSwipe && Input.GetMouseButton(0))
        {
            pos = Input.mousePosition;
            return true;
        }

        pos = default;
        return false;
#else
        pos = default;
        return false;
#endif
    }

    private static bool KeyDown(Vector2Int d)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        if (d == Vector2Int.up) return k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
        if (d == Vector2Int.down) return k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
        if (d == Vector2Int.left) return k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame;
        if (d == Vector2Int.right) return k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (d == Vector2Int.up)    return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        if (d == Vector2Int.down)  return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        if (d == Vector2Int.left)  return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
        if (d == Vector2Int.right) return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
        return false;
#else
        return false;
#endif
    }

    private static bool KeyHeld(Vector2Int d)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        if (d == Vector2Int.up) return k.wKey.isPressed || k.upArrowKey.isPressed;
        if (d == Vector2Int.down) return k.sKey.isPressed || k.downArrowKey.isPressed;
        if (d == Vector2Int.left) return k.aKey.isPressed || k.leftArrowKey.isPressed;
        if (d == Vector2Int.right) return k.dKey.isPressed || k.rightArrowKey.isPressed;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (d == Vector2Int.up)    return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        if (d == Vector2Int.down)  return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (d == Vector2Int.left)  return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        if (d == Vector2Int.right) return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        return false;
#else
        return false;
#endif
    }

    private static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
#if ENABLE_INPUT_SYSTEM
        return EventSystem.current.IsPointerOverGameObject();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
            return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return EventSystem.current.IsPointerOverGameObject();
#else
        return false;
#endif
    }
}
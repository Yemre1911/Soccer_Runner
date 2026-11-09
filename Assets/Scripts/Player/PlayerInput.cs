using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    [SerializeField] private HitResolver hitResolver;


    private IMover _mover;
    private IJumper _jumper;
    private ISprinter _sprinter;
    private IRainbowMove _rainbowMove;

    private SwipeDetection _swipeDetector;


    public event Action OnAnyInputPressed;


    public bool ActionInputEnabled { get; private set; } = true;


    private void Awake()
    {
        _mover = GetComponent<IMover>();
        _jumper = GetComponent<IJumper>();
        _sprinter = GetComponent<ISprinter>();
        _rainbowMove = GetComponent<IRainbowMove>();


        _swipeDetector = GetComponent<SwipeDetection>();

        if (_swipeDetector == null)
        {
            _swipeDetector =
                gameObject.AddComponent<SwipeDetection>();
        }
    }


    private void OnEnable()
    {
        if (_swipeDetector != null)
        {
            _swipeDetector.OnSwipe += HandleSwipe;
            _swipeDetector.OnLongPress += HandleSprint;
            _swipeDetector.OnAnyTouchBegan += HandleAnyTouchBegan;
        }


        if (GameOver.Instance != null)
        {
            GameOver.Instance.OnGameLost += DisableInput;
        }
    }


    private void OnDisable()
    {
        if (_swipeDetector != null)
        {
            _swipeDetector.OnSwipe -= HandleSwipe;
            _swipeDetector.OnLongPress -= HandleSprint;
            _swipeDetector.OnAnyTouchBegan -= HandleAnyTouchBegan;
        }


        if (GameOver.Instance != null)
        {
            GameOver.Instance.OnGameLost -= DisableInput;
        }


        // PlayerInput herhangi bir sebeple kapanırsa
        // sprint açık kalmasın.
        _sprinter?.StopSprint();
    }


    private void Update()
    {
        HandleKeyboardInput();
    }


    public void SetActionInputEnabled(bool enabled)
    {
        if (ActionInputEnabled == enabled)
            return;


        // Input kapanıyorsa sprint mutlaka kapansın.
        if (!enabled)
        {
            _sprinter?.StopSprint();
        }


        ActionInputEnabled = enabled;
    }


    // =============================================================
    // KEYBOARD
    // =============================================================

    private void HandleKeyboardInput()
    {
        if (Keyboard.current == null)
            return;


        bool anyPressed =
            Keyboard.current.aKey.wasPressedThisFrame ||
            Keyboard.current.dKey.wasPressedThisFrame ||
            Keyboard.current.spaceKey.wasPressedThisFrame ||
            Keyboard.current.upArrowKey.wasPressedThisFrame ||
            Keyboard.current.sKey.wasPressedThisFrame ||
            Keyboard.current.downArrowKey.wasPressedThisFrame ||
            Keyboard.current.wKey.wasPressedThisFrame;


        if (anyPressed)
        {
            OnAnyInputPressed?.Invoke();
        }


        if (!ActionInputEnabled)
            return;


        // ---------------------------------------------------------
        // LEFT
        // ---------------------------------------------------------

        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            _mover?.MoveStep(-1);
        }


        // ---------------------------------------------------------
        // RIGHT
        // ---------------------------------------------------------

        if (Keyboard.current.dKey.wasPressedThisFrame)
        {
            _mover?.MoveStep(1);
        }


        // ---------------------------------------------------------
        // JUMP
        // ---------------------------------------------------------

        if (Keyboard.current.spaceKey.wasPressedThisFrame ||
            Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            _jumper?.Jump();
        }


        // ---------------------------------------------------------
        // DOWN / QUICK DROP / RAINBOW
        // ---------------------------------------------------------

        if (Keyboard.current.sKey.wasPressedThisFrame ||
            Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            HandleDownAction();
        }


        // ---------------------------------------------------------
        // SPRINT
        // ---------------------------------------------------------

        if (Keyboard.current.wKey.wasPressedThisFrame)
        {
            HandleSprint(true);
        }


        if (Keyboard.current.wKey.wasReleasedThisFrame)
        {
            HandleSprint(false);
        }
    }


    // =============================================================
    // TOUCH
    // =============================================================

    private void HandleAnyTouchBegan()
    {
        OnAnyInputPressed?.Invoke();
    }


    private void HandleSwipe(Vector2 direction)
    {
        if (!ActionInputEnabled)
            return;


        // ---------------------------------------------------------
        // HORIZONTAL
        // ---------------------------------------------------------

        if (Mathf.Abs(direction.x) >
            Mathf.Abs(direction.y))
        {
            _mover?.MoveStep(
                direction.x > 0f
                    ? 1
                    : -1
            );

            return;
        }


        // ---------------------------------------------------------
        // UP
        // ---------------------------------------------------------

        if (direction.y > 0f)
        {
            _jumper?.Jump();
            return;
        }


        // ---------------------------------------------------------
        // DOWN
        // ---------------------------------------------------------

        HandleDownAction();
    }


    private void HandleDownAction()
    {
        if (_rainbowMove != null &&
            _rainbowMove.TryRainbow())
        {
            return;
        }


        _jumper?.QuickDrop();
    }


    // =============================================================
    // SPRINT
    // =============================================================

    private void HandleSprint(bool isSprinting)
    {
        if (isSprinting)
        {
            if (!ActionInputEnabled)
                return;


            OnAnyInputPressed?.Invoke();


            _sprinter?.StartSprint();
        }
        else
        {
            // STOP her durumda çalışabilmeli.
            // Input kapalı olsa bile.
            _sprinter?.StopSprint();
        }
    }


    // =============================================================
    // GAME OVER
    // =============================================================

    private void DisableInput()
    {
        // Önce sprint kapat.
        _sprinter?.StopSprint();


        if (_swipeDetector != null)
        {
            _swipeDetector.enabled = false;
        }


        if (_sprinter is MonoBehaviour sprintScript)
        {
            sprintScript.enabled = false;
        }


        ActionInputEnabled = false;

        enabled = false;


        Debug.Log("Inputlar Devre Dışı!");
    }
}
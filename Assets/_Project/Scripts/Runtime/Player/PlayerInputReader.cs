using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Beacon.Player
{
    /// <summary>
    /// Owns every player input action. Gameplay scripts read from here and never touch devices directly.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        InputAction move;
        InputAction pointer;
        InputAction stickLook;
        InputAction sprint;
        InputAction interact;
        InputAction flashlight;
        InputAction reload;
        InputAction map;
        InputAction compass;
        InputAction satchel;
        InputAction primary;
        InputAction secondary;
        InputAction undo;
        InputAction zoom;
        InputAction releaseCursor;

        /// <summary>Set by held items (the map) that take the mouse for themselves.</summary>
        public bool LookSuppressed { get; set; }

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 PointerDelta => CursorLocked ? pointer.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 MouseLook => LookSuppressed ? Vector2.zero : PointerDelta;
        public Vector2 StickLook => LookSuppressed ? Vector2.zero : stickLook.ReadValue<Vector2>();
        public bool Sprint => sprint.IsPressed();
        public bool InteractHeld => CursorLocked && interact.IsPressed();
        public bool FlashlightPressed => Pressed(flashlight);
        public bool ReloadPressed => Pressed(reload);
        public bool MapPressed => Pressed(map);
        public bool CompassPressed => Pressed(compass);
        public bool SatchelHeld => CursorLocked && satchel.IsPressed();
        public bool PrimaryPressed => Pressed(primary);
        public bool PrimaryHeld => CursorLocked && primary.IsPressed();
        public bool SecondaryPressed => Pressed(secondary);
        public bool UndoPressed => Pressed(undo);
        public float Zoom => CursorLocked ? zoom.ReadValue<float>() : 0f;
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        bool Pressed(InputAction action) => CursorLocked && action.WasPressedThisFrame();

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            pointer = new InputAction("Pointer", InputActionType.Value, "<Mouse>/delta");
            stickLook = new InputAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
            zoom = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");
            sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            flashlight = Button("Flashlight", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            reload = Button("SwapBattery", "<Keyboard>/r", "<Gamepad>/buttonWest");
            map = Button("Map", "<Keyboard>/m", "<Gamepad>/select");
            compass = Button("Compass", "<Keyboard>/c", "<Gamepad>/dpad/up");
            satchel = Button("Satchel", "<Keyboard>/tab", "<Gamepad>/dpad/down");
            primary = Button("Primary", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            secondary = Button("Secondary", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            undo = Button("Undo", "<Keyboard>/z", "<Gamepad>/buttonEast");
            releaseCursor = Button("ReleaseCursor", "<Keyboard>/escape", "<Gamepad>/start");
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var binding in bindings) action.AddBinding(binding);
            return action;
        }

        IEnumerable<InputAction> All => new[]
        {
            move, pointer, stickLook, sprint, interact, flashlight, reload, map, compass, satchel,
            primary, secondary, undo, zoom, releaseCursor,
        };

        void OnEnable()
        {
            foreach (var action in All) action.Enable();
            LockCursor(true);
        }

        void OnDisable()
        {
            foreach (var action in All) action.Disable();
            LockCursor(false);
        }

        void OnDestroy()
        {
            foreach (var action in All) action.Dispose();
        }

        void Update()
        {
            if (releaseCursor.WasPressedThisFrame()) LockCursor(false);
            else if (!CursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) LockCursor(true);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

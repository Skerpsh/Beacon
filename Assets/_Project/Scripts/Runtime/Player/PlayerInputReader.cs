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
        InputAction phone;
        InputAction pda;
        InputAction satchel;
        InputAction primary;
        InputAction secondary;
        InputAction undo;
        InputAction zoom;
        InputAction releaseCursor;

        /// <summary>Set by held items (the map) that take the mouse for themselves.</summary>
        public bool LookSuppressed { get; set; }

        /// <summary>Set while asleep or nodding off: every gameplay read is neutral, only <see cref="WakePressed"/> works.</summary>
        public bool Blocked { get; set; }
        /// <summary>Set while seated at the hut computer: the keys go to its screen, and Esc keeps the cursor.</summary>
        public bool Typing { get; set; }

        public Vector2 Move => Blocked ? Vector2.zero : move.ReadValue<Vector2>();
        public Vector2 PointerDelta => Live ? pointer.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 MouseLook => LookSuppressed ? Vector2.zero : PointerDelta;
        public Vector2 StickLook => LookSuppressed || Blocked ? Vector2.zero : stickLook.ReadValue<Vector2>();
        public bool Sprint => !Blocked && sprint.IsPressed();
        public bool InteractHeld => Live && interact.IsPressed();
        /// <summary>The interact button, read even while <see cref="Blocked"/>: getting up.</summary>
        public bool WakePressed => CursorLocked && interact.WasPressedThisFrame();
        public bool FlashlightPressed => Pressed(flashlight);
        public bool ReloadPressed => Pressed(reload);
        public bool MapPressed => Pressed(map);
        public bool CompassPressed => Pressed(compass);
        public bool PhonePressed => Pressed(phone);
        public bool PdaPressed => Pressed(pda);
        public bool SatchelHeld => Live && satchel.IsPressed();
        public bool PrimaryPressed => Pressed(primary);
        public bool PrimaryHeld => Live && primary.IsPressed();
        public bool SecondaryPressed => Pressed(secondary);
        public bool UndoPressed => Pressed(undo);
        public float Zoom => Live ? zoom.ReadValue<float>() : 0f;
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        bool Live => CursorLocked && !Blocked && !Typing;
        bool Pressed(InputAction action) => Live && action.WasPressedThisFrame();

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
            phone = Button("Phone", "<Keyboard>/p");
            pda = Button("WorkPda", "<Keyboard>/j", "<Gamepad>/dpad/right");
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
            move, pointer, stickLook, sprint, interact, flashlight, reload, map, compass, phone, satchel,
            primary, secondary, undo, zoom, releaseCursor, pda,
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
            if (releaseCursor.WasPressedThisFrame() && !Typing) LockCursor(false);
            else if (!CursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) LockCursor(true);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

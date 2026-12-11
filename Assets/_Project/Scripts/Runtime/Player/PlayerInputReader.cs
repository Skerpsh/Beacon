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
        InputAction mouseLook;
        InputAction stickLook;
        InputAction sprint;
        InputAction interact;
        InputAction flashlight;
        InputAction releaseCursor;

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 MouseLook => CursorLocked ? mouseLook.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 StickLook => stickLook.ReadValue<Vector2>();
        public bool Sprint => sprint.IsPressed();
        public bool InteractHeld => CursorLocked && interact.IsPressed();
        public bool FlashlightPressed => CursorLocked && flashlight.WasPressedThisFrame();
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            mouseLook = new InputAction("MouseLook", InputActionType.Value, "<Mouse>/delta");
            stickLook = new InputAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
            sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            flashlight = Button("Flashlight", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            releaseCursor = Button("ReleaseCursor", "<Keyboard>/escape", "<Gamepad>/start");
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var binding in bindings) action.AddBinding(binding);
            return action;
        }

        IEnumerable<InputAction> All => new[] { move, mouseLook, stickLook, sprint, interact, flashlight, releaseCursor };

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

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    /// <summary>メニュー用の入力。コントローラー・キーボード・マウスのどれでも操作できる</summary>
    public sealed class RaftMenuInput : IDisposable
    {
        readonly InputActionMap map = new InputActionMap("RaftMenu");
        readonly InputAction up, down, left, right, confirm, pause;

        public RaftMenuInput()
        {
            up = Add("Up", "<Gamepad>/dpad/up", "<Gamepad>/leftStick/up", "<Keyboard>/w", "<Keyboard>/upArrow");
            down = Add("Down", "<Gamepad>/dpad/down", "<Gamepad>/leftStick/down", "<Keyboard>/s", "<Keyboard>/downArrow");
            left = Add("Left", "<Gamepad>/dpad/left", "<Gamepad>/leftStick/left", "<Keyboard>/a", "<Keyboard>/leftArrow");
            right = Add("Right", "<Gamepad>/dpad/right", "<Gamepad>/leftStick/right", "<Keyboard>/d", "<Keyboard>/rightArrow");
            confirm = Add("Confirm", "<Gamepad>/buttonSouth", "<Keyboard>/enter", "<Keyboard>/space");
            pause = Add("Pause", "<Gamepad>/start", "<Keyboard>/escape", "<Keyboard>/p");
            map.Enable();
        }

        InputAction Add(string actionName, params string[] paths)
        {
            InputAction action = map.AddAction(actionName, InputActionType.Button);
            foreach (string path in paths) action.AddBinding(path);
            return action;
        }

        public int Vertical => (down.WasPressedThisFrame() ? 1 : 0) - (up.WasPressedThisFrame() ? 1 : 0);
        public int Horizontal => (right.WasPressedThisFrame() ? 1 : 0) - (left.WasPressedThisFrame() ? 1 : 0);
        public bool Confirm => confirm.WasPressedThisFrame();
        public bool Pause => pause.WasPressedThisFrame();
        public bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public bool PointerMoved => Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.5f;
        public Vector2 Pointer => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        /// <summary>最後に触ったのがコントローラーか（操作説明の切り替え用）</summary>
        public bool UsingPad { get; private set; } = Gamepad.current != null;

        public void UpdateDevice()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().magnitude > 0.4f || pad.rightStick.ReadValue().magnitude > 0.4f
                || pad.rightTrigger.isPressed || pad.leftTrigger.isPressed || pad.buttonSouth.isPressed
                || pad.buttonEast.isPressed || pad.startButton.isPressed || pad.dpad.ReadValue().magnitude > 0.4f))
            {
                UsingPad = true;
            }
            else if ((Keyboard.current != null && (Keyboard.current.anyKey.isPressed || Keyboard.current.anyKey.wasPressedThisFrame)) || Click || PointerMoved)
            {
                UsingPad = false;
            }
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}

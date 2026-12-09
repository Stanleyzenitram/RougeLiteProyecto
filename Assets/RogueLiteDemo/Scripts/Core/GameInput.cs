using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLiteDemo
{
    public struct InputSnapshot
    {
        public Vector2 Move;
        public bool AttackPressed;
        public bool DashPressed;
        public bool PowerPressed;
        public bool RestartPressed;
        public bool MutePressed;
        public bool Upgrade1Pressed;
        public bool Upgrade2Pressed;
        public bool Upgrade3Pressed;
        public bool Upgrade4Pressed;
        public bool Upgrade5Pressed;
        public bool Upgrade6Pressed;
        public bool Upgrade7Pressed;
        public bool InfoPressed;
        public bool SettingsShortcutPressed;
        public bool ConfirmPressed;
        public bool PausePressed;
        public bool InteractPressed;
        public bool BackPressed;
    }

    /// <summary>
    /// Thin wrapper over the new Input System so gameplay code stays readable.
    /// Keyboard, mouse and gamepad all work out of the box.
    /// </summary>
    public static class GameInput
    {
        public static InputSnapshot Read()
        {
            InputSnapshot input = default;
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null)
            {
                float x = 0f;
                float y = 0f;

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

                if (keyboard.jKey.wasPressedThisFrame) input.AttackPressed = true;
                if (keyboard.spaceKey.wasPressedThisFrame || keyboard.leftShiftKey.wasPressedThisFrame)
                    input.DashPressed = true;
                if (keyboard.eKey.wasPressedThisFrame) input.PowerPressed = true;
                if (keyboard.rKey.wasPressedThisFrame) input.RestartPressed = true;
                if (keyboard.mKey.wasPressedThisFrame) input.MutePressed = true;
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                    input.Upgrade1Pressed = true;
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                    input.Upgrade2Pressed = true;
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                    input.Upgrade3Pressed = true;
                if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
                    input.Upgrade4Pressed = true;
                if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame)
                    input.Upgrade5Pressed = true;
                if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame)
                    input.Upgrade6Pressed = true;
                if (keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame)
                    input.Upgrade7Pressed = true;
                if (keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame)
                    input.InfoPressed = true;
                if (keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame)
                    input.SettingsShortcutPressed = true;
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.spaceKey.wasPressedThisFrame)
                    input.ConfirmPressed = true;
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
                    input.PausePressed = true;
                if (keyboard.fKey.wasPressedThisFrame)
                    input.InteractPressed = true;
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)
                    input.BackPressed = true;

                input.Move = new Vector2(x, y);
            }

            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                    input.Move = stick.sqrMagnitude > input.Move.sqrMagnitude ? stick : input.Move;

                if (gamepad.buttonWest.wasPressedThisFrame) input.AttackPressed = true;
                if (gamepad.buttonEast.wasPressedThisFrame || gamepad.leftShoulder.wasPressedThisFrame)
                    input.DashPressed = true;
                if (gamepad.buttonNorth.wasPressedThisFrame || gamepad.rightTrigger.wasPressedThisFrame)
                    input.PowerPressed = true;
                if (gamepad.startButton.wasPressedThisFrame)
                    input.PausePressed = true;
                if (gamepad.selectButton.wasPressedThisFrame)
                    input.RestartPressed = true;
                if (gamepad.buttonSouth.wasPressedThisFrame)
                    input.ConfirmPressed = true;
                if (gamepad.buttonEast.wasPressedThisFrame)
                    input.BackPressed = true;
            }

            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) input.AttackPressed = true;
                if (mouse.rightButton.wasPressedThisFrame) input.PowerPressed = true;
            }

            if (input.Move.sqrMagnitude > 1f)
                input.Move.Normalize();

            return input;
        }
    }
}

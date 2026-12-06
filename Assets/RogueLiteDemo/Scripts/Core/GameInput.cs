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
                if (gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame)
                    input.RestartPressed = true;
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

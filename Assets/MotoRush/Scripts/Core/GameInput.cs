// =============================================================================
// GameInput.cs
// One place that reads the keyboard and mouse.
// Works with the old Input Manager AND with the new Input System package,
// so the project runs no matter which "Active Input Handling" Unity uses.
// =============================================================================
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace MotoRush.Core
{
    public static class GameInput
    {
        // Mouse movement is multiplied by this so both input systems feel the same.
        private const float NewSystemMouseScale = 0.1f;

        // ---------------------------------------------------------------- driving
        /// <summary>1 when W / Up arrow is held.</summary>
        public static float Throttle => (Held(KeyId.W) || Held(KeyId.Up)) ? 1f : 0f;

        /// <summary>1 when S / Down arrow is held.</summary>
        public static float Brake => (Held(KeyId.S) || Held(KeyId.Down)) ? 1f : 0f;

        /// <summary>-1 for left (A / Left), +1 for right (D / Right).</summary>
        public static float Steer
        {
            get
            {
                float s = 0f;
                if (Held(KeyId.A) || Held(KeyId.Left)) s -= 1f;
                if (Held(KeyId.D) || Held(KeyId.Right)) s += 1f;
                return s;
            }
        }

        public static bool Nitro => Held(KeyId.Space);
        public static bool RespawnPressed => Pressed(KeyId.R);
        public static bool CameraTogglePressed => Pressed(KeyId.C);
        public static bool PausePressed => Pressed(KeyId.Escape) || Pressed(KeyId.P);
        public static bool ConfirmPressed => Pressed(KeyId.Enter);
        public static bool HornClicked => MouseLeftPressed;

        // ------------------------------------------------------------------ mouse
        /// <summary>Mouse movement this frame (x = right, y = up).</summary>
        public static Vector2 MouseDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                if (Mouse.current == null) return Vector2.zero;
                return Mouse.current.delta.ReadValue() * NewSystemMouseScale;
#else
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
            }
        }

        public static bool MouseLeftPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        // ------------------------------------------------------- key abstraction
        private enum KeyId { W, A, S, D, Up, Down, Left, Right, Space, R, C, P, Escape, Enter }

        private static bool Held(KeyId k)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var c = ToControl(k);
            return c != null && c.isPressed;
#else
            return Input.GetKey(ToKeyCode(k)) || (k == KeyId.Enter && Input.GetKey(KeyCode.KeypadEnter));
#endif
        }

        private static bool Pressed(KeyId k)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var c = ToControl(k);
            return c != null && c.wasPressedThisFrame;
#else
            return Input.GetKeyDown(ToKeyCode(k)) || (k == KeyId.Enter && Input.GetKeyDown(KeyCode.KeypadEnter));
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        private static UnityEngine.InputSystem.Controls.KeyControl ToControl(KeyId k)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            switch (k)
            {
                case KeyId.W: return kb.wKey;
                case KeyId.A: return kb.aKey;
                case KeyId.S: return kb.sKey;
                case KeyId.D: return kb.dKey;
                case KeyId.Up: return kb.upArrowKey;
                case KeyId.Down: return kb.downArrowKey;
                case KeyId.Left: return kb.leftArrowKey;
                case KeyId.Right: return kb.rightArrowKey;
                case KeyId.Space: return kb.spaceKey;
                case KeyId.R: return kb.rKey;
                case KeyId.C: return kb.cKey;
                case KeyId.P: return kb.pKey;
                case KeyId.Escape: return kb.escapeKey;
                default: return kb.enterKey;
            }
        }
#else
        private static KeyCode ToKeyCode(KeyId k)
        {
            switch (k)
            {
                case KeyId.W: return KeyCode.W;
                case KeyId.A: return KeyCode.A;
                case KeyId.S: return KeyCode.S;
                case KeyId.D: return KeyCode.D;
                case KeyId.Up: return KeyCode.UpArrow;
                case KeyId.Down: return KeyCode.DownArrow;
                case KeyId.Left: return KeyCode.LeftArrow;
                case KeyId.Right: return KeyCode.RightArrow;
                case KeyId.Space: return KeyCode.Space;
                case KeyId.R: return KeyCode.R;
                case KeyId.C: return KeyCode.C;
                case KeyId.P: return KeyCode.P;
                case KeyId.Escape: return KeyCode.Escape;
                default: return KeyCode.Return;
            }
        }
#endif
    }
}

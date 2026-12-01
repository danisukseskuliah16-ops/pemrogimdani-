using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DaniGame.Core
{
    public static class InputHelper
    {
        public static float GetHorizontalMove()
        {
            float move = 0f;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += 1f;
                return move;
            }
#endif

            try
            {
                move = Input.GetAxisRaw("Horizontal");
            }
            catch
            {
                // Ignored if legacy input is completely disabled in project settings
            }

            return move;
        }

        public static bool IsJumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    return true;
                return false;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsAttackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && (kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)) return true;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            if (kb != null) return false;
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z) || Input.GetMouseButtonDown(0);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsBlockHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && (kb.kKey.isPressed || kb.xKey.isPressed)) return true;
            if (mouse != null && mouse.rightButton.isPressed) return true;
            if (kb != null) return false;
#endif

            try
            {
                return Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.X) || Input.GetMouseButton(1);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsDashSlashPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.lKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.LeftShift);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsWhirlwindPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.qKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.U);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsBladeBeamPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.rKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.I);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsCancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.escapeKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.Escape);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsHelpTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.hKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.H);
            }
            catch
            {
                return false;
            }
        }

        public static float GetScrollDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                return mouse.scroll.ReadValue().y;
            }
#endif

            try
            {
                return Input.mouseScrollDelta.y;
            }
            catch
            {
                return 0f;
            }
        }
    }
}

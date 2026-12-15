using System.Collections.Generic;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DaniGame.Core
{
    public static class InputHelper
    {
        // Virtual Mobile / Touch Control State (updated every frame by GameUIManager before Player updates)
        private static float virtualHorizontal = 0f;
        private static bool virtualBlockHeld = false;
        private static bool virtualJumpQueued = false;
        private static bool virtualAttackQueued = false;
        private static bool virtualDashQueued = false;
        private static bool virtualInteractQueued = false;
        private static bool pointerOverUI = false;
        private static readonly List<Rect> uiHitRects = new List<Rect>();

        public static void ClearUIHitRects() => uiHitRects.Clear();

        public static void RegisterUIHitRect(Rect guiRect)
        {
            uiHitRects.Add(guiRect);
        }

        public static void SetVirtualState(float horizontal, bool blockHeld, bool pointerOnUI)
        {
            virtualHorizontal = Mathf.Clamp(horizontal, -1f, 1f);
            virtualBlockHeld = blockHeld;
            pointerOverUI = pointerOnUI;
        }

        public static void QueueVirtualJump() => virtualJumpQueued = true;
        public static void QueueVirtualAttack() => virtualAttackQueued = true;
        public static void QueueVirtualDash() => virtualDashQueued = true;
        public static void QueueVirtualInteract() => virtualInteractQueued = true;

        public static bool IsScreenPosOverUI(Vector2 screenPos)
        {
            float guiY = Screen.height - screenPos.y;
            Vector2 guiPos = new Vector2(screenPos.x, guiY);
            for (int i = 0; i < uiHitRects.Count; i++)
            {
                if (uiHitRects[i].Contains(guiPos)) return true;
            }
            return false;
        }

        public static float GetHorizontalMove()
        {
            float move = 0f;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += 1f;
            }
            else
#endif
            {
                try
                {
                    move = Input.GetAxisRaw("Horizontal");
                }
                catch
                {
                    // Ignored if legacy input is disabled
                }
            }

            if (Mathf.Abs(virtualHorizontal) > 0.05f)
            {
                move = virtualHorizontal;
            }

            return Mathf.Clamp(move, -1f, 1f);
        }

        public static bool IsJumpPressed()
        {
            if (virtualJumpQueued)
            {
                virtualJumpQueued = false;
                return true;
            }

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
            if (virtualAttackQueued)
            {
                virtualAttackQueued = false;
                return true;
            }

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && (kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)) return true;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !pointerOverUI)
            {
                if (!IsScreenPosOverUI(mouse.position.ReadValue())) return true;
            }
            if (kb != null) return false;
#endif

            try
            {
                if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z)) return true;
                if (Input.GetMouseButtonDown(0) && !pointerOverUI && !IsScreenPosOverUI(Input.mousePosition)) return true;
                return false;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsBlockHeld()
        {
            if (virtualBlockHeld) return true;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && (kb.kKey.isPressed || kb.xKey.isPressed)) return true;
            if (mouse != null && mouse.rightButton.isPressed && !pointerOverUI) return true;
            if (kb != null) return false;
#endif

            try
            {
                return Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.X) || (Input.GetMouseButton(1) && !pointerOverUI);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsDashSlashPressed()
        {
            if (virtualDashQueued)
            {
                virtualDashQueued = false;
                return true;
            }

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
            if (virtualInteractQueued)
            {
                virtualInteractQueued = false;
                return true;
            }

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

        public static bool IsTeamMenuPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.tKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame;
            }
#endif

            try
            {
                return Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Tab);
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

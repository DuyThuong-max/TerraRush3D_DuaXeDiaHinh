using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TerraRush
{
    public static class TerraInput
    {
        public static float Throttle()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                float trig = gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
                if (Mathf.Abs(trig) > Mathf.Abs(v)) v = trig;
            }
#else
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
#endif
            return Mathf.Clamp(v, -1f, 1f);
        }

        public static float Steer()
        {
            float h = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                float sx = gp.leftStick.x.ReadValue();
                if (Mathf.Abs(sx) > Mathf.Abs(h)) h = sx;
            }
#else
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
#endif
            return Mathf.Clamp(h, -1f, 1f);
        }

        public static bool HandbrakeHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.spaceKey.isPressed;
#else
            return Input.GetKey(KeyCode.Space);
#endif
        }

        public static bool TurboHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        public static bool SkillTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.qKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E);
#endif
        }

        public static bool RespawnTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        public static bool CameraSwitchTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.cKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.C);
#endif
        }

        public static bool EscapeTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        public static bool LeftTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
#endif
        }

        public static bool RightTriggered()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
#endif
        }

        public static Vector2 MouseDragDelta(out bool dragging, out float scroll)
        {
            dragging = false;
            scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            var ms = Mouse.current;
            if (ms != null)
            {
                dragging = ms.rightButton.isPressed || ms.middleButton.isPressed;
                scroll = ms.scroll.ReadValue().y * 0.01f;
                return ms.delta.ReadValue();
            }
            return Vector2.zero;
#else
            dragging = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            scroll = Input.mouseScrollDelta.y;
            return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
#endif
        }

        public static bool LeftClickDown(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            var ms = Mouse.current;
            if (ms != null)
            {
                screenPos = ms.position.ReadValue();
                return ms.leftButton.wasPressedThisFrame;
            }
            screenPos = Vector2.zero;
            return false;
#else
            screenPos = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#endif
        }
    }
}

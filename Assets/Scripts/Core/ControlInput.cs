using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LetThemEat.Core
{
    /// <summary>
    /// Zero-setup dual-backend input helper supporting:
    /// - Legacy Input Manager (default; optional gamepad axes guarded with cached try/catch)
    /// - New Input System (#if ENABLE_INPUT_SYSTEM — both "Both" and "Input System Only" modes)
    /// - Debug FakeGamepadState override for automated testing
    ///
    /// Non-conflicting Xbox Gamepad map:
    /// - LS: Move | RS: Aim | RT: Fire (> triggerThreshold)
    /// - A (0): Hop | B (1): Slide | X (2): Interact [F] | Y (3): Toggle Manual Auto-Fire
    /// - LB (4) / RB (5): Rotate Camera | Back/View (6): Toggle Auto/Manual | Start (7): Pause
    /// </summary>
    public static class ControlInput
    {
        public static Vector2 MoveAxes { get; private set; }
        public static Vector2 RightStick { get; private set; }
        public static bool RightStickDeflected { get; private set; }
        public static float RightTrigger { get; private set; }
        public static bool RightTriggerHeld { get; private set; }
        public static Vector2 ArrowAxes { get; private set; }
        public static bool ArrowAiming { get; private set; }
        public static bool MouseFireHeld { get; private set; }
        public static bool MouseRightHeld { get; private set; }
        public static Vector2 MousePosition { get; private set; }
        public static float MouseDeltaX { get; private set; }
        public static float MouseDeltaY { get; private set; }
        public static bool MouseMoved { get; private set; }
        public static float CameraRotate { get; private set; }

        public static bool HopDown { get; private set; }
        public static bool SlideHeld { get; private set; }
        public static bool InteractDown { get; private set; }
        public static bool ToggleAimModeDown { get; private set; }
        public static bool ToggleAutoFireDown { get; private set; }
        public static bool PauseDown { get; private set; }
        public static bool DraftKey1Down { get; private set; }
        public static bool DraftKey2Down { get; private set; }
        public static bool DraftKey3Down { get; private set; }
        public static bool DraftRerollDown { get; private set; }
        public static bool DraftBanishDown { get; private set; }
        public static bool ToggleMusicDown { get; private set; }

        public static bool HasFakeGamepad => _fakeGamepad.HasValue;

        private static FakeGamepadState? _fakeGamepad;
        private static FakeGamepadState _prevFakeGamepad;
        private static Vector2 _prevMousePos;
        private static bool _hasPrevMousePos;
        private static int _lastPollFrame = -1;

#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
        // Cached axis probes so missing legacy InputManager axes are only caught once (zero per-frame exception cost)
        private static readonly Dictionary<string, bool> _axisAvailable = new Dictionary<string, bool>(16);
#endif

#if !ENABLE_INPUT_SYSTEM
        private static readonly string[] RightStickXAxes = { "RightStickX", "JoyRightX", "Axis 4", "JoystickAxis4" };
        private static readonly string[] RightStickYAxes = { "RightStickY", "JoyRightY", "Axis 5", "JoystickAxis5" };
        private static readonly string[] RightTriggerAxes = { "RightTrigger", "RT", "FireRT", "Axis 10", "JoystickAxis10" };
        private static readonly string[] LeftStickXAxes = { "LeftStickX", "JoyLeftX" };
        private static readonly string[] LeftStickYAxes = { "LeftStickY", "JoyLeftY" };
#endif

        public static void SetFakeGamepad(FakeGamepadState? state)
        {
            if (!state.HasValue)
            {
                _fakeGamepad = null;
                _prevFakeGamepad = default;
            }
            else
            {
                _fakeGamepad = state;
            }
        }

        public static void Poll(ControlConfig cfg)
        {
            if (_lastPollFrame == Time.frameCount) return;
            _lastPollFrame = Time.frameCount;

            float deadzone = cfg != null ? Mathf.Clamp(cfg.aimDeadzone, 0.05f, 0.9f) : 0.25f;
            float trigThresh = cfg != null ? Mathf.Clamp(cfg.triggerThreshold, 0.05f, 0.95f) : 0.3f;

            // --- Keyboard & Mouse ---
            float kbMoveX = 0f;
            float kbMoveY = 0f;
            float arrowX = 0f;
            float arrowY = 0f;
            bool mouseFire = false;
            bool mouseRight = false;
            Vector2 mousePos = _prevMousePos;
            float mouseDeltaX = 0f;
            float mouseDeltaY = 0f;
            float camRot = 0f;
            bool hopDown = false;
            bool slideHeld = false;
            bool interactDown = false;
            bool toggleModeDown = false;
            bool toggleAutoFireDown = false;
            bool pauseDown = false;
            bool draft1 = false;
            bool draft2 = false;
            bool draft3 = false;
            bool draftReroll = false;
            bool draftBanish = false;
            bool toggleMusic = false;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = Keyboard.current;
            if (kb != null)
            {
                kbMoveX = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                kbMoveY = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                arrowX = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                arrowY = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
                if (kb.qKey.isPressed) camRot -= 1f;
                if (kb.eKey.isPressed) camRot += 1f;
                hopDown = kb.spaceKey.wasPressedThisFrame;
                slideHeld = kb.leftCtrlKey.isPressed || kb.leftShiftKey.isPressed;
                interactDown = kb.fKey.wasPressedThisFrame;
                toggleModeDown = kb.tKey.wasPressedThisFrame;
                toggleAutoFireDown = kb.yKey.wasPressedThisFrame;
                pauseDown = kb.escapeKey.wasPressedThisFrame;
                draft1 = kb.digit1Key.wasPressedThisFrame;
                draft2 = kb.digit2Key.wasPressedThisFrame;
                draft3 = kb.digit3Key.wasPressedThisFrame;
                draftReroll = kb.rKey.wasPressedThisFrame;
                draftBanish = kb.bKey.wasPressedThisFrame;
                toggleMusic = kb.mKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                mouseFire = mouse.leftButton.isPressed;
                mouseRight = mouse.rightButton.isPressed;
                mousePos = mouse.position.ReadValue();
                Vector2 mDelta = mouse.delta.ReadValue();
                mouseDeltaX = mDelta.x * 0.12f;
                mouseDeltaY = mDelta.y * 0.12f;
            }
#else
            kbMoveX = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            kbMoveY = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            arrowX = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            arrowY = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            if (Input.GetKey(KeyCode.Q)) camRot -= 1f;
            if (Input.GetKey(KeyCode.E)) camRot += 1f;

            mouseFire = Input.GetMouseButton(0);
            mouseRight = Input.GetMouseButton(1);
            mousePos = Input.mousePosition;
            if (TryReadAxis("Mouse X", out float mx)) mouseDeltaX = mx;
            if (TryReadAxis("Mouse Y", out float my)) mouseDeltaY = my;

            hopDown = Input.GetKeyDown(KeyCode.Space);
            slideHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftShift);
            interactDown = Input.GetKeyDown(KeyCode.F);
            toggleModeDown = Input.GetKeyDown(KeyCode.T);
            toggleAutoFireDown = Input.GetKeyDown(KeyCode.Y);
            pauseDown = Input.GetKeyDown(KeyCode.Escape);
            draft1 = Input.GetKeyDown(KeyCode.Alpha1);
            draft2 = Input.GetKeyDown(KeyCode.Alpha2);
            draft3 = Input.GetKeyDown(KeyCode.Alpha3);
            draftReroll = Input.GetKeyDown(KeyCode.R);
            draftBanish = Input.GetKeyDown(KeyCode.B);
            toggleMusic = Input.GetKeyDown(KeyCode.M);
#endif

            bool anyWasd = Mathf.Abs(kbMoveX) > 0.01f || Mathf.Abs(kbMoveY) > 0.01f;
            ArrowAxes = new Vector2(arrowX, arrowY);
            ArrowAiming = Mathf.Abs(arrowX) > 0.1f || Mathf.Abs(arrowY) > 0.1f;

            bool mouseMoved = _hasPrevMousePos && ((mousePos - _prevMousePos).sqrMagnitude > 2.25f || Mathf.Abs(mouseDeltaX) > 0.001f || Mathf.Abs(mouseDeltaY) > 0.001f);
            _prevMousePos = mousePos;
            _hasPrevMousePos = true;

            MouseFireHeld = mouseFire;
            MouseRightHeld = mouseRight;
            MousePosition = mousePos;
            MouseDeltaX = mouseDeltaX;
            MouseDeltaY = mouseDeltaY;
            MouseMoved = mouseMoved;

            // --- Gamepad (Fake override -> New Input System -> Legacy Input Manager fallback) ---
            Vector2 gpLeft = Vector2.zero;
            Vector2 gpRight = Vector2.zero;
            float gpRT = 0f;

            if (_fakeGamepad.HasValue)
            {
                var fg = _fakeGamepad.Value;
                gpLeft = fg.LeftStick;
                gpRight = fg.RightStick;
                gpRT = Mathf.Clamp01(fg.RightTrigger);

                if (fg.ButtonA && !_prevFakeGamepad.ButtonA) hopDown = true;
                if (fg.ButtonB) slideHeld = true;
                if (fg.ButtonX && !_prevFakeGamepad.ButtonX) interactDown = true;
                if (fg.ButtonY && !_prevFakeGamepad.ButtonY) toggleAutoFireDown = true;
                if (fg.ButtonBack && !_prevFakeGamepad.ButtonBack) toggleModeDown = true;
                if (fg.ButtonStart && !_prevFakeGamepad.ButtonStart) pauseDown = true;
                if (fg.LeftBumper) camRot -= 1f;
                if (fg.RightBumper) camRot += 1f;

                _prevFakeGamepad = fg;
            }
            else
            {
#if ENABLE_INPUT_SYSTEM
                var gp = Gamepad.current;
                if (gp != null)
                {
                    gpLeft = gp.leftStick.ReadValue();
                    gpRight = gp.rightStick.ReadValue();
                    gpRT = gp.rightTrigger.ReadValue();

                    if (gp.buttonSouth.wasPressedThisFrame) hopDown = true;
                    if (gp.buttonEast.isPressed) slideHeld = true;
                    if (gp.buttonWest.wasPressedThisFrame) interactDown = true;
                    if (gp.buttonNorth.wasPressedThisFrame) toggleAutoFireDown = true;
                    if (gp.selectButton.wasPressedThisFrame) toggleModeDown = true;
                    if (gp.startButton.wasPressedThisFrame) pauseDown = true;
                    if (gp.leftShoulder.isPressed) camRot -= 1f;
                    if (gp.rightShoulder.isPressed) camRot += 1f;
                }
#else
                PollLegacyGamepad(
                    anyWasd,
                    ArrowAiming,
                    ref gpLeft,
                    ref gpRight,
                    ref gpRT,
                    ref camRot,
                    ref hopDown,
                    ref slideHeld,
                    ref interactDown,
                    ref toggleModeDown,
                    ref toggleAutoFireDown,
                    ref pauseDown);
#endif
            }

            // Apply deadzones
            if (gpLeft.magnitude < deadzone * 0.8f) gpLeft = Vector2.zero;
            bool rsDeflected = gpRight.magnitude >= deadzone;
            if (!rsDeflected) gpRight = Vector2.zero;

            Vector2 combinedMove = new Vector2(kbMoveX, kbMoveY) + gpLeft;
            if (combinedMove.sqrMagnitude > 1f) combinedMove.Normalize();

            MoveAxes = combinedMove;
            RightStick = gpRight;
            RightStickDeflected = rsDeflected;
            RightTrigger = Mathf.Clamp01(gpRT);
            RightTriggerHeld = RightTrigger > trigThresh;
            CameraRotate = Mathf.Clamp(camRot, -1f, 1f);

            HopDown = hopDown;
            SlideHeld = slideHeld;
            InteractDown = interactDown;
            ToggleAimModeDown = toggleModeDown;
            ToggleAutoFireDown = toggleAutoFireDown;
            PauseDown = pauseDown;
            DraftKey1Down = draft1;
            DraftKey2Down = draft2;
            DraftKey3Down = draft3;
            DraftRerollDown = draftReroll;
            DraftBanishDown = draftBanish;
            ToggleMusicDown = toggleMusic;
        }

#if !ENABLE_INPUT_SYSTEM
        private static void PollLegacyGamepad(
            bool anyWasd,
            bool arrowAiming,
            ref Vector2 gpLeft,
            ref Vector2 gpRight,
            ref float gpRT,
            ref float camRot,
            ref bool hopDown,
            ref bool slideHeld,
            ref bool interactDown,
            ref bool toggleModeDown,
            ref bool toggleAutoFireDown,
            ref bool pauseDown)
        {
            // Buttons (standard Xbox mapping in Unity legacy Input Manager — never throws)
            if (Input.GetKeyDown(KeyCode.JoystickButton0)) hopDown = true;            // A
            if (Input.GetKey(KeyCode.JoystickButton1)) slideHeld = true;              // B
            if (Input.GetKeyDown(KeyCode.JoystickButton2)) interactDown = true;       // X
            if (Input.GetKeyDown(KeyCode.JoystickButton3)) toggleAutoFireDown = true; // Y
            if (Input.GetKey(KeyCode.JoystickButton4)) camRot -= 1f;                  // LB
            if (Input.GetKey(KeyCode.JoystickButton5)) camRot += 1f;                  // RB
            if (Input.GetKeyDown(KeyCode.JoystickButton6)) toggleModeDown = true;     // Back/View
            if (Input.GetKeyDown(KeyCode.JoystickButton7)) pauseDown = true;          // Start

            // Left stick: prefer dedicated axes if configured, else default Horizontal/Vertical ONLY when no WASD/Arrows are held
            if (TryReadFirstAvailableAxis(LeftStickXAxes, out float lx) &&
                TryReadFirstAvailableAxis(LeftStickYAxes, out float ly))
            {
                gpLeft = new Vector2(lx, ly);
            }
            else if (!anyWasd && !arrowAiming && HasConnectedLegacyJoystick())
            {
                if (TryReadAxis("Horizontal", out float hx) && TryReadAxis("Vertical", out float vy))
                {
                    gpLeft = new Vector2(hx, vy);
                }
            }

            // Right stick (guarded; safely returns 0 if custom axes aren't configured in InputManager.asset)
            if (TryReadFirstAvailableAxis(RightStickXAxes, out float rx) &&
                TryReadFirstAvailableAxis(RightStickYAxes, out float ry))
            {
                // Unity legacy Y-axis on right stick is commonly inverted (-1 up); normalize to +Y forward
                gpRight = new Vector2(rx, -ry);
            }

            // Right trigger (guarded; safely returns 0 if custom axis isn't configured)
            if (TryReadFirstAvailableAxis(RightTriggerAxes, out float rt))
            {
                gpRT = Mathf.Clamp01(rt);
            }
        }

        private static bool HasConnectedLegacyJoystick()
        {
            try
            {
                string[] names = Input.GetJoystickNames();
                if (names == null) return false;
                for (int i = 0; i < names.Length; i++)
                {
                    if (!string.IsNullOrEmpty(names[i])) return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
            return false;
        }

        private static bool TryReadFirstAvailableAxis(string[] candidates, out float value)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (TryReadAxis(candidates[i], out value)) return true;
            }
            value = 0f;
            return false;
        }
#endif

#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
        private static bool TryReadAxis(string axisName, out float value)
        {
            if (_axisAvailable.TryGetValue(axisName, out bool ok))
            {
                if (!ok)
                {
                    value = 0f;
                    return false;
                }
                value = Input.GetAxisRaw(axisName);
                return true;
            }

            try
            {
                value = Input.GetAxisRaw(axisName);
                _axisAvailable[axisName] = true;
                return true;
            }
            catch (ArgumentException)
            {
                _axisAvailable[axisName] = false;
                value = 0f;
                return false;
            }
        }
#endif
    }
}

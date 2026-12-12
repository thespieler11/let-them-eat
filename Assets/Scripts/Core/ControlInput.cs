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
        public static bool ToggleCoopDown { get; private set; }

        // Local 2-Player Couch Co-op P2 inputs (Gamepad #2 or IJKL/U/O/H keyboard fallback; strictly NO draft/menu choices!)
        public static Vector2 P2MoveAxes { get; private set; }
        public static Vector2 P2RightStick { get; private set; }
        public static bool P2RightStickDeflected { get; private set; }
        public static float P2RightTrigger { get; private set; }
        public static bool P2RightTriggerHeld { get; private set; }
        public static bool P2HopDown { get; private set; }
        public static bool P2SlideHeld { get; private set; }
        public static bool P2InteractDown { get; private set; }
        public static bool P2JoinPressed { get; private set; }

        /// <summary>
        /// When 2P Co-op is enabled and only 1 physical gamepad is attached, routes that gamepad to P2
        /// so P1 plays on Keyboard+Mouse while P2 plays on Gamepad #1 seamlessly!
        /// Always false in Solo mode.
        /// </summary>
        public static bool RouteSingleGamepadToP2 { get; set; }

        public static bool HasFakeGamepad => _fakeGamepad.HasValue;
        public static bool HasFakeP2Gamepad => _fakeP2Gamepad.HasValue;
        public static bool LastInputWasGamepad { get; private set; }

        private static FakeGamepadState? _fakeGamepad;
        private static FakeGamepadState _prevFakeGamepad;
        private static FakeGamepadState? _fakeP2Gamepad;
        private static FakeGamepadState _prevFakeP2Gamepad;
        private static Vector2 _prevMousePos;
        private static bool _hasPrevMousePos;
        private static int _lastPollFrame = -1;

        public static string CurrentGlyphMode { get; set; } = MetaProgression.GlyphModeAuto;

        public static string ResolveActiveGlyphMode(string settingMode = null)
        {
            string effective = string.IsNullOrEmpty(settingMode) ? CurrentGlyphMode : settingMode;
            string norm = MetaProgression.NormalizeInputGlyphMode(effective);
            if (norm == MetaProgression.GlyphModeGamepad) return MetaProgression.GlyphModeGamepad;
            if (norm == MetaProgression.GlyphModeKbm) return MetaProgression.GlyphModeKbm;
            return LastInputWasGamepad ? MetaProgression.GlyphModeGamepad : MetaProgression.GlyphModeKbm;
        }

        public static string GetActionGlyph(string action, string settingMode = null)
        {
            bool useGamepad = ResolveActiveGlyphMode(settingMode) == MetaProgression.GlyphModeGamepad;
            string key = string.IsNullOrEmpty(action) ? "" : action.Trim().ToLowerInvariant();
            switch (key)
            {
                case "interact":
                case "f":
                    return useGamepad ? "[X]" : "[F]";
                case "hop":
                case "jump":
                case "space":
                    return useGamepad ? "[A]" : "[SPACE]";
                case "slide":
                case "shift":
                    return useGamepad ? "[B]" : "[SHIFT]";
                case "reroll":
                case "r":
                    return useGamepad ? "[Y]" : "[R]";
                case "banish":
                case "b":
                    return useGamepad ? "[RB]" : "[B]";
                case "e":
                case "cam_left":
                case "q":
                    return useGamepad ? "[LB]" : (key == "q" ? "[Q]" : "[E]");
                case "cam_right":
                    return useGamepad ? "[RB]" : "[E]";
                case "pause":
                case "esc":
                case "back":
                    return useGamepad ? "[MENU]" : "[ESC]";
                case "aim":
                case "t":
                    return useGamepad ? "[VIEW]" : "[T]";
                case "autofire":
                case "y":
                    return useGamepad ? "[Y]" : "[Y]";
                case "music":
                case "m":
                    return useGamepad ? "[M]" : "[M]";
                case "coop":
                case "f2":
                    return useGamepad ? "[P2 A]" : "[F2]";
                case "move":
                case "wasd":
                    return useGamepad ? "LS" : "WASD";
                default:
                    return useGamepad ? "[X]" : "[F]";
            }
        }

#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
        // Cached axis probes so missing legacy InputManager axes are only caught once (zero per-frame exception cost)
        private static readonly Dictionary<string, bool> _axisAvailable = new Dictionary<string, bool>(24);
#endif

#if !ENABLE_INPUT_SYSTEM
        private static readonly string[] RightStickXAxes = { "RightStickX", "JoyRightX", "Axis 4", "JoystickAxis4" };
        private static readonly string[] RightStickYAxes = { "RightStickY", "JoyRightY", "Axis 5", "JoystickAxis5" };
        private static readonly string[] RightTriggerAxes = { "RightTrigger", "RT", "FireRT", "Axis 10", "JoystickAxis10" };
        private static readonly string[] LeftStickXAxes = { "LeftStickX", "JoyLeftX" };
        private static readonly string[] LeftStickYAxes = { "LeftStickY", "JoyLeftY" };

        private static readonly string[] P2LeftStickXAxes = { "P2Horizontal", "Joy2LeftX", "P2LeftStickX" };
        private static readonly string[] P2LeftStickYAxes = { "P2Vertical", "Joy2LeftY", "P2LeftStickY" };
        private static readonly string[] P2RightStickXAxes = { "P2RightStickX", "Joy2RightX" };
        private static readonly string[] P2RightStickYAxes = { "P2RightStickY", "Joy2RightY" };
        private static readonly string[] P2RightTriggerAxes = { "P2RightTrigger", "Joy2RT", "P2RT" };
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

        public static void SetFakeP2Gamepad(FakeGamepadState? state)
        {
            if (!state.HasValue)
            {
                _fakeP2Gamepad = null;
                _prevFakeP2Gamepad = default;
            }
            else
            {
                _fakeP2Gamepad = state;
            }
        }

        public static void Poll(ControlConfig cfg)
        {
            if (_lastPollFrame == Time.frameCount) return;
            _lastPollFrame = Time.frameCount;

            float deadzone = cfg != null ? Mathf.Clamp(cfg.aimDeadzone, 0.05f, 0.9f) : 0.25f;
            float trigThresh = cfg != null ? Mathf.Clamp(cfg.triggerThreshold, 0.05f, 0.95f) : 0.3f;

            // --- Keyboard & Mouse (P1 + P2 IJKL/U/O/H test fallback + [F2] Co-op toggle) ---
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
            bool toggleCoop = false;

            float p2KbX = 0f;
            float p2KbY = 0f;
            bool p2HopDown = false;
            bool p2SlideHeld = false;
            bool p2InteractDown = false;
            bool p2ManualFireKb = false;
            bool p2JoinPressed = false;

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
                toggleCoop = kb.f2Key.wasPressedThisFrame;

                // P2 keyboard testing fallback: IJKL move, U hop, O slide, H interact/revive, P/N fire ahead
                p2KbX = (kb.lKey.isPressed ? 1f : 0f) - (kb.jKey.isPressed ? 1f : 0f);
                p2KbY = (kb.iKey.isPressed ? 1f : 0f) - (kb.kKey.isPressed ? 1f : 0f);
                p2HopDown = kb.uKey.wasPressedThisFrame;
                p2SlideHeld = kb.oKey.isPressed;
                p2InteractDown = kb.hKey.wasPressedThisFrame;
                p2ManualFireKb = kb.pKey.isPressed || kb.nKey.isPressed;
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
            toggleCoop = Input.GetKeyDown(KeyCode.F2);

            // P2 keyboard testing fallback: IJKL move, U hop, O slide, H interact/revive, P/N fire ahead
            p2KbX = (Input.GetKey(KeyCode.L) ? 1f : 0f) - (Input.GetKey(KeyCode.J) ? 1f : 0f);
            p2KbY = (Input.GetKey(KeyCode.I) ? 1f : 0f) - (Input.GetKey(KeyCode.K) ? 1f : 0f);
            p2HopDown = Input.GetKeyDown(KeyCode.U);
            p2SlideHeld = Input.GetKey(KeyCode.O);
            p2InteractDown = Input.GetKeyDown(KeyCode.H);
            p2ManualFireKb = Input.GetKey(KeyCode.P) || Input.GetKey(KeyCode.N);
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

            bool anyKbmThisFrame = anyWasd || ArrowAiming || mouseFire || mouseRight || mouseMoved ||
                                   hopDown || slideHeld || interactDown || toggleModeDown || toggleAutoFireDown ||
                                   pauseDown || draft1 || draft2 || draft3 || draftReroll || draftBanish ||
                                   toggleMusic || toggleCoop || Mathf.Abs(camRot) > 0.01f;

            // --- P1 Gamepad (Fake override -> New Input System -> Legacy Input Manager fallback) ---
            Vector2 gpLeft = Vector2.zero;
            Vector2 gpRight = Vector2.zero;
            float gpRT = 0f;
            bool gpBtnThisFrame = false;

            // --- P2 Gamepad (Gamepad #2, or single Gamepad when RouteSingleGamepadToP2 is true in 2P Co-op) ---
            Vector2 p2GpLeft = Vector2.zero;
            Vector2 p2GpRight = Vector2.zero;
            float p2GpRT = 0f;

            if (_fakeGamepad.HasValue)
            {
                var fg = _fakeGamepad.Value;
                gpLeft = fg.LeftStick;
                gpRight = fg.RightStick;
                gpRT = Mathf.Clamp01(fg.RightTrigger);

                if (fg.ButtonA && !_prevFakeGamepad.ButtonA) { hopDown = true; gpBtnThisFrame = true; }
                if (fg.ButtonB) { slideHeld = true; gpBtnThisFrame = true; }
                if (fg.ButtonX && !_prevFakeGamepad.ButtonX) { interactDown = true; gpBtnThisFrame = true; }
                if (fg.ButtonY && !_prevFakeGamepad.ButtonY) { toggleAutoFireDown = true; draftReroll = true; gpBtnThisFrame = true; }
                if (fg.ButtonBack && !_prevFakeGamepad.ButtonBack) { toggleModeDown = true; gpBtnThisFrame = true; }
                if (fg.ButtonStart && !_prevFakeGamepad.ButtonStart) { pauseDown = true; gpBtnThisFrame = true; }
                if (fg.LeftBumper) { camRot -= 1f; gpBtnThisFrame = true; }
                if (fg.RightBumper)
                {
                    camRot += 1f;
                    gpBtnThisFrame = true;
                    if (!_prevFakeGamepad.RightBumper) draftBanish = true;
                }

                _prevFakeGamepad = fg;
            }
            else
            {
#if ENABLE_INPUT_SYSTEM
                var pads = Gamepad.all;
                Gamepad p1Pad = null;
                if (pads.Count >= 2)
                {
                    p1Pad = pads[0];
                }
                else if (pads.Count == 1 && !RouteSingleGamepadToP2)
                {
                    p1Pad = pads[0];
                }
                else if (pads.Count == 0 && !RouteSingleGamepadToP2)
                {
                    p1Pad = Gamepad.current;
                }

                if (p1Pad != null)
                {
                    gpLeft = p1Pad.leftStick.ReadValue();
                    gpRight = p1Pad.rightStick.ReadValue();
                    gpRT = p1Pad.rightTrigger.ReadValue();

                    if (p1Pad.buttonSouth.wasPressedThisFrame) { hopDown = true; gpBtnThisFrame = true; }
                    if (p1Pad.buttonEast.isPressed) { slideHeld = true; gpBtnThisFrame = true; }
                    if (p1Pad.buttonWest.wasPressedThisFrame) { interactDown = true; gpBtnThisFrame = true; }
                    if (p1Pad.buttonNorth.wasPressedThisFrame) { toggleAutoFireDown = true; draftReroll = true; gpBtnThisFrame = true; }
                    if (p1Pad.selectButton.wasPressedThisFrame) { toggleModeDown = true; gpBtnThisFrame = true; }
                    if (p1Pad.startButton.wasPressedThisFrame) { pauseDown = true; gpBtnThisFrame = true; }
                    if (p1Pad.leftShoulder.isPressed) { camRot -= 1f; gpBtnThisFrame = true; }
                    if (p1Pad.rightShoulder.isPressed) { camRot += 1f; gpBtnThisFrame = true; }
                    if (p1Pad.rightShoulder.wasPressedThisFrame) { draftBanish = true; gpBtnThisFrame = true; }
                }
#else
                bool preHop = hopDown, preSlide = slideHeld, preInt = interactDown, preMode = toggleModeDown, preAuto = toggleAutoFireDown, prePause = pauseDown;
                float preCam = camRot;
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
                    ref pauseDown,
                    ref draftReroll,
                    ref draftBanish);
                if (hopDown != preHop || slideHeld != preSlide || interactDown != preInt ||
                    toggleModeDown != preMode || toggleAutoFireDown != preAuto || pauseDown != prePause ||
                    Mathf.Abs(camRot - preCam) > 0.01f)
                {
                    gpBtnThisFrame = true;
                }
#endif
            }

            if (_fakeP2Gamepad.HasValue)
            {
                var fg2 = _fakeP2Gamepad.Value;
                p2GpLeft = fg2.LeftStick;
                p2GpRight = fg2.RightStick;
                p2GpRT = Mathf.Clamp01(fg2.RightTrigger);
                if (fg2.ButtonA && !_prevFakeP2Gamepad.ButtonA)
                {
                    p2HopDown = true;
                    p2JoinPressed = true;
                }
                if (fg2.ButtonB) p2SlideHeld = true;
                if (fg2.ButtonX && !_prevFakeP2Gamepad.ButtonX) p2InteractDown = true;
                if (fg2.ButtonStart && !_prevFakeP2Gamepad.ButtonStart) p2JoinPressed = true;
                _prevFakeP2Gamepad = fg2;
            }
            else
            {
#if ENABLE_INPUT_SYSTEM
                var pads = Gamepad.all;
                Gamepad p2Pad = null;
                if (pads.Count >= 2)
                {
                    p2Pad = pads[1];
                }
                else if (pads.Count == 1 && RouteSingleGamepadToP2)
                {
                    p2Pad = pads[0];
                }

                if (p2Pad != null)
                {
                    p2GpLeft = p2Pad.leftStick.ReadValue();
                    p2GpRight = p2Pad.rightStick.ReadValue();
                    p2GpRT = p2Pad.rightTrigger.ReadValue();
                    if (p2Pad.buttonSouth.wasPressedThisFrame)
                    {
                        p2HopDown = true;
                        p2JoinPressed = true;
                    }
                    if (p2Pad.buttonEast.isPressed) p2SlideHeld = true;
                    if (p2Pad.buttonWest.wasPressedThisFrame) p2InteractDown = true;
                    if (p2Pad.startButton.wasPressedThisFrame) p2JoinPressed = true;
                }
#else
                PollLegacyP2Gamepad(
                    ref p2GpLeft,
                    ref p2GpRight,
                    ref p2GpRT,
                    ref p2HopDown,
                    ref p2SlideHeld,
                    ref p2InteractDown,
                    ref p2JoinPressed);
#endif
            }

            // Apply deadzones (P1)
            if (gpLeft.magnitude < deadzone * 0.8f) gpLeft = Vector2.zero;
            bool rsDeflected = gpRight.magnitude >= deadzone;
            if (!rsDeflected) gpRight = Vector2.zero;

            bool anyGamepadThisFrame = gpBtnThisFrame || gpLeft.sqrMagnitude > 0.01f || rsDeflected || gpRT > trigThresh;
            if (anyGamepadThisFrame)
            {
                LastInputWasGamepad = true;
            }
            else if (anyKbmThisFrame)
            {
                LastInputWasGamepad = false;
            }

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
            ToggleCoopDown = toggleCoop;

            // Apply deadzones (P2)
            if (p2GpLeft.magnitude < deadzone * 0.8f) p2GpLeft = Vector2.zero;
            bool p2RsDeflected = p2GpRight.magnitude >= deadzone;
            if (!p2RsDeflected) p2GpRight = Vector2.zero;

            Vector2 p2CombinedMove = new Vector2(p2KbX, p2KbY) + p2GpLeft;
            if (p2CombinedMove.sqrMagnitude > 1f) p2CombinedMove.Normalize();

            P2MoveAxes = p2CombinedMove;
            P2RightStick = p2GpRight;
            P2RightStickDeflected = p2RsDeflected;
            P2RightTrigger = Mathf.Clamp01(p2ManualFireKb ? 1f : p2GpRT);
            P2RightTriggerHeld = p2ManualFireKb || (P2RightTrigger > trigThresh);
            P2HopDown = p2HopDown;
            P2SlideHeld = p2SlideHeld;
            P2InteractDown = p2InteractDown;
            P2JoinPressed = p2JoinPressed;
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
            ref bool pauseDown,
            ref bool draftReroll,
            ref bool draftBanish)
        {
            // Buttons (standard Xbox mapping in Unity legacy Input Manager — never throws)
            if (Input.GetKeyDown(KeyCode.Joystick1Button0)) hopDown = true;            // A
            if (Input.GetKey(KeyCode.Joystick1Button1)) slideHeld = true;              // B
            if (Input.GetKeyDown(KeyCode.Joystick1Button2)) interactDown = true;       // X
            if (Input.GetKeyDown(KeyCode.Joystick1Button3)) { toggleAutoFireDown = true; draftReroll = true; } // Y
            if (Input.GetKey(KeyCode.Joystick1Button4)) camRot -= 1f;                  // LB
            if (Input.GetKey(KeyCode.Joystick1Button5)) camRot += 1f;                  // RB
            if (Input.GetKeyDown(KeyCode.Joystick1Button5)) draftBanish = true;        // RB tap
            if (Input.GetKeyDown(KeyCode.Joystick1Button6)) toggleModeDown = true;     // Back/View
            if (Input.GetKeyDown(KeyCode.Joystick1Button7)) pauseDown = true;          // Start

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

        private static void PollLegacyP2Gamepad(
            ref Vector2 gpLeft,
            ref Vector2 gpRight,
            ref float gpRT,
            ref bool hopDown,
            ref bool slideHeld,
            ref bool interactDown,
            ref bool joinPressed)
        {
            // Joystick #2 buttons (never throws in Legacy Input Manager)
            if (Input.GetKeyDown(KeyCode.Joystick2Button0))
            {
                hopDown = true;
                joinPressed = true;
            }
            if (Input.GetKey(KeyCode.Joystick2Button1)) slideHeld = true;
            if (Input.GetKeyDown(KeyCode.Joystick2Button2)) interactDown = true;
            if (Input.GetKeyDown(KeyCode.Joystick2Button7)) joinPressed = true;

            // Optional custom P2 axes (safely guarded via cached TryReadAxis — zero exception cost)
            if (TryReadFirstAvailableAxis(P2LeftStickXAxes, out float lx) &&
                TryReadFirstAvailableAxis(P2LeftStickYAxes, out float ly))
            {
                gpLeft = new Vector2(lx, ly);
            }
            if (TryReadFirstAvailableAxis(P2RightStickXAxes, out float rx) &&
                TryReadFirstAvailableAxis(P2RightStickYAxes, out float ry))
            {
                gpRight = new Vector2(rx, -ry);
            }
            if (TryReadFirstAvailableAxis(P2RightTriggerAxes, out float rt))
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

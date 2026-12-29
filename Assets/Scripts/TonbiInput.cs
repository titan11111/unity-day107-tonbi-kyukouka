using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tonbi
{
    /// <summary>Virtual stick (left half drag) + DIVE / FLAP buttons (right side). Works with touch, mouse and keyboard.</summary>
    public static class TonbiInput
    {
        public static Vector2 Stick;     // x: right+, y: up+ (push up = climb)
        public static bool Dive;         // held
        public static bool SubmitPressed, MutePressed, CallPressed;
        public static bool FlapPressed;  // one frame
        public static Vector2 StickOrigin, StickPos; public static bool StickActive;

        static Rect SafeGUI => new Rect(Screen.safeArea.x, Screen.height - Screen.safeArea.yMax, Screen.safeArea.width, Screen.safeArea.height);
        static float ShortSide => Mathf.Min(SafeGUI.width, SafeGUI.height);
        public static Rect DiveRect
        {
            get { var area = SafeGUI; float size = ShortSide * .24f, margin = ShortSide * .045f; return new Rect(area.xMax - size - margin, area.yMax - size - margin, size, size); }
        }
        public static Rect FlapRect
        {
            get { float size = ShortSide * .19f, margin = ShortSide * .045f; return new Rect(SafeGUI.xMax - size - margin, DiveRect.y - size - margin * .6f, size, size); }
        }
        public static void Reset()
        {
            stickId = -1; Stick = Vector2.zero; StickActive = false;
            Dive = FlapPressed = SubmitPressed = MutePressed = CallPressed = false;
        }

        struct Pt { public Vector2 pos; public int id; public bool down, pressedNow; }
        static int stickId = -1;

        static int Collect(Pt[] buf)
        {
            int n = 0;
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed && !t.press.wasReleasedThisFrame) continue;
                    if (n >= buf.Length) break;
                    buf[n++] = new Pt { pos = t.position.ReadValue(), id = t.touchId.ReadValue(), down = t.press.isPressed, pressedNow = t.press.wasPressedThisFrame };
                }
            if (n == 0 && Mouse.current != null)
            {
                var m = Mouse.current;
                if (m.leftButton.isPressed || m.leftButton.wasReleasedThisFrame)
                    buf[n++] = new Pt { pos = m.position.ReadValue(), id = 99, down = m.leftButton.isPressed, pressedNow = m.leftButton.wasPressedThisFrame };
            }
#else
            for (int i = 0; i < Input.touchCount && n < buf.Length; i++)
            {
                var t = Input.GetTouch(i);
                buf[n++] = new Pt { pos = t.position, id = t.fingerId, down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled, pressedNow = t.phase == TouchPhase.Began };
            }
            if (n == 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
                buf[n++] = new Pt { pos = Input.mousePosition, id = 99, down = Input.GetMouseButton(0), pressedNow = Input.GetMouseButtonDown(0) };
#endif
            return n;
        }

        static readonly Pt[] buf = new Pt[6];
        public static void Poll()
        {
            FlapPressed = false; Dive = false; SubmitPressed = MutePressed = CallPressed = false;
            if (!Application.isFocused) { Reset(); return; }
            int n = Collect(buf);
            bool stickSeen = false;
            for (int i = 0; i < n; i++)
            {
                var p = buf[i]; var gp = new Vector2(p.pos.x, Screen.height - p.pos.y); // GUI coords
                if (p.id != stickId && DiveRect.Contains(gp) && p.down) Dive = true;
                else if (p.id != stickId && FlapRect.Contains(gp) && p.pressedNow) FlapPressed = true;
                else if (p.pos.x < Screen.width * 0.55f || p.id == stickId)
                {
                    if (stickId < 0 && p.pressedNow) { stickId = p.id; StickOrigin = p.pos; }
                    if (p.id == stickId && p.down)
                    {
                        stickSeen = true; StickPos = p.pos;
                        var d = (p.pos - StickOrigin) / (Screen.dpi > 0 ? Screen.dpi * 0.45f : 120f);
                        Stick = Vector2.ClampMagnitude(d, 1f);
                    }
                }
            }
            if (!stickSeen) { stickId = -1; Stick = Vector2.zero; }
            StickActive = stickSeen;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                var k = Vector2.zero;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) k.x -= 1; if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) k.x += 1;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) k.y += 1; if (kb.downArrowKey.isPressed || kb.sKey.isPressed) k.y -= 1;
                if (k != Vector2.zero) Stick = k;
                if (kb.spaceKey.isPressed) Dive = true;
                MutePressed = kb.mKey.wasPressedThisFrame; CallPressed = kb.cKey.wasPressedThisFrame;
                SubmitPressed = kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                if (kb.leftShiftKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) FlapPressed = true;
            }
#else
            var kv = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (kv != Vector2.zero) Stick = kv;
            if (Input.GetKey(KeyCode.Space)) Dive = true;
            MutePressed = Input.GetKeyDown(KeyCode.M); CallPressed = Input.GetKeyDown(KeyCode.C);
            SubmitPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.F)) FlapPressed = true;
#endif
        }
    }
}

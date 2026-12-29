using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;

// Klavye, fare ve kolun ortak girişi (GDD 3). Ekranlar tuşu değil işi sorar: onayla, geri, sağ, sol.
// Son kullanılan cihaz geçerlidir (Pad); tuş yazıları da ona göre yazılır (Keys).
public static class Controls
{
    private const float StickOn = 0.35f, MouseOn = 4f; // çubuk ve fare bu kadar oynayınca "kullanılıyor" sayılır

    // Oyuncu şu an kolla ya da dokunarak oynuyor (ekrandaki düğmeler sanal koldur, TouchPad)
    public static bool Pad => padUsed || Touch;
    public static bool Touch { get; private set; }
    // Bu karede boş yere dokunuldu (düğme ve çubuk dışında)
    public static bool Tap { get; private set; }
    private static bool padUsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        padUsed = Tap = false;
        Touch = Application.isMobilePlatform;
        InputSystem.onAfterUpdate -= Watch;
        InputSystem.onAfterUpdate += Watch;
    }

    private static void Watch()
    {
        if (InputState.currentUpdateType == InputUpdateType.Editor) return;
        Tap = false;
        if (Touchscreen.current != null)
            foreach (var t in Touchscreen.current.touches)
                if (t.press.wasPressedThisFrame)
                {
                    if (!Touch) ClearSelected();
                    Touch = true;
                    if (!TouchPad.Covers(t.position.ReadValue())) Tap = true;
                }
        if (Touch) TouchPad.Ensure();
        if (PadTouched)
        {
            // Fareyle seçili kalmış düğmeye A ayrıca basmasın
            if (!Pad) ClearSelected();
            padUsed = true;
            Touch = false;
        }
        else if (Pad && !Tap && !Application.isMobilePlatform && DeskTouched) padUsed = Touch = false;
    }

    private static void ClearSelected()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private static bool PadTouched
    {
        get
        {
            var g = Gamepad.current;
            if (g == null || g == TouchPad.Device) return false;
            if (g.leftStick.ReadValue().magnitude > StickOn || g.rightStick.ReadValue().magnitude > StickOn) return true;
            foreach (var c in g.allControls)
                if (c is ButtonControl b && !b.synthetic && b.wasPressedThisFrame) return true;
            return false;
        }
    }

    private static bool DeskTouched
    {
        get
        {
            var m = Mouse.current;
            return Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
                || m != null && (m.delta.ReadValue().sqrMagnitude > MouseOn || Hit(m.leftButton) || Hit(m.rightButton) || m.scroll.ReadValue().y != 0f);
        }
    }

    private static bool Hit(ButtonControl b) => b != null && b.wasPressedThisFrame;
    private static bool Hit(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;

    // ---- Menüler
    public static bool Left => Hit(Key.A) || Hit(Key.LeftArrow) || Hit(Gamepad.current?.dpad.left) || Hit(Gamepad.current?.leftStick.left);
    public static bool Right => Hit(Key.D) || Hit(Key.RightArrow) || Hit(Gamepad.current?.dpad.right) || Hit(Gamepad.current?.leftStick.right);
    public static bool Up => Hit(Key.W) || Hit(Key.UpArrow) || Hit(Gamepad.current?.dpad.up) || Hit(Gamepad.current?.leftStick.up);
    public static bool Down => Hit(Key.S) || Hit(Key.DownArrow) || Hit(Gamepad.current?.dpad.down) || Hit(Gamepad.current?.leftStick.down);
    public static int MenuX => (Right ? 1 : 0) - (Left ? 1 : 0);
    public static int MenuY => (Down ? 1 : 0) - (Up ? 1 : 0); // aşağısı artı

    public static bool PadA => Hit(Gamepad.current?.buttonSouth);
    public static bool PadB => Hit(Gamepad.current?.buttonEast);
    public static bool Interact => Hit(Key.E);
    public static bool Space => Hit(Key.Space);
    public static bool Enter => (Hit(Key.Enter) && !Keyboard.current.altKey.isPressed || Hit(Key.NumpadEnter)) || PadA; // Alt+Enter tam ekran
    public static bool Confirm => Enter || Interact;
    public static bool Escape => Hit(Key.Escape);
    public static bool Back => Escape || PadB;
    public static bool Menu => Escape || Hit(Gamepad.current?.startButton);

    // ---- Sahneler. Menüyü kapatan tuş konuşmayı geçmesin
    public static bool Advance => PauseMenu.ClosedFrame != Time.frameCount && (Interact || Space || PadA || Tap || Hit(Mouse.current?.leftButton));
    public static bool FastHeld => Keyboard.current != null && Keyboard.current.eKey.isPressed || Gamepad.current != null && Gamepad.current.buttonSouth.isPressed;
    public static bool SkipHeld => Keyboard.current != null && Keyboard.current.spaceKey.isPressed || Gamepad.current != null && Gamepad.current.buttonEast.isPressed;

    // ---- Savaş. Yürüme, ateş ve etkileşim InputSystem_Actions'ta
    public static bool Dash => Space || Hit(Mouse.current?.rightButton) || Hit(Gamepad.current?.leftTrigger);
    public static int PadSwitch => (Hit(Gamepad.current?.rightShoulder) ? 1 : 0) - (Hit(Gamepad.current?.leftShoulder) ? 1 : 0);

    // Sağ çubuk; bırakılmışsa sıfır
    public static Vector2 AimStick
    {
        get
        {
            Vector2 v = Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
            return v.magnitude > StickOn ? v : Vector2.zero;
        }
    }

    // ---- Tuş adları
    private static bool Sony => Gamepad.current is DualShockGamepad;
    public static string A => Sony ? "X" : "A";
    public static string B => Sony ? "O" : "B";
    public static string RT => Sony ? "R2" : "RT";
    public static string LT => Sony ? "L2" : "LT";
    public static string RB => Sony ? "R1" : "RB";

    // Yazıdaki {E} {AD} {S} {ESC} yerine kullanılan cihazın tuşu
    public static string Keys(string text)
    {
        if (text.IndexOf('{') < 0) return text;
        return text.Replace("{E}", Pad ? A : "E").Replace("{AD}", Pad ? Loc.T("Çubuk", "Stick") : "A D")
            .Replace("{S}", Pad ? Loc.T("Aşağı", "Down") : "S").Replace("{ESC}", Pad ? B : "Esc");
    }

    // Dokunmatikte tuş yazılan satırlar gösterilmez, yerlerini ekrandaki düğmeler tutar
    public static string Hint(string text)
    {
        if (!Touch) return Keys(text);
        if (text.IndexOf('{') < 0) return text;
        int cut = text.IndexOf('\n');
        return cut > 0 && text.IndexOf('{') > cut ? text.Substring(0, cut) : "";
    }

    // Ekrandaki düğmenin yazısı: ipucundaki "{E}: Oyna" → "Oyna"
    public static string ActLabel(string hint)
    {
        int i = hint.IndexOf("{E}: ");
        if (i >= 0)
        {
            string s = hint.Substring(i + 5);
            int end = s.IndexOf("   ");
            if (end >= 0) s = s.Substring(0, end);
            return s.Length == 0 ? s : (s[0] == 'i' && Loc.T("tr", "en") == "tr" ? 'İ' : char.ToUpperInvariant(s[0])) + s.Substring(1);
        }
        return hint.Contains("{E}") ? Loc.T("Orb ver\n(tut)", "Give\n(hold)") : Loc.T("Dokun", "Touch");
    }

    // ---- Eşyaların üstündeki işaret: E tuşunun kol karşılığı, yuvarlak düğme
    private static Sprite signA, signX, signDot;
    public static Sprite Sign => Touch ? signDot != null ? signDot : signDot = Draw(LetterDot) : Sony ? signX != null ? signX : signX = Draw(LetterX) : signA != null ? signA : signA = Draw(LetterA);

    static readonly string[] LetterA = { "..##..", ".####.", "##..##", "##..##", "######", "##..##", "##..##" };
    static readonly string[] LetterX = { "##..##", "##..##", ".####.", "..##..", ".####.", "##..##", "##..##" };
    static readonly string[] LetterDot = { "......", "..##..", ".####.", ".####.", ".####.", "..##..", "......" };
    static readonly int[] Round = { 5, 3, 2, 1, 1, 0, 0, 0, 0, 0, 0, 1, 1, 2, 3, 5 }; // her satırda dairenin soldan boşluğu

    private static Sprite Draw(string[] letter)
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "PadSign" };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inside = x >= Round[y] && x < size - Round[y];
                bool inner = y > 0 && y < size - 1 && x > Mathf.Max(Round[y], Mathf.Max(Round[y - 1], Round[y + 1]) - 1)
                    && x < size - 1 - Mathf.Max(Round[y], Mathf.Max(Round[y - 1], Round[y + 1]) - 1);
                int lx = x - 5, ly = 11 - y; // harf ortada, doku alttan yukarı
                bool ink = lx >= 0 && lx < 6 && ly >= 0 && ly < 7 && letter[ly][lx] == '#';
                tex.SetPixel(x, y, inside && !inner || ink ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}

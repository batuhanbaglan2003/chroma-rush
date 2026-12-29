using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// Dokunmatik kontrol (GDD 3, taslak docs/mockups/mobil): ekrandaki çubuklar ve düğmeler.
// Dokunuşları sanal bir kola yazar; oyunun geri kalanı onu gerçek kol sanır (Controls). Hangi düğmelerin duracağını sahne belirler.
// Kendi tuvalidir, CRT ona dokunmaz: düğmeler bombeyle bükülmez, camın kapalı olduğu gerçek evde de görünür.
public class TouchPad : MonoBehaviour
{
    private enum Role { None, Move, Aim, Dash, Act, Pause, Skip, Back, Left, Right, Up, Down, Card }

    private class Key
    {
        public Role role;
        public int card;
        public RectTransform rt;
        public Vector2 at;
        public float radius;
        public Image ring, fill, icon;
        public TextMeshProUGUI label;
        public bool on;
    }

    const float Height = 360f, StickR = 52f, KnobR = 22f, FireOn = 0.35f, Slide = 18f;
    const float ArcR = 108f, ArcFrom = 188f, ArcStep = 23f; // kartların yayı: sağ çubuğun merkezinden
    static readonly Color Line = new Color(1f, 1f, 1f, 0.7f), Dim = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color Dark = new Color(0.06f, 0.07f, 0.11f, 0.6f), Empty = new Color(0.45f, 0.45f, 0.5f);

    public static Gamepad Device { get; private set; }
    private static TouchPad current;

    private RectTransform root;
    private readonly List<Key> keys = new List<Key>();
    private readonly List<Key> cards = new List<Key>();
    private readonly Dictionary<int, Key> fingers = new Dictionary<int, Key>(); // dokunuş → tuttuğu düğme
    private Key move, aim, dash, act, pause, skip, back, left, right, up, down;
    private RectTransform moveKnob, aimKnob;
    private Vector2 moveBase, aimBase, moveValue, aimValue;
    private WeaponController weapons;
    private PlayerController player;
    private HomeChild child;
    private int cardsFor;
    private GamepadState sent;
    private Rect safe;
    private float width;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Phone()
    {
        Device = null;
        current = null;
        if (!Application.isMobilePlatform) return;
#if !UNITY_WEBGL
        Application.targetFrameRate = 60; // tarayıcı hızı kendi ayarlar
#endif
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if !UNITY_WEBGL
        // Piksel çizimde fark görünmez. Açılışta telefon daha dik durabilir: uzun kenar hep endir
        int wide = Mathf.Max(Screen.width, Screen.height), tall = Mathf.Min(Screen.width, Screen.height);
        if (tall > 1080) Screen.SetResolution(Mathf.RoundToInt(wide * 1080f / tall), 1080, true);
#endif
    }

    // İlk dokunuşta (telefonda açılışta) kurulur
    public static void Ensure()
    {
        if (current != null) return;
        var go = new GameObject("TouchPad", typeof(RectTransform));
        DontDestroyOnLoad(go);
        current = go.AddComponent<TouchPad>();
    }

    // Bu nokta bir düğmenin ya da çubuğun üstünde mi (değilse konuşmayı geçer)
    public static bool Covers(Vector2 screen) => current != null && current.Find(current.ToPad(screen)) != null;

    private void Awake()
    {
        if (Device == null || !Device.added) Device = InputSystem.AddDevice<Gamepad>("TouchPad");
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1002; // camın kenar maskesinin üstünde
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, Height);
        scaler.matchWidthOrHeight = 1f;
        root = Ui.Stretch(transform, "Pad");

        move = Stick(Role.Move, out moveKnob);
        aim = Stick(Role.Aim, out aimKnob);
        dash = Round(Role.Dash, 24f, DashArt);
        dash.fill = Ui.Image(Ui.Stretch(dash.rt, "Fill"), Circle(24, true), Color.white);
        dash.fill.type = Image.Type.Filled;
        dash.fill.fillMethod = Image.FillMethod.Radial360;
        dash.fill.fillOrigin = (int)Image.Origin360.Top;
        act = Round(Role.Act, 39f, null, true);
        pause = Round(Role.Pause, 19f, PauseArt);
        skip = Round(Role.Skip, 24f, null, true);
        back = Round(Role.Back, 24f, CloseArt);
        left = Round(Role.Left, 28f, ArrowArt, false, 180f);
        right = Round(Role.Right, 28f, ArrowArt);
        up = Round(Role.Up, 22f, ArrowArt, false, 90f);
        down = Round(Role.Down, 22f, ArrowArt, false, -90f);
    }

    private void OnDestroy()
    {
        if (Device != null && Device.added) InputSystem.RemoveDevice(Device);
        Device = null;
        if (current == this) current = null;
    }

    private Key Add(Role role, float radius, string name)
    {
        var rt = Ui.Rect(root, name, Vector2.zero, Vector2.zero, Vector2.one * radius * 2f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        var key = new Key { role = role, radius = radius, rt = rt };
        rt.gameObject.SetActive(false);
        keys.Add(key);
        return key;
    }

    private Key Stick(Role role, out RectTransform knob)
    {
        var key = Add(role, StickR, role.ToString());
        Ui.Image(key.rt, Circle((int)StickR, false), new Color(1f, 1f, 1f, 0.09f));
        key.ring = Ui.Image(Ui.Stretch(key.rt, "Ring"), Circle((int)StickR, true), new Color(1f, 1f, 1f, 0.5f));
        knob = Ui.Rect(key.rt, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * KnobR * 2f);
        Ui.Image(knob, Circle((int)KnobR, false), Line);
        return key;
    }

    private Key Round(Role role, float radius, string[] art, bool text = false, float angle = 0f)
    {
        var key = Add(role, radius, role.ToString());
        Ui.Image(key.rt, Circle((int)radius, false), Dark);
        key.ring = Ui.Image(Ui.Stretch(key.rt, "Ring"), Circle((int)radius, true), role == Role.Dash ? Dim : Line);
        if (art != null)
        {
            var icon = Ui.Rect(key.rt, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(art[0].Length, art.Length) * 2f);
            icon.localRotation = Quaternion.Euler(0f, 0f, angle);
            key.icon = Ui.Image(icon, Picture(art), Color.white);
        }
        if (text)
        {
            var area = Ui.Stretch(key.rt, "Label");
            area.offsetMin = new Vector2(3f, 0f);
            area.offsetMax = new Vector2(-3f, 0f);
            key.label = Ui.Text(area, "", 11, TextAlignmentOptions.Center);
            key.label.lineSpacing = -25f;
        }
        return key;
    }

    // ---- Her kare
    private void Update()
    {
        foreach (var k in keys) k.on = false;
        if (Controls.Touch) Lay();
        foreach (var k in keys) if (k.rt.gameObject.activeSelf != k.on) k.rt.gameObject.SetActive(k.on);
        ReadFingers();
        Send();
        Draw();
    }

    private void Show(Key k, float x, float y)
    {
        k.on = true;
        k.at = new Vector2(x, y);
        k.rt.anchoredPosition = k.at;
    }

    // Sahneye göre hangi düğmeler
    private void Lay()
    {
        width = Height * Screen.width / Mathf.Max(1, Screen.height);
        float s = Height / Mathf.Max(1, Screen.height);
        safe = new Rect(Screen.safeArea.position * s, Screen.safeArea.size * s); // çentik ve yuvarlak köşe
        float l = safe.xMin, r = safe.xMax;
        if (GamePause.IsPaused || FinishScreen.IsOpen || RunSummary.Busy) return;

        float corner = Height - 72f; // sağ üstte orb sayaçları var, düğme onların altında
        if (SceneSkip.Playing)
        {
            Show(pause, r - 34f, corner);
            Show(skip, r - 84f, corner - 4f);
            skip.label.text = Loc.T("Geç", "Skip");
            return;
        }
        if (HomeSeat.IsSeated) { LaySeat(l, r); return; }
        if (HubPanels.AnyOpen)
        {
            if (!ExitScreen.IsOpen) Show(back, r - 34f, Height - 40f);
            return;
        }
        if (MainMenu.Current != null)
        {
            if (MainMenu.Current.Picking) Show(back, l + 40f, Height - 44f);
            return;
        }

        if (weapons == null) weapons = FindAnyObjectByType<WeaponController>();
        if (weapons != null)
        {
            if (!weapons.isActiveAndEnabled) return;
            if (player == null) player = weapons.GetComponent<PlayerController>();
            Show(pause, r - 34f, corner);
            Show(move, l + 100f, 97f);
            Show(aim, r - 100f, 97f);
            Show(dash, r - 190f, 30f);
            dash.fill.fillAmount = player != null ? player.DashReady : 1f;
            LayCards(r - 100f, 97f);
            return;
        }
        if (child == null) child = FindAnyObjectByType<HomeChild>();
        if (child == null) return;
        Show(pause, r - 34f, corner);
        Show(move, l + 100f, 97f);
        if (child.CanDash)
        {
            Show(dash, r - 178f, 46f);
            dash.fill.fillAmount = child.DashReady;
        }
        if (Interactable.AnyNear)
        {
            Show(act, r - 95f, 104f);
            act.label.text = Controls.ActLabel(HubHud.Hint);
        }
    }

    // TV başı: kasetler oklarla, seçme ve geri düğmesi
    private void LaySeat(float l, float r)
    {
        if (HubHud.SeatHint.Length == 0) return;
        bool many = HubHud.SeatHint.Contains("{AD}");
        if (many)
        {
            Show(left, l + 54f, 97f);
            Show(right, l + 166f, 97f);
        }
        if (many && HomeSeat.HasArcade)
        {
            Show(up, l + 110f, 137f);
            Show(down, l + 110f, 57f);
        }
        Show(back, r - 178f, 46f);
        Show(act, r - 95f, 104f);
        act.label.text = HubHud.SeatHint.Contains("{E}") ? Controls.ActLabel(HubHud.SeatHint) : Loc.T("Kilitli", "Locked");
    }

    // ---- Silah kartları
    private void LayCards(float cx, float cy)
    {
        int stamp = weapons.GetHashCode();
        foreach (var s in weapons.Slots) stamp = stamp * 31 + s.weaponIndex + 1;
        if (stamp != cardsFor || cards.Count != weapons.Slots.Count)
        {
            cardsFor = stamp;
            foreach (var c in cards) { keys.Remove(c); Destroy(c.rt.gameObject); }
            cards.Clear();
            for (int i = 0; i < weapons.Slots.Count; i++) cards.Add(Card(i, weapons.Slots[i].weapon));
        }
        var run = RunTracker.Current;
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            var slot = weapons.Slots[i];
            float a = (ArcFrom - i * ArcStep) * Mathf.Deg2Rad;
            Show(c, Mathf.Round(cx + Mathf.Cos(a) * ArcR), Mathf.Round(cy + Mathf.Sin(a) * ArcR));
            bool selected = i == weapons.CurrentIndex, empty = !weapons.HasAmmo(slot);
            Color color = empty ? Empty : slot.weapon.DisplayColor;
            c.ring.color = selected ? Color.white : color;
            Color inside = selected ? Color.Lerp(color, Color.black, 0.35f) : Color.black;
            inside.a = selected ? 0.9f : 0.65f;
            c.fill.color = inside;
            c.icon.color = weapons.Useless(slot.weapon) ? Dim : Color.white;
            if (c.label == null) continue;
            c.label.text = run != null && !run.Arcade ? run.Get(slot.weapon.color).ToString() : "";
            c.label.color = selected ? Color.white : color;
        }
    }

    private Key Card(int index, WeaponData w)
    {
        var key = Add(Role.Card, 20f, "Card" + index);
        key.card = index;
        key.rt.sizeDelta = new Vector2(34f, 38f);
        key.ring = Ui.Image(key.rt, null, Color.white);
        var inner = Ui.Stretch(key.rt, "Inner");
        inner.offsetMin = Vector2.one * 2f;
        inner.offsetMax = Vector2.one * -2f;
        Ui.Image(inner, null, new Color(0.06f, 0.07f, 0.11f, 1f));
        key.fill = Ui.Image(Ui.Stretch(inner, "Fill"), null, Color.black);
        key.icon = Ui.Image(Ui.Rect(key.rt, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0f, w.colored ? 5f : 0f), new Vector2(20f, 20f)), w.icon, Color.white);
        key.icon.preserveAspect = true;
        if (w.colored)
        {
            key.label = Ui.Text(Ui.Rect(key.rt, "Ammo", new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(40f, 12f)), "", 9, TextAlignmentOptions.Center);
            key.label.textWrappingMode = TextWrappingModes.NoWrap;
        }
        return key;
    }

    // ---- Parmaklar
    private Vector2 ToPad(Vector2 screen) => screen * (Height / Mathf.Max(1, Screen.height));

    // Noktadaki düğme; düğme yoksa o yarının çubuğu
    private Key Find(Vector2 p)
    {
        Key best = null;
        float closest = 1f;
        foreach (var k in keys)
        {
            if (!k.on || k.role == Role.Move || k.role == Role.Aim) continue;
            float d = Vector2.Distance(p, k.at) / (k.radius + 5f);
            if (d < closest) { closest = d; best = k; }
        }
        if (best != null) return best;
        if (move.on && p.x < width * 0.42f && p.y < 230f) return move;
        if (aim.on && p.x > aim.at.x - 80f && p.y < aim.at.y + 85f) return aim;
        return null;
    }

    private void ReadFingers()
    {
        foreach (var k in keys) k.rt.localScale = Vector3.one;
        moveValue = aimValue = Vector2.zero;
        pressed.Clear();
        var screen = Touchscreen.current;
        if (screen == null || !Controls.Touch) { fingers.Clear(); return; }
        foreach (var t in screen.touches)
        {
            int id = t.touchId.ReadValue();
            bool began = t.press.wasPressedThisFrame, held = t.press.isPressed;
            Vector2 p = ToPad(t.position.ReadValue());
            if (began)
            {
                var k = Find(p);
                if (k == null) fingers.Remove(id);
                else
                {
                    fingers[id] = k;
                    if (k == move) moveBase = k.at + Vector2.ClampMagnitude(p - k.at, Slide);
                    else if (k == aim) aimBase = k.at + Vector2.ClampMagnitude(p - k.at, Slide);
                    else if (k.role == Role.Card && weapons != null) weapons.SelectSlot(k.card);
                }
            }
            if (!fingers.TryGetValue(id, out var key)) continue;
            if ((!held && !began) || !key.on) { fingers.Remove(id); continue; } // bırakıldı ya da düğme kalktı
            pressed.Add(key.role);
            if (key == move) moveValue = Vector2.ClampMagnitude((p - moveBase) / StickR, 1f);
            else if (key == aim) aimValue = Vector2.ClampMagnitude((p - aimBase) / StickR, 1f);
            else key.rt.localScale = Vector3.one * 0.92f;
        }
    }

    private readonly HashSet<Role> pressed = new HashSet<Role>();

    private void Send()
    {
        var s = new GamepadState { leftStick = moveValue, rightStick = aimValue };
        if (aimValue.magnitude > FireOn) s.rightTrigger = 1f;
        if (pressed.Contains(Role.Dash)) s.leftTrigger = 1f;
        s = s.WithButton(GamepadButton.South, pressed.Contains(Role.Act))
            .WithButton(GamepadButton.East, pressed.Contains(Role.Skip) || pressed.Contains(Role.Back))
            .WithButton(GamepadButton.Start, pressed.Contains(Role.Pause))
            .WithButton(GamepadButton.DpadLeft, pressed.Contains(Role.Left)).WithButton(GamepadButton.DpadRight, pressed.Contains(Role.Right))
            .WithButton(GamepadButton.DpadUp, pressed.Contains(Role.Up)).WithButton(GamepadButton.DpadDown, pressed.Contains(Role.Down));
        if (Device == null || !Device.added) return;
        if (s.buttons == sent.buttons && s.leftStick == sent.leftStick && s.rightStick == sent.rightStick
            && s.leftTrigger == sent.leftTrigger && s.rightTrigger == sent.rightTrigger) return;
        sent = s;
        InputSystem.QueueStateEvent(Device, s);
    }

    private void Draw()
    {
        if (move.on) Knob(move, moveKnob, moveBase, moveValue, pressed.Contains(Role.Move));
        if (aim.on) Knob(aim, aimKnob, aimBase, aimValue, pressed.Contains(Role.Aim));
        if (dash.on) dash.icon.color = dash.fill.color = dash.fill.fillAmount >= 1f ? Color.white : new Color(1f, 1f, 1f, 0.5f);
    }

    private static void Knob(Key stick, RectTransform knob, Vector2 at, Vector2 value, bool held)
    {
        stick.rt.anchoredPosition = held ? at : stick.at;
        knob.anchoredPosition = value * (StickR - 8f);
        stick.ring.color = held ? Line : new Color(1f, 1f, 1f, 0.4f);
    }

    // ---- Çizimler: arayüz pikseliyle, koddan
    private static readonly Dictionary<int, Sprite> circles = new Dictionary<int, Sprite>();
    private static readonly Dictionary<string[], Sprite> pictures = new Dictionary<string[], Sprite>();

    private static Sprite Circle(int r, bool ring)
    {
        int id = ring ? -r : r;
        if (circles.TryGetValue(id, out var made) && made != null) return made;
        return circles[id] = Make(r * 2, r * 2, (x, y) =>
        {
            float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude;
            return d <= r && (!ring || d > r - 2f);
        });
    }

    private static Sprite Picture(string[] art)
    {
        if (pictures.TryGetValue(art, out var made) && made != null) return made;
        return pictures[art] = Make(art[0].Length, art.Length, (x, y) => art[art.Length - 1 - y][x] == '#');
    }

    private static Sprite Make(int w, int h, System.Func<int, int, bool> on)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "TouchPad" };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, on(x, y) ? Color.white : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static readonly string[] PauseArt = { "##.##", "##.##", "##.##", "##.##", "##.##", "##.##", "##.##" };
    static readonly string[] CloseArt = { "##...##", "###.###", ".#####.", "..###..", ".#####.", "###.###", "##...##" };
    static readonly string[] ArrowArt = { "##.....", "####...", "######.", "#######", "######.", "####...", "##....." };
    static readonly string[] DashArt = { "##..##....", ".##..##...", "..##..##..", "...##..##.", "..##..##..", ".##..##...", "##..##...." };
}

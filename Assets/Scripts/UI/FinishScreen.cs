using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Bitiş ekranı: son sahne bitince (ya da geçilince) gelir. Televizyondaki Bulut kutlar, salondaki arcade makinesinin
// açıldığını söyler, yanında makinenin zinciri düşer ve ekranı yanar. Tuşla öbür boyutun evine dönülür. Çizimler bitis_oyun.py.
public class FinishScreen : MonoBehaviour
{
    static readonly Color Night = new Color32(0x16, 0x1E, 0x38, 0xFF), Gold = new Color32(0xF0, 0xD0, 0x70, 0xFF);
    private const float LetterTime = 0.035f, TvW = 126f, TvH = 100f, TvY = 78f, TvMid = 177f, TvLeft = 116f;

    public static bool IsOpen { get; private set; }

    private RectTransform root;
    private CanvasGroup group;
    private RawImage pilot, machine, chained;
    private TextMeshProUGUI line, hint;
    private float waveUntil;

    private static bool Pressed => !SceneSkip.On && ((Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame
        || Keyboard.current.enterKey.wasPressedThisFrame)) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame));

    public static void Show()
    {
        if (IsOpen) return;
        IsOpen = true;
        var go = new GameObject("FinishScreen");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998; // ScreenFade'in üstünde, sahne geçme örtüsünün (SceneSkip) altında
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(480f, 270f);
        scaler.matchWidthOrHeight = 1f;
        go.AddComponent<FinishScreen>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Clear() => IsOpen = false;

    private void OnDestroy() => IsOpen = false;

    private void Awake()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        var back = Ui.Stretch(transform, "Night");
        back.offsetMin = Vector2.one * -40f; // camın kavisinden oda sızmasın
        back.offsetMax = Vector2.one * 40f;
        Ui.Image(back, null, Night);
        root = Ui.Rect(transform, "Root", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 270f));

        Text("Title", 20f, 34f, Loc.T("OYUNU BİTİRDİN!", "YOU FINISHED THE GAME!"), 32f, Gold);
        int minutes = (int)(GameState.Instance.Data.playTime / 60f);
        Text("Played", 52f, 18f, Loc.T($"Oynadığın süre: {minutes / 60} sa {minutes % 60} dk", $"Time played: {minutes / 60}h {minutes % 60}m"), 11f, Ui.Soft);

        pilot = Picture("EndPilot", 4, TvMid, TvY);
        machine = Picture("EndArcade", 2, 296f, TvY + 11f);
        machine.uvRect = new Rect(0.5f, 0f, 0.5f, 1f);
        chained = Picture("EndArcade", 2, 296f, TvY + 11f);
        machine.color = chained.color = Color.clear;

        line = Text("Line", 194f, 40f, "", 11f, Ui.White);
        hint = Text("Hint", 240f, 18f, Loc.T("E: Eve dön", "E: Back home"), 11f, Ui.Soft);
        hint.enabled = false;
    }

    private TextMeshProUGUI Text(string name, float y, float h, string text, float size, Color color) =>
        Ui.Text(Place(name, 40f, y, 400f, h), text, size, TextAlignmentOptions.Center, color);

    private RectTransform Place(string name, float x, float y, float w, float h)
    {
        var rt = Ui.Rect(root, name, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        return rt;
    }

    private RawImage Picture(string file, int frames, float x, float y)
    {
        var art = Resources.Load<Texture2D>(file);
        var image = Place(file, x, y, art.width / frames, art.height).gameObject.AddComponent<RawImage>();
        image.texture = art;
        image.uvRect = new Rect(0f, 0f, 1f / frames, 1f);
        image.raycastTarget = false;
        return image;
    }

    private void Update()
    {
        // Kareler: bakar, göz kırpar, el sallar (2)
        float t = Time.unscaledTime;
        int f = t < waveUntil ? 2 + (int)(t / 0.28f) % 2 : t % 3.2f < 0.14f ? 1 : 0;
        pilot.uvRect = new Rect(f / 4f, 0f, 0.25f, 1f);
    }

    private IEnumerator Start()
    {
        yield return Fade(0f, 1f, 0.8f);
        Sfx.Play(Sfx.Lib?.weaponUnlock, 0.8f);
        waveUntil = Time.unscaledTime + 3f;
        yield return Say(Loc.T("Başardın! Çekirdek'i senden önce kimse yenememişti.", "You did it! Nobody ever beat the Core before you."));

        // Bulut kenara çekilir, makine görünür
        var tv = pilot.rectTransform;
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.5f);
            tv.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(TvMid, TvLeft, k)), -TvY);
            chained.color = new Color(1f, 1f, 1f, k);
            yield return null;
        }
        tv.anchoredPosition = new Vector2(TvLeft, -TvY);
        chained.color = Color.white;
        yield return Pause(0.5f);
        Sfx.Play(Sfx.Lib?.portalEnter, 0.7f);
        machine.color = Color.white;
        for (int i = 0; i < 5; i++) // ekranı titreyerek yanar, zinciri gider
        {
            chained.enabled = i % 2 != 0;
            yield return Pause(i % 2 == 0 ? 0.07f : 0.11f);
        }
        yield return Say(Loc.T("Salondaki arcade makinesi de açıldı.", "The arcade machine in the living room is unlocked now, too."));
        waveUntil = Time.unscaledTime + 60f;
        yield return Say(Loc.T("Orada dalgalar hiç bitmiyor. Gel, bir tur at!", "The waves in there never end. Come and play a round!"), last: true);

        // Ev arkada yüklenir, ekran üstünden kalkar
        HomeEnding.Leave();
        yield return null;
        yield return null;
        yield return Fade(1f, 0f, 1f);
        Destroy(gameObject);
    }

    private IEnumerator Say(string text, bool last = false)
    {
        line.text = text;
        line.maxVisibleCharacters = 0;
        yield return null;
        int shown = 0;
        for (float t = 0f; shown < text.Length; t += Time.unscaledDeltaTime)
        {
            if (Pressed) t = 999f;
            int n = Mathf.Min(text.Length, (int)(t / LetterTime));
            if (n / 2 != shown / 2) Sfx.PlayVaried(Sfx.Lib?.talkPilot, 0.8f, 0.04f);
            line.maxVisibleCharacters = shown = n;
            yield return null;
        }
        if (last) hint.enabled = true;
        // Son sözde tuş beklenir, öbürleri kendiliğinden de geçer
        for (float t = 0f; last || t < 3.5f; t += Time.unscaledDeltaTime)
        {
            if (Pressed) break;
            yield return null;
        }
        if (last) hint.enabled = false;
        yield return null;
    }

    private static IEnumerator Pause(float time)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime) yield return null;
    }

    private IEnumerator Fade(float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Mathf.Min(0.05f, Time.unscaledDeltaTime))
        {
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }
}

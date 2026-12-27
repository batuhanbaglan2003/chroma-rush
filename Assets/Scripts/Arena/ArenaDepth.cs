using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Arenanın derinliği (GDD 9.1): yüksek duvarların çizimleri, düşmanların ve oyuncunun yerdeki gölgesi, duvar arkası.
// Yalnız görüntüdür: duvarın tabanı, çarpışma ve mermiler değişmez. Duvarları ArenaLayout kurar, bu sınıf parçalarını verir.
public class ArenaDepth : MonoBehaviour
{
    public const float Rise = 12f / 16f;             // duvarın üstü bu kadar yukarı kalkar
    public const float FaceHeight = 0.5f + Rise;     // ön yüz
    // Duvarın üstü, arkasında kalan düşmanın ve oyuncunun önüne yarı saydam bir kez daha çizilir: siluet görünür.
    // Mermiler (8, 9) bunun üstündedir, hiç solmaz.
    public const int CapOrder = 6, ShadeOrder = -5;
    public const float CapAlpha = 0.55f, CapZ = -0.1f, FrontZ = -0.2f; // aynı sırada kameraya yakın olan üstte
    const int BehindOrder = 4, SpotOrder = -4;
    const float FloorLight = 0.85f;                  // gölge görünsün diye zemin biraz açılır (önce 0,35)
    const float EnemyRadius = 0.6f, PlayerFoot = 0.55f, SpotAlpha = 0.75f, SpotSide = 0.12f;
    static readonly Color Dark = new Color(0f, 0f, 0.015f, 1f);

    public static ArenaDepth Instance { get; private set; }

    private static Sprite face, shade, pitWall, spot;
    private ArenaLayout layout;
    private Transform player;
    private SpriteRenderer playerSpot;
    private readonly List<SpriteRenderer> spots = new List<SpriteRenderer>();
    private readonly List<(Transform t, SpriteRenderer body, float radius)> copies = new List<(Transform, SpriteRenderer, float)>();

    // ---------- Çizimler (gri; duvar rengiyle boyanır) ----------

    public static Sprite Face => face != null ? face : face = Draw(48, 20, new Vector4(16, 0, 16, 0), (x, y) =>
    {
        if (x < 1 || x >= 47) return Grey(0.62f);
        if (y < 1) return Grey(0.5f);
        if (y >= 18) return Grey(0.12f);
        int m = x % 16;
        float v = Mathf.Lerp(0.09f, 0.25f, y / 20f);
        if (m == 0) v *= 0.35f; else if (m == 1) v *= 1.45f;
        if (y == 10) v *= 0.45f; else if (y == 9) v *= 1.3f;
        if (y >= 13 && y <= 15 && m >= 5 && m <= 10) v *= 0.4f;
        if (y >= 3 && y <= 4 && (m == 4 || m == 11)) v *= 1.7f;
        return Grey(v);
    });

    // Duvarın yere düşen gölgesi: sağa ve aşağı, iki köşesi kesik
    private static Sprite Shade => shade != null ? shade : shade = Draw(24, 26, new Vector4(10, 12, 10, 10), (x, y) =>
    {
        bool low = x < 10 && y < 12 - 12 * x / 10, high = x >= 14 && 25 - y < x - 14;
        return new Color(1f, 1f, 1f, low || high ? 0f : 1f);
    });

    // Çukurun uzak kenarından aşağı inen iç duvar: dibe doğru kaybolur
    public static Sprite PitWall => pitWall != null ? pitWall : pitWall = Draw(16, 26, Vector4.zero, (x, y) =>
    {
        float k = y / 25f, v = 0.3f * k * k;
        if (x == 0) v *= 0.3f; else if (x == 1) v *= 1.4f;
        if (y == 17 || y == 9) v *= 0.45f;
        return new Color(v, v, v, Mathf.Clamp01(k * 2f));
    });

    public static Sprite Spot => spot != null ? spot : spot = Draw(20, 8, Vector4.zero, (x, y) =>
    {
        float a = (x - 9.5f) / 10f, b = (y - 3.5f) / 4f;
        return new Color(1f, 1f, 1f, a * a + b * b <= 1f ? 1f : 0f);
    });

    private static Color Grey(float v) => new Color(v, v, v, 1f);

    public static Sprite Draw(int w, int h, Vector4 border, System.Func<int, int, Color> at)
    {
        var art = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) pixels[y * w + x] = at(x, y);
        art.SetPixels(pixels);
        art.Apply(false, true);
        return Sprite.Create(art, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, border);
    }

    // ---------- Duvar parçaları ----------

    public static SpriteRenderer Part(string name, Transform parent, Sprite sprite, Vector3 center, Vector2 size, int order, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled; // desen esnemez, tekrar eder
        sr.size = size;
        if (material != null) sr.sharedMaterial = material;
        sr.sortingOrder = order;
        return sr;
    }

    // Alttaki duvar üsttekinin önündedir
    public static float Depth(float y) => y * 0.001f;

    public static SpriteRenderer AddFace(RectInt r, Transform parent, Material material, float height = FaceHeight) =>
        Part("WallFace", parent, Face, new Vector3(r.center.x, r.yMin + height / 2f, Depth(r.yMin)), new Vector2(r.width, height), 2, material);

    public static SpriteRenderer AddShade(RectInt r, Transform parent, Material material)
    {
        var size = new Vector2(r.width + 10f / 16f, r.height + 12f / 16f);
        var sr = Part("WallShade", parent, Shade, new Vector3(r.xMin + size.x / 2f, r.yMax - size.y / 2f, 0f), size, ShadeOrder, material);
        sr.color = new Color(Dark.r, Dark.g, Dark.b, 0.62f);
        return sr;
    }

    // ---------- Gölgeler ----------

    private void Awake()
    {
        Instance = this;
        layout = GetComponent<ArenaLayout>();
        foreach (var l in FindObjectsByType<Light2D>())
            if (l.lightType == Light2D.LightType.Global) l.intensity = FloorLight;
    }

    private void Start()
    {
        var p = FindAnyObjectByType<PlayerHealth>();
        if (p == null) return;
        player = p.transform;
        playerSpot = MakeSpot();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Prizma Bekçisi'nin kopyaları: gölgesiz olsalar sahte oldukları hemen anlaşılırdı
    public void Follow(Transform t, SpriteRenderer body, float radius) => copies.Add((t, body, radius));

    private SpriteRenderer MakeSpot()
    {
        var go = new GameObject("Shadow");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spot;
        if (layout.EdgeMaterial != null) sr.sharedMaterial = layout.EdgeMaterial;
        sr.sortingOrder = SpotOrder;
        return sr;
    }

    private void LateUpdate()
    {
        int used = 0;
        foreach (var e in Enemy.Active)
            if (e != null && e.IsAlive && e.isActiveAndEnabled) Cast(e.transform, e.BodySprite, 0.45f * e.BodyScale * e.transform.lossyScale.y, ref used);
        for (int i = copies.Count - 1; i >= 0; i--)
        {
            if (copies[i].t == null) copies.RemoveAt(i);
            else Cast(copies[i].t, copies[i].body, copies[i].radius, ref used);
        }
        for (int i = used; i < spots.Count; i++) if (spots[i].enabled) spots[i].enabled = false;

        if (playerSpot == null) return;
        playerSpot.enabled = player != null && player.gameObject.activeInHierarchy;
        if (playerSpot.enabled) Place(playerSpot, player.position, PlayerFoot, 0.9f, SpotAlpha);
    }

    private void Cast(Transform t, SpriteRenderer body, float radius, ref int used)
    {
        if (body == null || !body.enabled || body.color.a < 0.05f) return;
        if (used == spots.Count) spots.Add(MakeSpot());
        var s = spots[used++];
        s.enabled = true;
        Place(s, t.position, radius * 1.03f, radius / EnemyRadius, SpotAlpha * Mathf.Min(1f, body.color.a));
    }

    private static void Place(SpriteRenderer s, Vector2 at, float foot, float scale, float alpha)
    {
        s.transform.position = new Vector3(at.x + SpotSide * scale, at.y - foot, 0f);
        s.transform.localScale = new Vector3(scale, scale, 1f);
        s.color = new Color(Dark.r, Dark.g, Dark.b, alpha);
    }

    // ---------- Duvar arkası ----------

    // Oyuncu bir duvarın hemen arkasındaysa duvarın üstü onun önüne geçer (PlayerSprite sorar)
    public static int PlayerOrder(Vector2 at, int normal)
    {
        if (Instance == null) return normal;
        foreach (var (r, _) in Instance.layout.BlockParts)
            if (at.x > r.xMin - 0.5f && at.x < r.xMax + 0.5f && at.y > r.yMax && at.y < r.yMax + Rise + PlayerFoot + 0.1f) return BehindOrder;
        return normal;
    }

    // Gövdesi gerçekten duvarın arkasında mı; yalnız köşesine değiyorsa karartılmaz
    public static bool PlayerCovered(Vector2 at)
    {
        if (Instance == null) return false;
        foreach (var (r, _) in Instance.layout.BlockParts)
            if (at.x > r.xMin && at.x < r.xMax && at.y > r.yMax && at.y < r.yMax + Rise + PlayerFoot + 0.1f) return true;
        return false;
    }
}

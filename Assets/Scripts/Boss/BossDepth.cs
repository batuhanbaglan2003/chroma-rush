using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Boss odalarının derinliği (GDD 11.1): üst duvar yükselir, her odanın kendi ön yüzü olur; boss'un, yanındakilerin ve oyuncunun
// yerde gölgesi vardır. Yalnız görüntüdür: çarpışma ve oynanan alan değişmez. WallNeon.SetRoom kurar.
public class BossDepth : MonoBehaviour
{
    public const float Rise = High / 16f; // üst duvar bu kadar yükselir
    const int High = 40, FaceOrder = 3;
    // Gölge, son boss'un bataklık adalarının (1) üstünde, uyarı halkalarının (2) altında
    const int SpotOrder = 1;
    const float SpotZ = -0.01f, SpotAlpha = 0.75f, PlayerFoot = 0.55f, EnemyRadius = 0.6f, FloorLight = 0.8f;
    static readonly Color Dark = new Color(0f, 0f, 0.015f, 1f);

    public static BossDepth Instance { get; private set; }

    private static readonly Sprite[] faces = new Sprite[4];
    private static Sprite floorShade;

    private Material material;
    private RectInt area;
    private SpriteRenderer face, top, left, right;
    private Transform player;
    private readonly List<SpriteRenderer> spots = new List<SpriteRenderer>();
    private readonly List<(SpriteRenderer body, float foot, float scale)> fallen = new List<(SpriteRenderer, float, float)>();

    public void Setup(RectInt inner, Material mat, List<SpriteRenderer> painted)
    {
        Instance = this;
        area = inner;
        material = mat;
        // Adları ArenaLayout.Paint'in boyadığı duvar parçalarıdır
        painted.Add(face = Make("WallFace", FaceOrder));
        painted.Add(top = Make("WallFrame", FaceOrder));
        painted.Add(left = Make("WallFrame", FaceOrder));
        painted.Add(right = Make("WallFrame", FaceOrder));
        var shade = Make("FloorShade", -6);
        shade.sprite = FloorShade(inner.width * 16, inner.height * 16);
        shade.transform.position = inner.center;
        foreach (var l in FindObjectsByType<Light2D>())
            if (l.lightType == Light2D.LightType.Global) l.intensity = FloorLight; // gölge seçilsin
        var p = FindAnyObjectByType<PlayerHealth>();
        if (p != null) player = p.transform;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private SpriteRenderer Make(string partName, int order)
    {
        var go = new GameObject(partName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        if (material != null) sr.sharedMaterial = material;
        sr.sortingOrder = order;
        return sr;
    }

    // Halkanın üst kenarı yukarı taşınır, yanları oraya kadar uzar, araya odanın ön yüzü gelir
    public void SetRoom(int room, Sprite ring)
    {
        face.sprite = Face(room % 4, area.width * 16); // Çekirdek'in odası Dev'inkiyle aynı
        face.transform.position = new Vector3(area.center.x, area.yMax + Rise / 2f, -0.05f);
        Rect r = ring.rect;
        Vector2 mid = r.center, at = area.center;
        float cut = mid.y + area.height * 8 - 2f;                  // iç çizginin hemen altı
        float side = mid.x - area.width * 8 - r.xMin + 2f;
        Cut(top, ring, new Rect(r.xMin, cut, r.width, r.yMax - cut), at + new Vector2(r.xMin - mid.x, cut - mid.y + High) / 16f, -0.06f);
        Cut(left, ring, new Rect(r.xMin, cut - High, side, High), at + new Vector2(r.xMin - mid.x, cut - mid.y) / 16f, -0.055f);
        Cut(right, ring, new Rect(r.xMax - side, cut - High, side, High), at + new Vector2(r.xMax - side - mid.x, cut - mid.y) / 16f, -0.055f);
    }

    private static void Cut(SpriteRenderer sr, Sprite ring, Rect part, Vector2 corner, float z)
    {
        if (sr.sprite != null) Destroy(sr.sprite);
        sr.sprite = Sprite.Create(ring.texture, part, Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
        sr.transform.position = new Vector3(corner.x, corner.y, z);
    }

    // ---------- Gölgeler ----------

    // Yıkılan boss'un ve düşen piyonun çizimi ayrı bir nesnedir
    public void Follow(SpriteRenderer body, float foot, float scale) => fallen.Add((body, foot, scale));

    private void LateUpdate()
    {
        int used = 0;
        foreach (var e in Enemy.Active)
        {
            if (e == null || !e.isActiveAndEnabled) continue;
            if (e is FinalBoss b)
            {
                // Yere girerken ve ışınlanırken küçülür: gölge gövdeden önce kaybolur. Zıplarken büyür, gölge büyümez.
                float k = Mathf.InverseLerp(0.7f, 1f, b.SizeRatio);
                Cast(b.ShadowBody, b.transform.position, b.ShadowFoot, b.ShadowSize, k, ref used);
            }
            else if (e.IsAlive)
            {
                float radius = 0.45f * e.BodyScale * e.transform.lossyScale.y;
                Cast(e.BodySprite, e.transform.position, radius * 1.03f, radius / EnemyRadius, 1f, ref used);
            }
        }
        for (int i = fallen.Count - 1; i >= 0; i--)
        {
            if (fallen[i].body == null) fallen.RemoveAt(i);
            else Cast(fallen[i].body, fallen[i].body.transform.position, fallen[i].foot, fallen[i].scale, 1f, ref used);
        }
        if (player != null && player.gameObject.activeInHierarchy) Put(player.position, PlayerFoot, 0.9f, 1f, ref used);
        for (int i = used; i < spots.Count; i++) if (spots[i].enabled) spots[i].enabled = false;
    }

    private void Cast(SpriteRenderer body, Vector2 at, float foot, float scale, float k, ref int used)
    {
        if (body == null || !body.enabled || !body.gameObject.activeInHierarchy) return;
        k *= Mathf.Min(1f, body.color.a);
        if (k > 0.05f) Put(at, foot, scale, k, ref used);
    }

    private void Put(Vector2 at, float foot, float scale, float k, ref int used)
    {
        if (used == spots.Count)
        {
            var made = Make("Shadow", SpotOrder);
            made.sprite = ArenaDepth.Spot;
            spots.Add(made);
        }
        var s = spots[used++];
        s.enabled = true;
        s.transform.position = new Vector3(at.x + 0.12f * scale, at.y - foot, SpotZ);
        s.transform.localScale = new Vector3(scale, scale, 1f);
        s.color = new Color(Dark.r, Dark.g, Dark.b, SpotAlpha * k);
    }

    // ---------- Çizimler (gri; duvar rengiyle boyanır) ----------

    // Duvar dibi koyudur, kenarlara doğru yumuşar
    private static Sprite FloorShade(int w, int h) => floorShade != null ? floorShade : floorShade = ArenaDepth.Draw(w, h, Vector4.zero, (x, y) =>
    {
        float a = 0.6f * Mathf.Clamp01(1f - (h - 1 - y) / 26f);
        a = Mathf.Max(a, 0.5f * Mathf.Clamp01(1f - Mathf.Min(x, w - 1 - x) / 22f), 0.3f * Mathf.Clamp01(1f - y / 18f));
        return new Color(Dark.r, Dark.g, Dark.b, Mathf.Round(a * 10f) / 10f);
    });

    private static Sprite Face(int room, int w)
    {
        if (faces[room] != null) return faces[room];
        return faces[room] = ArenaDepth.Draw(w, High, Vector4.zero, (x, y) =>
        {
            float v;
            if (y < 1) v = 0.45f;
            else if (y >= High - 3) v = y == High - 3 ? 0.06f : 0.1f; // tepenin altındaki gölge
            else v = (room == 0 ? Panels(x, y) : room == 1 ? Castle(x, y) : room == 2 ? Barrier(x, y) : Mossy(x, y)) * Mathf.Lerp(0.55f, 1.15f, y / (float)High);
            return new Color(v, v, v, 1f);
        });
    }

    private static float Noise(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.55f, 1f);

    // Dev: oluklu metal, aralıklı direkler
    private static float Panels(int x, int y)
    {
        int m = x % 96;
        if (m < 6) return m == 0 || m == 5 ? 0.12f : 0.42f;
        int p = (x - 6) % 12;
        float v = p < 2 ? 0.09f : p < 5 ? 0.2f : p < 8 ? 0.26f : p < 10 ? 0.18f : 0.12f;
        if (y == High - 8 || y == High - 9) v = 0.4f;
        return y == 5 ? v * 0.5f : v;
    }

    // Vezir: kale duvarı, kemerli pencereler
    private static float Castle(int x, int y)
    {
        int m = x % 96 - 40;
        if (m >= 0 && m < 16 && y >= 6)
        {
            const int arch = 26;
            float cx = m - 7.5f, d = cx * cx + (y - arch) * (y - arch);
            if (y < arch || d <= 64f) return (y < arch ? m == 0 || m == 15 : d > 46f) ? 0.38f : 0.02f;
        }
        int row = y / 8, bx = x + row % 2 * 8;
        if (y % 8 == 0 || bx % 16 == 0) return 0.06f;
        return 0.17f + 0.06f * Noise(bx / 16, row) + (y % 8 == 7 ? 0.07f : 0f);
    }

    // Yarışçı: beton bariyer blokları, üstünde damalı şerit
    private static float Barrier(int x, int y)
    {
        int m = x % 72;
        if (y >= 26) return y == 26 ? 0.06f : ((x / 6 + (y - 27) / 5) % 2 == 0 ? 0.36f : 0.08f);
        if (m == 0 || m == 71) return 0.04f;
        float v = y < 9 ? 0.24f : 0.16f;                      // altı dışa doğru genişler, ışık alır
        if (y == 9) v = 0.3f; else if (y == 25) v = 0.26f;
        if (m == 1) v *= 1.4f;
        if (y >= 2 && y <= 4 && m >= 28 && m <= 43) v = 0.05f; // su oluğu
        return v * (0.92f + 0.16f * Noise(x / 3, y / 3));
    }

    // Mantar: tepesinden yosun sarkan taş
    private static float Mossy(int x, int y)
    {
        int drip = (int)(5f + 14f * Noise(x / 5, 7) * Noise(x / 23, 2) + 3f * Noise(x / 2, 9));
        if (y > High - 3 - drip) return 0.3f + 0.2f * Noise(x, y);
        if (y > High - 5 - drip) return 0.05f;
        if (y < 4f + 3f * Noise(x / 4, 5)) return 0.26f * (0.7f + 0.3f * Noise(x, y));
        int row = y / 10, bx = x + (int)(Noise(row, 3) * 20f) + row * 9;
        if (y % 10 == 0 || bx % 22 == 0) return 0.04f;
        return 0.13f + 0.09f * Noise(bx / 22, row) + (y % 10 == 9 || bx % 22 == 1 ? 0.05f : 0f);
    }
}

using System.Collections.Generic;
using UnityEngine;

// Evin derinliği (GDD 12.0): eşyaların ve kişilerin yere düşen gölgesi, duvar diplerinin kararması,
// pencerenin dışının odadan yavaş kayması. Ayrı çizim yok: gölge eşyanın kendi resmidir, ışıktan öteye yatırılır.
// HomeHouse kurar. Yalnız görüntüdür; çarpışmaya ve sıralamaya dokunmaz.
public class HomeDepth : MonoBehaviour
{
    private sealed class Room
    {
        public Vector2[] lights;      // odanın ortasına göre: gölgeler bunlardan öteye düşer (yakındaki ağır basar)
        public float floor = NoShade; // yerin duvarla birleştiği yükseklik; yoksa duvar dibi kararmaz (köşeli koridor, sokak)
        public float strength = 0.8f;
    }

    private const float NoShade = -99f, WidestRoom = 45f;
    private const float Length = 0.55f, TallFrom = 2.2f, Lean = 0.55f, NearLight = 2.5f, FootIn = 0.1f;
    private const int OnWall = -900; // bundan arkadakiler duvarda asılıdır (banyo aynası)
    private const int ShadowOrder = -930, BackOrder = -1000; // yerin, halının ve kabloların üstünde, eşyaların altında

    // Oyunun evi: HomeHouse'taki oda sırası
    static readonly Room[] Night =
    {
        new Room { lights = new[] { new Vector2(0f, 3f) }, floor = 1.9f },                                  // çocuğun odası: televizyon
        new Room { lights = new[] { new Vector2(-15.6f, 1f), new Vector2(-6.9f, 4.3f), new Vector2(9f, 4.3f), new Vector2(15.5f, 1f) } },
        new Room { lights = new[] { new Vector2(-4.1f, 2f), new Vector2(8.1f, 2.6f) }, floor = 1f },        // salon: ayaklı lamba, büfe
        new Room { lights = new[] { new Vector2(-2.2f, 4f) }, floor = 1f },                                 // mutfak: pencere
        new Room { lights = new[] { new Vector2(0.9f, 3.8f) }, floor = 1f },                                // banyo: ayna
        new Room { lights = new[] { new Vector2(-3.8f, 2.9f), new Vector2(3.7f, 2.9f) }, floor = 1f },      // yatak odası: iki abajur
        new Room { lights = new[] { new Vector2(0f, 4f) }, floor = 1f },                                    // çamaşırlık
    };
    // Gerçek ev: oda, koridor, evin önü (akşam güneşi soldan ve arkadan)
    static readonly Room[] Real =
    {
        new Room { lights = new[] { new Vector2(-4.5f, 4.7f), new Vector2(4.5f, 4.7f) }, floor = 1.9f, strength = 0.6f },
        new Room { lights = new[] { new Vector2(-6.9f, 4.3f), new Vector2(9f, 4.3f) }, strength = 0.6f },
        new Room { lights = new[] { new Vector2(-400f, 300f) }, strength = 0.45f },
    };

    static readonly HashSet<string> Casters = new HashSet<string>
    {
        "Child", "Pilot", "Courier", "Van", "Cat",
        "Bed", "Desk", "Chair", "Bag", "Chest", "Nightstand", "Blocks", "Ball", "Truck", "TruckMove", "Shelf", "Tv",
        "PlantL", "PlantR", "PhoneTable", "Shoes",
        "Arcade", "Buffet", "CoffeeTable", "Armchair", "Sofa",
        "Table", "ChairsBack", "ChairsFront", "Fridge", "Counter",
        "Chess", "Toilet", "Basin", "Tub", "Hamper",
        "Stands", "Vanity", "Stool", "Hide", "Wardrobe", "Dumbbell",
        "Ironing", "Plant", "Bucket", "WasherL", "Basket",
        "Tree", "TreeA", "TreeB", "TreeC", "BushA", "BushB", "BushC", "BushD", "BushE", "BushF", "BushG",
        "Mail", "Bin", "Sign", "Hydrant", "Parcel", "Bike", "Lamp", "Lamps",
    };

    private sealed class Shadow
    {
        public SpriteRenderer source;
        public MeshRenderer view;
        public Mesh mesh;
        public MaterialPropertyBlock block;
        public Room room;
        public Vector2 center, half;
        public Sprite sprite;
        public Vector3 at;
        public bool flip;
        public float alpha;
    }

    private readonly List<Shadow> shadows = new List<Shadow>();
    private readonly List<WindowView> windows = new List<WindowView>();
    private HomeHouse house;
    private Room[] rooms;
    private Transform child;
    private Material flat;

    public void Setup(HomeHouse owner, Transform kid)
    {
        house = owner;
        child = kid;
        rooms = house.RoomCount > Real.Length ? Night : Real;
        var all = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
        foreach (var r in all)
            if (r.gameObject.scene == gameObject.scene && r.sprite != null && (r.name == "BackGlow" || r.name == "NightSky" || r.name == "SkyEvening" || r.name == "SkyDay"))
            {
                if (flat == null) flat = r.sharedMaterial; // ışıksız sprite malzemesi
                int at = RoomAt(r.bounds.center);
                if (at < 0 || r.bounds.size.x > WidestRoom) continue; // sokağın göğü pencere değildir
                var w = WindowView.Take(r);
                if (w == null) continue;
                w.Room = at;
                windows.Add(w);
            }
        if (flat == null) return;
        foreach (var r in all)
            if (r.gameObject.scene == gameObject.scene && Casters.Contains(r.name) && r.sortingOrder > OnWall) Add(r);
        for (int i = 0; i < rooms.Length; i++)
            if (rooms[i].floor > NoShade) Shade(i);
    }

    private int RoomAt(Vector2 p)
    {
        for (int i = 0; i < rooms.Length; i++)
        {
            Vector2 d = p - house.Center(i), h = house.HalfSize(i) + Vector2.one * 2f;
            if (Mathf.Abs(d.x) < h.x && Mathf.Abs(d.y) < h.y) return i;
        }
        return -1;
    }

    private void Add(SpriteRenderer source)
    {
        var go = new GameObject("Shadow");
        go.transform.SetParent(transform, false);
        var s = new Shadow { source = source, mesh = new Mesh(), block = new MaterialPropertyBlock() };
        s.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
        s.view = go.AddComponent<MeshRenderer>();
        s.view.sharedMaterial = flat;
        s.view.sortingOrder = ShadowOrder;
        s.view.enabled = false;
        shadows.Add(s);
    }

    private void OnDestroy()
    {
        foreach (var s in shadows) Destroy(s.mesh);
        foreach (var w in windows) w.Free();
    }

    private void LateUpdate()
    {
        if (flat == null) return;
        int now = house.Room;
        foreach (var s in shadows) Follow(s, now);
        float side = Mathf.Clamp((child.position.x - house.Center(now).x) / house.HalfSize(now).x, -1f, 1f);
        foreach (var w in windows) if (w.Room == now) w.Slide(side);
    }

    // Yalnız bulunulan odanın gölgeleri görünür; eşya kıpırdamadıkça şekil yeniden hesaplanmaz
    private void Follow(Shadow s, int now)
    {
        var r = s.source;
        bool on = r != null && r.enabled && r.gameObject.activeInHierarchy && r.sprite != null && r.color.a > 0.02f;
        if (on)
        {
            Vector2 d = (Vector2)r.transform.position - house.Center(now), h = house.HalfSize(now) + Vector2.one * 2f;
            on = Mathf.Abs(d.x) < h.x && Mathf.Abs(d.y) < h.y;
        }
        if (s.view.enabled != on) s.view.enabled = on;
        if (!on) return;
        if (s.sprite == r.sprite && s.at == r.transform.position && s.flip == r.flipX && s.alpha == r.color.a && s.room == rooms[now]) return;
        s.room = rooms[now];
        s.center = house.Center(now);
        s.half = house.HalfSize(now);
        s.at = r.transform.position;
        s.flip = r.flipX;
        s.alpha = r.color.a;
        Shape(s);
    }

    private void Shape(Shadow s)
    {
        var sprite = s.source.sprite;
        Vector2[] v = sprite.vertices;
        float low = float.MaxValue, high = float.MinValue, left = float.MaxValue, right = float.MinValue;
        foreach (var p in v)
        {
            low = Mathf.Min(low, p.y);
            high = Mathf.Max(high, p.y);
            left = Mathf.Min(left, p.x);
            right = Mathf.Max(right, p.x);
        }
        float tall = high - low, turn = s.flip ? -1f : 1f;
        var foot = new Vector2(s.at.x + turn * (left + right) * 0.5f, s.at.y + low + FootIn);
        float lean = LeanAt(s, foot), length = Length * Mathf.Min(1f, TallFrom / Mathf.Max(0.1f, tall));

        var points = new Vector3[v.Length];
        var colors = new Color[v.Length];
        float wall = s.half.x - 0.5f; // gölge duvarın dışına taşmaz
        for (int i = 0; i < v.Length; i++)
        {
            float up = v[i].y - low;
            points[i] = new Vector3(Mathf.Clamp(s.at.x + turn * v[i].x + up * lean, s.center.x - wall, s.center.x + wall), foot.y - up * length, 0f);
            colors[i] = new Color(0f, 0f, 0.02f, s.room.strength * s.alpha * (1f - 0.5f * up / Mathf.Max(0.5f, tall))); // uca doğru açılır
        }
        s.mesh.Clear();
        s.mesh.vertices = points;
        s.mesh.uv = sprite.uv;
        s.mesh.colors = colors;
        s.mesh.triangles = System.Array.ConvertAll(sprite.triangles, t => (int)t);
        s.mesh.RecalculateBounds();
        if (s.sprite == sprite) return;
        s.sprite = sprite;
        s.block.SetTexture("_MainTex", sprite.texture);
        s.view.SetPropertyBlock(s.block);
    }

    // Işıktan öteye yatma: birden çok ışıkta yakın olan ağır basar, yürürken yön birden değişmez
    private static float LeanAt(Shadow s, Vector2 foot)
    {
        float sum = 0f, weight = 0f;
        foreach (var l in s.room.lights)
        {
            Vector2 d = foot - (s.center + l);
            float w = 1f / (1f + d.sqrMagnitude);
            sum += w * Mathf.Clamp(d.x / Mathf.Max(NearLight, -d.y), -1f, 1f);
            weight += w;
        }
        return weight > 0f ? sum / weight * Lean : 0f;
    }

    // Duvar tepesi, duvar dibi ve yan kenarlar kademe kademe kararır
    private void Shade(int room)
    {
        const int Steps = 10, FootPixels = 14, SidePixels = 26;
        Vector2 half = house.HalfSize(room);
        int w = Mathf.RoundToInt(half.x * 32f), h = Mathf.RoundToInt(half.y * 32f);
        float floor = (rooms[room].floor + half.y) * 16f;
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = y >= floor ? 0.5f * (y - floor) / (h - floor) : 0.5f * Mathf.Clamp01(1f - (floor - y) / FootPixels);
                a = Mathf.Max(a, 0.55f * Mathf.Clamp01(1f - Mathf.Min(x, w - 1 - x) / (float)SidePixels));
                pixels[y * w + x] = new Color(0f, 0f, 0.03f, Mathf.Round(a * Steps) / Steps);
            }
        var art = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        art.SetPixels32(pixels);
        art.Apply(false, true);
        var go = new GameObject("Shade");
        go.transform.SetParent(transform, false);
        go.transform.position = (Vector3)house.Center(room) + Vector3.back * 0.1f; // arka resimle aynı sırada, onun önünde: pencere ve lambalar kararmaz
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = Sprite.Create(art, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        r.sharedMaterial = flat;
        r.sortingOrder = BackOrder;
    }
}

// Pencerenin dışı: camın biçimi yerinde durur, içindeki manzara yürüdükçe birkaç piksel kayar. Çıtaların arkası yandaki pikselle dolar.
public class WindowView
{
    private const int MaxSlide = 4, MinWidth = 20, Bar = 3; // Bar: camı bölen çıtanın eni; MinWidth'ten dar parçalar lambadır, kaymaz

    public int Room;
    private Texture2D art;
    private Sprite sprite;
    private Color32[] still, scene, moved;
    private readonly List<Vector2Int> spans = new List<Vector2Int>();
    private int width, height, last = int.MinValue;

    public static WindowView Take(SpriteRenderer r)
    {
        var from = r.sprite;
        Rect q = from.textureRect;
        var v = new WindowView { width = (int)q.width, height = (int)q.height };
        var rt = RenderTexture.GetTemporary(from.texture.width, from.texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var old = RenderTexture.active;
        Graphics.Blit(from.texture, rt);
        RenderTexture.active = rt;
        v.art = new Texture2D(v.width, v.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        v.art.ReadPixels(q, 0, 0);
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(rt);
        v.still = v.art.GetPixels32();
        v.FindSpans();
        if (v.spans.Count == 0)
        {
            Object.Destroy(v.art);
            return null;
        }
        v.Fill();
        v.moved = (Color32[])v.still.Clone();
        v.art.Apply();
        Vector2 pivot = from.pivot - from.textureRectOffset;
        v.sprite = Sprite.Create(v.art, new Rect(0, 0, v.width, v.height), new Vector2(pivot.x / v.width, pivot.y / v.height), from.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        r.sprite = v.sprite;
        return v;
    }

    // Yan yana dolu sütunlar bir penceredir
    private void FindSpans()
    {
        int start = -1, end = -1;
        for (int x = 0; x <= width + Bar; x++)
        {
            bool full = false;
            for (int y = 0; x < width && y < height && !full; y++) full = still[y * width + x].a > 127;
            if (full)
            {
                if (start < 0) start = x;
                end = x;
            }
            else if (start >= 0 && x - end > Bar)
            {
                if (end - start + 1 >= MinWidth) spans.Add(new Vector2Int(start, end));
                start = -1;
            }
        }
    }

    private void Fill()
    {
        scene = (Color32[])still.Clone();
        foreach (var s in spans)
            for (int y = 0; y < height; y++)
                for (int x = s.x; x <= s.y; x++)
                {
                    if (still[y * width + x].a > 127) continue;
                    for (int d = 1; d <= s.y - s.x; d++)
                    {
                        if (x - d >= s.x && still[y * width + x - d].a > 127) { scene[y * width + x] = still[y * width + x - d]; break; }
                        if (x + d <= s.y && still[y * width + x + d].a > 127) { scene[y * width + x] = still[y * width + x + d]; break; }
                    }
                }
    }

    // side: çocuk odanın solunda -1, sağında 1
    public void Slide(float side)
    {
        int shift = Mathf.RoundToInt(side * MaxSlide);
        if (shift == last) return;
        last = shift;
        foreach (var s in spans)
            for (int y = 0; y < height; y++)
                for (int x = s.x; x <= s.y; x++)
                    if (still[y * width + x].a > 127) moved[y * width + x] = scene[y * width + Mathf.Clamp(x - shift, s.x, s.y)];
        art.SetPixels32(moved);
        art.Apply();
    }

    public void Free()
    {
        Object.Destroy(sprite);
        Object.Destroy(art);
    }
}

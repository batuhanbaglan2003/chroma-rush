using UnityEngine;

// Daralan arena özel raundu (GDD 0.43, 0.47): arenanın kendi neon çevre duvarı, dalganın renginde,
// dört kenardan içeri kayar; alan ~%60'ına iner, raund bitince geri açılır. Önce 1,5 sn yanıp söner (uyarı).
// Duvarın ötesi karanlık boşluktur, hiçbir şey görünmez. Duvar zararsız ama katıdır: oyuncuyu ve düşmanları
// önüne katıp içeri süpürür, kimse dışarı çıkamaz. Duvar blokları yerinde kalır (boşluğun altında görünmez).
public class ArenaShrink : MonoBehaviour
{
    static readonly Vector2 Full = new Vector2(32f, 20f); // arena iç alanının yarısı
    const float TargetScale = 0.775f;  // her kenar: 0,775² ≈ alan %60
    const float WarnTime = 1.5f, CloseTime = 4f, OpenTime = 1f;
    const float PlayerMargin = 0.35f, EnemyMargin = 0.45f;
    const float VoidSize = 80f;          // boşluk dikdörtgenlerinin kalınlığı (ekranın dışına taşsın)
    const int FrameOrder = ArenaDepth.CapOrder, VoidOrder = ArenaDepth.CapOrder; // blokların yüksek üstünü de örter; mermilerin (8) altında
    const float ShakeEvery = 0.3f;

    enum State { Off, Warn, Closing, Closed, Opening }

    static ArenaShrink instance;
    private State state;
    private float timer, shakeTimer;
    private Vector2 half = Full, openFrom;
    private SpriteRenderer frame, face;
    private readonly System.Collections.Generic.HashSet<SpriteRenderer> buried = new System.Collections.Generic.HashSet<SpriteRenderer>();
    private readonly SpriteRenderer[] voids = new SpriteRenderer[4];
    private Rigidbody2D playerBody;

    // Sınır etkinse (uyarı dahil) ve şu anki yarı boyutu. WaveSpawner yeni düşmanları bunun içinde çıkarır.
    public static bool Active => instance != null && instance.state != State.Off;
    public static Vector2 Half => instance != null && instance.state != State.Off ? instance.half : Full;

    private void Awake() => instance = this;
    private void OnDestroy() { if (instance == this) instance = null; }

    public void Begin()
    {
        if (playerBody == null)
        {
            var ph = FindAnyObjectByType<PlayerHealth>();
            if (ph != null) ph.TryGetComponent(out playerBody);
        }
        EnsureVisuals();
        state = State.Warn;
        timer = 0f;
        half = Full;
        Place(0f);
    }

    // Raund bitti (ya da tur bitti): duvar geri açılır
    public void End()
    {
        if (state == State.Off || state == State.Opening) return;
        if (state == State.Warn) { Hide(); return; }
        state = State.Opening;
        timer = 0f;
        openFrom = half;
    }

    private void EnsureVisuals()
    {
        var layout = ArenaLayout.Instance;
        if (layout == null) return;
        if (frame == null) frame = layout.MakeFrame(FrameOrder);
        Color bg = Camera.main != null ? Camera.main.backgroundColor : Color.black;
        bg.a = 1f;
        for (int i = 0; i < 4; i++)
            if (voids[i] == null) voids[i] = layout.MakeVoid(bg, VoidOrder);
        SetVisible(true);
    }

    private void Update()
    {
        if (state == State.Off) return;
        timer += Time.deltaTime;
        float jitter = 0f;
        switch (state)
        {
            case State.Warn:
                // Duvar yerinde beyaz yanıp söner
                if (frame != null) frame.color = Mathf.FloorToInt(timer * 10f) % 2 == 0 ? Color.white * 1.6f : Color.white * 0.6f;
                if (timer >= WarnTime)
                {
                    state = State.Closing;
                    timer = 0f;
                    ArenaLayout.Instance?.Repaint();
                    CameraShake.Shake(0.15f, 0.15f);
                }
                break;
            case State.Closing:
            {
                float k = Mathf.Clamp01(timer / CloseTime);
                half = Vector2.Lerp(Full, Full * TargetScale, k * k * (3f - 2f * k));
                jitter = 0.04f; // kayarken hafif titrer
                shakeTimer -= Time.deltaTime;
                if (shakeTimer <= 0f) { shakeTimer = ShakeEvery; CameraShake.Shake(0.06f, 0.12f); }
                if (k >= 1f) { state = State.Closed; CameraShake.Shake(0.2f, 0.2f); }
                break;
            }
            case State.Opening:
            {
                float k = Mathf.Clamp01(timer / OpenTime);
                half = Vector2.Lerp(openFrom, Full, k * k);
                if (k >= 1f) { Hide(); return; }
                break;
            }
        }
        Place(jitter);
    }

    // Duvar katıdır: dışarıda kalan oyuncu ve düşmanlar sınırın içine alınır, dışa doğru hızları silinir
    private void FixedUpdate()
    {
        if (state != State.Closing && state != State.Closed) return;
        if (playerBody != null) KeepInside(playerBody, PlayerMargin);
        foreach (var e in Enemy.Active)
            if (e.IsAlive && e.TryGetComponent(out Rigidbody2D rb)) KeepInside(rb, EnemyMargin * e.BodyScale);
    }

    private void KeepInside(Rigidbody2D rb, float margin)
    {
        Vector2 p = rb.position;
        float mx = half.x - margin, my = half.y - margin;
        Vector2 c = new Vector2(Mathf.Clamp(p.x, -mx, mx), Mathf.Clamp(p.y, -my, my));
        if (c == p) return;
        rb.position = c;
        Vector2 v = rb.linearVelocity;
        if (c.x != p.x && Mathf.Sign(v.x) == Mathf.Sign(p.x)) v.x = 0f;
        if (c.y != p.y && Mathf.Sign(v.y) == Mathf.Sign(p.y)) v.y = 0f;
        rb.linearVelocity = v;
    }

    // Duvar halkası sınırın hemen dışında (bir kare kalın), boşluk halkanın dışında
    private void Place(float jitter)
    {
        Vector2 off = jitter > 0f ? Random.insideUnitCircle * jitter : Vector2.zero;
        if (frame != null)
        {
            // Üst duvarın ön yüzü halkanın içinde (ArenaLayout.AddDrawn'daki gibi)
            const float faceH = ArenaDepth.FaceHeight;
            frame.transform.position = new Vector3(off.x, off.y + faceH / 2f, ArenaDepth.FrontZ);
            frame.size = half * 2f + new Vector2(2f, 2f + faceH);
            if (face == null) face = ArenaDepth.Part("WallFace", frame.transform, ArenaDepth.Face, Vector3.zero, Vector2.one, FrameOrder, frame.sharedMaterial);
            face.enabled = frame.enabled;
            face.color = frame.color;
            face.transform.position = new Vector3(off.x, off.y + half.y + faceH / 2f, ArenaDepth.FrontZ);
            face.size = new Vector2(half.x * 2f, faceH);
        }
        float ox = half.x + 1f, oy = half.y + 1f, t = VoidSize;
        SetRect(voids[0], new Vector2(0f, oy + ArenaDepth.FaceHeight + t / 2f), new Vector2(2f * (ox + t), t)); // üst
        SetRect(voids[1], new Vector2(0f, -oy - t / 2f), new Vector2(2f * (ox + t), t)); // alt
        // Yanlar üst duvarın tepesine kadar uzanır: arada eski duvardan parça kalmasın
        const float rise = ArenaDepth.FaceHeight;
        SetRect(voids[2], new Vector2(-ox - t / 2f, rise / 2f), new Vector2(t, 2f * oy + rise)); // sol
        SetRect(voids[3], new Vector2(ox + t / 2f, rise / 2f), new Vector2(t, 2f * oy + rise));  // sağ
        HideBuried(on: true);
    }

    // Alt duvarın ötesinde kalan blokların yüksek üstü içeri taşmasın
    private void HideBuried(bool on)
    {
        var layout = ArenaLayout.Instance;
        if (layout == null) return;
        foreach (var (rect, parts) in layout.BlockParts)
        {
            bool under = on && rect.yMax <= -half.y;
            foreach (var p in parts)
            {
                if (p == null) continue;
                if (under && p.enabled)
                {
                    p.enabled = false;
                    buried.Add(p);
                }
                else if (!under && buried.Remove(p)) p.enabled = true;
            }
        }
    }

    private static void SetRect(SpriteRenderer sr, Vector2 center, Vector2 size)
    {
        if (sr == null) return;
        sr.transform.position = new Vector3(center.x, center.y, (ArenaDepth.CapZ + ArenaDepth.FrontZ) / 2f);
        sr.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private void SetVisible(bool on)
    {
        if (frame != null) frame.enabled = on;
        if (face != null) face.enabled = on;
        foreach (var v in voids) if (v != null) v.enabled = on;
    }

    private void Hide()
    {
        state = State.Off;
        half = Full;
        HideBuried(on: false);
        SetVisible(false);
    }
}

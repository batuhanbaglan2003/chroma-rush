using TMPro;
using UnityEngine;

// Vurulan düşmanın üstünden yükselip sönen hasar sayısı (GDD 13.1).
// Yazılar HUD'da durur, dünya konumu her karede ekrana çevrilir (piksel font keskin kalsın diye).
public class DamageNumbers : MonoBehaviour
{
    const int Max = 40;          // aynı anda en fazla bu kadar sayı, fazlası en eskinin yerine geçer
    const float Life = 0.6f;
    const float Rise = 0.9f;     // ömrü boyunca bu kadar birim yükselir

    private struct Entry
    {
        public TextMeshProUGUI text;
        public Vector2 world;
        public float age;
        public bool alive;
        public Color color;
        public float life;
    }

    private RectTransform root;
    private readonly Entry[] entries = new Entry[Max];
    private int next;
    private Camera cam;
    private Canvas canvas;

    public void Build(RectTransform parent, Vector2 viewHalfSize)
    {
        root = Ui.Stretch(parent, "DamageNumbers");
        canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
        for (int i = 0; i < Max; i++)
        {
            var t = Ui.Text(Ui.Rect(root, "Num" + i, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 16)),
                "", 12, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enabled = false;
            entries[i].text = t;
        }
        Enemy.Damaged += OnDamaged;
        FinalBoss.WrongWeapon += OnWrongWeapon;
        current = this;
    }

    private void OnDestroy()
    {
        Enemy.Damaged -= OnDamaged;
        FinalBoss.WrongWeapon -= OnWrongWeapon;
        if (current == this) current = null;
    }

    private static DamageNumbers current;
    private float warned = -9f;

    // Dünyada bir noktanın üstünde kısa yazı ("ŞİMDİ VUR!")
    public static void Say(Vector2 world, string text, Color color, float life)
    {
        if (current == null || current.root == null) return;
        ref Entry e = ref current.entries[current.next];
        current.next = (current.next + 1) % Max;
        e.world = world;
        e.age = 0f;
        e.life = life;
        e.alive = true;
        e.text.text = text;
        e.color = color;
        e.text.fontStyle = FontStyles.Bold;
        e.text.enabled = true;
    }

    // İşlemeyen silahla vurunca hangisinin işlediği yazar; seri silah ekranı doldurmasın diye arada bir
    private void OnWrongWeapon(FinalBoss boss)
    {
        if (Time.time - warned < 1.2f) return;
        warned = Time.time;
        Say((Vector2)boss.transform.position + Vector2.down * 4.7f, BossArena.RuleText(boss.ColorType), Ui.White, 1.1f);
    }

    private void OnDamaged(Enemy enemy, float amount, bool colorBonus)
    {
        if (root == null) return;
        Vector2 position = enemy.transform.position;
        ref Entry e = ref entries[next];
        next = (next + 1) % Max;
        e.world = position + new Vector2(Random.Range(-0.3f, 0.3f), 0.5f);
        e.age = 0f;
        e.life = Life;
        e.alive = true;
        e.text.text = Mathf.Max(1, Mathf.RoundToInt(amount)).ToString();
        // Renk bonusuyla vurulan düşmanın sayısı onun renginde ve kalın yazar
        e.color = colorBonus ? enemy.ColorType.ToColor() : Ui.White;
        e.text.fontStyle = colorBonus ? FontStyles.Bold : FontStyles.Normal;
        e.text.enabled = true;
    }

    private void LateUpdate()
    {
        if (root == null) return;
        if (cam == null && Camera.main != null) cam = Camera.main;
        if (cam == null) return;

        for (int i = 0; i < Max; i++)
        {
            ref Entry e = ref entries[i];
            if (!e.alive) continue;

            e.age += Time.deltaTime;
            if (e.age >= e.life)
            {
                e.alive = false;
                e.text.enabled = false;
                continue;
            }

            float k = e.age / e.life;
            Vector2 world = e.world + Vector2.up * Rise * (1f - (1f - k) * (1f - k));
            // 0.71: arayüz görüntüyle aynı camda büküldüğü için dünya noktası doğrudan tuvale çevrilir, sayı düşmanın tam üstünde kalır
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, cam.WorldToScreenPoint(world), canvas.worldCamera, out Vector2 local);
            e.text.rectTransform.anchoredPosition = local;
            Color c = e.color;
            c.a = k < 0.5f ? 1f : 1f - (k - 0.5f) * 2f;
            e.text.color = c;
        }
    }
}

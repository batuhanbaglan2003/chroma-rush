using System.Collections;
using UnityEngine;

// Kasete ilk girişte, dalgalardan önce boss'un kendisi gelir, konuşur ve gider (docs/DIYALOG_YENI.md). Burada yalnız çizimi vardır, dövüşmez.
// Dev ses kaydı gibi takılır; Vezir sonunda boşluğa dönüp karşılamasını baştan alır; Yarışçı duramaz, her sözünde öbür yandan geçer;
// Mantar uzakta durur, konuştukça geri çekilir, arada kendiliğinden ezilip kabarır. RoundManager.Start çağırır.
public class BossVisit : MonoBehaviour
{
    [SerializeField] private GuideTalk talk;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Sprite[] brawler; // idle 2, walk 4
    [SerializeField] private Sprite[] queen;   // idle 2, vanish 2
    [SerializeField] private Sprite[] racer;   // drive: 8 yön
    [SerializeField] private Sprite[] shroom;  // idle 2, crouch 1

    private const float Height = 1.6f, FrameTime = 0.4f, StepTime = 0.13f, Radius = 1.4f;
    private const float RoadHalf = 19f, RoadHeight = 3.4f, RoadTime = 1.5f, HeadReach = 6f; // Yarışçı'nın yolu
    private const float SquashEvery = 2.4f, SquashTime = 0.45f;

    public static BossVisit Current { get; private set; }

    private BossTalk chat;
    private int id, crossed;
    private Transform head; // balonun izlediği yer
    private Vector2 spot;
    private float road = 1f;
    private bool leaving;

    private void Awake()
    {
        Current = this;
        body.enabled = false;
    }

    private void OnDestroy() { if (Current == this) Current = null; }

    public static bool Wanted => Current != null && !GameState.Instance.ArcadeRun && !GameState.Instance.ReplayWaves && BossTalk.Wanted(GameState.Instance.Mission, after: false);

    private Vector2 Kid => player.transform.position;

    public IEnumerator Play()
    {
        id = GameState.Instance.Mission;
        head = new GameObject("VisitHead").transform;
        head.SetParent(transform, false);
        body.color = ((EnemyColor)id).ToColor();
        chat = gameObject.AddComponent<BossTalk>();
        yield return chat.Run(id, false, head, Height, player, talk, Enter, Leave);
        body.enabled = false;
        Destroy(chat);
        Destroy(head.gameObject);
    }

    // ---- Geliş ve gidiş
    private IEnumerator Enter()
    {
        if (id == 2) { crossed = -1; PlaceRacer(); body.enabled = true; yield break; }
        spot = id == 3 ? FreeSpot(6.5f, 0f) : FreeSpot(0f, 4.2f);
        body.sprite = Frames[0];
        body.flipX = false;
        Put(spot);
        yield return Flicker(true);
        yield return new WaitForSeconds(0.4f);
    }

    private IEnumerator Leave()
    {
        leaving = true;
        body.transform.localScale = Vector3.one;
        switch (id)
        {
            case 0: // sırtını döner, uzaklaşırken kaybolur
                body.flipX = true;
                for (float t = 0f; t < 0.7f; t += Time.deltaTime)
                {
                    body.sprite = brawler[2 + (int)(t / StepTime) % (brawler.Length - 2)];
                    Put(spot + Vector2.up * (t * 1.6f));
                    yield return null;
                }
                break;
            case 1:
                body.sprite = queen[2];
                yield return new WaitForSeconds(0.2f);
                body.sprite = queen[3];
                break;
            case 2:
                while (road < 1f) yield return null;
                body.enabled = false;
                yield break;
            case 3: // zıplaya zıplaya kaçar
                Vector2 away = spot.x >= Kid.x ? Vector2.right : Vector2.left;
                for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                {
                    float hop = Mathf.Abs(Mathf.Sin(t / 0.8f * Mathf.PI * 3f));
                    body.sprite = shroom[hop < 0.25f ? 2 : 0];
                    Put(spot + away * (t * 6f) + Vector2.up * (hop * 0.7f));
                    yield return null;
                }
                break;
        }
        yield return Flicker(false);
        yield return new WaitForSeconds(0.3f);
    }

    // Karıncalanarak belirir ya da kaybolur
    private IEnumerator Flicker(bool on)
    {
        CrtEffect.Glitch(0.4f);
        Sfx.Play(Sfx.Lib?.dash, 0.6f);
        for (int i = 0; i < 3; i++)
        {
            body.enabled = on;
            yield return new WaitForSeconds(0.07f);
            body.enabled = !on;
            yield return new WaitForSeconds(0.05f);
        }
        body.enabled = on;
    }

    // ---- Konuşurken
    private Sprite[] Frames => id switch { 0 => brawler, 1 => queen, 2 => racer, _ => shroom };

    private void Update()
    {
        if (chat == null || !body.enabled || leaving || Time.deltaTime <= 0f) return;
        if (id == 2) { Drive(); return; }
        if (chat.Line < 0) return;
        body.sprite = Frames[(int)(Time.time / FrameTime) % 2];
        if (id == 0) // takılan sözünde görüntüsü de takılır
        {
            bool stuck = chat.Line == 2;
            if (stuck) body.sprite = brawler[0];
            Put(spot + (stuck ? new Vector2(((int)(Time.time * 14f) % 2) / 8f, 0f) : Vector2.zero));
        }
        else if (id == 1) body.flipX = chat.Line == 7; // boşluğa döner
        else Cower();
    }

    private int stepped;

    private void Cower()
    {
        if (chat.Line > stepped) // çocuk konuştukça geri çekilir
        {
            stepped = chat.Line;
            Vector2 back = spot + (spot.x >= Kid.x ? Vector2.right : Vector2.left) * 0.6f;
            if (!chat.BossSpeaks && Clear(back)) spot = back;
        }
        float t = Time.time % SquashEvery, k = t < SquashTime ? Mathf.Sin(t / SquashTime * Mathf.PI) : 0f;
        body.transform.localScale = new Vector3(1f + 0.25f * k, 1f - 0.45f * k, 1f);
        Put(Vector2.MoveTowards(body.transform.position + Vector3.up * squash, spot, 3f * Time.deltaTime) + Vector2.down * (0.65f * k));
        squash = 0.65f * k;
        head.position = spot;
    }
    private float squash;

    // Boss her sözünde yolu bir kez baştan sona geçer; bir sağdan, bir soldan
    private void Drive()
    {
        if (chat.BossSpeaks && chat.Line != crossed)
        {
            crossed = chat.Line;
            road = 0f;
            right = !right;
            Sfx.Play(Sfx.Lib?.dash, 0.5f);
        }
        road = Mathf.Min(1f, road + Time.deltaTime / RoadTime);
        PlaceRacer();
    }
    private bool right;

    private void PlaceRacer()
    {
        float x = Mathf.Lerp(-RoadHalf, RoadHalf, right ? road : 1f - road);
        body.sprite = racer[right ? 0 : 4];
        body.transform.position = Kid + new Vector2(x, RoadHeight);
        head.position = Kid + new Vector2(Mathf.Clamp(x, -HeadReach, HeadReach), RoadHeight);
    }

    private void Put(Vector2 at)
    {
        body.transform.position = new Vector3(Mathf.Round(at.x * 16f) / 16f, Mathf.Round(at.y * 16f) / 16f);
        head.position = body.transform.position;
    }

    private static bool Clear(Vector2 at) => Physics2D.OverlapCircle(at, Radius, LayerMask.GetMask("Wall", "Pit")) == null;

    // İstenen yönde boş yer; yoksa çevrede en yakını
    private Vector2 FreeSpot(float x, float y)
    {
        Vector2 want = Kid + new Vector2(x, y);
        for (float r = 0f; r < 5f; r += 0.5f)
            for (int a = 0; a < 12; a++)
            {
                Vector2 p = want + (Vector2)(Quaternion.Euler(0f, 0f, a * 30f) * Vector3.right * r);
                if (Vector2.Distance(p, Kid) > 3f && Clear(p)) return p;
            }
        return want;
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static TalkLine;
using static TalkLine.Mood;

// Rehber pilot (GDD 1.1, sözler docs/SENARYO.md): yeni kayıtta çocuk önce evi tek başına gezer, sonra pilot TV'den fırlar
// ve evi adım adım öğretir. Öğretici bitince evde kalır, arada laf atar; kaset, parça ve dış kapıda da konuşulur.
// Adım kayda yazılır (SaveData.guideStep), yarıda kalan öğretici kaldığı yerden sürer.
public class HomeGuide : MonoBehaviour
{
    [SerializeField] private HomeChild child;
    [SerializeField] private HomeCamera cam;
    [SerializeField] private GuideTalk talk;
    [SerializeField] private GuideWalker body;
    [SerializeField] private SpriteRenderer snow;       // TV'de karıncalanma
    [SerializeField] private Sprite[] snows;
    [SerializeField] private Light2D snowLight;
    [SerializeField] private SpriteRenderer lying; // yerde yatan çocuk
    [SerializeField] private Sprite[] lies;        // gözü kapalı, açık
    [SerializeField] private Vector2 wakeSpot;
    [SerializeField] private GameObject gameScreen; // TV'deki oyun görüntüsü: uyanışta ekran kapalıdır
    [SerializeField] private SpriteRenderer[] hands = new SpriteRenderer[2]; // camın kenarına tutunan eldivenler
    [SerializeField] private Sprite[] dust;
    [SerializeField] private Vector2 screen, look, childBack, landing, tvSpot, chestSpot, exitSpot, exitLook, homeSpot;
    [SerializeField] private SpriteRenderer arrow; // gürültüden sonra çocuğun yanında yolu gösterir
    [SerializeField] private Vector2 exitFront, photoSpot, cableSpot, windowSpot, shelfSpot, bedSpot; // keşifte çocuğun söz söylediği yerler

    [SerializeField] private SpriteRenderer sleeper; // ölünce yataktaki çocuk: 0-1 uyur, 2 gözü açık, 3 doğrulmuş, 4 göz kırpar, 5 yana bakar
    [SerializeField] private Sprite[] sleeps;
    [SerializeField] private Vector2 bedLook;

    // Kayıttaki adımlar
    public const int Meet = 0, ExitDoor = 1, Tv = 2, Chest = 3, ColorDoor = 4, Farewell = 5, Done = 6;
    private const float RepeatTime = 13f, QuipDistance = 2.2f, QuipTime = 28f, FastRate = 3f;

    public static HomeGuide Current { get; private set; }
    // Ara sahne oynarken çocuk yürümez, eşyalar tepki vermez
    public static bool Busy { get; private set; }
    // Pilot gelmeden önce: çocuk yürür, oyuncaklar çalışır, işe yarayan eşyalar (TV, sandık...) daha tepki vermez
    public static bool Exploring { get; private set; }
    // Keşifte televizyondan ses geldi, çocuk odasına çağrılıyor
    public static bool Called => Current != null && Current.pointing;
    public bool Teaching => GameState.Instance.Data.guideStep < Done;

    private float sinceLine;
    private string line = "";
    private int quip = -1;
    private bool pointing; // çocuğun yanındaki ok odadaki televizyonu gösteriyor
    private bool won; // boss yenilip eve dönüldü
    private int wonColor = -1, failed;  // yenilen boss'un rengi; görevde nerede kalındı (GameState.FailedAt)
    private float away;                 // son oynayıştan bu yana gün
    private bool touring;               // kapı dersinden sonra disket ve TV de gösterilecek
    private bool died, returned; // ölünerek dönüldü; turdan yeni dönüldü (oyun kapanıp açılmadı)
    private int fullTubes;
    private static int pausedFrame;

    private Transform Kid => child.transform;
    private static bool Fast => SceneSkip.On || (Keyboard.current != null && Keyboard.current.eKey.isPressed); // boşluk basılı tutulunca sahne geçilir (SceneSkip)
    private static bool Pressed => SceneSkip.On || Time.frameCount > pausedFrame + 1 && !GamePause.IsPaused && ((Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame));

    private void Awake()
    {
        Current = this;
        var state = GameState.Instance;
        died = state.Died && state.Data.guideStep != Meet;
        state.Died = false;
        returned = state.HasRunResult && !state.LastRunArcade && !state.LastRunBoss;
        fullTubes = FullTubes;
        Busy = died || state.Data.guideStep == Meet;
        Exploring = false;
        won = state.JustWon >= 0; // HomeReturn.Start sıfırlamadan önce
        wonColor = state.JustWon;
        failed = died ? state.FailedAt : 0;
        away = state.DaysAway;
        state.FailedAt = 0;
        state.DaysAway = 0f;
    }

    private void OnDestroy()
    {
        if (Current != this) return;
        Current = null;
        Busy = Exploring = false;
    }

    private void Start()
    {
        talk.Follow(body.transform, Kid);
        ShowSnow(false);
        body.Renderer.enabled = false;
        foreach (var h in hands) h.gameObject.SetActive(false);
        lying.gameObject.SetActive(false);
        sleeper.gameObject.SetActive(died);
        if (died)
        {
            child.Warp(bedSpot);
            child.GetComponent<SpriteRenderer>().enabled = false;
        }
        if (!HomeEnding.Playing && GameState.Instance.HasTold(ToldTour)) Glints();
        if (!HomeEnding.Playing) StartCoroutine(Run()); // son sahnede pilotu HomeFarewell oynatır
    }

    // Duraklatma menüsünden: öğretici biter, pilot evde kalır
    public void Skip()
    {
        StopAllCoroutines();
        talk.Hide();
        ShowSnow(false);
        ScreenWave.Hide();
        TvFeel.Static(0f);
        GameState.Instance.DoorGift = 0;
        gameScreen.SetActive(true);
        lying.gameObject.SetActive(false);
        sleeper.gameObject.SetActive(false);
        talk.Follow(body.transform, Kid);
        child.GetComponent<SpriteRenderer>().enabled = true;
        foreach (var h in hands) h.gameObject.SetActive(false);
        body.transform.rotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;
        if (Busy) cam.Release(0.4f);
        Busy = Exploring = false;
        GameState.Instance.GiveWeapon(ArenaGuide.GiftWeapon);
        GameState.Instance.SetGuideStep(Done);
        StartCoroutine(Hang(false));
    }

    private IEnumerator Run()
    {
        var state = GameState.Instance;
        if (HomePull.Arrived && state.Data.guideStep == Meet) yield return WakeScene();
        if (HomePull.Arrived) AudioManager.Instance?.ReturnHomeMusic(1f); // uyanış oynamadıysa
        HomePull.Arrived = false;
        TvFeel.Static(0f); // geçiş yarıda atlandıysa
        yield return null;
        if (died)
        {
            Appear(state.Data.guideStep < Done ? tvSpot : homeSpot);
            yield return WakeInBed();
        }
        while (HomeReturn.Busy) yield return null;
        if (state.Data.guideStep == Meet)
        {
            yield return Explore();
            yield return MeetScene();
        }
        else
        {
            bool played = state.Data.bestRound > 0;
            if (state.Data.guideStep <= Tv && played) state.SetGuideStep(Chest);
            if (state.Data.guideStep < Done) Appear(tvSpot);
        }
        if (state.Data.guideStep == ExitDoor) yield return ExitStep();
        if (state.Data.guideStep == Tv) yield return TvStep();
        if (state.Data.guideStep == Chest) yield return ChestStep();
        if (state.Data.guideStep == ColorDoor && !state.HasTold(ToldShelf)) yield return ShelfStep();
        if (state.Data.guideStep == ColorDoor) yield return ColorDoorStep();
        if (state.Data.guideStep == Farewell) yield return FarewellStep();
        if (touring) yield return TourStep();
        yield return Hang(body.Renderer.enabled);
    }

    private void Appear(Vector2 at)
    {
        body.PlaceAt(HomeHouse.Current.Room, at);
        body.Renderer.enabled = true;
        body.Stand(0);
    }

    // ---- Ölünce: TV'deki sonuç bitene kadar uyur, sıçrayıp doğrulur, bir şey söyleyip kalkar (sözler SENARYO 7 ve 8)
    private static int lastWake = -1;

    private static TalkLine[][] WakeLines => new[]
    {
        new[] { K("Ne oldu ya?", "What happened?", Scared) },
        new[] { K("Yine mi yatak...", "The bed again...", Sad) },
        new[] { K("Az kalmıştı!", "I was so close!", Angry) },
        new[] { K("Kolum... Kolum yerinde.", "My arm... Still there.", Scared) },
        new[] { K("Tamam. Tamam. Buradayım.", "Okay. Okay. I'm here.", Scared) },
        new[] { K("Bir daha.", "Again.", Angry) },
        new[] { K("Rüya mıydı? ... Hayır.", "Was that a dream? ... No.", Sad) },
        new[] { P("Bu sefer uzun sürdü.", "That took longer this time."), K("Ne uzun sürdü?", "What did?"), P("Uyanman.", "You waking up.") },
        new[] { P("Uyurken konuşuyorsun.", "You talk in your sleep."), K("Ne diyorum?", "What do I say?"), P("...Boş ver.", "...Never mind.") },
    };

    private IEnumerator WakeInBed()
    {
        bool first = GameState.Instance.Data.guideStep <= Chest;
        void Sleep(int frame) { sleeper.sprite = sleeps[frame]; body.Stand(talk.Mouth); }
        while (RunSummary.Busy || HomeReturn.Busy) { Sleep((int)(Time.time / 0.9f) % 2); yield return null; }
        cam.Look(bedLook, 0.6f);
        foreach (var (frame, time) in new[] { (1, .7f), (2, .3f), (0, .25f), (2, .35f) }) for (float t = 0f; t < time; t += Step) { Sleep(frame); yield return null; }
        sleeper.sprite = sleeps[3];
        CrtEffect.Glitch(0.2f);
        var head = new GameObject("SleepHead").transform; // balon yataktaki başın üstünde dursun
        head.position = bedSpot + new Vector2(-4.7f, 0.1f);
        talk.Follow(body.transform, head);
        TalkLine[] said;
        if (first) said = new[] { K("Hayır! ... Ha?", "No! ... Huh?", Scared).Shaking() };
        else
        {
            int n = WakeLines.Length, pick = lastWake < 0 ? Random.Range(0, n) : (lastWake + Random.Range(1, n)) % n;
            lastWake = pick;
            said = WakeLines[pick];
        }
        talk.ShowBalloon(said[0]);
        foreach (var (frame, time) in new[] { (3, .6f), (5, .4f), (3, .3f), (4, .12f), (3, .4f) }) for (float t = 0f; t < time; t += Step) { Sleep(frame); yield return null; }
        while (talk.Typing) { Sleep(3); yield return null; }
        for (float t = 0f; t < 0.6f; t += Step) { Sleep(3); yield return null; }
        talk.Follow(body.transform, Kid);
        Destroy(head.gameObject);
        sleeper.gameObject.SetActive(false);
        child.GetComponent<SpriteRenderer>().enabled = true;
        child.Face(HomeChild.Down);
        if (first) yield break; // sahne sürer (ChestStep)
        cam.Release(0.5f);
        Busy = false;
        while (talk.BalloonOpen && said.Length > 1) { body.Stand(talk.Mouth); yield return null; }
        for (int i = 1; i < said.Length; i++) yield return Remark(said[i]);
    }

    // ---- Uyanış: çocuk içeri çekildikten sonra odanın kopyasında yerde yatar, gözünü açar, kalkıp bakınır
    private IEnumerator WakeScene()
    {
        Busy = true;
        gameScreen.SetActive(false);
        var kid = child.GetComponent<SpriteRenderer>();
        kid.enabled = false;
        child.Warp(wakeSpot);
        cam.Look(look, 0.01f);
        lying.gameObject.SetActive(true);
        lying.sprite = lies[0];
        // Yayın düzelir: karıncalanma çekilir, görüntü dalgalanarak yerine oturur
        yield return Wait(0.4f);
        TvFeel.Static(0f);
        yield return null;
        yield return ScreenWave.Take();
        const float clear = 1.3f;
        for (float t = 0f; t < clear; t += Step)
        {
            float k = 1f - t / clear;
            ScreenWave.Set(k * k, 0f);
            TvFeel.Static(Mathf.Max(k * 1.4f - 0.4f, Mathf.PerlinNoise(t * 5f, 7f) > 0.6f ? 0.3f * k : 0f));
            yield return null;
        }
        ScreenWave.Hide();
        TvFeel.Static(0f);
        yield return Wait(1.5f);
        AudioManager.Instance?.ReturnHomeMusic(5f); // gözlerini açarken ev müziği yavaşça geri gelir
        foreach (var (eyes, time) in new[] { (1, .12f), (0, .3f), (1, .5f), (0, .12f), (1, .6f) })
        {
            lying.sprite = lies[eyes];
            yield return Wait(time);
        }
        lying.gameObject.SetActive(false);
        kid.enabled = true;
        child.Face(HomeChild.Down);
        yield return Wait(0.8f);
        child.Face(HomeChild.Side);
        yield return Wait(0.7f);
        child.Face(HomeChild.Side, true);
        yield return Wait(0.7f);
    }

    // ---- Keşif: çocuk evi tek başına gezer, gördüklerine şaşırır. Ok dış kapıyı gösterir; kapıyı deneyince TV gürültü yapar
    private const float NoiseEvery = 8f, NearScreen = 5.2f;

    private IEnumerator Explore()
    {
        var house = HomeHouse.Current;
        gameScreen.SetActive(false);
        cam.Release(0.5f);
        Busy = false;
        Exploring = true;
        bool At(int room, Vector2 spot, float range) => house.Room == room && Vector2.Distance(Kid.position, spot) < range;
        float idle = 0f;
        var left = new List<(System.Func<bool> here, TalkLine line)>
        {
            (() => true, K("Ne oldu bana?", "What just happened?", Scared)),
            (() => idle > 2.5f, K("Odamdayım... galiba.", "I'm in my room... I think.", Scared)),
            (() => At(0, cableSpot, 2f), K("Bunlar nereye gidiyor?", "Where do these go?")),
            (() => At(0, windowSpot, 1.5f), K("Az önce akşam değil miydi?", "Wasn't the sun still up?")),
            (() => At(0, shelfSpot, 1.6f), K("Hepsi yerinde. Hepsi.", "It's all here. Every single one.")),
            (() => At(0, bedSpot, 1.5f), K("Uyuyor muyum ben?", "Am I asleep?")),
            (() => house.Room == 1, K("Anne? ... Anne!", "Mom? ... Mom!", Scared)),
            (() => At(1, photoSpot, 1.6f), K("Bu kim? Bizde böyle biri yok.", "Who is that? That's not one of us.")),
            (() => Enumerable.Range(0, 4).Any(c => At(1, house.ColorDoorFront(c), 1.3f)), K("Açılmıyor.", "It won't open.")),
        };
        while (true)
        {
            yield return null;
            idle += Time.deltaTime;
            if (talk.BalloonOpen || house.Passing) continue;
            if (At(1, exitFront, 1.7f))
            {
                yield return KidSays(K("Hadi ama... Açıl!", "Come on... Open!", Scared).Shaking());
                yield return KidSays(K("Niye açılmıyor bu?", "Why won't it open?", Scared));
                break;
            }
            int i = left.FindIndex(x => x.here());
            if (i < 0) continue;
            talk.ShowBalloon(left[i].line);
            left.RemoveAt(i);
            idle = 0f;
        }

        // Gürültü: çocuk televizyonun önüne gelene kadar arada yinelenir
        bool Near() => At(0, childBack, NearScreen) && !house.Passing && Physics2D.Linecast(Kid.position, childBack, LayerMask.GetMask("Wall")).collider == null;
        pointing = true;
        for (float t = NoiseEvery; !Near(); t += Time.deltaTime)
        {
            if (t >= NoiseEvery && !house.Passing)
            {
                t = 0f;
                yield return Noise();
                talk.ShowBalloon(K("Kim var orada?", "Who's there?", Scared));
            }
            yield return null;
        }
        talk.Hide();
        Exploring = pointing = false;
    }

    // Ok çocuğun çevresinde döner: önce dış kapıya, gürültüden sonra televizyona giden yolu gösterir
    private void LateUpdate()
    {
        var house = HomeHouse.Current;
        bool on = Exploring && house != null && !house.Passing && (pointing || house.Room != 1 || Vector2.Distance(Kid.position, exitFront) > 1.7f);
        if (arrow.enabled != on) arrow.enabled = on;
        if (!on) return;
        Vector2 middle = (Vector2)Kid.position + Vector2.up * 0.6f, to = (pointing ? house.Room == 0 ? childBack : house.DoorFront(house.Room, 0) : house.Room == 1 ? exitFront : house.DoorFront(house.Room, 1)) - middle;
        arrow.transform.SetPositionAndRotation(middle + to.normalized * (1.5f + 0.1f * Mathf.Sin(Time.time * 6f)), Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg));
    }

    private IEnumerator KidSays(TalkLine line)
    {
        talk.ShowBalloon(line);
        while (talk.BalloonOpen) yield return null;
    }

    private IEnumerator Noise()
    {
        CrtEffect.Glitch(0.35f);
        for (int i = 0; i < 3; i++)
        {
            ShowSnow(true);
            Sfx.Play(Sfx.Lib?.tvStatic, 0.8f);
            for (float t = 0f; t < 0.16f; t += Time.deltaTime) yield return null;
            ShowSnow(false);
            for (float t = 0f; t < 0.14f; t += Time.deltaTime) yield return null;
        }
    }

    // ---- Tanışma: TV karıncalanır, pilot camdan fırlayıp yüzüstü düşer
    private IEnumerator MeetScene()
    {
        Busy = true;
        cam.Look(look, 0.6f);
        child.Face(HomeChild.Up);
        yield return Wait(0.7f);
        for (int i = 0; i < 2; i++)
        {
            ShowSnow(true);
            Sfx.Play(Sfx.Lib?.tvStatic, 0.7f);
            yield return Wait(0.16f);
            ShowSnow(false);
            yield return Wait(0.18f);
        }
        ShowSnow(true);
        gameScreen.SetActive(true);
        yield return Wait(0.3f);
        child.Face(HomeChild.Up);
        yield return Wait(0.35f);
        Vector2 from = Kid.position;
        for (float t = 0f; t < 0.8f; t += Step) { child.Warp(Pixel(Vector2.Lerp(from, childBack, t / 0.8f))); yield return null; }

        hands[0].gameObject.SetActive(true);
        Sfx.Play(Sfx.Lib?.glassTap);
        yield return Wait(0.4f);
        hands[1].gameObject.SetActive(true);
        Sfx.Play(Sfx.Lib?.glassTap);
        yield return Wait(0.35f);
        body.Renderer.enabled = true;
        for (float t = 0f; t < 0.45f; t += Step)
        {
            Float(screen + new Vector2(0f, -0.35f + 0.2f * t / 0.45f), Mathf.Lerp(0.5f, 0.68f, t / 0.45f), 0, GuideWalker.Idle);
            yield return null;
        }
        foreach (var h in hands) h.gameObject.SetActive(false);
        Sfx.Play(Sfx.Lib?.dash);
        child.Face(HomeChild.Side, landing.x < Kid.position.x);
        for (float t = 0f; t < 0.85f; t += Step)
        {
            float k = t / 0.85f;
            Vector2 at = Vector2.Lerp(screen, landing + Vector2.up * 0.7f, k) + Vector2.up * (2.1f * Mathf.Sin(Mathf.PI * k));
            Float(at, Mathf.Lerp(0.68f, 1f, k), (int)(k * 5f) % 4, GuideWalker.Talk + 2);
            yield return null;
        }
        ResetBody();
        body.PlaceAt(0, landing);
        body.Show(GuideWalker.Lie);
        CrtEffect.Glitch(0.5f);
        Sfx.Play(Sfx.Lib?.bodyFall);
        for (int i = 0; i < 4; i++) HomePuff.Spawn(transform.parent, dust, body.Renderer.sharedMaterial, landing + new Vector2(i < 2 ? -0.9f : 0.9f, 0.2f), new Vector2(i < 2 ? -1.4f : 1.4f, 0.4f + i % 2 * 0.7f));
        yield return Wait(0.35f);
        ShowSnow(false);
        yield return Wait(0.8f);
        body.Show(GuideWalker.Jump);
        yield return Wait(0.3f);
        for (int i = 0; i < 6; i++) { body.Show(GuideWalker.FrontWalk + i % 2 * 2); yield return Wait(0.09f); }
        yield return Wait(0.6f);
        for (float t = 0f; t < 0.25f; t += Step) { body.WalkTo(landing + Vector2.left * 1.5f); yield return null; }
        body.Stop();
        body.Stand(0);
        child.Script = Vector2.left; // geri çekilir
        yield return Wait(0.22f);
        child.Script = Vector2.zero;
        yield return null;
        child.Face(HomeChild.Side);
        yield return Wait(0.4f);
        yield return Say(
            K("Sen... televizyondan mı çıktın?", "Did you just... come out of the TV?", Scared),
            P("Evet. Seni de içine çekti ya, hatırlamıyor musun?", "Yeah. It pulled you in, remember?"),
            K("Hatırlıyorum ama burası benim odam.", "I remember, but this is my room.", Sad),
            P("Benziyor ama değil. Oyunun içindesin.", "It looks like it, but it isn't. You're inside the game."),
            K("Nasıl yani? Bütün eşyalarım burada.", "What do you mean? All my stuff is here.", Scared),
            P("Hepsi kopya. Dışarı çıkabildin mi?", "It's all a copy. Could you get outside?"),
            K("Yok, kapı açılmadı.", "No, the door wouldn't open.", Sad),
            P("Bana da açılmıyor. Uzun zamandır uğraşıyorum.", "It won't open for me either. I've been trying for a long time.", Sad),
            K("Peki gerçek evime nasıl döneceğim?", "So how do I get back to my real house?", Sad),
            P("O kapıdan. Gel, bir şey göstereceğim.", "Through that door. Come on, I want to show you something."),
            K("Dur, sen kimsin?", "Wait, who are you?"),
            P("Eski bir oyunun pilotuyum. Adım yok, numaram 4812.", "I'm a pilot from an old game. I don't have a name, just a number. 4812.", Away));
        cam.Release(0.5f);
        Busy = false;
        GameState.Instance.SetGuideStep(ExitDoor);
    }

    // Havadayken: gövdesinin ortası verilen yerde, çeyrek dönüşlerle
    private void Float(Vector2 middle, float scale, int turns, int frame)
    {
        body.Show(frame);
        var rot = Quaternion.Euler(0f, 0f, -90f * turns);
        body.transform.rotation = rot;
        body.transform.localScale = Vector3.one * scale;
        body.transform.position = Pixel(middle - (Vector2)(rot * Vector3.up * (0.95f * scale)));
        body.Renderer.sortingOrder = 585;
    }

    private void ResetBody()
    {
        body.transform.rotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;
    }

    // ---- Dış kapı: dört boş yuva görünür
    private IEnumerator ExitStep()
    {
        SetLine(Loc.T("Bu taraftan!", "This way!"));
        while (!Lead(1, exitSpot) || Vector2.Distance(Kid.position, exitSpot) > 4f) yield return null;
        yield return SceneBegin(exitLook);
        yield return Say(
            P("Şu dört boşluğa birer parça takılması lazım. O zaman açılıyor.", "Each of these four slots needs a piece. Then it opens."),
            K("Parçalar nerede?", "Where are the pieces?"),
            P("Renkli kapıların arkasında dört oyun var. Her oyunun boss'unda bir parça.", "There are four games behind the colored doors. The boss of each one has a piece."),
            K("Yani dört boss yeneceğim.", "So I have to beat four bosses."),
            P("Evet.", "Yeah."),
            K("Sen niye yenmedin?", "Why haven't you?"),
            P("Ben daha kapılarını bile açamadım.", "I couldn't even get their doors open.", Sad));
        yield return Knock();
        yield return Say(
            K("O ne? Kapıda biri mi var?", "What was that? Is somebody out there?", Scared),
            P("Yok, rüzgârdır.", "No, it's just the wind.", Away),
            K("Rüzgâr kapıyı böyle çalar mı?", "Does the wind knock like that?"),
            P("Hadi, odana dönelim.", "Come on, let's go back to your room.", Scared));
        SceneEnd();
        GameState.Instance.SetGuideStep(Tv);
    }

    // Dış kapının arkasından bir şey vurur: ikisi de susar
    private IEnumerator Knock()
    {
        for (int i = 0; i < 2; i++)
        {
            Sfx.Play(Sfx.Lib?.knock);
            for (int k = 0; k < 4; k++) HomePuff.Spawn(transform.parent, dust, body.Renderer.sharedMaterial, exitLook + new Vector2(-0.9f + k * 0.6f, 1.2f), new Vector2(0f, -0.5f));
            yield return cam.Knock();
            yield return Wait(0.35f);
        }
        yield return Wait(1f);
    }

    // ---- TV: oyuncu mindere oturup ilk tura girene kadar
    private IEnumerator TvStep()
    {
        SetLine(Loc.T("Odana dönelim.", "Back to your room."));
        while (!Lead(0, tvSpot) || HomeSeat.IsSeated || Vector2.Distance(Kid.position, tvSpot) > 6f) yield return null;
        yield return SceneBegin(look);
        yield return Say(
            K("Şimdi televizyona mı gireceğiz?", "So now we go into the TV?"),
            P("Evet. Renkli kapıları açmak için orb lazım, onlar da orada.", "Yeah. We need orbs to open the colored doors, and that's where they are."),
            K("Ya oradakiler bana saldırırsa?", "What if the things in there attack me?", Scared),
            P("Saldırırlar. Ama girince silahın olacak.", "They will. But you'll have a gun once you're in."),
            K("Sen de geliyor musun?", "Are you coming with me?"),
            P("Gelmesem olmaz mı?", "Do I have to?", Away),
            K("Olmaz!", "Yes!", Angry),
            P("Tamam, tamam. Geliyorum.", "Okay, okay. I'm coming.", Scared));
        SceneEnd();
        SetLine(Loc.T("Mindere otur.\nGri kaseti seç.", "Sit on the cushion.\nPick the gray tape."));
        while (true) { PointAt(0, tvSpot, true); yield return null; }
    }

    // ---- Sandık: silahların yeri
    private IEnumerator ChestStep()
    {
        var state = GameState.Instance;
        while (state.HasRunResult || HubPanels.AnyOpen) { body.Stand(0); yield return null; } // orb'lar cüzdana uçsun
        if (returned)
        {
            yield return SceneBegin(null);
            if (died) yield return Say(
                K("Ne oldu? Öldüm mü?", "What happened? Did I die?", Scared),
                P("Bilmiyorum. Vuruldun, sonra bir baktım yataktasın.", "I don't know. You got hit, and then you were just in bed.", Sad),
                K("Topladığım orb'lar nerede?", "Where are the orbs I got?"),
                P("Yarısı burada. Gerisi orada kalmış.", "Half of them are here. The rest must still be in there.", Sad),
                K("Of ya.", "Aw, man.", Sad));
            else yield return Say(
                K("Çıktım! Başardım!", "I made it! I got out!", Smile),
                P("Gördüm! Bir ara çok korktum ama.", "I saw! You had me really scared for a second.", Smile),
                K("Sen neredeydin? Hani benimleydin?", "Where were you? I thought you were with me.", Angry),
                P("Korktum, saklandım. Kusura bakma.", "I got scared and hid. Sorry.", Sad));
            yield return Say(P("Silahını sandığa koydum. Orada başkaları da var, bir bak istersen.", "I put your gun in the chest. There are more in there if you want to take a look."));
            SceneEnd();
        }
        state.GiveWeapon(ArenaGuide.GiftWeapon); // öğreticisi yarıda kalmış eski kayıt
        SetLine(Loc.T("Sandığa bir bak.", "Look in the chest."));
        while (!WeaponTreeUI.IsOpen) { PointAt(0, chestSpot, false); yield return null; }
        line = "";
        while (HubPanels.AnyOpen) yield return null;
        state.SetGuideStep(ColorDoor);
    }

    // ---- Evi gezdirme: kitaplık (gelişimler), veda, sonra disket ve TV. Gösterilen eşya ilk kullanılana kadar parıldar
    public const int ToldShelf = 46;
    private const int ToldTour = 47, UsedShelf = 48, UsedDisk = 49, UsedTv = 50;

    private IEnumerator ShelfStep()
    {
        var state = GameState.Instance;
        while (state.HasRunResult || HubPanels.AnyOpen) { body.Stand(0); yield return null; }
        SetLine(Loc.T("Kitaplığa da bak.", "The shelf, too."));
        Vector2 spot = FreeNear(shelfSpot + Vector2.right * 1.6f);
        while (!Lead(0, spot) || Vector2.Distance(Kid.position, spot) > 3.5f)
        {
            if (UpgradeStandUI.IsOpen) break;
            yield return null;
        }
        while (HubPanels.AnyOpen) yield return null;
        yield return SceneBegin(null);
        yield return Say(
            P("Bu kitaplara orb verince güçleniyorsun.", "If you give these books orbs, you get stronger."),
            K("Okumam gerekiyor mu?", "Do I have to read them?"),
            P("Yok, orb versen yetiyor.", "Nope, just the orbs."),
            K("Keşke okulda da öyle olsa.", "I wish school worked like that.", Smile));
        SceneEnd();
        state.MarkTold(ToldShelf);
    }

    // Yol engelliyse en yakın boş yer
    private static Vector2 FreeNear(Vector2 want)
    {
        int wall = LayerMask.GetMask("Wall", "Pit");
        for (float r = 0f; r < 3f; r += 0.4f)
            for (int a = 0; a < 8; a++)
            {
                Vector2 p = want + (Vector2)(Quaternion.Euler(0f, 0f, -90f + a * 45f) * Vector3.right * r);
                if (Physics2D.OverlapCircle(p, 0.35f, wall) == null) return p;
            }
        return want;
    }

    // Vedadan sonra odaya birlikte dönülür. Oyuncu beklemez: oturur, panel açar ya da oyalanırsa pilot susar
    private IEnumerator TourStep()
    {
        touring = false;
        var desk = FindAnyObjectByType<ExitDesk>();
        if (desk != null)
        {
            var at = desk.GetComponent<SpriteRenderer>().bounds;
            Vector2 spot = FreeNear(new Vector2(at.center.x - 1.5f, at.min.y - 0.6f));
            for (float t = 0f; t < 40f && !HomeSeat.IsSeated && !ExitScreen.IsOpen; t += Time.deltaTime)
            {
                bool there = Lead(0, spot);
                if (there && Vector2.Distance(Kid.position, spot) < 5f)
                {
                    yield return Remark(P("Bırakmak istersen disketi al. Kaldığın yer durur.", "If you want to stop, take the disk. It keeps your place."));
                    break;
                }
                yield return null;
            }
        }
        for (float t = 0f; t < 12f && !HomeSeat.IsSeated && HomeHouse.Current.Room == 0 && body.Room == 0 && !Lead(0, tvSpot); t += Time.deltaTime) yield return null;
        if (!HomeSeat.IsSeated && body.Room == 0) yield return Remark(P("Hazır olunca televizyona otur. Ben buradayım.", "Sit at the TV when you're ready. I'll be here."));
    }

    private static void Glints()
    {
        void On<T>(float delay, int bit, System.Func<bool> open) where T : Component
        {
            var item = FindAnyObjectByType<T>();
            if (item == null || GameState.Instance.HasTold(bit)) return;
            HomeSparkle.On(item, delay, () =>
            {
                if (!open()) return false;
                GameState.Instance.MarkTold(bit);
                return true;
            });
        }
        On<UpgradeStand>(0.5f, UsedShelf, () => UpgradeStandUI.IsOpen);
        On<ExitDesk>(1.3f, UsedDisk, () => ExitScreen.IsOpen);
        On<HomeSeat>(2.1f, UsedTv, () => HomeSeat.IsSeated);
    }

    // ---- Renkli kapı: ilk orb'ları pilot verir, oyuncunun topladığı gitmez
    private const int LessonOrbs = 20;
    private static int GivenOrbs => GameState.Instance.Data.tubes.Sum();

    private IEnumerator ColorDoorStep()
    {
        var state = GameState.Instance;
        while (state.HasRunResult) { body.Stand(0); yield return null; }
        if (GivenOrbs == 0)
        {
            state.DoorGift = LessonOrbs;
            SetLine(Loc.T("Bir de şu kapılara\nbakalım mı?", "Want to take a look\nat those doors?"));
            Vector2 spot = HomeHouse.Current.ColorDoorFront((int)EnemyColor.Blue) + new Vector2(1.6f, 0f); // en yakın kapı
            bool there = false;
            while (GivenOrbs == 0)
            {
                PointAt(1, spot, true);
                if (!there && body.Room == 1 && !body.Moving && Vector2.Distance(Kid.position, body.Position) < 4f)
                {
                    there = true;
                    SetLine(Loc.T("Bende biraz orb var, al.\nBirine ver bakalım.", "I've got a few orbs, here.\nTry giving them to one of the doors."));
                }
                yield return null;
            }
            int given;
            do // elini çekene kadar
            {
                given = GivenOrbs;
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { body.Stand(talk.Mouth, true, true); yield return null; }
            }
            while (given != GivenOrbs);
            state.DoorGift = 0;
            yield return Remark(K("Işığı içine aldı!", "It took the light!"));
            yield return Remark(P("Ben verince hiçbir şey olmuyordu.", "Nothing ever happened when I tried."));
            yield return Remark(K("Daha çok istiyor galiba.", "I think it wants more."));
            yield return Remark(P("Toplarız o zaman.", "Then we'll get more."));
        }
        state.SetGuideStep(Farewell);
    }

    // ---- Veda
    private IEnumerator FarewellStep()
    {
        line = "";
        while (HomeHouse.Current.Passing || HubPanels.AnyOpen || HomeHouse.Current.Room != body.Room)
        {
            Lead(HomeHouse.Current.Room, body.Position);
            yield return null;
        }
        yield return SceneBegin(null);
        yield return Say(
            K("Ben gidip biraz daha toplayayım.", "I'm going to go get some more."),
            P("Ben odanda dursam olur mu?", "Is it okay if I stay in your room?", Away),
            K("Olur ama eşyalarımı karıştırma.", "Sure, but don't go through my stuff.", Angry),
            P("Ayıcığa baktım sadece.", "I only looked at the bear."),
            K("Ona hiç dokunma!", "Do not touch the bear!", Scared));
        SceneEnd();
        GameState.Instance.MarkTold(ToldTour);
        Glints();
        touring = true;
        GameState.Instance.SetGuideStep(Done);
    }

    // ---- Sonrası: çocuğun odasında durur, yanına gelince arada bir laf atar
    private static TalkLine[][] Quips => Sealed == 0 ? new[]
    {
        new[] { P("Ayıcığın adı ne?", "What's the bear's name?"), K("Söylemem.", "Not telling.") },
        new[] { P("Burada hiç sabah olmuyor.", "It never turns morning here.") },
        new[] { K("Hiç uyumuyor musun?", "Don't you ever sleep?"), P("Uyumayı denedim. Kapanıyorum, o kadar.", "I tried. I just sort of switch off.") },
        new[] { P("Telefon çaldı demin. Açmadım.", "The phone rang earlier. I didn't pick up.") },
        new[] { P("Ellerimi cebime koymak isterdim. Cebim yok.", "I'd put my hands in my pockets. I don't have any.") },
    }
    : new[]
    {
        new[] { P("Bulut. ... Yok bir şey, kendi kendime söylüyorum.", "Cloud. ... Nothing, just trying it out.") },
        new[] { K("Senin oyunun nasıldı?", "What was your game like?"), P("Uçuyordum. Yani, uçacaktım.", "I flew. Well, I was going to.") },
        new[] { K("Seni oynayan oldu mu?", "Did anyone ever play you?"), P("Bir kişi. Çok kısa.", "One person. Not for long.") },
        new[] { P("Annen seni aramış mıdır?", "Think your mom's looking for you?"), K("...Arar.", "...She would be.") },
        new[] { K("Korkuyor musun?", "Are you scared?"), P("Sen yokken, evet.", "When you're gone, yeah.") },
    };

    // Uzun sohbetler: kaç parça varken söylendiği ve sözleri; her biri bir kez (kayıttaki bitler ToldChats'ten başlar)
    private const int ToldChats = 7;
    private static (int pieces, TalkLine[] lines)[] Chats => new[]
    {
        (0, new[] { P("Buradaki saatlerin hepsi aynı yerde duruyor.", "Every clock in here is stuck on the same time."), K("Belki pilleri bitmiştir.", "Maybe the batteries died."), P("Hepsinin mi?", "All of them?", Away) }),
        (0, new[] { K("Sen acıkmaz mısın?", "Don't you get hungry?"), P("Acıkmak nasıl bir şey?", "What does that feel like?"), K("...Boş ver. Ben acıktım galiba.", "...Never mind. I think I am.", Sad) }),
        (0, new[] { P("Bu düğme ne işe yarıyor?", "What does this switch do?"), K("Işığı açıyor.", "It turns on the light."), P("Bir daha yapsana.", "Do it again.", Smile) }),
        (0, new[] { K("Oradayken beni görüyor musun?", "Can you see me when I'm in there?"), P("Televizyondan. Sana bağırıyorum.", "On the TV. I yell at it."), K("Duyuyorum.", "I can hear you."), P("...Duyuyor musun?", "...You can?", Smile) }),
        (1, new[] { P("Bana bir daha söylesene.", "Say it again.", Away), K("Neyi?", "Say what?"), P("Adımı.", "My name."), K("Bulut.", "Cloud.", Smile) }),
        (1, new[] { K("Senin oyununda ne vardı?", "What was in your game?"), P("Bir tepe. Bir de gökyüzü. Tepenin arkasını yapmamışlar.", "A hill. And the sky. They never made what's behind the hill.", Away) }),
        (1, new[] { K("Annem şimdi kapıyı çalıp duruyordur.", "My mom's probably knocking on the door right now.", Sad), P("Hangi kapıyı?", "Which door?"), K("...Benimkini.", "...Mine.", Sad) }),
        (2, new[] { P("Eskiden sen gidince sayardım.", "I used to count when you left.", Away), K("Neyi?", "Count what?"), P("Dönene kadar geçen zamanı. Artık saymıyorum.", "How long until you came back. I stopped."), K("Neden?", "Why?"), P("Dönüyorsun çünkü.", "Because you come back.", Smile) }),
        (2, new[] { K("Onlarla dövüşmek hoşuma gitmiyor.", "I don't like fighting them.", Sad), P("Bence onların da gitmiyor.", "I don't think they like it either.", Sad) }),
        (2, new[] { K("Koridordaki fotoğraf...", "That photo in the hallway..."), P("Kablo takılmış ayağına, dikkat et.", "Careful, there's a cable on your foot.", Away), K("Takılmamış.", "No there isn't.", Angry), P("...Pardon.", "...Sorry.", Sad) }),
        (3, new[] { P("Kapı açılınca ilk ne yapacaksın?", "What's the first thing you'll do when it opens?"), K("Yemek yiyeceğim.", "Eat."), P("Sonra?", "And then?"), K("Sana da ayıracağım.", "Save you some.", Smile) }),
        (3, new[] { K("Dışarıda yağmur yağar bazen.", "It rains sometimes, out there."), P("Bulutlardan, değil mi?", "From clouds, right?"), K("Evet.", "Yeah."), P("...İyiymiş.", "...That's nice.", Smile) }),
        (3, new[] { P("Bugün kapının önünden geçtim. Durmadım.", "I walked past the door today. I didn't stop.", Away), K("Ben de duramıyorum orada.", "I can't stand there either.", Scared) }),
        (4, new[] { K("Hazır mısın?", "You ready?"), P("Sen?", "Are you?"), K("Hayır.", "No.", Scared), P("Ben de.", "Me neither.", Sad) }),
        (4, new[] { P("Ne olursa olsun, dönüp arkana bakma.", "Whatever happens, don't look back.", Sad), K("Bakarım.", "I will.", Angry), P("...Biliyorum.", "...I know.", Sad) }),
        // Buradan sonrası ikinci bit alanında (ChatBit); yenisi hep sona eklenir
        (0, new[] { P("Mutfakta bir ışık var. Dolabın içinde.", "There's a light in the kitchen. Inside the cabinet."), K("Buzdolabı o.", "That's the fridge."), P("Kapatınca da yanıyor mu?", "Does it stay on when you close it?"), K("...Bilmiyorum.", "...I don't know.") }),
        (0, new[] { K("Bu yatakta mı uyuyorsun?", "Do you sleep in that bed?"), P("Hayır. O senin.", "No. It's yours.") }),
        (1, new[] { P("Pencereden baktım. Karşı evde ışık yanıyor.", "I looked out the window. There's a light on across the street."), K("Kim var orada?", "Who's there?"), P("Hep aynı ışık. Hiç sönmüyor.", "Always the same light. It never goes off.", Away) }),
        (2, new[] { K("Televizyondan nasıl görünüyorum?", "What do I look like on the TV?"), P("Küçük.", "Small."), K("...", "...", Angry), P("Ama hep ayakta.", "Always standing, though.", Smile) }),
        (3, new[] { P("Sen gidince kim konuşacak benimle?", "Who's going to talk to me when you leave?", Sad), K("Daha gitmedim.", "I haven't left yet."), P("Doğru.", "Right.", Smile) }),
        (4, new[] { K("Ayıcığın adı Fındık.", "The bear's name is Hazel."), P("...Söylemem demiştin.", "...You said you wouldn't tell."), K("Söyledim işte.", "Well, I told you.", Smile) }),
    };
    private static int ChatBit(int i) => i < 15 ? ToldChats + i : 36 + i - 15;

    // Yenilen boss'u eve bir sonraki gelişte konuşurlar (EnemyColor sırası)
    private const int ToldQuest = 32;
    private static TalkLine[] AfterQuest(int color) => color switch
    {
        0 => new[] { P("Dev yenilince ne yaptı?", "What did the Brawler do when he lost?"), K("Ona kadar saymamı istedi.", "He asked me to count to ten."), P("Saydın mı?", "Did you?"), K("Saydım.", "Yeah.") },
        1 => new[] { K("Vezir yenilince sevindi sanki.", "I think the Queen was kind of happy when she lost."), P("Yenildiğine mi?", "Happy she lost?"), K("Oyun sonunda bitti diye herhalde.", "Happy it was finally over, I guess.") },
        2 => new[] { K("Yarışçı durdu.", "The Racer stopped."), P("Kızmadı mı?", "Wasn't he mad?"), K("Yok, motor susunca şaşırdı biraz.", "No. He seemed surprised how quiet it was.") },
        _ => new[] { P("Mantar'a bastın mı?", "Did you step on the Shroom?"), K("Basmadım.", "No."), P("Ne dedi?", "What did he say?"), K("İnanamadı.", "He couldn't believe it.") },
    };

    // Görev yarıda kalınca (GameState.FailedAt)
    private static TalkLine[] FailTalk(int at) => at switch
    {
        1 => new[] { K("Çok kalabalıklar, yetişemedim.", "There were too many of them. I couldn't keep up.", Sad), P("Orb'larının yarısı duruyor. Silahını geliştirsene.", "You've still got half your orbs. Why don't you upgrade your gun?") },
        2 => new[] { K("Of, az kalmıştı!", "Ugh, I was so close!", Angry), P("Gördüm, bitiyordu.", "I saw. You almost had it."), K("Bir daha gireceğim.", "I'm going back in.", Angry) },
        _ => new[] { K("Çok sert vuruyor.", "It hits really hard.", Sad), P("Vurmadan önce bir an duruyor, fark ettin mi?", "It stops for a second before it hits. Did you notice?"), K("Yoo.", "No."), P("Bir dahakine ona bak.", "Watch for that next time.") },
    };

    // Bir şey ilk kez yapılınca: eve girişte sayılır, artınca söylenir
    private const int ToldWeapon = 42, ToldUpgrade = 43, ToldHalf = 44, ToldArcade = 45;
    private const float LongAway = 3f; // gün
    private static int Weapons => GameState.Instance.Data.unlockedWeapons.Count(u => u);
    private static int Upgrades { get { var d = GameState.Instance.Data; return d.heartLevel + d.speedLevel + d.magnetLevel + d.dashLevel + d.shieldLevel; } }
    private static int HalfTubes => GameState.Instance.Data.tubes.Count(t => t >= GameState.TubeTarget / 2);
    private int hadWeapons, hadUpgrades, hadHalf;

    private void CountFirsts() => (hadWeapons, hadUpgrades, hadHalf) = (Weapons, Upgrades, HalfTubes);

    private TalkLine[] FirstTalk()
    {
        var state = GameState.Instance;
        bool Once(bool now, int bit)
        {
            if (!now || state.HasTold(bit)) return false;
            state.MarkTold(bit);
            return true;
        }
        bool weapon = Weapons > hadWeapons, upgrade = Upgrades > hadUpgrades;
        (hadWeapons, hadUpgrades) = (Weapons, Upgrades);
        if (Once(weapon, ToldWeapon)) return new[] { P("O hiç oradan çıkmamıştı.", "No one's ever taken that one out.") };
        if (Once(upgrade, ToldUpgrade)) return new[] { P("Fark ettin mi?", "Feel it?"), K("Biraz.", "A little."), P("Ben buradan fark ettim.", "I can see it from here.", Smile) };
        if (Once(state.Data.arcadeBestRound > 0, ToldArcade)) return new[] { K("Bunun sonu yok mu?", "Doesn't this one end?"), P("Üstünde yazmıyordu.", "It didn't say on the front.") };
        if (away < LongAway) return null;
        away = 0f;
        return new[] { P("Geldin.", "You came back.", Smile), K("Ne kadar oldu?", "How long was it?"), P("Saatler duruyor, bilemedim.", "The clocks don't move. I couldn't tell.", Away) };
    }

    // Kapı yarıya gelince pilot çocuğun yanında belirir
    private IEnumerator HalfTalk()
    {
        GameState.Instance.MarkTold(ToldHalf);
        body.PlaceAt(1, (Vector2)Kid.position + Vector2.right * 1.7f);
        CrtEffect.Glitch(0.25f);
        Sfx.Play(Sfx.Lib?.dash, 0.6f);
        yield return Remark(P("Yarısı doldu. Geçen gün boştu burası.", "It's half full. It was empty the other day."));
    }

    private static TalkLine[] NextChat()
    {
        var state = GameState.Instance;
        if (state.Data.bossDefeated) return null;
        var all = Chats;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].pieces != Sealed || state.HasTold(ChatBit(i))) continue;
            state.MarkTold(ChatBit(i));
            return all[i].lines;
        }
        return null;
    }

    // Turdan dönünce arada bir (SENARYO 9); aynı konuşma art arda gelmez
    private static int lastTalk = -1;
    private static TalkLine[] Pick(params TalkLine[][] all) => all[lastTalk = lastTalk < 0 ? Random.Range(0, all.Length) : (lastTalk + Random.Range(1, all.Length)) % all.Length];

    private static TalkLine[] EscapeTalk()
    {
        var state = GameState.Instance;
        if (state.LastRunWavesCleared >= 5) return new[] { K("Sonu yok bunun.", "It never ends."), P("Ben de sonunu görmedim.", "I never saw the end of it either.") };
        if (Enumerable.Range(0, 4).Sum(c => state.GetLastRunKept((EnemyColor)c)) < 60) return Pick(
            new[] { P("Azı da az değildir.", "A little still counts.") },
            new[] { K("Az topladım.", "I didn't get much.", Sad), P("Geri geldin ya.", "You came back, though.", Smile) });
        return Pick(
            new[] { P("Kapıdan her geçişinde nefesimi tutuyorum.", "I hold my breath every time you go for that exit.") },
            new[] { K("Oradakiler beni tanıyor gibi.", "It's like they know me in there."), P("Bana hiç öyle bakmadılar.", "They never looked at me like that.") },
            new[] { P("Kapıyı senden önce gördüm bu sefer.", "I spotted the exit before you did this time."), K("Söyleseydin.", "You could've said so.", Angry) },
            new[] { K("Ceplerim ışık dolu.", "My pockets are full of light.", Smile), P("Cebin olması güzel şeymiş.", "Must be nice, having pockets.", Away) },
            new[] { P("Erken çıktın.", "You got out early."), K("Akıllı çıktım.", "I got out smart.", Smile) });
    }

    // Ölünce
    private static TalkLine[] DeathTalk() => Pick(
        new[] { K("Az kalmıştı.", "I was so close.", Sad), P("Gördüm. Geri geri yürüyordun.", "I saw. You were walking backwards.") },
        new[] { P("Bir dahakine sağa kaç.", "Next time, dodge right."), K("Sağda da vardı.", "There was one on the right too.", Angry) },
        new[] { K("Işıkların yarısı gitti.", "Half the lights are gone.", Sad), P("Yarısı burada.", "Half of them are here.") },
        new[] { P("Televizyona vurdum. İşe yaramadı.", "I hit the TV. It didn't help.", Sad) },
        new[] { P("Yastığını düzelttim.", "I fixed your pillow.", Away), K("...Sağ ol.", "...Thanks.") },
        new[] { K("Bir daha gireceğim.", "I'm going back in.", Angry), P("Biliyorum. Önce nefes al.", "I know. Breathe first.") });

    // Renk kaseti bulununca (EnemyColor sırası)
    private static TalkLine[] Hero(int color) => color switch
    {
        0 => new[]
        {
            K("Kaseti buldum. Üstünde boks eldiveni var.", "I found the tape. It's got a boxing glove on it."),
            P("Dur, takma hemen! O Dev'in kaseti.", "Wait, don't put it in yet! That's the Brawler's tape.", Scared),
            K("Dev kim ya?", "Who's the Brawler?"),
            P("Boksör. Aradığımız parçalardan biri onda, ama öyle isteyince vermiyor. Dövüşüp yenmen lazım.", "He's a boxer. He's got one of the pieces we need, but he won't just hand it over. You'll have to fight him for it."),
            K("Tamam, yenerim.", "Okay. I'll beat him.", Angry),
        },
        1 => new[] { K("Bu kasette taç var.", "This one's got a crown on it."), P("Vezir'in o. Bütün gün satranç oynuyor.", "That's the Queen's. She plays chess all day."), K("Kiminle?", "Who with?"), P("Hiç kimseyi görmedim yanında.", "I've never seen anyone with her.") },
        2 => new[] { K("Bunda araba var.", "There's a car on this one."), P("Yarışçı'nın kaseti. Onu hiç dururken görmedim.", "That's the Racer's tape. I've never seen him stop."), K("Nasıl konuşacağım onunla?", "How am I supposed to talk to him?"), P("Bilmem, bağırırsın herhalde.", "I don't know. Yell, I guess.") },
        _ => new[] { K("Mantara bak, ne tatlı.", "Look at the mushroom, it's so cute.", Smile), P("Onun yanında öyle deme, çok alınıyor.", "Don't say that around him. He'll get upset."), K("Niye?", "Why?"), P("Bilmiyorum, her şeye alınıyor.", "I don't know. He gets upset about everything.") },
    };

    // Boss yenilip dönülünce, kaçıncı parça olduğuna göre. İlkinde çocuk pilota ad takar
    private static TalkLine[] AfterWin(int pieces) => pieces switch
    {
        1 => new[]
        {
            P("Yendin! Gerçekten yendin!", "You won! You actually won!", Smile),
            K("Ben de inanamıyorum.", "I can't believe it either."),
            P("Parça bu mu?", "Is that the piece?"),
            K("Evet. Üç tane daha kaldı.", "Yeah. Three more to go."),
            P("Ben o kapının açılacağına hiç inanmamıştım.", "I never really thought that door would open.", Away),
            K("Açacağız. Bu arada sana hep 4812 mi diyeceğim ben?", "We'll open it. Hey, am I supposed to keep calling you 4812?"),
            P("Adım yok demiştim ya.", "I told you, I don't have a name.", Sad),
            K("Pilotsun sen. Bulut olsun mu adın?", "Well, you're a pilot. How about Cloud?", Smile),
            P("Bulut... Olur. Sevdim.", "Cloud... Okay. I like it.", Smile),
        },
        2 => new[]
        {
            K("Bulut, koridordaki fotoğrafta bizimkilerin yanında biri var.", "Cloud, there's someone next to my family in the hallway photo."),
            P("Hangi fotoğrafta?", "Which photo?", Away),
            K("Kapıların arasındaki. Yüzü görünmüyor.", "The one between the doors. You can't see their face."),
            P("Bilmem, hiç dikkat etmedim.", "I don't know, I never noticed.", Away),
            K("Her gün önünden geçiyorsun ama.", "You walk past it every day.", Angry),
            P("...Sonra konuşsak olur mu?", "...Can we talk about it later?", Sad),
        },
        3 => new[]
        {
            P("Sana bir şey söyleyeceğim ama kızma.", "I have to tell you something, but don't get mad.", Away),
            K("Ne oldu?", "What is it?"),
            P("Kapıdaki ses vardı ya, rüzgâr değildi.", "You know that noise at the door? It wasn't the wind.", Sad),
            K("Biliyorum.", "I know."),
            P("Niye bir şey demedin?", "Why didn't you say anything?"),
            K("Sen de korkmuştun, belli oluyordu.", "You were scared too. I could tell."),
        },
        _ => new[]
        {
            K("Sonuncusu bu.", "This is the last one."),
            P("...", "...", Away),
            K("Sevinmedin mi?", "Aren't you happy?"),
            P("Sevindim. Sonunda evine gideceksin.", "I am. You finally get to go home.", Sad).Slowly(),
            K("Sen ne yapacaksın?", "What about you?"),
            P("Ben buraya aitim. O kapıdan çıkabileceğimi sanmıyorum.", "I belong in here. I don't think I can go through that door.", Sad).Slowly(),
            K("Seni burada tek başına bırakmam.", "I'm not leaving you here by yourself.", Angry),
            P("Sen gelmeden önce de tek başımaydım.", "I was by myself before you came.", Away).Slowly(),
            K("O zaman beni tanımıyordun.", "You didn't know me then.", Sad),
            P("...", "...", Sad),
        },
    };

    private static int Sealed => Enumerable.Range(0, 4).Count(c => GameState.Instance.IsSealed((EnemyColor)c));
    private static int FullTubes => Enumerable.Range(0, 4).Count(c => GameState.Instance.IsTubeFull((EnemyColor)c));

    private const int ToldExit = 4, ToldOpened = 5;

    // Odada sırası gelen konuşma; yoksa null
    private TalkLine[] NextTalk()
    {
        var state = GameState.Instance;
        if (won)
        {
            won = false;
            GuideTalk.Unnamed = Sealed == 1;
            return AfterWin(Sealed);
        }
        for (int c = 0; c < 4; c++) // yenilen boss'u eve bir sonraki gelişte konuşurlar
        {
            if (c == wonColor || !state.IsSealed((EnemyColor)c) || state.HasTold(ToldQuest + c)) continue;
            state.MarkTold(ToldQuest + c);
            return AfterQuest(c);
        }
        for (int c = 0; c < 4; c++)
        {
            if (!state.HasCassette((EnemyColor)c) || state.IsSealed((EnemyColor)c) || state.HasTold(c)) continue;
            state.MarkTold(c);
            return Hero(c);
        }
        return null;
    }

    private static bool Free => !HomeReturn.Busy && !HomeHouse.Current.Passing && !HubPanels.AnyOpen && !HomeSeat.IsSeated && !GameState.Instance.HasRunResult;
    private static bool DoorReady => !GameState.Instance.Data.bossDefeated && !GameState.Instance.HasTold(ToldExit) && Enumerable.Range(0, 4).All(c => GameState.Instance.IsPiecePlaced((EnemyColor)c));

    // Dört parça da takılınca pilot dış kapının yanında belirir
    private IEnumerator ExitTalk()
    {
        GameState.Instance.MarkTold(ToldExit);
        body.PlaceAt(1, exitSpot);
        CrtEffect.Glitch(0.25f);
        Sfx.Play(Sfx.Lib?.dash, 0.6f);
        yield return SceneBegin(exitLook);
        yield return Knock();
        yield return Say(
            K("Yine o ses.", "There's that noise again.", Scared),
            P("Kapıyı açınca karşına çıkacak.", "It'll be right there when you open the door.", Sad),
            K("Kim olduğunu biliyor musun?", "Do you know who it is?"),
            P("Hayır. Ama bütün boss'lar ondan korkuyor.", "No. But all the bosses are scared of it.", Scared),
            K("Ben de korkuyorum.", "I'm scared too.", Scared),
            P("İstersen biraz bekleyelim.", "We can wait a while if you want."),
            K("Yok, eve gitmek istiyorum.", "No. I want to go home.", Angry),
            P("Tamam. Ben buradayım.", "Okay. I'm right here."));
        SceneEnd();
    }

    // Renkli kapı ilk kez dolunca pilot çocuğun yanında belirir
    private IEnumerator OpenedTalk()
    {
        GameState.Instance.MarkTold(ToldOpened);
        body.PlaceAt(1, (Vector2)Kid.position + Vector2.right * 1.7f);
        CrtEffect.Glitch(0.25f);
        Sfx.Play(Sfx.Lib?.dash, 0.6f);
        yield return Remark(K("Açıldı!", "It opened!"));
        yield return Remark(P("Vay be, gerçekten açıldı.", "Wow, it actually opened."));
        yield return Remark(K("Kaset içeride mi?", "Is the tape in there?"));
        yield return Remark(P("Bir yerdedir, arayalım.", "It's got to be somewhere. Let's look."));
    }

    private IEnumerator Hang(bool walkBack)
    {
        line = "";
        var house = HomeHouse.Current;
        if (!walkBack) body.PlaceAt(0, homeSpot);
        body.Renderer.enabled = true;
        float wait = 1.5f;
        CountFirsts();
        if (failed > 0 && Random.value > 0.6f) failed = 0;
        bool escaped = returned && (died ? failed == 0 : GameState.Instance.LastRunEscaped) && Random.value < 0.5f;
        while (true)
        {
            yield return null;
            if (body.Room != 0) // kendi odasına yürüyerek döner; çocuk başka odaya geçtiyse orada belirir
            {
                if (house.Passing) continue;
                if (house.Room != body.Room || body.WalkTo(house.DoorFront(body.Room, 0))) body.PlaceAt(0, homeSpot);
                continue;
            }
            if (body.WalkTo(homeSpot)) body.Stand(talk.Mouth);
            wait -= Time.deltaTime;
            if (!Free) continue;
            if (house.Room == 1 && DoorReady) { yield return ExitTalk(); continue; }
            if (house.Room == 1 && FullTubes > fullTubes)
            {
                fullTubes = FullTubes;
                if (!GameState.Instance.HasTold(ToldOpened)) yield return OpenedTalk();
                continue;
            }
            if (house.Room == 1 && HalfTubes > hadHalf)
            {
                hadHalf = HalfTubes;
                if (!GameState.Instance.HasTold(ToldHalf)) yield return HalfTalk();
                continue;
            }
            if (house.Room != 0) continue;
            var next = NextTalk();
            if (next != null)
            {
                yield return SceneBegin(null);
                yield return Say(next);
                SceneEnd();
                wait = QuipTime;
                escaped = false;
                continue;
            }
            var firsts = wait > QuipTime - 2f ? null : FirstTalk(); // az önce konuştuysa bekler
            if (firsts == null && failed > 0) { firsts = FailTalk(failed); failed = 0; }
            if (firsts != null)
            {
                foreach (var l in firsts) yield return Remark(l);
                wait = QuipTime;
                escaped = false;
                continue;
            }
            if (escaped)
            {
                escaped = false;
                foreach (var l in died ? DeathTalk() : EscapeTalk()) yield return Remark(l);
                wait = QuipTime;
                continue;
            }
            if (wait > 0f || body.Moving || Vector2.Distance(Kid.position, body.Position) > QuipDistance) continue;
            var said = NextChat();
            if (said == null)
            {
                var all = Quips;
                quip = (quip + (quip < 0 ? Random.Range(1, all.Length + 1) : 1)) % all.Length;
                said = all[quip];
            }
            foreach (var l in said) yield return Remark(l);
            wait = QuipTime;
        }
    }

    // ---- Ortak
    private static float Step => Time.deltaTime * (Fast ? FastRate : 1f);

    private static IEnumerator Wait(float time)
    {
        for (float t = 0f; t < time; t += Step) yield return null;
    }

    private IEnumerator SceneBegin(Vector2? at)
    {
        Busy = true;
        talk.Hide();
        if (at.HasValue) cam.Look(at.Value, 0.6f);
        for (float t = 0f; t < 0.6f; t += Step) { body.Stand(0); yield return null; }
    }

    private void SceneEnd()
    {
        cam.Release(0.5f);
        Busy = false;
    }

    // Kutudaki cümle: tuş önce yazıyı tamamlar, sonra geçer
    private IEnumerator Say(params TalkLine[] lines)
    {
        foreach (var l in lines) yield return SayOne(l);
    }

    private IEnumerator SayOne(TalkLine text)
    {
        talk.ShowBox(text);
        yield return null;
        while (true)
        {
            if (!text.Kid && text.Face == Away) body.Show(GuideWalker.SideIdle + (int)(Time.time / 0.55f) % 2, Kid.position.x > body.Position.x); // çocuktan öteye bakar
            else body.Stand(talk.Mouth);
            if (Pressed)
            {
                if (!talk.Typing) break;
                talk.FinishTyping();
            }
            yield return null;
        }
        talk.Hide();
        yield return null;
    }

    // Yürürken söylenen cümle: takılırsa arada bir yinelenir
    private void SetLine(string text)
    {
        line = text;
        sinceLine = RepeatTime;
    }

    private void TickLine()
    {
        sinceLine += Time.deltaTime;
        if (line.Length == 0 || sinceLine < RepeatTime || HubPanels.AnyOpen || HomeSeat.IsSeated || HomeHouse.Current.Passing || HomeHouse.Current.Room != body.Room) return;
        sinceLine = 0f;
        talk.ShowBalloon(line);
    }

    private bool Lead(int room, Vector2 spot)
    {
        TickLine();
        return body.LeadTo(room, spot, Kid, talk.Mouth);
    }

    private void PointAt(int room, Vector2 spot, bool left)
    {
        if (Lead(room, spot)) body.Stand(talk.Mouth, true, left);
    }

    // Bir kez söylenen balon, bitene kadar bekler
    private IEnumerator Remark(TalkLine text)
    {
        line = "";
        talk.ShowBalloon(text);
        while (talk.BalloonOpen) { body.Stand(talk.Mouth); yield return null; }
    }

    private void ShowSnow(bool on)
    {
        snow.gameObject.SetActive(on);
        snowLight.gameObject.SetActive(on);
    }

    private void Update()
    {
        if (GamePause.IsPaused) pausedFrame = Time.frameCount; // menüyü kapatan tık konuşmayı geçmesin
        if (!snow.gameObject.activeSelf) return;
        snow.sprite = snows[(int)(Time.time * 18f) % snows.Length];
        snowLight.intensity = 1.1f + 0.5f * Mathf.PerlinNoise(Time.time * 14f, 0f);
    }

    private static Vector2 Pixel(Vector2 p) => new Vector2(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f);
}

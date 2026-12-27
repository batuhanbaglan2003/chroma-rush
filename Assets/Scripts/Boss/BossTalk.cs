using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static TalkLine;

// Renk boss'larıyla çocuğun iki konuşması (docs/DIYALOG_YENI.md): biri kasetin dalgalarından önce (BossVisit), biri dalgalar bitince (BossArena).
// Çekirdek'le karşılaşma da buradan oynar (color 4, tek konuşma). Hepsi bir kez oynar. O sırada oyuncu durur; söz başın üstünde balondur, tuş geçirir, basılmazsa kendiliğinden ilerler.
public class BossTalk : MonoBehaviour
{
    private const float Lead = 0.7f, Gap = 0.15f;
    static readonly int[] ToldBefore = { 57, 58, 59, 60 }, ToldAfter = { 61, 62, 63, 52 }; // kayıttaki bitler

    public static bool Busy { get; private set; }
    // Söylenen sözün sırası ve boss'un o an konuşup konuşmadığı (hareket için)
    public int Line { get; private set; } = -1;
    public bool BossSpeaks { get; private set; }

    private int pausedFrame;

    public static bool Wanted(int color, bool after) => color >= 0 && color < 4 && !GameState.Instance.IsSealed((EnemyColor)color)
        && !GameState.Instance.HasTold((after ? ToldAfter : ToldBefore)[color]);

    public const int CoreLast = 9; // gülümsemesinin düştüğü söz
    public static bool CoreWanted => !GameState.Instance.Data.metCore && !GameState.Instance.Data.bossDefeated && GameState.Instance.CoreReached == 0;

    // speaker: balonun izlediği boss, height: başının yüksekliği
    // enter: boss'un gelişi (konuşma ondan sonra başlar), leave: son sözden sonra gidişi
    public IEnumerator Run(int color, bool after, Transform speaker, float height, PlayerHealth player, GuideTalk talk, Func<IEnumerator> enter = null, Func<IEnumerator> leave = null)
    {
        Busy = true;
        yield return null; // oyuncu kendini Start'ta kurar
        player.Hold(true);
        yield return new WaitForSeconds(Lead);
        if (enter != null) yield return enter();
        GuideTalk boss = talk.Twin("BossTalk", speaker, player.transform, height), kid = talk.Twin("KidTalk", speaker, player.transform, height);
        var lib = Sfx.Lib;
        boss.Boss = color;
        bool core = color == GameState.CoreBoss;
        boss.BossColor = (core ? EnemyColor.Red : (EnemyColor)color).ToColor();
        boss.Voice = lib == null ? null : color switch { 0 => lib.talkBrawler, 1 => lib.talkQueen, 2 => lib.talkRacer, 3 => lib.talkShroom, _ => lib.talkCore };
        foreach (var line in core ? Core : after ? After(color) : Before(color))
        {
            Line++;
            BossSpeaks = !line.Kid;
            if (line.Shakes) CrtEffect.Glitch(0.3f);
            var who = line.Kid ? kid : boss;
            who.ShowBalloon(line);
            yield return null;
            while (who.BalloonOpen)
            {
                if (Pressed)
                {
                    if (who.Typing) who.FinishTyping();
                    else who.Hide();
                }
                yield return null;
            }
            yield return new WaitForSeconds(Gap);
        }
        BossSpeaks = false;
        if (leave != null) yield return leave();
        Destroy(boss.gameObject);
        Destroy(kid.gameObject);
        if (core) GameState.Instance.MeetCore();
        else GameState.Instance.MarkTold((after ? ToldAfter : ToldBefore)[color]);
        player.Hold(false);
        Busy = false;
    }

    private void Update()
    {
        if (GamePause.IsPaused) pausedFrame = Time.frameCount; // menüyü kapatan tık konuşmayı geçmesin
    }

    private void OnDestroy() => Busy = false;

    private bool Pressed => SceneSkip.On || (!GamePause.IsPaused && Time.frameCount > pausedFrame + 1
        && ((Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)));

    // P: boss, K: çocuk (EnemyColor sırası)
    private static TalkLine[] Before(int color) => color switch
    {
        0 => new[]
        {
            P("YENİ RAKİP. YENİ RAKİP. ...Bu mu?", "NEW CHALLENGER. NEW CHALLENGER. ...This?"),
            K("Sendeki parçayı almaya geldim.", "I came for the piece you have."),
            P("Ben hiç yenilmedim. Hiç yenil-yenil-yenilmedim.", "I've never lost. Never lo-lo-lost.").Shaking(),
            K("Tamam da, parçayı verecek misin?", "Okay, but are you going to give me the piece?"),
            P("Sen rakip bile değilsin. Seninle dövüşmem.", "You're not even a challenger. I'm not fighting you."),
        },
        1 => new[]
        {
            P("Hoş geldin. Kaldığımız yerden devam edelim mi?", "Welcome back. Shall we pick up where we left off?"),
            K("Biz daha önce oynamadık ki.", "We've never played before."),
            P("...Sen o değilsin.", "...You're not him."),
            K("Kim değilim?", "Not who?"),
            P("Satranç biliyor musun?", "Do you know how to play chess?"),
            K("Pek bilmem.", "Not really."),
            P("O zaman kusura bakma, seninle oynayamam.", "Then I'm sorry. I can't play with you."),
            P("Hoş geldin. Kaldığımız yerden...", "Welcome back. Shall we pick up..."),
        },
        2 => new[]
        {
            P("Çekil yoldan!", "Get out of the way!"),
            K("Dur bir dakika! Parça sende mi?", "Hold on a second! Do you have the piece?"),
            P("Ne? Duymuyorum, motor çok ses yapıyor!", "What? I can't hear you over the engine!"),
            K("PARÇA! SENDE Mİ?", "THE PIECE! DO YOU HAVE IT?"),
            P("Ha, bende! Yarış bitince veririm!", "Oh, yeah! You can have it when the race is over!"),
            K("Ne zaman bitiyor?", "When's it over?"),
            P("Bilmiyorum!", "No idea!"),
        },
        _ => new[]
        {
            P("Gelme! Basma bana!", "Stay there! Don't step on me!"),
            K("Basmayacağım, bir şey soracağım.", "I won't. I just want to ask you something."),
            P("Öbürleri de öyle dedi.", "That's what the others said."),
            K("Hangi öbürleri?", "What others?"),
            P("Hepsi! Koşup geldiler, üstüme zıpladılar!", "All of them! They ran right up and jumped on me!"),
            K("Ben sadece parçayı istiyorum.", "I just want the piece."),
            P("Bak, sen de bir şey istiyorsun!", "See? You want something too!"),
        },
    };

    // Son boss (CoreLast: son söz)
    private static TalkLine[] Core => new[]
    {
        K("Burası bizim sokak değil.", "This isn't our street."),
        P("Hoş geldin! Kaseti beğendin mi?", "Welcome! Did you like the tape?"),
        K("Kaseti sen mi gönderdin?", "You sent me that tape?"),
        P("Evet! Evini de ben yaptım. Odan aynı olmuş, değil mi?", "I did! I made your house, too. Your room looks just right, doesn't it?"),
        K("Annem yok ama.", "My mom's not there, though."),
        P("Onu yapamadım.", "I couldn't make her."),
        K("Kapıyı aç. Eve gitmek istiyorum.", "Open the door. I want to go home."),
        P("Daha yeni geldin. Eskiden başka çocuklar da oynardı. Sonra kapatıp gittiler.", "You just got here. Other kids used to play, too. Then they turned me off and left."),
        K("Ben de gideceğim. Annem bekliyor.", "I'm leaving too. My mom's waiting."),
        P("Beni yenmeden gidemezsin. Beni de daha kimse yenmedi.", "Not until you beat me. And nobody ever has."),
    };

    private static TalkLine[] After(int color) => color switch
    {
        0 => new[]
        {
            P("Hâlâ ayaktasın.", "You're still standing."),
            K("Parçayı almadan gitmiyorum.", "I'm not leaving without that piece."),
            P("Sandığımdan güçlüymüşsün. Tamam, seninle ben dövüşeceğim.", "You're stronger than I thought. Fine. I'll fight you myself."),
        },
        1 => new[]
        {
            P("Hani satranç bilmiyordun?", "I thought you didn't know how to play."),
            K("Bilmiyorum zaten.", "I don't."),
            P("Bütün taşlarımı devirmişsin.", "You knocked over all my pieces."),
            K("Parçayı verseydin devirmezdim.", "I wouldn't have if you'd given me what I came for."),
            P("Hayır. Şimdi sıra bende.", "No. Now it's my turn."),
        },
        2 => new[]
        {
            P("Sen hâlâ burada mısın?", "You're still here?"),
            K("Yarışın bitmesini bekliyorum.", "I'm waiting for the race to end."),
            P("Bitmiyor işte! Kaç turdur dönüyorum, bitmiyor!", "It won't end! I keep going around and it won't end!"),
            K("O zaman ben durdururum seni.", "Then I'll stop you."),
            P("Önce yakala!", "Catch me first!"),
        },
        _ => new[]
        {
            P("Arkadaşlarımı da ezdin.", "You squashed my friends too."),
            K("Onlar bana saldırdı!", "They attacked me!"),
            P("Çünkü evimize girdin!", "Because you came into our home!"),
            K("...Parçayı ver, gideyim.", "...Give me the piece and I'll go."),
            P("Hayır. Bu sefer ben senin üstüne basacağım.", "No. This time I'm stepping on you."),
        },
    };
}

using TMPro;
using UnityEngine;

// Görev yazısı (GDD 13): sol üstte tek satır, o an ne yapılacağını söyler. Karakterler kural anlatmaz, onu bu yazı anlatır.
// Evde ve arenada aynıdır; kayda bakıp kendi değişir, değişince bir an parlar. Ara sahnede ve menülerde görünmez.
public class QuestLine : MonoBehaviour
{
    private const float FlashTime = 1.2f, Height = 18f;
    static readonly Color Rest = new Color(0.8f, 0.82f, 0.88f);

    private RectTransform box;
    private TextMeshProUGUI label;
    private UnityEngine.UI.Image mark;
    private string shown = "";
    private float flash;

    // pos: TV'li moddaki yeri, tubeShift: TV'siz modda eklenen kayma
    public void Build(RectTransform root, Vector2 pos, Vector2 tubeShift)
    {
        box = Ui.Rect(root, "Quest", new Vector2(0f, 1f), pos, new Vector2(100f, Height));
        Ui.Border(Ui.Image(box, null, new Color(0.03f, 0.035f, 0.06f, 1f)), Ui.Mid);
        mark = Ui.Image(Ui.Rect(box, "Mark", new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(4f, 4f)), null, Ui.White);
        label = Ui.Text(Ui.Rect(box, "Text", new Vector2(0f, 0.5f), new Vector2(14f, 1f), new Vector2(300f, 14f)), "", 12, TextAlignmentOptions.Left);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        TubeLayout.On(gameObject).Move(box, tubeShift);
        box.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (box == null) return;
        string now = Text();
        if (now != shown)
        {
            shown = now;
            box.gameObject.SetActive(now.Length > 0);
            label.text = now;
            box.sizeDelta = new Vector2(Mathf.Ceil(label.GetPreferredValues(now).x) + 21f, Height);
            flash = FlashTime;
        }
        flash = Mathf.Max(0f, flash - Time.deltaTime);
        label.color = mark.color = Color.Lerp(Rest, Color.white, flash / FlashTime);
        mark.enabled = flash <= 0f || Mathf.FloorToInt(flash * 5f) % 2 == 0;
    }

    private static string Text()
    {
        var state = GameState.Instance;
        if (BossTalk.Busy) return "";
        if (BossArena.Current != null) return FinalBoss.Current != null ? BeatBoss(FinalBoss.Current) : "";
        if (RoundManager.Current != null) return InRun(state);
        if (HubPanels.AnyOpen || HomeSeat.IsSeated || HomeEnding.Playing || HomeCargo.Busy || HomeGuide.Busy || HomeReturn.Busy || HomeInsert.Busy || state.HasRunResult || state.Ending) return "";
        return HomeCargo.Playing ? Opening() : HomeGuide.Current != null ? AtHome(state) : "";
    }

    private static string BeatBoss(FinalBoss boss) => boss.Cue != "" ? boss.Cue : !boss.Solo ? Loc.T("Çekirdek'i yen", "Beat the Core") : boss.StartColor switch
    {
        EnemyColor.Red => Loc.T("Dev'i yen", "Beat the Brawler"),
        EnemyColor.Blue => Loc.T("Vezir'i yen", "Beat the Queen"),
        EnemyColor.Yellow => Loc.T("Yarışçı'yı yen", "Beat the Racer"),
        _ => Loc.T("Mantar'ı yen", "Beat the Shroom"),
    };

    private static string InRun(GameState state)
    {
        var run = RunTracker.Current;
        if (run == null || run.Ended || ArenaGuide.Current != null && ArenaGuide.Current.Teaching) return "";
        if (state.Mission >= 0 && !run.Arcade)
            return Loc.T("Dalgaları geç ", "Clear the waves ") + $"{RoundManager.Current.WavesCleared}/{RoundManager.MissionWaves}";
        if (run.Arcade) return "";
        return ExitPortal.Current != null ? Loc.T("Kapıdan çık ya da devam et", "Take the exit or keep going") : Loc.T("Orb topla", "Collect orbs");
    }

    // Gerçek ev, açılış
    private static string Opening() => HomeCargo.Stage switch
    {
        HomeCargo.Delivery => Loc.T("Kutuyu al", "Pick up the box"),
        HomeCargo.Carry => Loc.T("Kutuyu odana götür", "Take the box to your room"),
        HomeCargo.Open => Loc.T("Kutuyu aç", "Open the box"),
        HomeCargo.Insert => Loc.T("Kaseti konsola tak", "Put the tape in the console"),
        HomeCargo.SwitchOn => Loc.T("Televizyonu aç", "Turn on the TV"),
        _ => Loc.T("Televizyona otur", "Sit at the TV"),
    };

    private static string AtHome(GameState state)
    {
        switch (state.Data.guideStep)
        {
            case HomeGuide.Meet: return HomeGuide.Called ? Loc.T("Odana dön", "Go back to your room") : Loc.T("Evi gez, dış kapıyı dene", "Look around, try the front door");
            case HomeGuide.ExitDoor: return Loc.T("Pilotun peşinden git", "Follow the pilot");
            case HomeGuide.Tv: return Loc.T("Televizyona otur", "Sit at the TV");
            case HomeGuide.Chest: return Loc.T("Sandığa bak", "Look in the chest");
            case HomeGuide.ColorDoor when !state.HasTold(HomeGuide.ToldShelf): return Loc.T("Kitaplığa bak", "Look at the bookshelf");
            case HomeGuide.ColorDoor: return Loc.T("Bir renkli kapıya orb ver", "Give orbs to a colored door");
            case HomeGuide.Farewell: return "";
        }
        if (state.Data.bossDefeated) return "";

        int best = -1, placed = 0;
        for (int i = 0; i < 4; i++)
        {
            var c = (EnemyColor)i;
            if (state.IsSealed(c) && !state.IsPiecePlaced(c)) return Loc.T("Parçayı dış kapıya tak", "Put the piece in the front door");
            if (state.IsPiecePlaced(c)) placed++;
        }
        if (placed == 4) return Loc.T("Dış kapıdan çık", "Go through the front door");
        for (int i = 0; i < 4; i++)
            if (state.HasCassette((EnemyColor)i) && !state.IsInserted((EnemyColor)i)) return Loc.T("Kaseti konsola tak", "Put the tape in the console");
        for (int i = 0; i < 4; i++)
        {
            var c = (EnemyColor)i;
            if (state.IsInserted(c) && !state.IsSealed(c)) return Loc.T($"{Name(c)} kaseti bitir", $"Beat the {Name(c)} tape");
        }
        for (int i = 0; i < 4; i++)
        {
            var c = (EnemyColor)i;
            if (state.IsSealed(c)) continue;
            if (state.IsTubeFull(c)) return Loc.T($"{Name(c)} odadaki kaseti bul", $"Find the tape in the {Name(c)} room");
            if (best < 0 || state.GetTube(c) > state.GetTube((EnemyColor)best)) best = i;
        }
        if (best < 0) return "";
        var door = (EnemyColor)best;
        string count = $" {state.GetTube(door)}/{GameState.TubeTarget}";
        if (state.GetTube(door) == 0) return Loc.T("Orb topla, bir kapıyı doldur", "Collect orbs and fill a door") + count;
        return Loc.T($"{Name(door)} kapıyı doldur", $"Fill the {Name(door)} door") + count;
    }

    private static string Name(EnemyColor c) => c switch
    {
        EnemyColor.Red => Loc.T("Kırmızı", "red"),
        EnemyColor.Blue => Loc.T("Mavi", "blue"),
        EnemyColor.Yellow => Loc.T("Sarı", "yellow"),
        _ => Loc.T("Yeşil", "green"),
    };
}

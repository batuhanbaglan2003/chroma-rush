using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Silah menüsü (GDD 7.1, 7.2, 7.4, 13): oyuncak sandığının içi. Her rengin silahları bir sütunda, dipte temel silah.
// Sağdaki kâğıtta seçili silahın canlı gösterimi (WeaponDemo), geliştirmeleri ve düğmesi.
// Fare, yön tuşları ya da kolla seçilir (kolda A açık silahta kâğıda geçer); fiyatlar renkli orb'la, cüzdandan ödenir. Esc ile kapatma PauseMenu'de.
// Zemin MenuSandik.aseprite (menu_oyun.py), buradaki yerler oradaki piksellerdir.
public class WeaponTreeUI : MonoBehaviour
{
    [SerializeField] private UpgradeData upgrades;
    [SerializeField] private Sprite[] orbIcons;
    [SerializeField] private Sprite back, demoHero;
    [SerializeField] private Sprite[] demoEnemy;

    public static bool IsOpen { get; private set; }

    static readonly Color Cream = new Color32(0xFF, 0xF1, 0xD0, 0xFF), Ink = new Color32(0x2C, 0x24, 0x30, 0xFF);
    static readonly Color SoftInk = new Color32(0x7A, 0x6A, 0x60, 0xFF), Faded = new Color32(0x8A, 0x86, 0x90, 0xFF);
    static readonly Color Brass = new Color32(0xD8, 0xAC, 0x58, 0xFF), PipOff = new Color32(0xCD, 0xBE, 0x9A, 0xFF);
    static readonly Color Mark = new Color32(0xB8, 0x43, 0x4A, 0xFF);

    const float CellW = 67f, CellH = 44f, GunScale = 3f;

    private RectTransform root, content;
    private WalletView wallet;
    private WeaponDemo demo;
    private int selected = 1;
    private int openedFrame;

    private void Start()
    {
        root = Ui.Stretch(transform, "WeaponTree");
        Ui.Image(root, null, Ui.Dim, raycast: true);
        var panel = Ui.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 270));
        Ui.Image(panel, back, Color.white);

        demo = Ui.At(panel, "Demo", 339, 23, 122, 52).gameObject.AddComponent<WeaponDemo>();
        demo.Build(demoHero, demoEnemy);
        content = Ui.Stretch(panel, "Content");
        wallet = new WalletView(panel, null, new Vector2(0, 1), new Vector2(338, -240), 33f, 12f, 8f, orbIcons);
        Ui.CloseCross(panel, Close);
        root.gameObject.SetActive(false);
        GameState.Instance.Changed += Refresh;
    }

    private void OnDestroy()
    {
        IsOpen = false;
        if (GameState.HasInstance) GameState.Instance.Changed -= Refresh;
    }

    public void Open()
    {
        IsOpen = true;
        root.gameObject.SetActive(true);
        selected = 1;
        foreach (int w in GameState.Instance.Data.loadout)
            if (w > 0) { selected = w; break; }
        openedFrame = Time.frameCount;
        focus = -1;
        Refresh();
    }

    public void Close()
    {
        IsOpen = false;
        root.gameObject.SetActive(false);
    }

    // Izgaradaki yer ↔ silah sırası (0: temel silah, sonra sıra sıra dört renk)
    private int Count => Mathf.Min(upgrades.weapons.Length, SaveData.MaxWeapons);
    private static Rect Cell(int i) => i == 0 ? new Rect(22, 209, 280, 38) : new Rect(22 + (i - 1) % 4 * 71, 21 + (i - 1) / 4 * 47, CellW, CellH);

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame || GamePause.IsPaused) return;
        int dx = Controls.MenuX, dy = Controls.MenuY;
        if (focus >= 0)
        {
            if (dx < 0) StepBack();
            else if (dy != 0) Focus(Mathf.Clamp(focus + dy, 0, paper.Count - 1));
            else if (Controls.Confirm) paper[focus].act?.Invoke();
            return;
        }
        if (dx != 0 || dy != 0) Move(dx, dy);
        else if (Controls.PadA && GameState.Instance.Data.unlockedWeapons[selected])
            Focus(upgrades.weapons[selected].weapon.colored ? paper.Count - 1 : 0); // renkli silahta önce "TURA AL"
        else if (Controls.Confirm) Act();
    }

    // Kolla kâğıttaki satırlar: geliştirmeler ve en altta düğme. -1: silahların üstünde
    private int focus = -1;
    private readonly System.Collections.Generic.List<(RectTransform rt, Action act)> paper = new System.Collections.Generic.List<(RectTransform, Action)>();

    private void Focus(int i)
    {
        if (i == focus) return;
        Sfx.Play(Sfx.Lib?.uiClick, 0.4f);
        focus = i;
        Refresh();
    }

    // Kâğıttan silahlara döner; zaten silahlardaysa false (PauseMenu ekranı kapatır)
    public bool StepBack()
    {
        if (focus < 0) return false;
        Focus(-1);
        return true;
    }

    private void Move(int dx, int dy)
    {
        int lastRow = (Count - 2) / 4;
        if (selected == 0)
        {
            if (dy < 0) Select(lastRow * 4 + 1);
            return;
        }
        int col = Mathf.Clamp((selected - 1) % 4 + dx, 0, 3), row = Mathf.Max(0, (selected - 1) / 4 + dy);
        int next = row > lastRow ? 0 : row * 4 + col + 1;
        if (next < Count) Select(next);
    }

    private void Select(int i)
    {
        if (i == selected) return;
        Sfx.Play(Sfx.Lib?.uiClick, 0.6f);
        selected = i;
        focus = -1;
        Refresh();
    }

    // Seçili silahın düğmesi: kilitliyse açar, açıksa tura koyar ya da çıkarır
    private void Act()
    {
        var node = upgrades.weapons[selected];
        if (!node.weapon.colored) return;
        var state = GameState.Instance;
        if (state.Data.unlockedWeapons[selected])
        {
            Sfx.Play(Sfx.Lib?.uiClick, 0.6f);
            state.ToggleLoadout(selected);
            return;
        }
        int i = selected;
        if (!state.TryPurchase(Price.Of(node.weapon.color, node.unlockCost), d => d.unlockedWeapons[i] = true)) return;
        Sfx.Play(Sfx.Lib?.weaponUnlock);
        // O renkte seçili silah yoksa yeni silah hemen tura eklenir
        if (state.LoadoutOf(node.weapon.color) < 0) state.ToggleLoadout(i);
    }

    // İçerik her değişiklikte baştan kurulur: az sayıda öğe var, basit kalsın.
    private void Refresh()
    {
        if (!IsOpen) return;
        foreach (Transform child in content) Destroy(child.gameObject);
        SaveData s = GameState.Instance.Data;
        wallet.SetAll(s.wallet);
        selected = Mathf.Clamp(selected, 0, Count - 1);
        for (int i = 0; i < Count; i++) BuildCell(s, i);
        paper.Clear();
        BuildPaper(s, selected);
        focus = Mathf.Min(focus, paper.Count - 1);
        if (focus >= 0) Corners(paper[focus].rt, paper[focus].rt.sizeDelta, 7f, Mark);
    }

    // Seçili olanın köşe işaretleri
    private static void Corners(RectTransform on, Vector2 size, float arm, Color color)
    {
        foreach (var (x, y) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
        {
            Ui.Image(Ui.At(on, "Mark", x * (size.x - arm), y * (size.y - 2), arm, 2), null, color);
            Ui.Image(Ui.At(on, "Mark", x * (size.x - 2), y * (size.y - arm), 2, arm), null, color);
        }
    }

    private void BuildCell(SaveData s, int i)
    {
        var node = upgrades.weapons[i];
        WeaponData w = node.weapon;
        Rect r = Cell(i);
        bool owned = s.unlockedWeapons[i], equipped = i == 0 || GameState.Instance.InLoadout(i);
        var cell = Ui.At(content, "Weapon" + i, r.x, r.y, r.width, r.height);
        var hit = Ui.Image(cell, null, Color.clear, raycast: true);
        Color c = w.DisplayColor;

        float gunY = i == 0 ? 15f : 18f;
        if (owned) Gun(cell, w, r.width / 2f + 1f, gunY + 2f, new Color(0.04f, 0.03f, 0.06f, 0.7f));
        Gun(cell, w, r.width / 2f, gunY, owned ? c : Color.Lerp(c, Color.black, 0.82f));
        if (equipped) // pirinç etiket: tura götürülüyor
        {
            float ty = r.height - 11f;
            Ui.Image(Ui.At(cell, "Tag", r.width / 2f - 15f, ty, 30, 9), null, Ui.PanelInk);
            Ui.Image(Ui.At(cell, "Brass", r.width / 2f - 14f, ty + 1f, 28, 7), null, Brass);
            Ui.Image(Ui.At(cell, "Color", r.width / 2f - 12f, ty + 3f, 24, 3), null, c);
        }
        else if (!owned) PriceTag(cell, Price.Of(w.color, node.unlockCost), r.width / 2f, r.height - 13f, 0, Cream, Faded);

        if (i == selected) Corners(cell, r.size, 11f, focus < 0 ? Cream : new Color(Cream.r, Cream.g, Cream.b, 0.4f));
        var button = cell.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Select(i));
    }

    private static void Gun(RectTransform cell, WeaponData w, float x, float y, Color color)
    {
        if (w.heldSprite == null) return;
        Vector2 size = w.heldSprite.rect.size * GunScale;
        Ui.Image(Ui.At(cell, "Gun", Mathf.Round(x - size.x / 2f), Mathf.Round(y - size.y / 2f), size.x, size.y), w.heldSprite, color);
    }

    // Orb ikonu ve sayı. align 0: x ortası, 1: x sağ ucu. Her renkten ödenen fiyatta dört ikon.
    private void PriceTag(RectTransform parent, Price price, float x, float y, int align, Color can, Color cannot)
    {
        int first = -1, kinds = 0;
        for (int c = 0; c < 4; c++) if (price[c] > 0) { kinds++; if (first < 0) first = c; }
        if (first < 0) return;
        bool ok = GameState.Instance.CanAfford(price);
        string n = price[first].ToString();
        float w = kinds * 9f + 2f + n.Length * 6f, left = Mathf.Round(align == 0 ? x - w / 2f : x - w);
        for (int c = 0, k = 0; c < 4; c++)
        {
            if (price[c] <= 0) continue;
            var color = ((EnemyColor)c).ToColor();
            Ui.Image(Ui.At(parent, "Orb", left + k++ * 9f, y + 1f, 9, 9), orbIcons[c], ok ? Color.white : new Color(0.55f, 0.55f, 0.55f)).preserveAspect = true;
        }
        Ui.Line(parent, "Price", left + kinds * 9f + 2f, y, 60, n, TextAlignmentOptions.Left, ok ? can : cannot);
    }

    // Sağdaki kâğıt: gösterim, ad, açıklama, geliştirmeler, düğme
    private void BuildPaper(SaveData s, int i)
    {
        var node = upgrades.weapons[i];
        WeaponData w = node.weapon;
        bool owned = s.unlockedWeapons[i];
        demo.Show(w);
        Color dark = Color.Lerp(w.colored ? w.DisplayColor : Color.gray, Ink, 0.45f);
        Ui.Line(content, "Name", 330, 79, 140, w.Name, TextAlignmentOptions.Center, dark);
        var desc = Ui.Text(Ui.At(content, "Desc", 336, 91, 128, 43), w.Desc, 9, TextAlignmentOptions.Top, SoftInk);
        desc.lineSpacing = -22f;

        if (owned)
        {
            UpgradeRow(i, 0, Loc.T("Hasar", "Damage"), s.damageLevels[i], upgrades.damageCosts, d => d.damageLevels[i]++);
            UpgradeRow(i, 1, Loc.T("Hız", "Rate"), s.rateLevels[i], upgrades.rateCosts, d => d.rateLevels[i]++);
            if (w.colored) UpgradeRow(i, 2, Loc.T("Verim", "Yield"), s.efficiencyLevels[i], upgrades.efficiencyCosts, d => d.efficiencyLevels[i]++);
            else
            {
                Row(w, 2, Loc.T("Delme", "Pierce"), s.pierceLevel, upgrades.pierceCosts.Length, UpgradeData.EachColorPrice(upgrades.pierceCosts, s.pierceLevel), d => d.pierceLevel++);
                Row(w, 3, Loc.T("Çift atış", "Double"), s.twinLevel, upgrades.twinCosts.Length, UpgradeData.EachColorPrice(upgrades.twinCosts, s.twinLevel), d => d.twinLevel++);
            }
        }
        if (!w.colored) return; // temel silah hep elde
        bool equipped = GameState.Instance.InLoadout(i);
        var price = Price.Of(w.color, node.unlockCost);
        var fill = !owned && !GameState.Instance.CanAfford(price) ? new Color32(0x8E, 0x84, 0x7C, 0xFF) : (Color32)dark;
        var b = Ui.Plaque(content, "Act", 340, 205, 120, 17, fill, Act);
        paper.Add(((RectTransform)b.transform, Act));
        if (owned) Ui.Line((RectTransform)b.transform, "Label", 0, 2, 120, equipped ? Loc.T("TURADA", "EQUIPPED") : Loc.T("TURA AL", "EQUIP"), TextAlignmentOptions.Center, Cream);
        else
        {
            Ui.Line((RectTransform)b.transform, "Label", 8, 2, 50, Loc.T("AÇ", "UNLOCK"), TextAlignmentOptions.Left, Cream);
            PriceTag((RectTransform)b.transform, price, 112, 2, 1, Cream, Cream);
        }
    }

    private void UpgradeRow(int weapon, int row, string label, int level, int[] costs, Action<SaveData> apply)
    {
        var w = upgrades.weapons[weapon].weapon;
        int max = w.colored ? costs.Length : Mathf.Min(costs.Length, upgrades.baseWeaponCosts.Length);
        Row(w, row, label, level, max, level >= max ? Price.None : upgrades.WeaponUpgradePrice(weapon, costs, level), apply);
    }

    private void Row(WeaponData w, int row, string label, int level, int max, Price price, Action<SaveData> apply)
    {
        bool can = price.Valid && GameState.Instance.CanAfford(price);
        var r = Ui.At(content, label, 334, 138 + row * 21, 132, 20);
        var img = Ui.Image(r, null, Color.white, raycast: true);
        Ui.Line(r, "Label", 4, w.colored ? 4 : 0, 46, label, TextAlignmentOptions.Left, Ink);
        if (w.colored) Ui.Pips(r, 50, 8, level, max, w.DisplayColor, PipOff);
        else Ui.Pips(r, 4, 13, level, max, SoftInk, PipOff); // dört renkli fiyat geniş, kutular yazının altında
        if (price.Valid) PriceTag(r, price, 129, 4, 1, Ink, new Color32(0xA0, 0x92, 0x84, 0xFF));
        Ui.RowButton(r, img, new Color32(0xD8, 0xAC, 0x58, 0x70), can, Buy);
        paper.Add((r, can ? Buy : null));

        void Buy()
        {
            if (GameState.Instance.TryPurchase(price, apply)) Sfx.Play(Sfx.Lib?.uiClick, 0.6f);
        }
    }
}

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Masadaki disketin menüsü (GDD 12): oyun zaten kendiliğinden kaydedilir, burada yalnız ne yapılacağı sorulur.
// Devam et, ana menü ya da oyunu kapat. Tarayıcıdaki oyun kendini kapatamaz, orada son satır yoktur.
public class ExitScreen : MonoBehaviour
{
    const float RowW = 224f, RowH = 22f, TitleH = 44f;
    static readonly Color OsdBlue = new Color32(0x26, 0x2E, 0x86, 0xF2);

    private static bool open;
    public static int ClosedFrame { get; private set; } = -1; // kapatan tuş aynı karede masayı ya da duraklatmayı açmasın
    public static bool IsOpen => open || ClosedFrame == Time.frameCount;

    private readonly List<OsdRow> rows = new List<OsdRow>();
    private RectTransform root;
    private TextMeshProUGUI played;
    private int selected, openedFrame;

    private void Start()
    {
        root = Ui.Stretch(transform, "ExitScreen");
        var dim = Ui.Stretch(root, "Dim"); // kenarları camın dışına taşar
        dim.offsetMin = new Vector2(-80f, -80f);
        dim.offsetMax = new Vector2(80f, 80f);
        Ui.Image(dim, null, new Color(0f, 0f, 0.05f, 0.35f), raycast: true);

#if UNITY_WEBGL && !UNITY_EDITOR
        const int count = 2;
#else
        const int count = 3;
#endif
        var panel = Ui.Rect(root, "Main", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RowW + 12f, TitleH + count * RowH + 12f));
        Ui.Border(Ui.Image(panel, null, OsdBlue, raycast: true), Ui.White);
        Ui.Text(Ui.Rect(panel, "Title", new Vector2(0f, 1f), new Vector2(16f, -6f), new Vector2(200f, 16f)),
            Loc.T("OYUN KAYDEDİLDİ", "GAME SAVED"), 11, TextAlignmentOptions.Left).textWrappingMode = TextWrappingModes.NoWrap;
        played = Ui.Text(Ui.Rect(panel, "Played", new Vector2(0f, 1f), new Vector2(16f, -23f), new Vector2(200f, 14f)), "", 9, TextAlignmentOptions.Left);
        played.textWrappingMode = TextWrappingModes.NoWrap;
        Ui.Image(Ui.Rect(panel, "Line", new Vector2(0.5f, 1f), new Vector2(0f, -TitleH + 2f), new Vector2(RowW, 1f)), null, Ui.White);

        Row(panel, Loc.T("Devam et", "Keep playing"), Close);
        Row(panel, Loc.T("Ana menü", "Main menu"), SceneLoader.LoadMenu);
        if (count > 2) Row(panel, Loc.T("Oyunu kapat", "Quit game"), Quit);
        root.gameObject.SetActive(false);
    }

    private void OnDestroy() => open = false;

    public void Open()
    {
        GameState.Instance.SaveLoad();
        open = true;
        openedFrame = Time.frameCount;
        int minutes = (int)(GameState.Instance.Data.playTime / 60f);
        played.text = Loc.T($"Oynadığın süre: {minutes / 60} sa {minutes % 60} dk", $"Time played: {minutes / 60}h {minutes % 60}m");
        root.gameObject.SetActive(true);
        Select(0);
        HubHud.SetHint(this, "");
    }

    private void Close()
    {
        open = false;
        ClosedFrame = Time.frameCount;
        root.gameObject.SetActive(false);
        HubHud.ClearHint(this);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    private void Update()
    {
        var k = Keyboard.current;
        if (!open || k == null || Time.frameCount == openedFrame) return; // masadaki E ilk satıra da basmasın
        int dy = (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame ? 1 : 0)
               - (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame ? 1 : 0);
        if (dy != 0) Select((selected + dy + rows.Count) % rows.Count);
        if (k.escapeKey.wasPressedThisFrame) Close();
        else if (k.eKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame && !k.altKey.isPressed) rows[selected].Pressed();
    }

    private void Select(int index)
    {
        selected = index;
        for (int i = 0; i < rows.Count; i++) rows[i].Select(i == selected);
    }

    private void Row(RectTransform panel, string label, Action press)
    {
        int index = rows.Count;
        var rt = Ui.Rect(panel, "Row" + index, new Vector2(0.5f, 1f), new Vector2(0f, -TitleH - 4f - index * RowH), new Vector2(RowW, RowH));
        var row = rt.gameObject.AddComponent<OsdRow>();
        row.Hovered = () => { if (selected != index) Select(index); };
        row.Pressed = () =>
        {
            Sfx.Play(Sfx.Lib?.uiClick, 0.6f);
            press();
        };
        row.Build(label, RowW, RowH);
        rows.Add(row);
    }
}

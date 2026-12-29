using UnityEngine;

// Odanın solundaki çıkış masası: E ile kaydeder ve ne yapılacağını soran menüyü açar (GDD 12).
public class ExitDesk : Interactable
{
    [SerializeField] private ExitScreen screen;

    protected override void Interact() => screen.Open();

    protected override void NearChanged(bool near)
    {
        if (near) HubHud.SetHint(this, Loc.T("{E}: Kayıt / Çıkış", "{E}: Save / Exit"));
        else HubHud.ClearHint(this);
    }
}

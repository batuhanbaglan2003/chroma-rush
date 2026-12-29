using UnityEngine;
using UnityEngine.Rendering.Universal;

// Telefonda oyunun görüntüsü bütün ekranı kaplar (GDD 3): 16:9'dan geniş ekranda yanlardan daha çok yer görünür, yükseklik aynı kalır.
// Bilgisayarda görüntü hep 16:9'dur. CrtEffect sahne açılınca ve ekran boyu değişince uygular.
public static class WideView
{
    public const float Base = 16f / 9f;
    private const float Widest = 2.4f; // arena ve ana menünün masası buna kadar yeter

    public static bool On { get; set; } = Application.isMobilePlatform;

    // Görüntünün en-boy oranı
    public static float Aspect => On ? Mathf.Clamp(Screen.width / (float)Mathf.Max(1, Screen.height), Base, Widest) : Base;

    // 16:9'a göre verilen görüş alanının bu ekrandaki hâli
    public static Vector2 Half(Vector2 half) => On ? new Vector2(half.y * Aspect, half.y) : half;

    public static void Apply()
    {
        if (!On) return;
        var cam = Camera.main;
        if (cam == null || !cam.TryGetComponent(out PixelPerfectCamera pixel)) return;
        int width = Mathf.FloorToInt(pixel.refResolutionY * Aspect / 2f + 0.01f) * 2;
        if (pixel.refResolutionX != width) pixel.refResolutionX = width;
    }
}

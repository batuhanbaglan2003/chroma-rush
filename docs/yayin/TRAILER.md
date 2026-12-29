# Trailer

**Amaç:** itch.io sayfasının en üstünde duracak, birkaç saniyede "bunu deneyeyim" dedirtecek kısa video.
**Biçim:** 63 saniye, 1920x1080, 60 kare, MP4. Yazılar İngilizce ve oyunun fontuyla (m5x7).

## Akış
| Süre | Görüntü | Yazı |
|---|---|---|
| 0-3 | Arenadan en hareketli an | yok |
| 3-16 | Kargo, konsol, televizyona çekilme | An old TV. A box at the door. |
| 16-22 | Öbür boyuttaki ev, kablolar, kilitli kapılar | It won't let you go home. |
| 22-38 | Arena: silahlar, kombo, orb | Your ammo is your money. / Leave now, or stay for more? |
| 38-48 | Dört boss, her biri yaklaşık 2 saniye | Four cartridges. Four bosses. |
| 48-57 | Son boss, üç rengiyle | And one more behind the screen. |
| 57-63 | Televizyon kapanır, logo | CHROMA RUSH / Play free on itch.io |

Müzik: başta ev müziği, televizyona çekilince arena müziği, son boss'ta kendi müziği. Kesmeler ritme oturur.

## Olmayacaklar
- Oyunda olmayan bir şey: bütün görüntüler gerçek oyundan.

## Yaklaşımlar
1. Kullanıcı oynar, Windows kaydeder: en doğal görüntü, ama kullanıcının vaktini alır.
2. **Otomatik kayıt (seçilen):** oyunu bir bot oynar. Savaşlar biraz daha yapay görünür.
3. Ekran görüntülerinden kurgu: hareket olmadığı için zayıf.

## Nasıl yapılıyor
- Kayıt, projenin `Builds/Trailer_proje` kopyasında yapılır (git'e girmez). Asıl oyunun koduna ve kayıtlarına dokunulmaz.
- Bot sanal klavye ve fareyle oynar, hasar almaz; oyun sabit 60 karede ilerler.
- Ses efektlerinin zamanı kayıt sırasında yazılır, kurguda aynı dosyalarla yeniden karıştırılır.
- Kurgu: ffmpeg ve Python.
- Yeniden üretmek: `Builds/Trailer_proje` içinde `cek.sh` (çekim), `plan.py` (sahne sırası, yazılar), `kurgu.py` (video). Çıktı: `docs/yayin/trailer.mp4`.

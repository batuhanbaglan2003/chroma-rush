# Trailer

**Amaç:** itch.io sayfasının en üstünde duracak, birkaç saniyede "bunu deneyeyim" dedirtecek kısa video.
**Biçim:** 69 saniye, 1920x1080, 60 kare, MP4. Yazılar İngilizce ve oyunun fontuyla (m5x7).

## Akış
| Süre | Görüntü | Yazı |
|---|---|---|
| 0-14 | Ev, kargo kutusu, televizyon; kamera çocukla birlikte ekrana dalar | An old TV. A box at the door. |
| 14-20 | Öbür evin holü, sonra odadaki televizyondan arenaya giriş | It won't let you go home. |
| 20-41 | Arena, gittikçe kalabalıklaşır | Your ammo is your money. / Leave now, or stay for more? |
| 41-52 | Dört boss | Four cartridges. Four bosses. |
| 52-62 | Son boss, üç rengiyle | And one more, behind the front door. |
| 62-69 | Ekrandan geri çıkılır, televizyon kapanır, logo | CHROMA RUSH / Play free on itch.io |

Müzik: baştan sona tek ezgi. Ev müziği, aynı ezginin hızlı hâli olan son boss müziğine bağlanır, sonda ev müziğine döner. Kesmeler ölçü başlarında.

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
- Yeniden üretmek: `Builds/Trailer_proje` içinde `cek.sh` (çekim), `plan2.py` (sahne sırası, yazılar), `kurgu.py` (video). Çıktı: `docs/yayin/trailer_v2.mp4` (ilk sürüm: `trailer.mp4`, `plan_v1.py`).

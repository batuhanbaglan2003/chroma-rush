# Kol (gamepad) desteği: kısa tasarım

**Amaç:** Oyun daha çok cihazda oynansın. Kol ilk adım; çubukla nişan alma sonradan telefonun dokunmatik çubuklarında da kullanılacak.
Android (itch.io'dan APK), Mac ve Linux sonraki adımlar. iPhone ve Google Play şimdilik yok.

## Yaklaşım
- **Seçilen: tek ortak girdi sınıfı (`Controls`).** Klavye, fare ve kol tek yerde okunur, ekranlar "onayla, geri, sağ, sol" diye sorar. Telefon da buraya eklenir.
- Her ekrana ayrı ayrı kol kodu eklemek: yirmiden fazla yerde aynı kod, telefonda baştan yapılır.
- Bütün girdiyi Input System eylemlerine taşımak: en düzenlisi ama çalışan klavye kodunun tamamı değişir, risk büyük.

## Tuşlar
| Kol | Savaş ve ev | Menüler |
|---|---|---|
| Sol çubuk | yürü | gez (yön tuşları da olur) |
| Sağ çubuk | nişan al; bırakınca son yön kalır | - |
| RT | ateş | - |
| LT | atılma | - |
| LB / RB | önceki / sonraki silah | - |
| A | etkileşim, konuşmayı geçme; basılı tutunca sahne hızlanır | seç |
| B | basılı tut: sahneyi geç | geri |
| Start | duraklat | kapat |

PlayStation kolunda yazılar X, O, R2, L2, R1 olur.

## Davranış
- Son kullanılan cihaz geçerlidir, ayar yoktur. Kola dokununca fare imleci gizlenir; fareye ya da klavyeye dokununca geri gelir.
- Kolla oynarken nişan yönünde, silahın renginde artı durur.
- İpuçları ("E: Aç"), eşyaların üstündeki E işareti ve arenadaki öğretici cihaza göre yazar.
- Silah ekranında geliştirmelere fare olmadan ulaşılamıyordu. Kolla açık bir silahta A sağdaki kâğıda geçirir, B ya da sol geri döner. Kilitli silahta A silahı açar.
- Klavye ve fareyle oynayış değişmez.

## Kapsam dışı
Titreşim, tuş değiştirme ekranı, nişan yardımı (telefonla birlikte), iki kişilik oyun.

## Deneme
Derleme ve konsol kontrol edilir; oyunu kullanıcı kolla dener.

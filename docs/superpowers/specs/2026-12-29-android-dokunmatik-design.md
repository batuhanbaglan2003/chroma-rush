# Android ve dokunmatik kontrol: kısa tasarım

**Amaç:** Oyun telefonda, dokunarak baştan sona oynansın. Dağıtım itch.io'dan APK. Taslak: `docs/mockups/mobil/taslak.png`, düzen **B** (29 Aralık 2026, seçim Claude'a bırakıldı).

## Yaklaşım
- **Seçilen: sanal kol.** `TouchPad` ekrandaki çubukları ve düğmeleri çizer, dokunuşları sanal bir kola yazar. Kol desteği hazır olduğu için oyunun geri kalanı değişmez.
- Dokunmayı her koda ayrı eklemek: kol işinin tekrarı.
- Input System'in hazır ekran çubukları: silah kartı, bekleme halkası, sahneye göre değişen düğme için yine kendi kodumuz gerekir.

## Savaş
- Sol çubuk yürütür. Sağ çubuk nişan alır, itince ateş eder; bırakınca durur. Parmak nereye konursa çubuk oraya biraz kayar.
- Silah kartları sağ çubuğun çevresinde yay gibi; dokununca o silaha geçer. Kartın altında orb sayısı, bitince gri.
- Dash düğmesi yayın altında, halkası dolunca hazır.
- Hafif nişan yardımı: nişana çok yakın düşmana en fazla 8 derece kayar. Yalnız dokunmatikte.

## Ev ve menüler
- Sol çubuk, dash, eşyaya yaklaşınca ne yapılacağını yazan düğme.
- TV başında ok düğmeleri, seçme ve geri düğmesi. Öbür menülerde satıra, karta ve kasete dokunulur; sağ üstteki çarpı kapatır.
- Konuşma ekrana dokununca geçer; "Geç" düğmesi basılı tutulunca sahne geçilir.

## Telefon ayarları
- Yalnız yatay; ekran kapanmaz; 60 kare; çözünürlük en fazla 1080 satır; kumlanma efekti kapalı.
- TV kasalı görünüm telefonda yok: alt paneli başparmakların yerine geliyor.
- Paket adı `com.chromarush.game`, en düşük Android 8, 64 bit.

## Deneme
Derleme, geniş ekranda ekran görüntüleri ve APK alımı kontrol edilir; telefonda kullanıcı dener.

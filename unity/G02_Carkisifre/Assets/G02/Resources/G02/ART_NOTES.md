# R1 — Stüdyo Işıkları varlıkları

6 Kasım 2026. Kullanıcı R1 sanat yönünü Unity demosuna uygulamayı seçti.

- `studio-background.png`: yerleşik imagegen ile üretilmiş, metin/çark/pano içermeyen özgün stüdyo arka planı. Dekordur; puan veya etkileşim görsele gömülü değildir.
- `NotoSans-Regular.ttf` ve `NotoSans-Bold.ttf`: Noto'nun resmî deposundan alınan statik Türkçe destekli fontlar. Lisans `NotoSans-OFL.txt`.
- Panel, harf hücresi, kalp, pointer, yıldız, renkli çark, altın kenar ve küçük ışıklar `StudioGraphics.cs` / `WheelGraphic.cs` içinde gerçek UI geometrisidir. Çark etiketleri ve skorlar model verisinden gelen metinlerdir.

Üretim yöntemi: yerleşik imagegen; CLI/API kullanılmadı. Arka plan üretim promptu proje kökündeki `Tests/results/r1-background-prompt.txt` dosyasında saklanır. Eski görünüm kaynakları `Versions/v01` altında korunur; Assets dışında olduğu için Unity'de çift derlenmez.

Font kaynağı: https://github.com/notofonts/noto-fonts/tree/main/hinted/ttf/NotoSans

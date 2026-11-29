# Metro Drift v0.2 — özgün neon tasarıma dönüş

6 Kasım 2026. Kullanıcı, geliştirme öncesindeki Metro Drift görünümünü açıkça referans seçti. İnce çizgili ilk demo görseli bırakıldı. A seçimi kaydırma kontrolü olarak korunur; görsel yön özgün oyundaki neon 3D tüneldir.

[Demoyu aç](http://127.0.0.1:8085/?v=neon2). Açık sekmeyi yenile. Sunucu kapalıysa:

```powershell
python -m http.server 8085 --bind 127.0.0.1 --directory '.\prototipler\metro-drift-a'
```

## Değişen görünüm

- Özgün `Mobil araştırma/metro-drift-runner/game.js` içindeki tünel kemerleri, neon raylar, ızgara pist, tabelalar, engeller, çipler ve kaykaylı karakterin mevcut prosedürel Three.js çizimleri `neon-scene.js` içine uyarlandı. Özgün kaynak dosyalar değiştirilmedi.
- Cam görünümlü küçük skor/istasyon/çip panelleri, cyan–magenta–sarı özgün renk kimliği ve neon başlık uygulandı. Cyan ana eylem, magenta ikincil görsel vurgu, sarı alçak engel/ray rengidir. Engel ayrımı ayrıca hacim ve işaretle yapılır.
- Açılış ekranında sahne görünür kalır; istasyon kartları ve sonuç paneli aynı neon dili kullanır. Altta seçilmiş kaydırma alanı sürer; oklar düğme değil jest yönü göstergesidir.
- Yeni model/rig/Blender varlığı üretilmedi. Mevcut sahne kodu yeniden kullanıldı. Three.js kütüphanesi özgün prototipin yerel `libs/three.min.js` dosyasından kopyalandı; lisans başlığı korunur, CDN yoktur.
- Mevcut sabit adımlı hareket ve çarpışma mantığı `game.js` içinde kaldı; çizim ayrı sahne adaptörüne taşındı. Engel/çip mesh'leri ilk kurulumda oluşturulur; yeniden koşularda aynı nesneler kullanılır.

## Kontroller ve kapsam

Alt alanda sağ/sol kaydır: şerit değiştir; yukarı kaydır: zıpla. Bilgisayarda yön tuşları veya A/D/W/Boşluk. 180 m istasyon → bir kart → 360 m sonuç. Duraklatma ve sonuç kaydı korunur. Sayfa yenilenince aktif koşu devam etmez; checkpoint yoktur. Müzik/ses bu sürümde yoktur.

## Bu revizyonda yapılan kontroller

Kullanıcı arka plan testini seçti. Headless Chrome/Playwright ve kontrollü tarayıcı saati kullanıldı; gerçek cihaz performans testi değildir.

- Sözdizimi: `game.js` ve `neon-scene.js` geçti.
- WebGL sahnesi gerçekten açıldı; 390×844 oynanış/açılış, istasyon, sonuç ve 320×568 açılış görselleri incelendi. Küçük ekranda yatay taşma yok, alt kontrol alanı ekran içinde.
- Sağ/sol/yukarı fare sürükleme, uzun sürüklemede tek komut, duraklatma ve üç saniyelik hazırlık geçti.
- Koşu → istasyon → Mıknatıs → ikinci etap → 360 m sonuç geçti; bu denemede skor 550, koşu çipi 19. Zamanlaması farklı otomatik girişler ilk demodaki çip sayısıyla birebir karşılaştırma değildir.
- İstasyonda puan/mesafe sabit; kart seçmeden devam pasif; sonuç ödülü tekrar üretilmedi; rekor/cüzdan yenilemede kaldı.
- Kalkan çarpışmayı bir kez engelledi; Çip Çarpanı toplamada çift değer verdi; `blur` olayı duraklattı; kayıp nedeni gösterildi; yeniden başlatma koşuyu sıfırladı; bozuk JSON açılışı engellemedi.
- İzole mantık: çizim katmanı taklit edilerek 30/60/120 Hz denemeleri tekrarlandı. Her üçünde çarpışma 95,4 m ve skor 125. Zıplama örnekleme farkları önceki toleranslar içinde. Bu bir WebGL render veya Unity fizik testi değildir.
- Konsol kontrolünde 0 hata, 0 uyarı görüldü. Son hizalama düzeltmesinden sonra WebGL oynanış görüntüsü tekrar alındı.

Kanıtlar: [oynanış](../../output/playwright/metro-neon-running.png), [açılış](../../output/playwright/metro-neon-menu.png), [istasyon](../../output/playwright/metro-neon-station.png), [sonuç](../../output/playwright/metro-neon-result.png), [küçük ekran](../../output/playwright/metro-neon-compact.png). Tekrar kontrolü: [akış](../../output/playwright/metro-neon-flow.js), [kartlar](../../output/playwright/metro-neon-cards.js), [izole mantık](../../output/playwright/metro-a-fixed-step.cjs).

Gerçek telefon/parmakla swipe, çoklu dokunma, sistem güvenli alanları, tek el erişimi, uzun oturum GPU/bellek/FPS ve tam erişilebilirlik denetimi yapılmadı. Unity veya Android/iOS derlemesi değildir. Unity üretim hedefi sürer. Önceki görsel sürüm `onceki-surum-v01/` içinde saklıdır; test görüntüleri `output/playwright/metro-a-*.png` dosyalarında kalır.

# Metro Drift — A kaydırma demosu

**Güncel sürüm v0.6:** [Takip kamerası, üst rotalar ve yol güçleri](README_V06.md). [Demoyu aç](http://127.0.0.1:8085/?v=run6). Aşağıdaki önceki sürüm kayıtları tarihseldir.

**Önceki sürüm v0.5:** [Kıyafet, ayak hedefleri ve peron ayrıntıları](README_V05.md). [Demoyu aç](http://127.0.0.1:8085/?v=art5).

**Önceki sürüm v0.4:** [İnsansı karakter, üç kaykay hareketi ve testler](README_V04.md). [Demoyu aç](http://127.0.0.1:8085/?v=skate4).

**Önceki sürüm v0.3:** [Panelsiz peron, Blender kaykaycısı ve doğrulama](README_V03.md). [Güncel demo](http://127.0.0.1:8085/?v=platform3). Aşağıdaki sürüm açıklamaları tarihsel kayıttır.

**Önceki sürüm v0.2:** [Özgün neon 3D tasarıma dönüş ve doğrulama](README_V02.md). Kullanıcı orijinal Metro Drift görünümünü seçti; aşağıdaki Canvas 2D açıklamaları ilk v0.1 sürümünün tarihsel kaydıdır. Güncel sürüm yerel Three.js kullanır. [Güncel demo](http://127.0.0.1:8085/?v=neon2).

6 Kasım 2026. Kullanıcının seçtiği A tasarımından üretilen ayrı, oynanabilir tarayıcı prototipi. Unity sürümü değildir. Diğer oyun kaynakları değiştirilmedi. Dış paket, CDN, ses veya 3D model gerektirmez; perspektif sahne Canvas 2D ile çizilir.

## Aç ve oyna

[Yerel demo](http://127.0.0.1:8085/). Sunucu kapalıysa PowerShell:

```powershell
python -m http.server 8085 --bind 127.0.0.1 --directory '.\prototipler\metro-drift-a'
```

Alternatif: bu klasördeki `index.html` dosyasını tarayıcıda aç. Dosya adresi ile HTTP adresinin yerel kayıtları ayrı olabilir; dosya adresinden açılış ayrıca test edilmedi.

- Alt kontrol alanında sağ/sol kaydır: komşu şeride geç. Yukarı kaydır: zıpla. Her parmak teması en fazla bir komut üretir. Şerit geçişi sürerken ikinci şerit komutu alınmaz; aşağı kaydırma eylemsizdir.
- Bilgisayar: alt alanda fareyle sürükle veya ←/→, A/D. Zıplama: ↑, W, Boşluk. Duraklatma: üstte Ⅱ veya Escape.
- Yüksek bloktan şerit değiştirerek kaç; alçak bariyeri zıplayarak da aşabilirsin.
- 180 metrede koşu durur. Kalkan, Mıknatıs veya Çip Çarpanı seçip devam et; 360 metrede rota biter. İkinci etap daha hızlıdır.
- Kalkan bir çarpışmayı engeller, ardından bir saniye korur. Mıknatıs yakındaki komşu şerit çiplerini de çeker. Çip Çarpanı ikinci etapta alınan çipleri ikiye katlar.
- Skor = tam metre + koşu çipi × 10. Rekor ve biten koşunun çipleri yalnız bu demoya ait `metro-drift-a-demo-v1` yerel kaydına yazılır. İstasyonda veya boş şerit değişiminde ek puan üretilmez.
- Odak kaybında durur; Devam'dan sonra üç saniyelik hazırlık vardır. Sayfa kapanır/yenilenirse aktif koşu sürdürülmez; istasyon checkpoint kaydı bu demoda yoktur.

## Gerçekleştirilen kontroller

Kullanıcı arka plan testini seçti. Headless Chrome, Playwright CLI; zaman kontrollü tarayıcı ilerletmesi kullanıldı. Bu süreler gerçek cihaz performans ölçümü değildir.

| Katman | Kontrol ve gözlenen sonuç |
| --- | --- |
| Kaynak | `node --check` geçti; ağ bağımlılığı yok |
| Tarayıcı / girdi | Fareyle sağ/sol/yukarı sürükleme çalıştı; uzun sürükleme tek komut üretti |
| Tarayıcı / tam akış | Koşu → 180 m istasyon → Mıknatıs → ikinci etap → 360 m sonuç tamamlandı; 540 skor ve 18 çip |
| Tarayıcı / istasyon | Kart seçmeden devam pasif; istasyonda yön girdileri skor ve mesafeyi değiştirmedi |
| Tarayıcı / kartlar | Kalkan gerçek çarpışmada bir kez tüketilip koşuyu sürdürdü; çarpanla gerçek çip toplamada çift değer işlendi |
| Tarayıcı / kayıp | Hareketsiz koşuda alçak bariyer çarpışması ve açıklamalı sonuç görüldü; yeniden başlatma çip/yetenek/mesafeyi sıfırladı |
| Tarayıcı / kayıt | Rekor ve cüzdan yenilemede korundu; sonuçta bekleme/girdi ödülü tekrarlamadı; bozuk JSON açılışı engellemedi |
| Tarayıcı / kesinti | Duraklatma ve `blur` olayı koşuyu durdurdu; devam hazırlığı gözlendi. Gerçek mobil uygulama yaşam döngüsü test edilmedi |
| Tarayıcı / yerleşim | 390×844 ekran görüntüleri incelendi; 320×568 menü görüntüsü incelendi, yatay taşma yok ve alt kontrol ekran içinde |
| Tarayıcı / konsol | Son kontrol: 0 hata, 0 uyarı. İlk açılıştaki favicon 404'ü veri simgesi eklenerek giderildi |
| İzole mantık | Gerçek `game.js`, taklit DOM/çizim ortamında 30/60/120 kare adımıyla çalıştırıldı: çarpışma her üçünde 95,4 m ve skor 125; örneklenen zıplama tepeleri 1,3676/1,3689/1,3689; iniş ilk gözlem süreleri 0,7667/0,7500/0,7500 sn |

Sabit simülasyon 120 Hz; şerit hareketi zaman tabanlıdır. Çarpışma, gerçek konumun önceki/yeni noktaları arasındaki segmentin genişletilmiş engel kutusuyla kesişiminden çözülür; hedef şerit eşitliği kullanılmaz. Kare hızındaki iniş gözlem farkı örnekleme aralığı içindedir; ölçülmüş telefon FPS'i değildir.

Kanıtlar: [oynanış](../../output/playwright/metro-a-running.png), [istasyon](../../output/playwright/metro-a-station.png), [sonuç](../../output/playwright/metro-a-result.png), [küçük ekran](../../output/playwright/metro-a-compact.png). Tekrar çalıştırılabilir kontroller: [tam akış](../../output/playwright/metro-a-flow.js), [kart/kayıp](../../output/playwright/metro-a-cards.js), [izole mantık](../../output/playwright/metro-a-fixed-step.cjs).

## Sınırlar ve sonraki aşama

- Bu demo tek sabit rotayı kullanır; bütün hız/desen kombinasyonları için otomatik kaçınılabilirlik kanıtı yok. Dinamik içerik üretimi ve nesne havuzu Unity işi olarak kalır.
- Gerçek telefon, parmakla swipe, çoklu dokunma, sistem kenar jestleri, fiziksel tek el erişimi, pil/bellek ve uzun oturum doğrulanmadı. Mantık testi ve masaüstü tarayıcı bu sonuçların yerine geçmez.
- Unity Editor/Android/iOS derlemesi, mağaza entegrasyonu ve YouTube Playables testi yapılmadı. Oyun üretimi Unity hedefiyle devam eder.
- İstasyon checkpoint'i, müzik/ses, mağaza/lig ve kişiselleştirme bu teslimde yok. Kayıt kullanılamazsa sonuç yalnız oturumda tutulur; depolamanın kapalı olması ayrıca zorlanmadı.
- Yeni 3D varlık üretilmedi; Blender kullanılmadı ve kurulu sayılmadı. Kurallar dosyası değiştirilmedi.

Tasarım: [seçilen A ve kurallar](../../planlama/taslaklar/G05_METRO_DRIFT_BASLANGIC.md). Geçici taslak renkleri Carbon rollerinden devam eder; okunurluk için ikincil metin ve kontrol çerçeveleri açıldı. Tam WCAG/APCA denetimi yapılmadı.

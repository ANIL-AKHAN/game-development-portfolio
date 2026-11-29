# Metro Drift v0.5 — kıyafet, ayak hedefleri ve peron ayrıntıları

6 Kasım 2026. Kullanıcı, kıyafetlerin, animasyonların ve peronun onaylı panelsiz konsepte yaklaştırılmasını istedi. Bu sürüm, aynı görsel yönün geliştirilmiş gerçek zamanlı uygulamasıdır; konseptin bütün ayrıntılarının tamamlandığı anlamına gelmez.

[Demoyu aç](http://127.0.0.1:8085/?v=art5). Açık sekmeyi yenile. Sunucu kapalıysa:

```powershell
python -m http.server 8085 --bind 127.0.0.1 --directory '.\prototipler\metro-drift-a'
```

## Karakter ve kıyafet

- Ceket, pantolon ve şapkaya beş kumaş dokusu üretildi; UV koordinatları ve GLB içinde gömülü görüntüler eklendi. Kumaşlar mat yüzeylidir; fiziksel kumaş simülasyonu değildir.
- Cekette çapraz mor arka panel, kumaş kıvrımı biçimleri, yan dikişler, fermuar, cep fermuarları, bel ribanası ve çekme şeritleri var.
- Kargo pantolona kapaklı yan cepler, bağlantı düğmeleri ve bilek manşetleri; ayakkabılara yan paneller ve bağcıklar eklendi.
- Ten rengi daha doğal ve mat hale getirildi; yüzün yanak hacmi azaltıldı. Özgün krem/teal/mor kıyafet yönü korunur.
- Blender 4.5.15 LTS ile model ve FBX/GLB yeniden üretildi. Güncel rig **13 kemik** içerir; iki yeni ayak kemiği ayakkabıları bacak bükülmesinden bağımsız yönlendirebilir.

Model: [Blender](assets/metro_skater.blend), [GLB](assets/metro_skater.glb), [FBX](assets/metro_skater.fbx), [kaynak betik](tools/build_skater.py), [yerel dokular](assets/textures/), [üretim özeti](assets/model_report.json), [dosya doğrulaması](assets/asset_validation.json).

## Animasyon

- Kickflip, 360 Shove-it ve Heelflip döngüsü sürer. Kalkışta tahtaya kısa bir burun kaldırma; uçuşta ayak toplama; inişte pelvis/diz karşılığı eklendi.
- Bacaklar iki parçalı ters kinematikle (IK) çözümlenir: ayak hedefi sabitken kalça/diz bükülebilir. Uçuşta ayaklar dönüşe yer açmak için yukarı toplanır; inişte tahta üzerindeki hedefe döner. Ayakkabı yönelimi ayrıca korunur.
- Pozlar fizik zamanından hesaplanır; trick yeni skor veya zıplama avantajı sağlamaz. Motor, süre, kart ve çarpışma kuralları değişmedi.
- Hareketler prosedürel JavaScript sunumudur. Blender/FBX içinde bitmiş sürüş–ollie–iniş animasyon klipleri oluşturulduğu iddia edilmez.

Kod: [skate-pose.js](skate-pose.js), [sahne ve IK](platform-scene.js).

## Peron

- Düz tavanın yerine dokulu eliptik tonoz, hacimli beton kemerler ve çerçeveli aydınlatma armatürleri geldi.
- Seramik duvar ve peron döşemesinde ayrı derz, panel tonu ve küçük yüzey dokuları var; peron kenarında kabartmalı hissedilebilir yüzey noktaları bulunur.
- Tren gövdesi ve pencereler yuvarlatıldı; camlarda sıcak iç aydınlatma görünümü ve yansıma ayrıntıları var.
- Banklar biçimli koltuk kabuklarına dönüştü. Merdivene basamak burunları, korkuluk ve dikmeler; duvara hat şeması ve servis kapısı eklendi.
- İstasyon tabelası çerçevelendi; tren simgesi ve M5 rozeti eklendi. Yakın tabelanın görünürlüğü hâlâ yolu açık tutacak şekilde sınırlıdır. Hat şeması ve istasyon düzeni kurgu oyun öğeleridir.
- Mekânın yatay oranı daraltıldı; karakterin şerit hareketi, engeller ve çevre aynı yatay katsayıyla eşleştirildi. Kamera kaykaycıya yaklaştırıldı. Jestler doğrudan oyun alanındadır; alt panel ve yön yazıları yoktur.
- Malzemelere yumuşak ortam yansıması verildi; aşırı parlak yansımalar azaltıldı. Bu, gerçek zamanlı aynasal tren yansıması veya ışın izleme değildir.

Geometri modül bazında birleştirilir ve yeniden kullanılır. Merdiven, bank ve tren dekor kapsamındadır; yeni oynanabilir yüzey veya etkileşim eklenmedi. Sağ taraftaki merdiven, oynanan şeritlerin dışına taşındı.

## Bu turdaki kontroller

Kullanıcı **arka plan testini** seçti.

| Katman | Gözlenen sonuç |
| --- | --- |
| Blender | Yeniden model/doku üretimi, UV ve BLEND/GLB/FBX dışa aktarımı çıkış kodu 0 |
| Dosya | GLB 2.0; tek skin, 13 kemik, 5 gömülü görüntü; FBX/BLEND başlıkları geçerli. Model GLB'sinde 34.116 üçgen; bu bütün sahnenin yükü veya cihaz başarısı değildir |
| Kaynak | Yeni sahne, oyun ve poz JS sözdizimi geçti |
| İzole fizik | 30/60/120 Hz aynı 95,4 m çarpışma ve 125 skor; zıplama süresi/yüksekliği tolerans içinde |
| İzole poz | Üç hızda üç trick dönüşü tamamlandı; inişte açı ve ofsetler sıfırlandı |
| Gerçek zamanlı tarayıcı | Üç trick, ayrı tahta pivotu, duraklatmada sabit poz ve inişte toparlanma geçti |
| Ayak hedefi | Her iki ayakta uçuş/iniş hedef hatası 0,005 sahne birimi eşiğinin altında; örnek uçuş okumaları yaklaşık 0,00000004–0,00000021 birim. Bu, her mesh yüzeyinin bütün karelerde kesişmediğinin kanıtı değildir |
| Tam akış | Son oran/malzeme revizyonundan sonra koşu → 180 m istasyon → Mıknatıs → ikinci etap → 360 m sonuç geçti; bu koşuda skor 570, kazanılan çip 21 |
| UI/kayıt | Görünür kaydırma paneli yok; yön bildirim alanı yok; istasyonda puan/mesafe sabit; karttan önce Devam pasif; sonuç ödülü tekrarlanmadı, rekor/cüzdan yenilemede kaldı |
| Ekran | 390×844 oynanış/model görselleri incelendi; son akışta 320×568 taşma/jest alanı kontrolü geçti |

İlk ortam yansıması ayarı Three r128'de örnek sınırı uyarısı verdi; bulanıklık 0,08'den 0,03'e düşürüldü. Son iki tarayıcı oturumunun konsol kontrolünde 0 hata / 0 uyarı görüldü. İzole testler DOM/çizim taklitli Node; gerçek zamanlı test ve kontrollü saatli tam akış headless Chrome/Playwright ile yapıldı. Kare hızı denemesi telefon FPS ölçümü değildir. İlk ve son akıştaki farklı çip toplamları otomatik girdi zamanlamasından etkilenebilir; ekonomi karşılaştırması değildir.

Kanıt: [son oynanış](../../output/playwright/metro-art5-running.png), [önden model](../../output/playwright/metro-art5-character-front.png), [havada poz](../../output/playwright/metro-art5-kickflip.png), [sonuç](../../output/playwright/metro-art5-flow-result.png), [küçük ekran](../../output/playwright/metro-art5-flow-compact.png).

Kaynak testler: [trick ve ayak hedefleri](../../output/playwright/metro-art5-real.js), [tam akış](../../output/playwright/metro-art5-flow.js), [30/60/120 Hz poz](../../output/playwright/metro-skate-pose.cjs), [fizik](../../output/playwright/metro-a-fixed-step.cjs). Karakterin ön görünüşü test kamerasıyla, oynanış inceleme karesi duraklatma menüsü testte gizlenerek alındı. Ürün kamerası arkadadır; duraklatma menüsü normalde görünür.

## Açık kalite işleri

Kumaş kıvrımlarının heykelleme/normal haritası kalitesi, saç/yüz biçimleri, kişiliği daha güçlü animasyon klipleri ve ayakla tahta yakalama ayrıntıları açık. İstasyonun ışık/malzeme dengesi ve dekor çeşitliliği hâlâ konsept kadar ayrıntılı değildir. Sonraki işler [üretim planında](../../planlama/G05_GORSEL_VE_ANIMASYON_URETIM_PLANI.md).

Unity/Animator importu, Android/iOS derlemesi, gerçek telefon/dokunma, FPS/bellek/pil ve uzun oturum testi yapılmadı. Ses ve checkpoint hâlâ yok. Önceki v0.4 kaynak/varlıklar `onceki-surum-v04.zip` içinde korundu. Kullanıcının çalışma kuralları ve özgün oyun kaynakları değiştirilmedi.

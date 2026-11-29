# Vektörel oda ve hareket motoru — v0.2

6 Kasım 2026. Kullanıcının eşya hareketlerini yeniden yapma isteği uygulandı. Mevcut ana oyun kaynakları değiştirilmedi. Bu teslim tarayıcı prototipidir; Unity aktarımı değildir.

## Değişiklik

- Oda tek kaynaklı SVG olarak yeniden çizildi. Turkuaz/mercan/ahşap B paleti ve genel yerleşim korundu; çizim önceki üretken görselden daha sade ve vektöreldir.
- 31 etkileşimli eşya/raf grubu var. Aynı eşyanın arkasında bitmap kopyası kalmaz. Oynatılan şey resim değişimi değil SVG parçasının dönüşümüdür.
- Küre, kıtaların görünür yarımküreye izdüşümüyle döner; dokunuş hız ekler, sürtünme zamanla durdurur.
- Perde iki kanat, dolap iki menteşeli kapak, çekmece kayar gövde, sandık hareketli kapak içerir. Kapak etkileri 2D dönüşümdür; fiziksel 3D simülasyon değildir.
- Fincan, sandalye, kitap grupları, mürekkep, kalemler, bitki/çiçekler, çerçeveler, büst ve kâğıtlara küçük hareketler tanımlandı. Saat sarkacı sürekli hareket eder; ibreler yerel saatle güncellenir.
- Hareket yarıda kesilip ters yöne gidebilir. Dokunma alanı eşyanın kendi geometrisinden türetilir ve kamera ölçeğiyle ayarlanır.
- Önceki dosyalar `onceki-surum/` altında korunur. Güncel sahne `assets/oda.png` dosyasını yüklemez; görsel tarihsel referans olarak durur.

## Motor ve kurulum

`scene.js`: vektör oda ve parça ağacı. `motion.js`: GSAP tabanlı kesilebilir hareketler, küre hız hesabı ve sarkaç. `game.js`: kamera, dokunma, kayıt ve delil akışı.

GSAP 3.15.1 yerel `vendor/gsap.min.js` dosyasından yüklenir; ağdan çalışma zamanı bağımlılığı çekilmez. [Lisans bilgisi](vendor/NOTICE.md).

Resmi GreenSock deposundan `gsap-core` ve `gsap-timeline` skill'leri kuruldu; sabit revizyon `aed9cfd3277740755f6bfc1155c7aa645403b760`. Skill konumları `<yerel-dosya-yolu>`. Sonraki turda keşfedilebilir. Kaynak: https://github.com/greensock/gsap-skills.

Bu işlem için yeni MCP gerekmedi. Mevcut tarayıcı/dosya araçları kullanıldı; Unity MCP bu web animasyonunu çalıştırmaz.

## Bu sürümde yapılan test

Kullanıcının tercihiyle önce görünür, son isteğiyle kalan kontroller arka planda yapıldı. Tarayıcı bitişte gizli bırakıldı.

- Küreye tekrarlı dokunmada kıta SVG yolları değişti.
- Fincan, sandalye, kalemlik, mürekkep, duvar/raf çerçevesi, oval portre, sarmaşık, çiçek/vazo, raf/masa/pencere kitapları ve kâğıtta hareket sırasında değişen SVG dönüşümleri gözlendi.
- Perde aç/kapat ve hızlı yön değiştirme denendi; ara ölçek değeri gözlendi. İlk denemede boş orta alan dokunmayı kaçırdı; geometriden türetilen dokunma alanıyla düzeltildi ve tekrar denendi.
- Dolap kapakları, çekmece, sandık ve sarkaçta parça dönüşümleri gözlendi. Açık kapaklar ve çekmece tekrar kapatılabildi.
- Lamba açılışında ışık opaklığı değişti; lambadan başlayan sürükleme kamerayı kaydırdı, ışık açık kaldı.
- Yakınlaşmış sahnede ayak izi açıldı. Üç delil de kaydedildi ve yenileme sonrası 3/3 korundu.
- 1280×720, 390×844 ve 320×568 tarayıcı boyutları denendi. Küçük ekranda mürekkep dokunma alanı yaklaşık 48×48 CSS px ölçüldü.
- Güncel sahnede raster `<img>/<image>` sayısı 0, etkileşim grubu sayısı 31 görüldü. JavaScript sözdizimi kontrolleri geçti; tarayıcı hata/uyarı kontrolü boştu.

Kayıtlı kanıt: `kanitlar/vektor-hareket-v02.png`. Kullanıcının son isteği nedeniyle yeni ekran görüntüsü sohbet içinde gösterilmedi.

## Henüz doğrulanmayanlar

Gerçek telefon, iki parmak pinch, azaltılmış hareket tercihi ve sekme gizlenme davranışı kodlandı ancak bu turda ayrıca cihaz/sistem testi yapılmadı. Fiziksel tek el ergonomisi, FPS/batarya ve ekran okuyucu doğrulanmadı. Bütün raf kitapları tek tek değil altı raf grubu halinde hareket eder. İnce işçilik ve hareket miktarları kullanıcı geri bildirimiyle ayarlanabilir.

## Açma

http://127.0.0.1:8084/ — yerel sunucu açıkken çalışır. Gerekirse:

```powershell
python -m http.server 8084 --bind 127.0.0.1 --directory '.\prototipler\lexicon-noir-oda'
```

Blender henüz kurulmadı. Kullanıcının sonraki talebiyle 3D modelleme/varlık üretimine geçiş için [kalıcı kurulum hatırlatması](../../planlama/BLENDER_KURULUM_HATIRLATMASI.md) eklendi.

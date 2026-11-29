# Modül 02 — Oda eşyaları

6 Kasım 2026. Kullanıcı diğer eşyalara devam edilmesini ve testlerin arka planda yürütülmesini onayladı.

| Eşya | Davranış |
| --- | --- |
| Küre | Kaide sabit; yüzey döner. Tekrar dokunmak hızlandırır, sürtünmeyle durur. |
| Saat | Cihazın yerel saatine göre ibreler; sürekli sarkaç ve dokunma tepkisi. |
| Perde | Aynı kumaş çizimi biçimlenerek açılır/kapanır; bağlar kapanırken gizlenir. |
| Dolap | Kapakların kendi çizimleri menteşeden döner; boş iç hacim görünür. |
| Çekmece | Kendi ön yüzü ileri/aşağı çıkar, tekrar dokunuşla kapanır. |

## Yöntem

`room-interactions.js` eşya durumlarını ve hareketleri yönetir; kamera/girdi `proof.js` içinde kalır. Ayrıntılı SVG çizimleri yüklemede bir kez saydam Canvas'a önbelleklenir. Saatin hareketli parçaları küçük SVG katmanlarıdır. Kapaklar Web Animations, kumaş biçimlenmesi GSAP kullanır. Hareket sırasında alternatif resim gösterilmez.

Temiz oda, perde ve ibresiz saat imagegen ile aynı sanat referansından üretildi; birebir piksel kesimleri değildir. Küre, kapak, çekmece ve bağlar oda çiziminin vektör yollarından ayrıldı. Kaynaklar/manifestler `assets/`, yeniden üretim betikleri `tools/` içindedir. Raster kaynaklar betiklerle değiştirilmedi.

Kürenin görünmeyen arka yüzü ön çizimden türetilmiş dekoratif dokudur; coğrafi doğruluk veya gerçek 3B model iddiası yoktur.

## Gerçekleştirilen testler

Tarayıcı arka planda kullanıldı. Mobil görünüm 390×844 boyutunda kontrol edildi; geçici boyutlandırma sonunda kaldırıldı.

| Kontrol | Gözlem |
| --- | --- |
| Yükleme | Yedi eşya hedefi ve alt menü hazırlandı. |
| Küreye iki dokunuş | Açı arttı, ardından `spinning=false` ile durdu. |
| Saat | Saat verisi güncellendi; ibreler, sarkaç ve temiz çerçeve görüldü. |
| Perdeye hızlı tekrar dokunma | Açık duruma döndü, geçiş değeri 0 oldu. Kapalı durumda 1 oldu; orta birleşim düzeltildi. |
| Dolap/çekmece | Açık ve kapalı durumları ile çizimleri kontrol edildi. |
| Mobil menü | Saat, perde, dolap ve çekmece erişimi/kamera odağı kontrol edildi. |
| Durum metni | Opaklık 0'a indi; saat yüzünün üstünde kalmadı. |
| Lamba/sandalye | Işık ve 320 ms sandalye hareketi korundu; sandalye `idle` durumuna döndü. |
| Yakınlaştırma/sıfırlama | 1,2× ve 1× görüldü. |
| Kaynak kontrolü | İki JS modülü Node sözdizimi kontrolünden geçti. |
| Tarayıcı kayıtları | Hata/uyarı listesi boştu. |

Kanıtlar: [son oda](kanitlar/modul-02-son.png), [açık dolap](kanitlar/modul-02-acik-dolap.png), [kapalı perde](kanitlar/modul-02-perde-kapali.png), [mobil](kanitlar/modul-02-mobil.png).

## Kalan modüller ve sınırlar

1. Kalan dekorları listeleme ve uygun küçük hareketler.
2. Delil hedefleri, inceleme ve envanter bağlantısı.
3. Unity karşılıkları, varlık optimizasyonu ve gerçek cihaz doğrulaması.

Bu turda Unity, gerçek telefon, pinch, azaltılmış hareket veya FPS/bellek testi yapılmadı. Azaltılmış hareket/sekme gizleme davranışları kodda bulunur; ayrıca doğrulanmadı. SVG kaynakları ayrıntılı ve büyüktür; mobil üretim öncesi sadeleştirme ve paket/bellek ölçümü gerekir. Sonraki büyük kapsam/tasarım değişiklikleri kullanıcıya sunulur.

# Modül 03 — Küçük dekor hareketleri

6 Kasım 2026. Kullanıcı kitap, fincan, kalemlik ve bitki hareketlerini; arka planda test edilip sonucun gösterilmesini istedi.

## Yapılacaklar ve uygulama

| Hedef | Uygulanan hareket |
| --- | --- |
| Masa ve pencere kitapları | İki ayrı kitap grubu, 3 px kayma ve hafif eğilme; 390 ms içinde başlangıca dönüş. |
| Fincan | Taban çevresinde küçük sağ/sol sallanma; altlık sabit, 510 ms. |
| Kalemlik | Kalemler salınır; kap sabit, 580 ms. |
| Sarmaşık | Üstten bağlı yaprak grubu kısa salınır. |
| Pencere çiçeği ve öndeki bitki | Yapraklar salınır, saksılar sabit; 710 ms. |

Toplam yedi yeni dokunma hedefi. Kitaplıklardaki bütün kitaplar tek tek animasyonlu değildir. Sağ dolaptaki dekoratif vazo bu modülün dışında kalır.

## Teknik sınır

Mevcut boyalı çizimin vektör yolları `tools/extract_decor.py` ile ayrıldı. Renk/elle tanımlanan silüetler SVG klip geometrisidir; kaynak raster dosyalar değiştirilmedi. Yapraklar tek bir çizim grubu olarak salınır; her yaprak için fizik simülasyonu yoktur. Kaynaklar `assets/decor-parts.json` içinde kayıtlıdır.

`decor-interactions.js` çizimleri yüklemede Canvas'a önbellekler; GSAP aynı yüzeylerin dönüş/konumunu değiştirir. Yeni eşya resmi bindirilmez. Tekrar dokunmada önceki hareket kesilir, mevcut konumdan yeni hareket başlar; sonunda nötr konuma döner. Azaltılmış hareket seçeneğinde animasyon atlanır.

Yeni `oda-ucuncu-modul.png`, imagegen ile yalnızca ayrılan parçaların altı tamamlanarak üretildi. Önceki zemin ve Modül 02 dosya yedeği korunur. Perde, pencere eşyalarının önünde çizilir. Lamba, sandalye ve perde dokunma bölgeleri görünmeyen alanlardan komşu eşyaları engellemeyecek şekilde daraltıldı.

## Test kaydı

- Tarayıcıda yedi hedefin tetiklenmesi ve `idle` durumuna dönüşü gözlendi; dönüş/konum matrisleri nötr oldu.
- Fincan, kalemler ve pencere çiçeğinde hızlı çift dokunuş sayacı 2 oldu; hareketler takılmadan sonlandı.
- İlk testte kitap/fincanı engelleyen geniş lamba/sandalye dokunma bölgeleri bulundu ve düzeltildi; doğrudan tekrar testi geçti.
- Kapalı perdenin pencere bitkisi ve kitaplarını örtmesi görsel olarak kontrol edildi.
- Lamba ve sandalye alt eylemleri yeniden çalıştırıldı.
- Üç JS modülü Node sözdizimi kontrolünden geçti.
- Mobil 390×844 görünümde kaydırılabilir menüden pencere çiçeğine erişildi. Doğrudan ikinci dokunuşta sayaç 2 oldu, perde açık kaldı. Geçici boyutlandırma kaldırıldı.
- Son sürümde masa/pencere kitapları birer, fincan/kalemler ikişer dokunuş aldı ve `idle` durumuna döndü. Sarmaşık ve ön bitki menüden yeniden tetiklendi.

Kanıt: [Son oda](kanitlar/modul-03-son.png), [mobil pencere](kanitlar/modul-03-mobil.png). Tarayıcı hata/uyarı kontrolü son kayıtta boş bulundu.

Gerçek cihaz, Unity, pinch ve FPS/bellek ölçümü yapılmadı. Kaynak vektörler ayrıntılıdır; mobil üretim öncesi sadeleştirme gerekir.

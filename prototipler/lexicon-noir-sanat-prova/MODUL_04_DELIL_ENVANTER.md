# Modül 04 — Delil arama ve envanter

6 Kasım 2026. Kullanıcı önce sarmaşık/kitaplık ayrımının düzeltilmesini ve tablolara hareket eklenmesini, ardından delil ve envanter modülünü istedi. Testler arka planda yapıldı.

## Ön düzeltmeler

- Eski sarmaşık renk maskesi kitaplık parçalarını da taşıyordu. Nihai çözüm `ivy-clean-kaynak.png` saydam kaynağının vektörleştirilmesidir; çalışma sırasında `ivy-clean.svg` önbelleklenir. Eski `ivy.svg` tarihsel kaynak olarak kalır, kullanılmaz.
- İki duvar tablosu arka plandan ayrıldı. Aynı boyalı çizimleri asılma noktalarından yaklaşık 660 ms hafif salınır ve sıfıra döner.
- Güncel zemin `assets/oda-delil-modulu.png`. Toplanabilir kâğıt/kumaş ve tablolar zemine gömülü değildir. Ayak izi aynı oda çiziminden ayrı sabit katman olarak korunur.

## Yapılan işler

| Modül | Sonuç |
| --- | --- |
| Arama | Üç delil odada görünür; önceden parlayan işaret veya otomatik yönlendirme yok. Eşya menüsünde delil konumları listelenmez. |
| İnceleme | Dokununca ayrıntı açılır. Kapatmak delili toplamaz. Sürüklemek kamera hareketidir. |
| Toplama | Not ve kumaş alınır, sahneden kaldırılır. Ayak izi zeminde kalır; inceleme kaydı eklenir. |
| Envanter | Alt düğmeden açılır; bulunan delilin ayrıntısı yeniden incelenebilir. Tekrar toplama engellenir. |
| Kayıt | Yalnızca bu demoya ait sürümlü delil kimlikleri localStorage'a yazılır. Yenilemede devam edilir. |
| Yeniden başlatma | Envanterde iki adımlı işlem yalnızca bu oda demosunun delil ilerlemesini sıfırlar. |

Delil açıklamaları bu resimde görünen not, kırmızı kenarlı açık kumaş ve ayakkabı izine göre hazırlanmış **örnek gözlemlerdir**. Asıl oyundaki dinamik vaka/suçlu/alibi motoruna bağlanmadı; mevcut senaryoların kesin delili veya suçlu kanıtı olarak sunulmaz. Tam vaka çözümü, gizli bölme bulmacaları, delil birleştirme ve Unity aktarımı sonraki modüllerdir.

## Dosyalar

- `evidence-interactions.js`: oda hedefleri, inceleme ve envanter paneli.
- `evidence-state.js`: tekil toplama, sürümlü kayıt okuma ve sıfırlama.
- `decor-interactions.js`: sarmaşık ve tablo hareketleri.
- `tools/extract_decor.py`: tablo/delil katmanlarını mevcut oda vektörlerinden çıkarma.
- `tools/vectorize.py ivy-clean`: saydam sarmaşığı yeniden vektörleştirme.
- `yedek-modul-03/`: önceki aşamanın HTML/JS/CSS yedeği.

## Test sonuçları

| Tür | Kontrol ve gözlem |
| --- | --- |
| Tarayıcı | Boş envanter 0/3; inceleyip iptal etmek sayacı değiştirmedi. |
| Tarayıcı | Not toplandı: 1/3, sahne hedefi gizlendi. Yenilemede 1/3 ve gizli durumu korundu. |
| Tarayıcı | Kumaş alındı; ayak izi kaydedildi: 3/3. İze yeniden dokununca tekrar alma düğmesi çıkmadı; iz görünür kaldı. |
| Tarayıcı | Envanterden not/iz ayrıntısı ve listeye geri dönüş çalıştı. |
| Mobil görünüm | 390×844 içinde envanter/ayrıntı paneli okundu ve düğmeler kullanıldı. Geçici boyutlandırma kaldırıldı. |
| Tarayıcı | Yeniden başlatmada onaydan önce 3/3, onaydan sonra 0/3. Not/kumaş sahneye döndü. |
| Tarayıcı | Notun üzerinden sürükleme kamerayı kaydırdı; panel kapalı ve sayaç 0/3 kaldı. |
| Tarayıcı | Doğrudan sarmaşık dokunuşunda yalnız sarmaşık çalıştı; zemin dönüşümü `none`, dünya/kamera konumu sabit kaldı. Saydam kaynakta kitaplık parçası yok. |
| Tarayıcı | Tablolara hızlı çift dokunuldu; sayaçlar arttı, her ikisi `idle` durumuna döndü. |
| İzole mantık | Tekil toplama, tekrar/uydurma kimlik reddi, kayıt geri yükleme, bozuk/uyumsuz kayıt, yinelenen kimlik ve sıfırlama testleri geçti. |
| Kaynak | Değişen JS modülleri sözdizimi kontrolünden geçti. |

Komut: `node tools/test-evidence-state.mjs` (prototip klasöründen).

Kanıtlar: [dolu envanter](kanitlar/modul-04-envanter.png), [mobil ayrıntı](kanitlar/modul-04-mobil.png), [aramaya hazır oda](kanitlar/modul-04-son.png).

Kalıcı depolama reddi için oturum içi çalışma kodda bulunur; depolama reddi bu turda ayrıca simüle edilmedi. Gerçek cihaz, Unity, pinch, FPS/bellek ve vaka motoru testi yapılmadı. Ayrıntılı vektörlerin paket/bellek optimizasyonu hâlâ gerekir.

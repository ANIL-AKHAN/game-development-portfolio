# Lamba ışığı ve sandalye tepkisi

6 Kasım 2026. Kullanıcının bildirimi: ışık gövdeden geliyor; sandalye ağır/takılarak hareket ediyor.

## Değişen davranış

- Gövde çevresindeki geniş ışık elipsi kaldırıldı. Kaynak abajurun altına taşındı: alt kenarda ince ışık, aşağı yönlü huzme ve masa yüzeyinde ayrı aydınlık alan var. Gövde bu efektin merkezi değil.
- Sandalye ortak SVG sahnesinden ayrı HTML katmanına alındı. Kaynak SVG yükleme sırasında bir kez yüksek çözünürlüklü, saydam Canvas yüzeyine çiziliyor; binlerce vektör yol hareket sırasında yeniden işlenmiyor. SVG dosyası kaynak varlık olarak korunuyor.
- Hareket, JavaScript ile her karede SVG dönüşümü yazmak yerine tarayıcının yerel Web Animations sistemiyle yalnızca `transform` üzerinden çalışıyor. Süre 800 ms'den 320 ms'ye indirildi; tekrarlı dokunma önceki hareketi iptal edip yenisini başlatıyor.
- Kamera için de üç boyutlu CSS taşıma ve katman önceliği kullanıldı. Hareket sırasında alternatif eşya resmi yüklenmiyor; aynı önbellekli çizim kullanılıyor.

## Kontrol ve sınır

Kullanıcı testin arka planda yapılmasını seçti. Aç/kapat, zincir, sandalyeye dokunma, hareketin bitip boşta durumuna dönmesi ve tarayıcı hata listesi kontrol edildi. Sandalye altında canlı SVG yolu sayısı 0, önbellek yüzeyi mevcut ve bitiş durumu `idle` görüldü. Hata/uyarı listesi boştu; sözdizimi kontrolü geçti.

İlk ayrı-katman denemesinde uzun kare aralıkları devam ettiği için o yaklaşım tek başına bırakılmadı. Gizli tarayıcıdaki kare örnekleri dalgalıydı; bunlardan 60 FPS veya cihaz performansı sonucu çıkarılmadı. Son uygulamanın gerçek telefon/ön plandaki algısal akıcılığı ayrıca değerlendirilmelidir.

Kanıt: [genel görünüm](kanitlar/isik-hareket-duzeltmesi.png), [lamba ışığı yakın görünüm](kanitlar/lamba-isik-duzeltmesi-yakin.png).

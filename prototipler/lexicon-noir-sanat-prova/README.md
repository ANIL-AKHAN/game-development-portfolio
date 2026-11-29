# Lexicon Noir — onaylı sanat yönü / oda etkileşim provası

## Güncel durum — Modül 04

Sarmaşık kitaplıktan tamamen ayrıldı; iki tabloya küçük salınım eklendi. Not, kumaş ve ayak izi oyuncu tarafından aranıp incelenir; toplanan deliller alt **Envanter** düğmesinden tekrar açılır. Yenilemede kayıt korunur. [Modül 04 ve testler](MODUL_04_DELIL_ENVANTER.md) · [Envanter görünümü](kanitlar/modul-04-envanter.png).

Güncel zemin `assets/oda-delil-modulu.png`, yeni modüller `evidence-interactions.js` ve `evidence-state.js` içindedir. Aşağıdaki başlıklar önceki aşamaların tarihsel kayıtlarıdır.

## Güncel durum — Modül 03

Masa/pencere kitapları, fincan, kalemler ve üç bitkiye küçük dokunma hareketleri eklendi. Kaplar ve saksılar sabit kalır. [Modül 03 kaydı](MODUL_03_DEKOR_HAREKETLERI.md) · [Son görünüm](kanitlar/modul-03-son.png).

Yeni hareket kodu `decor-interactions.js`, güncel zemin `assets/oda-ucuncu-modul.png` içindedir. Aşağıdaki Modül 02 ve iki eşya kayıtları önceki aşamaları anlatır.

## Güncel durum — Modül 02

Küre, çalışan saat/sarkaç, açılıp kapanan perde, dolap kapakları ve çekmece eklendi. Lamba ve sandalye korunur. **Diğer eşyalar** menüsü kamerayı seçilen eşyaya götürür. Durum metni 2,3 saniye sonra gizlenir.

[Modül 02 ve test sonuçları](MODUL_02_ESYA_ETKILESIMLERI.md) · [Son oda](kanitlar/modul-02-son.png) · [Mobil](kanitlar/modul-02-mobil.png)

Kaynaklar SVG'dir; ayrıntılı eşya çizimleri yüklemede bir kez Canvas'a önbelleklenir. Aynı çizim hareket eder/biçimlenir. Arka plan bitmaptir. Güncel zemin `assets/oda-ikinci-modul.png`, yeni etkileşim kodu `room-interactions.js` içindedir. Tam vaka, kalan dekorlar, Unity aktarımı ve gerçek cihaz doğrulaması sonraki modüllerdir.

## Önceki aşamanın kaydı — iki eşya provası

6 Kasım 2026. Kullanıcı v04 oda taslağını onayladı. Bu ayrı prova, aynı boyalı çizim diliyle lamba ve sandalyenin hareketli uygulanmasını gösterir. Diğer eşyalar bu provada sabittir. Önceki tam SVG oda prototipi değiştirilmedi.

**Aç:** http://127.0.0.1:8097/

```powershell
python -m http.server 8097 --bind 127.0.0.1 --directory '.\prototipler\lexicon-noir-sanat-prova'
```

## Görsel yöntem

- Onaylı oda, imagegen ile yalnızca lamba ve sandalye çıkarılarak temiz zemin haline getirildi. Açığa çıkan masa/halı doğal şekilde tamamlandı.
- İki eşyanın saydam kaynak çizimleri aynı onaylı görsel referans alınarak imagegen ile üretildi. Bunlar referanstaki eşyanın birebir piksel kesimi değildir; aynı sanat yönünde üretilmiş ayrı varlıklardır.
- Kaynaklar VTracer 0.6.15 ile renkli SVG yollara dönüştürüldü; elle birkaç geometrik şekille yeniden çizilmedi. Saydamlık sınırları vektör klip geometrisi olarak korundu. `lamba.svg`: 4.995 yol; `sandalye.svg`: 7.747 yol (silüet dahil).
- Arka plan bitmap, iki eşyanın kaynak varlıkları renkli SVG yollardır. Güncel performans düzeltmesinde sandalye SVG'si yüklemede bir kez saydam Canvas önbelleğine çizilir; hareket sırasında bu yüzey taşınır. Kaynak SVG değişmeden korunur. [Işık/hareket düzeltmesi](DUZELTME_ISIK_VE_AKICILIK.md).
- Lambanın zinciri ayrı SVG klibiyle hareket eder. Işık ayrı bir efekt katmanıdır. Sandalye kendi çizimiyle ayak temas noktası çevresinde hafif esner; arkasında sabit sandalye resmi bulunmaz.

Üretim kaynakları `assets/*-kaynak.png`; yeniden üretim betiği `tools/vectorize.py`; parametreler ve alpha sınırları `assets/vector-manifest.json`. Python/Pillow yalnızca kaynak boyut/alpha okuması ve vektör geometri üretimi için kullanıldı; raster düzenlemeler imagegen ile yapıldı.

## Kontrol

Kullanıcı testlerin arka planda yapılıp bitmiş sonucun gösterilmesini seçti.

| Kontrol | Gözlenen sonuç |
| --- | --- |
| Görsel uyum | Oda ve eşyalar boyalı B çizim diliyle birlikte görüldü |
| Doğrudan lambaya dokunma | Aç/kapat durumu ve ışık değişti |
| Zincir | Işık değişirken ayrı zincir SVG parçasının açısı değişti |
| Doğrudan sandalyeye dokunma | Kendi SVG çizimi döndü; sonra açı/konum sıfıra geldi |
| Lambadan sürükleme | Kamera kaydı; kapalı lamba kapalı kaldı |
| Yakınlaşma/sıfırlama | 1.2× ve 1× geçişleri çalıştı |
| Mobil alt düğmeler | 390×844 boyutunda 48 px yüksekliğinde; eşya odağına kamera geçişi çalıştı |
| Raster içerik | Hareketli SVG eşyalar içinde `<image>` sayısı 0 |
| Hatalar | Sözdizimi kontrolü geçti; tarayıcı hata/uyarı listesi boştu |

Ekran görüntüleri: [bitmiş prova](kanitlar/sanat-prova-son.png), [mobil prova](kanitlar/mobil-prova.png).

Bu, sanat uyumu ve etkileşim örneğidir. Tam vaka, diğer eşya animasyonları veya Unity aktarımı tamamlanmış değildir. Gerçek telefon, pinch, azaltılmış hareket ve cihaz performans ölçümü bu turda ayrıca doğrulanmadı. Ayrıntılı SVG'ler yaklaşık 4.8 MB toplamdır; bütün odaya yaymadan önce cihazda çizim maliyeti ve varlık sadeleştirmesi değerlendirilmelidir.

## Araç ve lisans

VTracer: https://github.com/visioncortex/vtracer (MIT). İzleme ortamı `<yerel-dosya-yolu>`; paketler VTracer 0.6.15, Pillow 13.0.0. GSAP 3.15.1 yerel dosyadan kullanılır; lisansı https://gsap.com/standard-license. Kütüphanenin telif başlığı korunmuştur.

Görseller dahili imagegen ile üretildi. Tam istemler [üretim kaydında](URETIM_ISTEMLERI.md). Onaylı tasarım: [v04 oda](../../planlama/taslaklar/lexicon_v04/B_UYUMLU_ODA_ONERISI.png).

# Lexicon Noir — Unity çalışma projesi

**27 Kasım ·34 oda hareketi:**325 yeni küçük parça tepkisi,162 korunan motor.100 vaka/303 delil ve8.826 başarılı native kontrol;34 bitmiş oda +45 hareket üçlüsü görsel örneklemi. Windows0 hata/uyarı ve2/2 açılış. [Eşya listesi](../../planlama/lexicon_v01/hareket_tamamlama_20261127/HAREKET_ENVANTERI.md), [sonuç](../../inceleme_raporlari/LEXICON_34_ODA_HAREKET_20261127.md). Masaüstü paketi **WindowsDecorMotionV01**;yatay yön,soğuk B çizimi,kayıt ve iki hak korunur. Telefon testi yapılmadı. Aşağıdaki eski teslimler tarihçedir.

**23 Kasım hareket paketi:** 30 yeni odada 90 dokunma hedefi; özgün eşya kesitlerinde küçük hareketler ve 34 sıcak cam parlaklığı tepkisi. Dört çarkın kopuk kol/arka plan maskeleri düzeltildi; oda çizimleri korundu. 11.783 Unity kontrolü ve 2 Windows açılışı geçti. [Son testler ve bitmiş ekran](Tools/ExpandedMotionQA/RESULTS.md).

**19 Kasım tam ekran HUD:** Tüm olay yerleri tam ekran; üst bilgi ve alt kontroller A (%55) dolgu ile resmin üzerinde. [Güncel doğrulama ve görüntüler](Tools/FullscreenHUDQA/RESULTS.md).

**19 Kasım görsel kalite:** 30 ayrı HD oda; 100 vakada 303 delile doğal ölçek, yüzey perspektifi, ışık uyumu ve siluetle dokunma. [Güncel testler ve oyun görüntüleri](Tools/VisualQualityQA/RESULTS.md).

**12 Kasım 2026 menü/vaka haritası:** Başlat → B bağlantılı vaka haritası → Vakayı başlat akışı hazır. Demoda **Vaka 1–50 açık**. Oyun içi **MENÜ ▾** altında **Ana menü / Tekrar başlat / Bölümler** çalışır; aktif inceleme sıfırlanmadan önce onay istenir. Aynı vakaya dönüş kalan hakları ve notları korur. [Menü ve harita teslim raporu](../../inceleme_raporlari/LEXICON_MENU_VAKA_HARITASI_20261112.md).

**12 Kasım 2026 genişletmesi:** 50 ana + 50 alternatif vaka, 610 görsel karakter, iki tahmin hakkı, mor ışıkla kriminal arama, sayfalı resimli dosya ve K2 polis sorgu odası bağlıdır. Dört oda çizimi vardır; yeni üç odada 56 etkileşimli eşya bulunur. İlk üç bölüm kısa öğretim adımları içerir. [Güncel test ve teslim raporu](../../inceleme_raporlari/LEXICON_P02_P07_20261112.md); [modül dizini](../../MODULLER.md).

Unity **6000.3.28f1**. Oda keşfi prototipi, C# ve Unity uGUI bileşenleriyle yerel 2D projeye aktarıldı.

## Açma

**Sadece oynamak için** masaüstündeki **Lexicon Noir - Oyna** kısayolunu veya `Builds/WindowsDecorMotionV01/LexiconNoir.exe` dosyasını aç. EXE'yi yanındaki `LexiconNoir_Data`, `MonoBleedingEdge` ve UnityPlayer dosyalarından ayırma.

18 Kasım 2026 tesliminde onaylanan 30 olay yeri Vaka 6–35'e bağlandı. Her mekânın kendi senaryosu, üç ipucu, sorgu bilgileri ve çözümü var. Oyuna girip bölüm haritasından bu vakaları seçebilirsin. [30 senaryo ve 90 hareket/ışık adayı](../../planlama/lexicon_v01/olay_yeri_katalogu/SENARYOLAR_VE_ETKILESIMLER.md), [testler ve oyun görüntüleri](Tools/ExpandedRoomsQA/RESULTS.md).

Çalışma odasının dolabı 85°, sinemanın davetiye kutusu 45° açılır. Çalışma odası, sinema ve tiyatro çekmeceleri ray yönünde kayar. [Hareket testleri ve görüntüler](Tools/FurnitureQA/RESULTS.md)

100 vaka ve 50 bölüm bulunur. Vaka 6–35'in ana sürümü 30 yeni olay yerinde açılır. Diğer vakalar çalışma odası, noterlik, tiyatro ve sinema döngüsünü kullanır. Her vaka delil görselleri ve yerleşimiyle açılır. Dokununca yakın plan görünür. Mor ışık her vakada bir ayrıntıyı belirginleştirir. [Delil ve mor ışık doğrulaması](Tools/CaseEvidenceQA/RESULTS.md).

**Projeyi düzenlemek için:**

1. `UNITY_ILE_AC.cmd` veya masaüstündeki **Lexicon Noir - Unity** kısayolunu aç.
2. Sahne: `Assets/LexiconNoir/Scenes/StudyRoom.unity`.
3. **Play**: odayı sürükle, tekerlek/+/− ile yakınlaş; eşyalara ve delillere dokun.
4. **Deliller** çekmecesi ve **Dosya** sekmesi bulunan kanıtları gösterir; **Sorgu** ayrı odayı açar.

Güncel Dosya düzeninde altta **Olay yeri / Sorgu / Dosya** sekmeleri bulunur. Deliller çekmecesi yalnız bulduklarını listeler. Sorular ve delil gösterme hak tüketmez; **Suçla → Suçlamayı onayla** bir hak kullanır. İkinci yanlış tahminde “Zanlı kaçtı” gösterilir; aynı bölümün farklı vaka/zanlısına geçilir. Her bölümün iki vakası da oynandıysa tekrar durumu açıkça belirtilir.

Önizlemede **Play** açıkken yaptığın sahne değişiklikleri kalıcı tasarım sayılmaz. Tasarım düzenlemek için önce Play'i durdur, ardından sahne/prefabı kaydet.

Unity Hub kullanırken **Add → Add project from disk** ile bu klasörü seçebilirsin. Android/iOS derleme modülleri ve mağaza ayarları sonraki platform aşamasıdır.

**Lexicon Noir → Windows oynanabilir sürüm oluştur** komutu kayıtlı StudyRoom sahnesini `Builds/Windows` klasörüne paketler. Güncel masaüstü kısayolu doğrulanmış `Builds/WindowsExpandedMotionV01` paketini açar. Son teslim kayıtları `Tools/ExpandedMotionQA`, önceki menü testleri `Tools/NavigationQA` içindedir.

Gezinme doğrulaması: 481 mantık, 13.323 kampanya, 142 native UI, 12 kayıt devamı ve 15 bozuk kayıt kontrolü geçti. Windows açılışları 2/2; fiziksel telefon testi yapılmadı. İleride demo kilidini kapatmak için `Assets/LexiconNoir/Resources/Cases/demo-case-access.json` içindeki `allLevelsOpen` ayarı kullanılır; demo ziyareti kazanılmış bölüm ilerlemesinden ayrıdır.

## Yeni tasarımlar nerede yapılır?

| İş | Yer |
| --- | --- |
| Oda yerleşimi | Sahne → `Lexicon Noir — Native 2D/Room Viewport/Study Room — Editable Layers` |
| Tek bir eşya | `Assets/LexiconNoir/Prefabs/Props/` içindeki 19 prefab |
| Görsel değiştirme | Eşyanın `Painted surface` Image → Source Image; çalışma dokuları `Art/` içinde |
| Hareket | Prefab üzerindeki `RoomProp`; hareket eden parça `moving`, sabit parçalar ayrı çocuk nesneler |
| Perde biçimi | `CurtainGraphic` kumaş ağı; aynı doku açılıp kapanır |
| Delil ve kayıt | `Runtime/V01/DossierShell.Inventory.cs`, `DossierForensics.cs`, `DossierModules.cs`; v3 Unity kayıt dosyası |
| Alt kontroller/paneller | Sahne → `Safe Area HUD` |

Kitaplık/oda mimarisi halen tek boyalı zemin görselindedir. Hareketli dekorlar ve deliller ayrı düzenlenebilir nesnelerdir. Her yaprak için fizik veya 3D eşya modeli yoktur.

**Tasarım yaptıktan sonra “Sahneyi yeniden oluştur” kullanma:** ilk aktarım betiği sahneyi yeniden üretir; elle yaptığın düzenlemeleri ezer. Normal çalışma için sahneyi/prefabı düzenleyip kaydet.

## Kaynak ve çalışma varlıkları

İlk çalışma odasının hareket dokuları kaynak SVG'lerden deterministik olarak üretildi; vektörler `ArtSources/` altında korunur. Çalışan proje için Node/Python gerekmez. Yeniden SVG dışa aktarımı isteğe bağlıdır: `Tools` içinde `npm install`, ardından `node export-art.cjs`. Araç resvg-js 2.6.2 kullanır. Kaynak oda ve betikler asıl prototip klasöründe de korunur.

Browser kayıtları otomatik taşınmaz. Unity kendi `Application.persistentDataPath/lexicon-room-v1.json` dosyasını kullanır. QA koşucusu ayrı geçici kayıt klasörü kullanır; oyuncu kaydını sıfırlamaz.

Test raporu: `Tools/unity-results.json`. Unity'nin çizdiği kanıt görüntüleri: `Tools/QA/`. Ayrıntılı aktarım raporu proje kökündeki `../../inceleme_raporlari/LEXICON_NOIR_UNITY_AKTARIM.md` dosyasındadır.

Güncel Dosya arayüzünün testi: `Tools/dossier-results.json`, görüntüler `Tools/DossierQA/`. İlk oda aktarım testleri tarihsel `Tools/unity-results.json` içinde kalır. Yeni kaydedilen oturum `lexicon-dossier-v01.json`; eski oda prova kaydı silinmez. Vaka verisi için ayrıca `Tools/v01-module01-results.json` bulunur.

# G03 — New Star Legacy / ilk Unity dilimi

## Windows sürümü ve masaüstü kısayolu

**10 Kasım güncellemesi:** DirectX 11 değişikliği tek başına yeterli olmadı; yeni başarısız açılış kaydı `Using Windows.Gaming.Input` satırında kaldı. Windows build'inde gamepad arka ucu XInput olarak seçildi ve EXE yeniden üretildi. Grafik açık, küçültülmüş **3/3 ayrı açılışta** pencere oluştu, `Using XInput` ve `G03 ready` kayıtları geldi. Bir deneme grafik zorlaması olmadan EXE varsayılanlarıyla yapıldı. Oyun kuralları ve kariyer sıfırlanmadı. [Güncel açılış raporu](../../inceleme_raporlari/14_G03_WINDOWS_XINPUT_ACILIS.md).

**9 Kasım açılış düzeltmesi:** Bu bilgisayarda önceki DirectX 12 açılışı pencere oluşturmadan bekledi. Windows sürümü yeniden derlenerek DirectX 11 varsayılan yapıldı; kısayola da `-force-d3d11` eklendi ve normal pencere stili kaydedildi. Grafik açık, küçültülmüş gerçek Windows Player denemesinde pencere oluştu, yanıt verdi ve `G03 ready: ShotResult / Direct3D11` kaydı alındı; hata taraması boş. Bu açılış kontrolü tam mouse/maç testi değildir. [Düzeltme raporu](../../inceleme_raporlari/13_G03_WINDOWS_ACILIS_DUZELTMESI.md).

7 Kasım 2026: **Masaüstü → New Star Legacy - Oyna** kısayolu doğrudan `Builds/Windows/G03_NewStarLegacy.exe` dosyasını açar. Unity Editor veya localhost gerekmez. Pencere 390×780 başlar ve yeniden boyutlandırılabilir. EXE'nin yanındaki `_Data`, `MonoBleedingEdge` ve DLL dosyalarını birlikte tut.

Son B tasarımıyla Windows x64 derlemesi başarılı: **0 hata, 0 uyarı**. Arka planda 6 saniyelik grafik kapalı Player açılış kontrolünde süreç çalıştı ve taranan çalışma zamanı hatası görülmedi; bu Windows üzerinde görsel/etkileşim testi değildir. Test öncesi iki kariyer dosyası yedeklendi, ardından geri kondu. Kanıtlar: `Tools/windows-build-results.json`, `Tools/windows-smoke-results.json`. Yeniden derleme: **G03 → Windows oyununu derle**. Kaynak değişiklikleri EXE'ye yeniden derlemeden yansımaz.

## Güncel görsel: B — Belirgin retro

7 Kasım 2026: Kullanıcının seçtiği B tasarımı uygulandı. Daha iri, gölgeli piksel oyuncular; sade yeşil çim şeritleri; belirgin kale ağı ve sakin tribün panoları var. Forvet/top ve şut ayağı konumları yeni boyuta uyarlandı. Kaleye karşıdan görünüm ile mevcut koşu/şut/kurtarış animasyonları korunur.

Son kaynaklarla **5 Unity Play Mode kontrolü geçti**. Unity Play Mode'da betiklenmiş durumları geçici kamera üzerinden çizerek 8 PNG alındı; 430×860 ve 360×640 görselleri incelendi. Bu görüntüler taslak değildir; çalışan Unity arayüzünün kamera render'ıdır. Masaüstü Game penceresi ekran kaydı veya cihaz testi değildir. [Görsel ve test raporu](../../inceleme_raporlari/11_G03_B_RETRO_UNITY.md). Önizleme: `Tools/retro-b-aim.png`. Eski localhost build'i bu değişikliklerle yeniden üretilmedi.

## Güncel çalışma ortamı: Unity Editor

6 Kasım 2026: Bu bağımsız proje Unity Hub'a kayıtlı ve Unity 6000.3.28f1 içinde açıldı. Yeni tasarım çalışmalarının kaynağı bu Unity projesidir. `Assets/G03/Scenes/G03.unity` sahnesi, Game görünümünde **G03 Portre (430×860)** ile çalıştırıldı. Play Mode inceleme için duraklatıldı; üst araç çubuğundaki Pause ile devam edilir. Ekranlar Play başladığında oluşturulur; kalıcı düzenlemeler Runtime kaynaklarından yapılır.

Canlı editör komutları için resmi `com.unity.pipeline` 0.10.0-exp.1 eklendi. Input System arka ucu Both olarak etkin. Overlay arayüze eşlik eden kamera, Editor'deki “No cameras rendering” mesajını kaldırır. Bu oturumdaki kontrol Unity üzerinde görünür saha/açılış kontrolüdür; mobil cihaz veya mağaza derlemesi değildir. Ayrıntı: [Unity çalışma alanı](../../inceleme_raporlari/10_G03_UNITY_CALISMA_ALANI.md).

## Güncel kamera: kaleye karşıdan

**http://localhost:8081/?v=front1** — pozisyon başladığında top/oyuncu alt ortada, kale üst ortada görünür. Aşağı çekip bırakmak üstteki kaleye şut verir. Her iki pozisyon bu açıya uyarlandı; önceki yandan görünüm güncel değildir.

24 Unity Editor + 5 Play Mode kontrolü ve gerçek tarayıcı girdisiyle iki pozisyon/özet akışı geçti. 430×860 ve 360×640 görüntüleri kontrol edildi; gerçek cihaz testi değildir. [Kamera raporu](../../inceleme_raporlari/09_G03_KALEYE_KARSI_KAMERA.md).

## Animasyonlu sürüm

Güncel demo: **http://localhost:8081/?v=anim1**. Koşu döngüsü, topa yaklaşma/geri salınım/temas/vuruş sonrası pozları ve kalecide gerçek şuta bağlı uzanma–tutma–toparlanma eklendi. Top, 0,5 saniyelik hazırlık aşamasından sonra hareket eder. Görünümü güncellemek için açık sekmeyi yenile.

Bu sürümde 18 bağımsız C# kontrolü, **23 Unity Editor + 5 Play Mode kontrolü** geçti. Web build hatasız; headless Chrome'da koşu/şut/kurtarış ve maç akışı görüntülendi, duraklatmada animasyonların donması kontrol edildi. [Animasyon raporu](../../inceleme_raporlari/08_G03_KOSU_SUT_KALECI.md). Kısa gerçek oynanış kaydı: `Tools/animation-preview.webm`. Mobil cihaz testi değildir.

## Localhost demosu

**Retro görsel güncellemesi:** yakın ceza sahası kamerası, dokulu çim, daha belirgin özgün piksel oyuncular ve derinlikli kale ağı eklendi. Güncel görünüm için http://localhost:8081/?v=retro2 adresini aç veya mevcut sayfayı yenile. Yeni çizimle 5 Unity Play kontrolü ve tarayıcıdaki iki şut/özet/kayıt akışı geçti. [Görsel güncelleme raporu](../../inceleme_raporlari/07_G03_RETRO_SAHA.md).

Güncel Unity Web demosu: **http://localhost:8081/**. Sunucu kapalıysa `Tools/Start-LocalDemo.ps1` dosyasını çalıştır; tarayıcı açmadan başlatmak için `-NoBrowser` kullan. **Maça Başla** → topu hedef yönünün tersine çek → bırak. İki pozisyonun ardından özet ve röportaj gelir.

Web Build Support kuruldu. Son Web build hatasız; headless Chrome'da gerçek mouse ile iki şut/özet/röportaj ve sayfa yenilemesinde kariyer kaydı doğrulandı. Son konsol: 0 error, 6 grafik yetenek sorgusu uyarısı. 430×860 ve 360×640 görüntüleri incelendi. Bu Development build'dir; mobil cihaz testi değildir. [Localhost test raporu](../../inceleme_raporlari/06_G03_LOCALHOST_WEB.md). Yeniden build: **G03 → Localhost Web demosunu derle**.

6 Kasım 2026. Kullanıcının onayladığı New Star Soccer referanslı retro tasarım üzerinden ayrı Unity proje kaynakları hazırlandı. Eski HTML prototipi ve diğer oyunlar değiştirilmedi.

## Hazırlanan akış

Kariyer → maç başlat → çek-bırak ile iki şut → gol/kurtarış/aut/süre aşımı → maç özeti → iki bağlamsal röportaj seçeneği → kariyer/sonraki maç.

- Kompakt skor, yüksekten çapraz saha, kod ile çizilen küçük 2D sprite'lar ve gri düğmeler.
- Topun çevresinden yönün tersine çekilir; mesafe güç, bırakma vuruştur. İlk dilimde yer düzleminde şut var; hava topu/falso yok.
- Saha koordinatları, görsel projeksiyondan ayrı; 1/120 saniyelik kurallar adımı.
- Dört saha sınırı, kale düzlemi ve azami pozisyon/uçuş süresi; tek sonuç geçişi.
- Ayrı maç/kariyer sayaçları; maç kimliğiyle tek ödül. 100 katılım + gol başına 50; röportajda +4 güven veya +75 kazanç.
- Duraklatma, odak kaybında sürüklemeyi iptal etme, uygulama kayıt adaptörü.
- Sürümlü ve sağlama toplamlı kayıt, önceki geçerli kaydın yedeği, yarım kayıt kurtarma. Tamamlanmayan şut yeniden açılışta başlangıcından oynanır; tamamlanmış pozisyon korunur.

Bu akış Unity 6000.3.28f1 içinde arka planda sınandı: 18 Editor kontrolü ve 5 Play Mode kontrolü geçti. Görsel taslak birebir çalışan ekran görüntüsü değildir; görsel karşılaştırma henüz yapılmadı. Kariyer ekranında ilk döngü için maç başlat, şut rehberi ve gerçek kariyer istatistiği bulunur. Taslaktaki antrenman/takım/fikstür genişlemeleri henüz eklenmedi. Rakip takımın maç simülasyonu bu dilimde yok; rakip skor 0 kalır.

## Unity'de açma

Hedef ve doğrulanan sürüm: Unity **6000.3.28f1 LTS**. Unity CLI ile kurulum tamamlandı, Editor dosya kontrolü geçti, Unity Personal lisansı etkin. Editor: `C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe`. Proje sürümü Unity tarafından bu sürüme güncellendi. Testler CLI batchmode üzerinden çalıştı; MCP köprüsüyle bağlantı kurulmuş sayılmıyor. Hub uygulamasının kurulduğu iddia edilmiyor.

1. Unity Hub'da **Add / Add project from disk** ile bu README'nin bulunduğu `G03_NewStarLegacy` klasörünü seç.
2. Paketlerin çözülmesini bekle. Input System etkinleştirme/yeniden başlatma sorusu gelirse etkinleştir.
3. **G03 → İlk sahneyi ve mobil ayarları hazırla** menüsünü çalıştır. Sahneyi build listesine koyar, portre ve ürün adını ayarlar. Girdi arka ucu değişikliği yeniden başlatma gerektirebilir.
4. `Assets/G03/Scenes/G03.unity` sahnesini aç. Game görünümünü başlangıç için **430 × 860** yap, **Play**'e bas.
5. Kariyerde **Maça Başla**. Topun yakınından tutup hedefin tersine sürükle ve bırak. İki pozisyondan sonra özete, röportaja ve sonraki maça geç.

Ekran ve oyun runtime bootstrap ile oluşturulur. Sahnenin Edit Mode'da boş görünmesi beklenir. Projeyi mevcut oyun projesinin içine kopyalama; bağımsız aç.

Android/iOS yayın paketi üretilmedi. Android Build Support/SDK/NDK, iOS için uygun Mac/Xcode hattı, mağaza kimlikleri ve gerçek cihaz kontrolü ayrıca gerekir. Blender kullanılmadı; varlıklar 2D kod çizimidir. YouTube Playables bu teslimin parçası değildir.

## Kaynak haritası

| Dosya | Sorumluluk |
| --- | --- |
| `Assets/G03/Core/ShotSimulation.cs` | Şut, sabit adım, sınırlar, kaleci, tek sonuç |
| `Assets/G03/Core/CareerSession.cs` | Maç fazları, sayaçlar, röportaj/ödül, kayıt sözleşmesi |
| `Assets/G03/Runtime/G03Application.cs` | Kariyer/maç/özet/röportaj ekranları, yaşam döngüsü |
| `Assets/G03/Runtime/PitchGraphic.cs` | 2D saha/sprite çizimi, ekran-saha dönüşümü, tek işaretçi kontrolü |
| `Assets/G03/Runtime/RetroUI.cs` | Ortak retro düğme/panel/yazı rolleri |
| `Assets/G03/Runtime/SaveStore.cs` | JSON, sağlama toplamı, geçici dosya/yedek ve hata geri bildirimi |
| `Assets/G03/Editor/G03ProjectSetup.cs` | Açılış sahnesi/mobil ayar menüsü |
| `Tools/Run-CoreChecks.ps1` | Gerçek Core C# kaynakları için bağımsız doğrulama |

## Kontrol durumu

Kullanıcı bu yeni test oturumu için de **arka plan** seçti. İlk bağımsız C# testleri 13 kontrol geçmişti. Kurulum sonrasında gerçek Unity import/derleme tamamlandı; aynı çekirdek kontrolleri ile JsonUtility/disk ve sahne kontrolleri birlikte **18 Editor kontrolü** geçti. **5 Play Mode kontrolü** de geçti: bootstrap, çek-bırak işleyicisiyle şut, gerçek karelerde uçuş/sonuç, iki pozisyon → özet → röportaj → kariyer ve yeni maç/duraklatma.

Kanıtlar: `Tools/unity-edit-results.json`, `Tools/unity-play-results.json`. Test girişleri: `G03.Editor.G03UnityChecks.RunEditChecks` ve `G03.Editor.G03UnityChecks.StartPlayChecks`. Testler `Library/G03QA/` altında ayrı kayıtlar kullanır; oyuncu kariyeriyle oynanmaz. Pointer işleyicileri ve düğme callback'leri programatik çağrılır; işletim sistemi üzerinden gerçek dokunma testi değildir. `Tools/Run-CoreChecks.ps1` aynı çekirdek senaryolarını Unity'siz çalıştırmak için korunur.

İlk açılışlarda bulunan geçersiz `inputlegacy` paket bağımlılığı ve saha renk değerindeki int/uint derleme hatası düzeltildi. Play testini hemen başlatmak Editor Search indekslemesiyle çakıştı; başlatıcı artık ilk Editor gecikmeli işlemlerinin bitmesini bekler. Son çalışmada raporlanan exception yok. Önceki başarısız Play sonuçları `Tools/unity-play-attempt1-results.json` ve `Tools/unity-play-attempt2-results.json` olarak saklandı.

**Yapılmadı:** Game View görsel karşılaştırması, ekran oranı/safe area görsel kontrolü, Android/iPhone, gerçek dokunma ve performans ölçümü. Sonraki test oturumunda görünürlük tekrar sorulur. Ayrıntı: [Unity test raporu](../../inceleme_raporlari/05_G03_UNITY_TEST.md).

İlk Unity kontrolünde özellikle paket çözümleme, konsol hataları, Türkçe metin taşmaları, güç çubuğu/etiket uyumu, kısa/uzun ekran, tek işaretçi ve dokunma iptali, arka plan/yeniden açma, bozuk kayıt/yedek senaryoları sınanmalı.

## Teknik kaynaklar

- [Unity 6.3 sürümü](https://unity.com/releases/editor/whats-new/6000.3.0f1)
- [uGUI 2.0](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html)
- [Input System UI modülü](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/introduction-ui-input-module.md)
- [Runtime açılış kancası](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/RuntimeInitializeOnLoadMethodAttribute.html)
- [Safe area API](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen-safeArea.html)

Input System `1.20.1` sürümü resmî `packages.unity.com` paket metadatasında mevcut; minimum Unity `6000.0`. Bağımlılık kontrolü yapılması Unity import testi anlamına gelmez.
# Modern Retro demo — 10 Kasım 2026

Güncel oynanabilir dilim `G03ModernDemo` sahnesi ve `Builds/ModernWindows/` içindedir. Masaüstü **New Star Legacy - Oyna** kısayolu modern başlatıcıya gider. Gündüz/gece ve maçtan maça hava değişimi, ilk dokunuş, Efe kimyası, pas arası, telefon ve kıyafet eklendi. [Kullanım ve kapsam](MODERN_DEMO.md), [GDD](../../planlama/G03_MODERN_RETRO_GDD.md), [test raporu](../../inceleme_raporlari/16_G03_MODERN_RETRO_DEMO.md). Aşağıdaki önceki sürüm notları tarihsel kayıttır; modern demoyla karıştırılmamalı.


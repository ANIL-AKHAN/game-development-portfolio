# Game Development Portfolio

Unity ve web tabanlı oyun geliştirme çalışmalarımın kaynak dosyaları. Bu depoda prototipleme, modüler geliştirme, arayüz ve ortak sistemler üzerinde yaptığım çalışmalar bulunuyor.

## İçerik

| Dizin | Kapsam |
| --- | --- |
| `demos/` | Web demoları |
| `shared/` | Web demolarının ortak kaynakları |
| `prototipler/` | Ayrı web ve görsel prototip çalışmaları |
| `unity/G02_Carkisifre/` | Unity projesi |
| `unity/G03_NewStarLegacy/` | Unity projesi |
| `unity/G04_LexiconNoir/` | Unity projesi |
| `unity/G05_MetroDrift/` | Unity projesi |

Unity projeleri birbirinden bağımsızdır. Her biri kendi `Assets`, `Packages` ve `ProjectSettings` dizinlerini içerir; `.meta` dosyaları korunmuştur.

## Web kaynaklarını açma

Depo kökünde yerel bir HTTP sunucusu başlatılabilir:

```sh
python -m http.server 8000
```

Ardından `http://localhost:8000/` adresini açın. Mevcut web demolarına doğrudan da erişilebilir:

- `http://localhost:8000/demos/01_kopuk/`
- `http://localhost:8000/demos/04_deciphera/`
- `http://localhost:8000/demos/06_new_star_legacy/`

## Unity projelerini açma

1. Unity Hub üzerinden **Unity 6000.3.28f1** sürümünü kurun.
2. Çalışmak istediğiniz `unity/` alt klasörünü ayrı bir proje olarak ekleyin.
3. Package Manager'ın bağımlılıkları yüklemesini bekleyin.
4. Projenin `Assets` dizinindeki ilgili sahneyi açın.

Android derlemesi için aynı Editor sürümünün Android Build Support, SDK/NDK ve OpenJDK bileşenleri gerekir. Paket sürümleri projelerin manifest ve kilit dosyalarında tutulur. G04 projesinin paket manifesti ayrıca Git üzerinden yüklenen Unity MCP Editor paketini içerir.

## Kaynak aktarımının kapsamı

Bu depo mevcut çalışma dosyalarından alınmış bir kaynak kopyasıdır. Unity önbellekleri, kullanıcı ayarları, derlenmiş Windows/Android paketleri, eski sürüm yedekleri ve geliştirme oturumlarının büyük kanıt arşivleri dahil edilmemiştir.

Alt projelerdeki eski README dosyaları geliştirme geçmişini de içerir. Bu dosyalarda anılan bazı yerel raporlar, araçlar ve derleme çıktıları bu kaynak kopyasında bulunmaz. Güncel açılış adımları için bu sayfayı kullanın. GitHub'a aktarım sırasında oyunlar yeniden çalıştırılmamıştır; geçmiş test sonuçları yeni bir oyun veya cihaz testi olarak sunulmaz.

## Üçüncü taraf kaynaklar

Kaynaklarla birlikte gelen font lisansları, kütüphane başlıkları ve bildirim dosyaları korunmuştur. Bunlar arasında Noto Sans ve Nunito OFL dosyaları, Barlow font lisansı, Grab3D bildirimi, GSAP bildirimi ve Three.js lisans başlığı bulunur. Üçüncü taraf bileşenler kendi lisans koşullarına tabidir. Bu aktarımda proje geneli için yeni bir lisans seçilmemiştir.

## Geliştirici

**Anıl Akhan** — web ve oyun geliştirme, C#, Unity, JavaScript ve yapay zekâ destekli geliştirme süreçleri.

[GitHub profili](https://github.com/ANIL-AKHAN) · [LinkedIn](https://www.linkedin.com/in/an%C4%B1l-akhan-296a54254/)

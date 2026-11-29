# Oyun Geliştirme Portföyü

Kelime bulmacaları, dedektiflik, futbol kariyeri ve kaykay deneyleri üzerine geliştirdiğim **Unity projeleri ve oynanabilir web prototipleri**.

**[Tarayıcıda oyunları dene](https://anil-akhan.github.io/game-development-portfolio/)** · [GitHub profilim](https://github.com/ANIL-AKHAN)

Web galerisinde kurulum yapmadan açılan **3 HTML demosu ve 2 etkileşimli web prototipi** bulunur. **4 Unity projesi** ise düzenlenebilir kaynaklarıyla bu depoda yer alır. Web bağlantıları Unity oyunlarının WebGL derlemeleri değildir; aynı fikirlerin daha erken veya ayrı tarayıcı çalışmalarını açar.

## Oyunları tanı

<table>
<tr>
<td width="50%" valign="top">

### ÇarkıŞifre

**Kelime yarışması · Unity**

Çarkı çevir, harfleri aç ve gizli ifadeyi çöz. Botlu yarışma, tur kasaları ve final etabı bulunan bir kelime yarışması projesi.

![ÇarkıŞifre Unity ekranı](docs/images/carkisifre.png)

*Görsel, projenin önceki Solo R1 prototipinden alınmıştır.*

[Proje ve açılış adımları](unity/G02_Carkisifre/)

</td>
<td width="50%" valign="top">

### New Star Legacy

**Futbol kariyeri ve beceri · Unity**

Kısa futbol pozisyonlarında kontrol, pas ve şut kararları ver; maç sonuçları ve kariyer akışıyla ilerle. Saha oynanışı ve kariyer ekranları aynı projede buluşur.

![New Star Legacy Unity ekranı](docs/images/new-star-legacy.png)

[Unity projesi](unity/G03_NewStarLegacy/) · [Ayrı web prototipini oyna](https://anil-akhan.github.io/game-development-portfolio/demos/06_new_star_legacy/)

</td>
</tr>
<tr>
<td width="50%" valign="top">

### Lexicon Noir

**Dedektiflik ve olay yeri keşfi · Unity**

Olay yerini incele, eşyalarla etkileşime gir, delilleri dosyana ekle ve sorgu bilgilerini değerlendirerek suçlamanı yap.

![Lexicon Noir Unity ekranı](docs/images/lexicon-noir.png)

[Unity projesi](unity/G04_LexiconNoir/) · [Ayrı oda prototipini dene](https://anil-akhan.github.io/game-development-portfolio/prototipler/lexicon-noir-oda/)

</td>
<td width="50%" valign="top">

### Metro Drift

**3D kaykay ve koşu · Unity**

Neon istasyonlarda şerit değiştir, engelleri aş ve çipleri topla. Unity projesi; hareket, ilerleme, stil ve fotoğraf sistemlerini içerir.

![Metro Drift Unity ekranı](docs/images/metro-drift.png)

[Unity projesi](unity/G05_MetroDrift/) · [Ayrı web prototipini oyna](https://anil-akhan.github.io/game-development-portfolio/prototipler/metro-drift-a/)

</td>
</tr>
<tr>
<td width="50%" valign="top">

### Kopuk

**Kelime zinciri bulmacası · Web**

Son iki harfi sonraki kelimenin ilk iki harfiyle eşleşen bir halkada, eksik heceyi tıklayarak veya sürükleyerek zinciri tamamla; kuralı bozan kelimeyi ayırt et.

![Kopuk web demosu](docs/images/kopuk.png)

[Oyna](https://anil-akhan.github.io/game-development-portfolio/demos/01_kopuk/) · [Kaynak ve kontroller](demos/01_kopuk/)

</td>
<td width="50%" valign="top">

### Deciphera / ÇarkıŞifre TV

**Çark ve kelime yarışması · Web prototipi**

Çark çevirme, harf seçme ve cümle çözme adımlarını TV yarışması görünümünde deneyen HTML çalışması. ÇarkıŞifre'nin güncel Unity sürümünden ayrı bir prototiptir.

![Deciphera web prototipi](docs/images/deciphera.png)

[Oyna](https://anil-akhan.github.io/game-development-portfolio/demos/04_deciphera/) · [Kaynak ve kontroller](demos/04_deciphera/)

</td>
</tr>
</table>

## Doğrudan oynanabilir web bağlantıları

| Çalışma | Tarayıcıda aç | Kapsam |
| --- | --- | --- |
| Kopuk | [Oyna](https://anil-akhan.github.io/game-development-portfolio/demos/01_kopuk/) | Kelime zinciri HTML demosu |
| Deciphera / ÇarkıŞifre TV | [Oyna](https://anil-akhan.github.io/game-development-portfolio/demos/04_deciphera/) | Çark ve kelime yarışması HTML prototipi |
| New Star Legacy | [Oyna](https://anil-akhan.github.io/game-development-portfolio/demos/06_new_star_legacy/) | Futbol kariyeri HTML prototipi |
| Lexicon Noir oda keşfi | [Dene](https://anil-akhan.github.io/game-development-portfolio/prototipler/lexicon-noir-oda/) | Tek odada etkileşim ve delil keşfi prototipi |
| Metro Drift | [Oyna](https://anil-akhan.github.io/game-development-portfolio/prototipler/metro-drift-a/) | Three.js ile ayrı kaykay/koşu prototipi |

Web çalışmaları fare veya dokunma için hazırlanmıştır. Gerçek telefon performansı ve dokunmatik cihaz uyumluluğu, masaüstü tarayıcı kontrolünden ayrı değerlendirilmelidir.

## Unity projelerini açma

1. Depoyu bilgisayarına indir veya klonla.
2. Unity Hub üzerinden **Unity 6000.3.28f1** sürümünü kur.
3. İlgili proje klasörünü **Add project from disk** ile ayrı bir proje olarak ekle.
4. Package Manager bağımlılıkları yükledikten sonra aşağıdaki sahneyi aç ve **Play**'e bas.

| Proje | Klasör | Ana sahne |
| --- | --- | --- |
| ÇarkıŞifre | [`unity/G02_Carkisifre`](unity/G02_Carkisifre/) | `Assets/G02/Scenes/G02Bots.unity` |
| New Star Legacy | [`unity/G03_NewStarLegacy`](unity/G03_NewStarLegacy/) | `Assets/G03/Scenes/G03ModernDemo.unity` |
| Lexicon Noir | [`unity/G04_LexiconNoir`](unity/G04_LexiconNoir/) | `Assets/LexiconNoir/Scenes/StudyRoom.unity` |
| Metro Drift | [`unity/G05_MetroDrift`](unity/G05_MetroDrift/) | `Assets/MetroDrift/Scenes/MetroStation.unity` |

Unity klasörleri `Assets`, `Packages`, `ProjectSettings` ve `.meta` dosyalarını içerir. Önceden derlenmiş Windows/APK paketleri bu depoya dahil değildir. Android için aynı Editor sürümünün Android Build Support, SDK/NDK ve OpenJDK bileşenleri gerekir. Lexicon Noir'ın manifestinde Git üzerinden alınan bir Editor paketi bulunduğu için Git kurulu olmalıdır.

## Web çalışmalarını yerel açma

Depo kökünde:

```sh
python -m http.server 8000
```

Ardından `http://localhost:8000/` adresini aç. Web kaynakları `demos/`, `prototipler/` ve `shared/` altında bulunur.

## Lisans ve üçüncü taraf kaynaklar

Fontların OFL dosyaları, GSAP bildirimi, Three.js lisans başlığı ve Grab3D CC0 bildirimi ilgili kaynaklarla birlikte korunmuştur. Üçüncü taraf bileşenler kendi lisans koşullarına tabidir; bu depoda proje geneli için ayrıca bir açık kaynak lisansı seçilmemiştir.

**Anıl Akhan** · [LinkedIn](https://www.linkedin.com/in/an%C4%B1l-akhan-296a54254/)

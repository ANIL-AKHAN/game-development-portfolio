# Metro Drift v0.3 — panelsiz peron ve ilk 3D kaykaycı

6 Kasım 2026. Kullanıcı [panelsiz oynanış konseptini](../../planlama/taslaklar/metro-drift-v03/METRO_DRIFT_OYNANIS_KONSEPT_v02.png) onayladı ve uygulamaya devam edilmesini istedi. Bu teslim, konseptin ilk gerçek zamanlı 3D aktarımıdır. Konsept görselinin bitmiş sanat/animasyon ayrıntılarına henüz ulaşılmış sayılmaz.

## Açılış ve kontrol

[Güncel demo](http://127.0.0.1:8085/?v=platform3). Açık sekmeyi yenile.

```powershell
python -m http.server 8085 --bind 127.0.0.1 --directory '.\prototipler\metro-drift-a'
```

- Alt KAYDIR paneli kaldırıldı. HUD altındaki oyun alanında sağ/sol/yukarı kaydırma veya fareyle sürükleme çalışır.
- Klavye: ←/→ veya A/D; zıplama ↑/W/Boşluk; duraklatma Escape veya Ⅱ.
- Bir temas bir komut üretir. Geçiş sürerken ikinci şerit komutu alınmaz; havada tekrar zıplama yoktur.
- Koşu → 180 m güvenli seçim durağı → üç karttan biri → 360 m sonuç. Rekor/cüzdan önceki demoyla aynı yerel kayıt anahtarındadır.
- Model yüklenmeden Başla açılmaz; model yüklenemezse hata gösterilir. Yerel sunucu önerilir; GLB yükleme nedeniyle dosyaya doğrudan çift tıklayarak açılış desteklenen teslim yolu değildir.

## Üretilenler

- **Gerçek kaykaycı modeli:** Blender betiğiyle üretilmiş 11 kemikli, kıyafet/ayakkabı/dizlik/el/baş geometrileri olan özgün ilk model; gerçek tekerlekli kaykay. Gövde ve kol kemikleri şerit/basınç hissine küçük tepkiler verir; zıplamada model ve tahta birlikte hareket eder.
- **İstasyon:** peron zemini, ayrı tren/ray bölgesi, tren kapı/pencereleri, duvar, kolon, bank, tabela ve dekoratif merdiven. Dekoratif öğeler yeni oynanabilir yüzey veya rota değildir.
- **Engeller:** lazer duvarın yerini yüksek bakım kasası; alçak ışının yerini fiziksel sarı-siyah bariyer aldı. Motorun iki mevcut engel kuralı korunur.
- **Görünüm:** krem/teal/mor karakter ve istasyon; sınırlı cyan/magenta vurgu; döşeme dokuları, zemin teması ve gerçek zamanlı yumuşak gölgeler. Yakın tabelalar yolu kapatmaması için kameraya fazla yaklaştığında gizlenir.
- **Kaynaklar:** [Blender betiği](tools/build_skater.py), [Blender dosyası](assets/metro_skater.blend), [GLB](assets/metro_skater.glb), [Unity için FBX](assets/metro_skater.fbx), [model özeti](assets/model_report.json), [dosya doğrulaması](assets/asset_validation.json).
- **Sahne kodu:** [platform-scene.js](platform-scene.js). Aynı malzemeli statik geometri modül bazında birleştirilir; modüller ve engel mesh'leri yeniden kullanılır. Three r128 GLTFLoader/BufferGeometryUtils yerel dosyalardır; CDN gerekmez.

Önceki neon sürüm kaynakları ve yerel kütüphanesi `onceki-surum-v02/` altında korunur. Özgün `Mobil araştırma/metro-drift-runner/` kaynakları değiştirilmedi. Konsept görseli oyun arka planı olarak kullanılmaz; görünen sahne mesh'lerle gerçek zamanlı çizilir.

## Bu turdaki kontroller

Kullanıcı yeni test aşaması için **arka planı** seçti.

| Katman | Gerçekleştirilen kontrol |
| --- | --- |
| Blender kurulum | Resmî 4.5.15 LTS ZIP'in SHA-256 değeri doğrulandı; `--version` ve headless model üretimi çıkış kodu 0 |
| Varlık | `.blend`, `.glb`, `.fbx` üretildi; başlıklar ve GLB JSON/skin yapısı doğrulandı, 11 kemik görüldü |
| Kaynak | Yeni sahne ve oyun JS sözdizimi; Blender betiği Python sözdizimi geçti |
| İzole mantık | Çizim taklidiyle 30/60/120 Hz koşuları geçti; üçünde çarpışma 95,4 m, skor 125 |
| Tarayıcı / model | Gerçek GLB tarayıcıda yüklendi; model hazır durumu ve WebGL çizimi görüldü |
| Tarayıcı / panel ve girdi | Görünen panel/çerçeve yok; oyun alanında fareyle sağ/sol/yukarı jest, uzun jestte tek komut geçti |
| Tarayıcı / akış | 180 m istasyon, Mıknatıs seçimi, ikinci etap ve 360 m bitiş geçti; bu denemede skor 560 ve 20 çip |
| Tarayıcı / durum | İstasyonda skor/mesafe sabit; seçimden önce Devam pasif; duraklatma ve üç saniyelik hazırlık geçti |
| Tarayıcı / kart/kayıt | Kalkan bir çarpışmayı engelledi; Çip Çarpanı çift topladı; blur duraklattı; kayıp nedeni açıklandı; restart temizledi; bozuk JSON açılışı engellemedi; ödül tekrarlanmadı |
| Tarayıcı / boyut | 390×844 ve 320×568 görüntüleri incelendi; küçük ekranda yatay taşma yok, jest alanı ekran içinde |
| Görsel düzeltme | İlk görüntüde çok yakın tabelanın görüşü örttüğü ve zeminin fazla aydınlandığı görüldü. Tabela görünürlüğü, ışık, peron sınırı, merdiven ve döşeme dokusu düzeltildi; son oynanış görüntüsü tekrar incelendi |
| Konsol | Son kontrolde 0 hata / 0 uyarı |

Tarayıcı: headless Chrome, Playwright CLI, kontrollü saat ilerletmesi. Otomatik girdilerin zamanlaması koşular arasında değişebildiğinden çip sayıları performans veya ekonomi karşılaştırması değildir. İlk test koşucusunda dondurulmuş RAF ile model yüklenmesini bekleme sorunu çıktı; yalnız test bekleme mantığı düzeltildi. Son akış ve kart kontrolleri geçti.

Kanıtlar: [son oynanış](../../output/playwright/metro-platform-running.png), [istasyon](../../output/playwright/metro-platform-station.png), [sonuç](../../output/playwright/metro-platform-result.png), [küçük ekran](../../output/playwright/metro-platform-compact.png). Test kaynakları: [tam akış](../../output/playwright/metro-platform-flow.js), [kartlar](../../output/playwright/metro-platform-cards.js), [izole mantık](../../output/playwright/metro-a-fixed-step.cjs).

## Sıradaki üretim işleri ve sınırlar

- Karakter ilk modeldir: giysi kıvrımları/tekstür, yüz/saç, el ve ayak ayrıntıları; özel ollie, iniş ve fren animasyonları henüz bitmiş sanat seviyesinde değildir. Tam animasyon klipleri yerine mevcut rig üzerinde sınırlı tepkiler bulunur.
- İstasyon, konseptteki mimari ve malzeme ayrıntılarının tamamını taşımaz. Merdiven ve banklar dekoratiftir; mevcut üç şerit/iki engel kapsamı dışında yeni mekanik eklenmedi.
- Ses, yeni rotalar ve checkpoint hâlâ yoktur. Uygulama kapanırsa aktif koşu devam etmez; yalnız biten koşunun kazancı ve rekoru tutulur.
- Unity kurulum klasöründe `6000.3.28f1` görüldü; MCP'de açık Editor sayısı 0'dı. Bu tur G05 Unity projesi oluşturulmadı, FBX Unity'de import edilmedi, Android/iOS derlemesi yapılmadı.
- Gerçek dokunmatik, çoklu parmak, cihaz güvenli alanı, fiziksel tek el erişimi, FPS/bellek/pil ve uzun oturum testi yapılmadı. 1024 gölge haritası ve geometri birleştirme birer uygulama tercihidir; ölçülmüş mobil performans başarısı değildir.

[Blender kurulum kaydı](../../planlama/BLENDER_KURULUM_HATIRLATMASI.md). Çalışma kuralları değiştirilmedi. Bu sürüm G05'in bütün üretim işlerinin tamamlandığı anlamına gelmez.

# Metro Drift — Web Prototipi

**3D kaykay ve koşu · Three.js tarayıcı prototipi**

**[Tarayıcıda oyna](https://anil-akhan.github.io/game-development-portfolio/prototipler/metro-drift-a/)**

Neon bir istasyonda kaykayla ilerle; şerit değiştir, engelleri aş ve çipleri topla. Takip kamerası, yükseltilmiş rotalar ve süreli güçleri deneyen bağımsız web çalışmasıdır.

![Metro Drift web prototipi](../../docs/images/metro-drift-web.png)

## Kontroller

| Eylem | Klavye | Fare / dokunma |
| --- | --- | --- |
| Şerit değiştir | `←` / `→` veya `A` / `D` | Sağa / sola kaydır |
| Zıpla | `↑`, `W` veya `Boşluk` | Yukarı kaydır |
| Duraklat | `Escape` | Ekrandaki duraklat düğmesi |

Koşuda çipleri ve güçleri topla; yüksek engellerden şerit değiştirerek, alçak engellerden zıplayarak kaç. Menüden koşuyu başlat ve sonuç ekranından yeniden dene.

## Sürüm ayrımı

Bu çalışma Three.js ve JavaScript ile hazırlanmış ayrı bir prototiptir. [Metro Drift Unity projesinin](../../unity/G05_MetroDrift/) 1.5.0 sürümü veya WebGL derlemesi değildir. Rota, ilerleme, fotoğraf ve diğer sistemlerin kapsamı iki sürümde aynı değildir; kayıtlar otomatik taşınmaz.

## Yerel açılış

Depo kökünde `python -m http.server 8000` çalıştırıp `http://localhost:8000/prototipler/metro-drift-a/` adresini aç. Model ve kütüphane dosyalarını koru; `file://` adresi yerine HTTP sunucusu kullan.

Gerçek telefon dokunması ve performansı masaüstü tarayıcı kontrolünden ayrı değerlendirilmelidir.

[Tüm oyunlar](../../README.md)

# Metro Drift 1.5.0

Unity6000.3.28f1 / Built-in. Ana sahne `Assets/MetroDrift/Scenes/MetroStation.unity`.

B neon, açık tenli13 kemikli karakter ve PULSE RUNNER C korunur. Garaj → HAREKET'te dört kalıcı kozmetik stil; duraklatmada gerçek720×1280 PNG fotoğraf ve24 karelik uygulama albümü; yeni rota3'te duvar → gerçek uçuş → ray → temiz zemin transferi vardır. Zıplama ardından içe kaydırma gerekir; temiz başarı60 temel stil puanı ve tek Pulse verir. Güvenli karşı yol açıktır.

Yeni normal Endless3/ghosts-r3; Daily2 ve eski rota1/2 ile ghosts-v1/r2 korunur. Rekor İzindeki ÖNCEKİ ROTA kendi eski rotasını açar. Fotoğraf/poz tekrarı ödül üretmez. Yeni stil/fotoğraf/rekor menüleri Android mantıksal ekran yoğunluğuyla49dp hedef kullanır; Windows1 ölçek.

`MetroWindowsBuild.Build` → `Builds/Windows-1.5.0`; `MetroAndroidBuild.Build` → `Builds/Android-1.5.0`. Android için ASCII staging yolu QA fişindedir. Sürüm1.5.0 / Android kod7.

Genel220 Editor/159 Play; modülE1 131, E2 106, E3 273 üst düzey kontrol ve ayrı eski8000/424 uyumu; yoğunluk26/24 PNG geçti. Son Windows beş grup,213 önceki +12 model +254 gerçek City kontrolü,12/12 kapı ve37 PNG. APK ARM64/min25/target36, V2 debug aynı imza, ZIP/ELF16KB. Gerçek telefon/FPS/iOS denenmedi.

Test kanıtları `QA/`; modül planı ortak kökte `planlama/g05_ozgurluk_20261127/`, son rapor `inceleme_raporlari/G05_AKIS_1_5_0_20261127.md`. Kaynak ZIP SHA/CRC dış fişi `output/G05_flow_E4_20261127/final-archive.json`.

QA Play metotları `MetroStyleChecks.RunPlay`, `MetroPhotoChecks.RunPlay`, `MetroTransferChecks.RunRules/RunPlay/RunRoutes/RunStream/RunGhost`, `MetroFlowDensityChecks.RunPlay` ve `MetroChecks.RunPlay`; async Play'de `-quit` kullanılmaz. Windows opt-in bayrakları önceki beş `--metro-*-smoke-report` akışıdır. Normal başlatıcı yalnız `-force-d3d11` kullanır.

Batch sesi yalnız `Application.isBatchMode` için Editor reload/sahne öncesi/callback'lerde0; oyuncu ses tercihi korunur ve batch mute kayda yazılmaz. Canlı profil/album kaynak arşivine dahil edilmez.

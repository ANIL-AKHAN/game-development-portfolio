# Metro Drift v0.6 — takip kamerası, üst rotalar ve yol güçleri

6 Kasım 2026. Kullanıcının üç talebi G05'in bağımsız tarayıcı demosunda uygulandı. [Demoyu aç](http://127.0.0.1:8085/?v=run6). Eski sekmeyi yenile.

## Çalışan değişiklikler

- Önceki sürümde Blender ile üretilen gerçek 13 kemikli [3D kaykaycı](assets/metro_skater.glb) kullanılıyor. Bu tur yeni bir model oluşturulduğu iddia edilmiyor. Ayrı beden/tahta pivotu, ayak hedefleri ve Kickflip–360 Shove-it–Heelflip döngüsü korunuyor.
- Kamera oyuncuyu sağa/sola ve yüksekliğe göre izliyor. Mesafe ekran oranına bağlı; dar uzun ekranlarda geri çekiliyor. Kamera izleme zamanı simülasyondan okunuyor, duraklatmada ilerlemiyor.
- Beş yükseltilmiş bakım platformu var. Ön rampadan çıkılır, üstünde sürülür, üstünden zıplanır ve uygun yükseklikte yandan atlayarak üzerine inilir. Yan duvara alçaktan girmek çarpışmadır. Platformdan ayrılınca yerçekimiyle zemine düşülür. Sadece üstünde sürmek veya kenardan düşmek trick başlatmaz.
- Mıknatıs 8 saniye, çip çarpanı 8 saniye, kalkan en çok 12 saniye/bir çarpışma çalışır. Güçler zeminde veya üst rotada hareket ederken temasla alınır. Süreler bu demoya ait ayarlardır. Aynı türü tekrar almak süreyi yeniler; farklı türler birlikte çalışabilir. Mıknatıs yalnız çipleri çeker.
- 180 metrede kart seçme molası kaldırıldı. Rota 360 metre kesintisiz; 180 metreden sonra hız 12'den 15 m/sn'ye çıkar. Güç süreleri HUD'da görünür. Alt kaydırma paneli ve yön bildirimleri yok.
- Yükseltilmiş atlayışta kamera/karakterin tavan dışına çıkmaması için tonoz, kemer, asılı lamba ve tabelalar yükseltildi; duvar/kolon devamlılığı uzatıldı.
- Mantık [run-model.js](run-model.js) içinde sunumdan ayrıdır. Kayıt anahtarı değişmedi; sonuç cüzdana bir kez yazılır. Önceki sürüm `onceki-surum-v05.zip` içinde yedeklendi.

Referans davranış: SYBO'nun [temel kontrolleri](https://sybo.helpshift.com/hc/en/5-subway-surfers/faq/205-basics/) ve [koşuda toplanan güçleri](https://sybo.helpshift.com/hc/en/5-subway-surfers/faq/209-power-ups/). İstasyon, kaykaycı ve bakım platformları Metro Drift'in mevcut özgün görsel yönünde uygulanmıştır.

## Gerçekleşen doğrulama

Kullanıcı bu test aşamasını **arka planda** seçti.

- **İzole Node mantığı:** rampaya çıkış, üstten zıplama/iniş, yandan atlayıp üzerine inme, yan çarpışma, kenardan düşme, güç toplama/süre bitişi, duraklatma, tek toplama, çip çarpanı ve tek kullanımlık kalkan geçti. Üç trick ve iniş sıfırlaması da geçti.
- **30/60/120 Hz:** aynı komut politikasıyla kesintisiz 360 m tamamlandı; her birinde 66 çip ve her güç türünden üç toplama. Bu sentetik mantık sonucu cihaz FPS ölçümü değildir.
- **Gerçek headless Chrome:** model yükleme, koşarken mıknatıs alma, rampada yerden yükselme, üstten zıplarken gerçek tahta dönüşü, yön yazılarının yokluğu ve tarayıcı hatasız açılış geçti.
- **Kadraj:** 320×568, 390×844 ve 320×900 CSS piksel görünümünde üç şerit, zemin/üst rota, havadaki örnek ve şerit geçişleri incelendi. Skinned mesh köşeleri kemik dönüşümleriyle kamera uzayına yansıtılarak karakter ve tahta sınırları ölçüldü. Bu kontrol dekorun görüşü kapatmadığını tek başına kanıtlamaz; üst rota ve atlayış ayrıca görsel olarak incelendi.
- **Tarayıcı tam akışı:** 360 m, 66 çip, 1020 skor; üç mıknatıs, üç çarpan, üç kalkan; yaklaşık 148 m yükseltilmiş rota. Duraklatma/devam sayacı, sürelerin donması, tek ödeme, yeniden başlatmada sıfırlama ve görünmez alanda yatay/yukarı fare sürüklemesi geçti. Tam akış sanal saat ve klavye olayları kullanır; gerçek telefonda parmak testi değildir.

Betikler: [mantık](../../output/playwright/metro-run6-model.cjs), [mantık sonuçları](../../output/playwright/metro-run6-model-results.json), [tarayıcı/kadraj](../../output/playwright/metro-run6-browser.js), [tam akış](../../output/playwright/metro-run6-flow.js).

Görseller: [üst rotada sürüş](../../output/playwright/metro-run6-roof.png), [üstten kickflip tanı karesi](../../output/playwright/metro-run6-roof-kickflip.png). Sürüş görüntüsünde menü test amacıyla gizlenerek koşu durdurulmuştur. Kickflip karesi deterministik tanı pozudur; HUD, donmuş gerçek koşuya aittir.

**Açık işler:** son sanat kalitesi, düzenlenebilir animasyon klipleri, Unity sahnesi/import ve Android/iOS gerçek cihaz kontrolü. Bu sürüm Unity veya mağaza derlemesi değildir. Diğer oyun kaynakları değiştirilmedi.

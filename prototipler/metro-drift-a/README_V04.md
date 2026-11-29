# Metro Drift v0.4 — insansı karakter ve kaykay hareketleri

6 Kasım 2026. Kullanıcı talebi: karakter daha insansı olsun, her atlamada kaykay hareketi yapsın, aktif koşuda sağ/sol şerit türü yazılar olmasın; tasarım planına devam edilsin.

[Güncel demo](http://127.0.0.1:8085/?v=skate4). Açık sekmeyi yenile. Yerel sunucu komutu [v0.3 kaydında](README_V03.md).

## Değişiklikler

- Blender modelinde baş/çene/yanak/burun, göz, kaş, ağız ve saç ayrıntıları geliştirildi; boyun ve şapka oranları ayarlandı. Ellipsoid zincirlerinin yerini daha sürekli ve daralan kol/bacak yüzeyleri aldı; omuz geçişleri yumuşatıldı. Stilize insan karakteridir, fotogerçekçi veya bitmiş yüksek ayrıntılı model olduğu iddia edilmez.
- Her geçerli zıplama sırayla **Kickflip → 360 Shove-it → Heelflip** yapar. İlk/üçüncü hareket tahtayı ters yönlerde boyuna, ikinci hareket yatay döndürür. Kalkış eğimi, bedenin ayak toplama payı ve küçük iniş karşılığı eklendi.
- Tahta, bedenin rig'inden ayrı pivotta döner. Yalnız tahta ve sürücünün sunum pozu değişir; zıplama yüksekliği, çarpışma kuralı ve skor değişmedi. Havadayken ikinci giriş yeni trick başlatmaz.
- Fizik zamanından gelen ilerleme kullanılır; inişten önce dönüş tamamlanır. Yere basınca tahta yönelimi ve beden yüksekliği sıfır poza döner. Duraklatma/istasyon yeni hareket üretmez; yeni koşu sırayı sıfırlar.
- Aktif koşudaki sağ/sol/yukarı, ilk hareket ve kalkan anonslarıyla birlikte `notice` bildirim alanı kaldırıldı. Üst HUD ve yetenek durumu kalır. Ana menü öğretimi, istasyon seçimi ve kayıp açıklaması korunur.
- [Görsel ve animasyon üretim planı](../../planlama/G05_GORSEL_VE_ANIMASYON_URETIM_PLANI.md) iş kartları ve kabul ölçütleriyle oluşturuldu.

Kod: [skate-pose.js](skate-pose.js) zaman tabanlı sunum; [platform-scene.js](platform-scene.js) tahta/beden ayrımı ve rig tepkileri; [game.js](game.js) geçerli zıplama sayısı, uçuş zamanı ve iniş durumu. Model: [Blender kaynağı](assets/metro_skater.blend), [GLB](assets/metro_skater.glb), [FBX](assets/metro_skater.fbx), [üretim betiği](tools/build_skater.py).

Önceki çalışan v0.3 kaynak ve varlıkları `onceki-surum-v03.zip` içinde saklandı. Orijinal Metro Drift kaynakları değiştirilmedi.

## Bu turdaki doğrulama

Kullanıcı **arka planda** test seçti.

| Katman | Gözlenen sonuç |
| --- | --- |
| Blender | 4.5.15 LTS ile yeniden üretim, BLEND/GLB/FBX dışa aktarımı ve çıkış kodu 0 |
| Dosya | GLB 2.0, tek skin, 11 kemik; yeni FBX/BLEND başlıkları geçerli. [Güncel varlık doğrulaması](assets/asset_validation.json) |
| Kaynak | Oyun, sahne ve yeni poz modülü JS sözdizimi geçti |
| İzole fizik | 30/60/120 Hz'de aynı 95,4 m çarpışma ve 125 skor; zıplama toleransları korundu |
| İzole motor + sunum | Üç hızda üç ardışık hareket doğru sırada işlendi; her dönüş 2π radyana ulaştı; inişte yükseklik/roll/yaw/beden/tahta ofseti sıfırlandı |
| Gerçek zamanlı tarayıcı | GLB yüklendi; gerçek tahta pivotunda Kickflip/Heelflip z dönüşü, Shove-it y dönüşü görüldü; 14 tahta düğümü bedenden ayrı, 11 kemik mevcut |
| Duraklatma / iniş | Trick sırasında duraklatınca uçuş zamanı ve tahta açısı sabit; devam ve iniş sonrası tahta/beden sıfır poza döndü |
| Temiz ekran | Bildirim alanı DOM'da yok; yön ve trick adı ekranda basılmıyor |
| Tam tarayıcı akışı | Kaydırma → 180 m istasyon → kart → ikinci etap → 360 m sonuç geçti. Bu koşuda 550 skor / 19 çip; kayıt, tekrar ödül engeli ve 320×568 yerleşim kontrolleri geçti |
| Görsel inceleme | Ön/yan karakter görünüşü, arkadan sürüş ve havada kaykay dönüşü görüntüleri incelendi |
| Konsol | İki son tarayıcı oturumunda 0 hata, 0 uyarı |

Trick kabulü gerçek zamanlı headless Chrome ile, tam akış kontrollü saatli headless Chrome ile; kare hızı karşılaştırması DOM/çizim taklitli Node ortamında yapıldı. İlk dondurulmuş-saat tarayıcı denemesi tamamlanmadığı için geçti sayılmadı; başarılı trick kabulü gerçek zamanlı koşucuyla yapıldı. İzole testteki negatif sıfır, yerdeki dönüşün açıkça sıfırlanmasıyla düzeltildi.

Test kaynakları: [gerçek zamanlı trick kontrolü](../../output/playwright/metro-skate-real.js), [motor+poz 30/60/120 Hz](../../output/playwright/metro-skate-pose.cjs), [fizik](../../output/playwright/metro-a-fixed-step.cjs), [tam akış](../../output/playwright/metro-skate-flow.js).

Görseller: [önden/yan karakter](../../output/playwright/metro-skate-character-front.png), [kickflip karesi](../../output/playwright/metro-skate-kickflip.png), [sürüş](../../output/playwright/metro-skate-running.png), [tam akış sonucu](../../output/playwright/metro-skate-flow-result.png). Ön görünüş yalnız model incelemesi için test kamerasıyla alındı. Kickflip karesi, poz duraklatılıp menü katmanı testte gizlenerek alındı; normal oyunda duraklatma menüsü çalışır. Ürün kamerası arkadan sürer.

## Açık işler

Giysi/yüz yüzeyleri, karakterin kişiliği, doğal ayak yakalama, kalkış/iniş/fren için bitmiş sanat animasyonları ve istasyonun mimari/malzeme ayrıntıları geliştirme planında açık. Mevcut trick hareketleri JavaScript sunum katmanındadır; FBX içinde bitmiş animasyon klipleri bulunduğu anlamına gelmez.

Unity import/Animator, Android/iOS derlemesi, gerçek telefon/dokunma ve FPS/bellek/pil testi yapılmadı. Önceki sürümün ses/checkpoint/oynanabilir merdiven sınırları sürer. Çalışma kuralları değiştirilmedi.

# Oda hareket planı — 6 Kasım 2026

Kullanıcı isteği: hareketli eşyanın kendisi vektörel parçalardan hareket edecek. Eski resmin üstüne alternatif eşya resmi gelmeyecek. B animasyon renkleri korunacak. Yalnızca bu oda prototipi değiştiriliyor.

| Parça | Hareket | Tür |
| --- | --- | --- |
| Küre | Dokunuşla ivme, kıtaların küre yüzeyinde dönüşü, sürtünmeyle durma | Dinamik |
| Lamba | Zincir salınımı ve ışık aç/kapat | Durumlu |
| Perde | İki kanadın ölçeklenerek toplanması/açılması | Durumlu |
| Çekmece | Gövdenin içinden dışarı kayma | Durumlu |
| Dolap | İki kapağın menteşeden açılması | Durumlu |
| Saat | Sarkaç ve ibreler; dokununca kısa sarkaç tepkisi | Sürekli/dokunma |
| Sandalye | Ayak çevresinde küçük dönme | Tek atım |
| Raf kitapları ve masa kitapları | Dışarı kayıp geri yerleşme | Tek atım |
| Fincan | Hafif eğilip geri oturma | Tek atım |
| Mürekkep | Küçük titreşim | Tek atım |
| Kalemlik | Kalem uçlarının sallanması | Tek atım |
| Bitki ve çiçek | Sap/yaprak salınımı | Tek atım |
| Çerçeveler | Askı noktasından sallanma | Tek atım |
| Büst | Kaide üzerinde küçük dengelenme | Tek atım |
| Sandık | Kapağın menteşeden açılması | Durumlu |
| Zarf/kumaş | Kısa hareket ve delil inceleme | Tek atım |
| Ayak izi | Yerinde inceleme; fiziksel hareket yok | Delil |
| Mimari/halı/zemin | Sabit | Dekor |

Tek kaynaklı SVG sahne kullanılacak: eşyalar, dokunma alanları ve hareketli parçalar aynı sahne ağacında. Aynı eşyanın sabit kopyası arkasında kalmayacak. Vektörel yeniden çizim, önceki resmin piksel piksel kopyası değildir; B'nin paleti ve oda yerleşimi referanstır.

Hareket motoru: GSAP tabanlı kesilebilir durum geçişleri, nesne başına mevcut animasyonu yönetme, küre için zamana bağlı hız/sürtünme, görünmez sekmede duraklatma ve azaltılmış hareket tercihi. Kaydırma/zoom ile eşya etkileşimi ayrılacak; yeni resim dosyası yüklenmeyecek.

Araç: resmi GreenSock deposundan `gsap-core` ve `gsap-timeline` skill'leri, sabit revizyon `aed9cfd3277740755f6bfc1155c7aa645403b760`. Kaynak: https://github.com/greensock/gsap-skills. GSAP kütüphanesi yerel dosyadan yüklenecek. SVG düzenleme ve tarayıcı testi için mevcut araçlar yeterli; ek MCP gerekli değil. Unity MCP zaten kurulu, bu tarayıcı prototipinin hareket motoru değildir.

# Lexicon Noir — B animasyon oda demosu

**Güncel sürüm v0.3: [B tasarımına uyum düzenlemesi](README_V03.md).** [Vektör hareket motoru v0.2](README_V02.md). Aşağıdaki bilgiler önceki v0.1 bitmap prototipinin tarihsel kaydıdır. Eski sürümün kaynakları `onceki-surum/` klasöründe saklanmıştır.

6 Kasım 2026. Kullanıcı B tasarımını seçti. Bu klasör bağımsız tarayıcı prototipidir; mevcut Lexicon Noir kaynakları değiştirilmedi. Unity sürümü değildir.

## Aç

Çalışan yerel demo: [http://127.0.0.1:8084/](http://127.0.0.1:8084/).

Sunucu kapanırsa PowerShell:

```powershell
python -m http.server 8084 --bind 127.0.0.1 --directory '.\prototipler\lexicon-noir-oda'
```

## Kullanım

- Odayı sürükle; eşyaya kısa dokun. Bilgisayarda tekerlek veya +/− ile yakınlaş. Ortadaki ölçek düğmesi görünümü sıfırlar.
- İki parmak yakınlaşma kodlandı; gerçek dokunmatik cihazda henüz denenmedi.
- Lamba, çekmece ve perde açılıp kapanır. Saat, kitaplık, fincan ve dolap kapakları inceleme metni gösterir.
- Zarf, kumaş ve ayak izi incelenip dosyaya eklenir. Aynı delil ikinci kez sayılmaz.
- Menüde bütün etkileşim alanlarını gösteren yardım, telefon/geniş görünümü ve yeni deneme bulunur.
- Yalnızca bu demoya ait yerel kayıt kullanılır: `lexicon-room-demo-v1`. Eski oyunun kayıtlarıyla ortak değildir.

## Canlı tarayıcı testi

Kullanıcı görünür tarayıcı testini seçti; testler açık tarayıcıda yapıldı.

| Kontrol | Gözlenen sonuç |
| --- | --- |
| Lamba aç/kapat | Işık katmanı ve durum metni değişti |
| Lambadan başlayıp sürükleme | Kamera kaydı, lamba kapalı kaldı |
| + ile yakınlaşma, sıfırlama | Ölçek değişti ve başlangıç ölçeğine döndü |
| Yakınlaşmış sahnede zarf | Doğru inceleme penceresi açıldı |
| Aynı delile tekrar dokunma | “Dosyada kayıtlı” gösterildi; sayaç artmadı |
| Üç farklı delili kaydetme | 3/3 ve üç dosya kaydı görüldü |
| Sayfayı yenileme | 3/3 korundu |
| Çekmece | Açık katman ve durum mesajı görüldü |
| Perde aç/kapat | Görsel katman değişti; orta noktadan yeniden açma düzeltmesi tekrar denendi |
| 390×844 ve 320×568 | Alt kontroller ekranda; küçük ekranda dosya açıldı |
| Yakınlaşma hedefleri | 320 genişlikte +/− düğmeleri 48×48 CSS px ölçüldü |
| Yeni deneme | Test kayıtları sıfırlandı, kullanıcıya 0/3 bırakıldı |
| JavaScript | Sözdizimi kontrolü geçti; tarayıcı log kontrolünde hata/uyarı görülmedi |

Kanıtlar: [canlı demo](kanitlar/canli-demo.png), [küçük ekran](kanitlar/mobil-320.png), [üç delil dosyası](kanitlar/uc-delil-dosyasi.png).

## Eksikler ve sonraki düzeltme alanları

- İlk prototipte 10 eşya alanı var; odadaki her dekor ayrı nesne değil.
- Oda tek resimdir; perde, çekmece ve ışık ayrı prototip katmanlarıdır. Üretim için eşya çizimlerini ayrı varlıklara ayırmak gerekir. Gerçek 3D oda veya karakter yürüyüşü yok.
- Işık etkisi yerel parlamadır; odanın tamamında fiziksel aydınlatma hesabı yapılmaz. Perde şu anda pencereyi kapatır; genel oda ışığını değiştirmez.
- Ses, sandalye hareketi, sorgu, suçlama ve tam vaka akışı bu teslimde yok.
- Gerçek cihaz, iki parmak hareketi, Android/iOS güvenli alanları, ekran okuyucu, tüm klavye akışı, performans ve mağaza uygunluğu doğrulanmadı.
- Görseldeki küçük delillerin zorluğu ve dokunma alanlarının rahatlığı kullanıcı geri bildirimiyle ayarlanacak. Masaüstü denemesi fiziksel tek el erişimi kanıtı değildir.
- Tarayıcı depolaması kapalıysa ilerleme yalnızca oturumda tutulur; bozuk kayıt güvenli varsayılanlarla açılır. Bu hata durumları canlı testte ayrıca zorlanmadı.

Tasarım kaynağı [B animasyon örneği](../../planlama/taslaklar/lexicon_v02/B_ANIMASYON.png). Geniş oda dahili imagegen aracıyla bu örnekten üretildi; [üretim istemi](ODA_GORSEL_ISTEMI.txt). Kullanıcının çalışma kuralları dosyası değiştirilmedi.

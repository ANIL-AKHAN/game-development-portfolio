# Lexicon Noir — Oda Keşfi Web Prototipi

**Eşya etkileşimi ve delil keşfi · Tarayıcı prototipi**

**[Oda prototipini dene](https://anil-akhan.github.io/game-development-portfolio/prototipler/lexicon-noir-oda/)**

Bir çalışma odasında dolaş, eşyaları incele ve bulduğun delilleri dosyana ekle. Vektör çizim ve küçük eşya hareketleriyle oda keşfi etkileşimini deneyen bağımsız web çalışmasıdır.

![Lexicon Noir oda keşfi web prototipi](../../docs/images/lexicon-noir-web.png)

## Kontroller

- Odayı fareyle veya dokunarak sürükle; bir eşyayı incelemek için kısa tıkla/dokun.
- Fare tekerleği veya `+` / `−` düğmeleriyle yakınlaş; ölçek sıfırlama düğmesiyle genel görünüme dön.
- Perde, lamba ve çekmece gibi nesnelerle etkileşime gir.
- Delilleri inceleyip **Dosya** alanına ekle; yardım menüsünden etkileşim alanlarını göster.

Bu prototip tek oda ve etkileşim odaklıdır. [Unity kaynak projesindeki](../../unity/G04_LexiconNoir/) tam vaka, sorgu ve suçlama akışını içermez. İki çalışmanın yerel kayıtları birbirinden ayrıdır. Gerçek 3D oda veya Unity WebGL derlemesi değildir.

## Yerel açılış

Depo kökünde `python -m http.server 8000` çalıştırıp `http://localhost:8000/prototipler/lexicon-noir-oda/` adresini aç.

Kaynakta yer alan `vendor/NOTICE.md` üçüncü taraf kütüphane bildirimini içerir. Dokunmatik cihaz performansı masaüstü tarayıcıdan ayrı değerlendirilmelidir.

[Tüm oyunlar](../../README.md)

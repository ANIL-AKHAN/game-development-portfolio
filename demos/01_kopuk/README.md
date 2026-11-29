# Kopuk

**Kelime zinciri bulmacası · HTML / CSS / JavaScript**

**[Tarayıcıda oyna](https://anil-akhan.github.io/game-development-portfolio/demos/01_kopuk/)**

Her kelimenin son iki harfinin sonraki kelimenin ilk iki harfiyle eşleştiği bir zinciri tamamla. Eksik heceyi tıklayarak veya sürükleyerek boşluğu doldur; kuralı bozan yabancı kelimeyi ayırt et.

![Kopuk web demosu](../../docs/images/kopuk.png)

## Nasıl oynanır?

1. Halkadaki kelimelerin son iki ve ilk iki harflerini karşılaştır.
2. Alttaki uygun heceye tıkla/dokun veya boşluğa sürükle. Örneğin `ANK__` boşluğunda `ET` seçimi `ANKET` kelimesini tamamlar.
3. Yabancı kelime bulunan bulmacalarda kuralı bozan kelimeyi parmağınla veya fareyle dışarı sürükle.
4. Kelimelere tıklayarak açıklamalarını incele; gerekirse ipucu düğmesini kullan.

Arayüzde **Günlük**, **Sınırsız** ve **60s Hızlı** modları bulunur. Bu çalışma tarayıcı demosudur; mağaza sürümü değildir.

## Yerel açılış

Depo kökünde `python -m http.server 8000` çalıştırıp `http://localhost:8000/demos/01_kopuk/` adresini aç. Paylaşılan kaynaklar için `shared/` dizinini de koru.

[Tüm oyunlar](../../README.md)

# HMM parametre kestirimi — ilk sonuçlar

16 Kasım 2026. Sentetik oyuncularla geliştirme ve doğrulama çalışması; nihai test değildir.

## Tamamlanan işler

- HMM parametreleri koddan ayrıldı; eski pilot varsayılanı korundu.
- 201–220 seed’leriyle 46.080 eğitim kararı üretildi. Etiketli sayımlar ve Laplace α=1 ile geçiş/emisyon olasılıkları kestirildi.
- Başlangıç dağılımı %50/%50 tutuldu. Karşılaşmalar arasında geçiş sayılmadı; eğitimde C veya belirsiz etiket kullanılmadı.
- 301–310 seed’leriyle 69.120 ayrı doğrulama kararı üretildi. Her iki filtre aynı gözlem dizilerinde karşılaştırıldı.
- Öğrenilen HMM ile 864 geliştirme koşulu, 2.592 karşılaşma ve 124.416 karar tekrar çalıştırıldı.
- Bağımsız Python denetimi, parametre sayımlarını ve 69.120 kararın iki filtredeki posterior/olabilirlik hesabını doğruladı.
- B0/B1 saldırı ve sonuç izleri önceki pilotla aynı kaldı.

## Ayrı doğrulama kayıtlarında bulgular

Tablo: her seed içinde senaryo/karşılaşma/kararlar birleştirilir; üç davranış düzeni eşit ağırlıkla ortalanır. Doğruluk/Brier/log loss yalnız bilinen A/B etiketlerinde hesaplanır; C ve kademeli geçişin belirsiz bölgesi dışarıda kalır. Aralıklar 10 seed’in eşlenik farkına ait %95 Student t aralığıdır; çoklu karşılaştırma düzeltmesi yoktur.

| Oyuncu | Ölçüt | Pilot | Öğrenilen | Fark [%95 aralık] |
|---|---|---:|---:|---:|
| AttackAware | accuracy | 81.410 | 85.129 | +3.718 [+1.950, +5.487] |
| AttackAware | brier | 0.272 | 0.216 | -0.055 [-0.070, -0.040] |
| FastConsistent | accuracy | 96.519 | 96.335 | -0.184 [-0.924, +0.555] |
| FastConsistent | brier | 0.057 | 0.057 | +0.000 [-0.006, +0.007] |
| Reference | accuracy | 91.251 | 93.608 | +2.357 [+0.869, +3.845] |
| Reference | brier | 0.130 | 0.102 | -0.028 [-0.041, -0.014] |
| SlowNoisy | accuracy | 65.871 | 68.039 | +2.168 [-2.665, +7.001] |
| SlowNoisy | brier | 0.453 | 0.455 | +0.002 [-0.036, +0.040] |

Öğrenilen model, geliştirme koşullarındaki B3−B2 ilk 12 karar farkını 72 hücrenin 6 tanesinde değiştirdi. HMM doğruluğundaki değişim, boss isabetindeki veya belleğin katkısındaki iyileşmeyle aynı şey değildir.

## Sınırlar ve sonraki adım

Bu, bilinen sentetik etiketlerle denetimli parametre kestirimidir; Baum–Welch veya insan verisiyle öğrenme değildir. Emisyonlar saldırıdan bağımsız tek matriste toplanmıştır. Tepki hızı, saldırıya göre yön değiştirme ve duvarlar gözlemleri etkiler. Model seçimi yapılmadı; öğrenilen model varsayılan oynanabilir modele otomatik geçirilmedi. Seed sayısı, eğitimden bağımsızlık ve simüle veri kısıtları sonuçlarla birlikte sunulmalıdır.

Sonraki adım: emisyonları saldırı ve tepki bağlamına göre incelemek; geliştirme verisinde ayarları sabitlemek; ardından hiç kullanılmamış seed’lerle nihai test yapmak.

Yeniden çalıştırma: Unity menüsü `Thesis/Train HMM and run development comparison`; `python Experiments/analyze_hmm_training.py RUN_DIRECTORY BASELINE_DIRECTORY`. Grafikler `figures/` klasöründe; doğrulama tablosu `validation_summary.csv`.

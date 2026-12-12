# HMM parametre eğitimi — 16 Kasım 2026

Bu aşama, simüle oyuncuların bilinen strateji etiketlerinden geçiş ve emisyon
olasılıklarını kestirir. Etiketsiz Baum–Welch eğitimi veya insan deneyi değildir.

## Çalıştırma

Unity menüsü: `Thesis/Train HMM and run development comparison`.

- Eğitim seed'leri: 201–220; B0 ve B1; dört oyuncu ailesi; Stationary ve AbruptReturn; ABA.
- Ayrı doğrulama: 301–310; B0/B1 gözlem dizileri; üç davranış düzeni; ABA/ABC.
- Etkileşimli geliştirme tekrarı: 101–103; pencere 5/10/15; B0–B3; dört aile ve üç düzen.
- Her karşılaşma 48 karar. Eğitimde karşılaşma sınırları geçiş sayılmaz.
- Laplace α=1. Başlangıç dağılımı %50/%50; sağdan başlayan senaryo modele öğretilmez.
- Tek, saldırıdan bağımsız emisyon matrisi kullanılır. Bağlama bağlı emisyon incelemesi sonraki aşamadır.
- Doğrulama nihai test değildir. Parametre veya pencere seçimi bu aşamada yapılmaz.

Çıktılar yeni `Experiments/HmmTraining/TIMESTAMP` klasörüne yazılır.
`COMPLETE.txt` yalnız eğitim, geliştirme koşusu ve Unity kontrolleri bitince oluşur.

Bağımsız denetim ve grafikler:

```powershell
python Experiments/analyze_hmm_training.py RUN_DIRECTORY Experiments/Development/20261115_020209_d20b64
python Experiments/audit_diversity.py RUN_DIRECTORY/FittedDevelopment
```

`validation_summary.csv`: seed düzeyinde eşlenik farklar ve %95 t aralıkları.
`RESULTS_TR.md`: hocaya anlatılabilecek tamamlanan işler, sonuçlar ve sınırlılıklar.
`figures/`: sunumda kullanılacak doğruluk, Brier ve sabit seçilmiş takip örneği.
PNG üretimi için sharp kurulu Node ortamında `Experiments/render_hmm_figures.cjs` kullanılır.
Aracın bağımlılığı `HMM_SHARP_MODULE` ile belirtilebilir.

## Oynanabilir sahnede model kullanımı

`BossArena` bileşenindeki `Hmm Parameters Json` alanına
`Assets/Thesis/Models/hmm_supervised_v1.json` dosyası atanabilir.
Alan boşsa önceki pilot modeli kullanır. Atanan model doğrulanır; bozuk parametre sessizce
başka modele çevrilmez. B3 belleği model dosyasının SHA256 özetiyle ayrılır; eski pilot
ödül kayıtları öğrenilmiş modele taşınmaz. Oyun CSV'sindeki `hmm_model` alanı modeli belirtir.
Model karşılaşma başında kopyalanır; çalışma sırasında dosyanın değiştirilmesi devam eden filtreyi etkilemez.

## Sunumda kullanılacak cümle

“Oyuncunun sağ/sol kaçınma eğilimini izleyen HMM'nin olasılıklarını ayrı sentetik eğitim
kayıtlarından hesapladım. Eski modelle aynı doğrulama gözlemlerinde karşılaştırdım.
Bazı oyuncu ailelerinde strateji tanıma iyileşti; her oyuncuda ve her ölçütte iyileşme yok.
Nihai bağımsız test ve insan değerlendirmesi henüz yapılmadı.”

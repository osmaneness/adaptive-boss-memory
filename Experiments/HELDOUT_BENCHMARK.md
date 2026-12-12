# Sabit ayarlı bağımsız seed testi

Bu deney, önceki geliştirme bulguları görüldükten sonra seçilen tek bir yöntemi
50 yeni seed ile değerlendirir. Ayar/model/kod/analiz dosyalarının SHA256 özetleri
çalıştırmadan önce `HeldOut/benchmark_v1/FROZEN_PROTOCOL.json` içine yazılır.
Bu yerel bir kayıt olup dışarıdan tescilli bir ön kayıt değildir.

## Ayar seçimi

Pencere 15 seçildi. Ölçüt, önceki `TimingStudy/20261116_201427/SensingDevelopment`
koşusunda B2'nin tüm oyuncu/davranış/senaryo/karşılaşmalardaki ortalama isabet oranıydı:
5 → %34,52; 10 → %35,75; 15 → %37,83. Bu seçim B3−B2 farkını büyütme ölçütüne dayanmaz.

Model, 201–220 seed'lerinden daha önce kestirilmiş HMM ile `outcome-close-v1` gözlem
kuralıdır. Son aşamada yeniden eğitimin tüm oyuncularda tutarlı ek faydası görülmediği
için önceki parametreler korundu. Bu, geliştirme sonuçları görüldükten sonra verilmiş
bir model seçimi kararıdır; geliştirmeden önce belirlenmiş bir seçim kuralı değildir.

## Sabit test

- Seed: 901–950. Önceki deney CSV'lerindeki tüm seed sütunları taranıp ayrılık kontrol edildi.
- Pencere: 15; karar bütçesi: karşılaşma başına 48.
- 4 oyuncu ailesi × 3 davranış düzeni × ABA/ABC × B0/B1/B2/B3.
- 4.800 koşul, 14.400 karşılaşma, 691.200 karar.
- Birincil: ABA üçüncü karşılaşmasının ilk 12 kararında B3−B2 isabet farkı.
- Her seed içinde 12 oyuncu/davranış koşulu eşit ağırlıkla ortalanır. Bağımsız birim 50 seed'dir.
- Ana güven aralığı: eşlenik farklar için iki taraflı %95 Student t, df=49.
- Alt sınır >0 ise birincil ortalama fayda desteği; +2 yüzde puan nokta tahmini pratik hedef olarak ayrıca raporlanır.
- İkincil ABC zarar ölçütü: aynı farkın alt %95 sınırının −2 puandan büyük olması.
- Aile kırılımları ve B0/B1 karşılaştırmaları keşifseldir; çoklu düzeltilmiş doğrulayıcı iddia yapılmaz.

Test başladığında `RUN_STARTED.json` oluşur. Aynı adla sessiz yeniden çalıştırmaya
izin verilmez. Sonuçlar görüldükten sonra bu seed'ler yeni sürüm için bağımsız test
olarak sunulmamalıdır. Bir hata veya protokol sapması olursa açıkça raporlanmalıdır.

## Çalıştırma

Hazırlık için `Experiments/freeze_heldout.py`; öncesinde Unity'den aday yapılandırma
ve runtime özeti üretilir. Donmuş klasörün üstüne yazılamaz.

Unity menüsü: `Thesis/Run frozen held-out benchmark`.
İş Editor güncellemelerinde ilerler; kodu değiştirip domain reload yapmamak gerekir.
`HeldoutBenchmark.Status`, `Completed`, `Total`, `Failure` yalnız durum kontrolü içindir.

Tamamlanınca:

```powershell
python Experiments/analyze_heldout.py Experiments/HeldOut/benchmark_v1
```

Analiz, donmuş özetleri kontrol eder; kararları akış hâlinde okuyarak izinleri,
zamanlamayı, HMM posteriorlarını, isabet geometrisini, karşılaşma toplamlarını ve
ilk karşılaşmadaki B2/B3 eşliğini bağımsız denetler. CSV'deki yuvarlama nedeniyle
geometri sınırına çok yakın durumlar ayrıca sayılır.

`RESULTS_TR.md` ana raporu; `primary_summary.csv` ana sonuçları;
`paired_seed_effects.csv` 50 eşlenik farkı; `exploratory_family_summary.csv` aile
kırılımlarını ve `figures/` sunum grafiklerini içerir. `source_snapshot/` deney
başındaki kaynakları ve analiz dosyasını saklar.

## Sınırlar

Oyuncular sentetiktir ve geliştirmedeki politika ailelerini kullanır. Bu test,
aynı ailelerde yeni rastgele dizilere genellemeyi ölçer. İnsan, yeni oyun veya yeni
strateji ailelerine genelleme kanıtı değildir. ABC, tanımlanmış dikey politika
örneğidir; genel bilinmeyen strateji tespitçisi eklenmemiştir. Oyuncu saldırıları ve
cana bağlı erken bitiş kontrollü karşılaştırmada kapalıdır.

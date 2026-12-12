# Tamamlanan geç kaçınmalar — geliştirme çalışması

## Yapılan geliştirme

Kaçınma vuruştan önce başlamışsa ve mevcut 0,2 saniyelik sonuç evresi bitmeden tamamlanmışsa, gerçekleşmiş yatay yer değiştirme HMM’ye verilebilir. Sonuç evresi sonrasındaki hareket, planlanan yön veya gerçek strateji filtreye verilmez. Hasar hâlâ vuruş anında hesaplanır. Uyarı, hasar, toparlanma ve yeni saldırı zamanları değiştirilmedi. Bu, gözlem protokolünün açık bir değişikliğidir.

- Eski gözlem penceresi + önceki öğrenilmiş HMM temel alındı.
- Yalnız yeni gözlem penceresi + eski parametreler ayrı karşılaştırıldı.
- Yeni gözlem penceresi + yeniden kestirilmiş emisyonlar karşılaştırıldı.
- Geçiş ve başlangıç dağılımları aynı kaldı; saldırıya bağlı matris bu aşamada kullanılmadı.
- Eğitim: 201–220, 46.080 karar. Geliştirme doğrulaması: 301–310, 69.120 sabit gözlem izi.
- İki etkileşimli sürüm toplam 5.184 karşılaşma ve 248.832 kararla çalıştırıldı; önceki temel sonuçlar yeniden kullanıldı.

## Gözlem kazanımı — eğitim kayıtları

| Oyuncu | Önce yön gözlendi | Sonra yön gözlendi | Ek yön gözlemi |
|---|---:|---:|---:|
| AttackAware | %84.39 | %84.93 | 62 |
| FastConsistent | %93.72 | %93.72 | 0 |
| Reference | %78.52 | %86.88 | 962 |
| SlowNoisy | %24.16 | %53.87 | 3423 |

## Aynı fiziksel izlerde HMM karşılaştırması

10 seed üzerinde eşlenik karşılaştırma. Her seed içinde üç davranış düzeni eşit ağırlıklı; yalnız bilinen A/B durumları. Belirsiz geçişler ve C doğruluk/Brier hesabında dışarıda. Fark yeni sürüm eksi eski sürüm; aralık %95 Student t. Çoklu karşılaştırma düzeltmesi yok.

| Oyuncu | Sürüm | Ölçüt | Önce | Sonra | Fark [%95 aralık] |
|---|---|---|---:|---:|---:|
| AttackAware | sensing | accuracy | 85.129 | 85.144 | +0.015 [-0.268, +0.298] |
| AttackAware | refitted | accuracy | 85.129 | 85.461 | +0.333 [-0.317, +0.982] |
| AttackAware | sensing | brier | 0.216 | 0.216 | -0.001 [-0.004, +0.003] |
| AttackAware | refitted | brier | 0.216 | 0.213 | -0.004 [-0.008, +0.000] |
| FastConsistent | sensing | accuracy | 96.335 | 96.335 | +0.000 [+0.000, +0.000] |
| FastConsistent | refitted | accuracy | 96.335 | 95.992 | -0.342 [-0.628, -0.056] |
| FastConsistent | sensing | brier | 0.057 | 0.057 | +0.000 [+0.000, +0.000] |
| FastConsistent | refitted | brier | 0.057 | 0.059 | +0.002 [+0.001, +0.002] |
| Reference | sensing | accuracy | 93.608 | 93.900 | +0.292 [-0.178, +0.763] |
| Reference | refitted | accuracy | 93.608 | 94.028 | +0.420 [-0.262, +1.102] |
| Reference | sensing | brier | 0.102 | 0.093 | -0.009 [-0.017, -0.002] |
| Reference | refitted | brier | 0.102 | 0.093 | -0.009 [-0.017, -0.001] |
| SlowNoisy | sensing | accuracy | 68.039 | 77.438 | +9.400 [+3.944, +14.855] |
| SlowNoisy | refitted | accuracy | 68.039 | 77.413 | +9.374 [+4.128, +14.621] |
| SlowNoisy | sensing | brier | 0.455 | 0.313 | -0.142 [-0.220, -0.064] |
| SlowNoisy | refitted | brier | 0.455 | 0.311 | -0.143 [-0.221, -0.066] |

Yavaş/gürültülü oyuncuda doğruluk %68,04’ten yalnız yeni gözlemle %77,44’e, yeni gözlem ve yeniden eğitimle %77,41’e çıktı. Bu koşulda kazanımın çoğu daha fazla tamamlanmış yönün gözlenmesinden geliyor. Yeniden eğitimin ek etkileri extra_refitting_effect.csv dosyasında. Hızlı oyuncuda yeniden eğitimle doğruluk %96,33’ten %95,99’a düştü; her koşulda iyileşme yok.

Belleğin boss isabetine katkısı ayrıca MEMORY_RESULTS_TR.md ve memory_macro_summary.csv dosyalarında özetlendi. Durum tanıma doğruluğu, belleğin katkısı ve toplam boss isabeti aynı ölçüt değildir.

## Denetim ve sınırlılıklar

Bağımsız Python denetimi yeni parametre sayımlarını ve üç filtrenin posteriorlarını yeniden üretti. B0/B1 için eğitim ve doğrulamadaki tüm fiziksel izler ve isabetler eski kayıtlarla aynı. Ek yönlerin vuruştan önce başlamış, vuruştan sonra ve sonuç kapanışından önce tamamlanmış kaçınmalardan geldiği doğrulandı.

301–310 seed’leri önceki geliştirmelerde incelendi; bu sonuçlar yeni bağımsız nihai test değildir. İnsan verisi yoktur. Daha fazla doğru yön gözlemek, boss isabeti veya bellek faydasının aynı ölçüde arttığını göstermez. Etkileşimli bellek etkileri memory_effect_comparison.csv dosyasında; her hücre yalnız 3 geliştirme seed’i içerir. Oynanabilir arenada ölümle erken biten karşılaşma, geç kanıt gelmeden kapanabilir; o durumda gelecekteki hareket kullanılmaz.

Sonraki adım: gelişmiş gözlem kuralıyla pencere ve model seçimini geliştirme verisinde sabitlemek; daha önce kullanılmamış seed’lerle nihai test protokolünü oluşturmak.

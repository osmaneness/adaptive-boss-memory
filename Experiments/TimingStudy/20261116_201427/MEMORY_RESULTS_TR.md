# Belleğin katkısı — ikincil geliştirme özeti

Üç seed (101–103). Her seed içinde üç davranış düzeni ve üç pencere eşit ağırlıklı ortalandı. Ölçüt üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet farkıdır. Fark, yeni gözlem yönteminin bellek katkısını ne kadar değiştirdiğidir; HMM tanıma doğruluğu değildir. Aralıklar seed düzeyinde eşlenik %95 t aralıklarıdır. Çoklu karşılaştırma düzeltmesi yoktur.

| Oyuncu | Senaryo | Sürüm | Önce bellek katkısı | Sonra | Değişim [%95 aralık], yüzde puan |
|---|---|---|---:|---:|---:|
| AttackAware | ABA | sensing | +4.01 | +3.70 | -0.31 [-1.64, +1.02] |
| AttackAware | ABA | refitted | +4.01 | +6.17 | +2.16 [-5.23, +9.55] |
| AttackAware | ABC | sensing | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| AttackAware | ABC | refitted | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| FastConsistent | ABA | sensing | +5.56 | +5.56 | +0.00 [+0.00, +0.00] |
| FastConsistent | ABA | refitted | +5.56 | +5.56 | +0.00 [+0.00, +0.00] |
| FastConsistent | ABC | sensing | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| FastConsistent | ABC | refitted | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| Reference | ABA | sensing | +7.10 | +7.41 | +0.31 [-1.02, +1.64] |
| Reference | ABA | refitted | +7.10 | +7.41 | +0.31 [-1.02, +1.64] |
| Reference | ABC | sensing | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| Reference | ABC | refitted | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| SlowNoisy | ABA | sensing | +0.00 | -0.00 | -0.00 [-4.60, +4.60] |
| SlowNoisy | ABA | refitted | +0.00 | -0.62 | -0.62 [-1.95, +0.71] |
| SlowNoisy | ABC | sensing | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |
| SlowNoisy | ABC | refitted | +0.00 | +0.00 | +0.00 [+0.00, +0.00] |

Bu ortalama farklı koşulları özetler; ayrıntılı koşul farkları memory_effect_comparison.csv dosyasında tutulur. Üç seed geniş bir genelleme için yeterli değildir. Sıfır genişlikli aralıklar popülasyon belirsizliğinin sıfır olduğunu göstermez.

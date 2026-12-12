# İkincil ölçütler — betimsel geliştirme analizi

Her seed içinde pencereler ve değişim olayları ortalanır, sonra 3 seed eşit ağırlıkla özetlenir. Pencere/olay sayısı bağımsız n sayılmaz. Bunlar birincil ilk-12-karar ölçütüne ek, keşifsel ölçütlerdir; anlamlılık veya üstünlük kararı verilmez.

| Aile | Program | Senaryo | F3 toplam isabet B3−B2 | Değişim sonrası 8 karar isabet oranı farkı |
|---|---|---|---:|---:|
| AttackAware | AbruptReturn | ABA | +0.444 | -0.0208 |
| AttackAware | AbruptReturn | ABC | +0.000 | -0.0139 |
| AttackAware | GradualSwitch | ABA | +1.667 | +0.0417 |
| AttackAware | GradualSwitch | ABC | +0.000 | +0.0278 |
| AttackAware | Stationary | ABA | +2.000 | — |
| AttackAware | Stationary | ABC | +0.000 | — |
| FastConsistent | AbruptReturn | ABA | +1.889 | +0.0046 |
| FastConsistent | AbruptReturn | ABC | -0.111 | -0.0069 |
| FastConsistent | GradualSwitch | ABA | +2.444 | +0.0093 |
| FastConsistent | GradualSwitch | ABC | -0.111 | -0.0139 |
| FastConsistent | Stationary | ABA | +2.111 | — |
| FastConsistent | Stationary | ABC | -0.111 | — |
| Reference | AbruptReturn | ABA | +0.889 | -0.0046 |
| Reference | AbruptReturn | ABC | +0.000 | +0.0069 |
| Reference | GradualSwitch | ABA | +2.222 | +0.0370 |
| Reference | GradualSwitch | ABC | +0.000 | +0.0278 |
| Reference | Stationary | ABA | +2.222 | — |
| Reference | Stationary | ABC | +0.000 | — |
| SlowNoisy | AbruptReturn | ABA | +0.000 | +0.0046 |
| SlowNoisy | AbruptReturn | ABC | +0.000 | +0.0035 |
| SlowNoisy | GradualSwitch | ABA | -0.222 | -0.0046 |
| SlowNoisy | GradualSwitch | ABC | +0.000 | +0.0069 |
| SlowNoisy | Stationary | ABA | +0.000 | — |
| SlowNoisy | Stationary | ABC | +0.000 | — |

Değişim sonrası oran farkları 0–1 ölçeğindedir; 0.01 fark 1 yüzde puandır. Savaş içi değişim tablosu üç karşılaşmadaki ilgili olayları kapsar. ABC'de görülmeyen C için bilinen strateji değişimi olayı tanımlanmaz; ABC olay ölçütü ilk iki karşılaşmanın olaylarıdır.

Negatif ve sıfır farklar da korunur. Tek bir olumlu hücre, tüm oyuncu aileleri veya strateji değişimleri için bellek avantajı olarak yorumlanamaz.

## Tanıma doğrulaması

Aşağıdaki sayılar tüm senaryo/pencere/seed olaylarının BETİMSEL sayımlarıdır; bağımsız örnek sayısı değildir. Censored olaylar paydada kalır. Gecikme boş olduğunda sıfır kabul edilmez.

| Aile | Program | Yöntem | ≤8 kararda doğrulanan / tüm olay |
|---|---|---|---:|
| AttackAware | AbruptReturn | B2_HMM | 62 / 90 |
| AttackAware | AbruptReturn | B3_HMM_Memory | 61 / 90 |
| AttackAware | GradualSwitch | B2_HMM | 33 / 45 |
| AttackAware | GradualSwitch | B3_HMM_Memory | 35 / 45 |
| FastConsistent | AbruptReturn | B2_HMM | 90 / 90 |
| FastConsistent | AbruptReturn | B3_HMM_Memory | 90 / 90 |
| FastConsistent | GradualSwitch | B2_HMM | 45 / 45 |
| FastConsistent | GradualSwitch | B3_HMM_Memory | 45 / 45 |
| Reference | AbruptReturn | B2_HMM | 75 / 90 |
| Reference | AbruptReturn | B3_HMM_Memory | 75 / 90 |
| Reference | GradualSwitch | B2_HMM | 45 / 45 |
| Reference | GradualSwitch | B3_HMM_Memory | 45 / 45 |
| SlowNoisy | AbruptReturn | B2_HMM | 44 / 90 |
| SlowNoisy | AbruptReturn | B3_HMM_Memory | 44 / 90 |
| SlowNoisy | GradualSwitch | B2_HMM | 16 / 45 |
| SlowNoisy | GradualSwitch | B3_HMM_Memory | 18 / 45 |

HMM halen elle belirlenen parametrelerle çalışır. Yavaş/geç tepkiler tamamlanmamış kaçınmalar üretebildiğinden gözlemler nötrleşir; bu koşullarda HMM eğitimi ve güven kalibrasyonu sonraki aşamada ayrıca incelenmelidir.

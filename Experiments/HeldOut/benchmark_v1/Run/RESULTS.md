# Boss deneyleri — heldout-synthetic-benchmark-v1

4800 koşul, 14400 karşılaşma, 691200 karar. Her hücrede 50 eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.

HMM durumu: Frozen learned HMM from seeds 201-220; outcome-close observations; no refit or action-conditioned emissions; untouched synthetic test seeds 901-950. Gözlem kuralı: outcome-close-v1.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.

| Oyuncu ailesi | Savaş içi değişim | ABA farkı | ABC farkı |
|---|---|---:|---:|
| Reference | Stationary | 0.090000 | 0.000000 |
| Reference | AbruptReturn | 0.086667 | 0.000000 |
| Reference | GradualSwitch | 0.088333 | 0.000000 |
| FastConsistent | Stationary | 0.093333 | -0.003333 |
| FastConsistent | AbruptReturn | 0.096667 | -0.001667 |
| FastConsistent | GradualSwitch | 0.100000 | -0.003333 |
| SlowNoisy | Stationary | 0.018333 | 0.000000 |
| SlowNoisy | AbruptReturn | 0.023333 | 0.001667 |
| SlowNoisy | GradualSwitch | 0.005000 | 0.003333 |
| AttackAware | Stationary | 0.053333 | 0.001667 |
| AttackAware | AbruptReturn | 0.058333 | 0.003333 |
| AttackAware | GradualSwitch | 0.048333 | 0.001667 |

`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.

`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.

Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.

Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.

Kural ihlali: 0. Seçim çağrısı ortalama 0.001769 ms; p95 0.002700 ms. Tam oyun döngüsünün runtime ölçümü değildir.

Kaynak SHA256: `5c684bda2523d614da9ea269b369ed05e76437276b0023475cd520b567f26a3c`.


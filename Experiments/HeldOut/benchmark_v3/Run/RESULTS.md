# Boss deneyleri — heldout-synthetic-benchmark-v3-tuned-window

3600 koşul, 10800 karşılaşma, 518400 karar. Her hücrede 50 eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.

HMM durumu: Frozen benchmark_v1 HMM; B4 window and threshold jointly selected on dev seeds 1001-1020; untouched test seeds 1201-1250. Gözlem kuralı: outcome-close-v1.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.

| Oyuncu ailesi | Savaş içi değişim | ABA farkı | ABC farkı |
|---|---|---:|---:|
| Reference | Stationary | 0.085000 | -0.006667 |
| Reference | AbruptReturn | 0.081667 | -0.006667 |
| Reference | GradualSwitch | 0.086667 | -0.006667 |
| FastConsistent | Stationary | 0.083333 | -0.008333 |
| FastConsistent | AbruptReturn | 0.085000 | -0.008333 |
| FastConsistent | GradualSwitch | 0.085000 | -0.008333 |
| SlowNoisy | Stationary | 0.008333 | -0.003333 |
| SlowNoisy | AbruptReturn | 0.001667 | -0.003333 |
| SlowNoisy | GradualSwitch | -0.005000 | -0.005000 |
| AttackAware | Stationary | 0.025000 | -0.001667 |
| AttackAware | AbruptReturn | 0.023333 | -0.001667 |
| AttackAware | GradualSwitch | 0.033333 | -0.001667 |

`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.

`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.

Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.

Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.

Kural ihlali: 0. Seçim çağrısı ortalama 0.000553 ms; p95 0.000800 ms. Tam oyun döngüsünün runtime ölçümü değildir.

Kaynak SHA256: `a252b45e34ccd5532bd0cf8ba629736aa57bf05d78b6350ab8e2b1d9c9d95728`.


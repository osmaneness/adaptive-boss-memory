# Boss deneyleri — heldout-synthetic-benchmark-v5-hard-c

2400 koşul, 7200 karşılaşma, 345600 karar. Her hücrede 50 eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.

HMM durumu: Frozen benchmark_v1 HMM; B4 window 4 / threshold 0.60 from v3; adversarial counter player D; untouched test seeds 1501-1550. Gözlem kuralı: outcome-close-v1.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.

| Oyuncu ailesi | Savaş içi değişim | ABD farkı |
|---|---|---:|
| Reference | Stationary | -0.001667 |
| Reference | AbruptReturn | 0.001667 |
| Reference | GradualSwitch | -0.006667 |
| FastConsistent | Stationary | -0.010000 |
| FastConsistent | AbruptReturn | -0.010000 |
| FastConsistent | GradualSwitch | -0.018333 |
| SlowNoisy | Stationary | -0.001667 |
| SlowNoisy | AbruptReturn | -0.010000 |
| SlowNoisy | GradualSwitch | -0.021667 |
| AttackAware | Stationary | 0.003333 |
| AttackAware | AbruptReturn | 0.005000 |
| AttackAware | GradualSwitch | -0.005000 |

`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.

`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.

Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.

Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.

Kural ihlali: 0. Seçim çağrısı ortalama 0.000542 ms; p95 0.000700 ms. Tam oyun döngüsünün runtime ölçümü değildir.

Kaynak SHA256: `949c7c9d25d3b3feb292d1d00f704429eba1340a6e36fa44edf70b0860b6c1af`.


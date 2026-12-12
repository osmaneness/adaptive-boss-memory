# Boss deneyleri — heldout-synthetic-benchmark-v2-window-oracle

7200 koşul, 21600 karşılaşma, 1036800 karar. Her hücrede 50 eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.

HMM durumu: Frozen benchmark_v1 HMM (fitted on seeds 201-220); B4 window selected on dev seeds 1001-1020; untouched test seeds 1101-1150. Gözlem kuralı: outcome-close-v1.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.

| Oyuncu ailesi | Savaş içi değişim | ABA farkı | ABC farkı |
|---|---|---:|---:|
| Reference | Stationary | 0.081667 | 0.000000 |
| Reference | AbruptReturn | 0.078333 | 0.000000 |
| Reference | GradualSwitch | 0.083333 | 0.000000 |
| FastConsistent | Stationary | 0.100000 | -0.003333 |
| FastConsistent | AbruptReturn | 0.093333 | -0.003333 |
| FastConsistent | GradualSwitch | 0.101667 | -0.005000 |
| SlowNoisy | Stationary | 0.016667 | 0.000000 |
| SlowNoisy | AbruptReturn | 0.008333 | 0.000000 |
| SlowNoisy | GradualSwitch | 0.003333 | 0.000000 |
| AttackAware | Stationary | 0.053333 | 0.001667 |
| AttackAware | AbruptReturn | 0.043333 | 0.000000 |
| AttackAware | GradualSwitch | 0.041667 | 0.001667 |

`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.

`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.

Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.

Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.

Kural ihlali: 0. Seçim çağrısı ortalama 0.000462 ms; p95 0.000700 ms. Tam oyun döngüsünün runtime ölçümü değildir.

Kaynak SHA256: `121612e63d207e4dcaf18e37968d540afa06895d21c891a252dac3d41055520d`.


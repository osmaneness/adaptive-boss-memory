# Oyuncu çeşitliliği — geliştirme pilota ait sonuçlar

864 koşul, 2592 karşılaşma, 124416 karar. Her hücrede 3 eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.

HMM elle belirlenmiş pilot değerlerle çalışır; eğitilmedi. Sonuçlar ana deney değildir. Eski 72 koşul Reference/Stationary alt kümesinde korunur. Diğer aileler ve değişim programları ayrı faktörlerdir.

Birincil pilot ölçüt: üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.

| Oyuncu ailesi | Savaş içi değişim | ABA farkı | ABC farkı |
|---|---|---:|---:|
| Reference | Stationary | 0.074074 | 0.000000 |
| Reference | AbruptReturn | 0.074074 | 0.000000 |
| Reference | GradualSwitch | 0.074074 | 0.000000 |
| FastConsistent | Stationary | 0.055556 | 0.000000 |
| FastConsistent | AbruptReturn | 0.055556 | 0.000000 |
| FastConsistent | GradualSwitch | 0.055556 | 0.000000 |
| SlowNoisy | Stationary | -0.018519 | 0.000000 |
| SlowNoisy | AbruptReturn | -0.009259 | 0.000000 |
| SlowNoisy | GradualSwitch | 0.027778 | 0.000000 |
| AttackAware | Stationary | 0.046296 | 0.000000 |
| AttackAware | AbruptReturn | 0.018519 | 0.000000 |
| AttackAware | GradualSwitch | 0.046296 | 0.000000 |

`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.

`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.

Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.

Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.

Kural ihlali: 0. Seçim çağrısı ortalama 0.001607 ms; p95 0.002500 ms. Tam oyun döngüsünün runtime ölçümü değildir.

Kaynak SHA256: `16040ba0c8b5ab87dc87a9aaff89ab07756885809163a8ceadfdc636d6e8a899`.


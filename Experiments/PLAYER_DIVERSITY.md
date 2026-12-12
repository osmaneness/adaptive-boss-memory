# Oyuncu çeşitliliği geliştirme protokolü — v2

`BossArena_BatchTest` sahnesi aynı projede korunur. Varsayılan deney:
4 oyuncu ailesi × 3 savaş içi değişim programı × 3 pencere × 2 senaryo ×
3 seed × 4 boss yöntemi = 864 koşul, 2.592 karşılaşma, 124.416 karar.
Seed'ler 101/102/103, pencereler 5/10/15; bunlar geliştirme verisidir.
Yeni çıktı klasörleri eski 72 koşullu pilotun üzerine yazılmaz.

| Aile | Baskın / diğer / kaçınmama tercihi | Bağımsız kaçırılan tepki | Temel tepki gecikmesi |
|---|---|---|---|
| Reference | %80 / %13 / %7 | %6 | 0,16–0,62 saniye |
| FastConsistent | %90 / %6 / %4 | %2 | 0,10–0,35 saniye |
| SlowNoisy | %62 / %23 / %15 | %15 | 0,42–0,90 saniye |
| AttackAware | %72 / %18 / %10 | %5 | 0,20–0,55 saniye |

Yön tercihi sonrasında bağımsız tepki kaçırma uygulanır; tablodaki yüzdeler nihai
gözlem dağılımı değildir. Alan saldırısına +0,04 saniye, sağ/sol hedefli saldırıya
−0,02 saniye tepki farkı uygulanır. AttackAware, tercih ettiği yöne kilitlenen
sağ/sol saldırıyı gördüğünde %35 olasılıkla yönünü tersine çevirir. Boss'un HMM
durumuna, seçim puanlarına veya gelecekteki sonuca erişmez.

ABC senaryosunun üçüncü karşılaşmasındaki C, bütün ailelerde %80 dikey / %10 sağ /
%10 sol tercih kullanır. Ailenin tepki gecikmesi, tepki kaçırması ve varsa görünen
saldırıya tepkisi geçerlidir. C, iki durumlu HMM için görülmeyen bir politika olarak
etiketlenir; yeni bir HMM durumu yaratılmaz.

## Savaş içi değişim

- Stationary: karşılaşma boyunca aynı temel A/B eğilimi.
- AbruptReturn: 48 kararda 1–16 temel eğilim, 17–32 ters eğilim,
  33–48 yeniden temel eğilim. Karşılaşma sırası ayrıca ABA/ABC olarak sürer.
- GradualSwitch: başlangıçta temel eğilim, karşılaşmanın %25–%75 aralığında
  ters eğilime doğrusal karışım geçişi, sonunda ters eğilim. Her kararda gizli
  politika bileşeni bu karışımdan örneklenir. Geçiş sonundaki ters eğilim nedeniyle
  bu koşul saf ABA dönüşü olarak yorumlanmaz; dıştaki ABA yalnızca başlangıç
  profillerinin sırasını belirtir.

Karışım oranı ≤%20 ise temel eğilim, ≥%80 ise ters eğilim bilinen profil olarak
değerlendirilir. Aradaki bölge `truth_kind=mixed` olur ve kesin etiketli HMM
doğruluğundan çıkarılır. Bu eşikler protokol tercihidir; veriden öğrenilmemiştir.
C'nin etiketleri bu programlardan etkilenmez. AttackAware için bilinen etiket
temel oyuncu eğilimini temsil eder; saldırıya koşullu gerçekleşmiş yön dağılımının
aynı oranda kalacağı iddia edilmez. Bu aile HMM'nin saldırıdan bağımsız emisyon
varsayımını özellikle zorlar.

## Ek kayıtlar ve ölçütler

Karar CSV'sine family/schedule/truth_kind, planlanan kaçınma vektörü, tepki
gecikmesi, kademeli karışım ve saldırı tepkisinden önceki sağ tercih olasılığı eklendi.
Gerçek gözlem hâlâ yalnızca isabet çözülmeden önce tamamlanmış gerçek kaçınmadır.
Geç veya duvar nedeniyle engellenmiş kaçınma gelecekteki HMM kararına sızmaz.

`adaptation_events.csv`: bilinen strateji değişiminden sonraki en çok 8 kararı
izler. Tanıma gecikmesi, doğru yeni profile ≥%80 güvenle üç ardışık karar sonunda
ulaşılan karar sayısıdır. Ulaşılamazsa censored=1 ve gecikme boş tutulur. Bu
başarısız olaylar başarı oranının paydasında kalmalıdır. Kademeli programdaki
olay, ≥%80 yeni karışım bölgesine giriştir; ani gerçek değişim zamanı değildir.
Bu ölçüt ödül toparlanma gecikmesinden farklıdır. Aile/senaryo/method başına
çok sayıda olay aynı seed içinde bulunduğundan bağımsız tekrar olarak sayılmaz.

`fights.csv` ve `condition_summary.csv`, belirsiz bölgedeki bellek çağrılarını
`mixed_recalls` olarak ayrı tutar. Bilinmeyen C'de çağrı yanlış hatırlama vekiline
girer; karışım bölgesindeki çağrılar otomatik olarak yanlış sayılmaz.

`paired_effects.csv`: her aile/program/senaryo/pencere için üçüncü karşılaşmanın
ilk 12 kararında eşlenik B3−B2 isabet oranı ve seed düzeyinde %95 t aralığı.
Bu başlangıç ölçütü savaş ortasındaki değişimi tek başına değerlendirmez;
bu nedenle değişim olayları ayrıca kaydedilir. `RESULTS.md` tüm pencerelerin
eşit ağırlıklı betimsel ortalamasını gösterir. Pencereler ve aileler bağımsız
seed sayısını artırmaz. Çoklu karşılaştırmalarda anlamlılık kararı verilmez.

HMM ve boss öğrenme ayarları bu aşamada değiştirilmedi. Eğitim verisiyle HMM
kestirimi, hiperparametre seçimi ve bağımsız test seed'leri sonraki aşamadır.
Bu oyuncular gerçek insan davranışının doğrulanmış modeli değildir.

Doğrulama menüsü: `Thesis > Validate player diversity`; önceki çekirdek ve
deney doğrulamaları da korunur. Aynı seed/fight/decision/channel anahtarları
kullanılır; politika ve yöntemlerin rastgele örnek tüketim sırası eşleşmeyi bozmaz.

## Tamamlanan geliştirme koşusu

`Development/20261115_020209_d20b64`: 864 koşul, 2.592 karşılaşma,
124.416 karar ve 2.160 değişim olayı. Kural ihlali ve oyun konsolu hatası yok.
Bağımsız dışa aktarım denetimi geçti; önceki Reference/Stationary pilotunun
10.368 kararındaki saldırı, isabet, gözlem, posterior ve çözüm konumu aynen korundu.

İlk 12 kararda B3−B2 ABA farkı, üç pencerenin betimsel ortalamasında:
Reference +7,41 yüzde puan, FastConsistent +5,56 yüzde puan,
SlowNoisy 0; AttackAware programına göre +0,93 ile +3,70 yüzde puan arası.
Bu özet pencereler üzerinden bir anlamlılık testi değildir. İlk 12 karar,
orta bölümdeki strateji değişimlerinin etkisini tek başına göstermez.

Bu nedenle ikincil ölçütler de kaydedildi: AttackAware/AbruptReturn/ABA'da,
savaş içi değişimden sonraki en çok 8 kararın isabet oranında B3−B2 farkı
yaklaşık −2,08 yüzde puandır. SlowNoisy/GradualSwitch/ABA'da üçüncü savaşın
toplam isabet farkı yaklaşık −0,22'dir. Belleğin katkısı bu pilotta koşula bağlıdır.

`RESULTS.md` birincil geliştirme ölçütünü, `SECONDARY_RESULTS.md` tüm savaş
ve değişim sonrası ölçütleri içerir. Ham olaylar, sansürlü tanıma sonuçları ve
eşlenik seed özetleri sonuç klasöründe saklanır. HMM henüz eğitilmemiştir.

Tekrar denetlemek ve ikincil analizi üretmek için proje kökünden:

```powershell
python Experiments/audit_diversity.py Experiments/Development/20261115_020209_d20b64 Experiments/Development/20261115_015125_75aa5c
python Experiments/analyze_diversity.py Experiments/Development/20261115_020209_d20b64
```

Audit aracının ikinci klasör argümanı isteğe bağlı eski referans koşusudur.
Güncel kod özetiyle eşleşme arandığından ileride kaynak kod değiştirildiğinde,
eski sonuçları güncel kaynakla eşleşiyor gibi doğrulamak yerine uyarı verir.

# Saldırı bağlamı ve gözlem eksikliği — geliştirme çalışması

## Tamamlanan işler

- Önceki 46.080 eğitim kararında nötr gözlemler oyuncu ailesi, saldırı ve tamamlanma zamanına göre incelendi.
- Saldırıya bağlı beş emisyon matrisi eklendi. Geçiş ve başlangıç olasılıkları önceki modelle aynı kaldı.
- Hücreler, eğitimden kestirilmiş ortak emisyona önceden sabitlenen 30 gözlem ağırlığıyla yaklaştırıldı.
- Modele yalnız tamamlanan saldırının türü ve gözlenen kaçınma yönü giriyor. Gerçek strateji, oyuncu ailesi, planlanan hareket, tepki gecikmesi veya ödül filtre girdisi değil.
- 69.120 aynı doğrulama gözleminde ortak ve saldırıya bağlı filtre karşılaştırıldı. Ardından 2.592 geliştirme karşılaşması / 124.416 karar işlendi.
- Bağımsız denetim parametreleri ve iki filtrenin tüm posteriorlarını yeniden üretti; B0/B1 dövüş izleri değişmedi.

## Nötr gözlemler

Nötr gözlem, savunmacı strateji veya kaçınma istememe anlamına gelmez. Zamanında tamamlanmayan yatay kaçınmalar da nötrdür. Aşağıdaki ayrım yalnız simülasyon tanısıdır; planlanan hareket filtreye verilmez. Saldırı türleri oyuncu konumu ve politika tarafından seçildiğinden oranlar nedensel etki kanıtı değildir.

| Oyuncu | Yatay tamamlandı | Yatay tepki planlanmadı | Darbeye yetişmedi | Tamamlandı, yatay yer değiştirme yok |
|---|---:|---:|---:|---:|
| AttackAware | 84.39% | 15.07% | 0.54% | 0.00% |
| FastConsistent | 93.72% | 6.28% | 0.00% | 0.00% |
| Reference | 78.52% | 13.12% | 8.35% | 0.00% |
| SlowNoisy | 24.16% | 28.09% | 47.75% | 0.00% |

## Eşlenik filtre sonuçları

10 seed; her seed içinde üç davranış düzeni eşit ağırlıklı. Bilinen A/B etiketleri; belirsiz geçiş ve C doğruluk/Brier hesabında yok. Fark saldırıya bağlı model eksi ortak modeldir. %95 Student t aralıkları keşifseldir; çoklu karşılaştırma düzeltmesi yoktur.

| Oyuncu | Ölçüt | Ortak | Saldırıya bağlı | Fark [%95 aralık] |
|---|---|---:|---:|---:|
| AttackAware | accuracy | 85.129 | 85.213 | +0.085 [-0.966, +1.135] |
| AttackAware | brier | 0.216 | 0.212 | -0.004 [-0.010, +0.001] |
| AttackAware | detected_within8 | 62.500 | 66.750 | +4.250 [+0.668, +7.832] |
| FastConsistent | accuracy | 96.335 | 96.097 | -0.237 [-0.454, -0.021] |
| FastConsistent | brier | 0.057 | 0.058 | +0.001 [-0.000, +0.001] |
| FastConsistent | detected_within8 | 92.000 | 92.750 | +0.750 [-0.457, +1.957] |
| Reference | accuracy | 93.608 | 93.312 | -0.296 [-0.723, +0.131] |
| Reference | brier | 0.102 | 0.104 | +0.002 [-0.001, +0.004] |
| Reference | detected_within8 | 79.000 | 83.750 | +4.750 [-5.241, +14.741] |
| SlowNoisy | accuracy | 68.039 | 66.976 | -1.062 [-1.962, -0.163] |
| SlowNoisy | brier | 0.455 | 0.462 | +0.007 [-0.002, +0.017] |
| SlowNoisy | detected_within8 | 38.750 | 37.000 | -1.750 [-7.217, +3.717] |

Genel doğruluk artışı görülmedi: AttackAware yaklaşık +0,08, FastConsistent −0,24, Reference −0,30 ve SlowNoisy −1,06 yüzde puan değişti. Saldırı bağlamı, zamanında tamamlanmayan gözlemlerin eksikliğini gidermedi. AttackAware değişim tanıma oranındaki artış ikincil ve keşifsel bir bulgudur.

Değişim tanıma: değişimden sonraki en çok 8 kararda %80 güvenle 3 ardışık doğru tahmin. Tanınmayanlar sıfır olarak tutuldu. Kademeli düzende bilinen bölgeye giriş, ani düzende gerçek etiket değişimi ölçülür; bunlar aynı olay türü değildir.

B3−B2 ilk 12 karar bellek etkisi 72 geliştirme hücresinin 6 tanesinde değişti. Ayrıntılar changed_memory_effects.csv dosyasında; her hücre yalnız 3 seed içerir. HMM doğruluğu ve boss isabeti ayrı ölçütlerdir.

## Yorum sınırı ve sonraki adım

301–310 doğrulama seed’leri önceki aşamada incelendi. Bu çalışma geliştirme karşılaştırmasıdır; yeni bağımsız nihai test değildir. Ayarlar bu sonuçlara göre seçilmedi ve yeni model varsayılan sahneye atanmadı. Saldırıya göre emisyon, oyuncu hızına bağlı eksik gözlemi tek başına çözmeyebilir. İnsan verisi veya genel başarı kanıtı yoktur. Sonraki adım eksik/zamanına yetişmeyen gözlemleri açıkça modellemek ve nihai testten önce protokolü sabitlemektir.

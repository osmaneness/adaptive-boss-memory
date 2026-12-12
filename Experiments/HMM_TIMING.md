# Sonuç evresi bitmeden tamamlanan kaçınmalar

Bu sürüm, vuruştan önce başlayan ama vuruş anında henüz tamamlanmamış bir kaçınmanın,
mevcut 0,2 saniyelik sonuç evresi içinde tamamlanması hâlinde gerçekleşen yönünü gözler.
Planlanan yönü veya oyuncunun gizli stratejisini çıkarıma vermez. Vuruştan sonra başlayan
veya sonuç evresinden sonra tamamlanan kaçınmalar ek kanıt oluşturmaz.

Hasar vuruş anında hesaplanır. Uyarı, hasar geometrisi, kaçınma süresi, toparlanma,
saldırı beklemeleri ve karar bütçesi aynı kalır. Bir sonraki saldırı seçilmeden önce
elde edilen gerçek hareket kullanılır. Erken ölümde karşılaşma gözlem gelmeden kapanırsa
gelecekteki hareket kullanılmaz.

## Model ve tekrar çalıştırma

- `HmmParameters.observationPolicy`: `impact-v1` önceki kural; `outcome-close-v1` yeni kural.
- Eski JSON dosyalarında alan yoksa önceki kural kullanılır.
- `BossCombatRules.AcceptCompletedDodge` zaman sınırlarını ortaklaştırır.
- `BossArena` ve `BossExperiment` aynı geç tamamlanma kuralını kullanır.
- Simülasyon CSV'si gözlem zamanını, kuralı ve vuruş anındaki yönü ayrıca kaydeder.
- Oyunun CSV'si gözlem ve öğrenme güncelleme zamanını kaydeder.
- Boş isteğe bağlı emisyon matrisi, Unity'nin JSON'daki `[]` gösterimiyle de okunabilir.

Unity menüsü: `Thesis/Study completed late dodge observations`.

```powershell
python Experiments/analyze_hmm_timing.py TIMING_RUN
python Experiments/audit_diversity.py TIMING_RUN/SensingDevelopment
python Experiments/audit_diversity.py TIMING_RUN/RefittedDevelopment
```

Eğitim: 201–220. İncelenmiş geliştirme doğrulaması: 301–310. Etkileşimli geliştirme:
101–103, pencere 5/10/15, dört oyuncu ailesi, üç davranış düzeni, ABA/ABC ve B0–B3.
Üç karşılaştırma: eski kural + önceki öğrenilmiş HMM; yeni kural + aynı parametreler;
yeni kural + yeniden kestirilmiş emisyonlar. Böylece gözlem ve yeniden eğitimin etkisi
ayrı ölçülür. Saldırıya bağlı emisyon bu aşamada kullanılmaz.

İsteğe bağlı model dosyaları:

- `Assets/Thesis/Models/hmm_outcome_close_old_emission_v1.json`
- `Assets/Thesis/Models/hmm_outcome_close_refitted_v1.json`

Dosyayı `BossArena` bileşenindeki `Hmm Parameters Json` alanına atamak yeterli.
Model dosyasının özeti B3 bellek yolunu ayırır. Varsayılan sahne modeli değiştirilmedi.

## Sunumda anlatım

“Önceki analizde yavaş oyuncunun kaçınmaları vuruşa yetişmediği için yön bilgisinin
kaybolduğunu gördüm. Sonuç evresi bitmeden gerçekten tamamlanan hareketleri kaydeden
bir gözlem kuralı ekledim. Saldırı sürelerini ve hasar hesabını değiştirmedim. Aynı fiziksel
kayıtlarda yalnız gözlem kuralını ve ardından yeniden eğitimi ayrı ayrı karşılaştırdım.
Yavaş oyuncuda strateji tanıma iyileşti; artışın büyük bölümü ek gözlemlerden geldi.
Bu sonuçlar geliştirme bulgusu; nihai test henüz yapılmadı.”

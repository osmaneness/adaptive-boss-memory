# Saldırı bağlamı ve eksik gözlem incelemesi

Bu aşamada `HmmParameters.actionEmission` alanına beş saldırı için ayrı 2×3 emisyon
matrisi eklendi. Alan boşsa eski filtre aynı hesapları yapar. Alan doluysa
`StrategyFilter.Observe(direction, action)` tamamlanan saldırının türünü zorunlu tutar.
`BossLearning.Complete` aynı tamamlanan saldırıyı filtreye geçirir; karar seçimi
gelecekteki gözlem, ödül veya gerçek strateji etiketine erişmez.

## Tekrar çalıştırma

Unity menüsü: `Thesis/Study attack-conditioned HMM`.

Eğitim: önceki denetlenmiş `Experiments/HmmTraining/20261116_195525` koşusunun
201–220 seed'leri. Yeni emisyonlar hücre sayımlarından hesaplanır; her saldırı/durum
satırı, ortak modelin emisyonuna 30 gözlem ağırlığıyla yaklaştırılır. Bu ağırlık
doğrulama sonucuna göre aranmadı. Geçiş ve başlangıç dağılımı değişmedi.

Doğrulama: 301–310 seed'leri; dört aile, üç davranış düzeni, ABA/ABC, B0/B1 ile
üretilen aynı 69.120 gözlem. Bu seed'ler önceki aşamada incelendiği için sonuçlar
geliştirme karşılaştırmasıdır. Nihai test veya bağımsız doğrulama tekrarı sayılmaz.

Etkileşimli karşılaştırma: 101–103 seed'leri, 5/10/15 pencereleri, B0–B3 ile
864 koşul / 2.592 karşılaşma / 124.416 karar. Her iki HMM yöntemi aynı modeli
kullanır; bellek B2/B3 arasındaki tek fark olarak kalır.

```powershell
python Experiments/analyze_hmm_context.py CONTEXT_RUN Experiments/HmmTraining/20261116_195525
python Experiments/audit_diversity.py CONTEXT_RUN/ContextDevelopment
```

Sonuçlar yeni `Experiments/ContextStudy/TIMESTAMP` klasörüne yazılır.
`RESULTS_TR.md` ilerleme notunu; `paired_summary.csv` seed düzeyinde eşlenik
sonuçları; `observation_reasons.csv` nötr gözlemlerin simülasyondaki nedenlerini
ve `figures/` sunum grafiklerini içerir.

`Assets/Thesis/Models/hmm_action_conditioned_v1.json` oynanabilir arenaya isteğe
bağlı atanabilir. Model farklı bir bellek dosyası kullanır. Varsayılan sahne modeli
değiştirilmedi; yeni sürüm genel üstünlük göstermedi.

## Bu aşamada bulunan sorun

Yavaş/gürültülü oyuncuda eğitim kararlarının %47,75'inde yatay kaçınma darbe anına
yetişmiyor; %28,09'unda yatay tepki planlanmıyor. Dolayısıyla %75,84 nötr oranı tek
bir davranışın göstergesi değildir. Planlanan hareket yalnız tanısal analizde
kullanıldı; HMM girdisine eklenmedi. Saldırı türünü modellemek bu eksik gözlem
sorununu tek başına çözmedi. Gözlemsel saldırı oranları nedensel etki ölçümü değildir.

## Hocaya anlatım

“Modelin hatasını oyuncu türü ve saldırı bazında inceledim. Yavaş oyuncuda kaçınma
tamamlanmadan saldırı sonucu oluştuğu için çok sayıda nötr gözlem geldiğini gördüm.
Saldırı türünü kullanan bir HMM sürümü geliştirdim ve aynı kayıtlarda karşılaştırdım.
Genel iyileşme çıkmadı; bunu olumsuz bulgu olarak kaydettim. Sonraki geliştirme,
zamanında tamamlanmayan gözlemlerin açıkça ele alınması olacak.”

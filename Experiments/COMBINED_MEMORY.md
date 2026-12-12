# Birleşik boss: saldırı belleği × savunma belleği (tasarım) - 12 Aralık 2026

## Soru

Aynı sentetik oyuncuya karşı boss hem saldırır hem savunur. Oyuncunun tek bir gizli tarzı vardır:
A = sağa kaçan + üstüne gelen, B = sola kaçan + temkinli/önden nişan alan. Karşılaşma sırası A→B→A, A→B→C, A→B→D.
Program (Stationary/AbruptReturn/GradualSwitch) içindeki tarz değişimi iki katmanda aynı anda olur
(aynı gürültü kanalı: `Noise(seed, fight, i, 5)`). Her turda önce boss saldırır (karar i), sonra oyuncu saldırır (savunma i).

C: saldırıda %80 dikey kaçan, savunmada her saldırıda rastgele A/B davranan görülmemiş oyuncu.
D: saldırıda A'nın sağa kaçma alışkanlığını taklit edip boss'u tuzağa düşüren oyuncu (v5); savunmada A gibi davranır,
yani iki katmanda da A'ya benzer ama saldırıda A'nın tersine kaçar.

## Hücreler

| Kod | Saldırı | Savunma | Not |
|---|---|---|---|
| B2·D2 | HMM, belleksiz | öğrenen + HMM, belleksiz | bellek yok |
| B2·D4 | HMM, belleksiz | oyuncuya özgü tek bellek | yalnız savunma hatırlar |
| B3·D2 | HMM + tarza özgü bellek | belleksiz | yalnız saldırı hatırlar |
| B3·D4 | HMM + tarza özgü bellek | tek bellek | tam bellekli boss |
| B3S·D4 | B3, HMM ayrıca savunma ipuçlarını görür | tek bellek | paylaşılan tanıma (yeni) |

Savunmada D4'ün seçilmesi defense_v1 sonucuna dayanır (seçim sonrası; bu test yeni seed'lerle ayrıca dondurulur).

## Önemli tasarım gerçeği

Katmanlar fiziksel olarak etkileşmez (iki ayrı karar katmanı, ortak oyuncu). Bu yüzden ilk dört hücrede
saldırı sonucu yalnız saldırı yöntemine, savunma sonucu yalnız savunma yöntemine bağlıdır; bileşik puanda etkileşim
tanım gereği sıfırdır ve test edilmez. 2×2 tablo, tam bellekli boss'un toplam kazancını ortak bir oyuncu üzerinde
göstermek için raporlanır. Bilimsel olarak yeni soru B3S'dir.

## Paylaşılan tanıma (B3S)

Savunma i bittikten sonra oyuncunun savunma ipucu (+1 A gibi, −1 B gibi, 0 nötr) saldırı HMM'ine ek gözlem olarak verilir
ve yönlü kanıt kuyruğuna eklenir; karar i+1'den önce. Ödül penceresine ve bellek yazımına girmez. HMM, saldırı kaçışları
için uydurulmuş parametreleri savunma ipuçlarında da kullanır (uydurulmadı; sınırlılık). Gözlem sayısı iki katına çıktığı
için HMM'in tur başına geçiş olasılığı fiilen artar.

## Ölçütler (3. karşılaşma, ilk 12 tur)

- Saldırı isabet oranı; savunma ortalama ödülü; bileşik puan = (isabet + ödül) / 2.
- Birincil X1: A→B→A'da saldırı isabeti B3S − B3 (B3·D4 hücresi), alt sınır > 0 ise paylaşılan tanıma dönüşte kazandırır.
- Zarar: A→B→C ve A→B→D'de B3S − B2 saldırı isabeti, alt sınır > −2 puan.
- İkincil, betimsel: A→B→A'da tam bellekli boss B3·D4 − B2·D2 bileşik puan; saldırı ve savunma belleğinin ana etkileri.
- 50 seed; aile × program her seed içinde eşit ağırlıklı; iki yönlü %95 t.

Seed'ler: geliştirme 2201–2210, test 2301–2350.

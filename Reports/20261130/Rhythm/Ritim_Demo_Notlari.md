# Ritime göre önlem - kısa demo

“Bir önceki sürümde boss, saldırı başladıktan sonra savunma seçiyordu. Bu sürümde
gördüğü saldırıların aralıklarından ritim tahmini de yapıyor. Yeterli ve tutarlı
gözlem varsa, saldırı başlamadan önce mesafe açabiliyor.”

## Gösterim

1. BossArena sahnesinde Play. F5 savunma öğrenmesi açık kalsın.
2. F6 ile otomatik oyuncu; yakın saldırı tarzı ve düzenli ritim kullan.
3. F9 önlemesi açıkken yaklaşık altı saldırı (15-20 sn) gözlemlemesini bekle.
   Sağ panelde öğrenilen aralığı ve önlem sayısını göster.
4. F9 ile yalnız önlem katmanını kapat/aç. Tepkisel savunma öğrenmesi açık kalır.
   Aynı karşılaşmada değişen sayaçları bağımsız deney gibi sunma; rapordaki
   ayrı koşuların sonuçlarını kullan.
5. F10 ile ritmi değiştir. Eski tahminin boşa çıkabildiğini ve yeni aralık için
   tekrar gözlem gerektiğini göster. F10 tekrar basılırsa düzensiz ritme geçilir.

## Sorulabilecekler

“Geleceği biliyor mu?” Hayır. Tahminci yalnız gözlenen saldırı zamanlarını alır.
Oyuncunun tuşlarına, gelecekteki saldırısına veya demo takvimine erişmez.

“Tamamen öğrenilmiş mi?” Saldırı aralığı gözlemden kestirilir. Yeterli veri,
tutarlılık, önlem penceresi ve hareket kuralları tasarım eşikleridir. Savunma
seçiminin UCB ödül öğrenmesi önceki katmandan devam eder.

“Zamanında tahmin kaçınma başarısı mı?” Hayır. Tahmin zamanı ile gerçek hasar
ayrı ölçülür. Bir tahmin zamanında olsa bile boss hasar alabilir.

“Bellek neyi saklıyor?” Savunma ödül istatistikleri karşılaşmalar arasında
saklanır. Ritim zamanları bu sürümde her karşılaşmada yeniden öğrenilir.

“Bu yeterli kanıt mı?” Altı koşullu küçük canlı pilot ve çekirdek kontrolleri var.
Bağımsız tekrarlı deneyler ve insan oyuncu değerlendirmesi henüz tamamlanmadı.

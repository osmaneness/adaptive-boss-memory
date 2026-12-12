# Hocaya örüntü öğrenmesini anlatma

“Oyuncunun ne sıklıkla saldırdığını öğrenmenin yanına, hangi hareketten sonra
hangi hareketi yaptığını öğrenen bir olay dizisi modeli ekledim. Yaklaşma,
saldırı ve tamamlanmış kaçınmaları sırayla kaydediyor. İki yakın saldırıdan sonra
sağa kaçınma tekrarlanıyorsa, yeterli gözlemden sonra o çıkışı hedefleyebiliyor.”

## Canlı gösterim

1. BossArena sahnesi, Play. F12 ile kombo oyuncusunu aç.
   Raporun saldırı pilotunu göstermek için temel yöntem F1, F5 savunma kapalı,
   F9 ritim kapalı kullanılabilir. Böylece yeni saldırı katmanı ayrı görülür.
2. İlk soğuk aşamada modelin çekimser kaldığını göster. Soldaki örüntü panelini izle.
3. En az 6 aynı bağlamı görmesini bekle. F11 ile yalnız öğrenilen karşı hamleyi
   aç/kapat. Açıkken uygun ve hazır yön saldırısı kullanılabilir.
4. P ile koşullu sağ/sol tarzına geç. İki yakın saldırı ve atış-yakın saldırı
   bağlamlarını ayırt etmesini göster. Her bağlam için tekrar gerektiğini belirt.
5. N ile örüntü belleğini sakla; yeni karşılaşmada eski karşılaşma sayısını göster.
   R kaydetmeden yeniden başlatır. F8 eski dosyaları silmeden yeni profil açar.

## Sorulara kısa cevaplar

“Hazır kombo tablosu mu?” Olay adları ve saldırı mekanikleri tanımlı; hangi diziden
sonra hangi olay geldiği hazır verilmedi. Bağlama göre sayımlar gözlemlerle güncellenir.

“Gelecek hareketi görüyor mu?” Tahminci yalnız görünür olayları alır. Kaçınma yönü
fiziksel hareket tamamlandıktan sonra gözlenir. Botun planladığı yön modele verilmez.

“HMM nerede?” HMM kaçınma eğilimi ve temel saldırı seçimi katmanında duruyor.
Yeni değişken dereceli olay modeli ek bir oyuncu modelidir. Canlı pilotta bu
katmanı ayırmak için temel saldırıyı B0 tuttum; tam B3 değerlendirmesi sonraki iş.

“Başarı ne demek?” Olay dizisi tahmini, karşı hamlenin temel seçimi değiştirmesi,
fiziksel isabet ve oyun kazanma farklı ölçütler. Birini diğerinin kanıtı saymıyorum.

“Neden bazı durumlarda hiçbir şey yapmıyor?” Yeterli tekrar, tutarlılık, güncel
bağlam veya hazır saldırı yoksa çekimser kalıyor; temel yöntem devam ediyor.

“Proje bitti mi?” Oynanabilir prototip ilerledi. Tam sistemin tekrarlı, eşlenik
deneyleri, daha çeşitli örüntüler ve insan değerlendirmesi henüz tamamlanmadı.

“Koşullu tarzda isabet neden artmadı?” Model kaçınma yönlerini öğrendi; fakat
boss seçim anında oyuncunun sıradaki yakın saldırısını tahmin ediyordu. Bu sürüm
henüz iki adım ileri bakmadığı için sonraki kaçınmayı o karar anında hedeflemedi.
Öğrenme, doğru zamanlama ve fiziksel isabeti ayrı değerlendirmek gerekiyor.

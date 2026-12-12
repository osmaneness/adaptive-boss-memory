# Dondurulmuş ayarlarla bağımsız seed testi

Bu çalışma sentetik oyuncular üzerindedir. Kullanılmamış 901–950 seed’leri testten önce ayrıldı; protokol/model/kod/analiz özeti çalıştırmadan önce kaydedildi. Bu kayıt yereldir; dışarıdan tescilli bir ön kayıt değildir. Ayar seçimi önceki geliştirme sonuçları görüldükten sonra yapıldı.

## Sabit ayarlar ve kapsam

- Pencere 15. Sonuç evresi bitmeden tamamlanan, vuruştan önce başlamış kaçınmalar gözlenir.
- Önceki öğrenilmiş HMM parametreleri kullanıldı; yeniden eğitim veya saldırıya bağlı emisyon yok.
- B0/B1/B2/B3, dört oyuncu ailesi, üç davranış düzeni, ABA/ABC, 50 eşlenik seed.
- 4.800 koşul; 14.400 karşılaşma; 691.200 karar. Canla erken bitiş ve oyuncu saldırıları kontrollü deneyde kapalı.
- Birincil ölçüt: ABA üçüncü karşılaşmanın ilk 12 kararında B3−B2 isabet oranı farkı. Her seed içinde 12 oyuncu/davranış koşulu eşit ağırlıklı ortalandı.
- Bağımsız örnek sayısı 50 seed’dir; 691.200 karar bağımsız örnek sayılmaz.
- İkincil ABC zarar sınırı −2 yüzde puan. Bu önceden belirlenen pratik sınır, insan çalışmasına dayanmaz.

## Sonuçlar

| Senaryo | B3−B2 farkı, yüzde puan | %95 t aralığı |
|---|---:|---:|
| ABA | +6.347 | [+5.554, +7.141] |
| ABC | +0.028 | [-0.704, +0.760] |

ABA güven aralığı sıfırın üzerinde: True. Nokta tahmini +2 puan pratik eşiğinde/üzerinde: True. ABC alt sınırı −2 puanın üzerinde: True.

Genel ortalama her oyuncu ailesinde fayda olduğu anlamına gelmez. Aile kırılımları exploratory_family_summary.csv içindedir; çoklu karşılaştırma düzeltmesi yapılmadı. Bu sonuçlar aynı sentetik politika aileleri içindeki seed genellemesini gösterir; yeni oyun, yeni oyuncu ailesi veya insanlara genelleme kanıtı değildir. Bilinmeyen strateji tespitçisi eklenmedi. ABC yalnız tanımlanmış dikey politika örneğini sınar. Sıfır varyanslı bir sonuç, tüm olası oyuncularda riskin sıfır olduğunu göstermez.

## Denetim

691.200 kararın izinleri, zaman sınırları, HMM posteriorları ve karşılaşma toplamları bağımsız olarak denetlendi. 0 karar, CSV koordinatlarının yuvarlandığı geometri/zaman sınırına yakın olduğu için ikili geometri denetiminde belirsiz işaretlendi; diğer kararların isabeti yeniden hesaplandı. İlk karşılaşmada B2/B3 eşliği doğrulandı. Kaynak, model, ayar ve analiz dosyaları dondurulmuş özetleriyle eşleşti.

Test sonuçları görüldükten sonra yapılacak geliştirmeler yeni sürüm sayılmalı ve bu seed’ler tekrar bağımsız test olarak sunulmamalıdır.

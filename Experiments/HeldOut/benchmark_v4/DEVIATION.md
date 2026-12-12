# Sapma kaydı: benchmark_v4 tamamlanmadı

12 Aralık 2026. Simülasyon verileri (decisions.csv, fights.csv, audit.json) yazıldıktan sonra Unity tarafındaki
rapor adımı (`DiversityReport.Write`) çöktü: tablo kodu senaryoların her zaman ABA ve ABC olduğunu varsayıyordu,
bu testte yalnız ABD vardı ("Sequence contains no matching element"). COMPLETE.txt yazılmadı; dondurulmuş
analiz bu nedenle çalışmadı.

Bu klasördeki sonuçlara bakılmadı ve analiz edilmedi. Protokol aynı etiketle yeniden çalıştırmayı yasakladığı için
rapor kodu düzeltildi ve test, kullanılmamış yeni seed'lerle (1501–1550) `benchmark_v5` olarak yeniden donduruldu.
D oyuncusu, yöntemler, ölçütler ve karar kuralları değiştirilmedi. 1301–1350 seed'leri artık "üretilmiş" sayılır.

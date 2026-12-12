# Öğrenen savunma - canlı sahne pilotu

30 Kasım 2026. Gerçek BossArena oynanış kodu, 3 otomatik oyuncu tarzı,
savunma öğrenmesi kapalı/açık, her koşul 16 tamamlanmış oyuncu saldırısı.
Her koşulda yeni boş savunma ödül belleği. Can sabit, nominal saldırı aralığı 2,5 sn.

| Oyuncu tarzı | Hasar: kapalı | Hasar: açık | Hasarsız: kapalı | Hasarsız: açık |
|---|---:|---:|---:|---:|
| Yakın saldırı | 105,0 | 43,4 | 1/16 | 7/16 |
| Uzak saldırı | 64,0 | 15,6 | 0/16 | 10/16 |
| Değişen tarz | 67,0 | 26,5 | 3/16 | 9/16 |

Öğrenme açıkken yakın tarzda 2, değişen tarzda 1 karşı saldırı isabeti kaydedildi.
Hasarsız sonuç sıfır hasardır; blokla azaltılmış hasar bu sayıya eklenmez.

Bu tek açıklayıcı canlı koşudur. Tekrarlı bağımsız seed deneyleri, insan çalışması
veya istatistiksel anlamlılık iddiası değildir. Oyuncu boss hareketine göre mesafe
düzeltir; açık/kapalı koşullar aynı hareket kaydının birebir tekrarı değildir.
Önceki HMM bağımsız testi ile bu yeni katman birbirinin doğrulaması değildir.

Altı ham CSV'nin 96 sonucu tekrar toplandı; saldırı sayıları, hasar toplamları,
hasarsız sonuç sayıları, boş başlangıç belleği ve baseline Hold seçimi doğrulandı.
`telemetry_audit.json` sonuç ve kaynak özetlerini içerir. `source_snapshot/` pilotta
çalışan dört kaynak dosyasını saklar; SHA256 değerleri denetim kaydıyla eşleşir.
`persistence_smoke.json` ayrı kayıt/geri çağırma kontrolüdür; 96 saldırılık deneye
ek bir koşul veya yeni bir başarı sonucu olarak sayılmaz.

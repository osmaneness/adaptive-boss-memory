# Yeni aşama: hareket ve saldırı örüntülerinden karşı hamle

Güncel durum: [CURRENT_STATUS.md](CURRENT_STATUS.md).
Yöntem ve kontroller: [Experiments/SEQUENCE_LEARNING.md](Experiments/SEQUENCE_LEARNING.md).
F11 hedefleme, F12 kombo oyuncusu, P tarz değişimi.
Yeni raporlar: Reports/20261130/Sequence/.
Aşağıdaki bölümler önceki sürümlerin tarihsel açıklamalarıdır.

---

# Yeni aşama: ritme göre saldırı öncesi mesafe açma

Güncel yöntem ve kontroller: [Experiments/RHYTHM_PREPARATION.md](Experiments/RHYTHM_PREPARATION.md).
Güncel durum: [CURRENT_STATUS.md](CURRENT_STATUS.md).
F9 önlem, F10 demo ritmi; F5 tepkisel öğrenmesi açık olmalı.
Yeni raporlar: Reports/20261130/Rhythm/.
Aşağıdaki bölümler önceki aşamaların tarihsel açıklamalarıdır.

---

# Güncel geliştirme - 30 Kasım 2026

Oyuncunun saldırılarından öğrenen savunma katmanı eklendi.
Güncel durum: [CURRENT_STATUS.md](CURRENT_STATUS.md).
Kontroller ve yöntem: [Experiments/ADAPTIVE_DEFENSE.md](Experiments/ADAPTIVE_DEFENSE.md).
Yeni gelişim raporu: Reports/20261130/Ogrenen_Boss_Gelisim_Raporu_20261130.pdf.
Aşağıdaki metin ilk pilotun tarihsel açıklamasıdır; güncel durum için üstteki bağlantıları kullan.

---

# HMM Destekli Boss — İlk Unity 2D Pilotu

Güncel otomatik deneyler: [Experiments/README.md](Experiments/README.md).
`BossArena_BatchTest` sahnesi ve geliştirme sonuçları bu projeye eklendi.
Güncel v2: 4 oyuncu ailesi ve savaş içi değişim programlarıyla 864 koşul.
Ayrıntılar ve tamamlanan koşu: `Experiments/PLAYER_DIVERSITY.md`.

Çalışma projesi: `C:\Users\o_e45\Tez_deneme2` · Unity 6000.5.9f1.
Sahne: `Assets/Scenes/BossArena.unity`. Unity'de Play ile çalışır.
Başlangıç geometrileri işlevsel prototip içindir; nihai oyun görselleri değildir.

## Kontroller

- WASD / oklar: hareket; Space: hareket yönünde kaçınma (1.1 sn bekleme).
- J / sol fare: yakın saldırı; K / sağ fare: boss'a doğru mermi.
- R: yeni karşılaşma. Tamamlanmamış karşılaşmalar kalıcı belleğe yazılmaz.
- F1: B0 kural; F2: B1 SW-UCB; F3: B2 HMM + SW-UCB; F4: B3 HMM + SW-UCB + kalıcı ödül belleği. Mod değişimi karşılaşmayı yeniden başlatır.

## Şimdiki yöntem

Beş saldırı: sağa/sola kaydırılmış hedef alanları, boss çevresinde alan darbesi,
kilitlenmiş doğrusal saldırı ve kilitlenmiş konum darbesi. Tüm modlar aynı saldırı
izinlerine, 0.8 sn uyarıya, 0.2 sn sonuç evresine, 0.85 sn toparlanmaya ve saldırı
başına 2.4 sn beklemeye tabidir. Doğrusal saldırı pilotta anlık hat darbesidir;
uçuş süresi olan boss mermisi değildir. Hedef uyarı başında kilitlenir.

HMM iki durumlu: dünya X ekseninde sağa/sola kaçınma eğilimi. Gözlemler saldırının
uyarı evresinde tamamlanan ilk yatay kaçınmanın yönüdür; diğer durumda nötrdür.
Kaçınma başlatmak ve tamamlamak farklıdır. Tek saldırı bir ikili isabet ödülü üretir.
Sonuçlar tamamlandıktan sonra HMM ve bandit güncellenir. CSV'deki prior_right
seçimden önceki posterior, posterior_right ise o saldırı tamamlandıktan sonrakidir.

HMM geçişi 0.94 öz-durum / 0.06 değişim; emisyonlar 0.75 baskın yön / 0.10 diğer
yön / 0.15 nötrdür. Bunlar elle belirlenmiş pilot parametrelerdir, eğitim sonucu
değildir. HMM eğitimi henüz yoktur. Seed kontrollü etkileşimli oyuncu simülasyonu
ve ABA/ABC geliştirme koşuları artık `BossArena_BatchTest` sahnesindedir.

SW-UCB son 15 tamamlanmış kararın sonuçlarını saklar. Pencerede denenmemiş
geçerli saldırılar önce denenir. Diğerleri için ortalama + sqrt(2 ln(N)/n)
kullanılır. B2 ve B3 güvenli profil değişiminde aynı pencere sıfırlamasını uygular.
Boş bellekle B2 ve B3 aynı kararları üretir.

B3 geçmiş ödülleri yalnızca önceki tamamlanmış karşılaşmalardan geri çağırır.
Geri çağırma: en az 4 gözlem, en az %80 posterior güveni, son 8 gözlemde en az
3 yönlü kaçınma ve saldırı/profil başına en az 3 eski örnek. Profil başına
sözde gözlem ağırlığı 3 ile sınırlıdır; posteriorla ağırlıklandırılmış iki profilin
toplam ağırlığı en fazla 3'tür. Güncel pencere örnekleri tekrar belleğe katılmaz.
Profil/saldırı sayımları 100 etkin örnek ile sınırlanır; iki profil saklanır.
Bellek aynı oyuncu kimliği altında tamamlanan B3 karşılaşmalarında yazılır.

Oyuncu kimliği sahnedeki ThesisArena bileşeninde `playerId` alanıdır. Kayıtlar
`Application.persistentDataPath/ThesisBoss/<playerId>.json`, karar CSV'leri
aynı dizinin `Runs` klasöründedir. Windows varsayılanı:
`C:\Users\o_e45\AppData\LocalLow\DefaultCompany\Tez_deneme2\ThesisBoss`.

## Doğrulama ve sonraki işler

`Thesis/Validate learning core` menüsü: A-B-A filtreleme, sayısal kararlılık,
pencere eskimesi, izin maskesi, boş bellekle B2/B3 eşliği, bellek yalıtımı,
sınırlı geri çağırma ve nötr gözlem korumasını kontrol eder.

15 Kasım 2026 pilot kontrolünde çekirdek kontroller geçti; Play Mode'da
çerçeve ilerlemesi, saldırı/isabet sonuçları ve sıfır konsol hatası görüldü.
Dinamik giriş güncellemesine enjekte edilen tuş dizisiyle F2'nin B1'e geçmesi,
oyuncunun X=0'dan X=4.46'ya hareketi, kaçınma ve atış tetiklenmesi doğrulandı.
Editor otomatik zorunlu tick kapalı, oyun hedefi 60 FPS tutuldu. Bu doğrulama
uzun süreli oynanabilirlik veya ana deneyler yerine geçmez.

Bu sürüm yöntem ve oynanış pilotudur; tez sonuçları üretmiş değildir.
Karşılaşma en çok 48 tamamlanmış kararda veya taraflardan birinin canı bitince
sona erer; 48 karar garanti edilmez. Karar sayısı ve savaş süresi pilotla ölçülmelidir.

Sıradaki geliştirmeler: ek oyuncu politika aileleri, bağımsız eğitim/test seed ayrımı,
HMM parametre kestirimi ve ana A-B-A / A-B-C test koşuları,
pencere profili ablation'ı, bağlama göre emisyon denetimi, açık bilinmeyen-strateji
olabilirlik koruması, saldırı/tepki zamanlarını genişleten telemetri ve eşlenik
koşu istatistikleri. Şu anki düşük güven/nötr koruması bilinmeyen strateji tespiti
olarak yorumlanmamalıdır. Seçim süresi CSV'de yalnızca Brain.Select süresidir;
tam döngü runtime ölçümü değildir. Görsel uyarı ile oyuncu yarıçapının çarpışma
payı ayrıca pilot adillik değerlendirmesine alınmalıdır.

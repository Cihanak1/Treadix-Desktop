# Treadix — Commit İlerleme Takibi

> Gerçek `git log` geçmişinden takip edilir (`Cihanak1/Treadix-Desktop`, `main` dalı). Hedef: ~230 anlamlı Türkçe commit.

- **Geçmiş Durumu:** İlk 23 İngilizce commit mesajı yerel yedek branch (`backup/pre-turkish-rewrite`) ve harici bundle yedeği alındıktan sonra, tree hash'leri birebir korunarak Türkçeye çevrilmiş ve `--force-with-lease` ile uzak depoya güncellenmiştir. Tüm commit geçmişi %100 Türkçedir.

| Aşama | Hedef | Gerçekleşen | Durum |
|---|---:|---:|---|
| 00 — Kaynak kurtarma ve analiz | 12 | 3 | Tamamlandı |
| 01 — Solution, GitHub ve CI altyapısı | 18 | 3 | Tamamlandı |
| 02 — Domain, iş kuralları ve güvenlik | 30 | 4 | Tamamlandı |
| 03 — Veritabanı, belge CRUD ve çekirdek servisler | 25 | 8 | Devam ediyor |
| 04 — WPF referans (donduruldu) / DevExpress planı | 35 | 3 | Kurulum/izin bekleniyor |
| 05 — Uygulama özellikleri (UI-bağımsız servisler) | 45 | 4 | Çekirdek tamamlandı, DevExpress ekranları bekleniyor |
| 06 — Donanım, PDF, Excel/CSV, yedekleme | 25 | 4 | Çekirdek hazır |
| 07 — Testler, güvenlik ve 10K benchmark | 25 | 3 | Devam ediyor |
| 08 — Dokümantasyon, sunum verisi ve teslim | 15 | 5 | Aktif |
| **Toplam** | **230** | **31** | **%13,5 (230 commit hedefi)** |

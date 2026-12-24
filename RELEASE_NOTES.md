# Treadix v1.0.0 — Akademik Teslim Sürüm Notları

- **Sürüm:** `v1.0.0-akademik-teslim`
- **Tarih:** 24 Aralık 2026
- **Hedef Sunum:** 30 Aralık 2026 — Fırat Üniversitesi YMH219 Nesne Tabanlı Programlama

## Öne Çıkanlar
1. **Tam DevExpress WinForms 26.2.3 Arayüzü:** 13 modül ekranı, `LoginForm`, düzenleme diyalogları, `WXI` / `WXI Darkness` açık ve koyu tema, `1366×768` ve `1920×1080` düzen doğrulaması.
2. **Eksiksiz Türkçe Yerelleştirme:** Resmî DevExpress `GridLocalizer` ve `Localizer` alt sınıflarıyla sağ tık menüleri, Filtre Düzenleyici, Tarih Seçici, `XtraMessageBox` butonları; `TurkishDisplayLocalizer` ile belge/rol/hareket durumları ve PDF fatura durum alanları Türkçeleştirildi.
3. **Zengin Akademik Demo Ortamı:** 120 ürün, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer ve 16 fiziksel sayım kaydı (`treadix_academic_demo_v2.db`, tekrar çalıştırmada mükerrer kayıt üretmez).
4. **Treadix AI Asistan (Yerel Ollama `qwen3.5:4b`):** İnternet bağlantısı olmadan çalışan, RBAC ve prompt injection korumalı, salt okunur streaming sohbet asistanı; 15/15 (%100,0) veri ve yorum doğrulaması.
5. **Gerçek Windows Kurulum Paketi:** Inno Setup 6 ile üretilen `TreadixSetup-1.0.0.exe` (sessiz kurulum ve `unins000.exe` temiz kaldırma doğrulandı).
6. **Akademik Dokümantasyon ve Çalışma Rehberleri:** İçindekiler sayfa numaralı ve sayfa altbilgili akademik DOCX/PDF raporu, 9 yüksek çözünürlüklü Türkçe UML/ER/Gantt/Mimari diyagramı, 65 soruluk sunum rehberi, DevExpress Çalışma Rehberi ve İç Mimari Çalışma Rehberi.

## Bilinen Ortam Bağımlılıkları
- Fiziksel termal barkod yazıcı ve USB barkod okuyucu cihazları üzerinde canlı donanım testi fiziksel cihaz erişimine bağlıdır (komut üretimi ve görsel önizleme birim testleriyle doğrulanmıştır).
- DevExpress 26.2.3 değerlendirme sürümü bilgi penceresi açılışta onaylanarak kullanılır; ticari dağıtım için lisans gereklidir.
- 7 PostgreSQL 16 entegrasyon testi Docker Desktop motoru açık olduğunda 7/7 çalışır; kapalı olduğunda dürüst biçimde `SKIPPED` olarak raporlanır.

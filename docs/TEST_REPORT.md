# Treadix — Nihai Test Raporu (R11)

- **Test Tarihi:** 24 Aralık 2026
- **Komut:** `dotnet test Treadix.slnx --no-build -c Debug` (`TREADIX_TEST_OLLAMA=1`)
- **Derleme Durumu:** Debug ve Release **0 Hata, 0 C# Uyarısı** (yalnızca beklenen haricî `DX1000` DevExpress değerlendirme bildirimi)

## Özet Sonuçlar
| Durum | Sayı | Açıklama |
|---|---:|---|
| **PASS** | **68** | Çekirdek iş akışları, 6 akademik demo senaryosu, güvenlik/RBAC, AES-256-GCM yedekleme, 10.000 ürün performans testi, PDF/Excel, Türkçe yerelleştirme, 10 AI mock/güvenlik testi ve 2 canlı Ollama `qwen3.5:4b` testi |
| **FAIL** | **0** | Başarısız test yok |
| **SKIPPED** | **7** | Docker Desktop motoru bu makinede kurulu/açık olmadığından atlanan PostgreSQL 16 entegrasyon testleri (`PostgreSqlRealIntegrationTests`) |
| **TOPLAM** | **75** | Toplam otomatik xUnit testi |

## Canlı Yapay Zekâ Doğruluk Testi (`qwen3.5:4b`, 120 Ürünlü Demo DB)
- **Veri Doğruluğu:** `15 / 15` (%100,0)
- **Yorum Denetimi:** `15 / 15` (%100,0 — bağlam dışı dönem karşılaştırması yok)
- **Yanıt Süreleri:** R09 referans `3,02 sn` ort. (`1,27–8,72 sn`); R10 `2,85 sn` ort. (`1,34–9,94 sn`); R11 soğuk başlangıçlı koşum `3,68 sn` ort. (`0,95–19,45 sn`). Ayrıntılar: `docs/CHATBOT_ACCURACY_REPORT.md`.

## Kurulum ve Kaldırma Doğrulaması (Inno Setup 6)
- `TreadixSetup-1.0.0.exe` (64,5 MB) izole test dizinine sessiz kurulum: **PASS** (`Treadix.Desktop.DevExpress.exe` ve `unins000.exe` oluştu).
- `unins000.exe` Türkçe kaldırma yardımcısı ve sessiz kaldırma: **PASS** (kurulum dosyaları temizlendi).

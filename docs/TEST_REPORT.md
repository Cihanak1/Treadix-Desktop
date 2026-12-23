# Treadix — Otomatik Test Raporu (Milestone 11 Güncel)

- **Son Doğrulama:** 23.12.2026 (`Debug` ve `Release`, .NET 10, DevExpress 26.2.3, Ollama 0.40.15 `qwen3.5:4b`)
- **Derleme Durumu:** `Debug` ve `Release` **0 Hata, 0 C# Kod Uyarısı** *(Haricî beklenen uyarı: `DX1000` DevExpress 26.2.3 değerlendirme sürümü bildirimi — gizlenmemiştir.)*

## Özet Tablo (Ortam ve Test Türüne Göre Ayrı Raporlanmıştır)

| Koşum / Kategori | Başarılı (PASS) | Başarısız (FAIL) | Atlanan (SKIPPED) | Engellenen (BLOCKED) | Toplam |
|---|---:|---:|---:|---:|---:|
| **Çekirdek + Birim + Güvenlik + Demo + 10K + Genişletilmiş UI Servisleri** | **55** | 0 | 0 | 0 | 55 |
| **Treadix AI Asistan (Mock / Güvenlik / RBAC / Prompt Injection / Streaming / Geçmiş)** | **10** | 0 | 0 | 0 | 10 |
| **Treadix AI Asistan — Gerçek Yerel Ollama (`qwen3.5:4b`) Canlı Test** | **1** | 0 | 0 | 0 | 1 |
| **Gerçek PostgreSQL 16 Paketi (`Category=PostgreSQL`)** | 0 *(Docker kapalı)* | 0 | **7** *(önceki koşumda 7/7 PASS)* | 0 | 7 |
| **TOPLAM (23.12.2026 Koşumu)** | **66** | **0** | **7** | **0** | **73** |

> **Dürüst Raporlama İlkesi:** Çalıştırılmayan hiçbir test `PASS` olarak raporlanmaz. PostgreSQL 16 testleri Docker Engine kapalıyken `SKIPPED` olarak raporlanır; gerçek Ollama `qwen3.5:4b` testi `TREADIX_TEST_OLLAMA=1` ile canlı çalıştırılmış ve 12 saniyede gerçek Türkçe stok cevabı dönerek `PASS` olmuştur.

## Yeni Eklenen Test Kapsamları (Milestone 11)
- **`AiAssistantTests` (10 Mock/Güvenlik + 1 Gerçek Ollama Canlı Test):** Boş mesaj reddi, >4000 karakter sınırı, 4 farklı prompt injection / SQL yazma engeli (`DROP TABLE`, `şifreleri ver`, `ignore previous instructions`, `bakiyeyi sıfırla`), yetkisiz rol (`RestrictedSession`) finans/stok erişim engeli, gerçek deterministik stok/ebat (`205/55R16`) ve satış bağlamı, NDJSON streaming + `CancellationToken` iptali, çevrimdışı Ollama & 404 eksik model hata yönetimi, `ChatHistoryRepository` JSON kalıcılığı, gerçek `qwen3.5:4b` yanıtı.
- **`ExtendedUiServicesTests` (4 Test):** `DashboardService.GetExtendedAnalyticsAsync` (aylık satış, müşteri alacakları, depo stok dağılımı, marka satışları — bu test sırasında EF Core SQLite `GroupBy` çeviri hatası yakalanıp düzeltildi), `ProductCatalogService.DeleteOrDeactivateAsync` (geçmişli üründe güvenli pasifleştirme), `AuthAndRbacService.ChangeOwnPasswordAsync`, logolu ve sayfa numaralı PDF doğrulaması.

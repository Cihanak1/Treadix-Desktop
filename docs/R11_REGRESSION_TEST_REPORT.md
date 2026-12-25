# Treadix R11.1 — Regresyon, Güvenlik ve Kabul Testi Raporu

**Tarih:** 26 Aralık 2026  
**Dal:** `feature/r11-native-ui-polish`  
**Çözüm:** `Treadix.slnx` (11 proje)

---

## 1. Derleme Doğrulaması

| Yapılandırma | Hata | Uyarı | Sonuç |
|---|---:|---:|---|
| **Debug (`Treadix.slnx`)** | `0` | `1` (`DX1000` DevExpress deneme lisansı — gizlenmedi) | **BAŞARILI** |
| **Release (`Treadix.slnx`)** | `0` | `1` (`DX1000` DevExpress deneme lisansı — gizlenmedi) | **BAŞARILI** |

---

## 2. Birim ve Entegrasyon Testleri (`dotnet test`)

| Sonuç | Adet |
|---|---:|
| **Geçti** | `66` |
| **Başarısız** | `0` |
| **Atlandı** | `9` |
| **Toplam** | `75` |
| **Süre** | `7,41 sn` |

### Atlanan 9 Testin Ortam Durumu (Yapay Skip Kaldırma Yapılmadı)
- **7 PostgreSQL Entegrasyon Testi (`PostgreSqlRealIntegrationTests`):** Bu makinede PostgreSQL servisi kurulu değil (`C:\Program Files\PostgreSQL` yok, `psql` yok); `TREADIX_TEST_PG_URL` tanımlı olmadığı için testler kendi güvenlik koşuluyla atlandı.
- **2 Canlı Ollama Testi (`AiAssistantTests` & `AiAccuracyBenchmarkTests`):** `ollama.exe` kurulu ancak `127.0.0.1:11434` servisi kapalı/bağlantıyı reddettiği için canlı model testleri kendi koşuluyla atlandı.

---

## 3. R11.1 Canlı QA, Sözleşme ve Negatif Test Sonuçları

Gerçek derlenmiş `Treadix.Desktop.DevExpress.dll` üzerinden çalıştırılan canlı doğrulamalar (`r11_1_live_qa_log.txt`):

| Test | Gerçek Sonuç | Durum |
|---|---|---|
| `RunAsync` — `Cancelled` sonucu | `Outcome=Cancelled, NoFakeSuccess=True` | **GEÇTİ** |
| `RunAsync` — `NoOperation` sonucu | `Outcome=NoOperation, NoFakeSuccess=True` | **GEÇTİ** |
| `RunAsync` — Önceden `Disabled` kontrol korunumu | `Outcome=NoOperation, StillDisabled=True` | **GEÇTİ** |
| `RunAsync` — Hızlı çift tıklama koruması | `ExecCount=1 (Expected=1), SecondOutcome=NoOperation` | **GEÇTİ** |
| RBAC — Oturum yok (`CurrentUser == null`) | `IsAuth=False, Role=Guest, HasSales=False, HasAdmin=False` | **GEÇTİ** |
| RBAC — Yalnızca `Stock.*` yetkili kullanıcı | `HasStock=True, HasSales=False, HasPurchase=False` | **GEÇTİ** |
| 100 Tema Geçişi Stres + GDI/USER Sızıntı | `3868 ms (38,7 ms/geçiş), GDI: 45->45 (delta=0), USER: 47->43 (delta=-4)` | **GEÇTİ** |
| Buton durumları (Açık + Koyu, `Error` + `Loading` + `Disabled` dâhil) | 14 gerçek native PNG yakalandı ve doğrulandı | **GEÇTİ** |
| 1366x768 & 1920x1080 (Açık + Koyu) | 37 adet güncellenmiş R11.1 PNG yakalandı ve doğrulandı | **GEÇTİ** |
| QA PDF yan etkisi (`docs/report/Treadix_Ornek_Satis_Faturasi.pdf`) | Çalışma alanından temizlendi (`git checkout --`) | **GEÇTİ** |

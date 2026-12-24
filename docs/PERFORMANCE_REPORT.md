# Treadix — Performans Ölçüm Raporu (R11)

- **Ölçüm Ortamı:** Windows 11 (x64), .NET 10 LTS, SQLite (`Microsoft.Data.Sqlite`), Yerel Ollama (`qwen3.5:4b`)
- **Test Sınıfı:** `tests/Treadix.Tests/Performance/Synthetic10KBenchmarkTests.cs` ve `tests/Treadix.Tests/AI/AiAccuracyBenchmarkTests.cs`

## 1. 10.000 Ürünlü Katalog Performans Sonuçları
| İşlem | Ölçülen Süre | Hedef | Durum |
|---|---:|---:|---|
| 10.006 üründe sayfalanmış listeleme (50 kayıt/sayfa, `AsNoTracking`) | **149 ms** | `< 250 ms` | **PASS** |
| Lastik ebadı ile arama (`205/55R16`) | **58 ms** | `< 250 ms` | **PASS** |
| Barkod ile doğrudan ürün arama | **66 ms** | `< 250 ms` | **PASS** |

## 2. Yerel Yapay Zekâ (`qwen3.5:4b`) Yanıt Süreleri (15 Soru)
- **R09 Referans (sıcak model):** Ortalama `3,02 sn` (en hızlı `1,27 sn`, en yavaş `8,72 sn`)
- **R10 Koşumu (sıcak model):** Ortalama `2,85 sn` (en hızlı `1,34 sn`, en yavaş `9,94 sn`)
- **R11 Koşumu (ilk soru soğuk yükleme):** Ortalama `3,68 sn` (en hızlı `0,95 sn`, en yavaş ilk yükleme `19,45 sn`)

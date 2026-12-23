# Treadix — Performans ve Ölçüm Raporu (23.12.2026)

## 1. 10.000+ Ürün Kataloğu Performans Ölçümleri (`Synthetic10KBenchmarkTests`)
- **Veri Kümesi:** 10.006 ürün (SQLite in-memory / `ProductCatalogService.SearchAsync`, `AsNoTracking` + DB sayfalama)
- **Sayfalama (50 kayıt/sayfa):** `149 ms` (Hedef: `< 250 ms` — **PASS**)
- **Akıllı Lastik Ebat Arama (`205/55R16`):** `58 ms` (**PASS**)
- **Çoklu Barkod Arama:** `66 ms` (**PASS**)

## 2. Yerel Yapay Zekâ (`qwen3.5:4b`) Performans ve Doğruluk Ölçümleri (`AiAccuracyBenchmarkTests`)
- **Test Kapsamı:** 15 farklı gerçek Treadix iş sorusu (çevrimdışı, `http://localhost:11434`)
- **Doğruluk Skoru:** **15 / 15 (%100,0)** (halüsinasyon testi dahil)
- **Ortalama Yanıt Süresi:** **2,52 saniye**
- **En Hızlı / En Yavaş Yanıt:** `1,70 sn` / `5,52 sn`

## 3. Derleme ve Test Süreleri
- **Tam Solution Release Derlemesi (11 proje):** `~7–28 sn` (0 Hata, 0 C# Kodu Uyarısı)
- **Otomatik xUnit Test Paketi (65 çekirdek + AI mock test):** `~9 sn`
- **Tam 67 Test + 15 Soruluk Canlı Ollama Benchmark:** `~40 sn`

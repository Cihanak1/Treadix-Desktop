# Treadix R11 — Performans Karşılaştırma Raporu (Önce / Sonra)

**Tarih:** 26 Aralık 2026  
**Test Edilen İkili:** `src/Treadix.Desktop.DevExpress/bin/Release/net10.0-windows/Treadix.Desktop.DevExpress.exe`  
**Veri Kümesi:** Zengin Akademik Demo SQLite (120 ürün, 12 marka, 4 depo, 260 satış, 85 alış)

---

## 1. Gerçek Ölçüm Sonuçları

Aşağıdaki değerlerin tamamı aynı makinede, Release derlemesi üzerinden doğrudan ölçülmüştür. Ölçülmeyen hiçbir metrik uydurulmamıştır.

| Metrik | Önce (Baseline `main`) | Sonra (`feature/r11-native-ui-polish`) | Fark / Yorum |
|---|---:|---:|---|
| **37 Ekran Tam QA Turu (13 Modül × 2 Tema + 1920x1080 + 8 Modal)** | `49.511 ms` | `47.516 ms` | **-1.995 ms (~%4 daha hızlı)** |
| **Release Çözüm Derleme Süresi (11 Proje)** | `31,66 sn` (clean) / `19,03 sn` | `2,96 sn` (artımlı) / `19,03 sn` | Derleme yükü değişmedi |
| **Working Set RAM (Boşta, Dashboard Açık)** | `188,0 MB` *(yalnızca About dialog)* | `234,4 MB` *(tam Dashboard + 3 grafik + 2 grid)* | Normal .NET 10 + DevExpress XtraCharts aralığı |
| **Private Memory (Boşta)** | `73,1 MB` | `93,0 MB` | +19,9 MB (3. grafik + renk önbellekli SVG havuzu) |
| **Boştaki CPU Tüketimi (2 sn pencere)** | `%0,15` | `%0,34` | **<%0,5** — global animasyon timer'ı yok |
| **Ürün Kataloğu Sorgu + Grid Bağlama (120 ürün)** | `~30 ms` | `31 ms` *(ekran görüntüsünde doğrulandı)* | UI katmanı sorgu hızını etkilemedi |

---

## 2. Mimari Performans Güvenceleri

1. **Global Timer / Sürekli Repaint Yok:** `TreadixButtonStyles` yalnızca DevExpress'in yerel `AppearanceHovered`, `AppearancePressed`, `AppearanceDisabled` özelliklerini ve yalnızca odak değiştiğinde çalışan hafif `Paint` odak çerçevesini kullanır.
2. **SVG Önbellekleme:** `BrandAssetProvider.IconCache` (`ConcurrentDictionary<string, SvgImage>`) her ikon+renk çiftini yalnızca bir kez ayrıştırır; tema değişimlerinde veya grid yenilemelerinde tekrar SVG XML ayrıştırması yapılmaz.
3. **Sızıntı Koruması:** `TreadixButtonStyles` (`ConditionalWeakTable`) ve `GridStyleHelper` tüm `ThemeChanged` aboneliklerini kontrolün `Disposed` olayında otomatik temizler.
4. **UI Thread Bloklaması Yok:** Tüm veritabanı ve raporlama çağrıları `async/await` + `CancellationToken` ile çalışır; uzun işlemlerde `TreadixButtonStyles.RunAsync` yalnızca ilgili butonu kilitler.

---

## 3. Doğrudan Ölçülemeyen Metrikler

- DevExpress 26.2.3 deneme lisansı (`DX1000`) açılışta zaman zaman modal "About DevExpress" penceresi gösterdiğinden, tam soğuk başlangıçtan ilk ana pencere çizimine kadar olan milisaniye bazlı süre harici süreç izleyiciyle izole edilememiştir.
- Tema geçişi ve modüller arası geçiş süreleri tek tek ayrı kronometre yerine 37 ekranlık uçtan uca `--qa-capture` turu içinde toplu olarak (`49,51 sn -> 47,52 sn`) ölçülmüştür; herhangi bir gecikme veya donma gözlenmemiştir.

# Treadix R11.1 — 5× Önce / Sonra Performans Karşılaştırma Raporu

**Tarih:** 26 Aralık 2026  
**Yöntem:** Aynı makine, aynı akademik demo SQLite veritabanı (120 ürün, 12 marka, 4 depo, 260 satış, 85 alış), aynı `Release` yapılandırması (`net10.0-windows`).  
- **Önce (Baseline):** İzole `git worktree` üzerinden derlenen `main` (`3fc3f19`) Release ikilisi — **5 bağımsız koşu**.  
- **Sonra (R11.1):** `feature/r11-native-ui-polish` Release ikilisi — **5 bağımsız koşu**.

---

## 1. 5× Önce / Sonra Medyan ve p95 Karşılaştırması

| Metrik | Önce (`main`) Medyan | Önce (`main`) p95 | Sonra (`R11.1`) Medyan | Sonra (`R11.1`) p95 | Medyan Farkı |
|---|---:|---:|---:|---:|---|
| **İlk Açılış + Pencere Hazır (`ReadyMs`)** | `2.492 ms` | `5.409 ms` | `2.576 ms` | `2.635 ms` | `+84 ms` (p95 `-2.774 ms`) |
| **Working Set RAM** | `230,6 MB` | `241,3 MB` | `230,7 MB` | `231,0 MB` | `+0,1 MB` (p95 `-10,3 MB`) |
| **Private Memory** | `93,2 MB` | `93,6 MB` | `93,1 MB` | `93,2 MB` | **`-0,1 MB`** |
| **GDI Handle Sayısı** | `70` | `70` | `76` | `76` | `+6` (3. grafik + ikonlar, sabit) |
| **USER Handle Sayısı** | `122` | `123` | `149` | `149` | `+27` (hızlı işlem çubuğu + profil) |
| **Boşta CPU Tüketimi** | `%0,26` | `%0,39` | `%0,26` | `%0,33` | **`%0,00`** (p95 `-%0,06`) |

### Ham Koşu Değerleri (5'er Koşu)
- **BEFORE `ReadyMs`:** `2484, 2486, 2492, 2534, 5409`
- **AFTER  `ReadyMs`:** `2539, 2541, 2576, 2610, 2635`
- **BEFORE `WS_MB`:** `230.3, 230.4, 230.6, 230.6, 241.3`
- **AFTER  `WS_MB`:** `230.4, 230.6, 230.7, 230.9, 231.0`
- **BEFORE `Priv_MB`:** `92.2, 93.2, 93.2, 93.2, 93.6`
- **AFTER  `Priv_MB`:** `92.9, 93.0, 93.1, 93.2, 93.2`
- **BEFORE `GDI`:** `70, 70, 70, 70, 70` | **AFTER `GDI`:** `76, 76, 76, 76, 76`
- **BEFORE `USER`:** `121, 122, 122, 123, 123` | **AFTER `USER`:** `149, 149, 149, 149, 149`
- **BEFORE `IdleCPU%`:** `0.20, 0.26, 0.26, 0.33, 0.39` | **AFTER `IdleCPU%`:** `0.26, 0.26, 0.26, 0.26, 0.33`

---

## 2. 100 Tema Geçişi & GDI/USER Handle Sızıntı Stres Testi

Gerçek `DevExpressThemeManager.ApplyTheme` + `TreadixButtonStyles` üzerinde art arda **100 Açık/Koyu tema geçişi** (`GC.Collect` öncesi ve sonrası):
- **Toplam Süre:** `3.868 ms` (**`38,7 ms / tema geçişi`**)
- **GDI Handles:** `45 → 45` (**delta = `0`**, sıfır GDI/Font sızıntısı)
- **USER Handles:** `47 → 43` (**delta = `-4`**, sıfır USER handle sızıntısı)
- **Working Set RAM:** `199,2 MB → 204,0 MB` (kararlı)

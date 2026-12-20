# Treadix — DevExpress WinForms Geçiş ve Lisans Planı

**Kapsam:** Fırat Üniversitesi Yazılım Mühendisliği 2. Sınıf Proje Teslimi  
**Bütçe:** 0 TL (Ücretli abonelik yok; crackli veya değiştirilmiş DLL kesinlikle kullanılmaz)  
**Hedef Arayüz:** Gerçek DevExpress WinForms (`.NET 10 LTS`, `net10.0-windows`, `UseWindowsForms=true`)

## 1. Yerel Ortam ve Uyumluluk Bulguları
- Bilgisayarda mevcut DevExpress kurulumu, DevExpress NuGet kaynağı veya önbelleği bulunmamaktadır.
- Sistemde **Visual Studio 2026 Community** ve **.NET 10.0.401 SDK** kuruludur.
- DevExpress WinForms **v25.2.3+**, **v26.1** ve **v26.2+** sürümleri `.NET 10` ve `Visual Studio 2026` ile resmi olarak uyumludur (`v25.1` ve öncesi desteklemez).

## 2. Resmi Lisans ve Deneme Şartları
- DevExpress ücretsiz öğrenci veya üniversite lisansı sunmamaktadır.
- Resmi 0 TL tek seçenek **30 günlük değerlendirme (Evaluation Trial)** sürümüdür (`DevExpress Unified Component Installer`).
- 30 günlük süre kısıtı nedeniyle kurulumun ders sunumuna 2–3 hafta kala yapılması (veya varsa üniversite laboratuvar lisansının kullanılması) önerilir.
- Geçerli kurulum sağlanana kadar yalnızca `Treadix.Desktop.DevExpress` arayüz geliştirmesi bekletilmekte, UI'dan bağımsız tüm servis ve test geliştirmeleri devam etmektedir.

## 3. Planlanan DevExpress Bileşen Eşlemesi
- **Ana Pencere ve Menü:** `FluentDesignForm`, `AccordionControl`, `SvgImageCollection`, `SkinManager` (WXI Açık/Koyu tema), `AlertControl`
- **Veri Tabloları:** `GridControl` ve `GridView` (koşullu stok renklendirme, kolon yerleşimi kaydetme)
- **Form ve Diyaloglar:** `XtraForm`, `LayoutControl`, `TextEdit`, `SpinEdit`, `DateEdit`, `LookUpEdit`, `SearchLookUpEdit`
- **Dashboard ve Grafikler:** `ChartControl`, `XtraTabControl`
- **Raporlar:** Mevcut `PDFsharp + MigraDoc` (MIT, 0 TL) + kurulum kapsamındaysa `XtraReports`

## 4. Mevcut WPF Arayüzünün Durumu
- `src/Treadix.Desktop` (WPF) silinmeyecek; yeni görsel özellik eklenmeden yalnızca davranışsal referans ve geçici test aracı olarak korunacaktır.
- `Treadix.Desktop.DevExpress` tüm ekranlarda eşdeğerliğe ulaştığında nihai teslimde tek arayüz olarak DevExpress projesi kullanılacaktır.

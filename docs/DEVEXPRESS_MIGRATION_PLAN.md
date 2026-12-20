# Treadix — DevExpress WinForms Transition & Licensing Plan

**Academic Context:** Fırat Üniversitesi — 2. Sınıf Yazılım Mühendisliği Proje Teslimi  
**Budget Constraint:** 0 TL (No commercial subscription purchase; no cracked/modified assemblies)  
**Target UI Stack:** Real **DevExpress WinForms** on **.NET 10 LTS** (`net10.0-windows`, `UseWindowsForms=true`)

---

## 1. Local Machine & Official Compatibility Findings

| Check | Verified Result |
|---|---|
| Local DevExpress Installation (`Program Files` / `Program Files (x86)`) | **Not Installed** |
| Local NuGet Sources | `nuget.org` and `Microsoft Visual Studio Offline Packages` only (no DevExpress feed) |
| Local NuGet Cache (`~/.nuget/packages/devexpress*`) | **Empty** |
| Installed Visual Studio | **Visual Studio 2026 Community** (`C:\Program Files\Microsoft Visual Studio\18\Community`) |
| .NET SDK | **.NET 10.0.401 LTS** |
| DevExpress .NET 10 + VS 2026 Support | Supported in **DevExpress v25.2.3+**, **v26.1**, and **v26.2+** (v25.1 and older do NOT support .NET 10) |

## 2. Official Licensing & Academic Availability Research

1. **No Free Student / Academic License:** DevExpress operates strictly on a commercial per-developer subscription model and does not offer a free university/student license program.
2. **Official 0 TL Option — 30-Day Evaluation Trial:**
   - Official `DevExpress Unified Component Installer` (v25.2.x / v26.1.x) provides full WinForms + Designer integration for **30 calendar days** for evaluation purposes.
   - Because the trial expires after 30 days and displays evaluation notices under EULA terms, **the trial should be installed and activated by the developer within the 30-day window covering final UI assembly and the professor's presentation** (or via an existing university lab license if provided by the department).
3. **Strict Compliance Rule:**
   - Zero cracked DLLs, zero license bypasses, zero redistribution of proprietary DevExpress DLLs or private NuGet feed keys in GitHub.
   - `Treadix.Desktop.DevExpress` implementation is **paused cleanly** until valid DevExpress installation/trial is present on the machine, while all UI-independent layers (`Domain`, `Application`, `Infrastructure`, `Security`, `Hardware`, `Reporting`, `Backup`, `Tests`) continue full development.

## 3. Target DevExpress WinForms Architecture (`src/Treadix.Desktop.DevExpress`)

- **Project Type:** `net10.0-windows`, `<UseWindowsForms>true</UseWindowsForms>`, Visual Studio Designer-compatible `Form` and `XtraUserControl` classes.
- **Zero Business Logic in Forms:** All CRUD, document workflows, search/filter, RBAC, import/export, PDF, hardware, and backup logic live in `Treadix.Application` / `Treadix.Infrastructure` / `Treadix.Reporting` / `Treadix.Hardware` / `Treadix.Backup` and are injected via `Microsoft.Extensions.DependencyInjection`.
- **Planned DevExpress Control Mapping:**
  - Main Shell: `FluentDesignForm` + `AccordionControl` + `SvgImageCollection` + `SkinManager` (WXI Light / WXI Dark) + `AlertControl`
  - Data Tables: `GridControl` + `GridView` (Server/Async binding, conditional formatting for stock badges, column layout persistence)
  - Forms & Dialogs: `XtraForm` + `LayoutControl` + `TextEdit`, `SpinEdit`, `DateEdit`, `LookUpEdit`, `SearchLookUpEdit`
  - Analytics Dashboard: `ChartControl` (real 7-day sales/purchase series + top tire sizes) + `XtraTabControl`
  - Reports: Existing `PDFsharp + MigraDoc` (MIT, 0 TL, CI-compatible) + optional `XtraReports` if covered by active installation.

## 4. Transition & Retirement Strategy for Reference WPF UI (`src/Treadix.Desktop`)
- **Current Role:** Kept strictly read-only as a behavioral and visual reference + temporary local smoke-test client. No new WPF visual features will be added.
- **Retirement Plan:** Once `Treadix.Desktop.DevExpress` achieves 100% parity across all 13+ views and passes visual verification, `Treadix.Desktop` (WPF) will be archived or removed from the final submission build so only a single UI is maintained for the academic defense.
- **CI Strategy:** GitHub Actions runs build & full test suites for all core/non-DevExpress projects independently so CI stays green even without licensed DevExpress NuGet credentials on GitHub runners.

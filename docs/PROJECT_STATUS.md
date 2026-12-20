# Treadix C# — Project Status (Weighted & Verified)

- **Last Updated:** 2026-12-20
- **Project Scope:** Academic Desktop Application (Fırat Üniversitesi — 2. Sınıf Yazılım Mühendisliği) targeting **C# / .NET 10 LTS + DevExpress WinForms + PostgreSQL** (0 TL budget).
- **GitHub Repository:** `https://github.com/Cihanak1/Treadix-Desktop` (PRIVATE — `Cihanak1/Treadix` untouched).
- **DevExpress Readiness:** **WAITING ON INSTALLATION/TRIAL** — Not installed locally; DevExpress v25.2.3+ / v26.1 supports .NET 10 + VS 2026; no free student license exists (official 30-day evaluation trial available when ready).

## Weighted Functional Completion Audit

> Milestone 1's ~48% estimate was overly optimistic because it over-weighted solution scaffolding and basic read-only WPF views. Below is the corrected, weighted engineering progress formula:

| Workstream | Weight | Verified Completion | Weighted Score | Evidence |
|---|---:|---:|---:|---|
| 1. Source Recovery, Architecture & Docs | 5% | 100% | 5.0% | `docs/SOURCE_RECOVERY_REPORT.md`, 12 persistent docs |
| 2. Domain, Parsers & Financial Rules | 10% | 95% | 9.5% | 21 entities, `TireSizeParser`, `DotCodeParser`, `FinancialCalculator` |
| 3. Database, EF Core/Dapper & Bootstrapper | 15% | 80% | 12.0% | 21-table `TreadixDbContext`, PostgreSQL + SQLite Demo, transactions |
| 4. Full CRUD, Search/Filter, Document & RBAC Services | 20% | 30% → *In Progress* | 6.0% | Expanding now in Milestone 02 |
| 5. Security, Licensing & Update Protocols | 8% | 85% | 6.8% | Verified PBKDF2-SHA256, RSA-2048 verifier, Cloud API clients |
| 6. Hardware, PDF, Excel/CSV Import-Export & Backup | 12% | 75% | 9.0% | `Win32RawPrinter`, `LabelDesignerEngine`, `PDFsharp`, `ClosedXML`, `BackupArchiveService` |
| 7. Final **DevExpress WinForms** UI (All Screens) | 20% | 0% *(Blocked on DevExpress install)* | 0.0% | WPF reference exists (`Treadix.Desktop`), DevExpress UI pending valid license/trial |
| 8. Automated Tests, 10K Benchmarks & Packaging | 10% | 35% → *In Progress* | 3.5% | Expanding to 60+ tests + 10K benchmark in Milestone 02 |
| **TOTAL WEIGHTED COMPLETION** | **100%** | — | **51.8% (Pre-M2 Services: 31.8% without UI)** | *Updated live at end of Milestone 02* |

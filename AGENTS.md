# AGENTS.md — Treadix C# (.NET 10 LTS / WPF) Engineering Guide

## Project Identity
- **Product:** Treadix Enterprise ERP (Tire & Multi-Warehouse Inventory Management System)
- **Target Stack:** C# 14 / .NET 10 LTS, WPF, MVVM (`CommunityToolkit.Mvvm`), DI (`Microsoft.Extensions.DependencyInjection`), PostgreSQL (`Npgsql` + EF Core + Dapper hybrid), SQLite (Demo mode), PDFsharp + MigraDoc, ClosedXML, CsvHelper, ZXing.Net, Win32 Print Spooler (`[LibraryImport]`), Serilog, xUnit, Inno Setup.
- **Reference C++ Project (READ-ONLY — NEVER MODIFY):** `C:\Users\cihan\Desktop\Treadix2`
- **Active C# Workspace:** `C:\Users\cihan\Desktop\Treadix-CSharp`

## Architecture Boundaries
- `src/Treadix.Domain` — Zero external dependencies. Entities (21 PostgreSQL tables), enums, domain events, `TireSizeParser`, `DotCodeParser`, `FinancialCalculator` (`decimal`), contracts.
- `src/Treadix.Application` — Use cases, services, `StockEngine`, `FluentValidation` validators, DTOs, unified operational document workflows.
- `src/Treadix.Infrastructure` — `TreadixDbContext` (EF Core), Dapper read queries, `Npgsql` & `Sqlite` providers, `DatabaseBootstrapper`, Serilog setup, `AppPaths`.
- `src/Treadix.Security` — `PasswordHasher` (PBKDF2-HMAC-SHA256 10,000 iter legacy compatible + modern upgrade), `CloudLicenseClient`, `RsaTokenVerifier`, `MachineFingerprintProvider`, `HeartbeatService`, `UpdateManifestClient`.
- `src/Treadix.Hardware` — `Win32RawPrinter` (`[LibraryImport("winspool.drv")]`), `LabelDesignerEngine` (ZPL II / EPL / ESC-POS), `BarcodeGenerator` (ZXing.Net), `BarcodeDeviceManager` (USB HID / COM / BT / Camera).
- `src/Treadix.Reporting` — PDFsharp + MigraDoc document generators (Purchase, Sales, Transfer, Inventory, Stock), ClosedXML `.xlsx` import/export, CsvHelper UTF-8 BOM CSV.
- `src/Treadix.Backup` — PostgreSQL `pg_dump`/`psql` backup provider, ZIP + AES-256-GCM + SHA-256 archive engine, `BackupScheduler`.
- `src/Treadix.Desktop` — WPF presentation layer, custom Treadix Design System (Light/Dark/System themes, vector iconography, no AI-template aesthetics), MVVM views & viewmodels.
- `tests/Treadix.Tests` — xUnit unit, domain, security, reporting, backup, and isolated database integration tests.

## Non-Negotiable Rules
1. Never modify, delete, or move anything in `C:\Users\cihan\Desktop\Treadix2`.
2. Never commit secrets, passwords, customer data, license keys, or private keys.
3. Never use `double`/`float` for monetary values; always use `decimal`.
4. All I/O (DB, HTTP, File, Import/Export, Backup, Print) must be `async`/`await` with `CancellationToken`.
5. Never bypass licensing or authentication; default `bypassLogin` is `false` in Production.
6. Keep `docs/*.md` updated at every milestone so any session can resume seamlessly.
7. Use Conventional Commits (`feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `chore`, `build`, `ci`).

## Key Persistent Documents
- `docs/PROJECT_STATUS.md` — Current phase, completion %, build/test status, blockers.
- `docs/SOURCE_RECOVERY_REPORT.md` — Verified vs missing C++ sources, protocol & hash verifications.
- `docs/FEATURE_PARITY_MATRIX.md` — 29-item C++ ↔ C# parity tracker.
- `docs/ROADMAP.md` & `docs/COMMIT_PROGRESS.md` — Phase plan and live Git commit tracker.
- `docs/ARCHITECTURE.md` & `docs/DESIGN_SYSTEM.md` — System and UI design specifications.
- `docs/SECURITY_REPORT.md`, `docs/PERFORMANCE_REPORT.md`, `docs/TEST_REPORT.md`, `docs/DECISIONS.md`, `docs/NEXT_STEPS.md`.

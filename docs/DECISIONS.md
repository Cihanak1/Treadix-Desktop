# Treadix C# — Architectural Decision Records (ADR)

## ADR-001: Target Runtime & UI Stack (.NET 10 LTS + WPF)
- **Decision:** Build on .NET 10 LTS (`net10.0-windows`) with WPF + `CommunityToolkit.Mvvm`.
- **Rationale:** Treadix is a Windows-first commercial ERP requiring high-density virtualized DataGrids, Win32 Print Spooler raw printing, USB HID/COM barcode hardware, and self-contained Inno Setup deployment. .NET 10.0.401 SDK is installed and MIT-licensed (eliminating Qt LGPL/commercial licensing overhead).

## ADR-002: Hybrid Data Access (EF Core 10 + Dapper + Npgsql)
- **Decision:** Use EF Core for transactional CRUD/writes and schema management; Dapper for read-heavy grids, dashboard metrics, and movement histories. Support SQLite via EF Core + Microsoft.Data.Sqlite for Demo Mode.
- **Rationale:** Combines type-safe change tracking and transaction reliability with sub-10ms read performance on 10K+ row tire catalogs.

## ADR-003: Backward-Compatible Password Hashing (PBKDF2-HMAC-SHA256)
- **Decision:** Match the verified legacy C++ format (`PBKDF2-HMAC-SHA256`, 10,000 iterations, 16-byte hex-encoded salt, 32-byte lowercase hex hash) for verification, while supporting versioned higher-iteration hashes (`v2$100000$...`) for newly created/updated passwords.
- **Rationale:** Existing `schema.sql` and production customer databases authenticate seamlessly without forced password resets while strengthening security going forward.

## ADR-004: PDFsharp + MigraDoc (MIT) for PDF Reporting
- **Decision:** Use `PDFsharp-MigraDoc` (MIT license) instead of QuestPDF or raw HTML printing.
- **Rationale:** Zero commercial revenue threshold restrictions, pure managed C#, deterministic vector pagination, and eliminates HTML injection vulnerabilities present in legacy C++ `*PrintPreview`.

## ADR-005: GitHub Remote Repository Conflict Handling
- **Decision:** `https://github.com/Cihanak1/Treadix` already exists as a private Next.js Cloud Admin & Licensing Server repo. Do not modify, delete, or push to it. Continue local Git development in `C:\Users\cihan\Desktop\Treadix-CSharp` and request explicit user confirmation for the new remote repository name (e.g., `Cihanak1/Treadix-Desktop`).

## ADR-006: Backup Archive Format v2 + Legacy Compatibility
- **Decision:** Implement `.treadixbak` v2 as a standard ZIP containing `database.sql` and `manifest.json` (SHA-256 checksum, UTC timestamp, schema version) with optional AES-256-GCM encryption, while supporting plain `.sql` and standard ZIP imports.
- **Rationale:** `core/backup` C++ source was unavailable; v2 guarantees cryptographic integrity and verifiable restore without guessing undocumented legacy trailer bytes.

## ADR-007: Academic DevExpress WinForms Transition & WPF Reference Preservation
- **Decision:** Adopt real **DevExpress WinForms** (`Treadix.Desktop.DevExpress`) as the final academic submission UI per university course requirement, targeting .NET 10 LTS + Visual Studio 2026 (DevExpress v25.2.3+ / v26.1+). Keep existing `Treadix.Desktop` (WPF) frozen as a behavioral/visual reference until DevExpress parity is complete.
- **Rationale:** DevExpress offers no free student license (only 30-day official evaluation trial). All business logic, CRUD, document workflows, RBAC, import/export, reporting, hardware, and backup layers remain 100% UI-independent so development proceeds uninterrupted while DevExpress installation/trial timing is coordinated with the defense date.


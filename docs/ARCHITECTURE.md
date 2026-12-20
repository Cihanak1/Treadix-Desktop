# Treadix C# — System Architecture

## 1. Architectural Style
Clean, pragmatic **Modular Layered Architecture** targeting **.NET 10 LTS** and **WPF (Windows x64)**.

```text
Treadix.Desktop (WPF + MVVM + Design System)
    ├── Treadix.Application (Services, StockEngine, Validators, DTOs, Unified Document Workflows)
    │       └── Treadix.Domain (Entities, Enums, TireSize/DOT Parsers, Financial Rules, Contracts)
    ├── Treadix.Infrastructure (EF Core + Dapper Hybrid, Npgsql, SQLite Demo, Serilog, Bootstrapper)
    ├── Treadix.Security (PBKDF2 PasswordHasher, CloudLicenseClient, RSA Token Verifier, Updater)
    ├── Treadix.Hardware (Win32RawPrinter [LibraryImport], ZPL/EPL/ESC-POS, ZXing.Net, Scanners)
    ├── Treadix.Reporting (PDFsharp + MigraDoc, ClosedXML, CsvHelper)
    └── Treadix.Backup (pg_dump/psql, ZIP + AES-256-GCM + SHA-256, BackupScheduler)
```

## 2. Core Design Principles
1. **Strict UI / Domain Separation:** Zero SQL, zero business rules, and zero blocking I/O in WPF code-behind or ViewModels.
2. **Hybrid Data Access:**
   - **EF Core 10** for transactional writes, entity tracking, schema verification, and standard CRUD.
   - **Dapper** for high-throughput read queries (10K+ product catalog, stock summaries, dashboard aggregations, audit/movement history).
3. **Unified Operational Document Engine:** Replaces 80 copy-pasted C++ files (`Purchase`, `Sales`, `Transfer`, `Inventory`) with shared document abstractions (`DocumentStatus`, `IDocumentWorkflowService`, reusable WPF item/filter/detail views).
4. **Financial Precision:** All monetary fields use `decimal` (`NUMERIC(15,4)` / `NUMERIC(12,2)` in PostgreSQL) with `MidpointRounding.AwayFromZero` in `FinancialCalculator`.
5. **Memory-Safe Eventing:** `WeakReferenceMessenger` replaces raw-pointer C++ EventBus bridges, eliminating dangling-pointer crashes on module navigation.
6. **Zero Native C++ Code Dependency:** Only OS-level Win32 Print Spooler (`[LibraryImport("winspool.drv")]`) is P/Invoked for raw thermal printer byte streaming; PostgreSQL server binaries remain an optional bundled external process.

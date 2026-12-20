# Treadix Enterprise ERP (.NET 10 / WPF)

Modern, high-performance **Tire & Multi-Warehouse Inventory Management System (ERP / WMS)** engineered in **C# / .NET 10 LTS** and **WPF**.

## Core Capabilities
- **Tire-Specific Catalog:** Automated tire size parsing (`205/55R16 91V`, `195R14C`, `2055516`), DOT production week/year validation, RunFlat/XL/TL-TT attributes, 3-tier pricing & VAT/margin calculations.
- **Multi-Warehouse Operations:** Atomic stock engine across Purchase Orders, Sales Orders, Warehouse Transfers, and Physical Inventory Counts with full `stock_movements` audit ledger.
- **Hybrid Data Access:** PostgreSQL (`Npgsql` + EF Core 10 + Dapper) for production, plus isolated SQLite Demo Edition.
- **Reporting & Bulk Data:** Native vector PDF generation (`PDFsharp + MigraDoc`), `.xlsx` import/export (`ClosedXML`), UTF-8 BOM `.csv` (`CsvHelper`).
- **Hardware & Thermal Printing:** Win32 Print Spooler raw printing (`[LibraryImport("winspool.drv")]`) for ZPL II, EPL, and ESC/POS labels; USB HID, RS-232 COM, Bluetooth, and ZXing.Net barcode support.
- **Security & Operations:** PBKDF2-HMAC-SHA256 authentication (legacy-compatible), RBAC permissions, audit logging, AES-256-GCM + SHA-256 backup archives, and RSA-2048 cloud licensing.

## Solution Structure
- `src/Treadix.Domain` — Zero-dependency domain entities, parsers, financial rules, contracts.
- `src/Treadix.Application` — Domain services, `StockEngine`, validators, unified document workflows.
- `src/Treadix.Infrastructure` — PostgreSQL (EF Core + Dapper), SQLite Demo, Serilog, bootstrapper.
- `src/Treadix.Security` — Password hashing, cloud licensing, RSA verifier, update manifest client.
- `src/Treadix.Hardware` — Win32 raw printer, ZPL/EPL/ESC-POS engine, barcode scanners & ZXing.
- `src/Treadix.Reporting` — MigraDoc/PDFsharp documents, ClosedXML Excel, CsvHelper CSV.
- `src/Treadix.Backup` — PostgreSQL `pg_dump`/`psql`, authenticated ZIP/AES-256-GCM archives.
- `src/Treadix.Desktop` — Enterprise WPF desktop client (Light / Dark / System themes).
- `tests/Treadix.Tests` — xUnit automated test suite.

## Build & Test
```powershell
dotnet restore Treadix.slnx
dotnet build Treadix.slnx -c Release
dotnet test Treadix.slnx -c Release
```

## Licensing
**Proprietary / Commercial Software.** All rights reserved by Treadix. No open-source license is granted unless explicitly stated in a separate commercial agreement.

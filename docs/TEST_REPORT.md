# Treadix C# — Automated Test Report

- **Last Verified Run:** 2026-12-20 (`Release` configuration, .NET 10.0.12)
- **Result:** **38 / 38 PASS** (`0 Failed`, `0 Skipped`, `0 Warnings`, `0 Errors`)

| Test Suite | Tests | Status | Key Coverage |
|---|---:|---|---|
| `SolutionSmokeTests` | 1 | PASS | .NET 10 runtime verification |
| `TireSizeParserTests` | 13 | PASS | `205/55R16 91V`, `205 55 16` legacy regression, `195R14C`, `215/75R17.5`, compact formats, invalid bounds |
| `DotCodeParserTests` | 7 | PASS | `WWYY` week/year extraction, empty default, out-of-range rejection |
| `FinancialCalculatorTests` | 3 | PASS | Decimal `AwayFromZero` rounding, discount + VAT, document totals, profit margin |
| `SecurityCoreTests` | 3 | PASS | Verified legacy `schema.sql` PBKDF2-10k hash, v2 100k hash, RSA-2048 token signing & tamper rejection |
| `EndToEndCoreTests` | 6 | PASS | Atomic Purchase/Sale/Cancel/Transfer stock workflows, real Dashboard metrics, ZPL/EPL/ESC-POS + path traversal block, ZXing Code128/QR, PDFsharp `%PDF-`, ClosedXML/UTF-8 BOM CSV, AES-256-GCM `.treadixbak` |
| `CoreServicesAndRbacTests` | 4 | PASS | 6-entity `MasterDataService` + FluentValidation, `ProductCatalogService` + analytics, `AuthAndRbacService` legacy hash auto-upgrade + Role Permission Matrix regression, `ProductBulkImportService` (Full Excel + Quick Stock) |
| `Synthetic10KBenchmarkTests` | 1 | PASS | 10,006-product paged load (149 ms), tire size search (58 ms), barcode lookup (66 ms) |

# Treadix C# — Test Report

- **Framework:** xUnit + FluentAssertions + Isolated SQLite In-Memory / PostgreSQL Test DB
- **Current Suite Status:** Pending Phase 01 setup.
- **Planned Coverage Areas:**
  1. `TireSizeParser` & `DotCodeParser` edge cases (including legacy `noAspectRe` bug regression).
  2. `FinancialCalculator` decimal precision, VAT, discount, and rounding rules.
  3. `PasswordHasher` PBKDF2-HMAC-SHA256 legacy `schema.sql` verification + modern v2 upgrade + constant-time comparison.
  4. `StockEngine` atomic transactions (Purchase, Sales, Transfer, InventoryCount, Cancellation, Negative Stock rules).
  5. `RsaTokenVerifier` & `CloudLicenseClient` protocol contract tests (mock HTTP + ephemeral RSA-2048 keypair).
  6. `LabelDesignerEngine` (ZPL II, EPL, ESC/POS) & path-traversal security tests.
  7. `BackupArchiveService` ZIP + AES-256-GCM + SHA-256 round-trip & tamper detection tests.
  8. `PdfDocumentGenerator` (PDFsharp/MigraDoc) & `ClosedXML` / `CsvHelper` import-export round-trip tests.
  9. End-to-end repository integration tests across all 21 tables.

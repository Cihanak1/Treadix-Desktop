# Treadix C# — Security Report

## Legacy C++ Vulnerabilities Eliminated in C# Reengineering
1. **Default Login Bypass & Admin Escalation** (`ApplicationShell.cpp:386,408,444-456`): Eliminated. Production defaults to `bypassLogin = false`; no hardcoded `admin/admin` fallback.
2. **Role Permission Matrix Wipe Bug** (`AdminHomePage.cpp:356-477`): Eliminated. Existing role permissions are always loaded before editing.
3. **Path Traversal in Label Designer** (`LabelDesignerWidget.cpp:143-150`): Eliminated via strict filename allowlist and canonical root path containment check.
4. **HTML Injection in Print Previews** (`*PrintPreview.cpp`): Eliminated by replacing raw HTML concatenation with MigraDoc/PDFsharp structured vector documents.
5. **SQL Injection Hygiene:** All EF Core and Dapper queries strictly parameterized (`@param`); zero string interpolation in SQL.
6. **Password Storage:** Verified PBKDF2-HMAC-SHA256 backward compatibility (10,000 iterations) + automatic upgrade path to 100,000 iterations with `CryptographicOperations.FixedTimeEquals`.
7. **Backup Integrity:** SHA-256 manifest + optional AES-256-GCM authenticated encryption.
8. **Licensing Integrity:** Never bypassed; matches verified `Cihanak1/Treadix` RSA-2048 SHA-256 signed token protocol with configurable public key.
9. **Secret Hygiene:** `.gitignore` blocks `.env`, `*.key`, `*.pem`, `*.lic`, `appsettings.Local.json`. Serilog masks passwords, tokens, and connection strings.

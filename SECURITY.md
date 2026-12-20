# Security Policy

## Reporting a Vulnerability
Do not open public issues for security vulnerabilities. Report security findings privately to the Treadix engineering team with reproduction steps and impact assessment.

## Security Baselines
- Passwords use PBKDF2-HMAC-SHA256 with constant-time verification (`CryptographicOperations.FixedTimeEquals`).
- All SQL queries are strictly parameterized (EF Core / Dapper).
- Sensitive credentials, tokens, and connection strings are masked in Serilog output and excluded from Git via `.gitignore`.
- License tokens are cryptographically verified using RSA-2048 SHA-256 signatures.
- Backup archives are verified using SHA-256 checksums and optional AES-256-GCM authenticated encryption.

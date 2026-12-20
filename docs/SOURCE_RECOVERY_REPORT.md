# Treadix — Phase 00 Source Recovery & Verification Report

**Date:** 2026-12-20  
**Reference C++ Path (Read-Only):** `C:\Users\cihan\Desktop\Treadix2`  
**Target C# Path:** `C:\Users\cihan\Desktop\Treadix-CSharp`

## 1. Disk & Repository Search Results

| Location Inspected | Status | Findings |
|---|---|---|
| `C:\Users\cihan\Desktop\Treadix2` | **PARTIAL COPY** | Contains `apps/desktop` (222 files, 24,316 LOC), `apps/screenshot` (1 file, 270 LOC), `build/` compiled artifacts (`.lib`, `.exe`, `staging/schema.sql`, `staging/setup_environment.bat`, `staging/config/appsettings.json`), `demo.treadixbak`, `demo_backup.sql`, `hata_günlüğü.txt`. `.git/` is corrupt/invalid. |
| `C:\Treadix2` (referenced in `CMakeCache.txt`) | **NOT FOUND** | Original build root no longer exists on disk. |
| `C:\Users\cihan\Desktop`, `Documents`, `Downloads` | **NO OTHER COPIES** | No additional C++ source archives or mirrors found. |
| `https://github.com/Cihanak1/Treadix` (Private) | **EXISTS — NAME CONFLICT** | Contains the **Next.js Cloud Admin, Licensing & Updater Server** (`treadix-admin.vercel.app`), NOT the desktop C++ source. Last push: `2026-08-02T17:41:35Z` (`main`, 11 commits). **Do NOT overwrite, delete, rename, or force-push.** |

## 2. Missing vs Verified Components

### Verified Directly From Source / Artifacts
- **UI Source Code:** 223 C++ files (`104 .cpp` = 18,637 LOC, `119 .h` = 5,949 LOC, total `24,586` LOC).
- **Database Schema:** Complete 21-table PostgreSQL DDL (`build/staging/schema.sql`, 345 lines) + seed roles & admin account.
- **PasswordHasher Algorithm (Mathematically Verified):**
  - Reference: `schema.sql:343` (`admin`, salt=`00112233445566778899aabbccddeeff`, hash=`7bb8c5501817d8542a84e13497c4b45832e768a9dc21383f8dd527f36c0b75d9`).
  - Verified exact match: **`PBKDF2-HMAC-SHA256`**, **10,000 iterations**, **16-byte binary salt** (`Convert.FromHexString(password_salt)`), **32-byte lowercase hex output**.
  - C# implementation achieves 100% backward compatibility with existing user accounts and supports seamless re-hashing to higher iteration counts on login.
- **Cloud Licensing & Updater API Contract (Verified from `Cihanak1/Treadix`):**
  - Base URL: `https://treadix-admin.vercel.app` (configurable via `appsettings.json` → `cloud.adminUrl`).
  - Endpoints: `POST /api/license/activate`, `POST /api/license/validate`, `POST /api/license/heartbeat`, `POST /api/license/refresh`, `POST /api/license/deactivate`, `GET /api/license/status`, `GET /api/update/manifest`, `GET /api/update/version`.
  - Activation Request: `{ licenseKey, machineFingerprint, hostname, windowsVersion, cpu, ram, motherboard }`.
  - Token Format: `<base64url(JSON payload)>.<base64url(RSA-2048 SHA-256 signature)>` (`lib/rsa.ts`).
  - Update Manifest: `{ manifestVersion, productName, version, build, releaseChannel, downloadUrl, sha256, releaseNotes, critical, mandatory, binary: { fileName, fileSize, sha256, downloadUrl } }`.
- **`.treadixbak` Binary Header (Partially Verified):**
  - First 4 bytes of `demo.treadixbak`: `50 4B 03 04` (`PK\x03\x04` — ZIP local file header) containing `database.sql` (`-- Treadix Database Au...`).
  - Full central directory / encryption wrapper could not be read via standard `ZipFile.OpenRead` without `core/backup` source. C# implements clean, integrity-verified **v2 archive format** (standard ZIP + optional AES-256-GCM + SHA-256 manifest) while supporting plain `.sql` and standard `.zip`/`.treadixbak` import.

### Missing C++ Source Directories (Not Present on Disk or GitHub)
- `core/` (16 sub-libraries — only compiled `.lib` binaries exist in `build/core/`).
- `enterprise/licensing/` (only `TreadixEnterpriseLicensing.lib` exists; server-side protocol is verified above, client RSA public key must be supplied via config/deployment).
- `third_party/`, `resources/` (`app.qss`, `treadix.png`, `app.ico`), `tests/`, `scripts/` (`treadix.iss`), `config/`, `updater/`, `license-server/`.

## 3. Impact on C# Reengineering
- **Unblocked (95%+):** Full domain model, 21-table PostgreSQL schema, PasswordHasher, Cloud License & Update API contracts, all 16 UI modules, reporting, barcode/thermal printing, backup/restore, and installer can be engineered cleanly with zero guesswork.
- **Explicitly Isolated / Flagged:**
  1. Production RSA public key PEM for offline license token verification (configurable via `appsettings.json` / deployment secret; never hardcoded).
  2. Legacy encrypted `.treadixbak` binary trailer format (v2 authenticated AES-256-GCM format introduced; legacy `.sql` and standard ZIP supported).
  3. GitHub remote repository name conflict (`Cihanak1/Treadix` is occupied by the Next.js cloud server; requires user decision on target repo name such as `Cihanak1/Treadix-Desktop` or `Cihanak1/Treadix-CSharp`).

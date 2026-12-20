# Treadix C# — Project Status

- **Last Updated:** 2026-12-20
- **Current Phase:** PHASE 00 — Source Recovery & Scope Verification → Transitioning to PHASE 01
- **Overall Functional Completion:** 5%
- **Git Commits:** Tracked live in `docs/COMMIT_PROGRESS.md` (Target: ~230)
- **Build Status:** Solution not yet created (scheduled in Phase 01)
- **Test Status:** Not yet created (scheduled in Phase 01)
- **Active Blockers:**
  1. **GitHub Name Conflict (Non-blocking for local dev):** `https://github.com/Cihanak1/Treadix` already exists as a private Next.js Cloud Admin/Licensing repo. Awaiting user decision on target GitHub repository name (e.g., `Cihanak1/Treadix-Desktop`).
  2. **Missing Local C++ Core Sources (Partially mitigated):** `core/` and `enterprise/licensing/` C++ sources are not on disk. PasswordHasher (PBKDF2-HMAC-SHA256 10k) and Cloud License/Update APIs have been verified mathematically and from `Cihanak1/Treadix`. Production RSA public key PEM must be supplied via deployment config.
  3. **Inno Setup CLI (`ISCC.exe`):** Not currently installed at `C:\Program Files (x86)\Inno Setup 6\ISCC.exe` (will be checked/documented for Phase 08).
- **Next Task:** Create `.NET 10` multi-project solution (`Treadix.sln`), NuGet package management (`Directory.Packages.props`), GitHub Actions CI, and xUnit test harness (Phase 01).

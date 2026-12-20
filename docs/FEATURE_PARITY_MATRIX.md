# Treadix — 29-Item Feature Parity Matrix (C++ → C#)

| # | Feature | Legacy C++ Reference | C# Target Module | Dev Status | Test Status | Equivalence Notes |
|---:|---|---|---|---|---|---|
| 1 | Startup, DI & Runtime Checks | `apps/desktop/main.cpp` | `Treadix.Desktop/App.xaml.cs` | Planned | Pending | Replaced manual `ServiceContainer` with `Microsoft.Extensions.DependencyInjection` |
| 2 | Application Shell, Nav, Favorites & Recents | `shell/ApplicationShell.*`, `NavigationPanel.*`, `Workspace.*` | `Treadix.Desktop/Views/Shell/*` | Planned | Pending | Full MVVM shell with persistent JSON user preferences |
| 3 | Command Palette (`Ctrl+K`) | `shell/ApplicationShell.cpp:31-180` | `Treadix.Desktop/Views/Dialogs/CommandPaletteDialog.xaml` | Planned | Pending | Instant keyboard navigation across all modules |
| 4 | Theme System (Light/Dark/System) & Icons | `theme/DesignTokens.h`, `ThemeManager.*`, `IconProvider.*` | `Treadix.Desktop/Themes/*` | Planned | Pending | Custom vector icons (no emojis), System theme follow added |
| 5 | Status Bar & Live Clock | `shell/StatusBarController.*` | `Treadix.Desktop/ViewModels/MainWindowViewModel.cs` | Planned | Pending | Version, Demo badge, DB status, active user, live clock |
| 6 | Authentication & RBAC | `shell/LoginDialog.*`, `ApplicationShell.cpp:374-485` | `Treadix.Security`, `Treadix.Application` | Planned | Pending | Fixed security flaw: `bypassLogin=false` by default; PBKDF2-SHA256 compatible |
| 7 | Cloud Licensing, Offline RSA Grace & Heartbeat | `shell/LicenseActivationDialog.*`, `enterprise/licensing/*` | `Treadix.Security/Licensing/*` | Planned | Pending | Matches verified `Cihanak1/Treadix` API; public key configurable |
| 8 | Demo Mode (`TREADIX_DEMO`) | `#ifdef TREADIX_DEMO` across 5 files | `Treadix.Infrastructure` (SQLite) + Runtime Profile | Planned | Pending | Isolated SQLite DB + Demo banner without compromising Prod security |
| 9 | Interactive Tutorial Overlay | `shared/TutorialOverlay.*` | `Treadix.Desktop/Controls/TutorialOverlay.xaml` | Planned | Pending | Decoupled from hardcoded warehouse names |
| 10 | Queued Toast Notifications | `shared/ToastManager.*` | `Treadix.Desktop/Services/ToastService.cs` | Planned | Pending | Safe WPF overlay queue (no raw pointer leaks) |
| 11 | Generic CRUD & Virtualized DataGrid | `modules/framework/*`, `shared/PaginationBar.*` | `Treadix.Desktop/ViewModels/Base/CrudViewModelBase.cs` | Planned | Pending | Fixes `std::sort` UB, `Ctrl+F`, `Del` key, full-dataset export |
| 12 | Tire Size & DOT Code Parsers | `shared/TireSizeParser.h`, `DotCodeParser.h` | `Treadix.Domain/Parsing/*` | Planned | Pending | Fixes `noAspectRe` precedence bug; `[GeneratedRegex]` |
| 13 | CSV / Excel / PDF Export | `shared/ExportDialog.*`, `*ListPage.cpp` | `Treadix.Reporting/*` | Planned | Pending | Upgrades stubs to real ClosedXML `.xlsx`, PDFsharp `.pdf`, UTF-8 BOM `.csv` |
| 14 | Document Print Preview | `Inventory/Purchase/Sales/TransferPrintPreview.*` | `Treadix.Reporting/Pdf/*` | Planned | Pending | Unified MigraDoc/PDFsharp engine (HTML injection eliminated) |
| 15 | Master Data (6 Modules) | `brand`, `season`, `pattern`, `warehouse`, `supplier`, `customer` | `Treadix.Desktop/Views/MasterData/*` | Planned | Pending | Full FluentValidation (trim, tax no, email, phone) |
| 16 | Product (Tire) Management | `modules/product/*` | `Treadix.Desktop/Views/Products/*` | Planned | Pending | Real barcode/QR preview, service-backed analytics, live filter |
| 17 | Bulk Product & Stock Import (CSV/XLSX) | `modules/product/ProductImportDialog.*` | `Treadix.Reporting/Import/ProductImportService.cs` | Planned | Pending | Replaces PowerShell `Expand-Archive` with native async ClosedXML |
| 18 | Executive Dashboard | `modules/dashboard/*` | `Treadix.Desktop/Views/Dashboard/*` | Planned | Pending | Real weekly sales/purchase trend data, single-pass async queries |
| 19 | Stock Management & Movements | `modules/stock/*` | `Treadix.Desktop/Views/Stock/*` | Planned | Pending | Service-backed history, real userId, zero dangling EventBus handlers |
| 20 | Purchase Orders | `modules/purchase/*` | `Treadix.Desktop/Views/Operations/PurchaseView.xaml` | Planned | Pending | Unified Document Engine + persisted discount/VAT |
| 21 | Sales Orders | `modules/sales/*` | `Treadix.Desktop/Views/Operations/SalesView.xaml` | Planned | Pending | Unified Document Engine + atomic stock deduction |
| 22 | Warehouse Transfers | `modules/transfer/*` | `Treadix.Desktop/Views/Operations/TransferView.xaml` | Planned | Pending | Unified Document Engine + source != destination validation |
| 23 | Physical Inventory Counts | `modules/inventory/*` | `Treadix.Desktop/Views/Operations/InventoryCountView.xaml` | Planned | Pending | Fixes `warehouseId=0` edit bug and N+1 stock queries |
| 24 | Admin Center (Users, Roles, Audit, Settings, Diag) | `modules/admin/AdminHomePage.*` | `Treadix.Desktop/Views/Admin/*` | Planned | Pending | Fixes critical Role Permission Matrix wipe bug + adds License tab |
| 25 | Backup, Restore, Encryption & Scheduler | `AdminHomePage.cpp:580-924`, `core/backup/*` | `Treadix.Backup/*` | Planned | Pending | `pg_dump`/`psql` + ZIP + AES-256-GCM + SHA-256 integrity verification |
| 26 | Barcode Scanner Hardware (HID/COM/BT/Camera) | `modules/barcode/BarcodeTestPage.*`, `BarcodeSettingsPage.*` | `Treadix.Hardware/Scanners/*` | Planned | Pending | Fixes `BarcodeTestPage:194` crash; persists settings; ZXing.Net camera support |
| 27 | RAW Thermal Printing & Label Designer | `modules/barcode/LabelDesignerWidget.*`, `Win32RawPrinter` | `Treadix.Hardware/Printing/*` | Planned | Pending | `[LibraryImport("winspool.drv")]` + ZPL II/EPL/ESC-POS + path traversal fix |
| 28 | Domain Events & Audit Trail | `core/events/*`, `AuditInterceptor` | `CommunityToolkit.Mvvm` Messenger + `IAuditService` | Planned | Pending | Weak-reference subscriptions eliminate memory leaks & crashes |
| 29 | PostgreSQL Auto-Bootstrap & Self-Healing | `setup_environment.bat`, `core/database/*` | `Treadix.Infrastructure/Database/DatabaseBootstrapper.cs` | Planned | Pending | Automated idempotent schema & seed verification + Inno Setup integration |

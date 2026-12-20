# Treadix C# — Performance Benchmark Report (Measured)

**Environment:** Windows x64, .NET 10.0.12 Runtime, Release Build, Isolated SQLite In-Memory (30,000 rows: 10,000 products + 10,000 barcodes + 10,000 warehouse stocks)

| Metric | Target | Measured (C# .NET 10) | Status |
|---|---|---|---|
| 10,000 Products + Barcodes + Stocks Bulk Seed | Reference | **3,935 ms** | Measured |
| 10,006 Products Paged Grid Load (Page 1, 50 rows) | < 250 ms | **149 ms** | **PASS** |
| Tire Size Smart Search (`205/55R16` over 10,006 items) | < 100 ms | **58 ms** | **PASS** |
| Exact Barcode Lookup (`8695000007777` over 10,006 items) | < 100 ms | **66 ms** | **PASS** |
| Reference WPF Cold Startup + Demo DB Init | < 3,500 ms | **3,111 ms** | Measured |
| Reference WPF Working Set RAM | < 220 MB | **190.3 MB** | Measured |
| Commercial PDF Invoice Generation (`PDFsharp + MigraDoc`) | < 500 ms | **404 ms** | **PASS** |
| Encrypted `.treadixbak` v2 Round-Trip (AES-256-GCM + SHA-256) | < 250 ms | **90 ms** | **PASS** |

*PostgreSQL + DevExpress WinForms UI benchmarks will be added once DevExpress WinForms is installed and PostgreSQL server is connected.*

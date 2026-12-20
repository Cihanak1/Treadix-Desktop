# Treadix C# — Performance Benchmark Report

## Baseline & Target Metrics

| Metric | Target (Mid-Spec Windows PC) | Legacy C++ Reference | C# (.NET 10) Measured | Status |
|---|---|---|---|---|
| Cold Startup to Dashboard | < 1,800 ms | Pending isolated run | Pending Phase 07 | Planned |
| Warm Startup | < 900 ms | Pending isolated run | Pending Phase 07 | Planned |
| Idle RAM (Private Working Set) | < 180 MB | ~80–140 MB (est.) | Pending Phase 07 | Planned |
| Idle CPU | < 0.5% | Pending | Pending Phase 07 | Planned |
| 10,000 Products Grid Load | < 250 ms | UI blocking | Pending Phase 07 | Planned |
| Live Product Search Latency | < 50 ms | Debounced 300 ms | Pending Phase 07 | Planned |
| Barcode Scan → Lookup | < 30 ms | Pending | Pending Phase 07 | Planned |
| 20-Item Sale Confirmation | < 150 ms | Pending | Pending Phase 07 | Planned |
| 50-Item Invoice PDF Generation | < 300 ms | Stub / HTML | Pending Phase 07 | Planned |
| 1,000-Row `.xlsx` Import | < 3,000 ms (0 ms UI freeze) | Up to 30s blocking PS | Pending Phase 07 | Planned |

*All performance claims will be backed by actual measured benchmark runs in Phase 07.*

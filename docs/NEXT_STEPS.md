# Treadix C# — Next Steps

1. **Complete Phase 01 (Foundation):**
   - Create `Directory.Build.props`, `Directory.Packages.props` (Central Package Management), and `Treadix.sln` with all 9 projects.
   - Configure verified .NET 10-compatible NuGet packages (`CommunityToolkit.Mvvm`, `Npgsql`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Sqlite`, `Dapper`, `FluentValidation`, `PDFsharp-MigraDoc`, `ClosedXML`, `CsvHelper`, `ZXing.Net`, `Serilog`, `xUnit`).
   - Add GitHub repository templates (`README.md`, `CONTRIBUTING.md`, `SECURITY.md`, `CHANGELOG.md`, GitHub Actions CI workflow, Issue/PR templates).
   - Verify clean `dotnet build` (Debug & Release) and `dotnet test`.
2. **Proceed to Phase 02 (Domain & Core Business Logic):**
   - Implement all 21 database entities, enums, `TireSizeParser`, `DotCodeParser`, `FinancialCalculator`, domain events, and service contracts with full unit test coverage.
3. **Await User Decision on GitHub Remote Name:**
   - `Cihanak1/Treadix` is occupied by the Next.js cloud server; once user approves a name (e.g., `Cihanak1/Treadix-Desktop`), create the private repo and push.

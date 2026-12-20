# Contributing to Treadix

## Engineering Standards
- Target **.NET 10 LTS** (`C# 14`, nullable reference types enabled).
- Use `decimal` for all monetary calculations — never `double` or `float`.
- Use `async`/`await` with `CancellationToken` for all database, file, network, and hardware I/O.
- Keep business rules out of WPF code-behind; follow strict MVVM (`CommunityToolkit.Mvvm`).
- Follow **Conventional Commits** (`feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `chore`, `build`, `ci`).
- All PRs must pass `dotnet build -c Release` and `dotnet test -c Release` with zero failures.
- Never commit secrets, connection strings with passwords, license keys, or customer data.

# Budget App By MKD

Budget App By MKD is a simple money income and expense tracker. It's perfect for calculating your budget based on your income and expenses. This budget app is basically your grandma keeping track of your money and telling you how much you are earning and spending on bills, as well as any other finances.

Manual entry system allows for precise entries of income/expense so the calculations can be done correctly.

## Live Web App (PWA)

- **GitHub Pages:** https://mattkaydev.github.io/BudgetAppByMKD/
- Installable as a Progressive Web App (PWA) on mobile and desktop with offline support, install/update prompts, and local browser storage.

## Features

- Live budget dashboard with remaining budget progress bar and over-budget warning
- Income & expense tracking with **categories**, **optional due days** (with Due Soon / Overdue badges), and **sorting & filtering**
- One-tap paid checkmarks, **manual "Reset paid"** action, and automatic monthly reset on your configured pay day
- **Monthly History** page with Income vs. Expenses bar chart and automatic pre-reset snapshots
- **Currency selector** (`£`, `$`, `€`, `zł`, `CA$`, `A$`, `CHF`, `¥`) and **Dark / Light / System theme**
- **JSON Backup & Restore** (export/import items, settings, and monthly history across PWA & MAUI)
- Runs both as an offline-capable **PWA** (`BudgetApp.Web`) and as a native **.NET MAUI Blazor Hybrid** app (`MauiBudgetApp`) sharing the same UI and business logic (`BudgetApp.Shared`)

## Solution Structure

- `BudgetApp.Shared` — .NET 10 Razor Class Library containing shared Blazor pages, components, styles, models, and `PayItemService`
- `BudgetApp.Web` — .NET 10 Blazor WebAssembly Standalone PWA using browser `localStorage` and an offline service worker, automatically tested and deployed to GitHub Pages via `.github/workflows/deploy-pages.yml`
- `MauiBudgetApp` — .NET 10 MAUI Blazor Hybrid app (Android, iOS, Mac Catalyst, Windows) using SQLite (`TodoSQLite.db3`) and MAUI `Preferences`
- `BudgetApp.Tests` — xUnit test suite covering budget math, pay-day reset clamping, sorting, overdue detection, snapshots, and backup/restore

## Running Locally

### Tests
```bash
dotnet test BudgetApp.Tests/BudgetApp.Tests.csproj
```

### Web PWA
```bash
dotnet run --project BudgetApp.Web/BudgetApp.Web.csproj
```

### .NET MAUI Blazor Hybrid
```bash
dotnet build MauiBudgetApp/MauiBudgetApp.csproj -f net10.0-maccatalyst
```

# Budget App By MKD

Budget App By MKD is a simple money income and expense tracker. It's perfect for calculating your budget based on your income and expenses. This budget app is basically your grandma keeping track of your money and telling you how much you are earning and spending on bills, as well as any other finances.

Manual entry system allows for precise entries of income/expense so the calculations can be done correctly.

Expenses can be marked off as paid and then automatically reset on the day of the month set in Settings.

## Live Web App (PWA)

- **GitHub Pages:** https://mattkaydev.github.io/BudgetAppByMKD/
- Installable as a Progressive Web App (PWA) on mobile and desktop with offline support and local browser storage.

## Features

- Calculates all your income and expenses with a live budget progress bar
- Shows remaining budget and unpaid expense totals ("Left to pay")
- Mark off paid expenses directly from the list or item page
- Automatically resets paid expenses on your configured pay day (Settings)
- Runs both as an offline-capable **PWA** (`BudgetApp.Web`) and as a native **.NET MAUI Blazor Hybrid** app (`MauiBudgetApp`) sharing the same UI and business logic (`BudgetApp.Shared`)

## Solution Structure

- `BudgetApp.Shared` — .NET 10 Razor Class Library containing shared Blazor pages, components, styles, models, and `PayItemService`
- `BudgetApp.Web` — .NET 10 Blazor WebAssembly Standalone PWA using browser `localStorage` and an offline service worker, automatically deployed to GitHub Pages via `.github/workflows/deploy-pages.yml`
- `MauiBudgetApp` — .NET 10 MAUI Blazor Hybrid app (Android, iOS, Mac Catalyst, Windows) using SQLite (`TodoSQLite.db3`) and MAUI `Preferences`

## Running Locally

### Web PWA
```bash
dotnet run --project BudgetApp.Web/BudgetApp.Web.csproj
```

### .NET MAUI Blazor Hybrid
```bash
dotnet build MauiBudgetApp/MauiBudgetApp.csproj -f net10.0-maccatalyst
```

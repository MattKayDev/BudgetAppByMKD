using System.Globalization;
using System.Text.Json;
using BudgetApp.Shared.Models;

namespace BudgetApp.Shared.Services;

public class PayItemService
{
    private static readonly JsonSerializerOptions BackupJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static readonly IReadOnlyList<(string Symbol, string Label)> SupportedCurrencies =
    [
        ("£", "GBP (£)"),
        ("$", "USD ($)"),
        ("€", "EUR (€)"),
        ("zł", "PLN (zł)"),
        ("CA$", "CAD (CA$)"),
        ("A$", "AUD (A$)"),
        ("CHF ", "CHF"),
        ("¥", "JPY (¥)")
    ];

    private readonly IPayItemRepository _repository;
    private readonly ISettingsService _settings;
    private readonly ISnapshotRepository _snapshots;

    public PayItemService(
        IPayItemRepository repository,
        ISettingsService settings,
        ISnapshotRepository snapshots)
    {
        _repository = repository;
        _settings = settings;
        _snapshots = snapshots;
    }

    public Task<List<PayItem>> GetAllItemsAsync() => _repository.GetItemsAsync();

    public async Task<List<PayItem>> GetExpenseItemsAsync()
    {
        var items = await _repository.GetItemsAsync();
        return items.Where(i => i.IsExpense).ToList();
    }

    public async Task<List<PayItem>> GetIncomeItemsAsync()
    {
        var items = await _repository.GetItemsAsync();
        return items.Where(i => i.IsIncome).ToList();
    }

    public Task<PayItem?> GetItemAsync(int id) => _repository.GetItemAsync(id);

    public async Task<bool> SaveItemAsync(PayItem item)
    {
        if (item is null)
            return false;

        if (string.IsNullOrWhiteSpace(item.Category))
            item.Category = item.IsExpense ? "General" : "Salary";

        if (item.DueDay.HasValue)
            item.DueDay = Math.Clamp(item.DueDay.Value, 1, 31);

        await _repository.SaveItemAsync(item);
        return true;
    }

    public async Task<bool> DeleteItemAsync(PayItem item)
    {
        if (item is null)
            return false;

        await _repository.DeleteItemAsync(item);
        return true;
    }

    public decimal GetTotalFor(IEnumerable<PayItem> payItems) => payItems.Sum(i => i.Amount);

    public decimal GetPaidTotal(IEnumerable<PayItem> payItems) =>
        payItems.Where(i => i.IsExpense && i.IsPaid).Sum(i => i.Amount);

    public decimal GetLeftToPay(List<PayItem> payItems)
    {
        if (payItems.Count == 0 || !payItems.All(i => i.IsExpense))
            return 0;

        var totalToPay = GetTotalFor(payItems);
        var paidAmount = payItems.Where(i => i.IsPaid).Sum(i => i.Amount);
        return totalToPay - paidAmount;
    }

    public static List<PayItem> SortExpenses(
        IEnumerable<PayItem> items,
        ExpenseSortOption sort,
        string? categoryFilter = null)
    {
        var query = items.Where(i => i.IsExpense);

        if (!string.IsNullOrWhiteSpace(categoryFilter) &&
            !string.Equals(categoryFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(i => string.Equals(i.Category, categoryFilter, StringComparison.OrdinalIgnoreCase));
        }

        return sort switch
        {
            ExpenseSortOption.UnpaidFirst => query
                .OrderBy(i => i.IsPaid)
                .ThenBy(i => i.DueDay ?? int.MaxValue)
                .ThenByDescending(i => i.Amount)
                .ToList(),
            ExpenseSortOption.DueDay => query
                .OrderBy(i => i.DueDay ?? int.MaxValue)
                .ThenBy(i => i.IsPaid)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ExpenseSortOption.AmountDesc => query
                .OrderByDescending(i => i.Amount)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ExpenseSortOption.NameAsc => query
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            _ => query.ToList()
        };
    }

    public static bool IsOverdue(PayItem item, DateTime today) =>
        item.IsExpense && !item.IsPaid && item.DueDay.HasValue && item.DueDay.Value < today.Day;

    public static bool IsDueSoon(PayItem item, DateTime today, int withinDays = 3)
    {
        if (!item.IsExpense || item.IsPaid || !item.DueDay.HasValue)
            return false;

        var diff = item.DueDay.Value - today.Day;
        return diff >= 0 && diff <= withinDays;
    }

    public static string FormatOrdinalDay(int day)
    {
        if (day % 100 is 11 or 12 or 13)
            return $"{day}th";

        return (day % 10) switch
        {
            1 => $"{day}st",
            2 => $"{day}nd",
            3 => $"{day}rd",
            _ => $"{day}th"
        };
    }

    public static string FormatMoney(decimal amount, string currencySymbol) =>
        amount < 0
            ? $"-{currencySymbol}{Math.Abs(amount):N2}"
            : $"{currencySymbol}{amount:N2}";

    public async Task<BudgetSnapshot> SaveCurrentMonthSnapshotAsync(DateTime? forDate = null)
    {
        var targetDate = (forDate ?? DateTime.Today).Date;
        var allItems = await _repository.GetItemsAsync();
        var income = allItems.Where(i => i.IsIncome).Sum(i => i.Amount);
        var expenses = allItems.Where(i => i.IsExpense).Sum(i => i.Amount);
        var paid = allItems.Where(i => i.IsExpense && i.IsPaid).Sum(i => i.Amount);

        var snapshot = new BudgetSnapshot
        {
            MonthKey = targetDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            Label = targetDate.ToString("MMM yyyy", CultureInfo.InvariantCulture),
            TotalIncome = income,
            TotalExpenses = expenses,
            PaidExpenses = paid,
            SavedAt = DateTime.UtcNow
        };

        await _snapshots.SaveSnapshotAsync(snapshot);
        return snapshot;
    }

    public Task<List<BudgetSnapshot>> GetSnapshotsAsync() => _snapshots.GetSnapshotsAsync();

    public Task DeleteSnapshotAsync(int id) => _snapshots.DeleteSnapshotAsync(id);

    /// <summary>
    /// Manually marks all expense items as unpaid, optionally saving a monthly snapshot first.
    /// </summary>
    public async Task<int> ResetAllPaidAsync(bool saveSnapshotFirst = true, DateTime? nowOverride = null)
    {
        var expenses = await GetExpenseItemsAsync();
        if (saveSnapshotFirst && expenses.Count > 0)
        {
            await SaveCurrentMonthSnapshotAsync(nowOverride ?? DateTime.Today);
        }

        int resetCount = 0;
        foreach (var item in expenses)
        {
            if (item.IsPaid)
            {
                item.IsPaid = false;
                await _repository.SaveItemAsync(item);
                resetCount++;
            }
        }

        return resetCount;
    }

    /// <summary>
    /// Checks if today has reached or passed the configured pay day reset date,
    /// saves a monthly snapshot, and clears the IsPaid flag on all expenses.
    /// </summary>
    public async Task<bool> CheckAndResetPaidExpensesAsync(List<PayItem> expenseItems, DateTime? todayOverride = null)
    {
        var today = (todayOverride ?? DateTime.Today).Date;
        var firstDay = new DateTime(today.Year, today.Month, 1);
        var resetOnDay = await _settings.GetPayDayAsync(firstDay);
        var clearedPaid = await _settings.GetClearedPaidAsync(true);

        if (today >= resetOnDay.Date && !clearedPaid)
        {
            if (expenseItems.Count > 0)
            {
                await SaveCurrentMonthSnapshotAsync(today);
            }

            foreach (var item in expenseItems)
            {
                if (item.IsPaid)
                {
                    item.IsPaid = false;
                    await _repository.SaveItemAsync(item);
                }
            }

            await _settings.SetClearedPaidAsync(true);
            await _settings.SetPayDayAsync(ComputeNextResetDate(resetOnDay.Day, today.AddDays(1)));
            return true;
        }

        return false;
    }

    public async Task<string> ExportBackupJsonAsync()
    {
        var backup = new BudgetBackup
        {
            Version = 1,
            ExportedAt = DateTime.UtcNow,
            CurrencySymbol = await _settings.GetCurrencySymbolAsync(),
            ThemeMode = await _settings.GetThemeModeAsync(),
            GroupExpensesByCategory = await _settings.GetGroupExpensesByCategoryAsync(),
            PayDay = await _settings.GetPayDayAsync(DateTime.Today),
            Items = await _repository.GetItemsAsync(),
            Snapshots = await _snapshots.GetSnapshotsAsync()
        };

        return JsonSerializer.Serialize(backup, BackupJsonOptions);
    }

    public async Task<(int ItemsImported, int SnapshotsImported)> ImportBackupJsonAsync(string json, bool replaceExisting)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("Backup file is empty.");

        var backup = JsonSerializer.Deserialize<BudgetBackup>(json, BackupJsonOptions)
            ?? throw new InvalidOperationException("Could not parse backup JSON.");

        var items = backup.Items ?? new List<PayItem>();
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Category))
                item.Category = item.IsExpense ? "General" : "Salary";
            item.IsVisible = true;
        }

        if (replaceExisting)
        {
            await _repository.ReplaceAllAsync(items);
            await _snapshots.ClearAllAsync();
        }
        else
        {
            foreach (var item in items)
            {
                item.ID = 0;
                await _repository.SaveItemAsync(item);
            }
        }

        int snapshotCount = 0;
        if (backup.Snapshots is not null)
        {
            foreach (var snap in backup.Snapshots)
            {
                await _snapshots.SaveSnapshotAsync(snap);
                snapshotCount++;
            }
        }

        if (!string.IsNullOrWhiteSpace(backup.CurrencySymbol))
            await _settings.SetCurrencySymbolAsync(backup.CurrencySymbol);

        if (!string.IsNullOrWhiteSpace(backup.ThemeMode))
            await _settings.SetThemeModeAsync(backup.ThemeMode);

        await _settings.SetGroupExpensesByCategoryAsync(backup.GroupExpensesByCategory);

        if (backup.PayDay.HasValue)
            await _settings.SetPayDayAsync(backup.PayDay.Value);

        return (items.Count, snapshotCount);
    }

    public static DateTime ComputeNextResetDate(int dayOfMonth, DateTime fromDate)
    {
        var clampedDay = Math.Clamp(dayOfMonth, 1, DateTime.DaysInMonth(fromDate.Year, fromDate.Month));
        var candidate = new DateTime(fromDate.Year, fromDate.Month, clampedDay);
        if (candidate < fromDate.Date)
        {
            var nextMonth = fromDate.AddMonths(1);
            var nextClampedDay = Math.Clamp(dayOfMonth, 1, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month));
            candidate = new DateTime(nextMonth.Year, nextMonth.Month, nextClampedDay);
        }
        return candidate;
    }
}

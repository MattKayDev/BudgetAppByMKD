using BudgetApp.Shared.Models;
using BudgetApp.Shared.Services;
using Xunit;

namespace BudgetApp.Tests;

public class PayItemServiceTests
{
    private static (PayItemService Service, InMemoryPayItemRepository Repo, InMemorySettingsService Settings, InMemorySnapshotRepository Snapshots) CreateSut()
    {
        var repo = new InMemoryPayItemRepository();
        var settings = new InMemorySettingsService();
        var snapshots = new InMemorySnapshotRepository();
        return (new PayItemService(repo, settings, snapshots), repo, settings, snapshots);
    }

    [Fact]
    public void GetTotalFor_And_GetLeftToPay_CalculateAccurately()
    {
        var (service, _, _, _) = CreateSut();
        var expenses = new List<PayItem>
        {
            new(isExpense: true) { Name = "Rent", Amount = 1200m, IsPaid = true },
            new(isExpense: true) { Name = "Electric", Amount = 85.50m, IsPaid = false },
            new(isExpense: true) { Name = "Internet", Amount = 40m, IsPaid = false }
        };

        Assert.Equal(1325.50m, service.GetTotalFor(expenses));
        Assert.Equal(1200m, service.GetPaidTotal(expenses));
        Assert.Equal(125.50m, service.GetLeftToPay(expenses));
    }

    [Fact]
    public void ComputeNextResetDate_ClampsDay31InFebruary()
    {
        var fromFeb = new DateTime(2026, 2, 10);
        var next = PayItemService.ComputeNextResetDate(31, fromFeb);
        Assert.Equal(new DateTime(2026, 2, 28), next);

        var fromLeapFeb = new DateTime(2028, 2, 10);
        var nextLeap = PayItemService.ComputeNextResetDate(31, fromLeapFeb);
        Assert.Equal(new DateTime(2028, 2, 29), nextLeap);
    }

    [Fact]
    public void ComputeNextResetDate_RollsToNextMonthWhenDayHasPassed()
    {
        var today = new DateTime(2026, 5, 20);
        var next = PayItemService.ComputeNextResetDate(5, today);
        Assert.Equal(new DateTime(2026, 6, 5), next);
    }

    [Fact]
    public async Task CheckAndResetPaidExpensesAsync_SavesSnapshotAndResetsPaidOnPayDay()
    {
        var (service, _, settings, snapshots) = CreateSut();
        await service.SaveItemAsync(new PayItem(isExpense: false) { Name = "Salary", Amount = 3000m });
        await service.SaveItemAsync(new PayItem(isExpense: true) { Name = "Rent", Amount = 1000m, IsPaid = true });
        await service.SaveItemAsync(new PayItem(isExpense: true) { Name = "Water", Amount = 50m, IsPaid = true });

        await settings.SetPayDayAsync(new DateTime(2026, 6, 1));
        await settings.SetClearedPaidAsync(false);

        var expenses = await service.GetExpenseItemsAsync();
        var didReset = await service.CheckAndResetPaidExpensesAsync(expenses, todayOverride: new DateTime(2026, 6, 1));

        Assert.True(didReset);
        Assert.All(await service.GetExpenseItemsAsync(), e => Assert.False(e.IsPaid));
        Assert.True(await settings.GetClearedPaidAsync(false));
        Assert.Equal(new DateTime(2026, 7, 1), await settings.GetPayDayAsync(DateTime.MinValue));

        var savedSnapshots = await snapshots.GetSnapshotsAsync();
        Assert.Single(savedSnapshots);
        Assert.Equal("2026-06", savedSnapshots[0].MonthKey);
        Assert.Equal(3000m, savedSnapshots[0].TotalIncome);
        Assert.Equal(1050m, savedSnapshots[0].TotalExpenses);
    }

    [Fact]
    public async Task ResetAllPaidAsync_ClearsPaidAndRecordsSnapshot()
    {
        var (service, _, _, snapshots) = CreateSut();
        await service.SaveItemAsync(new PayItem(isExpense: false) { Name = "Job", Amount = 2500m });
        await service.SaveItemAsync(new PayItem(isExpense: true) { Name = "Rent", Amount = 900m, IsPaid = true });
        await service.SaveItemAsync(new PayItem(isExpense: true) { Name = "Gym", Amount = 30m, IsPaid = false });

        var resetCount = await service.ResetAllPaidAsync(saveSnapshotFirst: true, nowOverride: new DateTime(2026, 12, 6));

        Assert.Equal(1, resetCount);
        Assert.All(await service.GetExpenseItemsAsync(), e => Assert.False(e.IsPaid));
        Assert.Single(await snapshots.GetSnapshotsAsync());
    }

    [Fact]
    public void SortExpenses_And_DueDayBadges_WorkAsExpected()
    {
        var items = new List<PayItem>
        {
            new(isExpense: true) { Name = "Netflix", Amount = 15m, Category = "Subscriptions", DueDay = 10, IsPaid = true },
            new(isExpense: true) { Name = "Rent", Amount = 1200m, Category = "Housing", DueDay = 1, IsPaid = false },
            new(isExpense: true) { Name = "Internet", Amount = 45m, Category = "Bills & Utilities", DueDay = 8, IsPaid = false }
        };

        var unpaidFirst = PayItemService.SortExpenses(items, ExpenseSortOption.UnpaidFirst);
        Assert.Equal("Rent", unpaidFirst[0].Name);
        Assert.Equal("Internet", unpaidFirst[1].Name);
        Assert.Equal("Netflix", unpaidFirst[2].Name);

        var housingOnly = PayItemService.SortExpenses(items, ExpenseSortOption.AmountDesc, "Housing");
        Assert.Single(housingOnly);
        Assert.Equal("Rent", housingOnly[0].Name);

        var today = new DateTime(2026, 12, 6);
        Assert.True(PayItemService.IsOverdue(items[1], today));   // Due 1st, unpaid
        Assert.True(PayItemService.IsDueSoon(items[2], today));   // Due 8th (2 days away), unpaid
        Assert.False(PayItemService.IsOverdue(items[0], today));  // Already paid
    }

    [Fact]
    public async Task ExportAndImportBackupJson_RoundTripsItemsSnapshotsAndSettings()
    {
        var (sourceService, _, sourceSettings, _) = CreateSut();
        await sourceSettings.SetCurrencySymbolAsync("$");
        await sourceSettings.SetThemeModeAsync("dark");
        await sourceSettings.SetGroupExpensesByCategoryAsync(false);
        await sourceSettings.SetPayDayAsync(new DateTime(2026, 12, 25));
        await sourceService.SaveItemAsync(new PayItem(isExpense: false) { Name = "Paycheck", Amount = 4000m, Category = "Salary" });
        await sourceService.SaveItemAsync(new PayItem(isExpense: true) { Name = "Mortgage", Amount = 1500m, Category = "Housing", DueDay = 1, IsPaid = true });
        await sourceService.SaveCurrentMonthSnapshotAsync(new DateTime(2026, 12, 6));

        var json = await sourceService.ExportBackupJsonAsync();

        var (targetService, _, targetSettings, targetSnapshots) = CreateSut();
        var (itemsImported, snapshotsImported) = await targetService.ImportBackupJsonAsync(json, replaceExisting: true);

        Assert.Equal(2, itemsImported);
        Assert.Equal(1, snapshotsImported);
        Assert.Equal("$", await targetSettings.GetCurrencySymbolAsync());
        Assert.Equal("dark", await targetSettings.GetThemeModeAsync());
        Assert.False(await targetSettings.GetGroupExpensesByCategoryAsync());
        Assert.Equal(25, (await targetSettings.GetPayDayAsync(DateTime.Today)).Day);
        Assert.Single(await targetSnapshots.GetSnapshotsAsync());
    }

    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(21, "21st")]
    [InlineData(31, "31st")]
    public void FormatOrdinalDay_FormatsEnglishOrdinals(int day, string expected)
    {
        Assert.Equal(expected, PayItemService.FormatOrdinalDay(day));
    }

    private sealed class InMemoryPayItemRepository : IPayItemRepository
    {
        private readonly List<PayItem> _items = new();
        private int _nextId = 1;

        public Task<List<PayItem>> GetItemsAsync() => Task.FromResult(_items.ToList());
        public Task<PayItem?> GetItemAsync(int id) => Task.FromResult(_items.FirstOrDefault(i => i.ID == id));

        public Task<int> SaveItemAsync(PayItem item)
        {
            if (item.ID == 0)
            {
                item.ID = _nextId++;
                item.IsVisible = true;
                _items.Add(item);
            }
            else
            {
                var idx = _items.FindIndex(i => i.ID == item.ID);
                if (idx >= 0) _items[idx] = item;
                else _items.Add(item);
            }
            return Task.FromResult(item.ID);
        }

        public Task<int> DeleteItemAsync(PayItem item) => Task.FromResult(_items.RemoveAll(i => i.ID == item.ID));

        public Task ReplaceAllAsync(List<PayItem> items)
        {
            _items.Clear();
            _nextId = 1;
            foreach (var item in items)
            {
                item.ID = _nextId++;
                _items.Add(item);
            }
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySnapshotRepository : ISnapshotRepository
    {
        private readonly List<BudgetSnapshot> _list = new();
        private int _nextId = 1;

        public Task<List<BudgetSnapshot>> GetSnapshotsAsync() => Task.FromResult(_list.ToList());

        public Task SaveSnapshotAsync(BudgetSnapshot snapshot)
        {
            var idx = _list.FindIndex(s => s.MonthKey == snapshot.MonthKey);
            if (idx >= 0)
            {
                snapshot.ID = _list[idx].ID;
                _list[idx] = snapshot;
            }
            else
            {
                snapshot.ID = _nextId++;
                _list.Add(snapshot);
            }
            return Task.CompletedTask;
        }

        public Task DeleteSnapshotAsync(int id)
        {
            _list.RemoveAll(s => s.ID == id);
            return Task.CompletedTask;
        }

        public Task ClearAllAsync()
        {
            _list.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySettingsService : ISettingsService
    {
        private DateTime? _payDay;
        private bool? _clearedPaid;
        private string _currency = "£";
        private string _theme = "system";
        private bool _groupByCategory = true;

        public Task<DateTime> GetPayDayAsync(DateTime defaultValue) => Task.FromResult(_payDay ?? defaultValue);
        public Task SetPayDayAsync(DateTime payDay) { _payDay = payDay.Date; return Task.CompletedTask; }
        public Task<bool> GetClearedPaidAsync(bool defaultValue) => Task.FromResult(_clearedPaid ?? defaultValue);
        public Task SetClearedPaidAsync(bool clearedPaid) { _clearedPaid = clearedPaid; return Task.CompletedTask; }
        public Task<string> GetCurrencySymbolAsync() => Task.FromResult(_currency);
        public Task SetCurrencySymbolAsync(string currencySymbol) { _currency = currencySymbol; return Task.CompletedTask; }
        public Task<string> GetThemeModeAsync() => Task.FromResult(_theme);
        public Task SetThemeModeAsync(string themeMode) { _theme = themeMode; return Task.CompletedTask; }
        public Task<bool> GetGroupExpensesByCategoryAsync() => Task.FromResult(_groupByCategory);
        public Task SetGroupExpensesByCategoryAsync(bool groupByCategory) { _groupByCategory = groupByCategory; return Task.CompletedTask; }
        public Task ClearSettingsAsync() { _payDay = null; _clearedPaid = null; _currency = "£"; _theme = "system"; _groupByCategory = true; return Task.CompletedTask; }
    }
}

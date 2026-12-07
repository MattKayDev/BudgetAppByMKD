using BudgetApp.Shared.Services;

namespace MauiBudgetApp.Services;

public class MauiSettingsService : ISettingsService
{
    private const string PayDayKey = "PayDay";
    private const string ClearedPaidKey = "ClearedPaid";
    private const string CurrencyKey = "CurrencySymbol";
    private const string ThemeKey = "ThemeMode";
    private const string GroupByCategoryKey = "GroupExpensesByCategory";

    public Task<DateTime> GetPayDayAsync(DateTime defaultValue)
    {
        try
        {
            var value = Preferences.Default.Get(PayDayKey, defaultValue);
            return Task.FromResult(value.Date);
        }
        catch
        {
            return Task.FromResult(defaultValue.Date);
        }
    }

    public Task SetPayDayAsync(DateTime payDay)
    {
        Preferences.Default.Set(PayDayKey, payDay.Date);
        return Task.CompletedTask;
    }

    public Task<bool> GetClearedPaidAsync(bool defaultValue)
    {
        return Task.FromResult(Preferences.Default.Get(ClearedPaidKey, defaultValue));
    }

    public Task SetClearedPaidAsync(bool clearedPaid)
    {
        Preferences.Default.Set(ClearedPaidKey, clearedPaid);
        return Task.CompletedTask;
    }

    public Task<string> GetCurrencySymbolAsync()
    {
        return Task.FromResult(Preferences.Default.Get(CurrencyKey, "£"));
    }

    public Task SetCurrencySymbolAsync(string currencySymbol)
    {
        Preferences.Default.Set(CurrencyKey, currencySymbol);
        return Task.CompletedTask;
    }

    public Task<string> GetThemeModeAsync()
    {
        return Task.FromResult(Preferences.Default.Get(ThemeKey, "system"));
    }

    public Task SetThemeModeAsync(string themeMode)
    {
        Preferences.Default.Set(ThemeKey, themeMode);
        return Task.CompletedTask;
    }

    public Task<bool> GetGroupExpensesByCategoryAsync()
    {
        return Task.FromResult(Preferences.Default.Get(GroupByCategoryKey, true));
    }

    public Task SetGroupExpensesByCategoryAsync(bool groupByCategory)
    {
        Preferences.Default.Set(GroupByCategoryKey, groupByCategory);
        return Task.CompletedTask;
    }

    public Task ClearSettingsAsync()
    {
        Preferences.Default.Clear();
        return Task.CompletedTask;
    }
}

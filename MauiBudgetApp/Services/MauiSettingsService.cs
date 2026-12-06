using BudgetApp.Shared.Services;

namespace MauiBudgetApp.Services;

public class MauiSettingsService : ISettingsService
{
    private const string PayDayKey = "PayDay";
    private const string ClearedPaidKey = "ClearedPaid";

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

    public Task ClearSettingsAsync()
    {
        Preferences.Default.Clear();
        return Task.CompletedTask;
    }
}

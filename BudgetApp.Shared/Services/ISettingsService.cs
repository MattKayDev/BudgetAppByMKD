namespace BudgetApp.Shared.Services;

public interface ISettingsService
{
    Task<DateTime> GetPayDayAsync(DateTime defaultValue);
    Task SetPayDayAsync(DateTime payDay);
    Task<bool> GetClearedPaidAsync(bool defaultValue);
    Task SetClearedPaidAsync(bool clearedPaid);
    Task<string> GetCurrencySymbolAsync();
    Task SetCurrencySymbolAsync(string currencySymbol);
    Task<string> GetThemeModeAsync();
    Task SetThemeModeAsync(string themeMode);
    Task<bool> GetGroupExpensesByCategoryAsync();
    Task SetGroupExpensesByCategoryAsync(bool groupByCategory);
    Task ClearSettingsAsync();
}

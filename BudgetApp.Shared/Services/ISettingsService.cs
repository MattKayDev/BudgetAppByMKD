namespace BudgetApp.Shared.Services;

public interface ISettingsService
{
    Task<DateTime> GetPayDayAsync(DateTime defaultValue);
    Task SetPayDayAsync(DateTime payDay);
    Task<bool> GetClearedPaidAsync(bool defaultValue);
    Task SetClearedPaidAsync(bool clearedPaid);
    Task ClearSettingsAsync();
}

using BudgetApp.Shared.Models;

namespace BudgetApp.Shared.Services;

public class PayItemService
{
    private readonly IPayItemRepository _repository;
    private readonly ISettingsService _settings;

    public PayItemService(IPayItemRepository repository, ISettingsService settings)
    {
        _repository = repository;
        _settings = settings;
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

    public decimal GetTotalFor(IEnumerable<PayItem> payItems)
    {
        return payItems.Sum(i => i.Amount);
    }

    public decimal GetLeftToPay(List<PayItem> payItems)
    {
        if (payItems.Count == 0 || !payItems.All(i => i.IsExpense))
            return 0;

        var totalToPay = GetTotalFor(payItems);
        var paidAmount = payItems.Where(i => i.IsPaid).Sum(i => i.Amount);
        return totalToPay - paidAmount;
    }

    /// <summary>
    /// Checks if today has reached or passed the configured pay day reset date
    /// and clears the IsPaid flag on all expenses if not yet cleared.
    /// </summary>
    public async Task<bool> CheckAndResetPaidExpensesAsync(List<PayItem> expenseItems)
    {
        var firstDay = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var resetOnDay = await _settings.GetPayDayAsync(firstDay);
        var clearedPaid = await _settings.GetClearedPaidAsync(true);

        if (DateTime.Today >= resetOnDay && !clearedPaid)
        {
            foreach (var item in expenseItems)
            {
                if (item.IsPaid)
                {
                    item.IsPaid = false;
                    await _repository.SaveItemAsync(item);
                }
            }

            await _settings.SetClearedPaidAsync(true);
            await _settings.SetPayDayAsync(ComputeNextResetDate(resetOnDay.Day, DateTime.Today.AddDays(1)));
            return true;
        }

        return false;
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

using System.Globalization;
using BudgetApp.Shared.Services;
using Microsoft.JSInterop;

namespace BudgetApp.Web.Services;

public class LocalStorageSettingsService : ISettingsService
{
    private const string PayDayKey = "budgetapp_payday";
    private const string ClearedPaidKey = "budgetapp_cleared_paid";
    private readonly IJSRuntime _jsRuntime;

    public LocalStorageSettingsService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<DateTime> GetPayDayAsync(DateTime defaultValue)
    {
        var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", PayDayKey);
        if (!string.IsNullOrWhiteSpace(raw) &&
            DateTime.TryParseExact(raw, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            return parsed.Date;
        }
        return defaultValue.Date;
    }

    public async Task SetPayDayAsync(DateTime payDay)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", PayDayKey, payDay.Date.ToString("O", CultureInfo.InvariantCulture));
    }

    public async Task<bool> GetClearedPaidAsync(bool defaultValue)
    {
        var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", ClearedPaidKey);
        if (bool.TryParse(raw, out var parsed))
            return parsed;

        return defaultValue;
    }

    public async Task SetClearedPaidAsync(bool clearedPaid)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", ClearedPaidKey, clearedPaid.ToString());
    }

    public async Task ClearSettingsAsync()
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", PayDayKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", ClearedPaidKey);
    }
}

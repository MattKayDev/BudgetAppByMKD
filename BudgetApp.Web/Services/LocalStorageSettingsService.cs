using System.Globalization;
using BudgetApp.Shared.Services;
using Microsoft.JSInterop;

namespace BudgetApp.Web.Services;

public class LocalStorageSettingsService : ISettingsService
{
    private const string PayDayKey = "budgetapp_payday";
    private const string ClearedPaidKey = "budgetapp_cleared_paid";
    private const string CurrencyKey = "budgetapp_currency";
    private const string ThemeKey = "budgetapp_theme";
    private const string GroupByCategoryKey = "budgetapp_group_by_category";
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

    public async Task<string> GetCurrencySymbolAsync()
    {
        var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", CurrencyKey);
        return string.IsNullOrWhiteSpace(raw) ? "£" : raw;
    }

    public async Task SetCurrencySymbolAsync(string currencySymbol)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", CurrencyKey, currencySymbol);
    }

    public async Task<string> GetThemeModeAsync()
    {
        var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", ThemeKey);
        return string.IsNullOrWhiteSpace(raw) ? "system" : raw;
    }

    public async Task SetThemeModeAsync(string themeMode)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", ThemeKey, themeMode);
    }

    public async Task<bool> GetGroupExpensesByCategoryAsync()
    {
        var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", GroupByCategoryKey);
        if (bool.TryParse(raw, out var parsed))
            return parsed;

        return true;
    }

    public async Task SetGroupExpensesByCategoryAsync(bool groupByCategory)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", GroupByCategoryKey, groupByCategory.ToString());
    }

    public async Task ClearSettingsAsync()
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", PayDayKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", ClearedPaidKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", CurrencyKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", ThemeKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", GroupByCategoryKey);
    }
}

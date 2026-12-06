using System.Text.Json;
using BudgetApp.Shared.Models;
using BudgetApp.Shared.Services;
using Microsoft.JSInterop;

namespace BudgetApp.Web.Services;

public class LocalStoragePayItemRepository : IPayItemRepository
{
    private const string StorageKey = "budgetapp_payitems_v1";
    private readonly IJSRuntime _jsRuntime;

    public LocalStoragePayItemRepository(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<List<PayItem>> GetItemsAsync()
    {
        var json = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        if (string.IsNullOrWhiteSpace(json))
            return new List<PayItem>();

        try
        {
            return JsonSerializer.Deserialize<List<PayItem>>(json) ?? new List<PayItem>();
        }
        catch
        {
            return new List<PayItem>();
        }
    }

    public async Task<PayItem?> GetItemAsync(int id)
    {
        var items = await GetItemsAsync();
        return items.FirstOrDefault(i => i.ID == id);
    }

    public async Task<int> SaveItemAsync(PayItem item)
    {
        var items = await GetItemsAsync();

        if (item.ID != 0)
        {
            var index = items.FindIndex(i => i.ID == item.ID);
            if (index >= 0)
            {
                items[index] = item;
            }
            else
            {
                item.IsVisible = true;
                items.Add(item);
            }
        }
        else
        {
            item.ID = items.Count > 0 ? items.Max(i => i.ID) + 1 : 1;
            item.IsVisible = true;
            items.Add(item);
        }

        await PersistAsync(items);
        return item.ID;
    }

    public async Task<int> DeleteItemAsync(PayItem item)
    {
        var items = await GetItemsAsync();
        var removed = items.RemoveAll(i => i.ID == item.ID);
        await PersistAsync(items);
        return removed;
    }

    public async Task ReplaceAllAsync(List<PayItem> items)
    {
        int nextId = 1;
        foreach (var item in items)
        {
            item.ID = nextId++;
            item.IsVisible = true;
        }
        await PersistAsync(items);
    }

    private async Task PersistAsync(List<PayItem> items)
    {
        var json = JsonSerializer.Serialize(items);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
    }
}

using System.Text.Json;
using BudgetApp.Shared.Models;
using BudgetApp.Shared.Services;
using Microsoft.JSInterop;

namespace BudgetApp.Web.Services;

public class LocalStorageSnapshotRepository : ISnapshotRepository
{
    private const string StorageKey = "budgetapp_snapshots_v1";
    private readonly IJSRuntime _jsRuntime;

    public LocalStorageSnapshotRepository(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<List<BudgetSnapshot>> GetSnapshotsAsync()
    {
        var json = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        if (string.IsNullOrWhiteSpace(json))
            return new List<BudgetSnapshot>();

        try
        {
            return JsonSerializer.Deserialize<List<BudgetSnapshot>>(json) ?? new List<BudgetSnapshot>();
        }
        catch
        {
            return new List<BudgetSnapshot>();
        }
    }

    public async Task SaveSnapshotAsync(BudgetSnapshot snapshot)
    {
        var list = await GetSnapshotsAsync();
        var existing = list.FindIndex(s => string.Equals(s.MonthKey, snapshot.MonthKey, StringComparison.OrdinalIgnoreCase));
        if (existing >= 0)
        {
            snapshot.ID = list[existing].ID;
            list[existing] = snapshot;
        }
        else
        {
            snapshot.ID = list.Count > 0 ? list.Max(s => s.ID) + 1 : 1;
            list.Add(snapshot);
        }

        await PersistAsync(list);
    }

    public async Task DeleteSnapshotAsync(int id)
    {
        var list = await GetSnapshotsAsync();
        list.RemoveAll(s => s.ID == id);
        await PersistAsync(list);
    }

    public async Task ClearAllAsync()
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
    }

    private async Task PersistAsync(List<BudgetSnapshot> snapshots)
    {
        var json = JsonSerializer.Serialize(snapshots);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
    }
}

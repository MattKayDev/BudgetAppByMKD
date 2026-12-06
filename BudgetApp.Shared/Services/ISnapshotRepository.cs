using BudgetApp.Shared.Models;

namespace BudgetApp.Shared.Services;

public interface ISnapshotRepository
{
    Task<List<BudgetSnapshot>> GetSnapshotsAsync();
    Task SaveSnapshotAsync(BudgetSnapshot snapshot);
    Task DeleteSnapshotAsync(int id);
    Task ClearAllAsync();
}

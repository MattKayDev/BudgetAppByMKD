using BudgetApp.Shared.Models;

namespace BudgetApp.Shared.Services;

public interface IPayItemRepository
{
    Task<List<PayItem>> GetItemsAsync();
    Task<PayItem?> GetItemAsync(int id);
    Task<int> SaveItemAsync(PayItem item);
    Task<int> DeleteItemAsync(PayItem item);
    Task ReplaceAllAsync(List<PayItem> items);
}

using BudgetApp.Shared.Models;
using BudgetApp.Shared.Services;
using SQLite;

namespace MauiBudgetApp.Data;

[Table("PayItem")]
internal class PayItemEntity
{
    [PrimaryKey, AutoIncrement]
    public int ID { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsIncome { get; set; }
    public bool IsExpense { get; set; }
    public bool IsPaid { get; set; }
    public bool IsVisible { get; set; }
    public string Category { get; set; } = "General";
    public int? DueDay { get; set; }

    public PayItem ToModel() => new()
    {
        ID = ID,
        Name = Name,
        Amount = Amount,
        IsIncome = IsIncome,
        IsExpense = IsExpense,
        IsPaid = IsPaid,
        IsVisible = IsVisible,
        Category = string.IsNullOrWhiteSpace(Category) ? (IsIncome ? "Salary" : "General") : Category,
        DueDay = DueDay
    };

    public static PayItemEntity FromModel(PayItem item) => new()
    {
        ID = item.ID,
        Name = item.Name,
        Amount = item.Amount,
        IsIncome = item.IsIncome,
        IsExpense = item.IsExpense,
        IsPaid = item.IsPaid,
        IsVisible = item.IsVisible,
        Category = string.IsNullOrWhiteSpace(item.Category) ? (item.IsIncome ? "Salary" : "General") : item.Category,
        DueDay = item.DueDay
    };
}

public class SqlitePayItemRepository : IPayItemRepository
{
    private SQLiteAsyncConnection? _database;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_database is not null)
            return _database;

        await _initLock.WaitAsync();
        try
        {
            if (_database is null)
            {
                var db = new SQLiteAsyncConnection(Constants.DatabasePath, Constants.Flags);
                await db.CreateTableAsync<PayItemEntity>();
                _database = db;
            }
            return _database;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<List<PayItem>> GetItemsAsync()
    {
        var db = await GetDatabaseAsync();
        var entities = await db.Table<PayItemEntity>().ToListAsync();
        return entities.Select(e => e.ToModel()).ToList();
    }

    public async Task<PayItem?> GetItemAsync(int id)
    {
        var db = await GetDatabaseAsync();
        var entity = await db.Table<PayItemEntity>().Where(i => i.ID == id).FirstOrDefaultAsync();
        return entity?.ToModel();
    }

    public async Task<int> SaveItemAsync(PayItem item)
    {
        var db = await GetDatabaseAsync();
        var entity = PayItemEntity.FromModel(item);

        if (entity.ID != 0)
        {
            return await db.UpdateAsync(entity);
        }

        entity.IsVisible = true;
        var res = await db.InsertAsync(entity);
        item.ID = entity.ID;
        item.IsVisible = true;
        return res;
    }

    public async Task<int> DeleteItemAsync(PayItem item)
    {
        var db = await GetDatabaseAsync();
        return await db.DeleteAsync(PayItemEntity.FromModel(item));
    }

    public async Task ReplaceAllAsync(List<PayItem> items)
    {
        var db = await GetDatabaseAsync();
        await db.DeleteAllAsync<PayItemEntity>();
        foreach (var item in items)
        {
            item.ID = 0;
            item.IsVisible = true;
            var entity = PayItemEntity.FromModel(item);
            await db.InsertAsync(entity);
            item.ID = entity.ID;
        }
    }
}

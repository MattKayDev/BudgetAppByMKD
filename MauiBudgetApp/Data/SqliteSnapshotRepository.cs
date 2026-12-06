using BudgetApp.Shared.Models;
using BudgetApp.Shared.Services;
using SQLite;

namespace MauiBudgetApp.Data;

[Table("BudgetSnapshot")]
internal class BudgetSnapshotEntity
{
    [PrimaryKey, AutoIncrement]
    public int ID { get; set; }
    [Indexed(Unique = true)]
    public string MonthKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal PaidExpenses { get; set; }
    public DateTime SavedAt { get; set; }

    public BudgetSnapshot ToModel() => new()
    {
        ID = ID,
        MonthKey = MonthKey,
        Label = Label,
        TotalIncome = TotalIncome,
        TotalExpenses = TotalExpenses,
        PaidExpenses = PaidExpenses,
        SavedAt = SavedAt
    };

    public static BudgetSnapshotEntity FromModel(BudgetSnapshot snap) => new()
    {
        ID = snap.ID,
        MonthKey = snap.MonthKey,
        Label = snap.Label,
        TotalIncome = snap.TotalIncome,
        TotalExpenses = snap.TotalExpenses,
        PaidExpenses = snap.PaidExpenses,
        SavedAt = snap.SavedAt
    };
}

public class SqliteSnapshotRepository : ISnapshotRepository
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
                await db.CreateTableAsync<BudgetSnapshotEntity>();
                _database = db;
            }
            return _database;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<List<BudgetSnapshot>> GetSnapshotsAsync()
    {
        var db = await GetDatabaseAsync();
        var rows = await db.Table<BudgetSnapshotEntity>().ToListAsync();
        return rows.Select(r => r.ToModel()).ToList();
    }

    public async Task SaveSnapshotAsync(BudgetSnapshot snapshot)
    {
        var db = await GetDatabaseAsync();
        var existing = await db.Table<BudgetSnapshotEntity>()
            .Where(s => s.MonthKey == snapshot.MonthKey)
            .FirstOrDefaultAsync();

        var entity = BudgetSnapshotEntity.FromModel(snapshot);
        if (existing is not null)
        {
            entity.ID = existing.ID;
            await db.UpdateAsync(entity);
            snapshot.ID = existing.ID;
        }
        else
        {
            entity.ID = 0;
            await db.InsertAsync(entity);
            snapshot.ID = entity.ID;
        }
    }

    public async Task DeleteSnapshotAsync(int id)
    {
        var db = await GetDatabaseAsync();
        await db.DeleteAsync<BudgetSnapshotEntity>(id);
    }

    public async Task ClearAllAsync()
    {
        var db = await GetDatabaseAsync();
        await db.DeleteAllAsync<BudgetSnapshotEntity>();
    }
}

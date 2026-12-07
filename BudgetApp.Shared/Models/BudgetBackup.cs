namespace BudgetApp.Shared.Models;

public class BudgetBackup
{
    public int Version { get; set; } = 1;
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public string CurrencySymbol { get; set; } = "£";
    public string ThemeMode { get; set; } = "system";
    public bool GroupExpensesByCategory { get; set; } = true;
    public DateTime? PayDay { get; set; }
    public List<PayItem> Items { get; set; } = new();
    public List<BudgetSnapshot> Snapshots { get; set; } = new();
}

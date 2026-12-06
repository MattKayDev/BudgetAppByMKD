namespace BudgetApp.Shared.Models;

public class BudgetSnapshot
{
    public int ID { get; set; }
    public string MonthKey { get; set; } = string.Empty; // e.g. "2026-12"
    public string Label { get; set; } = string.Empty;    // e.g. "Dec 2026"
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal PaidExpenses { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    public decimal Leftover => TotalIncome - TotalExpenses;
}

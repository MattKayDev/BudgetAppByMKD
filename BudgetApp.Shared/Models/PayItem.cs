namespace BudgetApp.Shared.Models;

public class PayItem
{
    public PayItem() { }

    public PayItem(bool isExpense = true)
    {
        IsExpense = isExpense;
        IsIncome = !isExpense;
    }

    public int ID { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string AmountText => $"£{Amount:N2}";
    public bool IsIncome { get; set; }
    public bool IsExpense { get; set; }
    public bool IsPaid { get; set; }
    public bool IsVisible { get; set; }
}

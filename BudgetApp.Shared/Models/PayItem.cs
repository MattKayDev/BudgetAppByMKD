namespace BudgetApp.Shared.Models;

public class PayItem
{
    public static readonly IReadOnlyList<string> ExpenseCategories =
    [
        "General",
        "Housing",
        "Bills & Utilities",
        "Subscriptions",
        "Groceries",
        "Transport",
        "Debt & Loans",
        "Savings",
        "Personal",
        "Other"
    ];

    public static readonly IReadOnlyList<string> IncomeCategories =
    [
        "Salary",
        "Side Income",
        "Benefits",
        "Investments",
        "General",
        "Other"
    ];

    public PayItem() { }

    public PayItem(bool isExpense = true)
    {
        IsExpense = isExpense;
        IsIncome = !isExpense;
        Category = isExpense ? "General" : "Salary";
    }

    public int ID { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string AmountText => $"£{Amount:N2}";
    public bool IsIncome { get; set; }
    public bool IsExpense { get; set; }
    public bool IsPaid { get; set; }
    public bool IsVisible { get; set; }
    public string Category { get; set; } = "General";
    public int? DueDay { get; set; }

    public string FormatAmount(string currencySymbol) =>
        Amount < 0
            ? $"-{currencySymbol}{Math.Abs(Amount):N2}"
            : $"{currencySymbol}{Amount:N2}";
}

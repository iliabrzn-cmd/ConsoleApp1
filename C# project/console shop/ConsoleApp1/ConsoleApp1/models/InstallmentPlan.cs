namespace ConsoleApp1.Models;

public class InstallmentPlan
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public int TotalMonths { get; set; } = 24;
    public int PaidMonths { get; set; }
    public decimal MonthlyPayment { get; set; }
    public DateTime NextDeductionDate { get; set; }
    public bool IsCompleted { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int MonthsRemaining
    {
        get => Math.Max(0, TotalMonths - PaidMonths);
        set => PaidMonths = Math.Clamp(TotalMonths - value, 0, TotalMonths);
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public decimal RemainingBalance
    {
        get => RemainingAmount;
        set => RemainingAmount = value;
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime NextPaymentDate
    {
        get => NextDeductionDate;
        set => NextDeductionDate = value;
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsActive
    {
        get => !IsCompleted;
        set => IsCompleted = !value;
    }
}

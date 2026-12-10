namespace ConsoleApp1.Models;

public class StoreOrder
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public List<CartItem> Items { get; set; } = new List<CartItem>();
    public decimal ItemsTotal { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public TransportType TransportType { get; set; }
    public OrderStatus Status { get; set; }
    public string CardLastFourDigits { get; set; } = string.Empty;
    public bool IsInstallment { get; set; }
    public string? InstallmentPlanId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

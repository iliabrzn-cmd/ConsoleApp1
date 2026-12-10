namespace ConsoleApp1.Models;

public class Order
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public List<CartItem> Items { get; set; } = new List<CartItem>();
    public decimal OriginalTotal { get; set; }
    public List<string> AppliedPromotions { get; set; } = new List<string>();
    public decimal FinalTotal { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

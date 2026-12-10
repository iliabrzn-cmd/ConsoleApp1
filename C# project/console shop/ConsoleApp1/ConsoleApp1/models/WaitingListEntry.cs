namespace ConsoleApp1.Models;

public class WaitingListEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string ConsoleId { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.Now;
}

namespace ConsoleApp1.Models;

public abstract class ConsoleProduct
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ConsoleType Type { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }

    public abstract string GetDescription();
}

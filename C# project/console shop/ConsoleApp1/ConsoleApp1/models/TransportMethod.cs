namespace ConsoleApp1.Models;

public abstract class TransportMethod
{
    public TransportType Type { get; set; }
    public string Name { get; set; } = string.Empty;

    public abstract decimal GetPrice();
}

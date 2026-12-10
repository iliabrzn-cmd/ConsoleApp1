namespace ConsoleApp1.Models;

public class StandardTransport : TransportMethod
{
    public StandardTransport()
    {
        Type = TransportType.Standard;
        Name = "Standard delivery (5-7 days)";
    }

    public override decimal GetPrice()
    {
        return 5.00m;
    }
}

namespace ConsoleApp1.Models;

public class OvernightTransport : TransportMethod
{
    public OvernightTransport()
    {
        Type = TransportType.Overnight;
        Name = "Overnight delivery (next day)";
    }

    public override decimal GetPrice()
    {
        return 20.00m;
    }
}

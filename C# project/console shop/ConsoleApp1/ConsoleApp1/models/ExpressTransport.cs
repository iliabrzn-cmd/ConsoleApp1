namespace ConsoleApp1.Models;

public class ExpressTransport : TransportMethod
{
    public ExpressTransport()
    {
        Type = TransportType.Express;
        Name = "Express delivery (2-3 days)";
    }

    public override decimal GetPrice()
    {
        return 12.00m;
    }
}

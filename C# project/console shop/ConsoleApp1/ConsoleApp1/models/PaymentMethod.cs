namespace ConsoleApp1.Models;

public abstract class PaymentMethod
{
    public abstract string LastFourDigits { get; }
    public abstract Task<bool> ProcessPaymentAsync();
}

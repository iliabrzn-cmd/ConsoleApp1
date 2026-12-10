using System.Linq;

namespace ConsoleApp1.Models;

public class CardPayment : PaymentMethod
{
    public string CardNumber { get; set; } = string.Empty;
    public string ExpiryDate { get; set; } = string.Empty;
    public string SecurityCode { get; set; } = string.Empty;

    public override string LastFourDigits
    {
        get
        {
            if (CardNumber.Length < 4)
            {
                return CardNumber;
            }

            return CardNumber.Substring(CardNumber.Length - 4);
        }
    }

    public override async Task<bool> ProcessPaymentAsync()
    {
        await Task.Delay(100);

        bool cardNumberIsValid = CardNumber.Length >= 12
            && CardNumber.Length <= 19
            && CardNumber.All(char.IsDigit);
        bool securityCodeIsValid = (SecurityCode.Length == 3 || SecurityCode.Length == 4)
            && SecurityCode.All(char.IsDigit);

        return cardNumberIsValid
            && securityCodeIsValid
            && !string.IsNullOrWhiteSpace(ExpiryDate);
    }
}

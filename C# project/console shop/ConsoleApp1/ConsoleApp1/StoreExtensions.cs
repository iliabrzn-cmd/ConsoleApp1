using System.Globalization;
using System.Linq;
using ConsoleApp1.Models;

public static class StoreExtensions
{
    public static bool IsInStock(this Product product)
    {
        return product.Stock > 0;
    }

    public static StockStatus ToStockStatus(this Product product)
    {
        return product.IsInStock() ? StockStatus.InStock : StockStatus.OutOfStock;
    }

    public static decimal GetDiscountPercent(this UserStatus status)
    {
        return status switch
        {
            UserStatus.Premium => 50,
            UserStatus.Staff => 30,
            _ => 0
        };
    }

    public static string FormatUsd(this decimal amount)
    {
        return amount.ToString("$0.00", CultureInfo.InvariantCulture);
    }

    public static Dictionary<string, Product> ToProductDictionary(
        this IEnumerable<Product> products)
    {
        return products.ToDictionary(product => product.Id, StringComparer.OrdinalIgnoreCase);
    }
}

using System.Text.Json.Serialization;

namespace ConsoleApp1.Models;

public class Product
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public ProductType Type { get; set; }

    [JsonIgnore]
    public string Category
    {
        get => Type.ToString();
        set => Type = Enum.Parse<ProductType>(value, ignoreCase: true);
    }

    [JsonPropertyName("Category")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LegacyCategory
    {
        get => null;
        set
        {
            if (value is not null)
            {
                Type = Enum.Parse<ProductType>(value, ignoreCase: true);
            }
        }
    }

    public decimal Price { get; set; }
    public int Stock { get; set; }

    public bool IsInStock()
    {
        return Stock > 0;
    }
}

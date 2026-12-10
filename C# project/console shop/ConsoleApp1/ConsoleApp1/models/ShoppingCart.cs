using System.Linq;

namespace ConsoleApp1.Models;

public class ShoppingCart
{
    public List<CartItem> Items { get; set; } = new List<CartItem>();

    public void AddItem(string consoleId)
    {
        CartItem? existingItem = Items.FirstOrDefault(item => item.ConsoleId == consoleId);

        if (existingItem == null)
        {
            Items.Add(new CartItem { ConsoleId = consoleId, Quantity = 1 });
        }
        else
        {
            existingItem.Quantity++;
        }
    }

    public void Clear()
    {
        Items.Clear();
    }
}

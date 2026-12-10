namespace ConsoleApp1.Models;

public class GameConsole : ConsoleProduct
{
    public override string GetDescription()
    {
        return $"{Name} ({Type}) - {Price.FormatUsd()}, {Stock} in stock";
    }
}

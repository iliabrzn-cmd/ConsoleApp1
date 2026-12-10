namespace ConsoleApp1.Models;

public class Employee
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Nationality { get; set; } = string.Empty;
    public List<string> Languages { get; set; } = new List<string>();
    public string Experience { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime HiredAt { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;

    public int TenureYears => Math.Max(0, (int)((DateTime.Now - HiredAt).TotalDays / 365.25));

    [System.Text.Json.Serialization.JsonIgnore]
    public string FirstName
    {
        get => FullName.Split(' ', 2)[0];
        set => FullName = string.IsNullOrEmpty(LastName) ? value : $"{value} {LastName}";
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public string LastName
    {
        get => FullName.Contains(' ') ? FullName[(FullName.IndexOf(' ') + 1)..] : string.Empty;
        set => FullName = string.IsNullOrEmpty(FirstName) ? value : $"{FirstName} {value}";
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime StartDate
    {
        get => HiredAt;
        set => HiredAt = value;
    }
}

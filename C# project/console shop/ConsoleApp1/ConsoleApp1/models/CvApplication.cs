namespace ConsoleApp1.Models;

public class CvApplication
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Nationality { get; set; } = string.Empty;
    public List<string> Languages { get; set; } = new List<string>();
    public string Experience { get; set; } = string.Empty;
    public bool IsConfirmed { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime SubmittedAt { get; set; } = DateTime.Now;
}

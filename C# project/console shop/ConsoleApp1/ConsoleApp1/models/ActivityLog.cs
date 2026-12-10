namespace ConsoleApp1.Models;

public class ActivityLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string EventType { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;

    [System.Text.Json.Serialization.JsonIgnore]
    public string ActivityType
    {
        get => EventType;
        set => EventType = value;
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public string UserName
    {
        get => Username;
        set => Username = value;
    }
}

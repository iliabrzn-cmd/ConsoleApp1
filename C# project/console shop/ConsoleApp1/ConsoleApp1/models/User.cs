namespace ConsoleApp1.Models;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserStatus Role { get; set; } = UserStatus.Guest;
    public DateTime RegisteredAt { get; set; } = DateTime.Now;
    public DateTime? LastLoginAt { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string Name => string.IsNullOrWhiteSpace(Username)
        ? $"{FirstName} {LastName}".Trim()
        : Username;

    [System.Text.Json.Serialization.JsonIgnore]
    public UserStatus Status
    {
        get => Role;
        set => Role = value;
    }
}

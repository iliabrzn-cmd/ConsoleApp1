using System.Text.Json;

namespace ConsoleApp1.Helpers;

public static class JsonFileHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    public static async Task<List<T>> ReadListAsync<T>(string filePath)
    {
        EnsureDirectoryExists(filePath);

        if (!File.Exists(filePath))
        {
            return new List<T>();
        }

        string json = await File.ReadAllTextAsync(filePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<T>();
        }

        return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? new List<T>();
    }

    public static async Task WriteAsync<T>(string filePath, T value)
    {
        EnsureDirectoryExists(filePath);
        string json = JsonSerializer.Serialize(value, JsonOptions);
        await File.WriteAllTextAsync(filePath, json);
    }

    private static void EnsureDirectoryExists(string filePath)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}

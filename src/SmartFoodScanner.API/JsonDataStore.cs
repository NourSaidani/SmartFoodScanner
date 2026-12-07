using System.Text.Json;

namespace SmartFoodScanner.API;

public static class JsonDataStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static List<T> LoadList<T>(string path)
    {
        if (!File.Exists(path))
            return new List<T>();

        try
        {
            return JsonSerializer.Deserialize<List<T>>(
                File.ReadAllText(path), Options) ?? new List<T>();
        }
        catch (JsonException)
        {
            // Keep the application available if a data file is malformed.
            // The original file is deliberately not overwritten here.
            return new List<T>();
        }
    }

    public static void SaveList<T>(string path, IEnumerable<T> items)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(items, Options));
        File.Move(temporaryPath, path, overwrite: true);
    }
}

using System.Text.Json;
using Swiveron.Core.Models;

namespace Swiveron.Core.Config;

public class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _folder;
    private readonly string _filePath;

    public ConfigStore(string folder)
    {
        _folder = folder;
        _filePath = Path.Combine(folder, "config.json");
    }

    public AppConfig Load()
    {
        if (!File.Exists(_filePath))
            return new AppConfig();

        try
        {
            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch (JsonException)
        {
            File.Move(_filePath, _filePath + ".bak", overwrite: true);
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(_folder);

        string json = JsonSerializer.Serialize(config, JsonOptions);
        string tempPath = _filePath + ".tmp";

        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
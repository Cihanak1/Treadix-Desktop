using System.Text.Json;
using Treadix.Infrastructure.Configuration;

namespace Treadix.Desktop.DevExpress.Services;

public sealed class UserPreferencesModel
{
    public string ThemeMode { get; set; } = "Light"; // "Light" (WXI) or "Dark" (WXI Darkness)
    public bool DemoMode { get; set; } = true;
    public string DatabaseProvider { get; set; } = "sqlite";
    public string DatabaseUrl { get; set; } = string.Empty;
    public string DefaultPrinterName { get; set; } = string.Empty;
    public string LabelLanguage { get; set; } = "ZPL";
    public int LabelWidthMm { get; set; } = 60;
    public int LabelHeightMm { get; set; } = 40;
    public string BarcodeComPort { get; set; } = "COM3";
    public int BarcodeBaudRate { get; set; } = 9600;
    public string OllamaBaseUrl { get; set; } = "http://localhost:11434";
    public string OllamaModel { get; set; } = "qwen3.5:4b";
    public int OllamaTimeoutSeconds { get; set; } = 90;
    public bool AiAssistantEnabled { get; set; } = true;
}

public sealed class UserPreferencesStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    public UserPreferencesModel Current { get; private set; }

    public UserPreferencesStore(string? customFilePath = null)
    {
        _filePath = customFilePath ?? AppPaths.PreferencesFile;
        Current = LoadInternal();
    }

    public UserPreferencesModel Reload()
    {
        Current = LoadInternal();
        return Current;
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(Current, JsonOptions);
        File.WriteAllText(_filePath, json);
    }

    private UserPreferencesModel LoadInternal()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<UserPreferencesModel>(json, JsonOptions);
                if (loaded is not null)
                    return loaded;
            }
        }
        catch
        {
            // Bozuk tercih dosyasında güvenli varsayılanlara dönülür.
        }

        return new UserPreferencesModel();
    }
}

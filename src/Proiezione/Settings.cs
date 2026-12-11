using System.Text.Json;

namespace Proiezione;

/// <summary>Impostazioni salvate in %AppData%\Proiezione\settings.json.</summary>
public sealed class Settings
{
    public string? LogoPath { get; set; }
    public string? VideoPath { get; set; }
    public string? ScreenDeviceName { get; set; }
    public string? AudioDeviceId { get; set; }
    public int Volume { get; set; } = 100;
    public bool BackToLogoAtEnd { get; set; } = true;
    public bool LogoOnPause { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Proiezione", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch { /* impostazioni corrotte: si riparte dai default */ }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* non bloccare l'app per un errore di salvataggio */ }
    }
}

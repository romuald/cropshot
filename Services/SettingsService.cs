using System.IO;
using System.Text.Json;

namespace CropShot.Services;

public static class SettingsService
{
    private static readonly string ConfigFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CropShot");
    private static readonly string ConfigFilePath = Path.Combine(ConfigFolder, "settings.json");

    public sealed class AppSettings
    {
        public string SaveFolder { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "CropShot");
    }

    public static AppSettings Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigFilePath)) ?? new AppSettings();
            }
        }
        catch (Exception)
        {
            Current = new AppSettings();
        }
    }

    public static void Save()
    {
        Directory.CreateDirectory(ConfigFolder);
        File.WriteAllText(
            ConfigFilePath,
            JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
    }
}

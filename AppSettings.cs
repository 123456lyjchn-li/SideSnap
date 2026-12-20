using System.Text.Json;

namespace SideSnap;

internal sealed class AppSettings
{
    public string SaveDirectory { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "SideSnap");
    public string Format { get; set; } = "PNG";
    public bool AskWhereToSave { get; set; }
    public bool CopyToClipboard { get; set; } = true;
    public bool ShowNotification { get; set; } = true;

    public static string ConfigPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SideSnap", "settings.json");

    public static AppSettings Load(out string? warning)
    {
        warning = null;
        try
        {
            if (!File.Exists(ConfigPath)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath)) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            warning = "读取设置失败，已使用默认设置。原设置文件未删除。\n" + ex.Message;
            return new AppSettings();
        }
    }

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(SaveDirectory))
            SaveDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "SideSnap");
        if (Format != "PNG" && Format != "JPEG") Format = "PNG";
    }

    public void Save()
    {
        Normalize();
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        string temp = ConfigPath + ".new";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, ConfigPath, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

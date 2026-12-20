using System.Text.Json;
using System.Text.Json.Serialization;

namespace IPBanGui.Core;

public enum ThemeMode
{
    System,
    Light,
    Dark,
}

public sealed class WindowPlace
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>Einstellungen der Oberfläche selbst (nicht von IPBan) in %APPDATA%\IPBanGui\settings.json.</summary>
public sealed class AppSettings
{
    public UiLanguage Language { get; set; } = UiLanguage.Auto;
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    /// <summary>Eigener IPBan-Ordner, falls der Dienst nicht gefunden wird (leer = automatisch).</summary>
    public string IpbanFolder { get; set; } = "";

    /// <summary>Wie viele Tage die Übersicht aus dem Log auswertet.</summary>
    public int StatsDays { get; set; } = 14;

    public bool SidebarOpen { get; set; } = true;
    public WindowPlace? Window { get; set; }

    public void Normalize()
    {
        IpbanFolder ??= "";
        if (StatsDays is not (7 or 14 or 30)) StatsDays = 14;
        if (!Enum.IsDefined(Theme)) Theme = ThemeMode.System;
        if (!Enum.IsDefined(Language)) Language = UiLanguage.Auto;
    }
}

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public string Folder { get; }
    private string File_ => Path.Combine(Folder, "settings.json");
    public string? LastSaveError { get; private set; }

    public SettingsStore(string? folder = null)
    {
        Folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "IPBanGui");
        Directory.CreateDirectory(Folder);
    }

    public AppSettings Load()
    {
        foreach (var file in new[] { File_, File_ + ".bak" })
        {
            try
            {
                if (!File.Exists(file)) continue;
                if (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), Json) is not { } s) continue;
                s.Normalize();
                return s;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                // kaputt oder gesperrt: die Sicherung daneben versuchen, sonst Standard
            }
        }
        return new AppSettings();
    }

    public bool TrySave(AppSettings s)
    {
        try
        {
            var tmp = File_ + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            if (File.Exists(File_)) File.Copy(File_, File_ + ".bak", overwrite: true);
            File.Move(tmp, File_, overwrite: true);
            LastSaveError = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastSaveError = ex.Message;
            return false;
        }
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace GuiForIPBan.Core;

public enum ThemeMode
{
    System,
    Light,
    Dark,
}

public enum UpdateMode
{
    Manual,
    Notify,
    Automatic,
}

public sealed class WindowPlace
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>Einstellungen der Oberfläche selbst (nicht von IPBan) in %APPDATA%\GuiForIPBan\settings.json.</summary>
public sealed class AppSettings
{
    public UiLanguage Language { get; set; } = UiLanguage.Auto;
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    /// <summary>Eigener IPBan-Ordner, falls der Dienst nicht gefunden wird (leer = automatisch).</summary>
    public string IpbanFolder { get; set; } = "";

    /// <summary>Wie viele Tage die Übersicht aus dem Log auswertet.</summary>
    public int StatsDays { get; set; } = 14;

    public WindowPlace? Window { get; set; }

    /// <summary>Symbol im Infobereich (Taskleiste rechts) zeigen.</summary>
    public bool ShowTrayIcon { get; set; } = true;

    /// <summary>Schließen-Knopf versteckt das Fenster nur; beendet wird über das Menü im Infobereich.</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>Minimieren legt das Fenster in den Infobereich statt in die Taskleiste.</summary>
    public bool MinimizeToTray { get; set; }

    /// <summary>Beim Autostart nur im Infobereich starten, ohne Fenster.</summary>
    public bool StartMinimized { get; set; } = true;

    /// <summary>Hinweis im Infobereich, wenn IPBan eine neue Adresse sperrt oder der Dienst stehen bleibt.</summary>
    public bool NotifyBans { get; set; }

    public UpdateMode Updates { get; set; } = UpdateMode.Notify;
    public DateTime LastUpdateCheck { get; set; }

    /// <summary>Der Hinweis „läuft im Infobereich weiter“ kam schon einmal.</summary>
    public bool TrayHintShown { get; set; }

    /// <summary>Für diese Version kam schon ein Hinweis „Update ist da“.</summary>
    public string UpdateNotified { get; set; } = "";

    /// <summary>
    /// Eigene Adressen, wie IPBan sie zuletzt beim Start ins Log schrieb. Läuft der Dienst länger, als NLog Archive aufhebt,
    /// stehen sie in keinem Log mehr; der Schutz vor dem Sperren der eigenen IP braucht sie trotzdem.
    /// </summary>
    public string KnownPublicIp { get; set; } = "";
    public string KnownLocalIp { get; set; } = "";

    public void Normalize()
    {
        IpbanFolder ??= "";
        KnownPublicIp ??= "";
        KnownLocalIp ??= "";
        if (StatsDays is not (7 or 14 or 30)) StatsDays = 14;
        if (!Enum.IsDefined(Theme)) Theme = ThemeMode.System;
        if (!Enum.IsDefined(Language)) Language = UiLanguage.Auto;
        if (!Enum.IsDefined(Updates)) Updates = UpdateMode.Notify;
        if (LastUpdateCheck > DateTime.Now) LastUpdateCheck = default;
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
        Folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GuiForIPBan");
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

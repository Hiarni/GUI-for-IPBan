using Microsoft.Win32;

namespace GuiForIPBan.App.Services;

/// <summary>
/// Setup-Installation: nach einem Update aus dem Programm (tauscht nur die EXE) die Version unter „Apps“ nachziehen.
/// Das Setup installiert für alle Benutzer (HKLM), das Programm läuft als Administrator und darf den Eintrag schreiben.
/// </summary>
public static class InstallInfo
{
    // AppId aus installer\GuiForIPBan.iss, Inno Setup hängt „_is1“ an
    public const string AppId = "{5AE82F8B-DAE6-41E4-90FA-8D6E76E370C4}";
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppId + "_is1";

    public static void RefreshVersion(string exePath, string version)
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(Key, writable: true);
            // nur die installierte EXE, nicht eine portable Kopie an anderem Ort
            if (k?.GetValue("InstallLocation") is not string dir
                || !string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetDirectoryName(Path.GetFullPath(exePath))?.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                || k.GetValue("DisplayVersion") as string == version) return;
            k.SetValue("DisplayVersion", version);
        }
        catch
        {
            // ohne Nachtrag weiter
        }
    }

    /// <summary>Entwicklungsfassung aus bin\Debug oder bin\Release: nie in den Autostart nehmen.</summary>
    public static bool IsDevBuild(string exePath) =>
        exePath.Contains(@"\bin\Debug\", StringComparison.OrdinalIgnoreCase) || exePath.Contains(@"\bin\Release\", StringComparison.OrdinalIgnoreCase);
}

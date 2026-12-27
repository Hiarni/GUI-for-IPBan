using System.ComponentModel;
using System.Diagnostics;

namespace GuiForIPBan.App.Services;

/// <summary>
/// Öffnet Webseiten mit normalen Rechten. Direkt gestartet erbte der Browser die Adminrechte dieses Programms, und sein
/// Startbefehl steht in der Registry des Benutzers, die jedes Programm ändern kann.
/// </summary>
public static class WebLink
{
    private static readonly Guid ShellWindows = new("9BA05972-F6A8-11CF-A442-00A0C90A8F39");

    public static bool Open(string url, bool elevated)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps) return false;
        try
        {
            if (elevated) ShellExecute(u.AbsoluteUri);
            else Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or System.Runtime.InteropServices.COMException or InvalidOperationException or UnauthorizedAccessException
            or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException)
        {
            App.LogError(ex);
            return false;
        }
    }

    /// <summary>Lässt den laufenden Explorer starten, der ohne Adminrechte läuft (über das Desktop-Fenster).</summary>
    internal static void ShellExecute(string file, string args = "", int show = 1)
    {
        dynamic windows = Activator.CreateInstance(Type.GetTypeFromCLSID(ShellWindows, throwOnError: true)!)!;
        // 0 = Desktop (CSIDL_DESKTOP), 8 = SWC_DESKTOP, 1 = SWFO_NEEDDISPATCH
        dynamic desktop = windows.FindWindowSW(0, null, 8, out int _, 1)
            ?? throw new InvalidOperationException("Kein Desktop-Fenster (läuft der Explorer?)");
        desktop.Document.Application.ShellExecute(file, args, "", "open", show);
    }
}

using System.Diagnostics;
using System.Security;
using System.Text;

namespace GuiForIPBan.App.Services;

/// <summary>
/// Aufgabe mit höchsten Rechten statt …\Run (das hinge beim Anmelden an der UAC-Abfrage); nur für eine EXE an einem
/// Ort, den allein Administratoren ändern können (<see cref="SecureLocation"/>).
/// </summary>
public static class Autostart
{
    public const string TaskName = "GUI for IPBan";

    /// <summary>Programm, das die Aufgabe startet, oder null, wenn es keine gibt.</summary>
    public static string? TaskCommand()
    {
        try
        {
            dynamic? root = Root();
            if (root is null) return null;
            dynamic task = root.GetTask(TaskName);
            string path = task.Definition.Actions.Item(1).Path;
            return Environment.ExpandEnvironmentVariables(path).Trim().Trim('"');
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Eine Aufgabe für eine andere (vielleicht gelöschte) EXE zählt nicht; Einschalten ersetzt sie.</summary>
    public static bool IsOnForThisExe =>
        TaskCommand() is { } cmd && Environment.ProcessPath is { } exe && string.Equals(Path.GetFullPath(cmd), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase);

    /// <summary>Aufgabe anlegen oder ersetzen; false, wenn Windows sie ablehnt.</summary>
    public static bool Enable(string exe, bool minimized)
    {
        // portabel nie: die EXE lädt ihre DLLs aus dem Temp-Ordner, den jedes Programm des Benutzers ändern kann
        if (!AppUpdate.IsInstalled(exe) || !SecureLocation.IsSecure(exe)) return false;
        var xml = Xml(exe, minimized);
        try
        {
            dynamic? root = Root();
            if (root is not null)
            {
                // 6 = anlegen oder ändern, 3 = als angemeldeter Benutzer
                root.RegisterTask(TaskName, xml, 6, null, null, 3, null);
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Autostart über COM: " + ex.Message);
        }
        // Ersatzweg schtasks.exe; die XML-Datei liegt nur kurz in einem Ordner, den nur Administratoren ändern können
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        var file = Path.Combine(dir, $"guiforipban-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, xml, Encoding.Unicode);
            return Schtasks("/Create", "/TN", TaskName, "/XML", file, "/F");
        }
        catch
        {
            return false;
        }
        finally
        {
            try { File.Delete(file); } catch { }
        }
    }

    public static void Disable()
    {
        try
        {
            dynamic? root = Root();
            if (root is not null)
            {
                root.DeleteTask(TaskName, 0);
                return;
            }
        }
        catch
        {
            // fehlt schon oder COM geht nicht: schtasks versuchen
        }
        if (TaskCommand() is not null) Schtasks("/Delete", "/TN", TaskName, "/F");
    }

    /// <summary>
    /// Bis 1.1.4 ging der Autostart auch portabel; so eine Aufgabe startet weiter mit Adminrechten und muss weg, egal
    /// welche Fassung gerade läuft. true = entfernt, false = ließ sich nicht entfernen, null = es gibt keine.
    /// </summary>
    public static bool? DropPortable()
    {
        if (!Environment.IsPrivilegedProcess || TaskCommand() is not { } command || AppUpdate.IsInstalled(command)) return null;
        Disable();
        return TaskCommand() is null;
    }

    public static string NotRemovedText => L.T($"Eine portable Fassung startet noch mit Windows, das ist nicht sicher. Bitte die Aufgabe „{TaskName}“ in der Aufgabenplanung löschen.",
        $"A portable copy still starts with Windows, which is not safe. Please delete the task “{TaskName}” in Task Scheduler.");

    private static dynamic? Root()
    {
        var type = Type.GetTypeFromProgID("Schedule.Service");
        if (type is null) return null;
        dynamic service = Activator.CreateInstance(type)!;
        service.Connect();
        return service.GetFolder(@"\");
    }

    private static bool Schtasks(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi);
            if (p is null) return false;
            if (!p.WaitForExit(8000))
            {
                try { p.Kill(); } catch { }
                return false;
            }
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Nur bei der Anmeldung dieses Benutzers starten (nicht bei jedem, der sich anmeldet).</summary>
    private static string User => System.Security.Principal.WindowsIdentity.GetCurrent().Name;

    internal static string Xml(string exe, bool minimized) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo>
            <Author>GUI for IPBan</Author>
            <Description>GUI for IPBan beim Anmelden starten / start GUI for IPBan at logon</Description>
            <URI>\{TaskName}</URI>
          </RegistrationInfo>
          <Principals>
            <Principal id="Author">
              <UserId>{SecurityElement.Escape(User)}</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
          <Settings>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
            <Priority>6</Priority>
          </Settings>
          <Triggers>
            <LogonTrigger>
              <Enabled>true</Enabled>
              <UserId>{SecurityElement.Escape(User)}</UserId>
              <Delay>PT10S</Delay>
            </LogonTrigger>
          </Triggers>
          <Actions Context="Author">
            <Exec>
              <Command>"{SecurityElement.Escape(exe)}"</Command>
              {(minimized ? "<Arguments>--minimized</Arguments>" : "")}
            </Exec>
          </Actions>
        </Task>
        """;
}

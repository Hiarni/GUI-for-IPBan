using System.Diagnostics;
using System.ServiceProcess;
using Microsoft.Win32;

namespace GuiForIPBan.Core;

public enum ServiceState
{
    Missing,
    Stopped,
    Starting,
    Running,
    Stopping,
}

public enum StartMode
{
    Unknown,
    Automatic,
    Delayed,
    Manual,
    Disabled,
}

/// <summary>Wo IPBan liegt, welche Version es ist und wie der Dienst steht.</summary>
public sealed class Install
{
    public const string ServiceName = "IPBAN";
    public const string DefaultFolder = @"C:\Program Files\IPBan";

    public string Folder { get; }
    public string ConfigFile => Path.Combine(Folder, "ipban.config");
    public string OverrideFile => Path.Combine(Folder, "ipban.override.config");
    public string DbFile => Path.Combine(Folder, "ipban.sqlite");
    public string LogFile => Path.Combine(Folder, "logfile.txt");
    public string ExeFile => Path.Combine(Folder, "DigitalRuby.IPBan.exe");

    public bool Exists => File.Exists(ConfigFile);

    public Install(string folder) => Folder = folder;

    /// <summary>Ordner aus dem Dienst (ImagePath), sonst der eigene Pfad aus den Einstellungen, sonst der Standard.</summary>
    public static Install Find(string? custom = null)
    {
        if (!string.IsNullOrWhiteSpace(custom) && File.Exists(Path.Combine(custom, "ipban.config"))) return new Install(custom);
        if (ServiceFolder() is { } svc && File.Exists(Path.Combine(svc, "ipban.config"))) return new Install(svc);
        return new Install(DefaultFolder);
    }

    private static string? ServiceFolder()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + ServiceName);
            if (key?.GetValue("ImagePath") is not string image) return null;
            image = Environment.ExpandEnvironmentVariables(image).Trim();
            // "C:\Program Files\IPBan\DigitalRuby.IPBan.exe" -service  →  Pfad in Anführungszeichen oder bis .exe
            var exe = image.StartsWith('"') ? image[1..image.IndexOf('"', 1)] : image[..(image.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) is var i and >= 0 ? i + 4 : image.Length)];
            return Path.GetDirectoryName(exe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        {
            return null;
        }
    }

    public string Version
    {
        get
        {
            try { return File.Exists(ExeFile) ? FileVersionInfo.GetVersionInfo(ExeFile).ProductVersion?.Split('+')[0] ?? "" : ""; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
        }
    }

    /// <summary>
    /// Seit wann der Dienst läuft: Startzeit seines Prozesses. Das Log nennt sie nur beim Start, und NLog löscht alte Archive.
    /// null, wenn er nicht läuft oder sich das nicht lesen lässt.
    /// </summary>
    public DateTime? ProcessStarted()
    {
        try
        {
            DateTime? first = null;
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExeFile)))
            {
                using (p)
                {
                    try
                    {
                        if (first is null || p.StartTime < first) first = p.StartTime;
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                }
            }
            return first;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public static ServiceState State()
    {
        try
        {
            using var sc = new ServiceController(ServiceName);
            return sc.Status switch
            {
                ServiceControllerStatus.Running => ServiceState.Running,
                ServiceControllerStatus.StartPending or ServiceControllerStatus.ContinuePending => ServiceState.Starting,
                ServiceControllerStatus.StopPending or ServiceControllerStatus.PausePending => ServiceState.Stopping,
                _ => ServiceState.Stopped,
            };
        }
        catch (InvalidOperationException)
        {
            return ServiceState.Missing;
        }
    }

    public static StartMode Startup()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + ServiceName);
            if (key is null) return StartMode.Unknown;
            var start = key.GetValue("Start") as int? ?? 0;
            var delayed = key.GetValue("DelayedAutostart") as int? == 1;
            return start switch
            {
                2 => delayed ? StartMode.Delayed : StartMode.Automatic,
                3 => StartMode.Manual,
                4 => StartMode.Disabled,
                _ => StartMode.Unknown,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return StartMode.Unknown;
        }
    }

    /// <summary>Starten, Stoppen oder Neustarten; wartet höchstens 60 s auf den neuen Zustand.</summary>
    public static async Task ControlAsync(bool start, bool stop)
    {
        await Task.Run(() =>
        {
            using var sc = new ServiceController(ServiceName);
            var wait = TimeSpan.FromSeconds(60);
            if (stop && sc.Status is not (ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending))
            {
                sc.Stop();
            }
            if (stop) sc.WaitForStatus(ServiceControllerStatus.Stopped, wait);
            if (!start) return;
            sc.Refresh();
            if (sc.Status != ServiceControllerStatus.Running)
            {
                if (sc.Status != ServiceControllerStatus.StartPending) sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, wait);
            }
        });
    }

    /// <summary>Startart über sc.exe (über die Registry ginge es erst nach einem Neustart von Windows).</summary>
    public static async Task<string?> SetStartupAsync(StartMode mode)
    {
        var arg = mode switch
        {
            StartMode.Automatic => "auto",
            StartMode.Delayed => "delayed-auto",
            StartMode.Manual => "demand",
            StartMode.Disabled => "disabled",
            _ => null,
        };
        if (arg is null) return null;
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"), $"config {ServiceName} start= {arg}")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = Process.Start(psi)!;
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return p.ExitCode == 0 ? null : output.Trim();
    }
}

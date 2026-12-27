using CommunityToolkit.Mvvm.ComponentModel;
using GuiForIPBan.Core;
using Microsoft.Win32;

namespace GuiForIPBan.App.ViewModels;

/// <summary>Eine überwachte Quelle (RDP, SSH, MSSQL …) mit allen Regeln dafür und ob sie auf diesem PC greift.</summary>
public sealed record SourceRow(string Name, string Detail, string Where, string StateText, string Tone, int Failures, bool Ready)
{
    public string FailuresText => Failures > 0 ? L.T($"{Failures:N0} Fehlversuche", $"{Failures:N0} failed logins") : "";
}

public sealed partial class MainViewModel
{
    [ObservableProperty] private List<SourceRow> _sources = [];
    [ObservableProperty] private bool _showAllSources;
    [ObservableProperty] private List<SourceRow> _sourcesShown = [];
    [ObservableProperty] private string _sourcesSummary = "";

    partial void OnShowAllSourcesChanged(bool value) => FilterSources();

    private HashSet<string> _readyPlaces = [];

    private static IEnumerable<string> FilePlaces(IEnumerable<WatchRule> rules) =>
        rules.Where(r => !r.EventLog).SelectMany(r => r.Where.Split('\n')).Where(w => w.Length > 0 && !w.StartsWith('/')).Distinct(StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> EventPlaces(IEnumerable<WatchRule> rules) =>
        rules.Where(r => r.EventLog).Select(r => r.Where).Where(w => w.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Protokolle und Logordner, die es auf diesem PC gibt. Im Hintergrund: ein Netzpfad kann lange nicht antworten.</summary>
    private static HashSet<string> FindReadyPlaces(IpbanConfig config)
    {
        var win = config.Rules.Where(IpbanConfig.ForWindows).ToList();
        return EventPlaces(win).Where(ChannelExists).Concat(FilePlaces(win).Where(IpbanConfig.LogFolderExists)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private void LoadSources()
    {
        if (Config is null)
        {
            Sources = [];
            SourcesSummary = "";
            FilterSources();
            return;
        }
        var failures = _stats.Events.Where(e => e.Kind == LogKind.Failure)
            .GroupBy(e => e.Source, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        var rows = new List<SourceRow>();
        foreach (var g in Config.Rules.Where(r => r.Source.Length > 0).GroupBy(r => r.Source, StringComparer.OrdinalIgnoreCase))
        {
            var rules = g.ToList();
            var win = rules.Where(IpbanConfig.ForWindows).ToList();
            var events = EventPlaces(win).ToList();
            var files = FilePlaces(win).ToList();
            var readyEvents = events.Where(_readyPlaces.Contains).ToList();
            var readyFiles = files.Where(_readyPlaces.Contains).ToList();
            var count = failures.GetValueOrDefault(g.Key);
            string state, tone;
            bool ready;
            if (win.Count == 0)
            {
                (state, tone, ready) = (L.T("Nur Linux", "Linux only"), "Neutral", false);
            }
            else if (readyEvents.Count + readyFiles.Count == 0)
            {
                (state, tone, ready) = (L.T("Nicht auf diesem PC", "Not on this PC"), "Neutral", false);
            }
            else
            {
                (state, tone, ready) = (count > 0 ? L.T("Aktiv · Angriffe erkannt", "Active · attacks seen") : L.T("Bereit", "Ready"), count > 0 ? "Warn" : "Ok", true);
            }
            var parts = new List<string>();
            if (events.Count > 0) parts.Add(L.T($"{win.Count(r => r.EventLog)} Ereignis-Regeln", $"{win.Count(r => r.EventLog)} event rules"));
            if (files.Count > 0) parts.Add(L.T($"{files.Count} Logdatei-Pfade", $"{files.Count} log file paths"));
            var where = string.Join("\n", events.Select(e => (readyEvents.Contains(e) ? "✓ " : "· ") + L.T("Ereignisprotokoll: ", "Event log: ") + e)
                .Concat(files.Select(f => (readyFiles.Contains(f) ? "✓ " : "· ") + f)));
            rows.Add(new SourceRow(g.Key, string.Join(" · ", parts), where, state, tone, count, ready));
        }
        Sources = rows.OrderByDescending(r => r.Failures).ThenByDescending(r => r.Ready).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        SourcesSummary = L.T($"{rows.Count(r => r.Ready)} von {rows.Count} Quellen greifen auf diesem PC.", $"{rows.Count(r => r.Ready)} of {rows.Count} sources apply on this PC.");
        FilterSources();
    }

    private void FilterSources() => SourcesShown = ShowAllSources ? Sources : Sources.Where(s => s.Ready).ToList();

    /// <summary>Gibt es das Ereignisprotokoll (z. B. „OpenSSH/Operational“) auf diesem PC? Alle Kanäle stehen unter WINEVT\Channels.</summary>
    private static bool ChannelExists(string channel)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WINEVT\Channels\" + channel);
            return key is not null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return true;
        }
    }
}

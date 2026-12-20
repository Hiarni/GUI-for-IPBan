using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using GuiForIPBan.Core;

namespace GuiForIPBan.App.ViewModels;

public sealed record LogRow(LogLine Line)
{
    public string Time => Line.Time.ToString("dd.MM. HH:mm:ss", L.Culture);
    public string Level => Line.Level;
    public string Text => Line.Text.Split('\n')[0];
    public string Full => Line.Text;
    public bool HasMore => Line.Text.Contains('\n');

    public string Tone => Line.Kind switch
    {
        LogKind.Ban => "Error",
        LogKind.Failure => "Warn",
        LogKind.Unban when Line.Forgotten => "Neutral",
        LogKind.Unban or LogKind.Success => "Ok",
        LogKind.Error => "Error",
        _ => Line.Level == "WARN" ? "Info" : "Neutral",
    };

    public string KindText => Line.Kind switch
    {
        LogKind.Ban => L.T("Sperre", "Ban"),
        LogKind.Failure => L.T("Fehlversuch", "Failed"),
        LogKind.Unban when Line.Forgotten => L.T("Vergessen", "Forgotten"),
        LogKind.Unban => L.T("Entsperrt", "Unbanned"),
        LogKind.Success => L.T("Anmeldung", "Login"),
        LogKind.Error => L.T("Fehler", "Error"),
        _ => Line.Level switch { "WARN" => L.T("Hinweis", "Notice"), "INFO" => "Info", _ => Line.Level },
    };
}

public sealed partial class MainViewModel
{
    private const int LogMax = 3000;

    public ObservableCollection<LogRow> LogRows { get; } = [];
    public ICollectionView LogView { get; private set; } = null!;

    [ObservableProperty] private string _logFilter = "All";
    [ObservableProperty] private string _logSearch = "";
    [ObservableProperty] private bool _logFollow = true;
    [ObservableProperty] private int _logShown;

    /// <summary>Die Protokollseite ist offen: dann liest das 5-Sekunden-Auffrischen auch das Log neu.</summary>
    public bool LogActive { get; set; }

    /// <summary>Neue Zeilen sind dazugekommen (die Seite scrollt dann ans Ende, wenn „Mitlaufen“ an ist).</summary>
    public event Action? LogAppended;

    private DateTime _logStamp;
    private long _logLength;

    partial void OnLogFilterChanged(string value) => RefreshLogView();
    partial void OnLogSearchChanged(string value) => RefreshLogView();

    private void InitLog()
    {
        LogView = CollectionViewSource.GetDefaultView(LogRows);
        LogView.Filter = o => o is LogRow r && LogMatches(r);
    }

    private bool LogMatches(LogRow r)
    {
        var ok = LogFilter switch
        {
            "Events" => r.Line.Kind is LogKind.Ban or LogKind.Failure or LogKind.Unban or LogKind.Success,
            "Bans" => r.Line.Kind is LogKind.Ban or LogKind.Unban,
            "Warn" => r.Line.Kind == LogKind.Error || r.Line.Level is "ERROR" or "FATAL" || (r.Line.Level == "WARN" && r.Line.Kind == LogKind.Other),
            _ => true,
        };
        var q = LogSearch.Trim();
        return ok && (q.Length == 0 || r.Line.Text.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshLogView()
    {
        LogView.Refresh();
        LogShown = LogRows.Count(LogMatches);
    }

    /// <summary>Liest logfile.txt (und, wenn die heute noch kurz ist, das Archiv davor) neu, aber nur, wenn sich die Datei geändert hat.</summary>
    public async Task RefreshLogAsync(bool force = false)
    {
        var file = Install.LogFile;
        var info = new FileInfo(file);
        if (!info.Exists)
        {
            LogRows.Clear();
            RefreshLogView();
            return;
        }
        if (!force && info.LastWriteTime == _logStamp && info.Length == _logLength) return;
        _logStamp = info.LastWriteTime;
        _logLength = info.Length;
        var folder = Install.Folder;
        var lines = await Task.Run(() =>
        {
            try
            {
                var list = LogParser.ReadFile(file);
                if (list.Count < 300)
                {
                    // Archiv von gestern dazu: NLog nummeriert fortlaufend, das neueste Archiv ist das zuletzt geschriebene
                    var prev = LogParser.Files(folder, DateTime.MinValue).Where(f => !f.EndsWith("logfile.txt", StringComparison.OrdinalIgnoreCase)).LastOrDefault();
                    if (prev is not null) list.InsertRange(0, LogParser.ReadFile(prev));
                }
                return list.Count > LogMax ? list[^LogMax..] : list;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        });
        if (lines is null) return;
        var known = LogRows.Count;
        // nur Zeilen anhängen, wenn der Anfang gleich geblieben ist (kein Tageswechsel): Auswahl und Bildlauf bleiben
        if (known > 0 && lines.Count >= known && lines[0] == LogRows[0].Line && lines[known - 1] == LogRows[known - 1].Line)
        {
            for (var i = known; i < lines.Count; i++) LogRows.Add(new LogRow(lines[i]));
        }
        else
        {
            LogRows.Clear();
            foreach (var l in lines) LogRows.Add(new LogRow(l));
        }
        LogShown = LogRows.Count(LogMatches);
        if (LogRows.Count != known) LogAppended?.Invoke();
    }
}

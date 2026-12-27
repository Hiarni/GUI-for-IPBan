using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GuiForIPBan.Core;

public enum LogKind
{
    Other,
    Failure,
    Ban,
    Unban,
    Success,
    Error,
}

/// <summary>
/// Zeile aus logfile.txt („2026-12-18 09:53:04.3515|WARN|IPBan|Text“). <paramref name="Count"/>: der wievielte Fehlversuch;
/// <paramref name="Forgotten"/>: Fehlversuche vergessen, die Adresse war nie gesperrt.
/// </summary>
public sealed record LogLine(DateTime Time, string Level, string Text, LogKind Kind, string Ip, string User, string Source, int Count = 0, bool Forgotten = false)
{
    public bool IsWarnOrWorse => Level is "WARN" or "ERROR" or "FATAL";
}

public sealed class LogStats
{
    public List<LogLine> Events { get; } = [];
    public DateTime? ServiceStarted { get; set; }
    public string LocalIp { get; set; } = "";
    public string PublicIp { get; set; } = "";
}

public static partial class LogParser
{
    // NLog-Layout von IPBan: ${longdate}|${level}|${logger}|${message}
    [GeneratedRegex(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d+)?)\|([A-Z]+)\|[^|]*\|(.*)$")]
    private static partial Regex LineRx();

    // Der Benutzername kommt vom Angreifer und darf Kommas enthalten: bis zu den festen Feldern dahinter lesen.
    // Login failure: {ip}, {user}, {source}, {count}, {log}, reason: …
    [GeneratedRegex(@"^Login failure: ([^,]+), (.*?), ([^,]*), (\d+)(?:,|$)")]
    private static partial Regex FailureRx();

    // Banning ip address: {ip}, user name: {user}, config blacklisted: …, count: …, extra info: …, duration: …
    [GeneratedRegex(@"^Banning ip address: ([^,]+), user name: (.*?), config blacklisted: ")]
    private static partial Regex BanRx();

    [GeneratedRegex(@"^(?:Un-banning (?:whitelisted )?ip address|(Forgetting) failed login ip address) ([^\s,]+)")]
    private static partial Regex UnbanRx();

    [GeneratedRegex(@"^Login succeeded, address: ([^,]+), user name: (.*?), source: (.*)$")]
    private static partial Regex SuccessRx();

    public static LogLine? Parse(string line)
    {
        var m = LineRx().Match(line);
        if (!m.Success) return null;
        if (!DateTime.TryParseExact(m.Groups[1].Value, ["yyyy-MM-dd HH:mm:ss.FFFF", "yyyy-MM-dd HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return null;
        var level = m.Groups[2].Value;
        var text = m.Groups[3].Value;
        if ((m = FailureRx().Match(text)).Success) return new LogLine(time, level, text, LogKind.Failure, m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim(), m.Groups[3].Value.Trim(), int.TryParse(m.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0);
        if ((m = BanRx().Match(text)).Success) return new LogLine(time, level, text, LogKind.Ban, m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim(), "");
        if ((m = UnbanRx().Match(text)).Success) return new LogLine(time, level, text, LogKind.Unban, m.Groups[2].Value.Trim(), "", "", Forgotten: m.Groups[1].Success);
        if ((m = SuccessRx().Match(text)).Success) return new LogLine(time, level, text, LogKind.Success, m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim(), m.Groups[3].Value.Trim());
        return new LogLine(time, level, text, level is "ERROR" or "FATAL" ? LogKind.Error : LogKind.Other, "", "", "");
    }

    /// <summary>
    /// Um wie viele Zeilen das Fenster <paramref name="now"/> gegenüber <paramref name="before"/> weitergerückt ist
    /// (so viele fallen vorn weg, der Rest kommt hinten dazu); -1, wenn beide nicht zusammenhängen.
    /// </summary>
    public static int Scrolled(IReadOnlyList<LogLine> before, IReadOnlyList<LogLine> now)
    {
        if (before.Count == 0 || now.Count == 0) return -1;
        for (var skip = Math.Max(0, before.Count - now.Count); skip < before.Count; skip++)
        {
            if (before[skip] == now[0] && before[^1] == now[before.Count - skip - 1]) return skip;
        }
        return -1;
    }

    /// <summary>Alle Zeilen einer Datei; Fortsetzungszeilen (Stacktraces) hängen an der Zeile davor.</summary>
    public static List<LogLine> ReadFile(string file)
    {
        var list = new List<LogLine>();
        foreach (var raw in ReadLines(file))
        {
            if (Parse(raw) is { } l)
            {
                list.Add(l);
            }
            else if (list.Count > 0 && raw.Length > 0)
            {
                var last = list[^1];
                list[^1] = last with { Text = last.Text + "\n" + raw };
            }
        }
        return list;
    }

    /// <summary>Liest auch, während NLog die Datei offen hat.</summary>
    public static IEnumerable<string> ReadLines(string file)
    {
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var r = new StreamReader(fs, Encoding.UTF8);
        while (r.ReadLine() is { } line) yield return line;
    }

    /// <summary>Die aktuelle logfile.txt und die Archive logfile1.txt, logfile2.txt … (NLog nummeriert fortlaufend).</summary>
    public static List<string> Files(string folder, DateTime since)
    {
        try
        {
            return Directory.GetFiles(folder, "logfile*.txt")
                .Where(f => File.GetLastWriteTime(f) >= since)
                .OrderBy(File.GetLastWriteTime)
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Was eine Datei beiträgt. Archive ändern sich nicht mehr: sie werden nur einmal gelesen, nicht bei jedem Auffrischen.</summary>
    private sealed record FileSummary(long Length, DateTime Written, bool WithEvents, List<LogLine> Events, DateTime? Started, string LocalIp, string PublicIp);

    private static readonly Dictionary<string, FileSummary> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lock CacheLock = new();

    private static FileSummary Summarize(string file, bool withEvents)
    {
        // Größe und Zeit vor dem Lesen: wächst die Datei währenddessen, wird sie beim nächsten Mal neu gelesen
        var info = new FileInfo(file);
        lock (CacheLock)
        {
            if (Cache.TryGetValue(file, out var c) && c.Length == info.Length && c.Written == info.LastWriteTimeUtc && (c.WithEvents || !withEvents)) return c;
        }
        DateTime? started = null;
        string local = "", remote = "";
        var events = new List<LogLine>();
        foreach (var l in ReadFile(file))
        {
            // jeweils die letzte Angabe der Datei gilt (der jüngste Start)
            if (l.Text.StartsWith("IPBan service started", StringComparison.Ordinal)) started = l.Time;
            else if (l.Text.StartsWith("Local ip address: ", StringComparison.Ordinal)) local = l.Text[18..].Trim();
            else if (l.Text.StartsWith("Remote ip address: ", StringComparison.Ordinal)) remote = l.Text[19..].Trim();
            if (withEvents && l.Kind is not LogKind.Other) events.Add(l with { Text = "" });
        }
        var sum = new FileSummary(info.Length, info.LastWriteTimeUtc, withEvents, events, started, local, remote);
        lock (CacheLock) Cache[file] = sum;
        return sum;
    }

    /// <summary>Startzeit und eigene Adressen stehen nur beim Start im Log: dafür auch ältere Archive lesen, neueste zuerst.</summary>
    public static LogStats Stats(string folder, DateTime since)
    {
        var stats = new LogStats();
        var files = Files(folder, DateTime.MinValue);
        lock (CacheLock)
        {
            // umbenannte oder gelöschte Dateien vergessen (NLog verschiebt beim Archivieren)
            var dir = Path.TrimEndingDirectorySeparator(folder);
            foreach (var gone in Cache.Keys.Where(k => string.Equals(Path.GetDirectoryName(k), dir, StringComparison.OrdinalIgnoreCase) && !files.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList())
                Cache.Remove(gone);
        }
        var chunks = new List<List<LogLine>>();
        for (var i = files.Count - 1; i >= 0; i--)
        {
            bool inRange;
            try { inRange = File.GetLastWriteTime(files[i]) >= since; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            if (!inRange && stats.ServiceStarted is not null && stats.LocalIp.Length > 0 && stats.PublicIp.Length > 0) break;
            FileSummary sum;
            try { sum = Summarize(files[i], inRange); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            stats.ServiceStarted ??= sum.Started;
            if (stats.LocalIp.Length == 0) stats.LocalIp = sum.LocalIp;
            if (stats.PublicIp.Length == 0) stats.PublicIp = sum.PublicIp;
            if (inRange) chunks.Add(sum.Events);
        }
        // älteste Datei zuerst, dann stabil sortieren: Zeilen mit gleicher Zeit (Fehlversuch, dann Sperre) behalten die Reihenfolge der Datei
        chunks.Reverse();
        stats.Events.AddRange(chunks.SelectMany(c => c).Where(e => e.Time >= since).OrderBy(e => e.Time));
        return stats;
    }
}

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
/// Eine Zeile aus logfile.txt („2026-12-18 09:53:04.3515|WARN|IPBan|Text“), mit erkanntem Ereignis.
/// <paramref name="Count"/>: bei Fehlversuchen der wievielte Versuch dieser Adresse; <paramref name="Forgotten"/>: Entsperren
/// heißt hier „Fehlversuche vergessen“ (die Adresse war nie gesperrt).
/// </summary>
public sealed record LogLine(DateTime Time, string Level, string Text, LogKind Kind, string Ip, string User, string Source, int Count = 0, bool Forgotten = false)
{
    public bool IsWarnOrWorse => Level is "WARN" or "ERROR" or "FATAL";
}

/// <summary>Was das Log über die letzten Tage verrät: Sperren, Fehlversuche, Quellen, Benutzernamen.</summary>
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

    // Login failure: {ip}, {user}, {source}, {count}, {log}, reason: …
    [GeneratedRegex(@"^Login failure: ([^,]+), ([^,]*), ([^,]*), (\d+)")]
    private static partial Regex FailureRx();

    // Banning ip address: {ip}, user name: {user}, config blacklisted: …, count: …, extra info: …, duration: …
    [GeneratedRegex(@"^Banning ip address: ([^,]+), user name: ([^,]*),")]
    private static partial Regex BanRx();

    [GeneratedRegex(@"^(?:Un-banning (?:whitelisted )?ip address|(Forgetting) failed login ip address) ([^\s,]+)")]
    private static partial Regex UnbanRx();

    [GeneratedRegex(@"^Login succeeded, address: ([^,]+), user name: ([^,]*), source: (.*)$")]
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

    public static LogStats Stats(string folder, DateTime since)
    {
        var stats = new LogStats();
        foreach (var file in Files(folder, since))
        {
            List<LogLine> lines;
            try { lines = ReadFile(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var l in lines)
            {
                if (l.Text.StartsWith("IPBan service started", StringComparison.Ordinal)) stats.ServiceStarted = l.Time;
                else if (l.Text.StartsWith("Local ip address: ", StringComparison.Ordinal)) stats.LocalIp = l.Text[18..].Trim();
                else if (l.Text.StartsWith("Remote ip address: ", StringComparison.Ordinal)) stats.PublicIp = l.Text[19..].Trim();
                if (l.Time >= since && l.Kind is not LogKind.Other) stats.Events.Add(l with { Text = "" });
            }
        }
        // stabil sortieren: Zeilen mit gleicher Zeit (Fehlversuch, dann Sperre) behalten die Reihenfolge der Datei
        var sorted = stats.Events.OrderBy(e => e.Time).ToList();
        stats.Events.Clear();
        stats.Events.AddRange(sorted);
        return stats;
    }
}

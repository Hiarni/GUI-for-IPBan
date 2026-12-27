using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace GuiForIPBan.Core;

public sealed record WatchRule(string Source, string Id, bool EventLog, string Where, string Platform, int Threshold);

/// <summary>
/// Liest ipban.config samt ipban.override.config wie der Dienst (Override gewinnt) und schreibt nur in die Override-Datei,
/// damit ein IPBan-Update ipban.config ersetzen kann, ohne Einstellungen zu verlieren.
/// </summary>
public sealed class IpbanConfig
{
    private readonly Dictionary<string, string> _base = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _override = new(StringComparer.Ordinal);

    public string BaseFile { get; }
    public string OverrideFile { get; }
    public List<WatchRule> Rules { get; } = [];

    private IpbanConfig(string baseFile, string overrideFile)
    {
        BaseFile = baseFile;
        OverrideFile = overrideFile;
    }

    public static IpbanConfig Load(string baseFile, string overrideFile)
    {
        var c = new IpbanConfig(baseFile, overrideFile);
        var b = LoadXml(baseFile);
        Read(b, c._base);
        var o = File.Exists(overrideFile) ? LoadXml(overrideFile) : null;
        if (o is not null) Read(o, c._override);
        c.ReadRules(b);
        if (o is not null) c.ReadRules(o);
        return c;
    }

    private static XDocument LoadXml(string file)
    {
        // Dateien des Dienstes nie sperren: der schreibt und liest sie selbst
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return XDocument.Load(fs, LoadOptions.PreserveWhitespace);
    }

    private static void Read(XDocument doc, Dictionary<string, string> into)
    {
        foreach (var add in doc.Root?.Element("appSettings")?.Elements("add") ?? [])
        {
            if (add.Attribute("key")?.Value is { } key) into[key] = add.Attribute("value")?.Value ?? "";
        }
    }

    private void ReadRules(XDocument doc)
    {
        foreach (var g in doc.Root?.Element("ExpressionsToBlock")?.Element("Groups")?.Elements("Group") ?? [])
        {
            Rules.Add(new WatchRule(
                Text(g, "Source"), Text(g, "Id"), true, Text(g, "Path"), Text(g, "Platform"),
                int.TryParse(Text(g, "FailedLoginThreshold"), out var t) ? t : 0));
        }
        foreach (var f in doc.Root?.Element("LogFilesToParse")?.Element("LogFiles")?.Elements("LogFile") ?? [])
        {
            var paths = string.Join("\n", Text(f, "PathAndMask").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            Rules.Add(new WatchRule(
                Text(f, "Source"), Text(f, "Id"), false, paths, Text(f, "PlatformRegex"),
                int.TryParse(Text(f, "FailedLoginThreshold"), out var t) ? t : 0));
        }
    }

    private static string Text(XElement e, string name) => e.Element(name)?.Value.Trim() ?? "";

    public string Get(string key) => _override.TryGetValue(key, out var v) ? v : _base.GetValueOrDefault(key, "");

    public bool IsOverridden(string key) => _override.ContainsKey(key);

    public string BaseValue(string key) => _base.GetValueOrDefault(key, "");

    public bool GetBool(string key) => bool.TryParse(Get(key), out var b) && b;

    public int GetInt(string key, int fallback) => int.TryParse(Get(key), out var i) ? i : fallback;

    /// <summary>Liste aus kommagetrennten Einträgen (Whitelist, Blacklist …), auch mit Zeilenumbrüchen.</summary>
    public List<string> GetList(string key) =>
        Get(key).Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    /// <summary>Gleicht ein Wert dem aus ipban.config, fliegt er aus der Override-Datei. Vorher Sicherung *.bak.</summary>
    public void Save(IReadOnlyDictionary<string, string> changes)
    {
        if (changes.Count == 0) return;
        var doc = File.Exists(OverrideFile) ? LoadXml(OverrideFile) : new XDocument(new XElement("configuration"));
        var root = doc.Root ?? throw new InvalidDataException("ipban.override.config: no root");
        var settings = root.Element("appSettings");
        if (settings is null)
        {
            settings = new XElement("appSettings", "\n\t");
            root.Add("\t", settings, "\n");
        }
        foreach (var (key, value) in changes)
        {
            var existing = settings.Elements("add").Where(a => a.Attribute("key")?.Value == key).ToList();
            var same = _base.TryGetValue(key, out var bv) ? bv == value : value.Length == 0;
            if (same)
            {
                foreach (var e in existing) RemoveWithIndent(e);
                _override.Remove(key);
                continue;
            }
            if (existing.Count > 0)
            {
                existing[0].SetAttributeValue("value", value);
                foreach (var extra in existing.Skip(1)) RemoveWithIndent(extra);
            }
            else
            {
                // eingerückt wie die übrigen Zeilen, schließendes </appSettings> bleibt auf eigener Zeile
                var last = settings.Nodes().LastOrDefault();
                var add = new XElement("add", new XAttribute("key", key), new XAttribute("value", value));
                if (last is XText tail && string.IsNullOrWhiteSpace(tail.Value))
                {
                    last.AddBeforeSelf("\n\t\t", add);
                }
                else
                {
                    settings.Add("\n\t\t", add, "\n\t");
                }
            }
            _override[key] = value;
        }
        WriteAtomic(doc, OverrideFile);
    }

    private static void RemoveWithIndent(XElement e)
    {
        if (e.PreviousNode is XText t && string.IsNullOrWhiteSpace(t.Value)) t.Remove();
        e.Remove();
    }

    private static void WriteAtomic(XDocument doc, string file)
    {
        var tmp = file + ".tmp";
        // Replace: Zeilenenden als CRLF wie im Original, Umbrüche in Werten (ProcessToRunOnBan) bleiben als &#xA; erhalten
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(true), Indent = false, NewLineHandling = NewLineHandling.Replace, NewLineChars = "\r\n" };
        using (var w = XmlWriter.Create(tmp, settings)) doc.Save(w);
        if (File.Exists(file))
        {
            File.Copy(file, file + ".bak", overwrite: true);
        }
        File.Move(tmp, file, overwrite: true);
    }

    /// <summary>Gibt es den Ordner vor dem ersten Platzhalter (C:/Tomcat/logs/**/*.log und C:/Tomcat/logs/app*.log → C:/Tomcat/logs)?</summary>
    public static bool LogFolderExists(string mask)
    {
        if (mask.StartsWith('/')) return false;
        var cut = mask.IndexOfAny(['*', '?', '{']);
        if (cut < 0) return File.Exists(mask) || Directory.Exists(mask) || Directory.Exists(Path.GetDirectoryName(mask));
        var end = mask.LastIndexOfAny(['/', '\\'], cut);
        return end > 0 && Directory.Exists(mask[..(end + 1)]);
    }

    /// <summary>Gilt die Plattform-Angabe (PlatformRegex/Platform) einer Regel für Windows? Leer = überall.</summary>
    public static bool ForWindows(WatchRule r)
    {
        if (string.IsNullOrWhiteSpace(r.Platform)) return true;
        try { return Regex.IsMatch("Windows", r.Platform, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)); }
        catch (ArgumentException) { return true; }
    }
}

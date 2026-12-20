using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GuiForIPBan.Core;

/// <param name="ZipUrl">Portable Fassung (nur die EXE): für Kopien außerhalb des Setups.</param>
/// <param name="Signed">Die Prüfsumme der ZIP ist mit dem Gimbo-Schlüssel signiert; nur dann wird installiert.</param>
/// <param name="News">Hauptpunkte aus den Release-Notizen in der eingestellten Sprache.</param>
/// <param name="SetupUrl">Setup: für die installierte Fassung (bringt die DLLs neben der EXE mit).</param>
public sealed record AppRelease(Version Version, Uri? ZipUrl, string? Sha256 = null, bool Signed = false, string[]? News = null,
    Uri? SetupUrl = null, string? SetupSha256 = null, bool SetupSigned = false)
{
    public string VersionText => Version.ToString(3);

    /// <summary>Gibt es für diese Art Installation ein gültig signiertes Paket?</summary>
    public bool SignedFor(bool installed) => installed ? SetupSigned && SetupUrl is not null : Signed && ZipUrl is not null;
}

/// <summary>Update aus den GitHub-Releases: ZIP laden, Prüfsumme und Version prüfen, EXE tauschen (aus Gimbo Converter, gekürzt).</summary>
public static partial class AppUpdate
{
    public const string Repo = "Hiarni/GUI-for-IPBan";
    public const string ExeName = "GuiForIPBan.exe";
    public static readonly Uri LatestUrl = new($"https://api.github.com/repos/{Repo}/releases/latest");

    /// <summary>Öffentlicher Gimbo-Release-Schlüssel (ECDSA P-256), derselbe für alle Gimbo-Apps; der private bleibt am PC des Entwicklers.</summary>
    public const string ReleasePublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEY17IkfehibhVpfmGC4h0kt1b6QXaCzVynZzdr0Ibz7iSvvnkT+8VSGMuR5zUBccxXTsyIMCxtP+lw90BXVDVWg==";

    [GeneratedRegex(@"v?(?<v>\d+\.\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex VersionRx();

    public static Version? ParseVersion(string? text)
    {
        var m = VersionRx().Match(text ?? "");
        return m.Success && Version.TryParse(m.Groups["v"].Value, out var v) ? Norm(v) : null;
    }

    public static Version Norm(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    public static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GuiForIPBan");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    public static async Task<AppRelease?> CheckAsync(HttpClient http, CancellationToken ct = default)
    {
        using var resp = await http.GetAsync(LatestUrl, ct).ConfigureAwait(false);
        if (resp.StatusCode == HttpStatusCode.NotFound)
            throw new InvalidOperationException(L.T("Auf GitHub ist keine Version abrufbar (Seite nicht öffentlich oder noch kein Release).",
                                                    "No version can be fetched from GitHub (page not public or no release yet)."));
        resp.EnsureSuccessStatusCode();
        return Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
    }

    public static AppRelease? Parse(string json, string publicKey = ReleasePublicKey)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return null;
        if (root.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) return null;
        var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        var notes = root.TryGetProperty("body", out var b) ? b.GetString() : null;
        var version = ParseVersion(tag);
        if (version is null || !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        (Uri Url, string? Sha, bool Signed)? zip = null, setup = null;
        foreach (var a in assets.EnumerateArray())
        {
            var name = a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            var isZip = name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            var isSetup = name.StartsWith(SetupPrefix, StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            if (!isZip && !isSetup || isZip && zip is not null || isSetup && setup is not null) continue;
            var url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) continue;
            var digest = a.TryGetProperty("digest", out var g) ? g.GetString() : null;
            var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..].ToLowerInvariant() : null;
            // die Signatur zählt nur für ein Paket genau dieser Version (ein altes, signiertes Paket gilt nicht als neues)
            bool signed = sha is not null && name.Contains("-" + tag, StringComparison.OrdinalIgnoreCase) && IsSigned(notes, name, sha, publicKey);
            if (isZip) zip = (uri, sha, signed);
            else setup = (uri, sha, signed);
        }
        if (zip is null && setup is null) return null;
        return new AppRelease(version, zip?.Url, zip?.Sha, zip?.Signed ?? false, Changelog.News(notes, L.German),
            setup?.Url, setup?.Sha, setup?.Signed ?? false);
    }

    /// <summary>Name des Setups in den Releases: „GUI-for-IPBan-Setup-vX.Y.Z.exe“ (build.yml).</summary>
    public const string SetupPrefix = "GUI-for-IPBan-Setup-";

    /// <summary>
    /// Installierte Fassung: Inno Setup legt seinen Deinstaller neben die EXE. Nur sie aktualisiert sich über das Setup
    /// (wie Gimbo Wall), eine portable Kopie tauscht ihre EXE.
    /// </summary>
    public static bool IsInstalled(string exePath) =>
        Path.GetDirectoryName(exePath) is { Length: > 0 } dir && File.Exists(Path.Combine(dir, "unins000.exe"));

    /// <summary>Entwicklungsfassung aus bin\Debug oder bin\Release: aktualisiert sich nicht und kommt nie in den Autostart.</summary>
    public static bool IsDevBuild(string exePath) =>
        exePath.Contains(@"\bin\Debug\", StringComparison.OrdinalIgnoreCase) || exePath.Contains(@"\bin\Release\", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Lädt das Setup in den Programmordner (dort dürfen nur Administratoren schreiben), prüft Signatur, Prüfsumme und Version.
    /// Gibt den Pfad zurück; <see cref="RunSetup"/> spielt es dann still ein.
    /// </summary>
    public static async Task<string> PrepareSetupAsync(HttpClient http, AppRelease release, string exePath, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        if (!release.SetupSigned || release.SetupUrl is null)
            throw new InvalidOperationException(L.T("Das Setup dieses Updates hat keine gültige Release-Signatur und wird darum nicht installiert. Es wurde nichts geändert.",
                                                    "The setup of this update has no valid release signature and is therefore not installed. Nothing was changed."));
        var dir = Path.GetDirectoryName(exePath)!;
        var file = Path.Combine(dir, $".update-{Guid.NewGuid().ToString("N")[..6]}.exe");
        try
        {
            await DownloadAsync(http, release.SetupUrl, file, release.SetupSha256, progress, ct).ConfigureAwait(false);
            var v = ExeVersion(file);
            if (v is null || v < Norm(release.Version))
                throw new InvalidOperationException(L.T($"Das Setup hat nicht die erwartete Version {release.VersionText}. Es wurde nichts geändert.",
                                                        $"The setup does not have the expected version {release.VersionText}. Nothing was changed."));
            progress?.Report(1);
            return file;
        }
        catch
        {
            try { DeleteFile(file); } catch { }
            throw;
        }
    }

    /// <summary>
    /// Startet das geprüfte Setup still. Es schließt dieses Programm (Restart Manager), ersetzt die Dateien und startet die neue
    /// Fassung mit „--nach-update“ (siehe [Run] in GuiForIPBan.iss); <paramref name="minimized"/> reicht „--minimized“ weiter.
    /// </summary>
    public static Process? RunSetup(string setup, bool minimized) =>
        Process.Start(new ProcessStartInfo(setup, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-" + (minimized ? " /AppArgs=--minimized" : ""))
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(setup)!,
        });

    /// <summary>Lädt <paramref name="url"/> nach <paramref name="file"/> und prüft die SHA-256 von GitHub; ohne Prüfsumme kein Update.</summary>
    private static async Task DownloadAsync(HttpClient http, Uri url, string file, string? expected, IProgress<double>? progress, CancellationToken ct)
    {
        using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
        {
            resp.EnsureSuccessStatusCode();
            var total = resp.Content.Headers.ContentLength ?? -1;
            await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            await using var dst = File.Create(file);
            var buf = new byte[81920];
            long got = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                got += n;
                if (total > 0) progress?.Report(0.9 * got / total);
            }
        }
        if (expected is not { Length: 64 })
            throw new InvalidOperationException(L.T("GitHub liefert für dieses Update keine Prüfsumme. Es wurde nichts geändert.", "GitHub gives no checksum for this update. Nothing was changed."));
        string actual;
        await using (var fs = File.OpenRead(file)) actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct).ConfigureAwait(false)).ToLowerInvariant();
        if (actual != expected)
            throw new InvalidOperationException(L.T("Das heruntergeladene Update ist beschädigt (Prüfsumme stimmt nicht). Es wurde nichts geändert.",
                                                    "The downloaded update is damaged (checksum mismatch). Nothing was changed."));
    }

    /// <summary>
    /// Die Release-Notizen enden mit einem unsichtbaren Block, je Paket „&lt;Name&gt; &lt;Signatur base64&gt;“,
    /// signiert über „&lt;Name&gt;\n&lt;sha256 klein&gt;“ (Werkzeug GitHub-Tools\release-signing, wie Gimbo Wall).
    /// </summary>
    internal static bool IsSigned(string? notes, string assetName, string sha256, string publicKey)
    {
        if (string.IsNullOrEmpty(notes)) return false;
        var m = Regex.Match(notes, $@"^{Regex.Escape(assetName)} ([A-Za-z0-9+/]+={{0,2}})\s*$", RegexOptions.Multiline);
        if (!m.Success) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return key.VerifyData(System.Text.Encoding.UTF8.GetBytes($"{assetName}\n{sha256.ToLowerInvariant()}"),
                Convert.FromBase64String(m.Groups[1].Value), HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public static Version? ExeVersion(string exe)
    {
        try
        {
            var info = FileVersionInfo.GetVersionInfo(exe);
            return ParseVersion(info.ProductVersion) ?? ParseVersion(info.FileVersion);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Lädt das Update und legt die neue EXE und ihre DLLs als „….new“ neben die laufenden. Nichts wird ersetzt, wenn etwas nicht stimmt.
    /// Gibt die Pfade der neuen Dateien zurück (für <see cref="Swap"/>).
    /// </summary>
    public static async Task<IReadOnlyList<string>> PrepareAsync(HttpClient http, AppRelease release, string exePath, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        // ohne Release-Signatur nichts laden: ein übernommenes GitHub-Konto allein darf kein Update verteilen können
        if (!release.Signed)
            throw new InvalidOperationException(L.T("Dieses Update hat keine gültige Release-Signatur und wird darum nicht installiert. Es wurde nichts geändert.",
                                                    "This update has no valid release signature and is therefore not installed. Nothing was changed."));
        var dir = Path.GetDirectoryName(exePath)!;
        var newExe = exePath + ".new";
        var fresh = new List<string>();
        var download = Path.Combine(dir, $".update-{Guid.NewGuid().ToString("N")[..6]}.zip");
        try
        {
            if (release.ZipUrl is null) throw new InvalidOperationException(L.T("Für dieses Update gibt es keine portable Fassung.", "This update has no portable version."));
            await DownloadAsync(http, release.ZipUrl, download, release.Sha256, progress, ct).ConfigureAwait(false);
            DeleteFile(newExe);
            using (var zip = ZipFile.OpenRead(download))
            {
                var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidOperationException(L.T("Im Update fehlt das Programm.", "The update does not contain the program."));
                fresh.Add(newExe);
                entry.ExtractToFile(newExe);
                // Liegen DLLs in der ZIP (so war es bei 1.1.0), gehören sie zur selben Fassung und werden mit getauscht.
                // Seit 1.1.1 ist die portable Fassung eine einzelne EXE; die installierte aktualisiert sich über das Setup.
                foreach (var dll in zip.Entries.Where(e => e.FullName == e.Name && IsProgramDll(e.Name)))
                {
                    var target = Path.Combine(dir, dll.Name + ".new");
                    DeleteFile(target);
                    fresh.Add(target);
                    dll.ExtractToFile(target);
                }
            }
            var fi = new FileInfo(newExe);
            if (fi.Length < 1_000_000) throw new InvalidOperationException(L.T("Das Update ist unvollständig.", "The update is incomplete."));
            var v = ExeVersion(newExe);
            if (v is null || v < Norm(release.Version))
                throw new InvalidOperationException(L.T($"Das Update hat nicht die erwartete Version {release.VersionText}. Es wurde nichts geändert.",
                                                        $"The update does not have the expected version {release.VersionText}. Nothing was changed."));
            progress?.Report(1);
            return fresh;
        }
        catch
        {
            foreach (var f in fresh)
            {
                try { DeleteFile(f); } catch { }
            }
            throw;
        }
        finally
        {
            try { DeleteFile(download); } catch { }
        }
    }

    /// <summary>Nur einfache DLL-Namen ohne Pfad (Schutz vor „..\“ im ZIP).</summary>
    public static bool IsProgramDll(string name) =>
        name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !name.StartsWith('.');

    /// <summary>
    /// Tauscht die laufenden Dateien gegen die neuen (Windows erlaubt das Umbenennen einer laufenden EXE und geladener DLLs).
    /// Scheitert ein Schritt, kommt alles Getauschte zurück.
    /// </summary>
    public static void Swap(IReadOnlyList<string> fresh)
    {
        var done = new List<string>();
        try
        {
            foreach (var f in fresh)
            {
                var target = f[..^4];
                var old = target + ".old";
                DeleteFile(old);
                if (File.Exists(target)) File.Move(target, old);
                done.Add(target);
                File.Move(f, target);
            }
        }
        catch
        {
            foreach (var target in done)
            {
                try
                {
                    if (File.Exists(target + ".old"))
                    {
                        DeleteFile(target);
                        File.Move(target + ".old", target);
                    }
                }
                catch { }
            }
            throw;
        }
    }

    public static void CleanupOld(string exePath)
    {
        foreach (var f in new[] { exePath + ".old", exePath + ".new" })
        {
            try { DeleteFile(f); } catch { }
        }
        try
        {
            if (Path.GetDirectoryName(exePath) is { Length: > 0 } d && Directory.Exists(d))
                foreach (var f in Directory.GetFiles(d, "*.dll.old").Concat(Directory.GetFiles(d, "*.dll.new")))
                {
                    try { DeleteFile(f); } catch { }
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        try
        {
            if (Path.GetDirectoryName(exePath) is { Length: > 0 } dir && Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, ".update-*"))
                {
                    try { DeleteFile(f); } catch { }
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void DeleteFile(string file)
    {
        if (!File.Exists(file)) return;
        var a = File.GetAttributes(file);
        if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
        File.Delete(file);
    }
}

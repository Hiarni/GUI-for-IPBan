using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GuiForIPBan.Core;

namespace GuiForIPBan.Core.Tests;

public class UpdateTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private static readonly ECDsa Key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private static readonly string Pub = Convert.ToBase64String(Key.ExportSubjectPublicKeyInfo());

    private static string Sign(ECDsa key, string name, string sha) =>
        Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes($"{name}\n{sha}"), HashAlgorithmName.SHA256));

    /// <summary>Antwort wie /releases/latest: ein ZIP mit Prüfsumme von GitHub, Notizen mit Signaturblock.</summary>
    private static string Release(string asset, string digest, string? signatureLine) => JsonSerializer.Serialize(new
    {
        tag_name = "v1.1.0",
        draft = false,
        prerelease = false,
        body = "Neu: Signatur\n\n" + (signatureLine is null ? "" : $"<!-- gimbo-signature\n{signatureLine}\n-->\n"),
        assets = new[] { new { name = asset, browser_download_url = $"https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.0/{asset}", digest = "sha256:" + digest } },
    });

    [Fact]
    public void Signed_release_is_accepted()
    {
        const string zip = "GUI-for-IPBan-v1.1.0.zip";
        var r = AppUpdate.Parse(Release(zip, Sha, $"{zip} {Sign(Key, zip, Sha)}"), Pub);
        Assert.NotNull(r);
        Assert.True(r.Signed);
        Assert.Equal(Sha, r.Sha256);
    }

    [Fact]
    public void Missing_wrong_foreign_or_old_signature_is_refused()
    {
        const string zip = "GUI-for-IPBan-v1.1.0.zip", old = "GUI-for-IPBan-v1.0.0.zip";
        using var foreign = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var other = new string('f', 64);
        // keine Signatur
        Assert.False(AppUpdate.Parse(Release(zip, Sha, null), Pub)!.Signed);
        // Datei auf GitHub ausgetauscht: Prüfsumme passt nicht mehr zur Signatur
        Assert.False(AppUpdate.Parse(Release(zip, other, $"{zip} {Sign(Key, zip, Sha)}"), Pub)!.Signed);
        // mit einem fremden Schlüssel signiert
        Assert.False(AppUpdate.Parse(Release(zip, Sha, $"{zip} {Sign(foreign, zip, Sha)}"), Pub)!.Signed);
        // altes, echt signiertes Paket unter einem neuen Tag
        Assert.False(AppUpdate.Parse(Release(old, Sha, $"{old} {Sign(Key, old, Sha)}"), Pub)!.Signed);
        // kaputter Signaturtext
        Assert.False(AppUpdate.Parse(Release(zip, Sha, $"{zip} ###"), Pub)!.Signed);
    }

    [Fact]
    public async Task Unsigned_update_is_not_downloaded()
    {
        // die Adresse gibt es nicht: würde geladen, käme ein anderer Fehler als der zur Signatur
        var release = new AppRelease(new Version(1, 1, 0), new Uri("https://invalid.invalid/x.zip"), Sha, Signed: false);
        using var http = new HttpClient();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(http, release, Path.Combine(Path.GetTempPath(), "x.exe")));
        Assert.Contains("signatur", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "x.exe.new")));
    }

    /// <summary>Liefert einen Block und bleibt dann stehen, wie eine still abgerissene Verbindung.</summary>
    private sealed class StallingServer : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage { Content = new StreamContent(new StallingStream()) });

        private sealed class StallingStream : MemoryStream
        {
            private bool _sent;

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
            {
                if (_sent) await Task.Delay(Timeout.Infinite, ct);
                _sent = true;
                return 100;
            }
        }
    }

    [Fact]
    public async Task A_stalled_download_ends_with_an_error_and_leaves_nothing()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-stall-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        var limit = AppUpdate.StallLimit;
        try
        {
            AppUpdate.StallLimit = TimeSpan.FromMilliseconds(200);
            using var http = new HttpClient(new StallingServer());
            var release = new AppRelease(new Version(1, 1, 0), new Uri("https://example.invalid/x.zip"), Sha, Signed: true);
            await Assert.ThrowsAsync<IOException>(() => AppUpdate.PrepareAsync(http, release, Path.Combine(dir, AppUpdate.ExeName)).WaitAsync(TimeSpan.FromSeconds(20)));
            Assert.Empty(Directory.GetFiles(dir));
        }
        finally
        {
            AppUpdate.StallLimit = limit;
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Built_in_key_is_a_valid_P256_key()
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(AppUpdate.ReleasePublicKey), out _);
        Assert.Equal(256, key.KeySize);
    }

    [Fact]
    public void Swap_tauscht_die_EXE_und_raeumt_auf()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-swap-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "alt");
            File.WriteAllText(exe + ".new", "neu");
            AppUpdate.Swap([exe + ".new"]);
            Assert.Equal("neu", File.ReadAllText(exe));
            Assert.True(File.Exists(exe + ".old"));
            AppUpdate.CleanupOld(exe);
            Assert.Equal(new[] { exe }, Directory.GetFiles(dir));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Swap_nimmt_bei_Fehler_alles_zurueck()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-swap-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "alt");
            File.WriteAllText(exe + ".new", "neu");
            // die zweite neue Datei fehlt: der Tausch scheitert, die EXE muss wieder die alte sein
            Assert.ThrowsAny<IOException>(() => AppUpdate.Swap([exe + ".new", Path.Combine(dir, "fehlt.txt.new")]));
            Assert.Equal("alt", File.ReadAllText(exe));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    /// <summary>Wie ein echtes Release: Setup und portable ZIP, beide im Signaturblock.</summary>
    private static string ReleaseBoth(string sha2, bool signSetup) => JsonSerializer.Serialize(new
    {
        tag_name = "v1.1.1",
        draft = false,
        prerelease = false,
        body = "* Neu\n\n<!-- gimbo-signature\n" +
               (signSetup ? $"GUI-for-IPBan-Setup-v1.1.1.exe {Sign(Key, "GUI-for-IPBan-Setup-v1.1.1.exe", sha2)}\n" : "") +
               $"GUI-for-IPBan-v1.1.1.zip {Sign(Key, "GUI-for-IPBan-v1.1.1.zip", Sha)}\n-->\n",
        assets = new[]
        {
            new { name = "GUI-for-IPBan-Setup-v1.1.1.exe", browser_download_url = "https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.1/GUI-for-IPBan-Setup-v1.1.1.exe", digest = "sha256:" + sha2 },
            new { name = "GUI-for-IPBan-v1.1.1.zip", browser_download_url = "https://github.com/Hiarni/GUI-for-IPBan/releases/download/v1.1.1/GUI-for-IPBan-v1.1.1.zip", digest = "sha256:" + Sha },
        },
    });

    [Fact]
    public void Setup_und_ZIP_werden_getrennt_erkannt()
    {
        var sha2 = new string('a', 64);
        var r = AppUpdate.Parse(ReleaseBoth(sha2, signSetup: true), Pub)!;
        Assert.Equal("1.1.1", r.VersionText);
        Assert.EndsWith("GUI-for-IPBan-v1.1.1.zip", r.ZipUrl!.ToString());
        Assert.EndsWith("GUI-for-IPBan-Setup-v1.1.1.exe", r.SetupUrl!.ToString());
        Assert.Equal(sha2, r.SetupSha256);
        Assert.True(r.SignedFor(installed: true));
        Assert.True(r.SignedFor(installed: false));
    }

    [Fact]
    public void Unsigniertes_Setup_gilt_nicht_fuer_die_installierte_Fassung()
    {
        var r = AppUpdate.Parse(ReleaseBoth(new string('b', 64), signSetup: false), Pub)!;
        Assert.False(r.SignedFor(installed: true));
        Assert.True(r.SignedFor(installed: false));
    }

    [Fact]
    public async Task Setup_ohne_Signatur_wird_nicht_geladen()
    {
        using var http = new HttpClient();
        var release = new AppRelease(new Version(1, 1, 1), null, SetupUrl: new Uri("https://invalid.invalid/s.exe"), SetupSha256: Sha, SetupSigned: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareSetupAsync(http, release, Path.Combine(Path.GetTempPath(), "x.exe")));
    }

    [Fact]
    public void Installiert_heisst_Deinstaller_daneben()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gfi-inst-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            Assert.False(AppUpdate.IsInstalled(exe));
            File.WriteAllText(Path.Combine(dir, "unins000.exe"), "");
            Assert.True(AppUpdate.IsInstalled(exe));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}

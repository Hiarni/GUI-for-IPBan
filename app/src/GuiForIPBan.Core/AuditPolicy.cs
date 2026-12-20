using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GuiForIPBan.Core;

/// <summary>
/// IPBan erkennt fehlgeschlagene RDP- und Windows-Anmeldungen an Ereignis 4625 im Sicherheitsprotokoll. Das schreibt
/// Windows nur, wenn die Überwachungsrichtlinie „Anmelden: Fehler“ an ist. Ohne sie sperrt IPBan bei RDP nie.
/// </summary>
public static partial class AuditPolicy
{
    // Unterkategorie „Anmelden“ (Logon), sprachunabhängig über die GUID
    private static readonly Guid Logon = new("0CCE9215-69AE-11D9-BED3-505054503030");
    private const uint Failure = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct AuditPolicyInformation
    {
        public Guid AuditSubCategoryGuid;
        public uint AuditingInformation;
        public Guid AuditCategoryGuid;
    }

    // Rückgabe ist BOOLEAN (1 Byte), nicht BOOL
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool AuditQuerySystemPolicy([In] Guid[] subCategoryGuids, uint count, out IntPtr policy);

    [LibraryImport("advapi32.dll")]
    private static partial void AuditFree(IntPtr buffer);

    /// <summary>true/false, oder null, wenn sich das nicht lesen lässt (keine Adminrechte).</summary>
    public static bool? LogonFailureAudited()
    {
        try
        {
            if (!AuditQuerySystemPolicy([Logon], 1, out var ptr) || ptr == IntPtr.Zero) return null;
            try { return (Marshal.PtrToStructure<AuditPolicyInformation>(ptr).AuditingInformation & Failure) != 0; }
            finally { AuditFree(ptr); }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Schaltet „Anmelden: Fehler“ ein (Erfolg bleibt, wie er ist). Fehlertext oder null.</summary>
    public static async Task<string?> EnableLogonFailureAsync()
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "auditpol.exe"), $"/set /subcategory:{{{Logon}}} /failure:enable")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
        };
        using var p = Process.Start(psi)!;
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return p.ExitCode == 0 ? null : output.Trim();
    }
}

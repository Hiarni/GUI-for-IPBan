using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace GuiForIPBan.Core;

/// <summary>Whether a program folder is safe to run with admin or SYSTEM rights: only administrators may change it.</summary>
public static class SecureLocation
{
    private static readonly SecurityIdentifier[] TrustedWriters =
    [
        new(WellKnownSidType.BuiltinAdministratorsSid, null),
        new(WellKnownSidType.LocalSystemSid, null),
        new(WellKnownSidType.CreatorOwnerSid, null),
        new("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"), // TrustedInstaller
    ];

    // Write, append, delete, change permissions, take ownership, plus GENERIC_WRITE and GENERIC_ALL.
    private const int ReplaceRights = 0x2 | 0x4 | 0x40 | 0x10000 | 0x40000 | 0x80000 | 0x40000000 | 0x10000000;

    // On a parent folder: delete child, delete (rename), change permissions, take ownership, GENERIC_ALL.
    // Creating entries there is harmless, as long as nobody can move the existing folder away.
    private const int MoveAwayRights = 0x40 | 0x10000 | 0x40000 | 0x80000 | 0x10000000;

    /// <summary>
    /// A task with highest rights runs whatever file sits at its path. The file and its folder
    /// (which covers the DLLs next to it) must only be changeable by administrators, and no
    /// parent folder up to the drive may let anyone else rename or delete the way to it.
    /// </summary>
    public static bool IsSecure(string exePath)
    {
        try
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(exePath)!);
            if (!IsProtectedFromNonAdmins(new FileInfo(exePath).GetAccessControl()) ||
                !IsProtectedFromNonAdmins(dir.GetAccessControl()))
                return false;
            for (var parent = dir.Parent; parent != null; parent = parent.Parent)
                if (!IsSafeParent(parent.GetAccessControl())) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// False when the owner is not a trusted writer (an owner may always rewrite the
    /// permissions) or an allow entry lets anyone but administrators, SYSTEM, TrustedInstaller or
    /// CREATOR OWNER change, replace or re-permission the entry. Inherit-only entries count
    /// too: on a folder they reach the files inside it.
    /// </summary>
    public static bool IsProtectedFromNonAdmins(FileSystemSecurity security) =>
        IsProtected(security, ReplaceRights, includeInheritOnly: true);

    /// <summary>
    /// A parent folder only has to keep others from moving its child away. Its inherit-only
    /// entries are left out: they reach the folders below, whose own entries are checked.
    /// </summary>
    public static bool IsSafeParent(FileSystemSecurity security) =>
        IsProtected(security, MoveAwayRights, includeInheritOnly: false);

    private static bool IsProtected(FileSystemSecurity security, int rights, bool includeInheritOnly)
    {
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !TrustedWriters.Contains(owner))
            return false;
        foreach (FileSystemAccessRule rule in security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)))
        {
            if (rule.AccessControlType != AccessControlType.Allow) continue;
            if (!includeInheritOnly && rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)) continue;
            if (((int)rule.FileSystemRights & rights) == 0) continue;
            if (!TrustedWriters.Contains(rule.IdentityReference)) return false;
        }
        return true;
    }
}

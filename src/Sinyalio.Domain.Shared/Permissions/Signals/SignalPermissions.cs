using Sinyalio.Constants;

namespace Sinyalio.Permissions.Signals;

public static class SignalPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Signals";

    /// <summary>Follow signals and see one's own part in them.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Confirm a signal from one's own experience.</summary>
    public const string Participate = $"{GroupName}.Participate";
}

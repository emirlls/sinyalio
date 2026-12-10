namespace Sinyalio.Constants;

public static class RoleConstants
{
    /// <summary>Default role assigned to everyone who registers (spec: PublicUser); holds the citizen permissions.</summary>
    public const string CitizenRoleName = "citizen";

    /// <summary>Platform moderators who review reports and signals (spec: Moderator).</summary>
    public const string ModeratorRoleName = "moderator";
}

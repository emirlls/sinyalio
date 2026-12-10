namespace Sinyalio.Enums;

/// <summary>What a member may do in their organization (product spec §4.2).</summary>
public enum OrganizationRole
{
    /// <summary>Manages members and areas; an organization always keeps at least one.</summary>
    Owner = 1,

    /// <summary>Manages members and areas.</summary>
    Admin = 2,

    /// <summary>Reads insights, exports and records actions.</summary>
    Analyst = 3,

    /// <summary>Reads insights only.</summary>
    Viewer = 4
}

using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Organizations;

/// <summary>An organization; its id is its tenant id, which the client sends as <c>__tenant</c>.</summary>
public class OrganizationDto : EntityDto<Guid>
{
    public string Name { get; set; } = default!;

    public OrganizationKind Kind { get; set; }
}

/// <summary>An organization the signed-in person belongs to, with their role in it.</summary>
public class MyOrganizationDto : OrganizationDto
{
    public OrganizationRole Role { get; set; }
}

public class CreateOrganizationDto
{
    public string Name { get; set; } = default!;

    public OrganizationKind Kind { get; set; }

    /// <summary>A registered user with a confirmed e-mail address becomes the first owner.</summary>
    public string OwnerEmail { get; set; } = default!;
}

/// <summary>A member as other members see them: organization staff know each other by name and e-mail.</summary>
public class OrganizationMemberDto : EntityDto<Guid>
{
    public Guid UserId { get; set; }

    public string UserName { get; set; } = default!;

    public string? FullName { get; set; }

    public string Email { get; set; } = default!;

    public OrganizationRole Role { get; set; }
}

public class AddOrganizationMemberDto
{
    public string Email { get; set; } = default!;

    public OrganizationRole Role { get; set; }
}

public class ChangeOrganizationMemberRoleDto
{
    public OrganizationRole Role { get; set; }
}

public class OrganizationAreaDto : EntityDto<Guid>
{
    public Guid AreaId { get; set; }

    public string DisplayPath { get; set; } = default!;
}

public class AddOrganizationAreaDto
{
    public Guid AreaId { get; set; }
}

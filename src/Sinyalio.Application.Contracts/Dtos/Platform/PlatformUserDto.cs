using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Platform;

/// <summary>A user account as administrators see it.</summary>
public class PlatformUserDto : EntityDto<Guid>
{
    public string UserName { get; set; } = default!;

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string Email { get; set; } = default!;

    public bool EmailConfirmed { get; set; }

    public bool IsActive { get; set; }

    public List<string> Roles { get; set; } = [];

    /// <summary>Every report the user has, drafts included.</summary>
    public int ReportCount { get; set; }

    public DateTime CreationTime { get; set; }
}

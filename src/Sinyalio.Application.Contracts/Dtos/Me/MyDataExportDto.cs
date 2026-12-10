using System;
using System.Collections.Generic;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Me;

/// <summary>A copy of what the platform holds about the requester, and nothing about anyone else (product spec §13.2).</summary>
public class MyDataExportDto
{
    public DateTime ExportedAt { get; set; }

    public MyProfileExport Profile { get; set; } = new();

    public List<MyReportExport> Reports { get; set; } = [];

    public List<MyConfirmationExport> Confirmations { get; set; } = [];

    public List<MyFollowExport> FollowedSignals { get; set; } = [];

    public bool EmailNotifications { get; set; }
}

public class MyProfileExport
{
    public string UserName { get; set; } = default!;

    public string Email { get; set; } = default!;

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string? PhoneNumber { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class MyReportExport
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public string Description { get; set; } = default!;

    public string Category { get; set; } = default!;

    public DateTime ObservedAt { get; set; }

    public ReportVisibility Visibility { get; set; }

    public ReportStatus Status { get; set; }

    public ModerationStatus ModerationStatus { get; set; }

    /// <summary>The exact place the person picked; only they ever see it.</summary>
    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public int PhotoCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }
}

public class MyConfirmationExport
{
    public Guid SignalId { get; set; }

    public ConfirmationType Type { get; set; }

    public string? Comment { get; set; }

    public DateTime ObservedAt { get; set; }
}

public class MyFollowExport
{
    public Guid SignalId { get; set; }

    public DateTime FollowedAt { get; set; }
}

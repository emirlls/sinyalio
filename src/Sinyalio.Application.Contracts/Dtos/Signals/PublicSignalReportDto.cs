using System;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Signals;

/// <summary>A public report as anyone may read it under its signal: no owner, no place, no photos.</summary>
public class PublicSignalReportDto : EntityDto<Guid>
{
    public string Title { get; set; } = default!;

    public string Description { get; set; } = default!;

    public DateTime ObservedAt { get; set; }

    public string AreaPath { get; set; } = default!;

    /// <summary>The signed-in person wrote it; nobody else learns whose it is.</summary>
    public bool IsMine { get; set; }

    /// <summary>The signed-in person flagged it and no moderator has decided on it since.</summary>
    public bool FlaggedByMe { get; set; }
}

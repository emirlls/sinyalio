using System;
using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Reports;

/// <summary>
/// One person's observation of a problem at a place and time (spec §3.1): written as a draft, then submitted to
/// moderation, after which its content is fixed. The exact location stays private; others only ever see
/// <see cref="PublicLocation"/>.
/// </summary>
public class Report : FullAuditedAggregateRoot<Guid>
{
    private readonly List<ReportAttachment> _attachments = [];

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    public Guid CategoryId { get; private set; }

    public Guid? SubCategoryId { get; private set; }

    public DateTime ObservedAt { get; private set; }

    public ReportVisibility Visibility { get; private set; }

    public Point Location { get; private set; } = default!;

    public Point PublicLocation { get; private set; } = default!;

    public Guid AreaId { get; private set; }

    public ReportStatus Status { get; private set; }

    public ModerationStatus ModerationStatus { get; private set; }

    public DateTime? SubmittedAt { get; private set; }

    public DateTime? WithdrawnAt { get; private set; }

    public IReadOnlyCollection<ReportAttachment> Attachments => _attachments;

    protected Report()
    {
    }

    public Report(Guid id, Guid ownerId, ReportContent content, ReportPlacement placement)
        : base(id)
    {
        OwnerId = ownerId;
        Status = ReportStatus.Draft;
        ModerationStatus = ModerationStatus.NotSubmitted;
        Apply(content, placement);
    }

    public void UpdateDraft(ReportContent content, ReportPlacement placement)
    {
        EnsureDraft();
        Apply(content, placement);
    }

    public void Submit(DateTime now)
    {
        EnsureDraft();
        Status = ReportStatus.Submitted;
        ModerationStatus = ModerationStatus.Pending;
        SubmittedAt = now;
    }

    public void Withdraw(DateTime now)
    {
        if (Status != ReportStatus.Submitted)
        {
            throw new BusinessException(ExceptionCodes.Report.NotWithdrawable);
        }

        Status = ReportStatus.Withdrawn;
        WithdrawnAt = now;
    }

    public void AddAttachment(ReportAttachment attachment, int maxAttachments)
    {
        EnsureDraft();
        if (_attachments.Any(a => a.Sha256 == attachment.Sha256))
        {
            throw new BusinessException(ExceptionCodes.Report.DuplicateAttachment);
        }

        if (_attachments.Count >= maxAttachments)
        {
            throw new BusinessException(ExceptionCodes.Report.TooManyAttachments)
                .WithData("max", maxAttachments);
        }

        _attachments.Add(attachment);
    }

    /// <returns>The removed attachment, or null when the report has none with this id.</returns>
    public ReportAttachment? RemoveAttachment(Guid attachmentId)
    {
        EnsureDraft();
        var attachment = _attachments.FirstOrDefault(a => a.Id == attachmentId);
        if (attachment is not null)
        {
            _attachments.Remove(attachment);
        }

        return attachment;
    }

    private void Apply(ReportContent content, ReportPlacement placement)
    {
        Title = Check.Length(content.Title?.Trim(), nameof(content.Title), ReportConstants.TitleMaxLength, ReportConstants.TitleMinLength)!;
        Description = Check.Length(content.Description?.Trim(), nameof(content.Description), ReportConstants.DescriptionMaxLength, ReportConstants.DescriptionMinLength)!;
        CategoryId = content.CategoryId;
        SubCategoryId = content.SubCategoryId;
        ObservedAt = content.ObservedAt;
        Visibility = content.Visibility;
        Location = Check.NotNull(placement.Location, nameof(placement.Location));
        PublicLocation = Check.NotNull(placement.PublicLocation, nameof(placement.PublicLocation));
        AreaId = placement.AreaId;
    }

    private void EnsureDraft()
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException(ExceptionCodes.Report.NotEditable);
        }
    }
}

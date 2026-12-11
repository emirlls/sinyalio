using System;
using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Sinyalio.Events.Reports;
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

    /// <summary>Why the last moderator decision went against the report; shown to its owner.</summary>
    public ModerationReason? ModerationReason { get; private set; }

    /// <summary>The moderator's note to the owner with the last decision.</summary>
    public string? ModerationNote { get; private set; }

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
        ModerationReason = null;
        ModerationNote = null;
        SubmittedAt = now;
        AddLocalEvent(new ReportSubmittedEvent(Id));
    }

    public void Withdraw(DateTime now)
    {
        if (Status != ReportStatus.Submitted)
        {
            throw new BusinessException(ExceptionCodes.Report.NotWithdrawable);
        }

        Status = ReportStatus.Withdrawn;
        WithdrawnAt = now;
        AddLocalEvent(new ReportWithdrawnEvent(Id));
    }

    /// <summary>Published: from now on it may count towards public signals.</summary>
    /// <summary>
    /// Forgets what the owner wrote when they delete their account (product spec §13.2): the text goes, the exact place
    /// becomes the public one and the photos are taken off. The record stays for the moderation and signal history.
    /// </summary>
    /// <returns>The photos taken off, whose files the caller deletes.</returns>
    public IReadOnlyList<ReportAttachment> Erase(string erasedTitle, DateTime now)
    {
        var removed = _attachments.ToList();
        _attachments.Clear();
        Title = erasedTitle;
        Description = string.Empty;
        Location = PublicLocation;
        if (Status == ReportStatus.Submitted)
        {
            Status = ReportStatus.Withdrawn;
            WithdrawnAt = now;
            AddLocalEvent(new ReportWithdrawnEvent(Id));
        }

        return removed;
    }

    /// <summary>
    /// Publishes the report: a waiting one, a rejected one (a decision changed), or one handed back for changes.
    /// </summary>
    public void Approve()
    {
        EnsureDecidable();
        if (ModerationStatus == ModerationStatus.Approved)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotDecidable);
        }

        Status = ReportStatus.Submitted;
        ModerationStatus = ModerationStatus.Approved;
        ModerationReason = null;
        ModerationNote = null;
    }

    /// <summary>Rejects the report, or takes a published one off the public signals again (e.g. personal data noticed later).</summary>
    public void Reject(ModerationReason reason, string? note)
    {
        EnsureDecidable();
        if (ModerationStatus == ModerationStatus.Rejected)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotDecidable);
        }

        Status = ReportStatus.Submitted;
        ModerationStatus = ModerationStatus.Rejected;
        ModerationReason = reason;
        ModerationNote = ModerationNotes.Normalize(note);
    }

    /// <summary>Hands the report back to its owner as an editable draft; submitting it again opens a new review.</summary>
    public void RequestChanges(ModerationReason reason, string note)
    {
        EnsurePending();
        Status = ReportStatus.Draft;
        ModerationStatus = ModerationStatus.ChangesRequested;
        ModerationReason = reason;
        ModerationNote = ModerationNotes.Normalize(Check.NotNullOrWhiteSpace(note, nameof(note)));
    }

    /// <summary>A moderator corrects the category; the public place follows the new category's sensitivity.</summary>
    public void Reclassify(Guid categoryId, Guid? subCategoryId, Point publicLocation)
    {
        EnsureDecidable();
        CategoryId = categoryId;
        SubCategoryId = subCategoryId;
        PublicLocation = Check.NotNull(publicLocation, nameof(publicLocation));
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

    /// <summary>Takes every photo off a draft being deleted, or off a rejected report past its photo retention.</summary>
    /// <returns>The photos taken off, whose files the caller deletes.</returns>
    public IReadOnlyList<ReportAttachment> TakeOffPhotos()
    {
        if (Status != ReportStatus.Draft && ModerationStatus != ModerationStatus.Rejected)
        {
            throw new BusinessException(ExceptionCodes.Report.NotEditable);
        }

        var removed = _attachments.ToList();
        _attachments.Clear();
        return removed;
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

    /// <summary>A decision can be made or changed on any report that reached moderation and was not withdrawn.</summary>
    private void EnsureDecidable()
    {
        var decidable = Status == ReportStatus.Submitted && ModerationStatus is ModerationStatus.Pending or ModerationStatus.Approved
                            or ModerationStatus.Rejected
                        || Status == ReportStatus.Draft && ModerationStatus == ModerationStatus.ChangesRequested;
        if (!decidable)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotDecidable);
        }
    }

    private void EnsurePending()
    {
        if (Status != ReportStatus.Submitted || ModerationStatus != ModerationStatus.Pending)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotPending);
        }
    }

    private void EnsureDraft()
    {
        if (Status != ReportStatus.Draft)
        {
            throw new BusinessException(ExceptionCodes.Report.NotEditable);
        }
    }
}

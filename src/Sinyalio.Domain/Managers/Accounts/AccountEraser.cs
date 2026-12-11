using Sinyalio.Managers.Organizations;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Profiles;
using Sinyalio.Localization;
using Sinyalio.Managers.Reports;
using Sinyalio.Managers.Signals;
using Sinyalio.Repositories.Reports;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Accounts;

/// <summary>
/// Removes what a person left on the platform when they delete their account (product spec §13.2): their reports are
/// taken out of their signals and redacted, their confirmations, follows and notifications deleted, their
/// organization memberships ended. The identity
/// account itself is removed by the caller.
/// </summary>
public class AccountEraser : DomainService
{
    private readonly IReportRepository _reportRepository;
    private readonly SignalLinkManager _signalLinkManager;
    private readonly SignalParticipationManager _participationManager;
    private readonly ReportAttachmentManager _attachmentManager;
    private readonly IRepository<Notification, Guid> _notificationRepository;
    private readonly IRepository<NotificationPreference, Guid> _preferenceRepository;
    private readonly IStringLocalizer<SinyalioResource> _localizer;
    private readonly OrganizationMembershipManager _membershipManager;
    private readonly IRepository<UserProfile, Guid> _profileRepository;
    private readonly IRepository<ReportFlag, Guid> _flagRepository;
    private readonly IRepository<ModerationStanding, Guid> _standingRepository;

    public AccountEraser(
        IReportRepository reportRepository,
        SignalLinkManager signalLinkManager,
        SignalParticipationManager participationManager,
        ReportAttachmentManager attachmentManager,
        IRepository<Notification, Guid> notificationRepository,
        IRepository<NotificationPreference, Guid> preferenceRepository,
        IStringLocalizer<SinyalioResource> localizer,
        OrganizationMembershipManager membershipManager,
        IRepository<UserProfile, Guid> profileRepository,
        IRepository<ReportFlag, Guid> flagRepository,
        IRepository<ModerationStanding, Guid> standingRepository)
    {
        _profileRepository = profileRepository;
        _flagRepository = flagRepository;
        _standingRepository = standingRepository;
        _membershipManager = membershipManager;
        _reportRepository = reportRepository;
        _signalLinkManager = signalLinkManager;
        _participationManager = participationManager;
        _attachmentManager = attachmentManager;
        _notificationRepository = notificationRepository;
        _preferenceRepository = preferenceRepository;
        _localizer = localizer;
    }

    public async Task EraseAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // First: it may refuse (the last owner of an organization), and then nothing else may have changed.
        await _membershipManager.LeaveAllAsync(userId, cancellationToken);
        var reports = await _reportRepository.GetListAsync(r => r.OwnerId == userId, includeDetails: true, cancellationToken);
        foreach (var report in reports)
        {
            await _signalLinkManager.UnlinkAsync(report.Id, null, cancellationToken);
            var photos = report.Erase(_localizer["Report:ErasedTitle"], Clock.Now);
            // Saved before the soft delete: ABP marks a soft-deleted row unchanged apart from its deletion fields.
            await _reportRepository.UpdateAsync(report, autoSave: true, cancellationToken);
            await _reportRepository.DeleteAsync(report, autoSave: true, cancellationToken);
            await _attachmentManager.DeleteFilesAsync(photos, cancellationToken);
        }

        await _participationManager.ForgetAsync(userId, cancellationToken);
        await _notificationRepository.DeleteAsync(n => n.UserId == userId, autoSave: true, cancellationToken);
        await _preferenceRepository.DeleteAsync(p => p.Id == userId, autoSave: true, cancellationToken);
        await _profileRepository.DeleteAsync(p => p.Id == userId, autoSave: true, cancellationToken);
        await _flagRepository.DeleteAsync(f => f.UserId == userId, autoSave: true, cancellationToken);
        await _standingRepository.DeleteAsync(s => s.Id == userId, autoSave: true, cancellationToken);
    }
}

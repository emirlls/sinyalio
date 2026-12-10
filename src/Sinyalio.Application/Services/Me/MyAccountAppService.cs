using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Me;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Signals;
using Sinyalio.Managers.Accounts;
using Sinyalio.Permissions.Privacy;
using Sinyalio.Repositories.Categories;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace Sinyalio.Services.Me;

[Authorize(PrivacyPermissions.Default)]
public class MyAccountAppService : SinyalioAppService, IMyAccountAppService
{
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IReportRepository _reportRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IRepository<SignalConfirmation, Guid> _confirmationRepository;
    private readonly IRepository<SignalFollow, Guid> _followRepository;
    private readonly IRepository<NotificationPreference, Guid> _preferenceRepository;
    private readonly AccountEraser _accountEraser;

    public MyAccountAppService(
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        IReportRepository reportRepository,
        ICategoryRepository categoryRepository,
        IRepository<SignalConfirmation, Guid> confirmationRepository,
        IRepository<SignalFollow, Guid> followRepository,
        IRepository<NotificationPreference, Guid> preferenceRepository,
        AccountEraser accountEraser)
    {
        _userManager = userManager;
        _userRepository = userRepository;
        _reportRepository = reportRepository;
        _categoryRepository = categoryRepository;
        _confirmationRepository = confirmationRepository;
        _followRepository = followRepository;
        _preferenceRepository = preferenceRepository;
        _accountEraser = accountEraser;
    }

    public virtual async Task<MyDataExportDto> GetDataExportAsync(CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var user = await _userManager.GetByIdAsync(userId);
        var reports = await _reportRepository.GetListAsync(r => r.OwnerId == userId, includeDetails: true, cancellationToken);
        var slugs = (await _categoryRepository.GetListAsync(cancellationToken: cancellationToken)).ToDictionary(c => c.Id, c => c.Slug);
        var preference = await _preferenceRepository.FindAsync(userId, cancellationToken: cancellationToken);

        return new MyDataExportDto
        {
            ExportedAt = Clock.Now,
            Profile = new MyProfileExport
            {
                UserName = user.UserName,
                Email = user.Email,
                Name = user.Name,
                Surname = user.Surname,
                PhoneNumber = user.PhoneNumber,
                CreatedAt = user.CreationTime
            },
            Reports = reports.OrderBy(r => r.CreationTime).Select(r => new MyReportExport
            {
                Id = r.Id,
                Title = r.Title,
                Description = r.Description,
                Category = slugs.GetValueOrDefault(r.CategoryId, ""),
                ObservedAt = r.ObservedAt,
                Visibility = r.Visibility,
                Status = r.Status,
                ModerationStatus = r.ModerationStatus,
                Latitude = r.Location.Y,
                Longitude = r.Location.X,
                PhotoCount = r.Attachments.Count,
                CreatedAt = r.CreationTime,
                SubmittedAt = r.SubmittedAt
            }).ToList(),
            Confirmations = (await _confirmationRepository.GetListAsync(c => c.UserId == userId, cancellationToken: cancellationToken))
                .Select(c => new MyConfirmationExport { SignalId = c.SignalId, Type = c.Type, Comment = c.Comment, ObservedAt = c.ObservedAt })
                .ToList(),
            FollowedSignals = (await _followRepository.GetListAsync(f => f.UserId == userId, cancellationToken: cancellationToken))
                .Select(f => new MyFollowExport { SignalId = f.SignalId, FollowedAt = f.CreationTime })
                .ToList(),
            EmailNotifications = preference?.EmailEnabled ?? true
        };
    }

    [Authorize(PrivacyPermissions.Delete)]
    public virtual async Task DeleteAsync(DeleteMyAccountDto input, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetByIdAsync(CurrentUser.GetId());
        if (!await _userManager.CheckPasswordAsync(user, input.Password))
        {
            throw new BusinessException(ExceptionCodes.Account.WrongPassword);
        }

        // Staff accounts are managed by an administrator, so the last administrator cannot lock everyone out.
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Any(role => role != RoleConstants.CitizenRoleName))
        {
            throw new BusinessException(ExceptionCodes.Account.StaffCannotDeleteThemselves);
        }

        await _accountEraser.EraseAsync(user.Id, cancellationToken);
        await _userRepository.HardDeleteAsync(user, autoSave: true, cancellationToken);
    }
}

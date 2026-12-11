using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Platform;
using Sinyalio.Entities.Reports;
using Sinyalio.Permissions.Platform;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Sinyalio.Services.Reports;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Services.Platform;

[Authorize(PlatformPermissions.Users)]
public class PlatformUserAppService : SinyalioAppService, IPlatformUserAppService
{
    private const string Sorting = nameof(IdentityUser.CreationTime) + " DESC";

    private readonly IIdentityUserRepository _userRepository;
    private readonly IReportRepository _reportRepository;
    private readonly ISignalRepository _signalRepository;
    private readonly IAreaRepository _areaRepository;

    public PlatformUserAppService(IIdentityUserRepository userRepository, IReportRepository reportRepository,
        ISignalRepository signalRepository, IAreaRepository areaRepository)
    {
        _userRepository = userRepository;
        _reportRepository = reportRepository;
        _signalRepository = signalRepository;
        _areaRepository = areaRepository;
    }

    public virtual async Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input,
        CancellationToken cancellationToken = default)
    {
        var filter = string.IsNullOrWhiteSpace(input.Filter) ? null : input.Filter.Trim();
        var total = await _userRepository.GetCountAsync(filter, cancellationToken: cancellationToken);
        var users = await _userRepository.GetListAsync(Sorting, input.MaxResultCount, input.SkipCount, filter,
            cancellationToken: cancellationToken);
        return new PagedResultDto<PlatformUserDto>(total, await ToDtosAsync(users, cancellationToken));
    }

    public virtual async Task<PlatformUserDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return (await ToDtosAsync([await GetUserAsync(id, cancellationToken)], cancellationToken))[0];
    }

    public virtual async Task<PagedResultDto<PlatformUserReportDto>> GetReportsAsync(Guid id, PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        await GetUserAsync(id, cancellationToken);
        var total = await _reportRepository.CountOwnedAsync(id, null, cancellationToken);
        var reports = await _reportRepository.GetOwnedListAsync(id, null, input.SkipCount, input.MaxResultCount, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(reports.Select(r => r.AreaId), cancellationToken);
        var items = new List<PlatformUserReportDto>(reports.Count);
        foreach (var report in reports)
        {
            var dto = ReportDtoMapper.Fill(new PlatformUserReportDto(), report, paths.GetValueOrDefault(report.AreaId, ""));
            dto.SignalId = (await _signalRepository.FindActiveLinkAsync(report.Id, cancellationToken))?.SignalId;
            items.Add(dto);
        }

        return new PagedResultDto<PlatformUserReportDto>(total, items);
    }

    private async Task<IdentityUser> GetUserAsync(Guid id, CancellationToken cancellationToken) =>
        await _userRepository.FindAsync(id, includeDetails: false, cancellationToken)
        ?? throw new EntityNotFoundException(typeof(IdentityUser), id);

    private async Task<List<PlatformUserDto>> ToDtosAsync(IReadOnlyCollection<IdentityUser> users, CancellationToken cancellationToken)
    {
        var reportCounts = await _reportRepository.CountByOwnersAsync(users.Select(u => u.Id), cancellationToken);
        var items = new List<PlatformUserDto>(users.Count);
        foreach (var user in users)
        {
            items.Add(new PlatformUserDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Surname = user.Surname,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                IsActive = user.IsActive,
                Roles = (await _userRepository.GetRoleNamesAsync(user.Id, cancellationToken)).OrderBy(r => r).ToList(),
                ReportCount = reportCounts.GetValueOrDefault(user.Id),
                CreationTime = user.CreationTime
            });
        }

        return items;
    }
}

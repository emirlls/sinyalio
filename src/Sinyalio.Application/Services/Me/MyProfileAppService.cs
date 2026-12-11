using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Me;
using Sinyalio.Entities.Profiles;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Me;

[Authorize]
public class MyProfileAppService : SinyalioAppService, IMyProfileAppService
{
    private readonly IRepository<UserProfile, Guid> _profileRepository;
    private readonly IAreaRepository _areaRepository;

    public MyProfileAppService(IRepository<UserProfile, Guid> profileRepository, IAreaRepository areaRepository)
    {
        _profileRepository = profileRepository;
        _areaRepository = areaRepository;
    }

    public virtual async Task<MyProfileDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var profile = await _profileRepository.FindAsync(CurrentUser.GetId(), cancellationToken: cancellationToken);
        return await ToDtoAsync(profile?.CityId, cancellationToken);
    }

    public virtual async Task<MyProfileDto> UpdateAsync(UpdateMyProfileDto input, CancellationToken cancellationToken = default)
    {
        if (input.CityId is { } cityId)
        {
            var area = await _areaRepository.FindAsync(cityId, cancellationToken: cancellationToken);
            if (area is not { Type: AreaType.City })
            {
                throw new BusinessException(ExceptionCodes.Profile.NotACity);
            }
        }

        var userId = CurrentUser.GetId();
        var profile = await _profileRepository.FindAsync(userId, cancellationToken: cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile(userId);
            profile.SetCity(input.CityId);
            await _profileRepository.InsertAsync(profile, cancellationToken: cancellationToken);
        }
        else
        {
            profile.SetCity(input.CityId);
            await _profileRepository.UpdateAsync(profile, cancellationToken: cancellationToken);
        }

        return await ToDtoAsync(profile.CityId, cancellationToken);
    }

    private async Task<MyProfileDto> ToDtoAsync(Guid? cityId, CancellationToken cancellationToken)
    {
        var city = cityId is null ? null : await _areaRepository.FindAsync(cityId.Value, cancellationToken: cancellationToken);
        return new MyProfileDto { CityId = city?.Id, CityName = city?.Name };
    }
}

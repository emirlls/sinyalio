using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Me;
using Sinyalio.Services.Me;
using Volo.Abp;

namespace Sinyalio.Controllers.Me;

[Authorize]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/me/profile")]
public class MyProfileController : SinyalioController, IMyProfileAppService
{
    private readonly IMyProfileAppService _profileAppService;

    public MyProfileController(IMyProfileAppService profileAppService)
    {
        _profileAppService = profileAppService;
    }

    [HttpGet]
    public Task<MyProfileDto> GetAsync(CancellationToken cancellationToken = default)
        => _profileAppService.GetAsync(cancellationToken);

    [HttpPut]
    public Task<MyProfileDto> UpdateAsync(UpdateMyProfileDto input, CancellationToken cancellationToken = default)
        => _profileAppService.UpdateAsync(input, cancellationToken);
}

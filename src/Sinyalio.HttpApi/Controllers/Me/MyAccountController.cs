using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Me;
using Sinyalio.Permissions.Privacy;
using Sinyalio.Services.Me;
using Volo.Abp;

namespace Sinyalio.Controllers.Me;

[Authorize(PrivacyPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/me")]
public class MyAccountController : SinyalioController, IMyAccountAppService
{
    private readonly IMyAccountAppService _accountAppService;

    public MyAccountController(IMyAccountAppService accountAppService)
    {
        _accountAppService = accountAppService;
    }

    [HttpGet("data-export")]
    public Task<MyDataExportDto> GetDataExportAsync(CancellationToken cancellationToken = default)
        => _accountAppService.GetDataExportAsync(cancellationToken);

    [HttpPost("delete-account")]
    [Authorize(PrivacyPermissions.Delete)]
    public Task DeleteAsync(DeleteMyAccountDto input, CancellationToken cancellationToken = default)
        => _accountAppService.DeleteAsync(input, cancellationToken);
}

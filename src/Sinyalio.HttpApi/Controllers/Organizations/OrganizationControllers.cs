using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Dtos.Signals;
using Sinyalio.Permissions.Organizations;
using Sinyalio.Services.Organizations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Organizations;

[Authorize(OrganizationPermissions.Provision)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/platform/organizations")]
public class PlatformOrganizationController : SinyalioController, IPlatformOrganizationAppService
{
    private readonly IPlatformOrganizationAppService _service;

    public PlatformOrganizationController(IPlatformOrganizationAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<ListResultDto<OrganizationDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _service.GetListAsync(cancellationToken);

    [HttpPost]
    public Task<OrganizationDto> CreateAsync(CreateOrganizationDto input, CancellationToken cancellationToken = default)
        => _service.CreateAsync(input, cancellationToken);
}

[Authorize(OrganizationPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/my-organizations")]
public class MyOrganizationController : SinyalioController, IMyOrganizationAppService
{
    private readonly IMyOrganizationAppService _service;

    public MyOrganizationController(IMyOrganizationAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<ListResultDto<MyOrganizationDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _service.GetListAsync(cancellationToken);
}

[Authorize(OrganizationMemberPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/organization/members")]
public class OrganizationMemberController : SinyalioController, IOrganizationMemberAppService
{
    private readonly IOrganizationMemberAppService _service;

    public OrganizationMemberController(IOrganizationMemberAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<ListResultDto<OrganizationMemberDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _service.GetListAsync(cancellationToken);

    [HttpPost]
    [Authorize(OrganizationMemberPermissions.Manage)]
    public Task<OrganizationMemberDto> AddAsync(AddOrganizationMemberDto input, CancellationToken cancellationToken = default)
        => _service.AddAsync(input, cancellationToken);

    [HttpPut("{id:guid}/role")]
    [Authorize(OrganizationMemberPermissions.Manage)]
    public Task<OrganizationMemberDto> ChangeRoleAsync(Guid id, ChangeOrganizationMemberRoleDto input, CancellationToken cancellationToken = default)
        => _service.ChangeRoleAsync(id, input, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(OrganizationMemberPermissions.Manage)]
    public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        => _service.RemoveAsync(id, cancellationToken);
}

[Authorize(OrganizationAreaPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/organization/areas")]
public class OrganizationAreaController : SinyalioController, IOrganizationAreaAppService
{
    private readonly IOrganizationAreaAppService _service;

    public OrganizationAreaController(IOrganizationAreaAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<ListResultDto<OrganizationAreaDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _service.GetListAsync(cancellationToken);

    [HttpPost]
    [Authorize(OrganizationAreaPermissions.Manage)]
    public Task<OrganizationAreaDto> AddAsync(AddOrganizationAreaDto input, CancellationToken cancellationToken = default)
        => _service.AddAsync(input, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(OrganizationAreaPermissions.Manage)]
    public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        => _service.RemoveAsync(id, cancellationToken);
}

[Authorize(OrganizationInsightPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/organization/insights")]
public class OrganizationInsightController : SinyalioController, IOrganizationInsightAppService
{
    private readonly IOrganizationInsightAppService _service;

    public OrganizationInsightController(IOrganizationInsightAppService service)
    {
        _service = service;
    }

    [HttpGet("signals")]
    public Task<PagedResultDto<SignalSummaryDto>> GetSignalsAsync([FromQuery] OrganizationSignalListInput input, CancellationToken cancellationToken = default)
        => _service.GetSignalsAsync(input, cancellationToken);

    [HttpGet("summary")]
    public Task<OrganizationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
        => _service.GetSummaryAsync(cancellationToken);

    [HttpGet("trend")]
    public Task<OrganizationTrendDto> GetTrendAsync(CancellationToken cancellationToken = default)
        => _service.GetTrendAsync(cancellationToken);

    [HttpPost("export")]
    [Authorize(OrganizationInsightPermissions.Export)]
    public Task<OrganizationExportFileDto> ExportAsync(OrganizationSignalFilterDto input, CancellationToken cancellationToken = default)
        => _service.ExportAsync(input, cancellationToken);
}

[Authorize(InstitutionActionPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/organization/signals/{signalId:guid}/actions")]
public class InstitutionActionController : SinyalioController, IInstitutionActionAppService
{
    private readonly IInstitutionActionAppService _service;

    public InstitutionActionController(IInstitutionActionAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<ListResultDto<InstitutionActionDto>> GetListAsync(Guid signalId, CancellationToken cancellationToken = default)
        => _service.GetListAsync(signalId, cancellationToken);

    [HttpPost]
    [Authorize(InstitutionActionPermissions.Manage)]
    public Task<InstitutionActionDto> RecordAsync(Guid signalId, RecordInstitutionActionDto input, CancellationToken cancellationToken = default)
        => _service.RecordAsync(signalId, input, cancellationToken);
}

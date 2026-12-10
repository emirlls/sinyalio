using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Organizations;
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

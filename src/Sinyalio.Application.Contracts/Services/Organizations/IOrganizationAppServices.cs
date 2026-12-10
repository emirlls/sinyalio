using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Organizations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Organizations;

/// <summary>Platform administration: creating organizations and their first owner.</summary>
public interface IPlatformOrganizationAppService : IApplicationService
{
    Task<ListResultDto<OrganizationDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<OrganizationDto> CreateAsync(CreateOrganizationDto input, CancellationToken cancellationToken = default);
}

/// <summary>The organizations the signed-in person belongs to, to pick one to work in.</summary>
public interface IMyOrganizationAppService : IApplicationService
{
    Task<ListResultDto<MyOrganizationDto>> GetListAsync(CancellationToken cancellationToken = default);
}

/// <summary>Members of the current organization.</summary>
public interface IOrganizationMemberAppService : IApplicationService
{
    Task<ListResultDto<OrganizationMemberDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<OrganizationMemberDto> AddAsync(AddOrganizationMemberDto input, CancellationToken cancellationToken = default);

    Task<OrganizationMemberDto> ChangeRoleAsync(Guid id, ChangeOrganizationMemberRoleDto input, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>The areas the current organization may analyse.</summary>
public interface IOrganizationAreaAppService : IApplicationService
{
    Task<ListResultDto<OrganizationAreaDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<OrganizationAreaDto> AddAsync(AddOrganizationAreaDto input, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}

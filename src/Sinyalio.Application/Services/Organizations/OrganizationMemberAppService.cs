using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Organizations;
using Sinyalio.Managers.Organizations;
using Sinyalio.Organizations;
using Sinyalio.Permissions.Organizations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Services.Organizations;

[Authorize(OrganizationMemberPermissions.Default)]
public class OrganizationMemberAppService : SinyalioAppService, IOrganizationMemberAppService
{
    private readonly IRepository<OrganizationMembership, Guid> _membershipRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly OrganizationAccessManager _accessManager;
    private readonly OrganizationMembershipManager _membershipManager;
    private readonly OrganizationPermissionSync _permissionSync;

    public OrganizationMemberAppService(
        IRepository<OrganizationMembership, Guid> membershipRepository,
        IIdentityUserRepository userRepository,
        OrganizationAccessManager accessManager,
        OrganizationMembershipManager membershipManager,
        OrganizationPermissionSync permissionSync)
    {
        _membershipRepository = membershipRepository;
        _userRepository = userRepository;
        _accessManager = accessManager;
        _membershipManager = membershipManager;
        _permissionSync = permissionSync;
    }

    public virtual async Task<ListResultDto<OrganizationMemberDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var memberships = await _membershipRepository.GetListAsync(m => m.IsActive, cancellationToken: cancellationToken);
        var users = await UsersAsync(memberships.Select(m => m.UserId).ToArray(), cancellationToken);
        return new ListResultDto<OrganizationMemberDto>(memberships
            .Where(m => users.ContainsKey(m.UserId))
            .OrderBy(m => m.Role).ThenBy(m => users[m.UserId].UserName)
            .Select(m => ToDto(m, users[m.UserId]))
            .ToList());
    }

    [Authorize(OrganizationMemberPermissions.Manage)]
    public virtual async Task<OrganizationMemberDto> AddAsync(AddOrganizationMemberDto input, CancellationToken cancellationToken = default)
    {
        var actor = await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var user = await FindConfirmedUserAsync(input.Email, cancellationToken);
        var membership = await _membershipManager.AddAsync(actor, user.Id, input.Role, cancellationToken);
        await _permissionSync.SyncAsync(user.Id, membership.Role);
        return ToDto(membership, user);
    }

    [Authorize(OrganizationMemberPermissions.Manage)]
    public virtual async Task<OrganizationMemberDto> ChangeRoleAsync(Guid id, ChangeOrganizationMemberRoleDto input,
        CancellationToken cancellationToken = default)
    {
        var actor = await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var membership = await GetActiveAsync(id, cancellationToken);
        await _membershipManager.ChangeRoleAsync(actor, membership, input.Role, cancellationToken);
        await _permissionSync.SyncAsync(membership.UserId, membership.Role);
        var users = await UsersAsync([membership.UserId], cancellationToken);
        return ToDto(membership, users[membership.UserId]);
    }

    [Authorize(OrganizationMemberPermissions.Manage)]
    public virtual async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var actor = await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var membership = await GetActiveAsync(id, cancellationToken);
        await _membershipManager.RemoveAsync(actor, membership, cancellationToken);
        await _permissionSync.SyncAsync(membership.UserId, null);
    }

    private async Task<OrganizationMembership> GetActiveAsync(Guid id, CancellationToken cancellationToken) =>
        await _membershipRepository.FirstOrDefaultAsync(m => m.Id == id && m.IsActive, cancellationToken)
        ?? throw new EntityNotFoundException(typeof(OrganizationMembership), id);

    /// <summary>Users are global (host side); a member must have a confirmed e-mail address.</summary>
    private async Task<IdentityUser> FindConfirmedUserAsync(string email, CancellationToken cancellationToken)
    {
        using (CurrentTenant.Change(null))
        {
            var user = await _userRepository.FindByNormalizedEmailAsync(email.Trim().ToUpperInvariant(), cancellationToken: cancellationToken);
            return user is { EmailConfirmed: true } ? user : throw new BusinessException(ExceptionCodes.Organization.UserNotFound);
        }
    }

    private async Task<System.Collections.Generic.Dictionary<Guid, IdentityUser>> UsersAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        using (CurrentTenant.Change(null))
        {
            return (await _userRepository.GetListByIdsAsync(ids, cancellationToken: cancellationToken)).ToDictionary(u => u.Id);
        }
    }

    private static OrganizationMemberDto ToDto(OrganizationMembership membership, IdentityUser user) => new()
    {
        Id = membership.Id,
        UserId = membership.UserId,
        UserName = user.UserName,
        FullName = $"{user.Name} {user.Surname}".Trim() is { Length: > 0 } name ? name : null,
        Email = user.Email,
        Role = membership.Role
    };
}

using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Dtos.Me;
using Sinyalio.Enums;
using Sinyalio.Services.Me;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Organizations;

public class OrganizationMembershipTests : OrganizationTestBase
{
    public OrganizationMembershipTests(PostgisFixture database) : base(database)
    {
    }

    [Fact]
    public async Task Provisioning_creates_the_organization_with_its_owner()
    {
        var owner = await ConfirmedPersonAsync();

        var tenantId = await OrganizationOwnedByAsync(owner);

        var mine = await AsUserAsync(owner.User, () => MyOrganizations.GetListAsync());
        var organization = mine.Items.Single();
        (organization.Id, organization.Name, organization.Role).ShouldBe((tenantId, "Tepebaşı Belediyesi", OrganizationRole.Owner));
        var members = await InOrganizationAsync(tenantId, owner, () => Members.GetListAsync());
        members.Items.Single().Email.ShouldBe(owner.Email);
    }

    [Fact]
    public async Task A_member_of_one_organization_cannot_act_in_another()
    {
        var ownerA = await ConfirmedPersonAsync();
        var ownerB = await ConfirmedPersonAsync();
        await OrganizationOwnedByAsync(ownerA, "A Belediyesi");
        var organizationB = await OrganizationOwnedByAsync(ownerB, "B Belediyesi");

        var error = await Should.ThrowAsync<BusinessException>(() => InOrganizationAsync(organizationB, ownerA, () => Members.GetListAsync()));

        error.Code.ShouldBe(ExceptionCodes.Organization.MembershipRequired);
    }

    [Fact]
    public async Task A_removed_member_loses_access_at_once()
    {
        var owner = await ConfirmedPersonAsync();
        var analyst = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        var membership = await AddMemberAsync(tenantId, owner, analyst, OrganizationRole.Analyst);
        await InOrganizationAsync(tenantId, analyst, () => Members.GetListAsync());

        await InOrganizationAsync(tenantId, owner, () => Members.RemoveAsync(membership.Id));

        var error = await Should.ThrowAsync<BusinessException>(() => InOrganizationAsync(tenantId, analyst, () => Members.GetListAsync()));
        error.Code.ShouldBe(ExceptionCodes.Organization.MembershipRequired);
        (await AsUserAsync(analyst.User, () => MyOrganizations.GetListAsync())).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_last_owner_can_be_neither_removed_nor_demoted()
    {
        var owner = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        var self = (await InOrganizationAsync(tenantId, owner, () => Members.GetListAsync())).Items.Single();

        var removal = await Should.ThrowAsync<BusinessException>(() => InOrganizationAsync(tenantId, owner, () => Members.RemoveAsync(self.Id)));
        var demotion = await Should.ThrowAsync<BusinessException>(() => InOrganizationAsync(tenantId, owner,
            () => Members.ChangeRoleAsync(self.Id, new ChangeOrganizationMemberRoleDto { Role = OrganizationRole.Admin })));

        (removal.Code, demotion.Code).ShouldBe((ExceptionCodes.Organization.LastOwner, ExceptionCodes.Organization.LastOwner));
    }

    [Fact]
    public async Task An_admin_cannot_make_someone_an_owner()
    {
        var owner = await ConfirmedPersonAsync();
        var admin = await ConfirmedPersonAsync();
        var newcomer = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        await AddMemberAsync(tenantId, owner, admin, OrganizationRole.Admin);

        var error = await Should.ThrowAsync<BusinessException>(() => AddMemberAsync(tenantId, admin, newcomer, OrganizationRole.Owner));

        error.Code.ShouldBe(ExceptionCodes.Organization.OwnerRoleReserved);
    }

    [Fact]
    public async Task Areas_are_added_once_and_listed_with_their_path()
    {
        var data = await ArrangeAsync();
        var owner = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);

        await InOrganizationAsync(tenantId, owner, () => Areas.AddAsync(new AddOrganizationAreaDto { AreaId = data.City.City.Id }));
        var duplicate = await Should.ThrowAsync<BusinessException>(() =>
            InOrganizationAsync(tenantId, owner, () => Areas.AddAsync(new AddOrganizationAreaDto { AreaId = data.City.City.Id })));

        duplicate.Code.ShouldBe(ExceptionCodes.Organization.AreaAlreadyInScope);
        var areas = await InOrganizationAsync(tenantId, owner, () => Areas.GetListAsync());
        areas.Items.Single().AreaId.ShouldBe(data.City.City.Id);
    }

    private Task DeleteAccountAsync(Person person) => AsUserAsync(person.User, () =>
        GetRequiredService<IMyAccountAppService>().DeleteAsync(new DeleteMyAccountDto { Password = "Passw0rd!x" }));

    [Fact]
    public async Task Deleting_an_account_ends_the_person_s_memberships()
    {
        var owner = await ConfirmedPersonAsync();
        var analyst = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        await AddMemberAsync(tenantId, owner, analyst, OrganizationRole.Analyst);

        await DeleteAccountAsync(analyst);

        var members = await InOrganizationAsync(tenantId, owner, () => Members.GetListAsync());
        members.Items.Select(m => m.UserId).ShouldBe([owner.User.Id]);
        var memberships = GetRequiredService<Volo.Abp.Domain.Repositories.IRepository<Sinyalio.Entities.Organizations.OrganizationMembership, System.Guid>>();
        using (GetRequiredService<Volo.Abp.MultiTenancy.ICurrentTenant>().Change(tenantId))
        {
            (await WithUnitOfWorkAsync(() => memberships.GetListAsync(m => m.UserId == analyst.User.Id))).Single().IsActive.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task The_last_owner_of_an_organization_cannot_delete_their_account()
    {
        var owner = await ConfirmedPersonAsync();
        await OrganizationOwnedByAsync(owner);

        var error = await Should.ThrowAsync<BusinessException>(() => DeleteAccountAsync(owner));

        error.Code.ShouldBe(ExceptionCodes.Account.LastOrganizationOwner);
        (await AsUserAsync(owner.User, () => MyOrganizations.GetListAsync())).Items.ShouldHaveSingleItem();
    }
}

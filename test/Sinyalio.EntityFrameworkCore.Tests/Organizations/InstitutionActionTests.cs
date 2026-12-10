using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Services.Organizations;
using Sinyalio.Services.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Organizations;

public class InstitutionActionTests : OrganizationTestBase
{
    public InstitutionActionTests(PostgisFixture database) : base(database)
    {
    }

    private IInstitutionActionAppService Actions => GetRequiredService<IInstitutionActionAppService>();

    private async Task<(Guid TenantId, Person Owner, Signal Signal)> OrganizationWithSignalAsync()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);
        var signal = await SignalOfAsync(report);
        var owner = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        await InOrganizationAsync(tenantId, owner, () => Areas.AddAsync(new AddOrganizationAreaDto { AreaId = data.City.City.Id }));
        return (tenantId, owner, signal);
    }

    private static RecordInstitutionActionDto Action(InstitutionStatus status) => new()
    {
        Status = status,
        PublicSummary = "Arıza ekibi yönlendirildi, bu hafta içinde onarılacak.",
        InternalNote = "İş emri 4471, ekip B."
    };

    [Fact]
    public async Task Recording_an_action_sets_the_signals_institution_status_and_shows_only_the_public_summary()
    {
        var (tenantId, owner, signal) = await OrganizationWithSignalAsync();

        await InOrganizationAsync(tenantId, owner, () => Actions.RecordAsync(signal.Id, Action(InstitutionStatus.InProgress)));

        (await ReloadAsync(signal)).InstitutionStatus.ShouldBe(InstitutionStatus.InProgress);
        var detail = await GetRequiredService<ISignalAppService>().GetAsync(signal.Id);
        var update = detail.InstitutionUpdates.ShouldHaveSingleItem();
        (update.OrganizationName, update.Status).ShouldBe(("Tepebaşı Belediyesi", InstitutionStatus.InProgress));
        update.Summary.ShouldBe("Arıza ekibi yönlendirildi, bu hafta içinde onarılacak.");
        var events = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<SignalEvent, Guid>>()
            .GetListAsync(e => e.SignalId == signal.Id && e.Type == SignalEventType.InstitutionStatusChanged));
        events.Single().ActorId.ShouldBe(owner.User.Id);
    }

    [Fact]
    public async Task The_organization_sees_its_internal_notes_on_its_own_actions()
    {
        var (tenantId, owner, signal) = await OrganizationWithSignalAsync();
        await InOrganizationAsync(tenantId, owner, () => Actions.RecordAsync(signal.Id, Action(InstitutionStatus.Acknowledged)));

        var actions = await InOrganizationAsync(tenantId, owner, () => Actions.GetListAsync(signal.Id));

        actions.Items.Single().InternalNote.ShouldBe("İş emri 4471, ekip B.");
    }

    [Fact]
    public async Task Another_organization_sees_neither_the_actions_nor_may_act_outside_its_areas()
    {
        var (tenantA, ownerA, signal) = await OrganizationWithSignalAsync();
        await InOrganizationAsync(tenantA, ownerA, () => Actions.RecordAsync(signal.Id, Action(InstitutionStatus.Acknowledged)));
        var ownerB = await ConfirmedPersonAsync();
        var tenantB = await OrganizationOwnedByAsync(ownerB, "Başka Kurum");

        var error = await Should.ThrowAsync<BusinessException>(() =>
            InOrganizationAsync(tenantB, ownerB, () => Actions.RecordAsync(signal.Id, Action(InstitutionStatus.Resolved))));
        var listError = await Should.ThrowAsync<BusinessException>(() =>
            InOrganizationAsync(tenantB, ownerB, () => Actions.GetListAsync(signal.Id)));

        (error.Code, listError.Code).ShouldBe((ExceptionCodes.Organization.SignalOutOfScope, ExceptionCodes.Organization.SignalOutOfScope));
        (await ReloadAsync(signal)).InstitutionStatus.ShouldBe(InstitutionStatus.Acknowledged);
    }
}

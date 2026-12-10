using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Shouldly;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Sinyalio.Events.Signals;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Threading;
using Volo.Abp.Uow;
using Xunit;

namespace Sinyalio.UnitOfWork;

/// <summary>
/// The request's unit of work commits after the response has started; a client that stops listening then (a closed
/// tab, a dropped phone connection) was told the write succeeded, so it must not be rolled back.
/// </summary>
public class RequestUnitOfWorkMiddlewareTests : SinyalioIntegrationTestBase
{
    public RequestUnitOfWorkMiddlewareTests(PostgisFixture database) : base(database)
    {
    }

    [Fact]
    public async Task A_write_and_what_it_announces_are_kept_when_the_client_disconnects_after_the_response_started()
    {
        var userId = Guid.NewGuid();
        using var client = new CancellationTokenSource();
        var context = new DefaultHttpContext { RequestServices = ServiceProvider, RequestAborted = client.Token };
        // In the host the provider hands out the request's RequestAborted; the test container has the null one.
        var unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        var preferences = GetRequiredService<IRepository<NotificationPreference, Guid>>();

        using (GetRequiredService<ICancellationTokenProvider>().Use(client.Token))
        {
        await GetRequiredService<RequestUnitOfWorkMiddleware>().InvokeAsync(context, async _ =>
        {
            // What ABP's action filter does: join the request's unit of work and save, leaving the commit to the middleware.
            unitOfWorkManager.TryBeginReserved(Volo.Abp.Uow.UnitOfWork.UnitOfWorkReservationName, new AbpUnitOfWorkOptions());
            await preferences.InsertAsync(new NotificationPreference(userId, emailEnabled: false));
            // Its handlers run while the unit of work completes, reading the database with the request's token.
            await GetRequiredService<ILocalEventBus>().PublishAsync(new SignalStatusChangedEvent(Guid.NewGuid(), "Sinyal", SignalStatus.Active));
            await unitOfWorkManager.Current!.SaveChangesAsync();
            await client.CancelAsync();
        });
        }

        var stored = await WithUnitOfWorkAsync(() => preferences.FindAsync(userId));
        stored.ShouldNotBeNull();
    }
}

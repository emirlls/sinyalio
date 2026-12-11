using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.Uow;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Sinyalio.UnitOfWork;

/// <summary>
/// ABP's request unit of work, committed regardless of the client. ABP completes it after the response has started,
/// and the event handlers that run then read the database with the request's abort token: a client that stopped
/// listening (a closed tab, a dropped phone connection) rolled back a write it had already been told succeeded.
/// Here the commit and its handlers run to the end; the request's reads and writes before it still stop on abort.
/// </summary>
public class RequestUnitOfWorkMiddleware : IMiddleware, ITransientDependency
{
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICancellationTokenProvider _cancellationTokenProvider;
    private readonly AbpAspNetCoreUnitOfWorkOptions _options;

    public RequestUnitOfWorkMiddleware(
        IUnitOfWorkManager unitOfWorkManager,
        ICancellationTokenProvider cancellationTokenProvider,
        IOptions<AbpAspNetCoreUnitOfWorkOptions> options)
    {
        _unitOfWorkManager = unitOfWorkManager;
        _cancellationTokenProvider = cancellationTokenProvider;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (IsIgnored(context))
        {
            await next(context);
            return;
        }

        using var unitOfWork = _unitOfWorkManager.Reserve(Volo.Abp.Uow.UnitOfWork.UnitOfWorkReservationName);
        await next(context);

        using (_cancellationTokenProvider.Use(CancellationToken.None))
        {
            await unitOfWork.CompleteAsync(CancellationToken.None);
        }
    }

    private bool IsIgnored(HttpContext context) =>
        context.Request.Path.Value is { } path &&
        _options.IgnoredUrls.Any(url => path.StartsWith(url, StringComparison.OrdinalIgnoreCase));
}

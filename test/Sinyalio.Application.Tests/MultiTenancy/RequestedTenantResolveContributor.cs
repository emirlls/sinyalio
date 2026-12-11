using System;
using System.Threading.Tasks;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.MultiTenancy;

/// <summary>Stands in for the <c>__tenant</c> header, query string and cookie contributors of an HTTP request.</summary>
public class RequestedTenantResolveContributor : TenantResolveContributorBase
{
    public override string Name => "Request";

    public Guid? RequestedTenantId { get; set; }

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        if (RequestedTenantId is not null)
        {
            context.TenantIdOrName = RequestedTenantId.Value.ToString();
        }

        return Task.CompletedTask;
    }
}

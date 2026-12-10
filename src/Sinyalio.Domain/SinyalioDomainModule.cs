using Sinyalio.MultiTenancy;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace Sinyalio;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(AbpBlobStoringModule),
    typeof(SinyalioDomainSharedModule)
)]
public class SinyalioDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Accounts are global and act in the company their request selects (see HostUserTenantResolveContributor).
        Configure<AbpTenantResolveOptions>(options =>
        {
            var index = options.TenantResolvers.FindIndex(r => r is CurrentUserTenantResolveContributor);
            options.TenantResolvers[index] = new HostUserTenantResolveContributor();
        });
    }
}

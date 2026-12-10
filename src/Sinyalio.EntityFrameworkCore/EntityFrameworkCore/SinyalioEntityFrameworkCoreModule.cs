using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace Sinyalio.EntityFrameworkCore;

[DependsOn(
    typeof(SinyalioDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SinyalioEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SinyalioDbContext>(options =>
        {
            options.AddDefaultRepositories<ISinyalioDbContext>();
        });
    }
}

using Sinyalio.ExceptionHandling;
using Sinyalio.Localization;
using Localization.Resources.AbpUi;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;

namespace Sinyalio;

[DependsOn(
    typeof(SinyalioApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule)
)]
public class SinyalioHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(SinyalioHttpApiModule).Assembly);
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<SinyalioResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });

        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            foreach (var (code, statusCode) in SinyalioHttpStatusCodes.GetAll())
            {
                options.Map(code, statusCode);
            }
        });
    }
}

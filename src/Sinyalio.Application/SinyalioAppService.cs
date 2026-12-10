using Sinyalio.Localization;
using Volo.Abp.Application.Services;

namespace Sinyalio;

public abstract class SinyalioAppService : ApplicationService
{
    protected SinyalioAppService()
    {
        LocalizationResource = typeof(SinyalioResource);
        ObjectMapperContext = typeof(SinyalioApplicationModule);
    }
}

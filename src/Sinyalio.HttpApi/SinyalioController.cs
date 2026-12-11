using Sinyalio.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Sinyalio;

public abstract class SinyalioController : AbpControllerBase
{
    protected SinyalioController()
    {
        LocalizationResource = typeof(SinyalioResource);
    }
}

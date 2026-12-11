using Microsoft.Extensions.DependencyInjection;
using Sinyalio.Managers.Moderation;
using Xunit;

namespace Sinyalio;

[Collection(PostgisCollection.Name)]
public abstract class SinyalioIntegrationTestBase : SinyalioTestBase<SinyalioIntegrationTestModule>
{
    protected PostgisFixture Database { get; }

    protected SinyalioIntegrationTestBase(PostgisFixture database)
    {
        Database = database;
    }

    /// <summary>
    /// True for tests of a moderator deciding on waiting reports: screening then holds every report
    /// (a burst limit of 0) instead of publishing it on submission.
    /// </summary>
    protected virtual bool ScreeningHoldsEveryReport => false;

    protected override void AfterAddApplication(IServiceCollection services)
    {
        if (ScreeningHoldsEveryReport)
        {
            services.Configure<ModerationOptions>(options => options.BurstLimit = 0);
        }
    }
}

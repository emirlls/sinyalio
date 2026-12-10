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
}

using Volo.Abp.Timing;

namespace Sinyalio;

public abstract class SinyalioApplicationTestBase : SinyalioTestBase<SinyalioApplicationTestModule>
{
    protected TestClock Clock => (TestClock)GetRequiredService<IClock>();
}

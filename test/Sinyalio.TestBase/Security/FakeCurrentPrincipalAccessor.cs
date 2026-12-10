using System.Security.Claims;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace Sinyalio.Security;

/// <summary>
/// Everybody is <see cref="TestUsers.Citizen"/> unless a test switches user with
/// <c>ICurrentPrincipalAccessor.Change(...)</c> (see <c>SinyalioTestBase.LoginAs</c>).
/// </summary>
[Dependency(ReplaceServices = true)]
public class FakeCurrentPrincipalAccessor : ThreadCurrentPrincipalAccessor
{
    protected override ClaimsPrincipal GetClaimsPrincipal()
    {
        return TestUsers.Citizen.ToPrincipal();
    }
}

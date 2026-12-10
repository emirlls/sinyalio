using System.Linq;
using Shouldly;
using Xunit;

namespace Sinyalio.Permissions;

public class SinyalioPermissionsTests
{
    [Fact]
    public void Role_permission_sets_contain_only_defined_permissions()
    {
        var defined = SinyalioPermissions.GetAll().ToHashSet();

        SinyalioPermissions.GetCitizenPermissions().ShouldAllBe(name => defined.Contains(name));
        SinyalioPermissions.GetModeratorPermissions().ShouldAllBe(name => defined.Contains(name));
    }

    [Fact]
    public void Role_permission_sets_have_no_duplicates()
    {
        SinyalioPermissions.GetCitizenPermissions().ShouldBeUnique();
        SinyalioPermissions.GetModeratorPermissions().ShouldBeUnique();
    }
}

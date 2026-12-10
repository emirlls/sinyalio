using Volo.Abp.Identity.Settings;
using Volo.Abp.Settings;

namespace Sinyalio.Account;

/// <summary>
/// Only people who proved their e-mail address can sign in: every report comes from a reachable account, which keeps
/// throwaway sign-ups from flooding the map. The seeded administrator is confirmed by the database migrator.
/// </summary>
public class SignInSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var requireConfirmedEmail = context.GetOrNull(IdentitySettingNames.SignIn.RequireConfirmedEmail);
        if (requireConfirmedEmail is not null)
        {
            requireConfirmedEmail.DefaultValue = "true";
        }
    }
}

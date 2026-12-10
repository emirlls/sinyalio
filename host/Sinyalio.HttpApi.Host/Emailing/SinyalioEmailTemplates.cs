using Sinyalio.Localization;
using Volo.Abp.TextTemplating;
using Volo.Abp.TextTemplating.VirtualFiles;

namespace Sinyalio.Emailing;

public static class SinyalioEmailTemplates
{
    public const string Layout = "Sinyalio.Email.Layout";
    public const string PasswordReset = "Sinyalio.Email.PasswordReset";
    public const string EmailConfirmation = "Sinyalio.Email.EmailConfirmation";
    public const string Notification = "Sinyalio.Email.Notification";
}

/// <summary>
/// Branded HTML mails. One template file per mail; the texts come from the Sinyalio localization resource
/// (Email:* keys), so the mail is written in the language of the request.
/// </summary>
public class SinyalioEmailTemplateDefinitionProvider : TemplateDefinitionProvider
{
    public override void Define(ITemplateDefinitionContext context)
    {
        context.Add(
            new TemplateDefinition(SinyalioEmailTemplates.Layout, localizationResource: typeof(SinyalioResource), isLayout: true)
                .WithVirtualFilePath("/Emailing/Templates/Layout.tpl", isInlineLocalized: true),
            new TemplateDefinition(SinyalioEmailTemplates.PasswordReset, localizationResource: typeof(SinyalioResource), layout: SinyalioEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/PasswordReset.tpl", isInlineLocalized: true),
            new TemplateDefinition(SinyalioEmailTemplates.EmailConfirmation, localizationResource: typeof(SinyalioResource), layout: SinyalioEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/EmailConfirmation.tpl", isInlineLocalized: true),
            new TemplateDefinition(SinyalioEmailTemplates.Notification, localizationResource: typeof(SinyalioResource), layout: SinyalioEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/Notification.tpl", isInlineLocalized: true)
        );
    }
}

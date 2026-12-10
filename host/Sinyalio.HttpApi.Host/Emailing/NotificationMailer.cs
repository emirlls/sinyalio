using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Sinyalio.Enums;
using Sinyalio.Localization;
using Sinyalio.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Sinyalio.Emailing;

/// <summary>
/// Writes a notification mail with the Sinyalio layout and a button to the report or signal page. Mails are in
/// Turkish: the pilot is in Türkiye and the person's language is not stored yet.
/// </summary>
[ExposeServices(typeof(INotificationMailer), typeof(NotificationMailer))]
public class NotificationMailer : INotificationMailer, ITransientDependency
{
    private const string MailCulture = "tr";

    private readonly IIdentityUserRepository _userRepository;
    private readonly IEmailSender _emailSender;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly IStringLocalizer<SinyalioResource> _localizer;
    private readonly IAppUrlProvider _appUrlProvider;

    public NotificationMailer(
        IIdentityUserRepository userRepository,
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IStringLocalizer<SinyalioResource> localizer,
        IAppUrlProvider appUrlProvider)
    {
        _userRepository = userRepository;
        _emailSender = emailSender;
        _templateRenderer = templateRenderer;
        _localizer = localizer;
        _appUrlProvider = appUrlProvider;
    }

    public async Task SendAsync(NotificationMail mail, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.FindAsync(mail.UserId, includeDetails: false, cancellationToken);
        if (user is null || !user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        using (CultureHelper.Use(CultureInfo.GetCultureInfo(MailCulture)))
        {
            var subject = mail.Subject ?? string.Empty;
            var status = mail.SignalStatus is { } value ? _localizer[$"Email:SignalStatus:{value}"].Value : string.Empty;
            var body = await _templateRenderer.RenderAsync(SinyalioEmailTemplates.Notification, new
            {
                title = _localizer[$"Email:Notification:{mail.Type}:Subject", subject].Value,
                body = _localizer[$"Email:Notification:{mail.Type}:Body", subject, status].Value,
                link = await LinkAsync(mail)
            }, cultureName: MailCulture);

            await _emailSender.SendAsync(user.Email, _localizer[$"Email:Notification:{mail.Type}:Subject", subject], body);
        }
    }

    /// <summary>A signal change opens the signal; everything about a report opens the owner's report page.</summary>
    private async Task<string> LinkAsync(NotificationMail mail)
    {
        var root = (await _appUrlProvider.GetUrlAsync(SinyalioHostCoreModule.ApplicationName)).TrimEnd('/');
        return mail.Type == NotificationType.SignalStatusChanged
            ? $"{root}/signals/{mail.SubjectId}"
            : $"{root}/reports/{mail.SubjectId}";
    }
}

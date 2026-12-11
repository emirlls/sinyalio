using System.Collections.Concurrent;
using System.Net.Mail;
using System.Threading.Tasks;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Emailing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Emailing;

/// <summary>Keeps every mail in memory so tests can read the links that would have been sent.</summary>
public class CapturingEmailSender : EmailSenderBase
{
    public ConcurrentQueue<MailMessage> Sent { get; } = new();

    public CapturingEmailSender(
        ICurrentTenant currentTenant,
        IEmailSenderConfiguration configuration,
        IBackgroundJobManager backgroundJobManager
    ) : base(currentTenant, configuration, backgroundJobManager)
    {
    }

    protected override Task SendEmailAsync(MailMessage mail)
    {
        Sent.Enqueue(mail);
        return Task.CompletedTask;
    }
}

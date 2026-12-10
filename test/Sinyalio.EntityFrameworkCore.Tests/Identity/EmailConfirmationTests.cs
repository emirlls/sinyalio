using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Sinyalio.Account;
using Sinyalio.Constants;
using Sinyalio.Emailing;
using Volo.Abp;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Settings;
using Volo.Abp.Settings;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Identity;

public class EmailConfirmationTests : SinyalioIntegrationTestBase
{
    public EmailConfirmationTests(PostgisFixture database) : base(database)
    {
    }

    private IEmailConfirmationAppService EmailConfirmation => GetRequiredService<IEmailConfirmationAppService>();
    private CapturingEmailSender Mails => (CapturingEmailSender)GetRequiredService<IEmailSender>();

    private async Task<IdentityUser> CreateUserAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return await WithUnitOfWorkAsync(async () =>
        {
            var userManager = GetRequiredService<IdentityUserManager>();
            var user = new IdentityUser(Guid.NewGuid(), $"user{suffix}", $"user{suffix}@example.com");
            (await userManager.CreateAsync(user, "Passw0rd!x")).CheckErrors();
            return user;
        });
    }

    private static (Guid UserId, string Token) ReadLink(string body)
    {
        var match = Regex.Match(body, @"confirm-email\?userId=([0-9a-f-]+)&amp;token=([^""&]+)");
        match.Success.ShouldBeTrue("The mail has no confirmation link.");
        return (Guid.Parse(match.Groups[1].Value), Uri.UnescapeDataString(match.Groups[2].Value));
    }

    [Fact]
    public async Task Sign_in_requires_a_confirmed_email()
    {
        var required = await GetRequiredService<ISettingProvider>().GetAsync<bool>(IdentitySettingNames.SignIn.RequireConfirmedEmail);

        required.ShouldBeTrue();
    }

    [Fact]
    public async Task Send_mails_a_confirmation_link_to_the_web_client()
    {
        var user = await CreateUserAsync();

        await EmailConfirmation.SendAsync(new SendEmailConfirmationDto { UserNameOrEmail = user.Email });

        var mail = Mails.Sent.Last(m => m.To.Any(to => to.Address == user.Email));
        mail.Body.ShouldContain($"{SinyalioIntegrationTestModule.ClientUrl}/confirm-email?userId={user.Id}");
    }

    [Fact]
    public async Task Confirming_with_the_mailed_token_confirms_the_address()
    {
        var user = await CreateUserAsync();
        await EmailConfirmation.SendAsync(new SendEmailConfirmationDto { UserNameOrEmail = user.Email });
        var (userId, token) = ReadLink(Mails.Sent.Last(m => m.To.Any(to => to.Address == user.Email)).Body);

        await EmailConfirmation.ConfirmAsync(new ConfirmEmailDto { UserId = userId, Token = token });

        var confirmed = await WithUnitOfWorkAsync(() => GetRequiredService<IdentityUserManager>().GetByIdAsync(user.Id));
        confirmed.EmailConfirmed.ShouldBeTrue();
    }

    [Fact]
    public async Task Confirming_with_an_invalid_token_is_rejected()
    {
        var user = await CreateUserAsync();

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            EmailConfirmation.ConfirmAsync(new ConfirmEmailDto { UserId = user.Id, Token = "not-a-token" }));

        exception.Code.ShouldBe(ExceptionCodes.Account.InvalidEmailConfirmationLink);
    }

    [Fact]
    public async Task Sending_to_an_unknown_address_answers_the_same_and_mails_nothing()
    {
        var before = Mails.Sent.Count;

        await EmailConfirmation.SendAsync(new SendEmailConfirmationDto { UserNameOrEmail = "nobody@example.com" });

        Mails.Sent.Count.ShouldBe(before);
    }

    [Fact]
    public async Task A_second_mail_within_the_cooldown_is_not_sent()
    {
        var user = await CreateUserAsync();

        await EmailConfirmation.SendAsync(new SendEmailConfirmationDto { UserNameOrEmail = user.Email });
        await EmailConfirmation.SendAsync(new SendEmailConfirmationDto { UserNameOrEmail = user.Email });

        Mails.Sent.Count(m => m.To.Any(to => to.Address == user.Email)).ShouldBe(1);
    }
}

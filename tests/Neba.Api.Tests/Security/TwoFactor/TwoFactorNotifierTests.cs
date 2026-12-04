using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[UnitTest]
[Component("Security")]
public sealed class TwoFactorNotifierTests
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<TwoFactorNotifier> _logger = new();

    private TwoFactorNotifier CreateNotifier()
        => new(_emailSender.Object, new WebsiteSettings { BaseUrl = "https://bowlneba.com" }, _logger);

    private static Task NotifyAsync(TwoFactorNotifier notifier, string notice, ApplicationUser user)
        => notice switch
        {
            "On" => notifier.NotifyTurnedOnAsync(user),
            "Off" => notifier.NotifyTurnedOffAsync(user),
            "Replaced" => notifier.NotifyRecoveryCodesReplacedAsync(user),
            "Used" => notifier.NotifyRecoveryCodeUsedAsync(user, 3),
            "Reset" => notifier.NotifyResetAsync(user),
            _ => throw new ArgumentOutOfRangeException(nameof(notice))
        };

    [Theory(DisplayName = "Each notice should email the owner under its own subject")]
    [InlineData("On", "Two-factor sign-in is on for your BowlNEBA account", TestDisplayName = "Turned on")]
    [InlineData("Off", "Two-factor sign-in is off for your BowlNEBA account", TestDisplayName = "Turned off")]
    [InlineData("Replaced", "You have new BowlNEBA recovery codes", TestDisplayName = "Codes replaced")]
    [InlineData("Used", "A BowlNEBA recovery code was used", TestDisplayName = "Code used")]
    [InlineData("Reset", "Two-factor sign-in was reset on your BowlNEBA account", TestDisplayName = "Reset by staff")]
    public async Task Notify_ShouldEmailTheOwner(string notice, string subject)
    {
        // Arrange
        var user = ApplicationUserFactory.Create();
        EmailMessage? sent = null;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent = message)
            .Returns(Task.CompletedTask);

        // Act
        await NotifyAsync(CreateNotifier(), notice, user);

        // Assert
        sent.ShouldNotBeNull();
        sent.To.ShouldBe(user.Email);
        sent.Subject.ShouldBe(subject);
        sent.HtmlBody.ShouldContain("https://bowlneba.com/account/");
    }

    [Theory(DisplayName = "A notice that fails to send should be logged and not thrown")]
    [InlineData(false, TestDisplayName = "Send failure")]
    [InlineData(true, TestDisplayName = "Cancelled send")]
    public async Task Notify_ShouldLogAndSwallow_WhenSendFails(bool cancelled)
    {
        // Arrange
        var user = ApplicationUserFactory.Create();
        Exception failure = cancelled ? new OperationCanceledException() : new InvalidOperationException("smtp down");
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .ThrowsAsync(failure);

        // Act
        await CreateNotifier().NotifyTurnedOnAsync(user);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Exception.ShouldBeSameAs(failure);
        record.Message.ShouldContain(user.Id.ToString());
    }
}
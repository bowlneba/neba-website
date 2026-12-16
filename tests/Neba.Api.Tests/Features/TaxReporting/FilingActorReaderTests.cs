using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class FilingActorReaderTests
{
    private static readonly FilingCaller Caller = new(Ulid.NewUlid(), "staff@example.com");

    [Fact(DisplayName = "The actor should carry the two-factor time from the stored session")]
    public async Task ReadAsync_ShouldReadTheStoredTime()
    {
        // Arrange
        var reader = new FilingActorReader(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
        });

        // Act
        var actor = await reader.ReadAsync(Caller, TestContext.Current.CancellationToken);

        // Assert
        actor.Value.ShouldBe(new FilingActor(Caller.UserId.ToString()!, Caller.Name, TaxFilingSeed.Now));
    }

    [Theory(DisplayName = "A caller with no user id or no accepted code should not be authorized")]
    [InlineData(false, TestDisplayName = "No user id")]
    [InlineData(true, TestDisplayName = "No accepted code")]
    public async Task ReadAsync_ShouldRefuse(bool hasUserId)
    {
        // Arrange
        var reader = new FilingActorReader(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(),
        });
        var caller = hasUserId ? Caller : new FilingCaller(null, "staff@example.com");

        // Act
        var actor = await reader.ReadAsync(caller, TestContext.Current.CancellationToken);

        // Assert
        actor.FirstError.ShouldBe(TaxFilingErrors.NotAuthorized);
    }
}

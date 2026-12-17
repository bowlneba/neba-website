using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class MailOrdererTests(AppDbContextFixture fixture) : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Theory(DisplayName = "SendAsync should keep the marker unless the vendor certainly took no order, now or before")]
    [InlineData("Unknown", false, true, TestDisplayName = "Reply lost")]
    [InlineData("NotSent", false, false, TestDisplayName = "Not sent")]
    [InlineData("RateLimited", false, false, TestDisplayName = "Rate limited")]
    [InlineData("NotSent", true, true, TestDisplayName = "Failed re-order of an unclear one")]
    public async Task SendAsync_ShouldGuardTheMarker(string outcome, bool wasUnclear, bool keeps)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var seeded = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, delivery: DeliveryMethod.OnlineAccess);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [seeded], ct);
        var filer = TaxFilingSeed.Filer();
        // The send must not take the request token.
        filer.Setup(f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), CancellationToken.None))
            .ReturnsAsync(new FilerReply<FilerDone>(Enum.Parse<FilerCallOutcome>(outcome), []));
        await using var db = fixture.CreateDbContext();
        var row = (await db.FindTaxReturnAsync(seeded.Id, ct))!;
        row.RequestMail(null, TaxFilingSeed.Now);
        var unclear = wasUnclear ? new HashSet<TaxReturnId> { row.Id } : [];

        // Act
        await new MailOrderer(db, filer.Object, TaxFilingSeed.Clock()).SendAsync([row], unclear, ct);

        // Assert
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
        (saved.MailRequestedAtUtc is not null).ShouldBe(keeps);
        saved.MailOrderedAtUtc.ShouldBeNull();
    }
}
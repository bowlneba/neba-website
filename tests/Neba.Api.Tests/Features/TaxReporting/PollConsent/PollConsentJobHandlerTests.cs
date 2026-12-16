using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PollConsent;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PollConsent;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PollConsentJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<TaxReturnId> FiledAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, delivery: DeliveryMethod.OnlineAccess);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row.Id;
    }

    private void Answers(FilerReply<VendorConsent> reply)
        => _filer.Setup(f => f.GetConsentAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reply);

    private async Task RunAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        await new PollConsentJobHandler(db, TaxFilingSeed.Lock(), new MailOrderer(db, _filer.Object, TaxFilingSeed.Clock()))
            .ExecuteAsync(new PollConsentJob(), ct);
    }

    [Fact(DisplayName = "The poll should store a consent")]
    public async Task ExecuteAsync_ShouldStoreConsent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Answers(new(FilerCallOutcome.Completed,
            [new(id, FilerReturnOutcome.Done, new VendorConsent(ConsentStatus.Consented, null))]));

        // Act
        await RunAsync(ct);

        // Assert
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
        saved.ConsentStatus.ShouldBe(ConsentStatus.Consented);
        saved.ConsentCheckedAtUtc.ShouldNotBeNull();
    }

    [Fact(DisplayName = "A failed consent read should change nothing")]
    public async Task ExecuteAsync_ShouldChangeNothing_WhenReadFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct);
        Answers(new(FilerCallOutcome.Unknown, []));

        // Act
        await RunAsync(ct);

        // Assert
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
        saved.ConsentStatus.ShouldBeNull();
        saved.ConsentCheckedAtUtc.ShouldBeNull();
    }
}

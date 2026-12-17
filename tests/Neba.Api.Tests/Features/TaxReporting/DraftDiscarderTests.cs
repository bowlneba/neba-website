using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class DraftDiscarderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "Discard should keep a draft found sent, mark it Filed and say so")]
    public async Task DiscardAsync_ShouldKeepSentRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        var filer = TaxFilingSeed.Filer();
        filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), CancellationToken.None))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
                [new(ids[0], FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted))]));
        var scheduler = new RecordingBackgroundJobScheduler();
        await using var db = fixture.CreateDbContext();
        var discarder = new DraftDiscarder(
            db, new VendorDraftChecker(filer.Object), new RecordingTaxFilingAuditLog(), scheduler, TaxFilingSeed.Clock());

        // Act (the vendor calls run on no token, so a website that stops waiting cannot cancel them)
        var result = await discarder.DiscardAsync(
            TaxFilingSeed.Key, await db.ListDiscardableAsync(TaxFilingSeed.Key, ct), FilingActorFactory.Create(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.AlreadySent);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().Status.ShouldBe(TaxReturnStatus.Filed);
        scheduler.Scheduled.ShouldNotBeEmpty();
    }
}
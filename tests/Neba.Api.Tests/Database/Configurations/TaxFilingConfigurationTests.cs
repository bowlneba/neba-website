using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "Every column of a filing should read back")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var filing = TaxFilingFactory.CreateFailed(TaxFilingKind.File, TaxFilingFailure.NoCredit);
        filing.MarkAlerted(TaxFilingSeed.Now);

        // Act
        await TaxFilingSeed.SaveAsync(fixture, [filing], [], ct);
        var saved = (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem();

        // Assert
        saved.ShouldSatisfyAllConditions(
            () => saved.Id.ShouldBe(filing.Id),
            () => saved.Form.ShouldBe(filing.Form),
            () => saved.TaxYear.ShouldBe(filing.TaxYear),
            () => saved.Kind.ShouldBe(TaxFilingKind.File),
            () => saved.State.ShouldBe(TaxFilingState.Failed),
            () => saved.RequestedBy.ShouldBe(filing.RequestedBy),
            () => saved.RequestedByName.ShouldBe(filing.RequestedByName),
            () => saved.TwoFactorAcceptedAtUtc.ShouldBe(filing.TwoFactorAcceptedAtUtc),
            () => saved.RequestedAtUtc.ShouldBe(filing.RequestedAtUtc),
            () => saved.StartedAtUtc.ShouldBe(filing.StartedAtUtc),
            () => saved.CompletedAtUtc.ShouldBe(filing.CompletedAtUtc),
            () => saved.ReturnCount.ShouldBe(filing.ReturnCount),
            () => saved.TotalAmount.ShouldBe(filing.TotalAmount),
            () => saved.FailureCode.ShouldBe(TaxFilingFailure.NoCredit),
            () => saved.AlertedAtUtc.ShouldBe(TaxFilingSeed.Now),
            () => saved.Version.ShouldBeGreaterThan(0u));
    }
}

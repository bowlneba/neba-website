using Audit.Core;
using Audit.Core.Providers;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxFilingAuditLogTests
{
    private readonly InMemoryDataProvider _provider = new();

    private TaxFilingAuditLog CreateLog()
        => new(new ProviderScopeFactory(_provider), new FakeTimeProvider(TaxFilingFactory.ValidAt));

    [Theory(DisplayName = "Each filing kind should write its own event with the count and total only")]
    [InlineData(1, "Tax:Prepare", TestDisplayName = "Prepare")]
    [InlineData(2, "Tax:File", TestDisplayName = "File")]
    [InlineData(3, "Tax:Discard", TestDisplayName = "Discard")]
    [InlineData(4, "Tax:Mail", TestDisplayName = "Mail")]
    public async Task RecordFilingAsync_ShouldWriteOneEvent(int kind, string expected)
    {
        // Arrange
        var filing = TaxFilingFactory.Create(kind: TaxFilingKind.FromValue(kind));

        // Act
        await CreateLog().RecordFilingAsync(filing, TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = _provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.EventType.ShouldBe(expected);
        auditEvent.CustomFields.Keys.ShouldBe(["FilingId", "Form", "TaxYear", "Count", "Total", "At"], ignoreOrder: true);
        auditEvent.Target.ShouldBeNull();
    }

    [Fact(DisplayName = "A warning override should name the bowler by id and never the reason")]
    public async Task RecordWarningOverrideAsync_ShouldHoldNoReason()
    {
        // Arrange
        var bowlerId = BowlerId.New();

        // Act
        await CreateLog().RecordWarningOverrideAsync(
            TaxFilingFactory.Create(), bowlerId, TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = _provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.EventType.ShouldBe("Tax:WarningOverride");
        auditEvent.CustomFields.Keys.ShouldBe(["FilingId", "Form", "TaxYear", "BowlerId", "At"], ignoreOrder: true);
        auditEvent.CustomFields["BowlerId"].ToString().ShouldBe(bowlerId.ToString());
    }

    [Fact(DisplayName = "Automatic mail should record the count and total")]
    public async Task RecordAutomaticMailAsync_ShouldWriteCounts()
    {
        // Arrange & Act
        await CreateLog().RecordAutomaticMailAsync(
            TaxForm.Misc1099, 2026, 3, 9_000m, TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = _provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.EventType.ShouldBe("Tax:Mail");
        auditEvent.CustomFields.Keys.ShouldBe(["Form", "TaxYear", "Count", "Total", "At"], ignoreOrder: true);
    }

    [Theory(DisplayName = "A 1099-NEC event should record the count and no money")]
    [InlineData(false, TestDisplayName = "A filing")]
    [InlineData(true, TestDisplayName = "Automatic mail")]
    public async Task Record_ShouldHoldNoNecTotal(bool automatic)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        if (automatic)
        {
            await CreateLog().RecordAutomaticMailAsync(TaxForm.Nec1099, 2026, 3, 9_000m, ct);
        }
        else
        {
            await CreateLog().RecordFilingAsync(TaxFilingFactory.Create(form: TaxForm.Nec1099), ct);
        }

        // Assert
        var auditEvent = _provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.CustomFields["Total"].ShouldBeNull();
        auditEvent.CustomFields.ContainsKey("Count").ShouldBeTrue();
    }

    [Fact(DisplayName = "Marking corrected should name the return and bowler by id")]
    public async Task RecordMarkedCorrectedAsync_ShouldWriteIds()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();

        // Act
        await CreateLog().RecordMarkedCorrectedAsync(row, TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = _provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.EventType.ShouldBe("Tax:MarkCorrected");
        auditEvent.CustomFields.Keys.ShouldBe(["ReturnId", "Form", "TaxYear", "BowlerId", "At"], ignoreOrder: true);
    }

    // Sends this test's events to its own provider, so no static audit configuration changes.
    private sealed class ProviderScopeFactory(AuditDataProvider provider) : AuditScopeFactory
    {
        public override void OnConfiguring(AuditScopeOptions options)
            => options.DataProvider = provider;
    }
}
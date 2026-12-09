using Audit.Core;
using Audit.Core.Providers;

using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class BowlerSsnAuditLogTests
{
    [Theory(DisplayName = "RecordWrittenAsync should write one Pii:BowlerSsnWritten event naming the bowler and the change")]
    [InlineData("Added", TestDisplayName = "Added")]
    [InlineData("Replaced", TestDisplayName = "Replaced")]
    public async Task RecordWrittenAsync_ShouldWriteOneEvent(string change)
    {
        // Arrange
        var provider = new InMemoryDataProvider();
        var sut = new BowlerSsnAuditLog(new ProviderScopeFactory(provider));
        var bowlerId = BowlerId.New();

        // Act
        await sut.RecordWrittenAsync(bowlerId, Enum.Parse<BowlerSsnChange>(change), TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.EventType.ShouldBe("Pii:BowlerSsnWritten");
        auditEvent.CustomFields["BowlerId"].ToString().ShouldBe(bowlerId.ToString());
        auditEvent.CustomFields["Change"].ToString().ShouldBe(change);
    }

    [Fact(DisplayName = "The audit event should hold no field beyond the bowler id and the change")]
    public async Task RecordWrittenAsync_ShouldHoldNoValue()
    {
        // Arrange
        var provider = new InMemoryDataProvider();
        var sut = new BowlerSsnAuditLog(new ProviderScopeFactory(provider));

        // Act
        await sut.RecordWrittenAsync(BowlerId.New(), BowlerSsnChange.Added, TestContext.Current.CancellationToken);

        // Assert
        var auditEvent = provider.GetAllEvents().ShouldHaveSingleItem();
        auditEvent.CustomFields.Keys.ShouldBe(["BowlerId", "Change"], ignoreOrder: true);
        auditEvent.Target.ShouldBeNull();
    }

    // Sends this test's events to its own provider, so no static audit configuration changes.
    private sealed class ProviderScopeFactory(AuditDataProvider provider) : AuditScopeFactory
    {
        public override void OnConfiguring(AuditScopeOptions options)
            => options.DataProvider = provider;
    }
}

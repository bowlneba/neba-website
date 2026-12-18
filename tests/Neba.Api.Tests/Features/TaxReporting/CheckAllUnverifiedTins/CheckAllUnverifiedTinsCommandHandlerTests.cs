using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.CheckAllUnverifiedTins;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class CheckAllUnverifiedTinsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = "The bulk job should be queued only when there is someone to check")]
    [InlineData(0, TestDisplayName = "Nobody")]
    [InlineData(1, TestDisplayName = "One bowler")]
    public async Task HandleAsync_ShouldQueueOnlyWhenSomeone(int candidates)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        await db.SaveChangesAsync(ct);

        var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
        source.SetupGet(s => s.Form).Returns(TaxForm.Misc1099);
        source.Setup(s => s.ListReportableAsync(2026, ct))
            .ReturnsAsync(candidates == 0 ? [] : [TaxFormAmountFactory.Create(bowler.Id, bowler.Name)]);
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Enqueue(new CheckAllUnverifiedTinsJob(2026))).Returns("job-id");
        var handler = new CheckAllUnverifiedTinsCommandHandler(
            new TinCheckCandidates([source.Object], db, TimeProvider.System), scheduler.Object);

        // Act
        var result = await handler.HandleAsync(new CheckAllUnverifiedTinsCommand { Year = 2026 }, ct);

        // Assert
        result.Value.ShouldBe(candidates);
        scheduler.Invocations.Count.ShouldBe(candidates);
    }
}
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSideCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSideCuts;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListSideCutsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "HandleAsync lists active side cuts in display order with their profiles")]
    public async Task HandleAsync_ShouldListActiveSideCuts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var senior = SideCutFactory.Senior();
        var women = SideCutFactory.Women();
        var retired = SideCutFactory.Create(name: "Retired", active: false);
        await using (var write = fixture.CreateDbContext())
        {
            write.SideCuts.AddRange(senior, women, retired);
            await write.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await new ListSideCutsQueryHandler(db).HandleAsync(new ListSideCutsQuery(), ct);

        // Assert
        result.SideCuts.Select(s => (s.Id, s.Name)).ShouldBe([(women.Id, "Women"), (senior.Id, "Senior")]);
        result.SideCuts.First().Color.ShouldNotBeNullOrWhiteSpace();
        result.Profiles.Select(p => p.Fits.Count).ShouldBe([1, 2, 0, 1]);
    }
}

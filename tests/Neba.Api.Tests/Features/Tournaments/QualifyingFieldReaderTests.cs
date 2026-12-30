using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class QualifyingFieldReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "An unknown tournament is not found")]
    public async Task ReadTournamentAsync_ShouldReturnNotFound_WhenUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var reader = new QualifyingFieldReader(context);

        // Act
        var result = await reader.ReadTournamentAsync(TournamentFactory.Create().Id, ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.NotFound");
    }
}

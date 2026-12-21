using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Samples;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsSample")]
public sealed class LaneAssignmentsSampleTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should go to the first squad when the address names a squad there is not")]
    public void Render_ShouldGoToFirstSquad_WhenSquadIsUnknown()
    {
        // Arrange
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        // Act
        _ctx.Render<LaneAssignmentsSample>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.SquadId, "9"));

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith($"/tournaments/{Id}/portal/squads/1/lanes");
    }
}
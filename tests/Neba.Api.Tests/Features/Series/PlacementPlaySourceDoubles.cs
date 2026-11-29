using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Tests.Features.Series;

/// <summary>Strict <see cref="IPlacementPlaySource"/> mocks.</summary>
internal static class PlacementPlaySourceDoubles
{
    public static IPlacementPlaySource NoMatchPlay()
        => Returning(PlacementPlay.None).Object;

    public static Mock<IPlacementPlaySource> Returning(PlacementPlay play)
    {
        var source = new Mock<IPlacementPlaySource>(MockBehavior.Strict);
        source
            .Setup(s => s.ReadAsync(
                It.IsAny<TournamentId>(), It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(play);

        return source;
    }
}

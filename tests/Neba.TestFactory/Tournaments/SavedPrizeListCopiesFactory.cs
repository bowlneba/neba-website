using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;

namespace Neba.TestFactory.Tournaments;

public static class SavedPrizeListCopiesFactory
{
    public static readonly DateTimeOffset ValidMadeAtUtc = new(2026, 10, 19, 13, 15, 0, TimeSpan.Zero);

    internal static SavedPrizeListCopies Create()
        => new(
            new(TournamentArtifactId.New(), ValidMadeAtUtc),
            new(TournamentArtifactId.New(), ValidMadeAtUtc));
}

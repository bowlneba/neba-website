using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SkippedTournamentResultFactory
{
    public static SkippedTournamentResult Create(SkippedResultDefinition? definition = null)
    {
        var source = definition ?? SkippedResultDefinitionFactory.Create();
        var result = SkippedTournamentResult.Create(
            source.LegacyBowlerId, source.Reason, source.RowCount, source.SoftwarePrizeMoney, source.ErrorCode);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create skipped result: {result.Errors[0].Description}")
            : result.Value;
    }
}

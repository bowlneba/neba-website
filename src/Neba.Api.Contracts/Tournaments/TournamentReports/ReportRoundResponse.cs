namespace Neba.Api.Contracts.Tournaments.TournamentReports;

/// <summary>A round recap sheets can be printed for.</summary>
public sealed record ReportRoundResponse
{
    /// <summary>How many are left when the round starts; what to ask for when printing it.</summary>
    /// <example>32</example>
    public required int Size { get; init; }

    /// <summary>The round's name.</summary>
    /// <example>Round of 32</example>
    public required string Name { get; init; }

    /// <summary>How many sheets the round has.</summary>
    /// <example>16</example>
    public required int SheetCount { get; init; }

    /// <summary>How many of those still wait on a name.</summary>
    /// <example>3</example>
    public required int UndeterminedCount { get; init; }
}

namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>A tournament's side prize funds, for staff.</summary>
public sealed record SidePrizeFundsResponse
{
    /// <summary>Whether winners can be saved: a finished singles tournament with results.</summary>
    /// <example>true</example>
    public required bool CanSaveWinners { get; init; }

    /// <summary>Bowlers per entry.</summary>
    /// <example>1</example>
    public required int TeamSize { get; init; }

    /// <summary>The day maximum ages count on.</summary>
    /// <example>2026-10-03</example>
    public required DateOnly StartDate { get; init; }

    /// <summary>The day minimum ages count on.</summary>
    /// <example>2026-10-04</example>
    public required DateOnly EndDate { get; init; }

    /// <summary>The funds, by name.</summary>
    public required IReadOnlyCollection<SidePrizeFundResponse> Funds { get; init; }
}

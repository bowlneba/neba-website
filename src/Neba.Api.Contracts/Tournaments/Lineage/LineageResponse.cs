namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>A tournament's lineage statement: the amounts, the live figures and the official ones.</summary>
public sealed record LineageResponse
{
    /// <summary>The price of one game for one bowler; null until set.</summary>
    /// <example>3.50</example>
    public decimal? LineageRate { get; init; }

    /// <summary>The trophy donation; null when there is none.</summary>
    /// <example>50</example>
    public decimal? TrophyDonation { get; init; }

    /// <summary>The finals games typed by staff, if any.</summary>
    /// <example>48</example>
    public int? TypedFinalsGames { get; init; }

    /// <summary>Paying bowlers, counted once for each squad.</summary>
    /// <example>130</example>
    public required int Entries { get; init; }

    /// <summary>Baker only.</summary>
    /// <example>26</example>
    public int? Teams { get; init; }

    /// <summary>Qualifying games in each squad; null when the squads differ.</summary>
    /// <example>5</example>
    public int? GamesPerSquad { get; init; }

    /// <summary>Qualifying games paid for but not bowled.</summary>
    /// <example>2</example>
    public required int GamesNotFinished { get; init; }

    /// <summary>Qualifying games billed; null when a squad's games are unknown.</summary>
    /// <example>648</example>
    public int? QualifyingGames { get; init; }

    /// <summary>Finals games billed; null when unknown.</summary>
    /// <example>62</example>
    public int? FinalsGames { get; init; }

    /// <summary>All games billed; null when either part is unknown.</summary>
    /// <example>710</example>
    public int? TotalGames { get; init; }

    /// <summary>Bowled, Projected, Typed or Unknown.</summary>
    /// <example>Projected</example>
    public required string FinalsSource { get; init; }

    /// <summary>Set only when <see cref="FinalsSource"/> is Projected.</summary>
    /// <example>32</example>
    public int? FinalistCount { get; init; }

    /// <summary>Whether staff may type the finals games.</summary>
    /// <example>false</example>
    public required bool CanTypeFinalsGames { get; init; }

    /// <summary>Whether no figure is projected or missing.</summary>
    /// <example>false</example>
    public required bool IsFinal { get; init; }

    /// <summary>Games times rate; null without both.</summary>
    /// <example>2485.00</example>
    public decimal? Lineage { get; init; }

    /// <summary>The lineage less the donation; null without a lineage.</summary>
    /// <example>2435.00</example>
    public decimal? AmountOwed { get; init; }

    /// <summary>Games by squad, in bowling order.</summary>
    public required IReadOnlyCollection<LineageSquadResponse> Squads { get; init; }

    /// <summary>The figures last made official; null until then.</summary>
    public OfficialLineageResponse? Official { get; init; }

    /// <summary>Whether the live figures differ from the saved PDF.</summary>
    /// <example>false</example>
    public required bool OfficialDiffers { get; init; }
}
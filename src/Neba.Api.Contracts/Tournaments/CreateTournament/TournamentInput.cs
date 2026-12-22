namespace Neba.Api.Contracts.Tournaments.CreateTournament;

/// <summary>
/// The fields required to create a tournament.
/// </summary>
public sealed record TournamentInput
{
    /// <summary>
    /// The tournament's name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The tournament type name (see <c>TournamentType</c>).
    /// </summary>
    public required string TournamentType { get; init; }

    /// <summary>
    /// The first day of competition.
    /// </summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>
    /// The last day of competition.
    /// </summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>
    /// Whether results from this tournament count toward statistics such as Bowler of the Year.
    /// </summary>
    public required bool StatsEligible { get; init; }

    /// <summary>
    /// The entry fee, in dollars.
    /// </summary>
    public required decimal EntryFee { get; init; }

    /// <summary>
    /// The amount NEBA itself is adding to the tournament's prize fund, in dollars, independent
    /// of any sponsor contributions.
    /// </summary>
    public required decimal NebaAddedMoney { get; init; }

    /// <summary>
    /// The certification number of the bowling center hosting this tournament; null if not yet assigned.
    /// </summary>
    public string? BowlingCenterCertificationNumber { get; init; }

    /// <summary>
    /// The URL bowlers use to register externally, if any.
    /// </summary>
    public Uri? ExternalRegistrationUrl { get; init; }

    /// <summary>
    /// The tournament's logo image, already uploaded to storage.
    /// </summary>
    public TournamentLogoInput? Logo { get; init; }

    /// <summary>
    /// The previous (last year's) tournament's ID; null if none. Not allowed for Non-Champions tournaments.
    /// </summary>
    public string? PreviousTournamentId { get; init; }

    /// <summary>
    /// Pattern length category name (see <c>PatternLengthCategory</c>). Ignored on edit while the tournament has an
    /// oil pattern.
    /// </summary>
    public string? PatternLengthCategory { get; init; }

    /// <summary>
    /// Pattern ratio category name (see <c>PatternRatioCategory</c>). Ignored on edit while the tournament has an
    /// oil pattern.
    /// </summary>
    public string? PatternRatioCategory { get; init; }
}

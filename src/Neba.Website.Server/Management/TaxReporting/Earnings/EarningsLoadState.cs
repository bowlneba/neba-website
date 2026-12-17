using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Where one of the page's independent loads stands.</summary>
public enum EarningsLoadState
{
    /// <summary>The call has not answered.</summary>
    Loading,

    /// <summary>The call answered with data.</summary>
    Loaded,

    /// <summary>The API has no such record.</summary>
    NotFound,

    /// <summary>The call failed.</summary>
    Failed,
}

/// <summary>A scholarship tick that differs from what is saved, or returns to it.</summary>
public sealed record ScholarshipChange(string BowlerId, string TournamentId, bool IsScholarship);

/// <summary>An expanded row: its load state and, once loaded, the bowler's sources.</summary>
public sealed record OpenBowlerSources(EarningsLoadState State, BowlerYearlyEarningsResponse? Earnings = null)
{
    /// <summary>A row that was just opened and has not answered.</summary>
    public static readonly OpenBowlerSources Loading = new(EarningsLoadState.Loading);
}
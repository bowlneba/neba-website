namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// How a candidate SSN hash compares with what the website stores for that bowler.
/// </summary>
internal enum BowlerSsnMatch
{
    /// <summary>The website stores no SSN for the bowler.</summary>
    None,

    /// <summary>The stored SSN has the same hash.</summary>
    Same,

    /// <summary>The stored SSN has a different hash.</summary>
    Different
}

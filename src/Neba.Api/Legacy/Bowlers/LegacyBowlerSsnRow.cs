using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// A bowler's SSN as the Software stores it (its own encryption). Select it with <see cref="SelectColumns"/> only.
/// </summary>
internal sealed record LegacyBowlerSsnRow(int Id, [property: PrivateData] string? Ssn)
{
    /// <summary>Dapper matches the constructor by name and position, so keep this order.</summary>
    internal const string SelectColumns = """
        Id,
        SSN AS Ssn
        """;

    // A record prints every property; this one must never print the ciphertext.
    public override string ToString() => $"LegacyBowlerSsnRow {{ Id = {Id} }}";
}

using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;

namespace Neba.Api.Tests.Features.Memberships;

/// <summary>Seeding shared by the membership dashboard handler tests.</summary>
internal static class MembershipSeed
{
    private static int _legacyId;

    /// <summary>Adds a membership with the given start, stored as legacy records are: no eligibility rules.</summary>
    internal static Bowler WithMembership(this Bowler bowler, MembershipType type, DateOnly start, DateOnly? end = null)
    {
        var added = bowler.AddLegacyMembership(
            Interlocked.Increment(ref _legacyId), type, 0m, start, end ?? type.CalculateEndDate(start));

        added.IsError.ShouldBeFalse();

        return bowler;
    }
}

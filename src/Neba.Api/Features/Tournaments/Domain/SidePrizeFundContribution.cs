using Neba.Api.Features.Sponsors.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One sponsor's money in a side prize fund.</summary>
public sealed class SidePrizeFundContribution
{
    /// <summary>The line's ID.</summary>
    public required SidePrizeFundContributionId Id { get; init; }
    /// <summary>The sponsor.</summary>
    public required SponsorId SponsorId { get; init; }
    internal Sponsor Sponsor { get; init; } = null!;
    /// <summary>What the sponsor puts in.</summary>
    public decimal Amount { get; private set; }

    internal static SidePrizeFundContribution Create(SidePrizeFundContributionDefinition d)
    {
        var line = new SidePrizeFundContribution { Id = SidePrizeFundContributionId.New(), SponsorId = d.SponsorId };
        line.Set(d.Amount);
        return line;
    }

    internal void Set(decimal amount) => Amount = amount;
}

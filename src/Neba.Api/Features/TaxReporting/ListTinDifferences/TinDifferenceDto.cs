using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.ListTinDifferences;

internal sealed record TinDifferenceDto
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required string Status { get; init; }

    public required IReadOnlyCollection<string> Fields { get; init; }
}

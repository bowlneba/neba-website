using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed record ReturnToSoftwareCommand : ICommand<Updated>
{
    public required BowlerId BowlerId { get; init; }

    public required string Reason { get; init; }

    public required uint Version { get; init; }

    public required string PerformedByName { get; init; }

    /// <summary>Whether the caller entered a two-factor code recently. Needed only for a verified bowler.</summary>
    public required bool HasRecentCode { get; init; }
}
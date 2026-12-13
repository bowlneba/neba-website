using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.VerifyTinManually;

internal sealed record VerifyTinManuallyCommand : ICommand<Updated>
{
    public required BowlerId BowlerId { get; init; }

    public required string Reason { get; init; }

    public required uint Version { get; init; }

    public required string PerformedByName { get; init; }
}

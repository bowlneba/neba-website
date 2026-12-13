using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed record ChangeLegalNameCommand : ICommand<Updated>
{
    public required BowlerId BowlerId { get; init; }

    public required string FirstName { get; init; }

    public string? MiddleName { get; init; }

    public required string LastName { get; init; }

    public NameSuffix? Suffix { get; init; }

    public required string Reason { get; init; }

    public required uint Version { get; init; }

    public required string PerformedByName { get; init; }
}

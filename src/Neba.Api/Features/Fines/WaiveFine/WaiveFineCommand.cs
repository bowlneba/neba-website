using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed record WaiveFineCommand
    : ICommand<Updated>
{
    public required BowlerFineId FineId { get; init; }

    public required uint Version { get; init; }

    public required string Reason { get; init; }
}

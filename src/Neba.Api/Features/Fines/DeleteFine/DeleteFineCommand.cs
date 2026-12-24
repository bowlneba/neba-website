using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.DeleteFine;

internal sealed record DeleteFineCommand
    : ICommand<Deleted>
{
    public required BowlerFineId FineId { get; init; }

    public required uint Version { get; init; }
}

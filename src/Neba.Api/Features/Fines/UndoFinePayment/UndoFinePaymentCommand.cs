using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed record UndoFinePaymentCommand
    : ICommand<Updated>
{
    public required BowlerFineId FineId { get; init; }

    public required uint Version { get; init; }
}

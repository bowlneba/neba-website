using FastEndpoints;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed class UndoFinePaymentRequest
{
    [BindFrom("fineId")]
    public string FineId { get; set; } = string.Empty;

    [BindFrom("version")]
    public uint? Version { get; set; }
}

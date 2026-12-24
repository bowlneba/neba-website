using FastEndpoints;

namespace Neba.Api.Features.Fines.DeleteFine;

internal sealed class DeleteFineRequest
{
    [BindFrom("fineId")]
    public string FineId { get; set; } = string.Empty;

    [BindFrom("version")]
    public uint? Version { get; set; }
}

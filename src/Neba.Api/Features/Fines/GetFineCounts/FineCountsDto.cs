namespace Neba.Api.Features.Fines.GetFineCounts;

internal sealed record FineCountsDto
{
    public required int Unpaid { get; init; }
}

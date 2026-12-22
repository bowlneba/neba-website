using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternRequest
{
    [BindFrom("oilPatternId")]
    public string OilPatternId { get; set; } = string.Empty;
}

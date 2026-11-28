using FastEndpoints;

namespace Neba.Api.Features.Series.RemovePointsListOverride;

internal sealed class RemovePointsListOverrideRequest
{
    [BindFrom("id")]
    public required string Id { get; set; }

    [BindFrom("overrideId")]
    public required string OverrideId { get; set; }

    [BindFrom("version")]
    public int? Version { get; set; }
}

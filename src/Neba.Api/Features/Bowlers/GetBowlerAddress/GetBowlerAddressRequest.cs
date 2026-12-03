using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}

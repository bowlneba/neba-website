using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed record BowlerAddressCountsDto
{
    public required int Unverified { get; init; }

    public required int NoAddress { get; init; }

    public required int CannotBeVerified { get; init; }

    public required int NotSent { get; init; }

    public required int Verified { get; init; }

    public required int All { get; init; }
}

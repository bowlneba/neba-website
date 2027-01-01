using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundsDtoFactory
{
    internal static SidePrizeFundsDto Create(IReadOnlyCollection<SidePrizeFundDto>? funds = null)
        => new(
            true, 1, new DateOnly(2026, 10, 3), new DateOnly(2026, 10, 4), funds ?? [SidePrizeFundDtoFactory.Create()]);
}

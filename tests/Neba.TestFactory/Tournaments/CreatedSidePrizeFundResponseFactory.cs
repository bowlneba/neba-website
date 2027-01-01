using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class CreatedSidePrizeFundResponseFactory
{
    public static CreatedSidePrizeFundResponse Create(string? id = null)
        => new()
        {
            Id = id ?? SidePrizeFundIds.ValidFundId
        };
}

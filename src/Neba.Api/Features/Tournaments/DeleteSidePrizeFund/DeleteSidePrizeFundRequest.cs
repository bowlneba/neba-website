namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed class DeleteSidePrizeFundRequest
{
    public required string TournamentId { get; set; }

    public required string FundId { get; set; }
}

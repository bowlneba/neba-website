using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed class GetTaxPayEntryCountEndpoint(
    IQueryHandler<GetTaxPayEntryCountQuery, TaxPayEntryCountDto> queryHandler)
    : Endpoint<GetTaxPayEntryCountRequest, TaxPayEntryCountResponse>
{
    public override void Configure()
    {
        Get("{year}/pay/entry-count");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxPayEntryCountRequest>>();

        Description(description => description
            .WithName("GetTaxPayEntryCount")
            .WithTags("Admin")
            .Produces<TaxPayEntryCountResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxPayEntryCountRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxPayEntryCountQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxPayEntryCountResponse
        {
            Year = dto.Year,
            TotalEntries = dto.TotalEntries,
            IsFinal = dto.IsFinal,
            Tournaments = [.. dto.Tournaments.Select(tournament => new TaxPayTournamentEntryResponse
            {
                TournamentId = tournament.TournamentId.Value.ToString(),
                Name = tournament.Name,
                EndDate = tournament.EndDate,
                Type = tournament.Type,
                Entries = tournament.Entries,
                Source = tournament.Source,
                Gap = tournament.Gap
            })]
        }, ct);
    }
}

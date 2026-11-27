using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.GetPrizeFund;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed class GetPrizeFundEndpoint(IQueryHandler<GetPrizeFundQuery, ErrorOr<PrizeFundDto>> queryHandler)
    : Endpoint<GetPrizeFundRequest, PrizeFundResponse>
{
    private readonly IQueryHandler<GetPrizeFundQuery, ErrorOr<PrizeFundDto>> _queryHandler = queryHandler;

    public override void Configure()
    {
        Get("{id}/prize-fund");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePayouts.PolicyName);

        Description(description => description
            .WithName("GetPrizeFund")
            .WithTags("Admin")
            .Produces<PrizeFundResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetPrizeFundRequest req, CancellationToken ct)
    {
        var result = await _queryHandler.HandleAsync(new GetPrizeFundQuery { SeriesId = new SeriesId(req.SeriesId) }, ct);

        if (result.IsError)
        {
            // NotFound is the only error the query returns.
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var fund = result.Value;
        var response = new PrizeFundResponse
        {
            Version = fund.Version,
            ExpectedPositionCount = fund.ExpectedPositionCount,
            FinalistCount = fund.FinalistCount,
            Positions = [.. fund.Positions.Select(row => new PrizeFundRowResponse
            {
                Position = row.Position,
                Amount = row.Amount,
                Payout = row.Payout is { } payout
                    ? new SavedPayoutResponse
                    {
                        BowlerId = payout.BowlerId.Value.ToString(),
                        BowlerName = payout.BowlerName,
                        Amount = payout.Amount,
                    }
                    : null,
            })],
        };

        // Stryker disable once Statement
        await Send.OkAsync(response, ct);
    }
}

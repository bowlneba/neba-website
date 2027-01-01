using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Contact;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Sponsors;
using Neba.Api.Messaging;

using PermissionsScope = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Sponsors.GetSponsorDetail;

internal sealed class GetSponsorDetailEndpoint(IQueryHandler<GetSponsorDetailQuery, ErrorOr<SponsorDetailDto>> queryHandler)
    : Endpoint<GetSponsorDetailRequest, SponsorDetailResponse>
{
    private readonly IQueryHandler<GetSponsorDetailQuery, ErrorOr<SponsorDetailDto>> _queryHandler = queryHandler;

    public override void Configure()
    {
        Get("{slug}");
        Group<SponsorsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Sponsors")
            .MapToApiVersion(new ApiVersion(1, 0)));

        AllowAnonymous();

        Description(description => description
            .WithName("GetSponsorDetail")
            .WithTags("Public")
            .Produces<SponsorDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetSponsorDetailRequest req, CancellationToken ct)
    {
        var result = await _queryHandler.HandleAsync(new GetSponsorDetailQuery
        {
            Slug = req.Slug,
            CallerHasSponsorManagementPermission = User.HasAnyPermission(PermissionsScope.SponsorManagementPermissions)
        }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        var response = new SponsorDetailResponse
        {
            Id = dto.Id.Value,
            Name = dto.Name,
            Slug = dto.Slug,
            IsCurrentSponsor = dto.IsCurrentSponsor,
            Priority = dto.Priority,
            Tier = dto.Tier,
            Category = dto.Category,
            LogoUrl = dto.LogoUrl,
            LogoContainer = dto.LogoContainer,
            LogoPath = dto.LogoPath,
            LogoContentType = dto.LogoContentType,
            LogoSizeInBytes = dto.LogoSizeInBytes,
            WebsiteUrl = dto.WebsiteUrl,
            TagPhrase = dto.TagPhrase,
            Description = dto.Description,
            LiveReadText = dto.LiveReadText,
            PromotionalNotes = dto.PromotionalNotes,
            FacebookUrl = dto.FacebookUrl,
            InstagramUrl = dto.InstagramUrl,
            BusinessStreet = dto.BusinessAddress?.Street,
            BusinessUnit = dto.BusinessAddress?.Unit,
            BusinessCity = dto.BusinessAddress?.City,
            BusinessState = dto.BusinessAddress?.Region,
            BusinessPostalCode = dto.BusinessAddress?.PostalCode,
            BusinessCountry = dto.BusinessAddress?.Country,
            BusinessEmailAddress = dto.BusinessEmailAddress,
            PhoneNumbers = [.. dto.PhoneNumbers.Select(p => new PhoneNumberResponse
            {
                PhoneNumberType = p.PhoneNumberType,
                PhoneNumber = p.Number,
            })],
            Contact = dto.Contact is null
                ? null
                : new SponsorContactResponse
                {
                    Name = dto.Contact.Name,
                    Phone = new PhoneNumberResponse
                    {
                        PhoneNumberType = dto.Contact.Phone.PhoneNumberType,
                        PhoneNumber = dto.Contact.Phone.Number
                    },
                    Email = dto.Contact.Email
                },
            TournamentsSponsored = [.. dto.TournamentsSponsored.Select(t => new SponsorDetailTournamentResponse
            {
                TournamentId = t.TournamentId,
                Name = t.Name,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                TitleSponsor = t.TitleSponsor
            })],
            SidePrizeFundsSponsored = [.. dto.SidePrizeFundsSponsored.Select(fund => new SponsorDetailSidePrizeFundResponse
            {
                TournamentId = fund.TournamentId,
                TournamentName = fund.TournamentName,
                StartDate = fund.StartDate,
                EndDate = fund.EndDate,
                FundName = fund.FundName
            })],
        };

        // Stryker disable once Statement
        await Send.OkAsync(response, ct);
    }
}
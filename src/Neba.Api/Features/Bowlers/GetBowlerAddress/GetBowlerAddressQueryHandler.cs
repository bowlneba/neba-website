using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contacts;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressQueryHandler(
    AppDbContext appDbContext,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider)
    : IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>>
{
    public async Task<ErrorOr<BowlerAddressDto>> HandleAsync(
        GetBowlerAddressQuery query, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // A deceased bowler is classified out, so reads as not found. The Software texts are never selected.
        var row = await appDbContext.Bowlers
            .AsNoTracking()
            .Where(bowler => bowler.Id == query.BowlerId)
            .ClassifyAddresses(now)
            .Select(state => new
            {
                state.Bowler.Id,
                state.Bowler.Name,
                state.Bowler.UsbcId,
                state.Bowler.Address,
                state.Bowler.AddressCannotBeVerified,
                state.Bowler.SoftwareAddressStatus,
                state.Bowler.SoftwareAddressStatusAt,
                IsInSoftware = state.Bowler.LegacyId != null,
                state.IsNotSent,
                state.Bowler.Version
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? BowlerErrors.NotFound(query.BowlerId)
            : new BowlerAddressDto
            {
                Id = row.Id,
                Name = row.Name,
                UsbcId = row.UsbcId,
                Address = ToDto(row.Address),
                CannotBeVerified = row.AddressCannotBeVerified,
                SoftwareSendStatus = row.SoftwareAddressStatus?.Name,
                SoftwareSendStatusAt = row.SoftwareAddressStatusAt,
                IsNotSent = row.IsNotSent,
                CanRetrySend = writeBack.IsEnabled
                      && Bowler.IsSoftwareSendRetryable(row.SoftwareAddressStatus, row.SoftwareAddressStatusAt, now),
                IsInSoftware = row.IsInSoftware,
                Version = row.Version
            };
    }

    private static AddressDto? ToDto(Address? address)
        => address is null
            ? null
            : new AddressDto
            {
                Street = address.Street,
                Unit = address.Unit,
                City = address.City,
                Region = address.Region,
                Country = address.Country.Value,
                PostalCode = address.PostalCode,
                Latitude = address.Coordinates?.Latitude,
                Longitude = address.Coordinates?.Longitude
            };
}
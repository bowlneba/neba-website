using ErrorOr;

using Microsoft.EntityFrameworkCore;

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

        if (row is null)
        {
            return BowlerErrors.NotFound(query.BowlerId);
        }

        return new BowlerAddressDto
        {
            Id = row.Id,
            Name = row.Name,
            UsbcId = row.UsbcId,
            Address = row.Address is null
                ? null
                : new AddressDto
                {
                    Street = row.Address.Street,
                    Unit = row.Address.Unit,
                    City = row.Address.City,
                    Region = row.Address.Region,
                    Country = row.Address.Country.Value,
                    PostalCode = row.Address.PostalCode,
                    Latitude = row.Address.Coordinates?.Latitude,
                    Longitude = row.Address.Coordinates?.Longitude
                },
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
}

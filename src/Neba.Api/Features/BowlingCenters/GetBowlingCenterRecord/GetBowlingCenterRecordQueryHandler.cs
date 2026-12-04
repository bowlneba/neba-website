using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetBowlingCenterRecordQuery, ErrorOr<BowlingCenterRecordDto>>
{
    public async Task<ErrorOr<BowlingCenterRecordDto>> HandleAsync(
        GetBowlingCenterRecordQuery query, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = query.CertificationNumber };

        var record = await appDbContext.BowlingCenters
            .AsNoTracking()
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(center => center.CertificationNumber == certificationNumber)
            .Select(center => new BowlingCenterRecordDto
            {
                CertificationNumber = center.CertificationNumber.Value,
                Name = center.Name,
                Status = center.Status.Name,
                Address = new AddressDto
                {
                    Street = center.Address.Street,
                    Unit = center.Address.Unit,
                    City = center.Address.City,
                    Region = center.Address.Region,
                    Country = center.Address.Country.Value,
                    PostalCode = center.Address.PostalCode,
                    Latitude = center.Address.Coordinates!.Latitude,
                    Longitude = center.Address.Coordinates.Longitude
                },
                PhoneNumbers = center.PhoneNumbers.Select(phoneNumber => new PhoneNumberDto
                {
                    PhoneNumberType = phoneNumber.Type.Name,
                    Number = phoneNumber.ToCanonical()
                }).ToList(),
                EmailAddress = center.EmailAddress != null ? center.EmailAddress.Value : null,
                Website = center.Website,
                LaneRanges = center.Lanes.Ranges
                    .OrderBy(range => range.StartLane)
                    .Select(range => new BowlingCenterRecordLaneRangeDto
                    {
                        StartLane = range.StartLane,
                        EndLane = range.EndLane,
                        PinFallType = range.PinFallType.Name
                    }).ToList(),
                Version = center.Version
            })
            .SingleOrDefaultAsync(cancellationToken);

        return record switch
        {
            null => BowlingCenterErrors.NotFound(query.CertificationNumber),
            _ => record,
        };
    }
}
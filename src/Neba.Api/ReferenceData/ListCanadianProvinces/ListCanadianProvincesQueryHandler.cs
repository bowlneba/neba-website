using Neba.Api.Contacts.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesQueryHandler
    : IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>
{
    public Task<IReadOnlyCollection<CanadianProvinceDto>> HandleAsync(
        ListCanadianProvincesQuery query, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyCollection<CanadianProvinceDto>>(
            [.. CanadianProvince.List.Select(province => new CanadianProvinceDto { Name = province.Name, Code = province.Value })]);
}

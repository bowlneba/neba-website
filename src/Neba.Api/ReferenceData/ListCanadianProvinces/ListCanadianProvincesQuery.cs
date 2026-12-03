using Neba.Api.Caching;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed record ListCanadianProvincesQuery
    : ICachedQuery<IReadOnlyCollection<CanadianProvinceDto>>
{
    public CacheDescriptor Cache => CacheDescriptors.ReferenceData.CanadianProvinces;

    public TimeSpan Expiry => TimeSpan.FromDays(30);
}

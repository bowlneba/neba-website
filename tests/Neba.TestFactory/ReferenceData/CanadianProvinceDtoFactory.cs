using Neba.Api.Contacts.Domain;
using Neba.Api.ReferenceData.ListCanadianProvinces;

namespace Neba.TestFactory.ReferenceData;

public static class CanadianProvinceDtoFactory
{
    public static CanadianProvinceDto Create(
        string? name = null,
        string? code = null)
        => new()
        {
            Name = name ?? CanadianProvince.Ontario.Name,
            Code = code ?? CanadianProvince.Ontario.Value
        };

    public static IReadOnlyCollection<CanadianProvinceDto> CreateAll()
        => [.. CanadianProvince.List.Select(province => new CanadianProvinceDto { Name = province.Name, Code = province.Value })];
}

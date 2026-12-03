using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.ReferenceData;

namespace Neba.TestFactory.ReferenceData;

public static class CanadianProvinceResponseFactory
{
    public static CanadianProvinceResponse Create(
        string? name = null,
        string? code = null)
        => new()
        {
            Name = name ?? CanadianProvince.Ontario.Name,
            Code = code ?? CanadianProvince.Ontario.Value
        };

    public static IReadOnlyCollection<CanadianProvinceResponse> CreateAll()
        => [.. CanadianProvince.List.Select(province => new CanadianProvinceResponse { Name = province.Name, Code = province.Value })];
}

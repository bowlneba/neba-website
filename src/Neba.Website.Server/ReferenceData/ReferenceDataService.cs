using ErrorOr;

using Microsoft.Extensions.Caching.Memory;

using Neba.Api.Contracts.ReferenceData;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.ReferenceData;

internal sealed class ReferenceDataService(
    ApiExecutor executor,
    IReferenceDataApi referenceDataApi,
    IMemoryCache cache) : IReferenceDataService
{
    // Cached client-side so page visits don't re-fetch static data; the API's own FusionCache layer only saves a network hop, not the round-trip itself.
    private const string UsStatesCacheKey = "neba:website:reference-data:us-states";
    private const string CanadianProvincesCacheKey = "neba:website:reference-data:canadian-provinces";
    private const string PhoneNumberTypesCacheKey = "neba:website:reference-data:phone-number-types";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    public async Task<ErrorOr<List<UsStateResponse>>> GetUsStatesAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(UsStatesCacheKey, out List<UsStateResponse>? cached) && cached is not null)
        {
            return cached;
        }

        var result = await executor.ExecuteAsync(
            "ReferenceDataApi",
            nameof(GetUsStatesAsync),
            referenceDataApi.ListUsStatesAsync,
            ct);

        if (result.IsError) return result.Errors;

        var states = result.Value.Items.ToList();
        cache.Set(UsStatesCacheKey, states, CacheDuration);

        return states;
    }

    public async Task<ErrorOr<List<CanadianProvinceResponse>>> GetCanadianProvincesAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(CanadianProvincesCacheKey, out List<CanadianProvinceResponse>? cached) && cached is not null)
        {
            return cached;
        }

        var result = await executor.ExecuteAsync(
            "ReferenceDataApi",
            nameof(GetCanadianProvincesAsync),
            referenceDataApi.ListCanadianProvincesAsync,
            ct);

        if (result.IsError) return result.Errors;

        var provinces = result.Value.Items.ToList();
        cache.Set(CanadianProvincesCacheKey, provinces, CacheDuration);

        return provinces;
    }

    public async Task<ErrorOr<List<PhoneNumberTypeResponse>>> GetPhoneNumberTypesAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(PhoneNumberTypesCacheKey, out List<PhoneNumberTypeResponse>? cached) && cached is not null)
        {
            return cached;
        }

        var result = await executor.ExecuteAsync(
            "ReferenceDataApi",
            nameof(GetPhoneNumberTypesAsync),
            referenceDataApi.ListPhoneNumberTypesAsync,
            ct);

        if (result.IsError) return result.Errors;

        var phoneNumberTypes = result.Value.Items.ToList();
        cache.Set(PhoneNumberTypesCacheKey, phoneNumberTypes, CacheDuration);

        return phoneNumberTypes;
    }
}
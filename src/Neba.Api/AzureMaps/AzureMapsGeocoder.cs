using System.Text.Json;
using System.Text.Json.Serialization;

using Azure.Identity;

using ErrorOr;

using Microsoft.Extensions.Options;

using Neba.Api.Geography;

using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsGeocoder(
    HttpClient httpClient,
    IOptions<AzureMapsGeocodingSettings> settings,
    ILogger<AzureMapsGeocoder> logger)
    : IAddressGeocoder
{
    private const int MaxMatches = 5;

    // The leading slash matters: "geocode:batch" alone parses as a URI with the scheme "geocode".
    private static readonly Uri BatchUri = new("/geocode:batch?api-version=2026-01-01", UriKind.Relative);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<ErrorOr<IReadOnlyList<AddressMatch>>> SearchAsync(
        AddressSearch search, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(search);

        if (string.IsNullOrWhiteSpace(settings.Value.AccountId))
        {
            logger.LogAddressLookupNotConfigured();
            return GeocodingErrors.NotAvailable;
        }

        var request = new GeocodeBatchRequest(
        [
            new GeocodeBatchRequestItem(
                search.Street,
                NullIfBlank(search.City),
                search.Region,
                NullIfBlank(search.PostalCode),
                search.Country.Value,
                MaxMatches)
        ]);

        try
        {
            using var response = await httpClient.PostAsJsonAsync(BatchUri, request, SerializerOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogAddressLookupRefused((int)response.StatusCode);
                return GeocodingErrors.NotAvailable;
            }

            var body = await response.Content.ReadFromJsonAsync<GeocodeBatchResponse>(SerializerOptions, cancellationToken);

            if (body?.BatchItems is not [var item, ..])
            {
                logger.LogAddressLookupEmptyResponse();
                return GeocodingErrors.NotAvailable;
            }

            if (item.Error is { } error)
            {
                logger.LogAddressLookupItemFailed(error.Code);
                return GeocodingErrors.NotAvailable;
            }

            IReadOnlyList<AddressMatch> matches = [.. (item.Features ?? []).Select(ToMatch).OfType<AddressMatch>()];

            return matches.ToErrorOr();
        }
        catch (Exception exception) when (IsUnavailable(exception, cancellationToken))
        {
            // The type only: exception text could quote the request or response.
            logger.LogAddressLookupFailed(exception.GetType().Name);
            return GeocodingErrors.NotAvailable;
        }
    }

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken)
        => exception is HttpRequestException
            or TimeoutRejectedException
            or BrokenCircuitException
            or AuthenticationFailedException
            or JsonException
            or NotSupportedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static AddressMatch? ToMatch(GeocodeFeature feature)
    {
        if (feature.Geometry?.Coordinates is not [var longitude, var latitude, ..]
            || feature.Properties is not { Address: { } address } properties)
        {
            return null;
        }

        var coordinates = Coordinates.Create(latitude, longitude);
        var region = address.AdminDistricts is [var district, ..] ? district.ShortName ?? string.Empty : string.Empty;

        return coordinates.IsError
            ? null
            : new AddressMatch
            {
                FormattedAddress = address.FormattedAddress ?? string.Empty,
                Street = NullIfBlank(address.AddressLine) ?? $"{address.StreetNumber} {address.StreetName}".Trim(),
                City = address.Locality ?? string.Empty,
                Region = region,
                PostalCode = address.PostalCode ?? string.Empty,
                CountryCode = address.CountryRegion?.Iso ?? string.Empty,
                Coordinates = coordinates.Value,
                Confidence = properties.Confidence ?? string.Empty,
                MatchCodes = [.. properties.MatchCodes ?? []],
                Type = properties.Type ?? string.Empty
            };
    }

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;
}

internal static partial class AzureMapsGeocoderLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Address lookup is not configured: no Azure Maps account ID.")]
    public static partial void LogAddressLookupNotConfigured(this ILogger<AzureMapsGeocoder> logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup was refused with status {StatusCode}.")]
    public static partial void LogAddressLookupRefused(this ILogger<AzureMapsGeocoder> logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup returned no batch item.")]
    public static partial void LogAddressLookupEmptyResponse(this ILogger<AzureMapsGeocoder> logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Address lookup item failed with code {ErrorCode}.")]
    public static partial void LogAddressLookupItemFailed(this ILogger<AzureMapsGeocoder> logger, string? errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup failed ({ExceptionType}).")]
    public static partial void LogAddressLookupFailed(this ILogger<AzureMapsGeocoder> logger, string exceptionType);
}
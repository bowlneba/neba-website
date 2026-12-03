using System.Text.Json.Serialization;

namespace Neba.Api.AzureMaps;

// The parts of POST geocode:batch (api-version 2026-01-01) this app reads and writes. The error message is left out
// on purpose, so it can never be logged.
internal sealed record GeocodeBatchRequest(IReadOnlyList<GeocodeBatchRequestItem> BatchItems);

internal sealed record GeocodeBatchRequestItem(
    string AddressLine,
    string? Locality,
    string AdminDistrict,
    string? PostalCode,
    string CountryRegion,
    int Top);

internal sealed record GeocodeBatchResponse(IReadOnlyList<GeocodeBatchResponseItem>? BatchItems);

internal sealed record GeocodeBatchResponseItem(IReadOnlyList<GeocodeFeature>? Features, GeocodeError? Error);

internal sealed record GeocodeError(string? Code);

internal sealed record GeocodeFeature(GeocodeGeometry? Geometry, GeocodeProperties? Properties);

// Longitude first, then latitude.
internal sealed record GeocodeGeometry(IReadOnlyList<double>? Coordinates);

internal sealed record GeocodeProperties(
    string? Confidence,
    IReadOnlyList<string>? MatchCodes,
    string? Type,
    GeocodeAddress? Address);

internal sealed record GeocodeAddress(
    string? AddressLine,
    string? StreetNumber,
    string? StreetName,
    string? Locality,
    string? PostalCode,
    IReadOnlyList<GeocodeAdminDistrict>? AdminDistricts,
    GeocodeCountryRegion? CountryRegion,
    string? FormattedAddress);

internal sealed record GeocodeAdminDistrict(string? ShortName);

internal sealed record GeocodeCountryRegion([property: JsonPropertyName("ISO")] string? Iso);

using System.Globalization;
using System.Text.Json;

namespace Neba.Api.Tests.AzureMaps;

// Bodies shaped like POST geocode:batch (api-version 2026-01-01), as read from the live service on 2026-12-03.
internal static class GeocodeResponses
{
    public static string Batch(params string[] features)
        => "{\"batchItems\":[{\"type\":\"FeatureCollection\",\"features\":[" + string.Join(",", features)
            + "]}],\"summary\":{\"successfulRequests\":1,\"totalRequests\":1}}";

    public static string Feature(
        string? addressLine = "123 Main St",
        string? streetNumber = "123",
        string? streetName = "Main St",
        string? locality = "Hartford",
        string region = "CT",
        string postalCode = "06103",
        string country = "US",
        string type = "Address",
        string confidence = "High",
        string matchCode = "Good",
        double longitude = -72.6851,
        double latitude = 41.7637)
    {
        var address = new Dictionary<string, object?>
        {
            ["addressLine"] = addressLine,
            ["streetNumber"] = streetNumber,
            ["streetName"] = streetName,
            ["locality"] = locality,
            ["postalCode"] = postalCode,
            ["adminDistricts"] = new[] { new { shortName = region }, new { shortName = "Second District" } },
            ["countryRegion"] = new Dictionary<string, string> { ["name"] = "Country", ["ISO"] = country },
            ["formattedAddress"] = string.Format(CultureInfo.InvariantCulture, "{0}, {1}, {2} {3}", addressLine, locality, region, postalCode)
        };

        return JsonSerializer.Serialize(new
        {
            type = "Feature",
            geometry = new { type = "Point", coordinates = new[] { longitude, latitude } },
            properties = new { type, confidence, matchCodes = new[] { matchCode }, address }
        });
    }

    public static string ItemError(string code, string message)
        => JsonSerializer.Serialize(new { batchItems = new[] { new { error = new { code, message } } } });
}

using System.Net;
using System.Text.Json;

using Azure.Core;
using Azure.Identity;

using ErrorOr;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.AzureMaps;
using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Geography;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.AzureMaps;

// There is no Azure Maps emulator, so this client is tested against a stub handler instead of a container, as Key
// Vault is.
[UnitTest]
[Component("AzureMaps")]
public sealed class AzureMapsGeocoderTests : IDisposable
{
    private const string AccountId = "maps-account-id";

    private readonly StubHttpMessageHandler _handler = new();
    private readonly FakeLogger<AzureMapsGeocoder> _logger = new();
    private readonly List<HttpClient> _clients = [];

    public void Dispose()
    {
        _clients.ForEach(client => client.Dispose());
        _handler.Dispose();
    }

    private AzureMapsGeocoder CreateGeocoder(
        string accountId = AccountId, HttpMessageHandler? pipeline = null, TimeSpan? timeout = null)
    {
        var client = new HttpClient(pipeline ?? _handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://atlas.microsoft.com/")
        };

        if (timeout is { } limit)
        {
            client.Timeout = limit;
        }

        _clients.Add(client);

        return new AzureMapsGeocoder(client, Options.Create(new AzureMapsGeocodingSettings { AccountId = accountId }), _logger);
    }

    private Task<ErrorOr<IReadOnlyList<AddressMatch>>> SearchAsync(AzureMapsGeocoder? geocoder = null)
        => (geocoder ?? CreateGeocoder()).SearchAsync(AddressSearchFactory.Create(), TestContext.Current.CancellationToken);

    // No address, map error message or parser text may reach a log, and no exception object either.
    private void AssertLogsHoldNoDetails()
    {
        var records = _logger.Collector.GetSnapshot();
        records.ShouldNotBeEmpty();
        records.ShouldAllBe(record => record.Exception == null);

        foreach (var text in new[] { "Main", "Hartford", "06103", "secret", "BytePosition" })
        {
            records.ShouldAllBe(record => !record.Message.Contains(text, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact(DisplayName = "SearchAsync should post the address in the body to geocode:batch, never in the URL")]
    public async Task SearchAsync_ShouldPostAddressInBody()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch());

        // Act
        await SearchAsync();

        // Assert
        var request = _handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.Uri!.AbsoluteUri.ShouldBe("https://atlas.microsoft.com/geocode:batch?api-version=2026-01-01");
        using var body = JsonDocument.Parse(request.Body!);
        var item = body.RootElement.GetProperty("batchItems").EnumerateArray().ShouldHaveSingleItem();
        item.GetProperty("addressLine").GetString().ShouldBe("123 Main St");
        item.GetProperty("locality").GetString().ShouldBe("Hartford");
        item.GetProperty("adminDistrict").GetString().ShouldBe("CT");
        item.GetProperty("postalCode").GetString().ShouldBe("06103");
        item.GetProperty("countryRegion").GetString().ShouldBe("US");
        item.GetProperty("top").GetInt32().ShouldBe(5);
        item.TryGetProperty("query", out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "SearchAsync should leave a blank city and postal code out of the request")]
    public async Task SearchAsync_ShouldOmitBlankParts()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch());

        // Act
        await CreateGeocoder().SearchAsync(
            AddressSearchFactory.Create(city: " ", postalCode: string.Empty), TestContext.Current.CancellationToken);

        // Assert
        using var body = JsonDocument.Parse(_handler.Requests.ShouldHaveSingleItem().Body!);
        var item = body.RootElement.GetProperty("batchItems")[0];
        item.TryGetProperty("locality", out _).ShouldBeFalse();
        item.TryGetProperty("postalCode", out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "SearchAsync should map a street address and swap longitude and latitude")]
    public async Task SearchAsync_ShouldMapMatch()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch(GeocodeResponses.Feature()));

        // Act
        var result = await SearchAsync();

        // Assert
        var match = result.Value.ShouldHaveSingleItem();
        match.Street.ShouldBe("123 Main St");
        match.City.ShouldBe("Hartford");
        match.Region.ShouldBe("CT");
        match.PostalCode.ShouldBe("06103");
        match.CountryCode.ShouldBe("US");
        match.FormattedAddress.ShouldBe("123 Main St, Hartford, CT 06103");
        match.Confidence.ShouldBe("High");
        match.Coordinates.Latitude.ShouldBe(41.7637);
        match.Coordinates.Longitude.ShouldBe(-72.6851);
        match.IsPartial.ShouldBeFalse();
        match.CanBeSelected.ShouldBeTrue();
    }

    [Fact(DisplayName = "SearchAsync should build the street from number and name when there is no address line")]
    public async Task SearchAsync_ShouldFallBackToNumberAndName()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch(GeocodeResponses.Feature(addressLine: null)));

        // Act
        var result = await SearchAsync();

        // Assert
        result.Value.ShouldHaveSingleItem().Street.ShouldBe("123 Main St");
    }

    [Theory(DisplayName = "A match should be pickable only when it is a full, valid US or Canadian street address")]
    [InlineData("Address", "Good", "High", "US", "CT", "06103", false, true, TestDisplayName = "US street address")]
    [InlineData("Address", "Good", "High", "CA", "ON", "K1A 0B1", false, true, TestDisplayName = "Canadian street address")]
    [InlineData("Address", "Good", "Low", "US", "CT", "06103", false, true, TestDisplayName = "Low confidence stays pickable")]
    [InlineData("Address", "Ambiguous", "Medium", "US", "CT", "06103", false, true, TestDisplayName = "Ambiguous stays pickable")]
    [InlineData("Address", "UpHierarchy", "High", "US", "CT", "06103", true, false, TestDisplayName = "Partial")]
    [InlineData("PopulatedPlace", "Good", "High", "US", "CT", "06103", false, false, TestDisplayName = "Not a street address")]
    [InlineData("Address", "Good", "High", "MX", "CT", "06103", false, false, TestDisplayName = "Another country")]
    [InlineData("Address", "Good", "High", "US", "ZZ", "06103", false, false, TestDisplayName = "Unknown state")]
    [InlineData("Address", "Good", "High", "US", "CT", "", false, false, TestDisplayName = "No ZIP")]
    public async Task SearchAsync_ShouldApplyPickableRules(
        string type, string matchCode, string confidence, string country, string region, string postalCode,
        bool isPartial, bool canBeSelected)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch(GeocodeResponses.Feature(
            type: type, matchCode: matchCode, confidence: confidence, country: country, region: region, postalCode: postalCode)));

        // Act
        var result = await SearchAsync();

        // Assert
        var match = result.Value.ShouldHaveSingleItem();
        match.IsPartial.ShouldBe(isPartial);
        match.CanBeSelected.ShouldBe(canBeSelected);
    }

    [Theory(DisplayName = "A match too long for the website's columns should not be pickable")]
    [InlineData(101, 8, TestDisplayName = "Street over 100")]
    [InlineData(10, 51, TestDisplayName = "City over 50")]
    public void CanBeSelected_ShouldBeFalse_WhenTooLong(int streetLength, int cityLength)
    {
        // Arrange
        var match = AddressMatchFactory.Create(street: new string('a', streetLength), city: new string('b', cityLength));

        // Act
        var result = match.CanBeSelected;

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "ToAddress should give a pickable match as a website address with coordinates")]
    public void ToAddress_ShouldReturnAddressWithCoordinates()
    {
        // Arrange
        var match = AddressMatchFactory.Create(country: Country.UnitedStates);

        // Act
        var result = match.ToAddress();

        // Assert
        result.Value.Coordinates.ShouldBe(match.Coordinates);
        result.Value.Street.ShouldBe(match.Street);
    }

    [Fact(DisplayName = "SearchAsync should return an empty, available result when there are no features")]
    public async Task SearchAsync_ShouldReturnEmpty_WhenNoFeatures()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch());

        // Act
        var result = await SearchAsync();

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeEmpty();
    }

    [Theory(DisplayName = "SearchAsync should report not available for a refused request")]
    [InlineData(HttpStatusCode.Forbidden, TestDisplayName = "Forbidden")]
    [InlineData(HttpStatusCode.TooManyRequests, TestDisplayName = "Too many requests")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "Server error")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenStatusIsNotSuccess(HttpStatusCode statusCode)
    {
        // Arrange
        _handler.Respond(statusCode, """{"error":{"message":"secret 123 Main St"}}""");

        // Act
        var result = await SearchAsync();

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        AssertLogsHoldNoDetails();
    }

    [Theory(DisplayName = "SearchAsync should report not available for a body it cannot use")]
    [InlineData("secret 123 Main St, not json", TestDisplayName = "Not JSON")]
    [InlineData("""{"batchItems":[]}""", TestDisplayName = "No batch item")]
    [InlineData("null", TestDisplayName = "Null body")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenBodyIsUnusable(string body)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, body);

        // Act
        var result = await SearchAsync();

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        AssertLogsHoldNoDetails();
    }

    [Fact(DisplayName = "SearchAsync should report not available for an item error and log its code only")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenItemFails()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.ItemError("BadArgument", "secret 123 Main St"));

        // Act
        var result = await SearchAsync();

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Message.ShouldContain("BadArgument");
        AssertLogsHoldNoDetails();
    }

    [Fact(DisplayName = "SearchAsync should report not available when the request fails in transit")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenRequestThrows()
    {
        // Arrange
        _handler.Throw(new HttpRequestException("secret 123 Main St"));

        // Act
        var result = await SearchAsync();

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        AssertLogsHoldNoDetails();
    }

    [Fact(DisplayName = "SearchAsync should report not available when the request times out")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenRequestTimesOut()
    {
        // Arrange
        _handler.Hang();

        // Act
        var result = await SearchAsync(CreateGeocoder(timeout: TimeSpan.FromMilliseconds(100)));

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        AssertLogsHoldNoDetails();
    }

    [Fact(DisplayName = "SearchAsync should pass on the caller's own cancellation")]
    public async Task SearchAsync_ShouldThrow_WhenCallerCancels()
    {
        // Arrange
        _handler.Hang();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var geocoder = CreateGeocoder();

        // Act
        var act = () => geocoder.SearchAsync(AddressSearchFactory.Create(), cancellation.Token);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact(DisplayName = "SearchAsync should report not available when no token can be had")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenTokenFails()
    {
        // Arrange
        var credential = new Mock<TokenCredential>(MockBehavior.Strict);
        credential
            .Setup(c => c.GetTokenAsync(It.IsAny<TokenRequestContext>(), It.IsAny<CancellationToken>()))
            .Throws(new AuthenticationFailedException("secret 123 Main St"));
        using var authorization = new AzureMapsAuthorizationHandler(
            credential.Object, Options.Create(new AzureMapsGeocodingSettings { AccountId = AccountId }))
        {
            InnerHandler = _handler
        };

        // Act
        var result = await SearchAsync(CreateGeocoder(pipeline: authorization));

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        _handler.Requests.ShouldBeEmpty();
        AssertLogsHoldNoDetails();
    }

    [Theory(DisplayName = "SearchAsync should report not available and send nothing with no account ID")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    public async Task SearchAsync_ShouldBeUnavailable_WhenNotConfigured(string accountId)
    {
        // Arrange

        // Act
        var result = await SearchAsync(CreateGeocoder(accountId));

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        _handler.Requests.ShouldBeEmpty();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("Address lookup is not configured: no Azure Maps account ID.");
    }

    [Theory(DisplayName = "SearchAsync should leave out a feature it cannot read")]
    [InlineData("""{"properties":{"address":{}}}""", TestDisplayName = "No geometry")]
    [InlineData("""{"geometry":{"coordinates":[-72.6]},"properties":{"address":{}}}""", TestDisplayName = "One coordinate")]
    [InlineData("""{"geometry":{"coordinates":[-72.6,41.7]}}""", TestDisplayName = "No properties")]
    [InlineData("""{"geometry":{"coordinates":[-72.6,41.7]},"properties":{}}""", TestDisplayName = "No address")]
    [InlineData("""{"geometry":{"coordinates":[-72.6,141.7]},"properties":{"address":{}}}""", TestDisplayName = "Latitude out of range")]
    public async Task SearchAsync_ShouldSkipUnreadableFeature(string feature)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, GeocodeResponses.Batch(feature, GeocodeResponses.Feature()));

        // Act
        var result = await SearchAsync();

        // Assert
        result.Value.ShouldHaveSingleItem().Street.ShouldBe("123 Main St");
    }

    [Theory(DisplayName = "SearchAsync should log an unusable answer at the level that fits it")]
    [InlineData(HttpStatusCode.Forbidden, "", LogLevel.Error, "Address lookup was refused with status 403.", TestDisplayName = "Refused")]
    [InlineData(HttpStatusCode.OK, """{"batchItems":[]}""", LogLevel.Error, "Address lookup returned no batch item.", TestDisplayName = "No batch item")]
    [InlineData(HttpStatusCode.OK, """{"batchItems":[{"error":{"code":"BadArgument"}}]}""", LogLevel.Warning, "Address lookup item failed with code BadArgument.", TestDisplayName = "Item error")]
    [InlineData(HttpStatusCode.OK, "null", LogLevel.Error, "Address lookup returned no batch item.", TestDisplayName = "Null body")]
    public async Task SearchAsync_ShouldLogByLevel(HttpStatusCode status, string body, LogLevel level, string message)
    {
        // Arrange
        _handler.Respond(status, body);

        // Act
        await SearchAsync();

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(level);
        record.Message.ShouldBe(message);
    }

    [Fact(DisplayName = "SearchAsync should log a failed request as an error naming only its type")]
    public async Task SearchAsync_ShouldLogFailureType_WhenRequestThrows()
    {
        // Arrange
        _handler.Throw(new HttpRequestException("secret"));

        // Act
        await SearchAsync();

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Message.ShouldBe("Address lookup failed (HttpRequestException).");
    }
}
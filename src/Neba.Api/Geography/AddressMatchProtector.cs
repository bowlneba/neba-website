using System.Security.Cryptography;
using System.Text.Json;

using ErrorOr;

using Microsoft.AspNetCore.DataProtection;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

internal sealed class AddressMatchProtector(
    IDataProtectionProvider dataProtectionProvider,
    TimeProvider timeProvider,
    ILogger<AddressMatchProtector> logger)
    : IAddressMatchProtector
{
    internal const string Purpose = "Neba.Api.Geography.AddressMatch.v1";

    internal static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string Protect(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Coordinates is not { } coordinates)
        {
            throw new ArgumentException("A match must have coordinates.", nameof(address));
        }

        var payload = new Payload(
            address.Street,
            address.City,
            address.Region,
            address.Country.Value,
            address.PostalCode,
            coordinates.Latitude,
            coordinates.Longitude,
            timeProvider.GetUtcNow() + Lifetime);

        return _protector.Protect(JsonSerializer.Serialize(payload));
    }

    public ErrorOr<Address> Unprotect(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return AddressErrors.MatchNotValid;
        }

        Payload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<Payload>(_protector.Unprotect(token));
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException or FormatException)
        {
            // The type only: parser text could quote the payload.
            logger.LogAddressMatchTokenRejected(exception.GetType().Name);
            return AddressErrors.MatchNotValid;
        }

        if (payload is null
            || payload.ExpiresAt <= timeProvider.GetUtcNow()
            || !Country.TryFromValue(payload.Country, out var country))
        {
            return AddressErrors.MatchNotValid;
        }

        var coordinates = Coordinates.Create(payload.Latitude, payload.Longitude);

        if (coordinates.IsError)
        {
            return AddressErrors.MatchNotValid;
        }

        var address = Address.CreateInRegion(
            payload.Street, null, payload.City, country, payload.Region, payload.PostalCode, coordinates.Value);

        return address.IsError ? AddressErrors.MatchNotValid : address;
    }

    private sealed record Payload(
        string Street,
        string City,
        string Region,
        string Country,
        string PostalCode,
        double Latitude,
        double Longitude,
        DateTimeOffset ExpiresAt);
}

internal static partial class AddressMatchProtectorLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "An address match token was rejected ({ExceptionType}).")]
    public static partial void LogAddressMatchTokenRejected(
        this ILogger<AddressMatchProtector> logger, string exceptionType);
}

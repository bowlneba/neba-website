using System.ComponentModel.DataAnnotations;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>One reason a field stops an action.</summary>
public sealed record AddressFieldError(string FieldName, string Message);

/// <summary>
/// The address fields as staff edit them. The Required attributes drive the "(required)" labels; each action checks its
/// own needs, so nothing runs DataAnnotations validation over this model.
/// </summary>
public sealed class AddressFormModel
{
    /// <summary>Country code for the United States.</summary>
    public const string UnitedStates = "US";
    /// <summary>Country code for Canada.</summary>
    public const string Canada = "CA";

    /// <summary>Street line.</summary>
    [Required]
    public string Street { get; set; } = string.Empty;

    /// <summary>Apartment, suite or other unit.</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>City.</summary>
    [Required]
    public string City { get; set; } = string.Empty;

    /// <summary>Country code.</summary>
    [Required]
    public string Country { get; set; } = UnitedStates;

    /// <summary>State or province code.</summary>
    [Required]
    public string Region { get; set; } = string.Empty;

    /// <summary>ZIP or postal code.</summary>
    [Required]
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>The trimmed unit, or null when blank.</summary>
    public string? UnitOrNull => string.IsNullOrWhiteSpace(Unit) ? null : Unit.Trim();

    /// <summary>Fills the form with a bowler's address.</summary>
    public static AddressFormModel From(BowlerAddressResponse bowler)
    {
        ArgumentNullException.ThrowIfNull(bowler);

        return new()
        {
            Street = bowler.Street ?? string.Empty,
            Unit = bowler.Unit ?? string.Empty,
            City = bowler.City ?? string.Empty,
            Country = bowler.Country ?? UnitedStates,
            Region = bowler.Region ?? string.Empty,
            PostalCode = bowler.PostalCode ?? string.Empty,
        };
    }

    /// <summary>Fills the form with a bowling center's address.</summary>
    public static AddressFormModel From(BowlingCenterRecordResponse center)
    {
        ArgumentNullException.ThrowIfNull(center);

        return new()
        {
            Street = center.Street,
            Unit = center.Unit ?? string.Empty,
            City = center.City,
            Country = UnitedStates,
            Region = center.Region,
            PostalCode = center.PostalCode,
        };
    }

    /// <summary>A separate form with the same values.</summary>
    public AddressFormModel Copy() => (AddressFormModel)MemberwiseClone();

    /// <summary>Every field is exactly the same. Drives dirty tracking.</summary>
    public bool Matches(AddressFormModel other) => Compare(other, value => value, StringComparison.Ordinal);

    /// <summary>The same address as the API compares it: outer spaces and case ignored.</summary>
    public bool HasSameAddressText(AddressFormModel other)
        => Compare(other, value => value.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>What stops a lookup.</summary>
    public IReadOnlyList<AddressFieldError> ValidateForLookUp()
    {
        List<AddressFieldError> errors = [];
        Need(errors, Street, nameof(Street), "Enter a street.");
        Need(errors, Region, nameof(Region), "Choose a state or province.");

        if (string.IsNullOrWhiteSpace(City) && string.IsNullOrWhiteSpace(PostalCode))
        {
            errors.Add(new(nameof(City), "Enter a city, or a ZIP or postal code."));
        }

        return errors;
    }

    /// <summary>What stops saving the typed text.</summary>
    public IReadOnlyList<AddressFieldError> ValidateForKeepTyped()
    {
        List<AddressFieldError> errors = [];
        Need(errors, Street, nameof(Street), "Enter a street.");
        Need(errors, City, nameof(City), "Enter a city.");
        Need(errors, Region, nameof(Region), "Choose a state or province.");
        Need(errors, PostalCode, nameof(PostalCode), "Enter a ZIP or postal code.");

        return errors;
    }

    /// <summary>The lookup for these fields.</summary>
    public LookUpAddressRequest ToLookUpRequest()
        => new()
        {
            Street = Street.Trim(),
            Unit = UnitOrNull,
            City = string.IsNullOrWhiteSpace(City) ? null : City.Trim(),
            Region = Region,
            PostalCode = string.IsNullOrWhiteSpace(PostalCode) ? null : PostalCode.Trim(),
            Country = Country,
        };

    /// <summary>The typed address to save.</summary>
    public TypedAddressInput ToTypedInput()
        => new()
        {
            Street = Street.Trim(),
            City = City.Trim(),
            Region = Region,
            Country = Country,
            PostalCode = PostalCode.Trim(),
        };

    private bool Compare(AddressFormModel other, Func<string, string> clean, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(other);

        return string.Equals(clean(Street), clean(other.Street), comparison)
            && string.Equals(clean(Unit), clean(other.Unit), comparison)
            && string.Equals(clean(City), clean(other.City), comparison)
            && string.Equals(clean(Country), clean(other.Country), comparison)
            && string.Equals(clean(Region), clean(other.Region), comparison)
            && string.Equals(clean(PostalCode), clean(other.PostalCode), comparison);
    }

    private static void Need(List<AddressFieldError> errors, string value, string field, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new(field, message));
        }
    }
}

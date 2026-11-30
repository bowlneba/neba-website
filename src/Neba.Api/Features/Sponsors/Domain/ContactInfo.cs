using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Features.Sponsors.Domain;

/// <summary>
/// Represents the contact information for a sponsor.
/// </summary>
public sealed record ContactInfo
{
    /// <summary>
    /// The name of the contact person.
    /// </summary>
    [PersonalData]
    public required string Name { get; init; }

    /// <summary>
    /// The phone number of the contact person.
    /// </summary>
    [PersonalData]
    public required PhoneNumber Phone { get; init; }

    /// <summary>
    /// The email address of the contact person.
    /// </summary>
    [PersonalData]
    public required EmailAddress Email { get; init; }
}
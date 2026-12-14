using System.ComponentModel.DataAnnotations;

namespace Neba.Website.Server.Management.TaxReporting.TinMatching;

/// <summary>A bowler's legal name, nickname and why they changed.</summary>
public sealed class LegalNameFormModel : ReasonFormModel
{
    /// <summary>First name.</summary>
    [Required(ErrorMessage = "A first name is required.")]
    [MaxLength(31, ErrorMessage = "The first name must be 31 characters or fewer.")]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Middle name.</summary>
    [MaxLength(31, ErrorMessage = "The middle name must be 31 characters or fewer.")]
    public string? MiddleName { get; set; }

    /// <summary>Last name.</summary>
    [Required(ErrorMessage = "A last name is required.")]
    [MaxLength(63, ErrorMessage = "The last name must be 63 characters or fewer.")]
    public string LastName { get; set; } = string.Empty;

    /// <summary>Suffix, such as "Jr.".</summary>
    public string? Suffix { get; set; }

    /// <summary>The name the bowler goes by.</summary>
    [MaxLength(31, ErrorMessage = "The nickname must be 31 characters or fewer.")]
    public string? Nickname { get; set; }
}
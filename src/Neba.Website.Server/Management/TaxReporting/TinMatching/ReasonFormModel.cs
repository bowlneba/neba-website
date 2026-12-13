using System.ComponentModel.DataAnnotations;

namespace Neba.Website.Server.Management.TaxReporting.TinMatching;

/// <summary>The reason every manual action takes.</summary>
public class ReasonFormModel
{
    /// <summary>Why the person is doing this.</summary>
    [Required(ErrorMessage = "A reason is required.")]
    [MaxLength(500, ErrorMessage = "The reason must be 500 characters or fewer.")]
    public string Reason { get; set; } = string.Empty;
}

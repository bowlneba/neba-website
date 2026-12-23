using System.ComponentModel.DataAnnotations;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.Website.Server.Tournaments;

/// <summary>The oil pattern fields as typed.</summary>
public sealed class OilPatternFormModel
{
    /// <summary>The pattern's name.</summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(63, ErrorMessage = "Name must be 63 characters or fewer.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>The Kegel ID or Kegel library link; blank when there is none.</summary>
    [KegelId]
    public string? KegelId { get; set; }

    /// <summary>The distance in feet.</summary>
    [Required(ErrorMessage = "Distance is required.")]
    [Range(1, 60, ErrorMessage = "Distance must be 1 to 60 feet.")]
    public int? Length { get; set; }

    /// <summary>The oil volume in mL.</summary>
    [Required(ErrorMessage = "Volume is required.")]
    [Range(typeof(decimal), "0", "100", MinimumIsExclusive = true, MaximumIsExclusive = true,
        ParseLimitsInInvariantCulture = true, ErrorMessage = "Volume must be above 0 and below 100 mL.")]
    [DecimalPlaces(3, ErrorMessage = "Volume allows 3 decimal places.")]
    public decimal? Volume { get; set; }

    /// <summary>The left ratio.</summary>
    [Required(ErrorMessage = "Left ratio is required.")]
    [Range(typeof(decimal), "0", "100", MaximumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Left ratio must be 0 or more and below 100.")]
    [DecimalPlaces(2, ErrorMessage = "Left ratio allows 2 decimal places.")]
    public decimal? LeftRatio { get; set; }

    /// <summary>The right ratio.</summary>
    [Required(ErrorMessage = "Right ratio is required.")]
    [Range(typeof(decimal), "0", "100", MaximumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Right ratio must be 0 or more and below 100.")]
    [DecimalPlaces(2, ErrorMessage = "Right ratio allows 2 decimal places.")]
    public decimal? RightRatio { get; set; }

    /// <summary>Whether anything has been typed.</summary>
    public bool HasEntry
        => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(KegelId)
            || Length is not null || Volume is not null || LeftRatio is not null || RightRatio is not null;

    /// <summary>The fields of a pattern already in the library.</summary>
    public static OilPatternFormModel From(OilPatternRecordResponse record)
    {
        var model = new OilPatternFormModel();
        model.Load(record);

        return model;
    }

    /// <summary>Takes the library's values, keeping the same model so the form on screen stays.</summary>
    public void Load(OilPatternRecordResponse record)
    {
        ArgumentNullException.ThrowIfNull(record);

        Name = record.Name;
        KegelId = record.KegelId?.ToString();
        Length = record.Length;
        Volume = record.Volume;
        LeftRatio = record.LeftRatio;
        RightRatio = record.RightRatio;
    }

    /// <summary>Call only on a valid model.</summary>
    public OilPatternInput ToInput()
        => new()
        {
            Name = Name.Trim(),
            KegelId = KegelId is { } text && KegelPatternLink.TryReadId(text, out var id) ? id : null,
            Length = Length!.Value,
            Volume = Volume!.Value,
            LeftRatio = LeftRatio!.Value,
            RightRatio = RightRatio!.Value,
        };
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class KegelIdAttribute : ValidationAttribute
{
    public KegelIdAttribute()
        : base("Enter the Kegel ID or the pattern's Kegel link, or leave it blank.")
    {
    }

    public override bool IsValid(object? value)
        => value is not string text || string.IsNullOrWhiteSpace(text) || KegelPatternLink.TryReadId(text, out _);
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class DecimalPlacesAttribute(int places) : ValidationAttribute
{
    public int Places { get; } = places;

    public override bool IsValid(object? value)
        => value is not decimal number || decimal.Round(number, Places) == number;
}
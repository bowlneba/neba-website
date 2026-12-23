using System.Globalization;

using Neba.Api.Contracts.OilPatterns.ListOilPatterns;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>The list's state, as its address holds it. A null sort is by name.</summary>
internal sealed record OilPatternListQuery
{
    public const int LengthMin = 28, LengthMax = 58;
    public const decimal RatioMin = 0, RatioMax = 10, VolumeMin = 0, VolumeMax = 50;

    private static readonly string[] SortKeys = ["name", "length", "volume", "ratio", "category"];

    public string? Search { get; init; }
    public int? MinLength { get; init; }
    public int? MaxLength { get; init; }
    public decimal? MinRatio { get; init; }
    public decimal? MaxRatio { get; init; }
    public decimal? MinVolume { get; init; }
    public decimal? MaxVolume { get; init; }
    public string? Sort { get; init; }
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;

    public bool HasFilters
        => Search is not null || MinLength is not null || MaxLength is not null || MinRatio is not null
            || MaxRatio is not null || MinVolume is not null || MaxVolume is not null;

    public static OilPatternListQuery Parse(OilPatternListAddress address)
    {
        var (lengthLow, lengthHigh) = Range(address.MinLength, address.MaxLength, LengthMin, LengthMax);
        var (ratioLow, ratioHigh) = Range(address.MinRatio, address.MaxRatio, RatioMin, RatioMax);
        var (volumeLow, volumeHigh) = Range(address.MinVolume, address.MaxVolume, VolumeMin, VolumeMax);
        var term = address.Search?.Trim();

        return new()
        {
            Search = string.IsNullOrEmpty(term) ? null : term[..Math.Min(term.Length, 63)],
            MinLength = (int?)lengthLow,
            MaxLength = (int?)lengthHigh,
            MinRatio = ratioLow,
            MaxRatio = ratioHigh,
            MinVolume = volumeLow,
            MaxVolume = volumeHigh,
            Sort = address.Sort != "name" && SortKeys.Contains(address.Sort) ? address.Sort : null,
            Descending = address.Desc == "true",
            Page = int.TryParse(address.Page, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 1 ? number : 1,
        };
    }

    /// <summary>Every pattern the filters keep, in the chosen order. Paging is the page's job.</summary>
    public IReadOnlyList<OilPatternSummaryResponse> Apply(IEnumerable<OilPatternSummaryResponse> patterns)
    {
        var kept = patterns.Where(Matches);

        var ordered = Sort switch
        {
            "length" => Order(kept, pattern => pattern.Length),
            "volume" => Order(kept, pattern => pattern.Volume),
            "ratio" => Order(kept, HigherRatio),
            "category" => Order(kept, CategoryRank),
            _ => Descending
                ? kept.OrderByDescending(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase)
                : kept.OrderBy(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase),
        };

        return [.. ordered.ThenBy(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase).ThenBy(pattern => pattern.OilPatternId)];
    }

    private bool Matches(OilPatternSummaryResponse pattern)
        => (Search is null || pattern.Name.Contains(Search, StringComparison.OrdinalIgnoreCase))
            && (MinLength is null || pattern.Length >= MinLength)
            && (MaxLength is null || pattern.Length <= MaxLength)
            && (MinRatio is null || HigherRatio(pattern) >= MinRatio)
            && (MaxRatio is null || HigherRatio(pattern) <= MaxRatio)
            && (MinVolume is null || pattern.Volume >= MinVolume)
            && (MaxVolume is null || pattern.Volume <= MaxVolume);

    private IOrderedEnumerable<OilPatternSummaryResponse> Order<TKey>(
        IEnumerable<OilPatternSummaryResponse> patterns, Func<OilPatternSummaryResponse, TKey> key)
        => Descending ? patterns.OrderByDescending(key) : patterns.OrderBy(key);

    private static decimal HigherRatio(OilPatternSummaryResponse pattern) => Math.Max(pattern.LeftRatio, pattern.RightRatio);

    // Length category, then ratio category, from the names the API computed.
    private static int CategoryRank(OilPatternSummaryResponse pattern)
        => ((pattern.LengthCategory switch { "Short" => 1, "Medium" => 2, _ => 3 }) * 10)
            + (pattern.RatioCategory switch { "Sport" => 1, "Challenge" => 2, _ => 3 });

    public OilPatternListQuery SortedBy(string key)
        => this with
        {
            Sort = key == "name" ? null : key,
            Descending = (Sort ?? "name") == key && !Descending,
            Page = 1,
        };

    public string ToHref()
    {
        (string Name, string? Value)[] parts =
        [
            ("search", Search is null ? null : Uri.EscapeDataString(Search)),
            ("minLength", Text(MinLength)),
            ("maxLength", Text(MaxLength)),
            ("minRatio", Text(MinRatio)),
            ("maxRatio", Text(MaxRatio)),
            ("minVolume", Text(MinVolume)),
            ("maxVolume", Text(MaxVolume)),
            ("sort", Sort),
            ("desc", Descending ? "true" : null),
            ("page", Page > 1 ? Text(Page) : null),
        ];

        var query = string.Join('&', parts.Where(part => part.Value is not null).Select(part => part.Name + "=" + part.Value));

        return query.Length == 0 ? OilPatternsModule.Route : OilPatternsModule.Route + "?" + query;
    }

    private static string? Text(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);

    private static (decimal? Low, decimal? High) Range(string? low, string? high, decimal min, decimal max)
    {
        var from = Read(low, min, max);
        var to = Read(high, min, max);

        if (from > to)
        {
            return (null, null);
        }

        return (from == min ? null : from, to == max ? null : to);
    }

    private static decimal? Read(string? text, decimal min, decimal max)
        => decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, min, max)
            : null;
}
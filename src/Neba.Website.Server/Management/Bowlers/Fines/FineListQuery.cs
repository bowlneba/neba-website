using System.Globalization;

using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Management.Bowlers.Fines;

/// <summary>The list's state, as its address holds it.</summary>
internal sealed record FineListQuery
{
    /// <summary>The first year with fines on the website.</summary>
    private const int FirstYear = 2026;

    public required int CurrentYear { get; init; }

    public required int Year { get; init; }

    /// <summary>One of <see cref="FineStatusValues"/>, or null for all.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;

    /// <summary>Unpaid fines show from every year, so the year does nothing.</summary>
    public bool IsEveryYear => Status == FineStatusValues.Unpaid;

    /// <summary>The years to choose from, newest first.</summary>
    public IEnumerable<int> Years => Enumerable.Range(FirstYear, Math.Max(CurrentYear - FirstYear + 1, 1)).Reverse();

    public static FineListQuery Parse(string? year, string? status, string? page, int currentYear)
    {
        var asked = Number(year);

        return new()
        {
            CurrentYear = currentYear,
            Year = asked >= FirstYear && asked <= currentYear ? asked.Value : currentYear,
            Status = status is FineStatusValues.Unpaid or FineStatusValues.Paid or FineStatusValues.Waived ? status : null,
            Page = Number(page) is { } number && number > 1 ? number : 1,
        };
    }

    /// <summary>The address. Leaves out the current year, All and page 1.</summary>
    public string ToHref()
    {
        List<string> query = [];

        if (Status is not null)
        {
            query.Add("status=" + Status);
        }

        if (Year != CurrentYear)
        {
            query.Add("year=" + Year.ToString(CultureInfo.InvariantCulture));
        }

        if (Page > 1)
        {
            query.Add("page=" + Page.ToString(CultureInfo.InvariantCulture));
        }

        return query.Count == 0 ? FinesModule.Route : FinesModule.Route + "?" + string.Join('&', query);
    }

    private static int? Number(string? text)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}

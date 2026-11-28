namespace Neba.Website.Server.Series;

/// <summary>One position on the Prize Fund page.</summary>
public sealed class PrizeFundRowModel
{
    /// <summary>The Series Position.</summary>
    public required int Position { get; init; }

    /// <summary>What is typed; blank is not set.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The bowler with a saved payout, or null.</summary>
    public string? PaidTo { get; init; }

    /// <summary>The saved payout, or null.</summary>
    public decimal? PaidAmount { get; init; }

    /// <summary>Why the text is not an amount, or null.</summary>
    public string? Error => PayoutAmountText.Error(Text);
}

/// <summary>The Prize Fund page's form.</summary>
public sealed class PrizeFundFormModel
{
    /// <summary>The most positions the API accepts.</summary>
    public const int MaxPosition = 200;

    /// <summary>The rows, in position order.</summary>
    public System.Collections.ObjectModel.Collection<PrizeFundRowModel> Rows { get; } = [];
}

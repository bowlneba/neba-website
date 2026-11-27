namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    private readonly List<SeriesPrize> _prizeFund = [];

    /// <summary>The prize fund.</summary>
    public IReadOnlyCollection<SeriesPrize> PrizeFund
        => _prizeFund.AsReadOnly();

    private readonly List<SeriesPayout> _payouts = [];

    /// <summary>The saved payouts.</summary>
    public IReadOnlyCollection<SeriesPayout> Payouts
        => _payouts.AsReadOnly();

    /// <summary>When the Finale became Official. On the Series because <see cref="Finale"/> is replaced on every edit.</summary>
    public DateTimeOffset? FinaleOfficialAt { get; private set; }
}

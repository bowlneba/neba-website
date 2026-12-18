namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Text typed into one bowler's amount box (an open editor or a starter row).</summary>
public sealed record AmountChange(string BowlerId, string Text);

/// <summary>A bowler paid last year, offered as a blank row. Never carries an amount.</summary>
public sealed record TaxPayStarter(string BowlerId, string Name);

namespace Neba.Website.Server.Series;

/// <summary>What saving a finishing order does.</summary>
public enum FinaleOrderChange
{
    /// <summary>Records an order on a Finale that is not Official.</summary>
    Enter,

    /// <summary>The admin confirmed changing an Official order.</summary>
    ChangeOfficial,
}
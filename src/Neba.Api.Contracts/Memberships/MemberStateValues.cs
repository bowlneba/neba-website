namespace Neba.Api.Contracts.Memberships;

/// <summary>The rows of "where members live".</summary>
public static class MemberStateValues
{
    /// <summary>An address outside New England.</summary>
    public const string Other = "Other";

    /// <summary>No address.</summary>
    public const string Unknown = "Unknown";

    /// <summary>The New England state codes.</summary>
    public static readonly IReadOnlyCollection<string> NewEngland = ["CT", "ME", "MA", "NH", "RI", "VT"];
}

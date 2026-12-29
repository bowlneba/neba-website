namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>Limits on a tournament artifact.</summary>
public static class TournamentArtifactLimits
{
    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 200;

    /// <summary>Largest file, 25 MB.</summary>
    public const long MaxFileBytes = 25 * 1024 * 1024;
}

/// <summary>Values sent on commands. The names match ArtifactCategory.</summary>
public static class ArtifactCategoryValues
{
    /// <summary>Results.</summary>
    public const int Results = 1;

    /// <summary>Financial.</summary>
    public const int Financial = 2;

    /// <summary>USBC.</summary>
    public const int Usbc = 3;
}

/// <summary>Values sent on commands. The names match ArtifactAudience.</summary>
public static class ArtifactAudienceValues
{
    /// <summary>Anyone.</summary>
    public const int Public = 1;

    /// <summary>Staff only.</summary>
    public const int StaffOnly = 2;
}

/// <summary>Category names returned on GETs.</summary>
public static class ArtifactCategoryNames
{
    /// <summary>Results.</summary>
    public const string Results = "Results";

    /// <summary>Financial.</summary>
    public const string Financial = "Financial";

    /// <summary>USBC.</summary>
    public const string Usbc = "USBC";
}

/// <summary>Audience names returned on GETs.</summary>
public static class ArtifactAudienceNames
{
    /// <summary>Anyone.</summary>
    public const string Public = "Public";

    /// <summary>Staff only.</summary>
    public const string StaffOnly = "StaffOnly";
}

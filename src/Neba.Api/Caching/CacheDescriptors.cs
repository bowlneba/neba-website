
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Caching;

#pragma warning disable CA1724 // Nested type name intentionally mirrors domain for API clarity

/// <summary>
/// Centralized factory for cache descriptors. Each method returns a matched
/// key and tag set, preventing key/tag mismatches at the call site.
/// </summary>
/// <remarks>
/// Key format:  neba:{category}:{identifier}[:{qualifier}]
/// Tag format:  neba:{category} (all), neba:{category}:{identifier} (specific)
/// </remarks>
public static class CacheDescriptors
{
    private const string ManagementScope = "management";
    private const string PublicScope = "public";
    private const string AuthenticatedScope = "authenticated";

    /// <summary>
    /// Cache descriptors for bowler data.
    /// </summary>
    public static class Bowlers
    {
        /// <summary>
        /// The tag every cached value that shows bowler data carries.
        /// </summary>
        public const string Tag = "neba:bowlers";

        /// <summary>
        /// Returns a cache descriptor for the titles won by a specific bowler.
        /// </summary>
        /// <param name="bowlerId">
        /// The bowler identifier.
        /// </param>
        /// <returns>
        /// A cache descriptor for the bowler's titles.
        /// </returns>
        public static CacheDescriptor Titles(BowlerId bowlerId)
            => new()
            {
                Key = $"neba:bowlers:{bowlerId}:titles",
                Tags = ["neba", Bowlers.Tag, $"neba:bowlers:{bowlerId}"]
            };
    }

    /// <summary>
    /// Cache descriptors for document content.
    /// </summary>
    public static class Documents
    {
        /// <summary>
        /// Returns a cache descriptor for a document's content, identified by the given document key.
        /// </summary>
        /// <param name="documentKey">
        /// The key of the document.
        /// </param>
        /// <returns>
        /// A cache descriptor for the document's content.
        /// </returns>
        public static CacheDescriptor Content(string documentKey)
            => new()
            {
                Key = $"neba:document:{documentKey}:content",
                Tags = ["neba", "neba:documents", Tag(documentKey)]
            };

        /// <summary>
        /// Returns the tag that groups every cache entry for a single document, for evicting just that document.
        /// </summary>
        /// <param name="documentKey">
        /// The key of the document.
        /// </param>
        /// <returns>
        /// The document's cache tag.
        /// </returns>
        public static string Tag(string documentKey)
            => $"neba:document:{documentKey}";
    }

    /// <summary>
    /// Cache descriptors for bowling center data.
    /// </summary>
    public static class BowlingCenters
    {
        /// <summary>The tag on every cache entry that shows bowling center data.</summary>
        public const string Tag = "neba:bowling-centers";

        /// <summary>
        /// Returns a cache descriptor for the list of bowling centers, with a key and tags that allow for efficient caching and invalidation of bowling center data.
        /// </summary>
        public static CacheDescriptor List
            => new()
            {
                Key = "neba:bowling-centers:list",
                Tags = ["neba", Tag]
            };
    }

    /// <summary>
    /// Cache descriptors for static/rarely-changing reference (lookup) data.
    /// </summary>
    public static class ReferenceData
    {
        /// <summary>
        /// Returns a cache descriptor for the list of US states, with a key and tags that allow for efficient caching and invalidation of reference data.
        /// </summary>
        public static CacheDescriptor UsStates
            => new()
            {
                Key = "neba:reference-data:us-states:list",
                Tags = ["neba", "neba:reference-data"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of Canadian provinces, with a key and tags that allow for efficient caching and invalidation of reference data.
        /// </summary>
        public static CacheDescriptor CanadianProvinces
            => new()
            {
                Key = "neba:reference-data:canadian-provinces:list",
                Tags = ["neba", "neba:reference-data"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of phone number types, with a key and tags that allow for efficient caching and invalidation of reference data.
        /// </summary>
        public static CacheDescriptor PhoneNumberTypes
            => new()
            {
                Key = "neba:reference-data:phone-number-types:list",
                Tags = ["neba", "neba:reference-data"]
            };
    }

    /// <summary>
    /// Cache descriptors for Hall of Fame data.
    /// </summary>
    public static class HallOfFame
    {
        /// <summary>
        /// The tag shared by every cached Hall of Fame inductions entry; remove by it to evict them all.
        /// </summary>
        public const string InductionsTag = "neba:hall-of-fame:inductions";

        /// <summary>
        /// Returns a cache descriptor for the list of Hall of Fame inductions, with a key and tags that allow for efficient caching and invalidation of Hall of Fame data.
        /// </summary>
        public static CacheDescriptor ListInductions
            => new()
            {
                Key = "neba:hall-of-fame:inductions:list",
                Tags = ["neba", "neba:hall-of-fame", InductionsTag]
            };

        /// <summary>
        /// The tag shared by every cached Hall of Fame points entry; remove by it to evict them all.
        /// </summary>
        public const string PointsTag = "neba:hall-of-fame:points";

        // Points read memberships and bowler names; the membership and bowler jobs evict this tag.
        /// <summary>
        /// Returns a cache descriptor for the Hall of Fame points list. It carries the bowlers tag so a membership or name change evicts it.
        /// </summary>
        public static CacheDescriptor ListPoints
            => new()
            {
                Key = "neba:hall-of-fame:points:list",
                Tags = ["neba", "neba:hall-of-fame", PointsTag, Bowlers.Tag]
            };

        /// <summary>
        /// Returns a cache descriptor for one bowler's Hall of Fame points detail. It carries the bowlers tag so a membership or name change evicts it.
        /// </summary>
        public static CacheDescriptor PointsDetail(BowlerId bowlerId)
            => new()
            {
                Key = $"neba:hall-of-fame:points:{bowlerId}",
                Tags = ["neba", "neba:hall-of-fame", PointsTag, Bowlers.Tag, $"neba:bowlers:{bowlerId}"]
            };
    }

    /// <summary>
    /// Cache descriptors for sponsor data.
    /// </summary>
    public static class Sponsors
    {
        /// <summary>
        /// The tag every cached value that shows sponsor data carries.
        /// </summary>
        public const string Tag = "neba:sponsors";

        /// <summary>
        /// Tag for sponsor pages that list tournaments and side prize funds. Cleared by tournament changes, which
        /// must not clear <c>neba:sponsors</c>: every tournament page carries that one.
        /// </summary>
        public const string SponsorshipsTag = "neba:sponsorships";

        /// <summary>
        /// Returns a cache descriptor for the list of active sponsors, with a key and tags that allow for efficient caching and invalidation of sponsor data.
        /// </summary>
        public static CacheDescriptor ListActiveSponsors(bool callerHasSponsorManagementPermission)
            => new()
            {
                Key = $"neba:sponsors:list:scope:{(callerHasSponsorManagementPermission ? ManagementScope : PublicScope)}",
                Tags = ["neba", Tag]
            };

        /// <summary>
        /// Returns a cache descriptor for sponsor detail data identified by the given slug.
        /// </summary>
        /// <param name="slug">
        /// The sponsor slug.
        /// </param>
        /// <param name="callerHasSponsorManagementPermission">
        /// Whether the caller can see a sponsor that isn't the current/active one — kept separate from
        /// the public cache entry, so a management-scoped response is never served to an anonymous caller.
        /// </param>
        /// <returns>
        /// A cache descriptor for sponsor detail data.
        /// </returns>
        public static CacheDescriptor Detail(string slug, bool callerHasSponsorManagementPermission)
            => new()
            {
                Key = $"neba:sponsors:{slug}:detail:scope:{(callerHasSponsorManagementPermission ? ManagementScope : PublicScope)}",
                Tags = ["neba", Tag, SponsorshipsTag, $"neba:sponsors:{slug}"]
            };
    }

    /// <summary>
    /// Cache descriptors for awards data.
    /// </summary>
    public static class Awards
    {
        /// <summary>
        /// Returns a cache descriptor for the list of high block awards, with a key and tags that allow for efficient caching and invalidation of awards data.
        /// </summary>
        public static CacheDescriptor ListHighBlockAwards
            => new()
            {
                Key = "neba:awards:high-block:list",
                Tags = ["neba", "neba:awards", "neba:awards:high-block"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of high average awards, with a key and tags that allow for efficient caching and invalidation of awards data.
        /// </summary>
        public static CacheDescriptor ListHighAverageAwards
            => new()
            {
                Key = "neba:awards:high-average:list",
                Tags = ["neba", "neba:awards", "neba:awards:high-average"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of Bowler of the Year awards, with a key and tags that allow for efficient caching and invalidation of awards data.
        /// </summary>
        public static CacheDescriptor ListBowlerOfTheYearAwards
            => new()
            {
                Key = "neba:awards:bowler-of-the-year:list",
                Tags = ["neba", "neba:awards", "neba:awards:bowler-of-the-year"]
            };
    }

    /// <summary>
    /// Cache descriptors for season data.
    /// </summary>
    public static class Seasons
    {
        /// <summary>
        /// Returns a cache descriptor for the list of seasons, with a key and tags that allow for efficient caching and invalidation of season data.
        /// </summary>
        public static CacheDescriptor List
            => new()
            {
                Key = "neba:seasons:list",
                Tags = ["neba", "neba:seasons"]
            };
    }

    /// <summary>
    /// Cache descriptors for stats data.
    /// </summary>
    public static class Stats
    {
        /// <summary>
        /// The tag carried by every cached stats entry for the given season; evict it when the season's stats change.
        /// </summary>
        /// <param name="seasonId">
        /// The season identifier.
        /// </param>
        /// <returns>
        /// The season's stats cache tag.
        /// </returns>
        public static string SeasonTag(SeasonId seasonId)
            => $"neba:stats:seasons:{seasonId}";

        /// <summary>
        /// Returns a cache descriptor for the list of seasons with stats.
        /// </summary>
        public static CacheDescriptor ListSeasonsWithStats
            => new()
            {
                Key = "neba:stats:seasons:list",
                Tags = ["neba", "neba:stats", "neba:stats:seasons"]
            };

        /// <summary>
        /// Returns a cache descriptor for bowler season stats for the given season.
        /// </summary>
        /// <param name="seasonId">
        /// The season identifier.
        /// </param>
        /// <returns>
        /// A cache descriptor for bowler season stats.
        /// </returns>
        public static CacheDescriptor BowlerSeasonStats(SeasonId seasonId)
            => new()
            {
                Key = $"neba:stats:seasons:{seasonId}:bowlers",
                Tags = ["neba", "neba:stats", "neba:stats:seasons", SeasonTag(seasonId)]
            };

        /// <summary>
        /// Returns a cache descriptor for all BOY race progressions for the given season.
        /// </summary>
        /// <param name="seasonId">
        /// The season identifier.
        /// </param>
        /// <returns>
        /// A cache descriptor for BOY progression data.
        /// </returns>
        public static CacheDescriptor BoyProgressions(SeasonId seasonId)
            => new()
            {
                Key = $"neba:stats:seasons:{seasonId}:boy-progressions",
                Tags = ["neba", "neba:stats", "neba:stats:seasons", SeasonTag(seasonId)]
            };
    }

    /// <summary>
    /// Cache descriptors for news data.
    /// </summary>
    public static class News
    {
        /// <summary>
        /// Returns a cache descriptor for a paginated list of article summaries.
        /// </summary>
        /// <param name="page">
        /// The page number.
        /// </param>
        /// <param name="pageSize">
        /// The number of items per page.
        /// </param>
        /// <param name="callerHasArticleManagementPermission">
        /// Indicates whether the caller has permission to manage articles.
        /// </param>
        /// <returns>
        /// A cache descriptor for the paginated article list.
        /// </returns>
        public static CacheDescriptor ListArticles(int page, int pageSize, bool callerHasArticleManagementPermission)
        => new()
        {
            Key = $"neba:news:articles:list:page:{page}:size:{pageSize}:scope:{(callerHasArticleManagementPermission ? ManagementScope : PublicScope)}",
            Tags = ["neba", "neba:news", "neba:news:articles"]
        };

        /// <summary>
        /// Returns a cache descriptor for a specific news article identified by its slug.
        /// </summary>
        /// <param name="slug">
        /// The article slug.
        /// </param>
        /// <param name="callerHasArticleManagementPermission">
        /// Indicates whether the caller has permission to manage articles.
        /// </param>
        /// <returns>
        /// A cache descriptor for the article detail.
        /// </returns>
        public static CacheDescriptor Article(string slug, bool callerHasArticleManagementPermission)
        => new()
        {
            Key = $"neba:news:{slug}:article:scope:{(callerHasArticleManagementPermission ? ManagementScope : PublicScope)}",
            Tags = ["neba", "neba:news", $"neba:news:{slug}"]
        };
    }

    /// <summary>
    /// Cache descriptors for tournament data.
    /// </summary>
    public static class Tournaments
    {
        /// <summary>
        /// The tag every cached tournament list and detail carries. Clearing it clears them all.
        /// </summary>
        public const string Tag = "neba:tournaments";

        /// <summary>
        /// The tag every cached eligible-bowlers list carries. Each list depends on other tournaments' results,
        /// so the results sync, delete tournament and edit tournament (season change) clear it.
        /// </summary>
        public const string EligibleBowlersTag = "neba:tournaments:eligible-bowlers";

        /// <summary>
        /// Returns a cache descriptor for a logo converted to PNG for the printed score sheet.
        /// </summary>
        /// <param name="container">The logo's storage container.</param>
        /// <param name="path">The logo's path. Every upload gets a new one.</param>
        /// <returns>
        /// A cache descriptor for the converted logo.
        /// </returns>
        public static CacheDescriptor ReportLogo(string container, string path)
            => new()
            {
                Key = $"{Tag}:score-sheet-logo:{container}/{path}",
                Tags = ["neba", Tag]
            };

        private static string ResolveScope(bool callerIsAuthenticated, bool callerHasTournamentManagementPermission, bool callerMaySetLanePattern)
        {
            var scope = callerIsAuthenticated ? AuthenticatedScope : PublicScope;

            if (callerHasTournamentManagementPermission)
            {
                // Renamed when the reveal moved to Set Lane Pattern: entries kept under the plain management name
                // hold patterns these callers may no longer see.
                scope = $"{ManagementScope}-v2";
            }

            // Without this, a person who may not see an unrevealed pattern could be served the copy cached for one who may.
            return callerMaySetLanePattern ? $"{scope}+lane-pattern" : scope;
        }

        /// <summary>
        /// Returns a cache descriptor for the list of tournaments in a given season.
        /// </summary>
        /// <param name="seasonId">
        /// The season identifier.
        /// </param>
        /// <param name="callerIsAuthenticated">
        /// Whether the caller is authenticated — an authenticated caller sees the oil pattern reveal
        /// date/time even before it passes, so this is cached separately from an anonymous response.
        /// </param>
        /// <param name="callerHasTournamentManagementPermission">
        /// Whether the caller holds the tournament management permission, which is cached separately from both
        /// the anonymous and authenticated-but-non-management responses.
        /// </param>
        /// <param name="callerMaySetLanePattern">
        /// Whether the caller sees an oil pattern before its reveal.
        /// </param>
        /// <returns>
        /// A cache descriptor for the tournaments in the season.
        /// </returns>
        public static CacheDescriptor ListForSeason(SeasonId seasonId, bool callerIsAuthenticated, bool callerHasTournamentManagementPermission, bool callerMaySetLanePattern)
            => new()
            {
                Key = $"{Tag}:{seasonId}:list:scope:{ResolveScope(callerIsAuthenticated, callerHasTournamentManagementPermission, callerMaySetLanePattern)}",
                // The bowling centers tag, because it embeds each host center's city and state; the sponsors
                // tag, because it embeds sponsor names and logos.
                Tags = ["neba", Tag, $"{Tag}:{seasonId}", BowlingCenters.Tag, Sponsors.Tag]
            };

        /// <summary>
        /// Returns a cache descriptor for the details of a specific tournament, identified by the given tournament ID.
        /// </summary>
        /// <param name="id">
        /// The tournament identifier.
        /// </param>
        /// <param name="callerIsAuthenticated">
        /// Whether the caller is authenticated — an authenticated caller sees the oil pattern reveal
        /// date/time even before it passes, so this is cached separately from an anonymous response.
        /// </param>
        /// <param name="callerHasTournamentManagementPermission">
        /// Whether the caller holds the tournament management permission, which is cached separately from both
        /// the anonymous and authenticated-but-non-management responses.
        /// </param>
        /// <param name="callerMaySetLanePattern">
        /// Whether the caller sees an oil pattern before its reveal.
        /// </param>
        /// <returns>
        /// A cache descriptor for the tournament details.
        /// </returns>
        public static CacheDescriptor TournamentDetail(TournamentId id, bool callerIsAuthenticated, bool callerHasTournamentManagementPermission, bool callerMaySetLanePattern)
            => new()
            {
                Key = $"{Tag}:{id}:scope:{ResolveScope(callerIsAuthenticated, callerHasTournamentManagementPermission, callerMaySetLanePattern)}",
                // The bowling centers tag, because it embeds the host center's city and state; the bowlers
                // tag, because it embeds the names of winners; the sponsors tag, for sponsor names and logos.
                Tags = ["neba", Tag, $"{Tag}:{id}", BowlingCenters.Tag, Bowlers.Tag, Sponsors.Tag]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of all tournament champions.
        /// </summary>
        public static CacheDescriptor ListChampions
            => new()
            {
                Key = $"{Tag}:champions:list",
                Tags = ["neba", Tag, $"{Tag}:champions"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of active tournament types.
        /// </summary>
        public static CacheDescriptor Types
            => new()
            {
                Key = $"{Tag}:types:list",
                Tags = ["neba", Tag, $"{Tag}:types"]
            };

        /// <summary>
        /// Returns a cache descriptor for the bowlers eligible for an Invitational. Every caller sees the same
        /// data, so the key has no caller scope.
        /// </summary>
        /// <param name="id">The Invitational's tournament identifier.</param>
        public static CacheDescriptor EligibleBowlers(TournamentId id)
            => new()
            {
                Key = $"{Tag}:{id}:eligible-bowlers",
                Tags = ["neba", Tag, $"{Tag}:{id}", EligibleBowlersTag, Bowlers.Tag]
            };
    }

    /// <summary>
    /// Cache descriptors for Series data.
    /// </summary>
    public static class Series
    {
        /// <summary>
        /// The tag every cached Series list, detail and finales list carries. A Series embeds its Stage
        /// tournaments' names, dates and types, so a tournament edit, cancel or truncate clears it too.
        /// </summary>
        public const string Tag = "neba:series";

        /// <summary>
        /// Returns a cache descriptor for the list of every Series. It carries the tournaments tag, which
        /// every Series command clears, and the bowlers tag, because it embeds a champion's name.
        /// </summary>
        public static CacheDescriptor List
            => new()
            {
                Key = "neba:series:list",
                Tags = ["neba", Tournaments.Tag, Bowlers.Tag, Tag]
            };

        /// <summary>
        /// Returns a cache descriptor for the detail of one Series. It carries the tournaments tag, which
        /// every Series command clears, and the bowling centers tag, because it embeds a center's name.
        /// </summary>
        /// <param name="id">The Series identifier.</param>
        public static CacheDescriptor Detail(SeriesId id)
            => new()
            {
                Key = $"neba:series:{id}",
                Tags = ["neba", Tournaments.Tag, BowlingCenters.Tag, Tag, $"{Tag}:{id}"]
            };

        /// <summary>
        /// Returns a cache descriptor for the public advancers of one Series. It carries the tournaments tag, which
        /// every Series command and every Stage status change clears.
        /// </summary>
        /// <param name="id">The Series identifier.</param>
        public static CacheDescriptor Advancers(SeriesId id)
            => new()
            {
                Key = $"neba:series:{id}:advancers",
                Tags = ["neba", Tournaments.Tag, Bowlers.Tag, Tag, $"{Tag}:{id}"]
            };

        /// <summary>
        /// Returns a cache descriptor for the list of Series Finales. It carries the tournaments tag, which
        /// every Series command clears, and the bowling centers tag, because it embeds a center's name.
        /// </summary>
        public static CacheDescriptor ListFinales
            => new()
            {
                Key = "neba:series:finales:list",
                Tags = ["neba", Tournaments.Tag, BowlingCenters.Tag, Tag]
            };
    }

    /// <summary>
    /// Cache descriptors for security data.
    /// </summary>
    public static class Security
    {
        /// <summary>
        /// Returns a cache descriptor for the list of roles with the permissions each grants.
        /// </summary>
        public static CacheDescriptor ListRoles
            => new()
            {
                Key = "neba:security:roles:list",
                Tags = ["neba", "neba:security", "neba:security:roles"]
            };
    }

    /// <summary>
    /// Cache descriptors for oil patterns.
    /// </summary>
    /// <remarks>
    /// Key format:  neba:{category}:{identifier}[:{qualifier}]
    /// Tag format:  neba:{category} (all), neba:{category}:{identifier} (specific)
    /// </remarks>
    public static class OilPatterns
    {
        /// <summary>
        /// Returns a cache descriptor for the list of oil patterns, with a key and tags that allow
        /// for efficient caching and invalidation of oil pattern data.
        /// </summary>
        public static CacheDescriptor List
            => new()
            {
                Key = "neba:oil-patterns:list",
                Tags = ["neba", "neba:oil-patterns"]
            };
    }
}
#pragma warning restore CA1724
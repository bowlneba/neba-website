using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

internal static class BowlerNameSearch
{
    extension(IQueryable<Bowler> bowlers)
    {
        /// <summary>
        /// Bowlers found by "first last" or "nickname last", followed by the suffix if any, with or without the
        /// comma. <paramref name="includeLastFirst"/> also matches "last, first" and "last, nickname", the way
        /// staff lists show names.
        /// </summary>
        public IQueryable<Bowler> WhereNameContains(string text, bool includeLastFirst)
        {
            var pattern = LikePattern.Contains(text);

            return bowlers.Where(bowler =>
                EF.Functions.ILike(
                    bowler.Name.FirstName + " " + bowler.Name.LastName
                    + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(
                    bowler.Name.FirstName + " " + bowler.Name.LastName
                    + (bowler.Name.Suffix == null ? "" : " " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                || (bowler.Name.Nickname != null
                    && (EF.Functions.ILike(
                            bowler.Name.Nickname + " " + bowler.Name.LastName
                            + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                        || EF.Functions.ILike(
                            bowler.Name.Nickname + " " + bowler.Name.LastName
                            + (bowler.Name.Suffix == null ? "" : " " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)))
                || (includeLastFirst
                    && (EF.Functions.ILike(
                            bowler.Name.LastName + ", " + bowler.Name.FirstName, pattern, LikePattern.EscapeCharacter)
                        || (bowler.Name.Nickname != null
                            && EF.Functions.ILike(
                                bowler.Name.LastName + ", " + bowler.Name.Nickname, pattern, LikePattern.EscapeCharacter)))));
        }
    }
}

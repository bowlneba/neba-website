using System.Diagnostics.CodeAnalysis;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

internal static class BowlerNameSearch
{
    private enum NameForms { Spoken, SpokenAndListed }

    extension(IQueryable<Bowler> bowlers)
    {
        /// <summary>
        /// Bowlers found by "first last" or "nickname last", followed by the suffix if any, with or without the comma.
        /// </summary>
        public IQueryable<Bowler> WhereNameContains(string text)
            => bowlers.WhereNameMatches(text, NameForms.Spoken);

        /// <summary>
        /// As <c>WhereNameContains</c>, and also by "last, first" or "last, nickname", followed by ", suffix" if any,
        /// the way staff lists show names.
        /// </summary>
        public IQueryable<Bowler> WhereNameOrListNameContains(string text)
            => bowlers.WhereNameMatches(text, NameForms.SpokenAndListed);

        [SuppressMessage("Critical Code Smell", "S3776:Cognitive Complexity of methods should not be too high",
            Justification = "One expression tree that EF turns into SQL, so its parts cannot move into methods.")]
        private IQueryable<Bowler> WhereNameMatches(string text, NameForms forms)
        {
            var pattern = LikePattern.Contains(text);
            var matchesListName = forms == NameForms.SpokenAndListed;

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
                || (matchesListName
                    && (EF.Functions.ILike(
                            bowler.Name.LastName + ", " + bowler.Name.FirstName
                            + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                        || (bowler.Name.Nickname != null
                            && EF.Functions.ILike(
                                bowler.Name.LastName + ", " + bowler.Name.Nickname
                                + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)))));
        }
    }
}
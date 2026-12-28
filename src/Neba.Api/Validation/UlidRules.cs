using FluentValidation;

namespace Neba.Api.Validation;

internal static class UlidRules
{
    // Generic over the property's type so a string rule stays string, and a string? rule stays string?.
    extension<T, TText>(IRuleBuilder<T, TText> rule)
        where TText : IEnumerable<char>?
    {
        /// <summary>
        /// Requires text that reads as a ULID, so building a typed ID from it cannot throw.
        /// Passes <see langword="null"/>; pair with <c>NotEmpty</c> when the value is required.
        /// </summary>
        public IRuleBuilderOptions<T, TText> MustParseAsUlid()
            => rule.Must(value => value is null || Ulid.TryParse(value.ToString(), out _));
    }
}

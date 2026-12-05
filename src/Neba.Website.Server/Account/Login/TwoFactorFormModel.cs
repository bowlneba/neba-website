namespace Neba.Website.Server.Account.Login;

// The second step of signing in. Properties use `set` because the model is bound via [SupplyParameterFromForm].
// A class and not a record: a record's ToString would print the challenge and the code.
internal sealed class TwoFactorFormModel
{
    public string? UserId { get; set; }

    // Hidden fields carry this and UserId between the steps. It is already an encrypted, five-minute token bound to
    // the user, and the API checks both.
    public string? Challenge { get; set; }

    public string? Code { get; set; }

    public bool IsRecoveryCode { get; set; }

    // Set only when the button that switches between app and recovery code posted the form.
    public string? SwitchTo { get; set; }
}
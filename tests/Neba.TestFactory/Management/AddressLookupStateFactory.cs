using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressLookupStateFactory
{
    public const AddressLookupStatus ValidStatus = AddressLookupStatus.Completed;
    public const string ValidRejectedMessage = "Enter a street.";

    // A new instance each call: the forms treat a new instance as a new answer.
    public static AddressLookupState Create(
        AddressLookupStatus? status = null,
        IReadOnlyCollection<AddressMatchResponse>? matches = null,
        string? message = null)
    {
        var actual = status ?? ValidStatus;

        return new()
        {
            Status = actual,
            Matches = matches ?? (actual == AddressLookupStatus.Completed ? [AddressMatchResponseFactory.Create()] : []),
            Message = message ?? (actual == AddressLookupStatus.Rejected ? ValidRejectedMessage : null)
        };
    }
}

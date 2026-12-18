using System.Text.Json;
using System.Text.Json.Serialization;

namespace Neba.Api.TaxBandits;

// The filing shapes. Sealed classes, never records, so nothing prints a TIN, name or amount.
internal static class TaxBanditsFilingJson
{
    public static readonly JsonSerializerOptions Options = new(TaxBanditsJson.Options)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}

internal sealed class CreateRequest
{
    public required SubmissionManifest SubmissionManifest { get; init; }

    public required ReturnHeader ReturnHeader { get; init; }

    public required IReadOnlyList<ReturnData> ReturnData { get; init; }
}

internal sealed class SubmissionManifest
{
    public required string TaxYear { get; init; }

    public bool IsFederal { get; } = true;

    public bool IsState { get; }

    public bool IsDistribution { get; } = true;

    public required DistributionDetails DistributionDetails { get; init; }

    public bool IsScheduleFiling { get; }
}

internal sealed class DistributionDetails
{
    public required string DistributionType { get; init; }

    public string PostalType { get; } = "USPS_FIRST_CLASS";
}

internal sealed class ReturnHeader
{
    public required PayerBusiness Business { get; init; }
}

internal sealed class PayerBusiness
{
    public required string BusinessId { get; init; }

    public required PayerContact ContactDetails { get; init; }
}

internal sealed class PayerContact
{
    public required string FirstNm { get; init; }

    public required string LastNm { get; init; }

    public required string Phone { get; init; }

    public required string Email { get; init; }
}

internal sealed class ReturnData
{
    public required string SequenceId { get; init; }

    public required ReturnManifest ReturnManifest { get; init; }

    public required ReturnRecipient Recipient { get; init; }

    public MiscFormData? MISCFormData { get; init; }

    public NecFormData? NECFormData { get; init; }
}

internal sealed class ReturnManifest
{
    public bool IsFederal { get; } = true;

    public bool IsState { get; }

    public bool IsDistribution { get; } = true;

    public required DistributionDetails DistributionDetails { get; init; }

    // Never true: it would skip TaxBandits' duplicate check.
    public bool IsForced { get; }
}

internal sealed class ReturnRecipient
{
    public required TinDetails TINDetails { get; init; }

    public required IndividualName IndividualNm { get; init; }

    public required ReturnAddress Address { get; init; }

    public string? Email { get; init; }

    public required string PayeeRef { get; init; }
}

internal sealed class TinDetails
{
    public required string Format { get; init; }

    public required string TINType { get; init; }

    public required string TIN { get; init; }
}

internal sealed class IndividualName
{
    public required string FirstNm { get; init; }

    public required string LastNm { get; init; }

    public string? Suffix { get; init; }
}

internal sealed class ReturnAddress
{
    public required string Address1 { get; init; }

    public string? Address2 { get; init; }

    public required string City { get; init; }

    public required string ProvinceOrState { get; init; }

    public required string ZipCd { get; init; }

    public string Country { get; } = "US";
}

internal sealed class MiscFormData
{
    /// <summary>Box 3.</summary>
    public required decimal OtherIncome { get; init; }
}

internal sealed class NecFormData
{
    /// <summary>Box 1, nonemployee compensation. The name is from the vendor's 2.0.0 docs.</summary>
    public required decimal NEC { get; init; }
}

internal sealed class TokenizeRequest
{
    public required string EncryptedKey { get; init; }

    public required IReadOnlyList<EncryptedTin> EncryptedTINDetails { get; init; }
}

internal sealed class EncryptedTin
{
    public required string SequenceId { get; init; }

    public required string TINType { get; init; }

    public required string EncryptedTIN { get; init; }

    [JsonPropertyName("NONCE")]
    public required string Nonce { get; init; }
}

internal sealed class SubmissionRecordsRequest
{
    public required string SubmissionId { get; init; }

    public required IReadOnlyList<string> RecordIds { get; init; }
}

internal sealed class RecordIdsRequest
{
    public required IReadOnlyList<string> RecordIds { get; init; }
}

internal sealed class ListRequest
{
    public required string TaxYear { get; init; }

    public required IReadOnlyList<string> FormTypes { get; init; }

    public required ListBusiness Business { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }
}

internal sealed class ListBusiness
{
    public required string BusinessId { get; init; }
}

internal sealed class WireError
{
    public string? Id { get; init; }

    /// <summary>The field at fault.</summary>
    public string? Name { get; init; }

    // Read only to spot "not transmitted yet". Never logged, stored or returned.
    public string? Message { get; init; }
}

internal sealed class WireStatus
{
    public string? Status { get; init; }

    public WireError[]? Errors { get; init; }
}

internal sealed class WireDistribution
{
    public WireStatus? PostalStatus { get; init; }

    public WireStatus? OnlineAccessStatus { get; init; }
}

// One record of any reply. Each call fills only some of it. Names, emails and TINs are never read.
internal sealed class WireRecord
{
    public string? SequenceId { get; init; }

    public string? SubmissionId { get; init; }

    public string? RecordId { get; init; }

    public string? PayeeRef { get; init; }

    public string? TINToken { get; init; }

    public WireStatus? FederalStatus { get; init; }

    public WireDistribution? Distribution { get; init; }

    public string? ConsentStatus { get; init; }

    // A string here; the consent reply names it so. Status replies nest theirs under Distribution.
    public string? OnlineAccessStatus { get; init; }

    public string? Info { get; init; }

    public WireError[]? Errors { get; init; }
}

internal sealed class WireReply
{
    public string? SubmissionId { get; init; }

    /// <summary>An array in some replies, and a set of success and error records in others.</summary>
    public JsonElement Form1099Records { get; init; }

    public WireRecord[]? SuccessRecords { get; init; }

    public WireRecord[]? ErrorRecords { get; init; }

    public WireError[]? Errors { get; init; }

    public int TotalPages { get; init; }

    /// <summary>Whether the reply holds a record list at all, empty or not.</summary>
    public bool HasRecordList
        => SuccessRecords is not null || ErrorRecords is not null
            || Form1099Records.ValueKind == JsonValueKind.Array
            || (Form1099Records.ValueKind == JsonValueKind.Object
                && (Form1099Records.TryGetProperty(nameof(SuccessRecords), out _)
                    || Form1099Records.TryGetProperty(nameof(ErrorRecords), out _)));

    /// <summary>Every record, and whether TaxBandits refused it. Throws <see cref="JsonException"/>.</summary>
    public IReadOnlyList<(WireRecord Record, bool Failed)> ReadRecords()
    {
        List<(WireRecord, bool)> records = [];

        Add(SuccessRecords, failed: false);
        Add(ErrorRecords, failed: true);

        if (Form1099Records.ValueKind == JsonValueKind.Array)
        {
            var items = Form1099Records.Deserialize<WireRecord[]>(TaxBanditsFilingJson.Options) ?? [];
            records.AddRange(items.Select(item => (item, item.Errors is { Length: > 0 })));
        }
        else if (Form1099Records.ValueKind == JsonValueKind.Object)
        {
            var set = Form1099Records.Deserialize<WireRecordSet>(TaxBanditsFilingJson.Options);
            Add(set?.SuccessRecords, failed: false);
            Add(set?.ErrorRecords, failed: true);
        }

        return records;

        void Add(WireRecord[]? items, bool failed) => records.AddRange((items ?? []).Select(item => (item, failed)));
    }
}

internal sealed class WireRecordSet
{
    public WireRecord[]? SuccessRecords { get; init; }

    public WireRecord[]? ErrorRecords { get; init; }
}
# NEBA Website - Ubiquitous Language

> **Purpose**: Defines the common vocabulary used throughout the NEBA Website for business domain concepts. These terms are used consistently in code, documentation, and user interfaces to ensure clear communication between developers, stakeholders, and users.

---

## How to Use This Document

**For Everyone**: These are the business concepts and terms we use when discussing the NEBA Website. Whether you're a developer, board member, or user, we all use these same terms to mean the same things.

**For Developers**: Use these exact terms in code (class names, method names), comments, and discussions. When a business person says "document," you should immediately know what they mean.

**For AI Assistants**: Always use these terms as defined here. These are non-negotiable domain concepts.

**Living Document**: As we add new features, we'll add new terms here. This grows with the project.

---

## Content Management

### Document

**Definition**: Content sourced from external document management systems (Google Drive, Microsoft Office 365) that represents organizational policies, rules, and reference material.

**Characteristics**:

- **Source**: Google Drive (Google Docs, Sheets, Slides, etc.)
- **Purpose**: Organizational content (bylaws, rules, policies, reference guides)
- **Format**: Exported as HTML for web display
- **Storage**: Cached in Azure Blob Storage for performance
- **Access Pattern**: Infrequent updates (monthly scheduled syncs), high read volume
- **Lifecycle**: Long-lived, version-controlled by source system

**Examples**:

- NEBA Bylaws
- Tournament Rules
- Officer Handbook
- Tournament Director Guide
- Scoring Guidelines

**In Code**:

- Namespace: `Neba.Api.Features.Documents`
- Interface: `IDocumentsService`
- Models: `DocumentDto`, `DocumentViewModel`

---

### File

**Definition**: Any content stored in Azure Blob Storage. Files are the storage representation of content within NEBA, regardless of origin. A file may be a cached export of a Document (e.g., bylaws HTML from Google Drive), an uploaded artifact (e.g., tournament squad results PDF, scanned recap sheets), or any other binary/text content. Files may or may not be associated with a domain entity (tournament, bowler, bowling center). Each file lives in a container with a path and carries metadata describing its content type and provenance.

**Characteristics**:

- **Storage**: Azure Blob Storage (Azurite locally)
- **Purpose**: Persistent storage for any content — cached documents, uploaded artifacts, generated reports
- **Metadata**: Each file carries key-value metadata (content type, provenance, timestamps)
- **Lifecycle**: Varies by use case — cached documents are refreshed periodically, uploaded artifacts are long-lived

**Examples**:

- Cached bylaws HTML exported from Google Drive
- Tournament squad results PDF
- Scanned recap sheets from tournaments

**In Code**:

- Namespace: `Neba.Api.Features.Storage.Domain`
- Interface: `IFileStorageService`
- Value object: `StoredFile` (domain — the storage address)
- DTO: `FileContent` (application — the retrieved content)

---

### Stored File

**Definition**: A value object that records the storage address of a file written to Azure Blob Storage. Owned by domain entities as a complex property. A Stored File does not carry the file's bytes — it is a reference that can be used to retrieve or serve the file later.

**Characteristics**:

- **Container**: The top-level logical partition in Azure Blob Storage grouping related Files (e.g., `"documents"`). Maps to the Azure Blob Storage container name. Max 63 characters
- **Path**: The blob path within the Container uniquely identifying a File (e.g., `"bylaws"`). May be flat or slash-segmented. Max 1023 characters
- **ContentType**: The MIME type of the file as stored (e.g., `"text/html"`)
- **SizeInBytes**: The size of the stored file in bytes
- **No content**: Does not carry file bytes — use `IFileStorageService.GetFileAsync()` to retrieve content

**In Code**:

- Namespace: `Neba.Api.Features.Storage.Domain`
- Type: `StoredFile` (sealed record, domain value object)
- EF mapping: `StoredFileConfiguration.HasStoredFile()` — maps as EF ComplexProperty on owning entities

---

### Encrypted Value

**Definition**: A value object that holds a sensitive value as an entity stores it: the ciphertext and a keyed hash used to find duplicates. The two are always set together, and neither is the plaintext. [Bowler SSN](#bowler-ssn) holds one.

**Characteristics**:

- **Value**: The ciphertext, readable only by the API with the key named by its type
- **Hash**: HMAC of the plaintext with a secret key; equal plaintexts give equal hashes. Never leaves the API
- **Key**: The data boundary it belongs to (for example `BowlerPii`), fixed by the type

**In Code**:

- Namespace: `Neba.Api.Encryption`
- Type: `EncryptedValue<TKey>` (internal sealed record)
- EF mapping: `EncryptedValueConfiguration.HasEncryptedValue(expression, "ssn")` maps an owned type to `ssn_encrypted` and `ssn_hash`; `.HasUniqueHash()` adds the unique index. See [ADR-0011](adr/0011-envelope-encryption-for-sensitive-values.md)

---

### File Content

**Definition**: The materialized content of a File after it has been read from Azure Blob Storage. Returned by `IFileStorageService.GetFileAsync()`. Carries the file bytes (as a string), the MIME content type, and the metadata stored alongside the blob. Ephemeral — used within a request or handler and not persisted.

**Characteristics**:

- **Content**: The file content as a string (text files as-is; binary as Base64 or equivalent)
- **ContentType**: The MIME type (e.g., `"text/html"`)
- **Metadata**: Key-value pairs stored alongside the blob (e.g., `source_document_id`, `cached_at`)
- Distinct from `StoredFile` — `StoredFile` is the address; `FileContent` is what you receive when you fetch that address

**In Code**:

- Namespace: `Neba.Api.Features.Storage`
- Type: `FileContent` (sealed record, application DTO)

---

### Pending Upload

**Definition**: A staging record marking a File that has been uploaded to Azure Blob Storage before the domain entity it belongs to has been saved. Forms with file inputs (e.g. Article creation) upload each file to blob storage as soon as it's selected, rather than making the user wait for every file to finish uploading before they can submit — the form only carries the resulting `StoredFile` pointers, not the file bytes. A Pending Upload record is removed once its File is claimed by the entity being saved; if the form is abandoned and the File is never claimed, a periodic cleanup job removes both the orphaned blob and its Pending Upload record.

Not a domain entity — it carries no business invariants of its own (any container/path/timestamp is "valid") and does not live in a `Features/*/Domain` namespace. It exists purely to support this upload-before-save UX pattern and the orphan-cleanup job that reconciles it.

**Characteristics**:

- **Container** / **Path**: Identify the staged File, matching a `StoredFile`'s `Container`/`Path` once the File is claimed
- **UploadedAtUtc**: When the File was staged — used by the cleanup job to determine orphan age

**In Code**:

- Namespace: `Neba.Api.Uploads`
- Type: `PendingUpload` (sealed class, system/staging record — not an aggregate or domain entity)
- Cleanup: `CleanupOrphanedUploadsJob` / `CleanupOrphanedUploadsJobHandler`

---

### Document Refresh

**Definition**: The process of synchronizing a Document from its source system (Google Drive) to the application's cache layers.

**Process Flow**:

1. Triggered by scheduled job or manual user action
2. Export document from Google Drive as HTML
3. Process HTML (clean formatting, update links)
4. Upload to Azure Blob Storage (as a File)
5. Invalidate application caches

**Types**:

- **Scheduled Refresh**: Automatic monthly sync (configurable per document)
- **Manual Refresh**: User-triggered via admin interface
- **Force Refresh**: Bypasses all caches and re-exports from source

**Status States**:

- `Retrieving` - Exporting from Google Drive
- `Uploading` - Saving to Azure Blob Storage
- `Completed` - Successfully synced
- `Failed` - Error occurred during sync

**In Code**:

- Command: `RefreshDocumentCacheCommand`
- Job: `SyncHtmlDocumentToStorageJob`
- Event: `DocumentRefreshStatusEvent`

---

## News

### Article

**Definition**: A piece of content authored by NEBA staff and published on the public News page. Articles cover organizational topics such as tournament results, upcoming tournament announcements, lane pattern reveals, and board meeting notices. All articles share the same data shape and are displayed uniformly — there is no sub-classification by topic type.

An Article is only publicly visible when its Publication Status is `Published` **and** its Publish Date is on or before the current date and time. A Published Article with a future Publish Date is scheduled — it becomes visible automatically when that date and time arrives without any further action by staff.

**Properties**:

| Property | Type | Required | Notes |
| --- | --- | --- | --- |
| `Id` | ULID | Yes | System-generated unique identifier |
| `Title` | string | Yes | The heading displayed on the list and detail pages |
| `Slug` | string | Yes | URL-friendly route identifier. Used in `/news/{slug}` |
| `Content` | string | Yes | Rich-text content of the article (HTML), sanitized before persisting. May contain embedded inline images referencing blob URLs |
| `PublicationStatus` | `PublicationStatus` | Yes | Whether the article is a Draft or Published. Defaults to `Draft` |
| `PublishDate` | DateTimeOffset | No | The date and time the article becomes publicly visible. Required when status is `Published` |
| `HeaderImage` | `StoredFile?` | No | Storage address of the article's header image. When absent, the NEBA logo is displayed as a fallback (presentation layer — not a domain concept) |
| `TournamentId` | `TournamentId?` | No | Optional reference to a related Tournament. Enables navigation between the article and the Tournament detail page, and surfaces related articles on the Tournament detail page |
| `AnnouncedAtUtc` | DateTimeOffset? | No | When the article was announced (posted to an outside channel such as Discord). Null until then. Set once and never cleared, so an article is announced at most once |

**Business Rules**:

- An Article is announced at most once: a Published Article that has not been announced is due an announcement after its Publish Date (and after the later of the Publish Date and the save time, when the date has already passed), plus a configured delay. A `Draft` Article is never announced. Articles Published before announcements existed are treated as already announced
- An Article is publicly visible only when `PublicationStatus == Published` and `PublishDate <= UtcNow`
- A `Draft` article is never publicly visible, regardless of `PublishDate`
- `PublishDate` is required regardless of status — there is no rule tying its value to `PublicationStatus`; visibility is a query-time concern, not a creation-time invariant
- Slug must be unique across all Articles
- Slug must not equal a reserved word (currently: `new`), since `/news/new` is the route for the article-creation page rather than an article detail page

**In Code**:

- Namespace: `Neba.Api.Features.News.Domain`
- Type: `Article` (aggregate root)
- Identity type: `ArticleId` (ULID-backed strongly-typed ID)

---

### Publication Status

**Definition**: An enumeration representing whether an Article is publicly visible.

| Value | Meaning |
| --- | --- |
| `Draft` | The article has been saved but is not publicly visible |
| `Published` | The article has been explicitly published and is publicly visible on or after its Publish Date |

> An Article transitions from `Draft` to `Published` through an explicit publish action by staff. There is no automatic promotion based on date alone — a `Draft` article with a past Publish Date remains invisible until explicitly published.

**In Code**:

- Namespace: `Neba.Api.Features.News.Domain`
- Type: `PublicationStatus` (SmartEnum, int-valued)
---

### Draft

**Definition**: The Publication Status of an Article that has been saved but not yet published. A Draft is never publicly visible, regardless of its Publish Date.

---

### Published

**Definition**: The Publication Status of an Article that has been explicitly published by staff. A Published Article is publicly visible when its Publish Date is on or before the current date and time.

---

### Publish Date

**Definition**: The date and time at which a Published Article becomes publicly visible. Set explicitly by staff. May be in the future (scheduled publish) or in the past or present (immediate publish).

**In Code**: `Article.PublishDateUtc` (`DateTimeOffset`)
---

### Slug

**Definition**: A URL-friendly string that uniquely identifies an Article within the `/news` route (e.g., `2025-masters-results`). Used as the path segment in `/news/{slug}`. Slugs are derived automatically from the Article's Title (lowercased, hyphenated) at authoring time, but staff may override the generated value before saving. Must be unique across all Articles and must not equal a reserved word (currently: `new`).

**In Code**: `Article.Slug` (`string`)

---

### Header Image

**Definition**: An optional image displayed prominently at the top of an Article on both the News list page and the Article detail page. Stored as a `StoredFile` reference in Azure Blob Storage. When no Header Image is present, the NEBA logo is displayed as a fallback — this is a presentation-layer convention, not a domain concept.

Uploaded independently of the Article record — staff select the file before the Article is ever saved, so the blob cannot be keyed by `ArticleId`. The upload endpoint stores the file and returns a `StoredFile` pointer immediately; that pointer is carried through the create/update form and only becomes associated with the Article when the Article is saved (the `Article` row simply starts referencing that pointer — the blob itself never moves). A file uploaded this way but never attached to a saved Article is an orphan, swept up by a periodic cleanup job.

Blob path convention: `uploads/news/header/{ulid}-{filename}`

**In Code**: `Article.HeaderImage` (`StoredFile?`)

---

### Article Attachment

**Definition**: A file associated with an Article and stored in Azure Blob Storage. Each Article Attachment has a staff-provided Display Name shown in the attachment list (e.g., `"Finals Bracket"`, `"Final Standings"`). When opened, attachments are served via their blob URL and open in a new browser tab. A download option is also available.

An Article Attachment with `IsInline = true` is also embedded within the Article body. The blob URL referenced in the rich-text body and the `StoredFile` on the attachment record refer to the same file — staff uploads once and inserts inline via the editor.

Like the Header Image, attachments are uploaded independently of the Article record and only become associated with it when the Article is saved — see the Header Image entry above for the upload/orphan-cleanup mechanism, which applies identically here.

**Properties**:

| Property | Type | Required | Notes |
| --- | --- | --- | --- |
| `Id` | ULID | Yes | System-generated unique identifier |
| `ArticleId` | `ArticleId` | Yes | The Article this attachment belongs to |
| `File` | `StoredFile` | Yes | Storage address of the file in Azure Blob Storage |
| `DisplayName` | string | Yes | Staff-provided label shown in the attachment list |
| `IsInline` | bool | Yes | Whether this attachment is also embedded within the Article body. Defaults to `false` |

Blob path convention: `uploads/news/attachments/{ulid}-{filename}`

**In Code**:

- Namespace: `Neba.Api.Features.News.Domain`
- Type: `ArticleAttachment` (entity, owned by `Article`)

---

### Display Name (Article Attachment)

**Definition**: A staff-provided label for an Article Attachment displayed in the attachment list on the Article detail page (e.g., `"Finals Bracket"`, `"Lane Pattern Image"`). Distinct from the underlying filename stored in blob storage.

**In Code**: `ArticleAttachment.DisplayName` (`string`)

---

### Is Inline

**Definition**: A flag on an Article Attachment indicating that the file is also embedded within the Article body (e.g., an image inserted directly into the rich-text content). When `true`, the attachment record and the blob URL baked into the body HTML reference the same file.

**In Code**: `ArticleAttachment.IsInline` (`bool`)

---

## Contact

### Address

**Definition**: The physical postal location of a NEBA entity (bowling center, bowler). Captures street, unit, city, state or province, country, and postal code.

**Characteristics**:

- **Country scope**: US and Canada. Bowling centers are always US; bowlers may be US or Canadian
- **Default country**: US
- **Postal codes**: Normalized on input — dashes and spaces stripped internally (`12345-6789` → `123456789`; `K1A 0B1` → `K1A0B1`)
- **Coordinates**: Optional on Address itself. Whether coordinates are required is determined by the owning entity (e.g., BowlingCenter), not by Address
- **No edge cases in scope**: P.O. boxes, rural routes, and military addresses are not supported

**Fields**:

| Field | Required | Notes |
| --- | --- | --- |
| Street | Yes, except region-only | e.g., `123 Main St` |
| Unit | No | Suite, apt, or lane number |
| City | Yes, except region-only | |
| Region | Yes | `UsState` (US) or `CanadianProvince` (CA) — internal code term, never user-facing |
| Country | Yes | `US` or `CA`; defaults to `US` |
| PostalCode | Yes, except region-only | US: `12345` or `12345-6789`; CA: `A1A 1A1` |
| Coordinates | No | Set only from a picked [Address Match](#address-match), never entered by hand |

**Region-only form**: Only a [Deceased](#deceased) bowler's address holds just a region and country, with street, unit, city, postal code and coordinates empty.

**UI Note**: The `Region` field label renders as **State** when country is US, and **Province** when country is Canada. The term *Region* is an internal code concept and is never shown to users.

**In Code**:

- Namespace: `Neba.Api.Contacts.Domain`
- Type: `Address` (sealed record)
- Related enums: `UsState`, `CanadianProvince` (SmartEnums)

---

### Verified Address

**Definition**: An Address with Coordinates, taken from an [Address Match](#address-match) a staff member picked, or already held with coordinates. An address saved as typed is unverified.

**Business Rule**: Any new address text from the organization management software replaces a verified address with an unverified one.

---

### Address Match

**Definition**: One possible address the map service returns for a lookup. Only a full street address that is a valid US or Canadian address can be picked.

**In Code**: `Neba.Api.Geography.AddressMatch`

---

### Partial Match

**Definition**: An [Address Match](#address-match) where the map service found only part of what was asked, such as the city but not the street. It is shown and cannot be picked.

---

### Can't Be Verified

**Definition**: A staff mark on an unverified bowler address that the map service cannot confirm. It takes the bowler out of the unverified count. A change of that address from the organization management software removes the mark.

**In Code**: `Bowler.AddressCannotBeVerified`

---

### Software Send Status

**Definition**: The state of an outstanding copy of a verified US bowler address to the organization management software: Pending, Failed, Too Long (it does not fit the software's fields) or Changed in Software (the software's address is no longer the one last synced). Nothing outstanding has no status.

**Not Sent**: Failed, Too Long, Changed in Software, or Pending for more than one hour.

**In Code**: `SoftwareAddressStatus`, `Bowler.SoftwareAddressStatus`. Removed at Software sunset.

---

### Phone Number

**Definition**: A contact telephone number associated with a NEBA entity (bowling center or bowler). Phone numbers are North American (NANP) only, consistent with the address scope of the system. Staff refer to this simply as "phone number."

**Characteristics**:

- **Format**: Stored as raw digits only — formatting characters (dashes, parentheses, spaces, dots) are stripped on input. `"(203) 555-1234"` → stored as `"2035551234"`
- **Display format**: `(203) 555-1234` — always rendered in this format on screen
- **Country code**: Always `"1"` (NANP). Non-North American numbers are not in scope
- **Extensions**: Optional digits-only suffix. Applicable to both bowling centers and bowlers (e.g., a work number at a corporate-owned center, or a bowler's work number). Displayed as `ext. 123`
- **No phone on file**: The absent state — used when no phone number has been recorded for a bowler. Never applicable to a bowling center (see Business Rules)
- **History**: Last-write-wins. Phone number changes are not tracked

**Phone Number Types**:

| Type | Description |
| --- | --- |
| Work | The primary publicly listed number (e.g., the number you would find looking up the entity) |
| Home | Residential number — bowlers only |
| Mobile | Cell phone number — bowlers only |
| Fax | Facsimile number |

**Bowling Center Phone Numbers**:

- Phone numbers are stored as a collection; exactly one `Work` number is required (enforced as a domain invariant)
- **Work**: Required. The publicly listed number for the center. May include an extension (e.g., for centers owned by a corporate chain where the main line requires an extension to reach the center directly)
- **Fax**: Optional. May include an extension
- Home and Mobile types are not applicable to bowling centers

**Bowler Phone Numbers**:

- Multiple phone numbers are supported across any combination of types
- No phone number is required — a bowler may have none on file
- Extensions are applicable to work numbers
- "No phone on file" is the correct term when no phone number has been recorded

**Validation**:

- Area code first digit must be 2–9
- N11 codes (211, 311, 411 … 911) are rejected — these are reserved service codes, not valid area codes
- Toll-free numbers (800, 888, 877, 866, 855, 844, 833) are supported — bowling centers may use a corporate toll-free number as their contact number
- Structurally valid format only — no validation beyond format (e.g., no SMS-capability check)

**Business Rule**: A bowling center must always have a work phone number on file.

**In Code**:

- Namespace: `Neba.Api.Contacts.Domain`
- Type: `PhoneNumber` (sealed record)
- Factory: `PhoneNumber.CreateNorthAmerican(number, extension?)`

---

### Email Address

**Definition**: An electronic mail address associated with a NEBA entity (bowling center or bowler). Staff refer to this as "email address" or simply "email."

**Characteristics**:

- **Format**: Stored and displayed as-is — no normalization applied
- **Validation**: Standard email format validation (must contain `@` with a valid structure). Structurally valid format only — no mailbox existence check is performed
- **One per entity**: A single email address is supported per entity. No type distinction (home, work, etc.) is needed
- **No email on file**: The correct term when no email address has been recorded for an entity

**Bowling Center Email**:

- Optional — most centers have one but it is not required

**Bowler Email**:

- Optional — no email address is required
- Email address is a potential future notification channel. Bowler opt-in preference ("receive emails") is a separate concern managed on the Bowler entity, not here

**Business Rule**: No entity is required to have an email address on file.

**In Code**:

- Namespace: `Neba.Api.Contacts.Domain`
- Type: `EmailAddress` (sealed record)

---

## Geography

### Coordinates

**Definition**: A geographic point expressed as latitude and longitude in WGS84 decimal degrees. Coordinates are an internal concept used to enforce the 35-mile rule. They are never labeled or presented to users.

**Characteristics**:

- **Latitude**: −90 to 90
- **Longitude**: −180 to 180
- **Source**: Geocoded via Azure Maps; never entered manually by staff or users
- **Lifecycle**: Set when staff pick an [Address Match](#address-match). An address that changes any other way has none
- **Not user-facing**: The term *Coordinates* does not appear in any UI; it has no public label

**Usage**:

- `BowlingCenter` must always have Coordinates — enforced as an aggregate invariant, not on Address
- `Address` may exist without Coordinates; whether Coordinates are required depends on the owning aggregate
- Used exclusively to calculate distances for the 35-mile rule

**In Code**:

- Namespace: `Neba.Api.Geography`
- Type: `Coordinates` (sealed record)

---

## Bowling Centers

### Certification Number

**Definition**: A numeric identifier issued by the United States Bowling Congress (USBC) to a bowling center whose lanes have been inspected and confirmed to meet USBC standards for sanctioned competition. Certification is tied to the bowling center's physical address. As a USBC requirement, sanctioned competition may only be held at certified bowling centers; NEBA, as a USBC-sanctioned tournament organization, is bound by this requirement.

**Characteristics**:

- **Issuer**: USBC
- **Format**: Numeric only; up to 5 digits (no enforced minimum — values as short as 2 digits exist in USBC records)
- **Storage**: Stored as a string — no arithmetic is performed on this value
- **Leading zeros**: Not semantically significant. `"01948"` and `"1948"` refer to the same certification. Formatting varies by USBC context
- **Source**: Sourced directly from USBC data — format is accepted as-is
- **Lifecycle**: Assigned once by USBC and does not change. A bowling center that is destroyed and rebuilt — even under the same name — is treated as a new bowling center with a new certification number, not an update to the existing record. The USBC API import is the authority on this distinction: a new certification number means a new center
- **Decertification**: Not modeled — not a real-world concern for NEBA's operations

**Placeholder Values**:

The USBC API only returns open (active) bowling centers. NEBA has a 60-year history that includes centers which have since closed and whose certification numbers are no longer retrievable from USBC. These centers are represented with an internal placeholder value prefixed with `x` (e.g., `x001`). Placeholders are an internal system concept only — users never see them. The certification number field is blank in the UI for any center with a placeholder value. If the actual certification number is ever identified, the placeholder is replaced accordingly.

**Business Rule**: A bowling center without a known certification number cannot host sanctioned competition.

**In Code**:

- Namespace: `Neba.Api.Features.BowlingCenters.Domain`
- Type: `CertificationNumber` (sealed record)
- Factory: `CertificationNumberFactory`

**Code Validation**:

- `Create` rejects non-numeric input (placeholders are handled separately via factory)
- No length invariant — USBC data varies (2–5 digits observed)
- Leading zeros stored as received from USBC; no normalization applied

---

### BowlingCenter

**Definition**: A physical bowling facility certified by the United States Bowling Congress (USBC) and tracked by NEBA for tournament hosting and membership purposes. BowlingCenter is the aggregate root for all bowling center concepts.

**Characteristics**:

- **Identity**: Uniquely identified by its Certification Number — not by name, ownership, or address. The `CertificationNumber` property is the domain identity; there is no separate `BowlingCenterId` type. The database PK is a shadow `int` property managed by EF Core, not exposed on the domain model
- **Scope**: US only
- **Name**: The current publicly known operating name. Mutable — updated in place on rebrand or ownership change. NEBA does not track historical names
- **Website**: The center's public website URL. Optional. Validated as a well-formed URI on import and update. Informational only — no domain behavior

**Status transitions**:

- A center may transition from `Closed` back to `Open` if USBC re-certifies the same physical location under the same Certification Number (e.g., new ownership)
- If a location reopens under a new Certification Number, the original record remains `Closed` and a new BowlingCenter is created at the same address

**Business Rules**:

- Must always have a Work phone number on file
- Must always have Coordinates — enforced as an aggregate invariant. A center without Coordinates cannot be created; geocoding failures during import require manual intervention before the record is committed
- Staff may verify the address again at any time. The new address must be a US [Address Match](#address-match)
- A center with a placeholder Certification Number cannot host sanctioned competition

**In Code**:

- Namespace: `Neba.Api.Features.BowlingCenters.Domain`
- Type: `BowlingCenter` (aggregate root)
- Domain identity: `CertificationNumber` — no `BowlingCenterId` wrapper type exists (see [ADR-0005](../adr/0005-shadow-db-pk-for-natural-key-aggregates.md))

---

### BowlingCenterStatus

**Definition**: An enumeration representing the operational state of a Bowling Center.

| Value | Meaning |
| --- | --- |
| `Open` | The center is active and available for tournament hosting and league play |
| `Closed` | The center is no longer operating |

> The enumeration is intentionally extensible — future values such as `TemporarilyClosed` or `PendingCertification` may be added without a schema change.

**In Code**:

- Namespace: `Neba.Api.Features.BowlingCenters.Domain`
- Type: `BowlingCenterStatus`

---

### WebsiteId

**Definition**: The integer identifier used by the existing NEBA website to reference a Bowling Center. Nullable — only present for centers that existed in the legacy website's database.

**Characteristics**:

- **Type**: Nullable integer
- **Source**: Legacy website database — assigned by that system, not by NEBA staff
- **Purpose**: Data migration only. Allows records imported from the legacy website to be traced back to their origin, and enables cross-referencing during the migration period
- **Lifecycle**: Temporary. Once the new application (this system) goes live and the legacy website is retired, this field is no longer needed and should be dropped

**In Code**:

- Property: `BowlingCenter.WebsiteId` (`int?`)

---

### LegacyId

**Definition**: The integer identifier used by the existing NEBA WinForms application to reference a Bowling Center. Nullable — only present for centers that existed in the WinForms application's database.

**Characteristics**:

- **Type**: Nullable integer
- **Source**: WinForms application database — assigned by that system, not by NEBA staff
- **Purpose**: Data migration only. Allows records imported from the WinForms application to be traced back to their origin, and enables cross-referencing during the porting period
- **Lifecycle**: Temporary. Once all WinForms functionality has been ported to this application and the WinForms application is sunset, this field is no longer needed and should be dropped

**In Code**:

- Property: `BowlingCenter.LegacyId` (`int?`)

---

### LaneConfiguration

**Definition**: The complete set of usable tenpin lanes at a Bowling Center, expressed as one or more contiguous Lane Ranges. The Lane Configuration is the authoritative source for which lane pairs are available for tournament squad assignment.

**Characteristics**:

- **Replacement**: Replaced in its entirety when a physical change occurs at the center (see `ReconfigureLanes`). Never partially updated
- **USBC import default**: When seeded from USBC data, initialized as a single Lane Range spanning lane 1 to the total lane count reported by USBC (e.g., 56 lanes → `LaneRange(1, 56)`). This is an explicit import assumption — centers known to have gaps or non-standard configurations must be manually reconfigured after import
- **Odd lane count**: If USBC reports an odd total lane count, the import fails and requires manual intervention before the center record is created

**Invariants**:

- Must contain at least one Lane Range
- Lane Ranges must not overlap
- Lane Ranges with the same pin fall type must not be adjacent — adjacent ranges of the same type must be merged into one

**In Code**:

- Namespace: `Neba.Api.Features.BowlingCenters.Domain`
- Type: `LaneConfiguration` (sealed record)

---

### LaneRange

**Definition**: A contiguous block of usable tenpin lanes defined by a start lane number and an end lane number. Lanes are always used in consecutive pairs — two adjacent lanes referred to together (e.g., "lanes 25/26").

**Characteristics**:

- **PairCount**: The number of lane pairs within the range. Derived from start and end lane numbers
- **PinFallType**: Required per range. Supported values are `FreeFall` and `StringPin`
- **Pair enumeration**: A Lane Range can enumerate all lane pairs it contains by their actual lane numbers
- **Gap scenario**: Some centers have non-contiguous lanes due to physical changes (e.g., an arcade installed mid-center). The Lane Configuration for these centers contains multiple Lane Ranges separated by a gap. If a gap boundary falls between a natural pair, the affected lane on the usable side is also treated as out of play — the adjacent Lane Range begins at the next valid odd lane

> **Example**: A center with lanes 1–22 and 27–60 (gap at 23–26) has two Lane Ranges: `LaneRange(1, 22)` and `LaneRange(27, 60)`.

**Invariants**:

- `StartLane` must be an odd number
- `EndLane` must be an even number and at least `StartLane + 1`
- `PinFallType` is required
- All pairs within the range are valid and usable

**In Code**:

- Namespace: `Neba.Api.Features.BowlingCenters.Domain`
- Type: `LaneRange` (sealed record)


---

### Lane Pair

**Definition**: Two adjacent lanes bowled together, an odd lane and the next even one, such as lanes 5 and 6 ("5-6"). A squad's bowlers are assigned to a pair, each with a spot letter.

**Characteristics**:

- **Named by its odd lane** in code (`FirstLane`, `OddLane`)
- **Most bowlers**: Set by the team size, and for singles and doubles also by the bowling center's lane count. Unknown for singles and doubles when the center's lanes are not known

---

## USBC Source Mapping — Bowling Centers

For reference, the following table maps USBC API fields to this domain model. Used by the import process.

| USBC Field | Disposition | Maps To |
| --- | --- | --- |
| `certnumber` | Adopted | `CertificationNumber` |
| `name` | Adopted | `Name` |
| `address`, `city`, `state`, `zip`, `country` | Adopted | `Address` |
| `phone` | Adopted (normalized on import) | `PhoneNumber` (Work) |
| `email` | Adopted | `EmailAddress` |
| `web` | Adopted | `Website` |
| `lanes` | Adopted (seeds default `LaneConfiguration`) | `LaneConfiguration` |
| `strpin` | Ignored | `PinFallType` is modeled on `LaneRange`; current import flow does not use this source field |
| `id` | Ignored | USBC internal key — not domain-relevant |
| `distance` | Ignored | Calculated at USBC query time — not a center attribute |
| `sport` | Ignored | Sport Bowling certification no longer applicable |
| `rvp`, `snackbar`, `restaurant`, `lounge`, `arcade`, `proshop`, `glow`, `childcare`, `parties`, `banquets`, `coach` | Ignored | Amenity/marketing data — no domain behavior |

---

## Bowlers

### Bowler

**Definition**: A person who exists in the NEBA system. The Bowler record is the central identity for a person — everything related to their competitive history, results, and organizational participation links back to it.

A Bowler record may represent a fully registered active participant or a historical record only (e.g., a past champion with no active registration). Only a legal name is required to create a Bowler record.

> **"Bowler" is the correct term.** Do not use *member*, *participant*, or *player* as synonyms in this system. *Member* is reserved for the separate concept of NEBA organizational membership.

**Identity**:

| Field | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated permanent identifier. Never changes. Used as the primary key for all API routes |
| `WebsiteId` | `int?` | Legacy ID from the old NEBA website database. Retained for data migration traceability only. Not exposed in search or UI |
| `LegacyId` | `int?` | Legacy ID from the organization management software. Retained for data migration traceability only. Not exposed in search or UI |
| `UsbcId` | `string?` | The bowler's USBC membership ID. Null until known. Shown beside the name in the public bowler search so bowlers with the same name can be told apart. Not the same as a bowling center's [Certification Number](#certification-number) |
| `Address` | `Address?` | The bowler's mailing address. Null until known. A [Verified Address](#verified-address) has coordinates. A [Deceased](#deceased) bowler keeps only region and country. Returned only by the staff address endpoints |
| `EmailAddress` | `EmailAddress?` | The bowler's email. Null until known. Cleared when the bowler is marked [Deceased](#deceased). Never returned by an endpoint |
| `IsDeceased` | `bool` | Whether the bowler is [Deceased](#deceased). Never returned by an endpoint |
| `LegacyAddressText` | `string?` | The last address text synced from or written to the organization management software, normalized. Removed at Software sunset |
| `AddressCannotBeVerified` | `bool` | The [Can't Be Verified](#cant-be-verified) mark |
| `SoftwareAddressStatus` | `SoftwareAddressStatus?` | The [Software Send Status](#software-send-status). Removed at Software sunset |
| `SoftwarePreviousAddressText` | `string?` | The software address text the last write-back replaced, kept to notice if it returns. Removed at Software sunset |

**Primary lookup pattern**: Search by name → select from result list → navigate by `Id`.

**In Code**:

- Namespace: `Neba.Api.Features.Bowlers.Domain`
- Type: `Bowler` (aggregate root)
- Identity type: `BowlerId` (ULID-backed strongly-typed ID)

---

### Deceased

**Definition**: A Bowler the organization knows has died. The mark comes from the organization management software through the `/legacy` sync and goes one way: once set, it is never cleared.

A deceased bowler stays in every place history is shown (results, titles, Bowler of the Year races, the Hall of Fame). They are left out of searches and pickers where they cannot be chosen: the bowler search, the Invitational eligible list, and the stage, point list and finalist pickers. Marking removes the email, cuts the address to region and country, and clears the saved address texts, the [Can't Be Verified](#cant-be-verified) mark and the [Software Send Status](#software-send-status). Date of birth is kept, because past age-based races read it.

> **Usage note**: No page or endpoint shows the mark. Pages and API errors say only that a bowler "cannot be chosen". The staff help pages for Series name death as the reason; public help says nothing.

**In Code**:

- Property: `Bowler.IsDeceased` (`[PrivateData]`); operation: `Bowler.MarkDeceased()`
- Refusal: `SeriesAdvancementErrors.BowlerNotSelectable` (`Series.Bowler.NotSelectable`, 422)

---

### Name

**Definition**: A value object decomposing a Bowler's name into discrete components. Different contexts require different formats — competition results, legal documents, and formal communications each use a distinct derived format.

**Components**:

| Field | Required | Description | Examples |
| --- | --- | --- | --- |
| `FirstName` | Yes | Given name. Used in all official and display contexts | David |
| `LastName` | Yes | Family name. Used in all official and display contexts | Smith |
| `MiddleName` | No | Middle name or middle initial (e.g., `B.`). Used only in legal document contexts. Never displayed publicly | Michael, B. |
| `Suffix` | No | Generational suffix. Constrained to the `NameSuffix` enumeration | Jr. |
| `Nickname` | No | Preferred informal name. May be a derivative of the first name or entirely different. Clearable at any time | Dave, Sparky |

**Derived Name Formats**:

| Format | Formula | Used For |
| --- | --- | --- |
| **Legal Name** | `First [Middle] Last[, Suffix]` | Official documents, 1099 tax reporting, legal records |
| **Display Name** | `[Nickname \| First] Last[, Suffix]` | Public website, tournament results, standings, awards lists |
| **Formal Name** | `First Last` | Formal communications where a nickname would be inappropriate; Hall of Fame inductee listings |

**Display Name Rules**:

- If the Bowler has a nickname set, Display Name uses the nickname in place of the first name
- If no nickname is set, Display Name falls back to first name
- Middle name never appears in Display Name or Formal Name — it is strictly for Legal Name
- Display Name includes the suffix when set, so a parent and child with the same name can be told apart. Formal Name does not
- Nicknames are clearable at any time

**In Code**:

- Namespace: `Neba.Api.Features.Bowlers.Domain`
- Type: `Name` (sealed record)
- Factory: `Name.Create(firstName, lastName, middleName?, suffix?, nickname?)`

---

### Gender

**Definition**: The registered gender of a Bowler. Used in Side Cut eligibility evaluation (Gender Criterion) and Bowler of the Year category eligibility (Woman category). Two values are defined: `Male` and `Female`.

> **Usage note**: Gender is a registration attribute stored on the Bowler record. When used in Side Cut criteria, a bowler's gender is compared against the criterion's `GenderRequirement` value on the date they bowl.

**In Code**:

- Namespace: `Neba.Api.Features.Bowlers.Domain`
- Type: `Gender` (SmartEnum, string-valued)

---

### NameSuffix

**Definition**: An enumeration of valid generational name suffixes for a Bowler. Used in legal and official contexts (e.g., 1099 tax reporting).

**Valid Values**: `Jr.` `Sr.` `II` `III` `IV` `V`

Suffix is not free-text. If a value outside this set is required in the future, the enumeration is extended at that time.

**In Code**:

- Namespace: `Neba.Api.Features.Bowlers.Domain`
- Type: `NameSuffix` (SmartEnum with string value)

---

### Bowler SSN

**Definition**: A [Bowler](#bowler)'s Social Security number, or ITIN, kept for tax reporting. Stored as an [Encrypted Value](#encrypted-value), apart from the Bowler record, so nothing that loads a Bowler loads it.

**Characteristics**:

- **At most one per Bowler**, and no two Bowlers share one
- **Nine digits**: dashes and spaces are dropped before it is stored
- **Source**: imported from the organization management software. A blank value there never removes the website's. A differing value is not copied once the website is the [Name Owner](#name-owner)
- **Never shown**: no page or endpoint returns it, its last four digits, its ciphertext or its hash. The only answers given are [SSN on File](#ssn-on-file) and the [TIN Status](#tin-status), to staff with `Tax.ViewReadiness`
- **Audited**: each write records who made it and whether it added or replaced, never the value

**In Code**:

- Namespace: `Neba.Api.Features.Bowlers.Domain`
- Type: `BowlerSsn` (table `bowler_ssns`, keyed by `BowlerId`, no navigation from `Bowler`)
- Written only through `BowlerSsnStore`. Two other readers: `SsnOnFile` (ids only) and `TinSsnReader` (hash and ciphertext, for a TIN check)

---

## Tournaments

### Tournament

**Definition**: A USBC sanctioned scratch bowling competition consisting of one or more qualifying squads (see `### Squad`) followed by a single-elimination match play championship round to determine a winner. Each tournament has a Tournament Type that governs format, team size, and eligibility. Lane conditions are characterized by a Pattern Length Category and Pattern Ratio Category, which may not be known at the time of tournament creation.

A Tournament moves through a Tournament Status over its lifecycle: Scheduled, then finalized as either Completed, Truncated, or Cancelled (see `### Tournament Status`). Finalizing carries no other business-rule gate today for Completion — the only caller is the legacy backdoor sync, which simply reports that nebamgmt-v3 has already marked the tournament done. Once a UI-driven completion endpoint replaces that backdoor, real invariants (all squads scored, match play finished, every entrant has a derived result) are expected to move onto `CompleteTournament()`. Truncating and Cancelling, by contrast, are board-level decisions made directly from the website admin panel, gated by the `Tournaments.ManageTournamentStatus` permission — see [`docs/policies/README.md`](policies/README.md).

Whether a completed Tournament counts toward a NEBA title is tracked separately as **TitleEligible** — see `### Title Eligible`.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `Tournament` (aggregate root)
- Identity type: `TournamentId` (ULID-backed strongly-typed ID)
- Property: `Tournament.Status` (`TournamentStatus`, defaults to `Scheduled` at `Create`)
- Operations: `Tournament.CompleteTournament(entryCount)`, `Tournament.TruncateTournament()`, `Tournament.CancelTournament()`

---

### Tournament Status

**Definition**: The lifecycle state of a Tournament. A tournament starts **Scheduled** (covers both "not yet started" and "in progress" — `StartDate`/`EndDate` already distinguish those) and finalizes into exactly one of three states, each reachable only once and only from Scheduled:

- **Completed** — ran its full planned format to conclusion. The only status a tournament can be Title Eligible from.
- **Truncated** — held, but didn't finish as planned (e.g. finals cancelled for a state of emergency, seeding-based payout instead). Still counts toward season stats; never Title Eligible.
- **Cancelled** — no official NEBA event took place under this record. Never stats- or title-eligible.

Once finalized (any status other than Scheduled), a tournament can't transition again — `CompleteTournament`/`TruncateTournament`/`CancelTournament` all return `Tournament.AlreadyFinalized` if called on an already-finalized tournament.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentStatus` (SmartEnum)
- Property: `Tournament.Status`

---

### Title Eligible

**Definition**: Whether a Tournament counts toward a NEBA title. Set once, only when a tournament transitions to Completed, by comparing the entry count supplied by the caller against the Tournament Type's Minimum Entries at that moment — never recomputed afterward, so a later change to Minimum Entries can't retroactively affect a tournament that already completed. Always `false` for every status other than Completed, including Truncated (which still counts toward stats) and Cancelled.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Property: `Tournament.TitleEligible` (`bool`, defaults to `false` at `Create`)
- Set via `Tournament.CompleteTournament(entryCount)`, comparing `entryCount` against `TournamentType.MinimumEntries`

---

### Squad

**Definition**: A scheduled bowling session within a Tournament. Bowlers (Singles formats) or teams (Team formats) compete in a Squad to establish a score toward advancement. A Tournament has one or more Squads, each bowling at a distinct date and time within the tournament's start and end date (inclusive). Squads run one at a time within a tournament — no two overlap.

**Rules**:

- A Squad's bowling date must fall within its Tournament's Start Date and End Date, inclusive
- No two Squads within the same Tournament may share the same bowling date and time
- Squads are assigned exclusively through the Tournament aggregate

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `Squad` (child entity of `Tournament`)
- Identity type: `SquadId` (ULID-backed strongly-typed ID)
- Property: `Tournament.Squads` (`IReadOnlyCollection<Squad>`)
- Operations: `Tournament.AddSquad(...)`, `Tournament.UpdateSquad(...)`, `Tournament.RemoveSquad(SquadId)`

---

### Squad Score

**Definition**: A single game's score for one bowler in one Squad — the number of pins knocked down, 0 to 300 inclusive. Squad Score is the raw, persisted record; it is never aggregated into a separate stats row — anything derived from it (totals, averages, high game) is computed as a query projection over these rows. Squad Score is designed to cover a future Cashers round as well as today's Qualifying round — Match Play and Step Ladder are a different shape (head-to-head, not squad-scoped) and are out of scope.

**Note**: Squad Score is documented here on its own because it is the only piece of the broader Score Card design (see `docs/plans/scorecard.md`) built so far — via data migration, ahead of any website-driven scoring. Score Card itself (the aggregate that groups a bowler's Squad Scores for a Squad and enforces game-number/duplicate rules) is not yet implemented and is deliberately left out of this document until it is.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `SquadScore`
- Identity type: `SquadScoreId` (ULID-backed strongly-typed ID)
- Properties: `SquadId`, `BowlerId`, `GameNumber` (`short`, 1-based), `Score` (`int`, 0-300)
- Table: `squad_scores`

---

### Score Marks

**Definition**: What stands out in a bowler's row of one squad's scores. **Over/under** is the pins above or below 200 a game. A **high game** is the squad's best score for that game number. A **big block** is 800 or more over games 1-3, 4-6 and so on; only a full block counts.

**In Code**: `SquadScoreMarks` and `ScoreMarks` in `Neba.Api.Features.Tournaments.Domain.SquadCuts`.

---

### Score Sheet

**Definition**: The printed list of one squad's scores and cut line.

**In Code**: `SquadScoreSheetDto` and `SquadScoreSheetDocument` in `Neba.Api.Features.Tournaments.PrintSquadScores`.

---

### Squad Cut

**Definition**: The cut taken from one [Squad](#squad) alone, on the total of its games. Its [Spots](#spot) go to the highest totals, and everyone at or above the last spot's total advances, so a tie can advance more bowlers than there are spots. That total is the cut score. Each squad is cut on its own: a bowler who advanced from an earlier squad of the tournament still takes a spot, and advances on both. A bowler with fewer games than the squad bowls did not finish and cannot advance.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain.SquadCuts`
- Types: `ISquadCutCalculator`, `SquadField` (the squad's paid and scored bowlers going in), `CompetitorGames` and `GameScore` (one bowler's games), `SquadStandings`, `Standing`

---

### Spot

**Definition**: One place that advances through a cut. A [Squad Cut](#squad-cut) has one spot for every so many entries, set by the [Squad Cut Ratio](#squad-cut-ratio), rounded down and at least 1. A [Side Cut Pool](#side-cut-pool) has spots of its own, and [At Large](#at-large) spots are whatever the finals field still has room for. An entry is a paid [Registration](#registration) in the squad, or a bowler with a score and no registration.

**In Code**: `SquadStandings.Spots`, `FinalsCut`

---

### Games per Squad

**Definition**: How many games each bowler bowls in a [Squad](#squad) of the tournament. When a tournament has none recorded, the most games any bowler in the squad has is used.

**In Code**: `Tournament.GamesPerSquad` (`short?`)

---

### Squad Cut Ratio

**Definition**: How many entries in a [Squad](#squad) make one [Spot](#spot): 6 means 1 spot for every 6. A tournament with none has no squad cut.

**In Code**: `Tournament.SquadCutRatio` (`decimal?`)

---

### Finals Ratio

**Definition**: How many entries in the tournament make one place in the finals: 5 means the field is 1 for every 5 entries. A tournament with none has no [At Large](#at-large) cut.

**In Code**: `Tournament.FinalsRatio` (`decimal?`)

---

### At Large

**Definition**: A place in the finals taken on a bowler's best total across all squads, by a bowler who did not advance through a [Squad Cut](#squad-cut) or a [Side Cut Pool](#side-cut-pool).

**In Code**: `FinalsCut.AtLarge`

---

### Side Cut Pool

**Definition**: The bowlers who fit one or more side cuts that share spots, with the spots the finals hold for them. A bowler already in the finals through a squad cut counts toward those spots.

**In Code**: `FinalsCut.Pools`

---

### Roll-off

**Definition**: An extra frame or game that settles a tie for a place: the last at large spot, the last side cut spot, the last seed in the bracket, or a tied [Match](#match). It prints as score, dash, roll-off, such as 235-40.

**In Code**: `FinalsRollOff` for places; `MatchCompetitor.TieBreakerScore` for matches

---

### Play-in

**Definition**: The first round of a bracket when the field is not a power of two: the lowest seeds bowl for the last places in the next round.

**In Code**: the highest `Match.Round` when it is not a power of two

---

### Bye

**Definition**: A place in a round given to a top seed without bowling the round before it.

**In Code**: `BracketLayout.ByeCount`

---

### Cut Sheet

**Definition**: The printed report of who made the finals and how: each squad, side cut and at large, with the cut score of each.

**In Code**: `CutSheetDocument` in `Neba.Api.Features.Tournaments.FinalsReports`

---

### Projected Cut Sheet

**Definition**: A [Cut Sheet](#cut-sheet) made while a squad still has to be scored, worked out from the scores in and the paid entries. It is for staff and is never saved as a public copy.

**In Code**: `FinalsReportVersion.Projected`

---

### Finals Recap Sheet

**Definition**: The sheet two finalists record a match on, with their seeds and names filled in and the lanes, scores, rerack boxes and initials blank. One round prints at a time, four sheets to a page. Never called a match slip.

**In Code**: `FinalsRecapSheetDocument`

---

### Registration

**Definition**: One bowler's place in one [Squad](#squad), reserved or paid. "Check in" is the action staff take at the desk, not the record. "Check-in" is the management software's row. In tournament play an entry can be a whole team, so this record is not called an entry. For pay, each paid Registration counts as one [Paid Entry](#paid-entry-count).

**Rules**:

- A bowler has at most one Registration in a Squad
- Has a [Registration Status](#registration-status) and, usually, a [Lane Assignment](#lane-assignment)
- May point to the Bowler Membership bought with it. The membership does not point back
- Today every Registration comes from the management software, each made from a check-in there; the website skips a second check-in for the same bowler and squad. An unpaid one is kept when the tournament completes, although the management software removes its own

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `Registration` (aggregate root)
- Identity type: `RegistrationId` (ULID-backed strongly-typed ID)
- Properties: `SquadId`, `BowlerId`, `Status`, `LaneAssignment`, `BowlerMembershipId`, `LegacyId`
- Table: `registrations`

---

### Registration Status

**Definition**: Whether a [Registration](#registration) has been paid.

| Status | Meaning |
| --- | --- |
| Reserved | Holds a spot and has not paid |
| Paid | Has paid. Does not say where or how, or that the bowler arrived |

**In Code**: `RegistrationStatus` (SmartEnum). The website project has an unrelated `RegistrationStatus` for whether online sign-up is open.

---

### Reservation

**Definition**: A [Registration](#registration) that has not been paid.

**In Code**: `Registration` with `RegistrationStatus.Reserved`

---

### Re-entry

**Definition**: A bowler with a paid [Registration](#registration) in a [Squad](#squad) who also has a paid Registration in an earlier squad of the same tournament. An earlier [Reservation](#reservation) that nobody paid does not count: the bowler did not show.

**In Code**: not stored. The squad's registration list works it out for each registration (`IsReentry`).

---

### Lane Assignment

**Definition**: The lane and spot a bowler starts a [Squad](#squad) on, such as 12A.

**Rules**:

- A lane number from 1 to 99 and a spot of one or two letters
- Kept as sent. The website does not work out spot letters
- Not unique in a Squad: two bowlers can hold one spot for a moment while staff swap them

**In Code**: `LaneAssignment` (value object): `LaneNumber`, `SpotLetter`

---

### Tournament Result

**Definition**: One bowler's outcome in a completed Tournament — finishing Place, prize money earned, and points earned toward season standings. Covers 2026-forward tournaments run entirely on this site, as full participants in the domain rather than historical facts; pre-2026 results stay on the existing `HistoricalTournamentResult` (`historical.tournament_results`) table.

A bowler gets a Tournament Result based on a paid, non-refunded Registration for the tournament — full stop. DNF status has no bearing on inclusion or on getting a real, ranked Place: a DNF bowler still bowled games and still gets a ranked Place (typically last), never omitted or treated as a null/placeholder case.

**Rules**:

- `Place` ranks every entrant — never `null`, unlike the legacy historical data. Finalists are placed by match play result; everyone who didn't advance is placed below them by best qualifying score (ties broken by high game, remaining ties sharing the same Place). Not guaranteed unique within a tournament — ties, and doubles/trios partners in team events, share the same Place value.
- `PrizeMoney` is never negative; zero if none earned.
- `Points` is never negative. Includes the tournament's base points-for-entering plus any additional points earned by placement (the base-points value and placement-to-points curve are not yet modeled — see `docs/plans/tournament-results.md` Future Work).
- One Tournament Result per bowler per Tournament — enforced both by the aggregate (`Tournament.AddResult`) and a DB-level alternate key.
- Tournament Results may only be recorded once the owning Tournament is finalized as Completed or Truncated (see `### Tournament Status`) — not Scheduled, and not Cancelled.
- No user input creates these records. Two population paths, both machine-driven: the legacy backdoor sync (migration window, tournaments already run in nebamgmt-v3) and, going forward, a background job that derives results from [match play](#match) when a tournament completes (future work).
- The one edit staff can make is the [Scholarship Prize](#scholarship-prize) mark. Place, prize money and points come only from the two population paths.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentResult` (child entity of `Tournament`)
- Identity type: `TournamentResultId` (ULID-backed strongly-typed ID)
- Properties: `BowlerId`, `Place` (`int`), `PrizeMoney` (`decimal`), `Points` (`int`), `IsScholarship` (`bool`)
- Property: `Tournament.Results` (`IReadOnlyCollection<TournamentResult>`)
- Operation: `Tournament.AddResult(BowlerId, place, prizeMoney, points)`
- Table: `app.tournament_results`

---

### Lineage

**Definition**: What NEBA pays a bowling center for the games bowled in a Tournament: total games times the Lineage Rate. The Total to Center is Lineage less the Trophy Donation, never below $0. A Baker game is one team on one lane.

**In Code**: `TournamentLineage`, `LineageCalculator`; `GET`/`PUT /tournaments/{id}/lineage`, `GET /tournaments/{id}/lineage/pdf`

---

### Lineage Rate

**Definition**: The price of one game for one bowler, set for each Tournament.

**In Code**: `TournamentLineage.LineageRate`

---

### Trophy Donation

**Definition**: What a bowling center gives back toward trophies, taken off the Lineage. It starts at $50 and staff may change or clear it.

**In Code**: `TournamentLineage.TrophyDonation`

---

### Official Lineage Statement

**Definition**: The Lineage figures staff marked as the record for a Tournament, with a staff-only PDF. It keeps its own figures when scores, rate or donation later change, until it is made official again.

**In Code**: `TournamentLineage.Official` (`LineageFigures`); `PUT /tournaments/{id}/lineage/official`

---

### Prize List

**Definition**: The printed record of every prize a completed Tournament paid. It has a public copy and a staff-only USBC copy, which adds USBC IDs and leaves out bowling balls.

**In Code**: `TournamentPrizeList`, `PrizeListCopy`; `GET`/`PUT /tournaments/{id}/prize-list`, `PUT /tournaments/{id}/prize-list/saved-copies`

---

### Side Prize

**Definition**: A prize given beside the place prizes: [High Qualifier](#high-qualifier), [High Side Cut](#high-side-cut), bowling ball, Tournament of Champions entry cash or unused entry cash. A ball has no recorded value.

**Rules**:

- High side cut, unused entry and team entry cash count as 1099 earnings unless marked SMART
- High qualifier money and singles entry cash are already inside the place money, so they are not counted again
- Balls never count
- An unused Champions entry that is not paid out goes into that Tournament of Champions' prize fund

**In Code**: `TournamentSidePrize`, `SidePrizeKind`, `BallPrizeReason`; table `financial.tournament_side_prizes`

---

### Side Prize Fund

**Definition**: Money set aside in a singles Tournament that only bowlers who meet its rules can win, such as a Youth Prize Fund. Sponsors, NEBA or both contribute. It is not [Added Money](#added-money) and does not change the main prize fund.

**Rules**:

- Has an age range, a gender or both. The oldest age counts on the tournament's first day, the youngest on its last
- A tournament's fund names are unique
- The amounts for the places add up to the money contributed
- Winners are chosen once the tournament is completed and its results are recorded. Their places are places in the fund, not in the tournament
- Winnings count toward season winnings, and toward 1099 earnings unless marked as a [Scholarship Prize](#scholarship-prize)

**In Code**: `SidePrizeFund`, `SidePrizeFundContribution`, `SidePrizeFundPlace`, `SidePrizeFundWinner`; tables in the `financial` schema

---

### High Qualifier

**Definition**: The top qualifying seed of a Tournament, who is paid a set amount for it. In team events each partner is paid.

---

### High Side Cut

**Definition**: One cash prize for the best qualifying score among [Side Cut](#side-cuts) bowlers who finish out of the money, across all side cuts. A tie splits it, each share rounded up to a whole dollar. One-bowler events only.

---

### First Out

**Definition**: The first bowler outside the money, who is given a bowling ball certificate. In doubles, each partner of the first team out.

**In Code**: `BallPrizeReason.FirstOut`

---

### Tournament Finalist

**Definition**: One competitor in a tournament's finals, with a [Seed](#seed). A bowler today; a team once team tournaments reach the website. Always "Tournament Finalist" in full: "finalist" alone means a Series finalist.

**Rules**:

- A bowler is a finalist of a tournament once
- Matches point to the finalist, never to a bowler
- A bowler who is a finalist cannot be deleted, and a tournament with finalists cannot be deleted
- Recorded for singles tournaments from 2026, synced from the management software. No page shows them yet

**In Code**:

- Type: `TournamentFinalist` (child of `Tournament`), `TournamentFinalistId`, `Tournament.Finalists`
- Table: `app.tournament_finalists`

---

### Match

**Definition**: The finalists compared with each other in one round of the finals. A head-to-head is a match of two, an eliminator round is one match of everyone in it, and a three-person match is one match of three. A Match records how many advance; it is not always half.

**Rules**:

- `Round` is the number of competitors left (64 down to 2). In double elimination it counts rounds within a [Match Bracket Side](#match-bracket-side)
- A match is identified by side, round and match number
- A sync replaces all of a tournament's matches, so a match's ID changes each time
- 2019 to 2025 match play is not made into matches: each bowler's round, score and result is kept in `historical.match_play_results`

**In Code**:

- Type: `Match`, `MatchId`, `Tournament.Matches`
- Table: `app.matches`

---

### Match Competitor

**Definition**: A [Tournament Finalist](#tournament-finalist)'s part in one [Match](#match): whether they advanced, whether they [forfeited](#forfeit), their game scores, and any [Tie Breaker Score](#tie-breaker-score).

**In Code**:

- Type: `MatchCompetitor`
- Table: `app.match_competitors`

---

### Match Game Score

**Definition**: One game's score for a [Match Competitor](#match-competitor), 0 to 300. It names the bowler who bowled it, except in a Baker game.

**In Code**:

- Type: `MatchGameScore`
- Table: `app.match_game_scores`

---

### Tie Breaker Score

**Definition**: The pins a [Match Competitor](#match-competitor) bowled in the roll-off that settled a tied match, all roll-off rounds added. A tie is a total held by both someone who advanced and someone who did not. It is not part of the match score or any average.

**In Code**:

- Property: `MatchCompetitor.TieBreakerScore`
- Column: `app.match_competitors.tie_breaker_score`

---

### Match Bracket Side

**Definition**: The side of a double elimination bracket (the Masters) a [Match](#match) is on. **Winners**: bowlers with no loss. **Losers**: bowlers with one loss. **Final**: the match between the two bracket winners. If the winners bracket winner loses the Final, the second match is stored on the Losers side as its next round. Matches of every other format have no side.

**In Code**:

- Type: `MatchBracketSide` (SmartEnum: `Winners` 1, `Losers` -1, `Final` 0), `Match.BracketSide`

---

### Seed

**Definition**: A [Tournament Finalist](#tournament-finalist)'s position going into the finals, 1 being best.

**Rules**:

- In a single elimination bracket the seed comes from the finalist's position in the opening round, byes included
- An eliminator or Masters finalist's seed cannot be worked out from match play, so it may be unknown
- Two finalists of a tournament cannot share a seed
- Before match play comes over, the website works the seeds out from qualifying: each squad's leader first, then the other qualifiers. A side cut bowler who did not otherwise qualify goes in by score

**In Code**:

- `TournamentFinalist.Seed` (`int?`)

---

### Forfeit

**Definition**: A [Match Competitor](#match-competitor) who gave up their match or had it taken from them. A forfeit is never a win and has no game score, so it is left out of averages. A reason may be recorded; it is not shown publicly.

**In Code**:

- `MatchCompetitor.Forfeited`, `MatchCompetitor.ForfeitReason` (200 characters at most)

---

### Squad Max Entries

**Definition**: The maximum number of Entries (see `### Eligible Entry` — one Entry is one team in a Team-format Tournament, one bowler in a Singles-format Tournament) permitted to bowl a given Squad. `null` means the Squad has no entry cap.

**In Code**:

- Property: `Squad.MaxEntries` (`int?`)

---

### Added Money

**Definition**: The total prize money added to a Tournament's payout beyond what bowlers themselves pay in via entry fees. Added Money is the sum of two independently-tracked sources: Sponsor Money (contributed by the tournament's sponsors) and NEBA Added Money (contributed by NEBA itself). Added Money is a read-side total — it is not stored directly; it's computed as Sponsor Money plus NEBA Added Money whenever a tournament is displayed.

**In Code**:

- `AddedMoney` on `TournamentDetailDto`/`SeasonTournamentDto` and their downstream responses/view models — computed as `SponsorMoney + NebaAddedMoney` in `GetTournamentQueryHandler`/`ListTournamentsInSeasonQueryHandler`
- [Side Prize Fund](#side-prize-fund) money is not part of Added Money
- `TournamentDetailViewModel.AddedMoneyBreakdown` — the per-contributor lines shown under the total: sponsors with a positive amount (largest first, ties A to Z), then NEBA last

---

### Sponsor Money

**Definition**: The portion of a Tournament's Added Money contributed by its sponsors — the sum of `SponsorshipAmount` across all Tournament Sponsor records for that tournament. See `### Tournament Sponsor` below for the per-sponsor amount.

**In Code**:

- Computed as `tournament.Sponsors.Sum(ts => ts.SponsorshipAmount)`; surfaced as `SponsorMoney` on the DTO and response (the detail view model lists each sponsor's amount through `AddedMoneyBreakdown` instead)

---

### NEBA Added Money

**Definition**: The portion of a Tournament's Added Money that NEBA itself contributes to the prize fund, independent of any sponsor contributions. Set once at tournament creation, alongside Entry Fee.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Property: `Tournament.NebaAddedMoney` (`decimal`, defaults to `0`)
- Set via `Tournament.Create(...)`; no update operation exists (matches `EntryFee`)

---

### Champion

**Definition**: A bowler designated as the winner of a Tournament upon completion of match play. The number of Champions per tournament equals its Team Size — a Singles tournament has one Champion, Doubles has two, Trios has three, and Baker has five. Each bowler on the winning team is individually designated as a Champion.

A Tournament has no Champions if match play is not completed (e.g., cancellation due to inclement weather). In that case, any prize money distributed does not constitute a Championship — no Title is awarded.

There are never ties for a Championship. A Tournament never designates more Champions than its Team Size.

Champions are assigned exclusively through the Tournament aggregate.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Property: `Tournament.Champions` (`IReadOnlyCollection<Bowler>` — EF Core navigation; domain identity is `BowlerId`)
- Operation: `Tournament.AddChampion(BowlerId)`

`ChampionResponse` (`Neba.Api.Contracts.Tournaments.ListChampions`) exposes `BowlerLastName` and `BowlerFirstName` separately from `BowlerName`, so clients can sort or group champions by last name — for example, breaking ties in a title-count leaderboard — without parsing the formatted display name.

---

### Title

**Definition**: The recognition earned by a bowler upon being designated Champion of a Tournament. A Title is the bowler's perspective of a tournament win — it does not exist independently of the Tournament that produced it. A bowler accumulates Titles across their career.

Titles are the authoritative source for:

- **Tournament of Champions eligibility** — any bowler with one or more Titles on record is eligible
- **Hall of Fame point calculations** — each Title contributes points based on the associated Tournament Type and the Tournament date

**Rules**:

- A Title is earned exclusively by finishing first in completed match play
- A bowler may hold multiple Titles across different tournaments and seasons
- Title is a read-side concept on the Bowler aggregate — no add or remove operations exist there. All championship assignments go through the Tournament aggregate

**In Code**:

- Property: `Bowler.Titles` (`IReadOnlyCollection<Tournament>` — EF Core navigation for projection; domain identity is `TournamentId`)
- Read-only on `Bowler` — no domain operations

---

### Previous Tournament

**Definition**: The tournament one tournament follows in the prior year, set by staff on the tournament form. The winners of the previous tournament are the new tournament's **Defending Champions**.

**Rules**:

- A previous tournament must be a different tournament of the same Tournament Type that ends before this one starts
- A Non-Champions tournament cannot have one
- A tournament can be the previous tournament of one other tournament only (a unique index enforces it); a second tournament naming it gets a Conflict
- The link is optional; with none, the tournament has no defending champions
- If the previous tournament is deleted, the link is cleared
- Cancelling a tournament clears its own link, so a replacement tournament can use that previous tournament

**In Code**:

- Property: `Tournament.PreviousTournamentId` (`TournamentId?`; no navigation property)
- Validation: `Tournament.Create`/`Tournament.Update` take `PreviousTournamentFacts` (id, type, end date), loaded by the handler

---

### Defending Champions

**Definition**: The bowlers who won a tournament's Previous Tournament. Bowled together again as the same team, they are exempt from the champion limits in Rules 401 to 403 (Rule 401f lets an over/under team defend if one bowler became an over).

Each defending **team** is listed with the tournament it won. When the previous tournament was **Truncated**, the winners of that tournament and the winners of the tournament before it may each bowl together as a defending team. The earlier winners are marked **Undefended**: they never got to defend because a later tournament was truncated. The chain continues while each tournament reached is also truncated. A winner is a first-place result whether or not the tournament was Title Eligible.

A team that won more than one tournament in a row shows a gold medallion with its count of **consecutive titles**, such as "2x". The run counts the same bowlers winning each tournament along the chain of previous tournaments, so a skipped year does not break it; it ends at the first earlier tournament with other winners, no winners, or no previous tournament. The run counts at most 10 earlier tournaments, so the count stops at "11x" however long the run; no real run is that long.

Shown on the tournament list and detail pages for scheduled tournaments only; once a tournament finishes, its winners show instead.

**In Code**:

- `DefendingTeamsReader` / `DefendingTeam` (`Neba.Api.Features.Tournaments`), returned as `DefendingChampions` on the season list and tournament detail
- `DefendingTeam.ConsecutiveTitles` (`DefendingTeamResponse.ConsecutiveTitles`); medallion in the `DefendingChampions` component

---

### Team Eligibility

**Definition**: Whether a team of bowlers may enter a team tournament (Doubles, Over/Under Doubles, Trios, Baker) under Rules 401 to 403. The rules run at the tournament's start date and end date, in a fixed order, stopping at the first group that fails:

1. **Defending champions** — a team equal to a defending team is eligible and no other rule runs
2. **Champion and Hall of Fame limits** — doubles: at most one champion; trios: at least one non-champion and at most one multi-time champion; baker: at least one non-champion, at most two multi-time champions and at most one Hall of Fame member for Superior Performance
3. **Age** (Over/Under only) — one bowler over the age limit (50) and one under, using date of birth

A **champion** is a bowler with a NEBA title inside the window before the date checked: 10 years for regular doubles (5 for a bowler who has reached their 60th birthday; a bowler with no date of birth gets 10), 5 years for everything else. Titles won in tournaments that overlap the tournament's dates do not count.

The two dates combine to **Eligible**, **Ineligible**, or **Depends on date** (eligible at one date and not the other, only from the age rule). PBA and PWBA titles are not checked, and the answer says so. A team member not in the system counts as a non-champion with no date of birth, so an over/under team with one is ineligible. Date of birth never leaves the API.

**In Code**:

- `TeamEligibilityEvaluator` (`Neba.Api.Features.Tournaments.Domain`), `GET /tournaments/{id}/team-eligibility`

---

### Invitational Eligibility

**Definition**: Whether a Bowler may bowl a season's Invitational: they have a Tournament Result in 3 or more distinct tournaments of the Invitational's own season. Any result counts, whether or not the tournament was Title Eligible or counts toward stats, so this is separate from **Title Eligible** (a property of a Tournament) and from stats eligibility. The list of eligible bowlers is public and shows only while the Invitational is **Scheduled**; it grows as the season's results are recorded.

**In Code**:

- `Tournament.InvitationalEligibilityThreshold` (`Neba.Api.Features.Tournaments.Domain`), `GET /tournaments/{id}/eligible-bowlers`

---

### Tournament Sponsor

**Definition**: The sponsorship association between a specific Tournament and a specific Sponsor. A Tournament Sponsor records sponsor participation for that event, including whether the sponsor is the tournament's Title Sponsor (the main sponsor) and the sponsorship amount.

**Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `TournamentId` | ULID | The tournament being sponsored |
| `SponsorId` | ULID | The sponsor providing support for the tournament |
| `TitleSponsor` | bool | Whether this sponsor is the tournament's main sponsor |
| `SponsorshipAmount` | decimal | The amount contributed for that tournament sponsorship |

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentSponsor` (association entity)

---

### Tournament Round

**Definition**: The phase of a tournament in which a group of squads is contested. Rounds are classified by format and their role in the tournament structure. A single tournament may include one or more rounds.

| Value | Name | Description |
| --- | --- | --- |
| `Qualifying` | Qualifying | Bowlers establish a pinfall score to determine advancement eligibility. All qualifying squads within a tournament use the same oil pattern. Bowlers may bowl one or more squads depending on tournament entry rules |
| `Cashers` | Cashers | An intermediate round after qualifying for bowlers who made an initial cut, competing for a secondary cut. Bowlers eliminated here still earn a cash prize. Not currently used by NEBA; supported for compatibility with external tournament formats |
| `MatchPlay` | Match Play | A bracket-based finals round with head-to-head competition. Advancement is determined by individual game outcomes rather than cumulative pinfall. Bracket structure may be traditional or eliminator format |
| `StepLadder` | Step Ladder | A finals round in which a small number of advancing bowlers compete in sequenced single elimination. The lowest seed bowls the next lowest, with the winner advancing up the ladder until a champion is determined |

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentRound` (SmartFlagEnum — bitmask, powers of two)

---

### Title Sponsor (Tournament context)

**Definition**: The main sponsor for a specific Tournament. The Title Sponsor receives primary naming and promotional placement for that event (for example, being formally associated with the tournament name in schedules and marketing).

> **Scope note**: This is a per-tournament designation from `TournamentSponsor.TitleSponsor` and is distinct from the sponsor program's `SponsorTier.Title Sponsor` value.

---

### Tournament Type

**Definition**: The format classification of a NEBA tournament. Determines the number of bowlers per entry (Team Size), eligibility restrictions, and match play structure. Tournament types are categorized as either active formats (currently offered by NEBA) or inactive formats (retained for historical data integrity only). Each type also defines Minimum Entries — the fewest entries (bowlers for a 1-bowler format, teams otherwise) a completed tournament of that type needs to be Title Eligible (see `### Title Eligible`).

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentType` (SmartEnum)
- Property: `TournamentType.MinimumEntries` (`int`)

---

### Team Size

**Definition**: The number of bowlers who compete as a single entry unit within a given Tournament Type. Singles and most specialty formats have a Team Size of 1; Doubles formats have a Team Size of 2; Trios have 3; Baker has 5.

**In Code**: `TournamentType.TeamSize`

---

### Active Format

**Definition**: A Tournament Type designation indicating whether the format is currently offered by NEBA. Inactive formats are not available for new tournament creation but are preserved in the system to maintain historical accuracy for past tournaments.

**In Code**: `TournamentType.ActiveFormat`

---

### Pattern Length Category

**Definition**: A classification of the distance (in feet) over which oil is applied to tournament lanes. Three categories are defined: **Short** (37 feet or less), **Medium** (38–42 feet), and **Long** (43 feet or more). Pattern Length Category is one of two dimensions used to characterize tournament lane conditions alongside Pattern Ratio Category. May be unknown at the time of tournament creation. The category saved on a Tournament is the plan for the season, entered when the Tournament is created or edited. Once an Oil Pattern is set, revealed or not, the category shown is the pattern's own, and an edit leaves the saved one alone.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `PatternLengthCategory` (SmartEnum)
- Property on `Tournament`: `PatternLengthCategory` (nullable)

---

### Pattern Ratio Category

**Definition**: A classification of the oil-to-dry ratio of the lane condition used in a tournament. Three categories are defined: **Sport** (ratio < 4.0), **Challenge** (4.0–8.0), and **Recreation** (≥ 8.0). Pattern Ratio Category is one of two dimensions used to characterize tournament lane conditions alongside Pattern Length Category. Sport and Challenge map directly to USBC lane condition designations of the same names; Recreation is NEBA's term for the USBC Standard/House designation. May be unknown at the time of tournament creation. The category saved on a Tournament is the plan for the season, entered when the Tournament is created or edited. Once an Oil Pattern is set, revealed or not, the category shown is the pattern's own, and an edit leaves the saved one alone.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `PatternRatioCategory` (SmartEnum)
- Property on `Tournament`: `PatternRatioCategory` (nullable)

---

### Non-Champions

**Definition**: A tournament format restricted to bowlers who have not previously won a NEBA title. Provides competitive opportunity for bowlers who have never achieved a championship win.

> See also: [Title](#title)

**In Code**: `TournamentType.NonChampions`

---

### Tournament of Champions (TOC)

**Definition**: NEBA's premier annual tournament event, restricted to past NEBA title winners. Entry eligibility is determined by whether the bowler has any Title on record. The tournament's Title Sponsor (main sponsor) is formally associated with this event for the duration of their sponsorship.

> **Usage**: "TOC" is the accepted abbreviation used throughout NEBA communications and in code identifiers. The full term "Tournament of Champions" is used in formal contexts.
>
> See also: [Champion](#champion), [Title](#title)

**In Code**: `TournamentType.TournamentOfChampions`

---

### Major

**Definition**: A designation applied to NEBA's most prestigious tournament formats: the **Tournament of Champions**, the **Masters**, and the **Invitational**. The Major designation is a characteristic of the Tournament Type, not a separate entity.

---

### Left Ratio

**Definition**: The X:1 ratio of average oil volume on the inner lane boards (L18–R18) to the left outside boards (L3–L7), stored as the decimal multiplier X. A symmetric pattern has equal left and right ratios.

**In Code**: `OilPattern.LeftRatio`

---

### Right Ratio

**Definition**: The X:1 ratio of average oil volume on the inner lane boards (L18–R18) to the right outside boards (R3–R7), stored as the decimal multiplier X. A symmetric pattern has equal left and right ratios.

**In Code**: `OilPattern.RightRatio`

---

### Kegel Pattern ID

**Definition**: A GUID uniquely identifying a pattern in the Kegel public pattern library. Null when the pattern is custom-defined and has no corresponding Kegel catalog entry. No two patterns share one. The site looks the ID up in Kegel's library when a pattern is saved: an ID Kegel does not have is refused, while a different name or an unanswered lookup only warns.

**In Code**: `OilPattern.KegelId`

---

### Custom Pattern

**Definition**: An oil pattern created outside the Kegel catalog, typically configured directly by a tournament director or house mechanic. Identified by the absence of a Kegel Pattern ID.

---

### Oil Pattern

**Definition**: A named, catalogued set of lane oil application parameters used in a tournament. Characterised by its length (feet), total oil volume (mL), Left Ratio, and Right Ratio. May correspond to a Kegel public pattern (identified by a Kegel Pattern ID) or be a Custom Pattern. Staff see the length as **Distance**.

The patterns on file form NEBA's pattern library. A name is at most 63 characters, the length at most 60 feet, the volume below 100 mL and each ratio below 100. A change to a pattern shows on every Tournament that uses it. A pattern cannot be deleted while a Tournament uses it.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `OilPattern` (entity)
- Identity type: `OilPatternId` (ULID-backed strongly-typed ID)

---

### Tournament Oil Pattern

**Definition**: The association between a Tournament and an Oil Pattern for one or more Tournament Rounds. A Tournament has one Oil Pattern today, applied to qualifying and match play; the record of rounds allows a different pattern for each later. It is set and removed in the Tournament Portal by a holder of the Set Lane Pattern permission, at any time.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentOilPattern` (association entity)

---

### Oil Pattern Reveal Policy

**Definition**: The rule deciding whether a Tournament's oil pattern details, such as its name or Kegel link, are visible to a given caller: they're visible when the caller holds the Set Lane Pattern permission, when the tournament has no reveal date set, or once the reveal date has passed. No other permission is enough, including those that manage tournaments. The length and ratio categories always show.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `OilPatternRevealPolicy` (static domain service)
- Reveal date: `Tournament.OilPatternRevealDateTime`

---

### Oil Pattern Announcement

**Definition**: The one-time Discord post in the public news channel saying a Tournament's oil pattern has been revealed, with a link to the tournament page. It is sent shortly after the reveal date passes, only for a Tournament that has an oil pattern assigned, and never more than once for the same Tournament. It names the Tournament but does not describe the pattern.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `Tournament` (state and scheduling rule)
- Announced time: `Tournament.OilPatternAnnouncedAtUtc`
- Scheduling rule: `Tournament.GetOilPatternAnnouncementTime`

---

### Tournament Artifact

**Definition**: A file that belongs to one [Tournament](#tournament): a results sheet, a financial report, a USBC form. It has a name, a [category](#artifact-category), an [audience](#artifact-audience), and optionally the [Squad](#squad) it is about. It records who added it and when. The [Stored File](#stored-file) only says where the bytes are.

**Rules**:

- Staff cannot change an uploaded file. To change it, delete the artifact and upload again
- A saved copy of a [Finals Report](#finals-report) is the exception: remaking it replaces the file, keeping the artifact and what staff set on it. A copy whose scores or match play have since changed is marked outdated until it is remade
- An upload never replaces another file, even when the two look like the same report
- Deleting a tournament deletes its artifacts and their files

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentArtifact` (aggregate root)
- Identity type: `TournamentArtifactId` (ULID-backed strongly-typed ID)

---

### Finals Report

**Definition**: A sheet printed for a [Tournament](#tournament)'s finals, made from what the tournament holds at that moment.

| Report | What it shows | Public copy |
| --- | --- | --- |
| Cut Sheet | Who made the finals from each squad, the side cuts and at large | Yes |
| Match Play Bracket | Seeds, scores and winners; for an eliminator, each round in score order | Yes |
| Finals Recap Sheet | One sheet for each match of a round, to write scores on | No |

**Rules**:

- A public copy is a [Tournament Artifact](#tournament-artifact). There is at most one of each report for a tournament
- A copy is saved only once the report is final and the tournament is completed. Staff may also save for a truncated tournament

**In Code**: `FinalsReport` (SmartEnum), `TournamentArtifact.Report`

---

### Artifact Category

**Definition**: What a [Tournament Artifact](#tournament-artifact) is about.

| Category | Meaning |
| --- | --- |
| Results | Cut sheets, standings and other results |
| Financial | Money paid in and out |
| USBC | Forms and reports for USBC |

**In Code**: `ArtifactCategory` (SmartEnum), `TournamentArtifact.Category`

---

### Artifact Audience

**Definition**: Who can see a [Tournament Artifact](#tournament-artifact).

| Audience | Meaning |
| --- | --- |
| Public | Anyone, on the tournament's page |
| Staff only | Signed-in staff who may view artifacts |

**In Code**: `ArtifactAudience` (SmartEnum), `TournamentArtifact.Audience`

---

## Fines

### Fine Template

**Definition**: An entry in the list of fines: something a bowler can be fined for, with a name, a description and a default amount. Staff pages call these "the list of fines". A retired entry stays on record and cannot be given. One that has been given can be retired, not deleted.

**In Code**:

- Namespace: `Neba.Api.Features.Fines.Domain`
- Type: `FineTemplate` (aggregate root)
- Identity type: `FineTemplateId` (ULID-backed strongly-typed ID)
- Operations: `FineTemplate.Create(...)`, `FineTemplate.Update(...)`, `FineTemplate.EnsureCanDelete(hasBeenGiven)`

---

### Bowler Fine

**Definition**: One fine given to one bowler at a [Tournament](#tournament), optionally on a [Squad](#squad). It keeps its own copy of the name and amount, so a later change to the list leaves it alone. It can be paid in full in cash, waived with a reason, changed while unpaid, or deleted if it was entered by mistake.

**Rules**:

- A tournament takes fines once it starts, unless it is cancelled
- A completed tournament takes no new payments, and a payment made at one cannot be undone
- A bowler can also pay between tournaments, which has a date and no tournament

**In Code**:

- Namespace: `Neba.Api.Features.Fines.Domain`
- Type: `BowlerFine` (aggregate root)
- Identity type: `BowlerFineId` (ULID-backed strongly-typed ID)

---

### Fine Status

**Definition**: Whether a [Bowler Fine](#bowler-fine) is still owed.

| Status | Meaning |
| --- | --- |
| Unpaid | The bowler owes it |
| Paid | Paid in full, in cash |
| Waived | The bowler was let off, with a reason. It cannot be undone |

**In Code**: `FineStatus` (SmartEnum), `BowlerFine.Status`

---

## Series

The **Vincent Hall Memorial Series** (formerly the Paul Forry Memorial Cup) is a sponsor-funded competition that runs across chosen NEBA tournaments in one season. Bowlers qualify by finishing position, are cut down by squad score over one or more Survivor Rounds, and are ranked and paid by tournament position in a Placement Round. A Series may also have a **Finale**, a last event bowled outside the system. If it does, the top finishers of the Placement Round go to it and its result sets their final order. If it does not, the Placement Round positions are the final standings and everyone is paid from them. Earlier Series had no Finale. The system tracks the field at each stage, the prize amount set for each Series Position and the payout each bowler was awarded.

**Series** here means the Vincent Hall competition only. The chain of editions of one tournament type, used for Defending Champions, is built from each tournament's **Previous Tournament**. (In tournament money, **Lineage** means what NEBA pays a bowling center for games bowled; see the Tournament Portal design guide, D-60.) A Series bowler is not the same as a Defending Champion.

**Rules basis**: the posted 2025 Series rules (the reference instance), the special tournament committee (which sets the prize amounts together with the sponsor), and USBC rules, which outrank tournament rules. The Tournament Rules do not yet cover the Series.

**Worked example (2025, with a Finale)**: eight Qualifying Events (62 bowlers at most; team events count teams, so a Trios slot is three bowlers), then two Survivor Rounds (62 cut to 40, then 40 cut to 20, each on the 9 AM squad), then a Placement Round that ranks the 20 by tournament position. The top 4 go to the Finale on Saturday 9/27/2025 at 2:00 PM, and positions 5 to 20 are paid in order. **Without a Finale**, the same Stages run, and the Placement Round positions 1 to 20 are the final standings and are paid directly. A Series may also run Qualifying Events straight into a Finale with no Survivor Round, or have no Placement Round yet while it is being set up.

Phase 1 stores the configuration, phase 2 computes the field and each Stage's output, and phase 3 adds the Finale, the Prize Fund and payouts.

---

### Series

**Definition**: A competition scoped to one season, made up of ordered Stages, each linked to one tournament, with an optional Finale. All Stages are set before the season begins. A season normally has one Series but may have more.

**Rules**:

- Open to NEBA members, judged on the end date of the qualifying tournament; a bowler who joins after that date does not qualify retroactively
- No entry fee; Series results do not award Bowler of the Year points
- The prize amount for each Series Position (the Series Prize Fund) is set per Series by the special tournament committee with the sponsor, and may be zero
- A Series may be created incomplete (for example with no Placement Stage yet); the rules below apply to the Stages it has
- The season cannot change after creation; to move a Series, delete it and create it again
- Name and logo stay editable while the Series is locked; a locked Series cannot be deleted

**In Code**:

- `Series`, `SeriesId` (`Neba.Api.Features.Series.Domain`), `series` table
- `Series.Logo` (`StoredFile?`, presentation only), `Series.Finale`, `Series.HasFinale`, `Series.IsLocked`
- `Series.BackfillAsOf`, `Series.PointsListTournamentId`, `Series.PointsListStatus`, `Series.PointsListOverrides`, `Series.Version`, `Series.FieldEntries`, `Series.Positions` (phase 2), `Series.PrizeFund`, `Series.Payouts`, `Series.FinaleOfficialAt` (phase 3)
- Inside `Neba.Api.Features.Series.*` the simple name `Series` resolves to the namespace, so use `Domain.Series`

---

### Stage

**Definition**: One tournament's role in a Series. A Stage has a kind, a position in the Series, an advancing count (except on a Placement Round), a status, and a squad designation (Survivor Rounds only).

**Rules**:

- A tournament is a Stage in at most one Series, and at most once in it
- The tournament must belong to the Series' season
- Stages follow tournament start dates; no Stage's tournament starts before the previous Stage's tournament starts (equal start dates are allowed)
- Kinds run in order: Qualifying, then Survivor, then Placement; a Series has at most one Placement Round and it is the last Stage
- A Stage's order is its position in the submitted list; a Stage keeps its ID across edits
- The Series is **locked** once any Stage leaves Pending: Stages and the Finale's existence and count cannot change, and the Series cannot be deleted. Name, logo and the Finale's date, start time and center stay editable
- A tournament that is a Stage cannot be deleted until it is removed from its Series
- A cancelled tournament keeps its Stage and its Series tag until an admin removes the Stage
- A Pending Stage whose tournament is Cancelled can be removed even while the Series is locked. The admin then runs Recompute from the Stage before it, and the Target Field shrinks

**In the UI**: a Stage shows as a *tournament*, named by its place in the season: "1st tournament", "2nd tournament". The code, the API and this document keep "Stage".

**In Code**:

- `SeriesStage`, `SeriesStageId`, `SeriesStageDefinition` (the submitted Stage), `StageTournamentFacts` (tournament data the handler reads for the checks)
- `Series.ReplaceConfiguration` saves the whole Stage list and the Finale in one pass; each error names its Stage
- `series_stages` table; a unique index on `tournament_id` backs up the one-Series rule
- Stored output (phase 2): `SeriesStage.IsStale`, `ComputedAt`, `OfficialAt`, `SlotCount`, `SurvivorOutcomes`, `Overrides`

---

### Stage Kind

**Definition**: The role a Stage plays: **Qualifying**, **Survivor** or **Placement**.

**Rules**:

- The values give the required order of kinds
- Bowlers and the posted rules call both Survivor and Placement rounds "survivor events". The system keeps them apart because they decide different things: advancement by squad score versus advancement and payout by tournament position

**In Code**: `StageKind` (SmartEnum). The API reads and writes the name; the integer values are arbitrary sequence numbers.

---

### Qualifying Event

**Definition**: A Stage where a bowler's finishing position in the tournament's final standings puts them in the Series field.

**Rules**:

1. Each Qualifying Event takes every Slot: the rows with Place at or below the Stage's advancing count. In team events the count is teams, so the slots are N times the team size
2. A slot that would go to a non-member, to a bowler already in the field, or that an admin cleared is a Vacant Slot. It is not passed down the finish list; it stays vacant for the Backfill
3. Membership is judged on the tournament's end date, so a bowler who joins during the event still takes the slot
4. After every Qualifying Event is computed, the Backfill (the point list) fills the vacant slots
5. The Target Field is the sum of all Qualifying slots. The field can exceed it (Backfill ties, an override Add)
6. A Qualifying Stage computes only when its tournament is Completed or Truncated with results recorded, and the previous Stage is Computed or Official

**In Code**: `StageKind.Qualifying`, `SeriesStage.SlotCount` (slots at last compute). The rules run in `Series.Recompute` and the Advance methods; the Stage's output is its `SeriesFieldEntry` rows.

---

### Survivor Round

**Definition**: A Stage whose tournament has a designated squad. Bowlers advance by their total score over the squad's block of games.

**Rules**:

1. Only bowlers in the Series Field may advance, and they advance on Block Total over the designated squad
2. All ties at the cut advance. If fewer bowlers bowl than the number advancing, everyone who bowled advances
3. A bowler who does not bowl is eliminated and no alternate takes the spot. A bowler cannot re-enter the designated squad, and the squad score is the score
4. A bowler who starts the squad and does not finish is scored on the games bowled
5. No payout is made at a Survivor Round
6. A person marks the Stage Official after review (see Stage Status)
7. A Survivor Stage computes only when its tournament is Completed or Truncated with results recorded, the previous Stage is Computed or Official, its squad is resolved, and the squad has at least one score row. Until then it is Pending
8. An admin cannot override a Survivor Stage

**In Code**: `StageKind.Survivor`, `SurvivorOutcome`, `SeriesStage.SurvivorOutcomes`.

---

### Placement Round

**Definition**: The final Stage. It uses the whole tournament and has no designated squad. Remaining Series bowlers are ranked by how far they got in the tournament. With a Finale, the top finishers go to it and the rest are paid by Series Position. Without one, these positions are the final standings.

**Rules**:

1. Match play bowlers rank first, by their elimination round: the champion, then the loser of the final, then those who lost in the round of 4, 8, 16, 32 and so on. Within one round, the higher score in the lost match ranks first
2. Bowlers who did not make match play rank next, by finishing place; those with no place by highest qualifying block, then that block's high game
3. A Series bowler who advanced and does not bowl is ranked after every Series bowler who bowled, alphabetically by last name then first name, and still receives a Series Position
4. With a Finale, the top N Series bowlers go to it and the rest are paid by Series Position in that order; without one, every Series bowler is paid by Series Position
5. Everyone who advanced to the Placement Round receives a Series Position and its payout, which may be zero
6. Marking the Placement Round Official saves the payouts it settles: every position below the finalist cut, or every position when there is no Finale
7. A Placement Stage has no advancing count; the Finale's finalist count belongs to the Finale
8. Remaining ties fall back to finishing place, then bowler ID. Positions are unique; staff settle tied money in the prize amounts
9. Match play is read from the Software until the website records it. If it cannot be read, nothing is calculated or saved

**In Code**: `StageKind.Placement`, `SeriesPosition` (`Position`, `ComputedPosition`, `Bowled`, `IsFinalist`), `Series.Positions`.

---

### Placement Play

**Definition**: How the bowlers did in the Placement Round's tournament beyond their finishing places: how far each got in match play, and each bowler's highest qualifying block.

**Rules**:

1. It orders the Series Positions; it is not stored
2. When it cannot be read, nothing is calculated or saved

**In Code**: `PlacementPlay` (`MatchPlay`, `Blocks`, `Problem`).

---

### Match Play Finish

**Definition**: Where a bowler's match play ended: the number of bowlers left at that round, and the score from the match lost (the champion's from the last match won). The score is absent when none was recorded, as in a Baker final.

**In Code**: `MatchPlayFinish` (`Round`, `Score`, `ChampionRound`).

---

### Qualifying Block

**Definition**: A bowler's highest qualifying block in a tournament and that block's high game. It ranks Placement Round bowlers who have no finishing place.

**In Code**: `QualifyingBlock` (`Score`, `HighGame`).

---

### Advancing Count

**Definition**: How many bowlers (or teams) a Stage sends on.

**Rules**:

- Required and above zero on Qualifying (top N; teams count N times team size) and Survivor Stages
- Survivor counts decrease from one Survivor Round to the next, and never make the field larger (ties can exceed the count)
- A Placement Stage has none

**In Code**: `SeriesStage.AdvancingCount` (`int?`, null on Placement). The Finale's finalist count is a separate term.

---

### Squad Designation

**Definition**: The squad a Survivor Round uses. It is **Described** (a date and start time, the way bowlers say it, such as "the 9 AM squad on 7/12") until it is **Resolved** to a squad (`SquadId`).

**Rules**:

- Required on a Survivor Stage and not allowed on any other kind; date and start time go together
- The squad date must fall within the tournament's dates; a second day of a multi-day tournament is allowed
- It is described when the Stage is configured, because squads only exist once the desktop software sends the tournament's squads
- It resolves automatically when exactly one squad of the tournament matches by Eastern date and start time, to the minute. If none or several match, the Stage Needs Squad and an admin can pick one. A Survivor Round with an unresolved designation is never processed
- If a resolved squad later vanishes (the squads changed), the designation reverts to Described, the Stage becomes Stale, and its stored output stays

**In Code**: `SquadDesignation` (value, `Date`, `StartTime`, `SquadId?`, `IsResolved`). `SquadId` is null while Described.

---

### Stage Status

**Definition**: Where a Stage is in processing: **Pending**, **Computed** or **Official**.

**Rules**:

- A Stage starts Pending. It becomes Computed when its output is first worked out
- Any non-Pending Stage locks the Series
- **Official** means the output is settled and no longer changes on its own. Only a confirmed Recompute resets it to Computed
- A person with `Series.MakeStageOfficial` (Admin, Webmaster, Manager, Tournament Director) marks a Computed Stage Official after reviewing its output. Nothing makes a Stage Official on its own
- A Stage can be marked Official only while it is Computed and not Stale. Marking an Official Stage again does nothing
- The public Series page shows a Stage's results only once it is Official, so the review window is the time the Stage stays Computed. An Official Stage opens with its results showing, and a visitor can collapse it.
- The point list has the same three statuses and its own Official mark; it needs every Qualifying Stage to be Official. No Qualifying Stage waits for it. A Survivor or Placement Stage can be marked Official only after it
- A Stage becomes Official only after every earlier Stage is Official
- Marking the Placement Round Official also saves its payouts, and is refused when a position it settles has no prize amount. The mark and the payouts save together or not at all. A Recompute that reaches an Official Placement Round needs confirmation and clears the saved payouts, finalist replacements, Finale Finishing Order and the Finale's Official mark
- The Finale is not a Stage; it records only when it became Official (`Series.FinaleOfficialAt`)
- A job writes a Stage's output only while the Stage is not Official. A result event for an Official Stage re-runs the computation in memory and only marks the Stage Stale if the output differs
- A Stale Stage cannot be marked Official until a Recompute clears the mark

**In Code**: `StageStatus` (SmartEnum: `Pending`, `Computed`, `Official`), `SeriesStage.Status`, `ComputedAt`, `OfficialAt`. `Series.MakeOfficial` marks a Stage Official; `StageAdvancementResponse.CanMakeOfficial` says whether a Stage is ready. The old make-official job was removed. `UseSeriesRemoveMakeOfficialJob` deletes its recurring entry from Hangfire; delete that call once every environment has deployed it.

---

### Series Field

**Definition**: The bowlers still alive in the Series at a Stage.

**Rules**:

- Stored at each Stage boundary, so a bowler who was told they advanced is not moved by a later correction; a correction goes through an explicit admin recompute, like `BowlerSeasonStats`
- A bowler cannot hold two slots at the same Qualifying Event or in the Backfill
- Each member of the field is a Series Field Entry

**In Code**: `Series.FieldEntries`, `series_field_entries` table. The field after a Survivor Round is the bowlers whose `SurvivorOutcome.Advanced` is true.

---

### Backfill

**Definition**: The Bowler of the Year point list: the step between the Qualifying Stages and the Survivor Stages that fills the vacant Qualifying slots from open-category Bowler of the Year points. Every Series with a Qualifying Stage has one; with no vacancies it is empty.

**Rules**:

- It has its own status (see Stage Status), Official mark, Recompute and Stale mark
- The points date is the end date of the Points Tournament. It is stored as `BackfillAsOf` and reused by every recompute, never "now"
- A candidate has more than zero open Bowler of the Year points as of that date, is a member on that date, is not already in the field, and was not cleared by an override
- Ties at the cutoff all advance. The vacancies are the total across all Qualifying Stages
- Open points come from website results of Completed and Truncated stats-eligible tournaments through the points date, except the Series' own Survivor and Placement tournaments, with the Tournament of Champions double-dip exclusion. The legacy side-cut bonus is not reproduced (see Rules Gaps)
- It computes once every Qualifying Stage has computed, and either there are no vacancies, or the Points Tournament is finished with results and so is every stats-eligible tournament in the season up to its end
- A points date before 2026 is picked by hand: the website adds nobody
- An override Add counts toward the vacancies. It may exceed them. An override Clear bars the bowler from the list
- A Qualifying Stage override Add does not fill a vacant slot

**In the UI**: the *Bowler of the Year point list*, and `BackfillPoints` as "Bowler of the Year points". The code and this document keep "Backfill" for the calculation and "point list" (`PointsList`) for the step.

**In Code**: `Series.BackfillAsOf`, `Series.PointsListStatus`; Backfill entries are `SeriesFieldEntry` rows with no source Stage, no place, and `BackfillPoints` set. The two advancement reads return them as the `PointsList` object.

---

### Points Tournament

**Definition**: The tournament whose end date the point list uses for points and memberships. The last Qualifying tournament unless the Series chooses another.

**Rules**:

- A chosen tournament is in the Series' season, counts toward stats, is not Cancelled, is the last Qualifying tournament or ends on or after it, and ends before the first Survivor tournament starts (else the Placement tournament), unless it is the last Qualifying tournament
- It need not be a Stage of the Series, and may belong to another Series
- The choice stays editable on a locked Series until the first Survivor Stage (else the Placement Stage) is Official. A change recalculates the list at once; changing an Official list needs confirmation
- If it stops being valid, the list does not compute, and a computed list is marked Stale
- It cannot be deleted while a Series uses it

**In Code**: `Series.PointsListTournamentId` (null means the last Qualifying tournament), `Series.SetPointsListTournament`, `Series.RecalculatePointsList`.

---

### Point List Override

**Definition**: An admin change to the point list: **Add bowler** or **Clear**.

**Rules**:

- **Add**: any bowler not already in the field, with points above zero and a reason
- **Clear**: removes a calculated bowler and bars them from the list
- Only while the list is Computed, with `Series.ManageAdvancement`. It survives every recompute until removed
- The public page does not tell a picked bowler from a calculated one

**In Code**: `PointsListOverride` (`BowlerId`, `Kind`, `Points`, `Reason`, `CreatedBy`, `CreatedAt`, `Applied`), `series_points_list_overrides` table.

---

### Slot

**Definition**: One place in the Series Field that a Qualifying Stage gives out.

**Rules**:

- A Slot is a result row with Place at or below the Stage's advancing count. Ties at the count all count
- In a team event the Stage gives N teams times the team size
- A Slot that cannot be filled is a Vacant Slot

**In Code**: `SeriesStage.SlotCount` (slots when last computed).

---

### Vacant Slot

**Definition**: A Slot whose bowler is not a member on the tournament's end date, or is already in the field, or was cleared by a Stage Override.

**Rules**:

- It is not passed down the finish list
- It is a count only; nothing is stored per vacant slot. The Backfill fills it
- A Series Field Entry added by an override does not fill it

**In Code**: `VacantSlotCount` in the advancement read: `SlotCount` minus the entries with `ViaOverride` false.

---

### Series Field Entry

**Definition**: A bowler's place in the Series Field, and where it came from.

**Rules**:

- The source is a Qualifying Stage or the Backfill
- A Stage entry holds the bowler's place. A Backfill entry holds the Backfill points
- An entry added by an override is marked

**In Code**: `SeriesFieldEntry` (`BowlerId`, `SourceStageId` (null for the Backfill), `Place`, `BackfillPoints`, `ViaOverride`), `SeriesFieldEntryId`, `series_field_entries` table.

---

### Target Field

**Definition**: The total number of Slots across the Qualifying Stages.

**Rules**:

- The field can exceed it (Backfill ties, an override Add)

**In Code**: `TargetField` in the advancement read; the sum of the Qualifying Stages' `SlotCount`.

---

### Stage Override

**Definition**: An admin change to a Qualifying Stage's advancers: **Add bowler** or **Clear slot**.

**Rules**:

- **Add bowler**: any bowler with a result row in the Stage's tournament, at any place, member or not. It adds an entry, and the field may exceed the target
- **Clear slot**: vacates the slot and bars that bowler from the Backfill for the whole Series
- Qualifying Stages only, and only while the Stage is Computed. An Official Stage rejects them
- Only an admin with `Series.ManageAdvancement` can make or remove one. Manager does not hold it today
- Each override is stored with a reason, who made it and when
- It survives every recompute until an admin removes it
- If its target changed (for example the bowler no longer has a result row), it becomes ineffective and is skipped. It is not an error
- There is no override on a Survivor Stage

**In Code**: `StageOverride` (`BowlerId`, `Kind`, `Reason`, `CreatedBy`, `CreatedAt`, `Applied`), `StageOverrideId`, `OverrideKind` (SmartEnum: `Add`, `Clear`), `SeriesStage.Overrides`, `series_stage_overrides` table. `CreatedBy` is the user ID string, not a name.

---

### Survivor Outcome

**Definition**: A field bowler's Block Total and advanced flag at a Survivor Stage.

**Rules**:

- One per bowler who entered the Stage
- A bowler with no scores on the squad did not bowl: no Block Total, and eliminated

**In Code**: `SurvivorOutcome` (`BowlerId`, `BlockTotal`, `Advanced`), `series_survivor_outcomes` table.

---

### Block Total

**Definition**: The sum of a bowler's games on the Survivor Stage's designated squad.

**Rules**:

- A partial squad counts as bowled
- No games means the bowler did not bowl

**In Code**: `SurvivorOutcome.BlockTotal` (`int?`, null when the bowler did not bowl).

---

### Needs Squad

**Definition**: A Survivor Stage whose Squad Designation is unresolved, or whose resolved squad no longer exists.

**Rules**:

- The Stage cannot compute until an admin picks a squad or one matches automatically
- A Stage with no match is not an error; it stays Pending

**In Code**: `NeedsSquad` in the advancement read.

---

### Stale

**Definition**: A Stage whose stored output may differ from a fresh computation, so an admin should review it. Three things set it: an earlier Stage changed after this Stage became Official, a re-sent result event gives a different output for an Official Stage, or a resolved squad vanished.

**Rules**:

- Sticky: cleared only by a forced Recompute, or by a recompute that changes the output
- Stored output stays as it is until an admin recomputes

**In Code**: `SeriesStage.IsStale`, `MarkStale`, `ClearStale`.

---

### Recompute

**Definition**: An admin action that works a Stage and every later Stage out again from the stored results and overrides.

**Rules**:

- Starts from the chosen Stage; a catch-up after the 1.3.0 deploy is Recompute from the first Stage
- Asks for confirmation when Official Stages in the range would reset to Computed
- A Recompute of an Official Stage resets it and clears its Stale mark
- A confirmed Recompute that reaches an Official Placement Round also clears the saved payouts (with their overrides), the finalist replacements, the Finale Finishing Order and the Finale's Official mark. The confirmation says what will be cleared. The Prize Fund is kept. A job never clears any of these
- Needs `Series.EditSeries`

**In Code**: `Series.Recompute`; the endpoint is `POST /series/{id}/stages/{stageId}/recomputations`.

---

### Version

**Definition**: The concurrency token on the Series.

**Rules**:

- Admin writes carry the Version they read. A mismatch is a conflict (409) and the admin reloads
- It changes on every advancement, Prize Fund, payout and Finale write and every Stage-list change, not on rename, logo or Finale reschedule
- A recompute that changes nothing writes nothing

**In Code**: `Series.Version`, `Series.EnsureVersion`.

---

### Series Position

**Definition**: A bowler's rank in the Series. It comes from the Placement Round, or from the Finale Finishing Order for finalists.

**Rules**:

- Series Positions are unique
- With a Finale, finalists' positions are provisional until the Finale is Official; without one, positions are final once the Placement Round is Official
- Positions stay distinct when bowlers tie; only the money is split (see Payout Override)
- A Finalist Replacement swaps two bowlers' positions. The Computed Position does not change

**In Code**: `SeriesPosition` (`BowlerId`, `Position`, `ComputedPosition`, `FinalePosition`, `Bowled`, `IsFinalist`), `series_positions` table.

---

### Computed Position

**Definition**: The Series Position the last Placement Round computation gave a bowler. It is kept so a Finalist Replacement does not make the Placement Round look Stale, and so a Recompute can restore it.

**In Code**: `SeriesPosition.ComputedPosition`.

---

### Finale

**Definition**: The optional last event of a Series, bowled outside the system after the Placement Round. It has its own date, start time and host bowling center (the center can be set later). It is not a tournament and is not linked to one. Its name is always "{Series name} Finale".

**Rules**:

- A Series has a Finale exactly when it has one; there is no separate flag
- The **finalist count** is above zero and no larger than the last Survivor Stage's count (no upper limit when there is no Survivor Round)
- No Stage can come after the Finale: every Stage's tournament ends on or before the Finale's date (the Finale can run the same day, after the last Stage)
- Survivor Rounds and a Placement Round are optional before a Finale
- A newly chosen host center must exist and be Open; a center already on the Finale stays valid if it later closes
- Locked once processing begins, except its date, start time and center, so a Finale can be rescheduled
- A finalist who cannot attend can be replaced (see Finalist Replacement)
- After the Finale is bowled, an admin enters the Finale Finishing Order and marks the Finale Official, which saves the finalists' payouts and makes the order public
- A Finale without a Placement Round has no replacement, order or payouts, because no Series Positions exist
- It appears as its own card in the tournament list on both tabs, with the Series logo, date, start time and host (or "Host center to be announced")

**In Code**:

- `SeriesFinale` (value owned by the Series), `SeriesFinaleDefinition` (the submitted Finale; null on a command means no Finale)
- `Series.Finale`, `Series.HasFinale`; stored in the `finale_*` columns of the `series` table, with a check that the count, date and start time are all set or all empty
- `Series.FinaleOfficialAt`; `Series.ReplaceFinalist`, `Series.SetFinaleOrder`, `Series.MakeFinaleOfficial`

---

### Finalist Replacement

**Definition**: Swapping a finalist who will not bowl the Finale with a bowler below the cut. The two trade Series Position and finalist status.

**Rules**:

- Only with a Finale, after the Placement Round is Official and until the Finale is Official
- The best-placed non-finalist is the usual choice; a later one can be chosen
- A saved payout stays with its position, so it moves to the other bowler
- It clears an entered Finale Finishing Order
- Swapping the same two back undoes it
- Needs `Series.ManageFinale`

**In Code**: `Series.ReplaceFinalist`; `POST /series/{id}/finale/replacements`.

---

### Finale Finishing Order

**Definition**: The order the finalists finished the Finale, first place first. It sets Series Positions 1 to the number of finalists.

**Rules**:

- Requires an Official Placement Round and lists exactly the current finalists
- Saved but not public until the Finale is Official
- Changing the order of an Official Finale needs confirmation; it clears the finalist payouts and returns the Finale to not Official
- Needs `Series.ManageFinale`; marking the Finale Official needs `Series.MakeStageOfficial` and is refused while the Placement Round is Stale

**In Code**: `SeriesPosition.FinalePosition`, `Series.SetFinaleOrder`; `PUT /series/{id}/finale/finishing-order` and `PUT /series/{id}/finale/official`.

---

### Series Champion

**Definition**: Position 1 of the Finale Finishing Order once the Finale is Official, or Position 1 of the Placement Round once it is Official when the Series has no Finale. This is distinct from the NEBA Title.

**Rules**: the defending Series Champion is shown on the website only and has no other benefit.

**In Code**: `SeriesPayoutRules.IsChampion`; `SeriesAdvancersResponse.Champion`.

---

### Prize Fund

**Definition**: The amounts a Series sets aside by Series Position. Each entry is a Series Prize. The special tournament committee sets them with the sponsor.

A Series Prize Fund is not a tournament's prize fund (the money a tournament pays out, which NEBA Added Money goes into).

**Rules**:

- A position with no entry is "not set", which differs from zero
- Editable at any time and saved as a whole. Changing it never changes a saved Series Payout
- Entries beyond the Placement Round field are ignored
- Needs `Series.ManagePayouts` to change
- Public from the first saved amount until it is paid: every entry until the Placement Round is Official, then the Finale positions only, and nothing once the Finale is Official (or the Placement Round, with no Finale)

**In Code**: `Series.PrizeFund`, `Series.SetPrizeFund`, `series_prizes` table; `GET`/`PUT /series/{id}/prize-fund`; `SeriesAdvancersResponse.PrizeFund` (public).

---

### Series Prize

**Definition**: What one Series Position is worth. It names no bowler.

**Rules**: zero or more, at most 99,999.99, with at most two decimals. Positions run from 1 to 200.

**In Code**: `SeriesPrize` (`Position`, `Amount`), `SeriesPrizeDefinition` (the submitted row).

---

### Series Payout

**Definition**: What a bowler was awarded for a Series Position.

**Rules**:

- Saved when the step that settles the position is marked Official: the Placement Round below the finalist cut (every position with no Finale), the Finale for the finalists
- Starts from the Series Prize, unless a Payout Override gives another amount. A zero prize saves a zero payout
- One payout per Series Position and one per bowler in a Series
- Kept for good. Only a confirmed Recompute, or a confirmed change to an Official Finale Finishing Order, clears payouts
- A holder of `Series.ManagePayouts` can correct the amount at any time; no position, payee or Official mark changes
- Counts in the bowler's Tournament Winnings for the season, added when read
- The record a later 1099 report will read; there is no payment status

**In Code**: `SeriesPayout` (`Position`, `BowlerId`, `Amount`), `Series.Payouts`, `series_payouts` table; `Series.SetPayoutAmounts`; `PUT /series/{id}/payouts`.

---

### Payout Override

**Definition**: An amount given in place of the Series Prize when a step is marked Official, for example to split the money for a tie.

**Rules**:

- Ties split money only: positions stay distinct (7th and 8th), and there is no tied position or "T-7th"
- Every settled position still needs a Series Prize
- The overrides need not add up to the Prize Fund amounts
- Needs `Series.ManagePayouts`. Only changed amounts are sent
- Marking an already Official step again with different amounts is refused

**In Code**: `SeriesPayoutAmountDefinition`; the `Amounts` input on the two Mark official requests.

---

### Series Computation (phase 2)

**Definition**: How a Series' fields and positions are worked out.

**Rules**:

- **Replayable**: the field at each Stage is a function of the Stages before it, the results through it, and the Stage Overrides. A qualifying slot depends on earlier qualifiers (the overlap rule), so the work folds over the Stages in order. A result event, a Recompute and the catch-up after the 1.3.0 deploy all call the same function
- **Automatic**: runs when results are recorded for a Stage's tournament, when squads change, when squad scores are replaced, and when season stats are generated. A Recompute remains for corrections
- A Stage computes only when its tournament is Completed or Truncated with results recorded, the previous Stage is Computed or Official, and, for a Survivor Stage, its squad is resolved and has scores. A Stage that cannot compute is Pending
- Qualifying Stages need result places alone; no stats. The Backfill needs stats
- Placement ranking is `TournamentResult.Place`, filtered to the Series field, with bowlers who did not bowl ranked last alphabetically
- Survivor scoring takes whatever games a bowler has bowled on the designated squad, so a partial squad counts
- Team bowlers share a result place; bowlers with place N or better qualify. This assumes unique places per team and is revisited when `Entry` is modeled
- A tournament completed before the 1.3.0 deploy is not caught up automatically: an admin runs Recompute from the first Stage. No feature flag gates this

**In Code**: `Series.Recompute` and the Advance methods in `Series.Advancement.cs`; one pure computation per Stage kind (`QualifyingComputation`, `BackfillComputation`, `SurvivorComputation`, `PlacementComputation`). Events: `TournamentResultsRecorded`, `TournamentSquadsChanged`, `SquadScoresReplaced`, `SeasonStatsGenerated`.

---

### Series Rules Gaps (NEBA practice, not yet codified)

These are decisions the posted rules do not state. They are recorded here until the rules are written.

1. **Bowler of the Year category**: the posted rules say "Bowler of the Year points". NEBA practice: the open category
2. **Ties in the Backfill**: not posted. NEBA practice: all ties advance
3. **Fewer bowlers than the cut**: the posted rules give only an example. NEBA practice: everyone who bowled advances
4. **Ties generally**: standard NEBA tie-breaking applies. Squad cuts include all ties, and standard tie-breaking applies where a unique position is needed (the Placement Round and the Finale order)
5. **Partial squads**: not posted. NEBA practice: games bowled up to that point count as the score
6. **Placement Round no-shows**: not posted. NEBA practice: ranked after all who bowled, alphabetically by last name then first name, and they still receive a Series Position
7. **Prize Fund**: not in the rules. Set per Series by the special tournament committee with the sponsor, and an amount may be zero
8. **Membership**: open to members, judged on the qualifying tournament's end date, with no retroactive membership. This replaces the earlier "start date"
9. **The Finale is optional**: the 2025 posted rules have one; earlier Series had none. Without a Finale, the Placement Round positions are the final standings and every bowler is paid by Series Position
10. **The Finale is its own event** with a date, start time and host center, and can be rescheduled after processing begins
11. **Official was called Announced**: earlier drafts used "Announced" with an admin Announce action. The word was dropped because it clashes with Discord announcements, with a tournament being "completed", with the Locked badge, and with how the public reads it. A Stage becomes Official when a person marks it after review. An earlier version made it Official on a timer (the Grace Period), and that was removed so a person checks the output first
12. **Placement ties** break by bowler ID
13. **A Survivor Stage waits for at least one score row** on its squad before it computes
14. **A re-sent result event on an Official Stage** re-runs the computation in memory and only marks the Stage Stale. It writes no output
15. **An override Add does not fill a vacant slot**; the field may exceed the target
16. **Bowler of the Year side-cut bonus**: the legacy total adds a side-cut bonus that website results cannot reproduce. The Backfill uses website points without it, and a parity test compares the result with the official total at season end
17. **No Survivor override**: a future permission can add it
18. **No bowler merge flow exists yet**. When it does, it must move the `BowlerId` columns of `series_field_entries`, `series_survivor_outcomes`, `series_positions`, `series_stage_overrides` and `series_payouts`
19. **Finalist Replacement** is not posted. NEBA practice: a finalist who cannot attend swaps Series Position and payout with a bowler below the cut

---

## Side Cuts

### Side Cut

**Definition**: A named, reusable eligibility predicate that identifies a subgroup of bowlers who qualify for an alternative advancement path in a tournament round. A Side Cut has its own Cut Line, evaluated independently of the Main Cut. Each Side Cut has an **abbreviation**, such as W, SS or SR, that marks its bowlers in a list; it is required, and no two Side Cuts share one. Each Side Cut is assigned a Display Color used to visually identify qualifying entries on operational screens such as check-in. A Side Cut may be marked **inactive** to exclude it from tournament configuration without deleting it.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `SideCut` (sealed class)
- Identity type: `SideCutId` (ULID-backed strongly-typed ID)
- Property: `SideCut.Abbreviation` (`string`)

---

### Tournament Side Cut

**Definition**: A Side Cut that one Tournament has, with a **priority** and a **ratio**. A bowler belongs to the Side Cut with the lowest priority number they fit, on the day they bowl, and to no other. Side Cuts with the same priority number are **combined**: they make one pool with one ratio. The ratio says how many entries in the Side Cut, or pool, make one spot: 7 means 1 spot for every 7. Team tournaments have none, and they cannot change once a Tournament is Completed, Truncated or Cancelled.

A Tournament linked from the management software starts with the usual Side Cuts for its Tournament Type.

**In Code**:

- Namespace: `Neba.Api.Features.Tournaments.Domain`
- Type: `TournamentSideCut` (child of the `Tournament` aggregate)
- Properties: `SideCutId`, `Priority`, `Ratio`
- Operations: `Tournament.SetSideCuts`, `Tournament.UseStartingSideCuts`, `Tournament.FollowTypeChange`
- Starting set: `StartingSideCuts`; who goes where: `SideCutPlacement`

---

### Side Cut Profile

**Definition**: One kind of bowler the side cuts tell apart, such as a woman aged 50 to 59, with the side cuts that kind fits. The Side Cuts page lists them under "Who goes where".

**In Code**: `SideCutProfile` in `Neba.Api.Features.Tournaments.Domain` (value object, worked out from the side cuts' criteria). The list keeps the side cuts in their `SideCut.DisplayOrder`.

---

### Display Color

**Definition**: A color value assigned to a Side Cut used to visually distinguish its qualifying entries in tournament management interfaces. Display Color is a property of the Side Cut itself, not of the bowler or the entry.

**In Code**: `SideCut.Indicator` (`System.Drawing.Color`)

---

### Cut Line

**Definition**: The minimum score required to advance through a cut. Each Side Cut has its own Cut Line, evaluated independently of the Main Cut. See also: **Main Cut**.

**In Code**: Not yet modeled.

---

### Main Cut

**Definition**: The primary advancement threshold for a tournament round, applied to all competing bowlers regardless of Side Cut eligibility.

**In Code**: Not yet modeled.

---

### Side Cut Criterion Group

**Definition**: An ordered collection of one or more Criteria within a Side Cut, evaluated together using the group's own Group Operator. A Side Cut contains one or more Criterion Groups. The results of all groups are combined at the top level using the Side Cut's Group Composition Operator.

**In Code**: `SideCutCriteriaGroup` in `Neba.Api.Features.Tournaments.Domain`.

---

### Group Composition Operator

**Definition**: The `LogicalOperator` applied at the Side Cut level to combine the results of its Criterion Groups. Uses `And` (every group must match) or `Or` (at least one group must match).

**In Code**: `SideCut.LogicalOperator` in `Neba.Api.Features.Tournaments.Domain`. Uses `LogicalOperator` from `Neba.Api`.

---

### Group Operator

**Definition**: The `LogicalOperator` applied within a Criterion Group to combine its individual Criteria. Uses `And` (every criterion must match) or `Or` (at least one criterion must match).

**In Code**: `SideCutCriteriaGroup.LogicalOperator` in `Neba.Api.Features.Tournaments.Domain`. Uses `LogicalOperator` from `Neba.Api`.

---

### LogicalOperator

**Definition**: A SmartEnum used by both the Group Operator and the Group Composition Operator to express how conditions are combined. Two values are actively used in Side Cut eligibility evaluation:

| Value | Meaning |
| --- | --- |
| `And` | All conditions in the group must be satisfied |
| `Or` | At least one condition in the group must be satisfied |

> `Not` is defined in code but is **not used** in Side Cut eligibility evaluation — reserved for possible future use.

**In Code**:

- Namespace: `Neba.Api`
- Type: `LogicalOperator` (SmartEnum, string-valued)

---

### Criterion

**Definition**: A single, testable condition evaluated against a bowler to determine eligibility within a Criterion Group. A Criterion consists of a Criterion Type, a Criterion Value, and an Age Operator (for age-based Criterion Types only).

**Criterion Types**:

| Type | Evaluation | Notes |
| --- | --- | --- |
| `MinimumAge` | `Participation Age >= CriterionValue` | Examples: Senior (50), Super Senior (60) |
| `MaximumAge` | `Participation Age <= CriterionValue` | Value is the oldest eligible age. "Under 18" stores `17` |
| `Gender` | Bowler's registered gender must match the specified value | |

> **Convention**: Both `MinimumAge` and `MaximumAge` are stored and evaluated as **inclusive** bounds. When NEBA rules express eligibility as "under 18," the stored criterion value is `17` — the oldest eligible age — not `18`. The Criterion Type name (`MaximumAge`) is the authoritative semantic; the stored value is always inclusive.

**In Code**: `SideCutCriteria` in `Neba.Api.Features.Tournaments.Domain`. The current implementation models criteria as nullable fields on a single type: `MinimumAge`, `MaximumAge`, and `GenderRequirement`.

---

### Participation Age

**Definition**: A bowler's age as computed on the specific date they bowl. Used exclusively for Side Cut eligibility evaluation. A bowler who does not satisfy an age-based Criterion on their participation date is ineligible for that Side Cut on that date, regardless of whether they would qualify on a different date within the same tournament.

> **Example**: In a two-day Singles tournament, a bowler who turns 50 on day two is not in the Senior Side Cut on day one and is on day two.

**In Code**: Worked out when needed, never stored. `ListRegistrationsQueryHandler` passes the squad's date in Eastern time to `SideCutPlacement.Place`, which works out the age from the bowler's date of birth.

---

## Awards

### Season

**Definition**: The temporal boundary over which awards are calculated and assigned. A Season has an explicit start and end date rather than being derived from tournament dates, accommodating non-standard spans such as the combined 2020–2021 Season resulting from tournament cancellations.

A Season must be marked **Complete** before any awards may be assigned to bowlers. This ensures that in-progress award standings — such as a bowler currently leading Bowler of the Year — do not prematurely influence Hall of Fame point totals.

A Season is **Complete** once `CompleteSeason()` has been called; it may not be reopened. Completion carries no business-rule gate today beyond idempotency (`SeasonErrors.AlreadyComplete` on a repeat call) — the only caller is the legacy backdoor sync, which mirrors nebamgmt-v3 reporting the season done and matches the target website Season by `StartDate`/`EndDate` (Season has no `LegacyId`; see `docs/plans/software-backdoor-complete-season.md`). Same shape as `Tournament.CompleteTournament()` (see `### Tournament`): once a UI-driven completion flow replaces the backdoor as the real trigger, `CompleteSeason()` is where `SeasonCompleted` (below) should actually be raised via `AddDomainEvent(...)`, and any completion invariants beyond idempotency would move onto this method rather than the endpoint or job that calls it.

**Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated unique identifier |
| `Description` | string | Human-readable label (e.g., `"2022 Season"`, `"2020–2021 Season"`) |
| `StartDate` | date | First date of the season. Inclusive |
| `EndDate` | date | Last date of the season. Inclusive |
| `Complete` | bool | Whether the season has been closed and awards may be assigned. Defaults to `false` |

**Rules**:

- `StartDate` must be earlier than `EndDate`
- Awards may not be assigned to bowlers until `Complete` is `true`
- Once marked Complete, a Season may not be reopened
- A Tournament's dates must fall within the `StartDate` and `EndDate` of its referenced Season *(enforced at Tournament creation/update; see Tournament)*

**Relationships**:

| Related Concept | Relationship | Notes |
| --- | --- | --- |
| `Tournament` | references Season by `SeasonId` | Tournament owns the reference; Season has no knowledge of Tournaments |
| `SeasonAward` | owned by Season | Awards are assigned as children of Season after it is marked Complete |

**Domain Events**:

| Event | Trigger |
| --- | --- |
| `SeasonCompleted` | Raised when a Season is marked Complete. Downstream consumers (e.g., Hall of Fame point calculations) react to this event. **Not yet raised in code** — `CompleteSeason()` currently only flips `Complete` and returns `ErrorOr<Success>`; no aggregate in the codebase raises domain events yet (`AggregateRoot.AddDomainEvent` exists but is unused everywhere). Add this event at the same time `CompleteSeason()` gains a real, website-driven caller (see the note under Definition above) |

> **Out of Scope (Current)**: The formal definition of Tournament stat-eligibility is deferred to its modeling session. Hall of Fame point values are modeled (see `### Hall of Fame Points`). No concept of season templates or recurring schedule patterns is modeled at this time.

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Type: `Season` (aggregate root)
- Identity type: `SeasonId` (ULID-backed strongly-typed ID)
- Property: `Season.Complete` (`bool`, defaults to `false`)
- Operation: `Season.CompleteSeason()`

---

### SeasonAward

**Definition**: A record recognizing a bowler for exceptional achievement within a Season. All season award records share a common identity structure — a system-generated `Id`, a reference to the owning `Season`, and a reference to the `Bowler` receiving the award.

There is no unique constraint per award type per season — ties produce multiple winners, each represented as a distinct record.

Awards may only be assigned after the owning Season is marked **Complete**.

**Common Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated unique identifier |
| `SeasonId` | ULID | The Season to which this award belongs |
| `BowlerId` | ULID | The bowler receiving the award |

**Rules**:

- Awards may not be assigned until the owning Season is marked `Complete`
- Once a Season is marked Complete, awards may not be corrected through the application
- Only games bowled in Stat-Eligible Tournaments contribute to award calculations
- Baker team finals games are excluded from High Average calculations

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Types: `BowlerOfTheYearAward`, `HighAverageAward`, `HighBlockAward` — three independent entity classes, each mapping to its own table. No shared base class.
- Shared identity type: `SeasonAwardId` (ULID-backed strongly-typed ID)

---

### Bowler of the Year Award

**Definition**: Recognizes overall performance across Stat-Eligible Tournaments during the Season. Awarded per **Category** — a separate award record exists for each category a bowler wins within a season.

Age eligibility for a category is evaluated as of each tournament date during the season — not as of a fixed season-level date. A bowler may win multiple categories in the same season (e.g., a bowler who is 60 years old and female may win Woman, Senior, and Super Senior).

**Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated unique identifier |
| `SeasonId` | ULID | The Season to which this award belongs |
| `BowlerId` | ULID | The bowler receiving the award |
| `Category` | `BowlerOfTheYearCategory` | The category in which the award is given |

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Type: `BowlerOfTheYearAward` (entity)

---

### BowlerOfTheYearCategory

**Definition**: The competitive category under which a Bowler of the Year award is given. Age is evaluated as of each tournament date during the season.

| Value | Eligibility |
| --- | --- |
| `Open` | All eligible bowlers |
| `Woman` | Female bowlers |
| `Senior` | Age 50 or older |
| `SuperSenior` | Age 60 or older |
| `Rookie` | Bowlers paying a **New Member** membership in the current season. All subsequent seasons are renewal memberships and no longer qualify. *(See [Membership Type](#membership-type) for the type definitions)* |
| `Youth` | Bowlers under age 18 |

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Type: `BowlerOfTheYearCategory` (SmartEnum, int-valued)

---

### High Average Award

**Definition**: Recognizes the highest pinfall average per game across all Stat-Eligible Tournaments in the Season. Awarded overall — not broken out by category. If two or more bowlers share the highest average, each receives a distinct award record.

**Eligibility**: A bowler must have bowled a minimum number of games to qualify:

> **Minimum Games = floor(4.5 × number of Stat-Eligible Tournaments completed in the Season)**

Baker team finals games do not count toward a bowler's average or game total.

**Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated unique identifier |
| `SeasonId` | ULID | The Season to which this award belongs |
| `BowlerId` | ULID | The bowler receiving the award |
| `Average` | decimal | The winner's pinfall average per game |
| `TotalGames` | int? | Total games bowled across Stat-Eligible Tournaments. Nullable — not recorded for all historical seasons |
| `TournamentsParticipated` | int? | Number of Stat-Eligible Tournaments the bowler participated in. Nullable — not recorded for all historical seasons |

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Type: `HighAverageAward` (entity)

---

### High Block Award

**Definition**: Recognizes the single highest 5-game pinfall total from a qualifying block (before match play) in any Stat-Eligible Tournament during the Season. Awarded overall — not broken out by category. If two or more bowlers share the highest block score, each receives a distinct award record.

**Properties**:

| Property | Type | Description |
| --- | --- | --- |
| `Id` | ULID | System-generated unique identifier |
| `SeasonId` | ULID | The Season to which this award belongs |
| `BowlerId` | ULID | The bowler receiving the award |
| `BlockScore` | int | The winning 5-game pinfall total |

**In Code**:

- Namespace: `Neba.Api.Features.Seasons.Domain`
- Type: `HighBlockAward` (entity)

---

## Hall of Fame

The NEBA program that formally recognizes individuals for exceptional competitive achievement, organizational service, or meaningful contribution to the organization. Inductees are honored at a Hall of Fame Banquet held every two years.

**In Code**: Namespace `Neba.Api.Features.HallOfFame.Domain`

---

### Banquet

**Definition**: The ceremony held every two years at which Hall of Fame inductees are formally honored. All inductees honored at a given Banquet are collectively referred to as a Class.

**Characteristics**:

- Held every two years — not annually
- All inductees across all categories are honored at the same event
- The year of the Banquet identifies the Class

---

### Class

**Definition**: The group of inductees honored at a single Banquet, identified by year (e.g., Class of 2024). A Class contains one or more Inductions.

**Characteristics**:

- Identified by the Banquet year — not a separate named entity in the system
- Grouping by year on the Hall of Fame page represents the Class

---

### Induction

**Definition**: A single record recognizing a Person under one or more Induction Categories in a given Class. If a Person is recognized under multiple categories at the same Banquet, this is recorded as one Induction — not separate records. An Induction is permanent and is never modified or revoked once recorded.

**Characteristics**:

- One record per Person per Banquet year
- May reference more than one Induction Category via bitmask
- Permanent — no modification or revocation after recording
- A Person may have Inductions across multiple years (e.g., Service in 2018, Performance in 2024)

**In Code**:

- Namespace: `Neba.Api.Features.HallOfFame.Domain`
- Type: `HallOfFameInduction` (aggregate root)
- Identity type: `HallOfFameId` (ULID-backed strongly-typed ID)

---

### Induction Photo

**Definition**: An optional photo of an Inductee shown in a round avatar on the Hall of Fame page. Without a photo, the page shows the Inductee's initials. The photo is a `StoredFile` that website staff with the `HallOfFame.EditHallOfFamePhoto` permission upload, replace, or remove. These edits do not change the Induction itself (year, categories); the weekly sync from the legacy software never writes the photo or its framing.

**In Code**: `HallOfFameInduction.Photo` (`StoredFile?`), `HallOfFameInduction.PhotoFocalPoint` (`PhotoFocalPoint?`)

---

### Focal Point

**Definition**: Where a photo is framed when it is cropped to a shape. It holds three whole numbers: X and Y (0 to 100) and a Zoom (100 to 300, where 100 is no zoom). X and Y are the CSS `object-position` percents, and the page scales the photo about that same point. The editor converts a click on the face into the X and Y that put the face at the center of the shape, as near as the photo allows; zooming in lets a face near the photo's edge reach the center. The original file is never cropped or rewritten.

**Characteristics**:

- Set together with the photo; clearing the photo clears the Focal Point
- Without a saved Focal Point, the page centers the photo with no zoom (50, 50, 100)
- Reusable by other photos that show in a shape (news header images later)

**In Code**: `PhotoFocalPoint` (value object: `X`, `Y`, `Zoom`)

---

### Inductee

**Definition**: A Person who has one or more Inductions recorded in the Hall of Fame. Being an Inductee does not preclude future Induction under a different category.

---

### Induction Category

**Definition**: The basis under which a Person is inducted. There are three categories: Superior Performance, Meritorious Service, and Friend of NEBA. A single Induction may reference more than one category.

**In Code**:

- Type: `HallOfFameCategory` (SmartFlagEnum — bitmask, powers of two)
- Values: `SuperiorPerformance` (1), `MeritoriousService` (2), `FriendOfNeba` (4)

---

### Superior Performance

**Definition**: An Induction Category awarded to bowlers who have demonstrated exceptional competitive achievement in NEBA. Eligibility is determined by accumulating a minimum of 36 Hall of Fame Points through tournament titles and Bowler of the Year awards, with additional requirements around minimum years of NEBA membership and earning titles or awards across at least three different years.

**Characteristics**:

- Eligibility is calculated systematically from tracked tournament and award history
- Points are calculated by the API (see Hall of Fame Points and Superior Performance Criteria) and published on the Hall of Fame points page

---

### Hall of Fame Points

**Definition**: The numeric values assigned to tournament titles and Bowler of the Year awards, summed to decide eligibility for the Superior Performance Induction Category. Superior Performance takes 36 points. The values live in one table in the API (`HallOfFamePointRules`), and the Hall of Fame points page renders that same table, so the text and the math cannot drift.

**Characteristics**:

- Calculated in memory from titles (historical champions and recorded tournament results) and Bowler of the Year awards; nothing is stored
- Every bowler with at least one point who is not inducted for Superior Performance is listed. A bowler inducted only for Meritorious Service or Friend of NEBA still appears, with their Superior Performance points
- A Tournament Type or award category with no entry in the table fails a test, so a new one cannot go unmapped
- Singles titles before 1991 earn 12 points; later Singles titles earn 6

**In Code**: `HallOfFamePointRules`, `HallOfFamePointRule`

---

### Superior Performance Criteria

**Definition**: The three tests a bowler must pass for Superior Performance: at least 36 Hall of Fame Points, at least one point-earning title or award in each of at least 3 different Seasons, and at least 10 years as a member. A bowler who passes all three is **Eligible**.

**Characteristics**:

- Membership years count one per calendar year of each counting membership's end date, for the types where `MembershipType.CountsTowardHallOfFame` is true (New, Renewal, Military, Honorary, Courtesy, Time Honored). Guest, Non-Member and Reservation do not count
- Membership records start in 1999. The count can only understate, so a bowler is Eligible only on records we hold; a bowler with counting memberships but no New record joined before 1999 and the page flags the count as possibly low

**In Code**: `HallOfFamePointRules.RequiredPoints`, `RequiredSeasonsWithPoints`, `RequiredMembershipYears`, `MeetsAllCriteria`

---

### Meritorious Service

**Definition**: An Induction Category awarded to individuals who have dedicated significant time and contributions to NEBA in an organizational capacity, such as serving on the board, holding officer positions, or other leadership roles. Formal eligibility criteria exist and are published on the Hall of Fame page.

**Characteristics**:

- Selection process not yet documented — to be confirmed with the Hall of Fame Committee
- Not point-calculated; eligibility criteria are informational, displayed on the Hall of Fame page

---

### Friend of NEBA

**Definition**: An Induction Category awarded to individuals who have been meaningful to the organization but do not qualify under Superior Performance or Meritorious Service. Requires a formal Nomination by a NEBA member followed by a vote by the Hall of Fame Committee.

**Characteristics**:

- The broadest category — may apply to non-bowlers (e.g., center owners, sponsors, officials) who have no competitive history with NEBA
- Requires Nomination as a prerequisite; cannot be inducted without one

---

### Hall of Fame Committee

**Definition**: The body responsible for reviewing Nominations and voting on Friend of NEBA candidates.

> **Note**: The composition of the Hall of Fame Committee (who sits on it, how members are selected) is not yet documented. This is not a blocker for the current scope but will be relevant if the system ever needs to model voting or committee membership.

---

### Nomination

**Definition**: A formal action by a NEBA member to put forward a candidate for the Friend of NEBA category. A Nomination is a prerequisite for a Friend of NEBA Induction and triggers a vote by the Hall of Fame Committee.

---

### Person (Hall of Fame context)

**Definition**: Any individual who may be inducted into the Hall of Fame — including bowlers with a competitive history in NEBA and non-bowlers recognized under Friend of NEBA (e.g., center owners, sponsors, officials).

> **Dev note**: The UL uses "Person" here to reflect that not all Inductees are competitive bowlers. However, the current system models all Persons as `Bowler` records. Any individual being inducted who does not already have a Bowler record must be added to the system as one before the Induction is recorded. The induction flow does not create Bowler records. This is an acknowledged semantic gap — if a future `Person` entity is introduced to represent non-bowlers, Induction will reference it instead.

---

## Sponsors

### Sponsor

**Definition**: A company or individual that has a formal promotional relationship with NEBA in exchange for recognition and visibility across NEBA events, publications, and digital properties. Sponsors are publicly displayed on the NEBA website and referenced throughout tournament operations (e.g., live read announcements, named tournaments). `Sponsor` is the aggregate root for all sponsorship concepts.

> **"Sponsor" is the correct term.** Do not use *partner*, *advertiser*, or *supporter* as synonyms.

**Properties**:

| Property | Type | Required | Notes |
| --- | --- | --- | --- |
| `Id` | ULID | Yes | System-generated unique identifier |
| `Name` | string | Yes | Display name — company name (e.g., "Storm Products Inc.") or individual name (e.g., "Joe & Jane Smith") |
| `Slug` | string | Yes | URL-friendly unique identifier derived from the sponsor name; used to route to the sponsor's individual page (e.g., `/sponsors/storm`). Must not equal the reserved word `new` (reserved for the `/sponsors/new` create route) |
| `IsCurrentSponsor` | bool | Yes | Whether the sponsor is actively associated with NEBA for the current season. Manually managed until Sponsorship Agreement tracking is implemented |
| `Priority` | int | Yes | Display order on the sponsor list. Lower values appear first. Title sponsors are assigned the highest priority (lowest number) |
| `Tier` | `SponsorTier` | Yes | Classification of sponsorship level. See SponsorTier |
| `Category` | `SponsorCategory` | Yes | Classification of the sponsor's industry or type. See SponsorCategory |
| `Logo` | `StoredFile?` | No | Storage address of the sponsor's logo in Azure Blob Storage. Null for individual sponsors who do not have a logo. Blob path convention: `sponsors/{sponsorId}/logo/{filename}` |
| `WebsiteUrl` | string? | No | External link to the sponsor's public website |
| `TagPhrase` | string? | No | Short promotional phrase provided by the sponsor for announcements and the website (e.g., "Know Your Bowling Game"). Not applicable to individual sponsors |
| `Description` | string? | No | Freeform text displayed on the sponsor's individual detail page. Written by NEBA staff or provided by the sponsor |
| `LiveReadText` | string? | No | Sponsor-provided promotional text (typically two sentences) read aloud by the Tournament Director during match play finals broadcasts. Operational use only — not publicly displayed |
| `PromotionalNotes` | string? | No | Internal-only notes capturing sponsor preferences for NEBA promotion (e.g., "QR code poster board at check-in"). Admin-visible only — never publicly displayed |
| `FacebookUrl` | string? | No | Sponsor's Facebook page URL |
| `InstagramUrl` | string? | No | Sponsor's Instagram profile URL |
| `BusinessAddress` | `Address?` | No | Sponsor's primary business address. Not applicable for individual sponsors |
| `BusinessEmail` | `EmailAddress?` | No | The sponsor's public-facing business email address (e.g., `inquiries@joesbusiness.com`). Distinct from `SponsorContact.Email`, which is the internal point-of-contact email for NEBA communications. Not applicable for individual sponsors |
| `PhoneNumbers` | `IReadOnlyCollection<PhoneNumber>` | No | Sponsor's phone numbers, keyed by type (e.g., Voice, Fax). Stored in a child table `sponsor_phone_numbers`. Not applicable for individual sponsors |
| `SponsorContact` | `ContactInfo?` | No | Designated point of contact at the sponsor's organization. For individual sponsors, may be the sponsor themselves |

**Display Rules**:

- The Sponsor List page displays all sponsors where `IsCurrentSponsor == true`, ordered by `Priority` ascending, then `Name` alphabetically as a tiebreaker
- Nullable fields are not displayed on the public site when absent — this accommodates individual sponsors for whom business-oriented fields are not applicable
- `PromotionalNotes`, `SponsorContact`, `BusinessAddress`, `PhoneNumbers`, and `LiveReadText` are internal/admin only — never publicly displayed

**In Code**:

- Namespace: `Neba.Api.Features.Sponsors.Domain`
- Type: `Sponsor` (aggregate root)
- Identity type: `SponsorId` (ULID-backed strongly-typed ID)

---

### SponsorTier

**Definition**: A SmartEnum classifying the sponsor's level of commitment. Controls display prominence on the sponsor list page.

> **Terminology note**: `SponsorTier.Title Sponsor` is the top level in the overall sponsorship program. It is not automatically the same as a specific tournament's Title Sponsor designation, which is modeled on `TournamentSponsor.TitleSponsor`.
>
> **Invariant**: Only one `Sponsor` may hold `Title Sponsor` among current sponsors (`IsCurrentSponsor == true`) at a time. Enforced by both `Sponsor.Create` and `Sponsor.Update` (fast pre-check, returns a conflict error) and backed by a filtered unique database index as the actual guarantee against a concurrent-create race.

| Value | Name | Description |
| --- | --- | --- |
| 1 | `Title Sponsor` | The highest sponsorship level. The title sponsor's name is associated with NEBA's premier events (e.g., the TOC). Displayed at the top of the sponsor list with elevated visual prominence. Currently: Storm Products Inc. |
| 2 | `Premier` | Sponsors contributing above the standard minimum fee. Positioned between Title Sponsor and Standard in display order |
| 3 | `Standard` | The base tier corresponding to the standard annual fee. The majority of sponsors fall here |

> Future enhancement: promote to a configurable database-backed entity manageable through an admin interface.

**In Code**:

- Namespace: `Neba.Api.Features.Sponsors.Domain`
- Type: `SponsorTier` (SmartEnum, int-valued)

---

### SponsorCategory

**Definition**: A SmartEnum classifying the sponsor's industry or type. Used for filtering and grouping on the sponsor list.

| Value | Name | Description |
| --- | --- | --- |
| 1 | `Other` | Sponsors that do not fit into a defined category |
| 2 | `Manufacturer` | Bowling ball and equipment manufacturers (e.g., Storm, Roto Grip, 900 Global, Dexter) |
| 4 | `ProShop` | Pro shops and bowling retail (e.g., Buddies Pro Shop, Bowl Winkle's Pro Shop) |
| 8 | `BowlingCenter` | Bowling centers and lanes (e.g., Bowl-O-Rama, Old Mountain Lanes, Yankee Lanes) |
| 16 | `FinancialServices` | Financial, credit, and business services (e.g., Cambridge Credit Counseling) |
| 32 | `Technology` | Technology products and apps (e.g., Tournament Sense, Pinwheel.us) |
| 64 | `Media` | Media and streaming services (e.g., TechVision Live Streaming) |
| 128 | `Individual` | Individual or personal sponsors (e.g., Tony & Suzanne Reynaud) |

> Values are powers of two to support potential future multi-category assignment via bit flags.
> Future enhancement: promote to a configurable database-backed entity manageable through an admin interface.

**In Code**:

- Namespace: `Neba.Api.Features.Sponsors.Domain`
- Type: `SponsorCategory` (SmartEnum, int-valued, power-of-two)

---

### SponsorPhoneNumber

**Definition**: A phone number entry in the sponsor's `PhoneNumbers` collection. Each entry is identified by a `PhoneType` discriminator that enforces at most one number per type per sponsor at the schema level. Business phone numbers (e.g., main line, fax) are stored as a keyed collection in the `sponsor_phone_numbers` child table rather than as hardcoded columns on the sponsor record. `SponsorContact` retains a single inline `PhoneNumber` value object — a contact will only ever have one phone number.

**In Code**:

- Uses the shared `PhoneNumber` value object from `Neba.Api.Contacts.Domain`
- Composite PK `(sponsor_id, phone_type)` in `sponsor_phone_numbers` enforces the one-per-type constraint at the database level

---

### PhoneType

**Definition**: A discriminator identifying the role of a phone number on a sponsor record (e.g., Voice, Fax). Stored as a single character in the database. Enforces at most one entry per type in the `PhoneNumbers` collection via the composite primary key `(sponsor_id, phone_type)`.

**In Code**:

- Type: `PhoneNumberType` (SmartEnum) in `Neba.Api.Contacts.Domain`

---

### ContactInfo

**Definition**: A value object representing the designated point of contact at a sponsor's organization for NEBA communications. Follows the same construction pattern as `Address`, `PhoneNumber`, and `EmailAddress`. Scoped to the Sponsors domain — if needed elsewhere in the future, it will be moved to `Neba.Api.Contacts.Domain` and all references updated accordingly.

**Fields**:

| Field | Type | Required | Notes |
| --- | --- | --- | --- |
| `Name` | string | Yes | Full name of the contact person |
| `Phone` | `PhoneNumber` | Yes | Contact's phone number |
| `Email` | `EmailAddress` | Yes | Contact's email address |

**In Code**:

- Namespace: `Neba.Api.Features.Sponsors.Domain`
- Type: `ContactInfo` (sealed record, domain value object)

---

## Stats

### Bowler Season Stats

**Definition**: An aggregate capturing all performance metrics, classification flags, award points, and financial totals for a single bowler within a single Season.

**In Code**:

- Namespace: `Neba.Api.Features.Stats.Domain`
- Type: `BowlerSeasonStats` (aggregate root)

---

### Member

**Definition**: A bowler who holds active NEBA membership for the Season. Membership status affects award eligibility and determines whether tournament participation counts toward official statistics.

> **"Member" in this context is Season-scoped.** See also: [Bowler](#bowler) for the distinction between a Bowler record and membership status.

---

### Rookie

**Definition**: A bowler competing in their first season as a paid NEBA member. A bowler may participate as a non-member prior to their Rookie season; the classification begins only with the first paid membership.

---

### Senior

**Definition**: A bowler who is age 50 or older.

---

### Super Senior

**Definition**: A bowler who is age 60 or older. Super Senior is not mutually exclusive with Senior — a bowler who is a Super Senior satisfies both classifications simultaneously and is eligible for both award tracks.

---

### Woman

**Definition**: A bowler competing under the Women's classification, making them eligible for Woman of the Year standings.

---

### Youth

**Definition**: A bowler under the age of 18, as defined by NEBA.

---

### Eligible Tournament

**Definition**: A tournament that counts toward official season statistics and award calculations. Tournaments that are not open to the full membership (e.g., the Non-Champions event) are not eligible.

**In Code**: `BowlerSeasonStats.EligibleTournaments`

---

### Eligible Entry

**Definition**: A tournament entry that counts toward official season statistics and award calculations. A bowler may have multiple entries in a single tournament. Entries in non-eligible tournaments are excluded.

**In Code**: `BowlerSeasonStats.EligibleEntries`

---

### Cash

**Definition**: To achieve a qualifying score sufficient to earn prize money in a tournament. Each occurrence is recorded as a Cash. Cashing is distinct from advancing to the Finals.

**In Code**: `BowlerSeasonStats.Cashes`

---

### Finals (Stats context)

**Definition**: The match play round of a tournament, contested by the top qualifiers. A bowler who advances to the Finals competes in head-to-head matches.

**In Code**: `BowlerSeasonStats.Finals`

---

### Qualifying High Game

**Definition**: The highest single game a bowler bowled during the qualifying portion of any tournament in the Season. Excludes match play.

**In Code**: `BowlerSeasonStats.QualifyingHighGame`

---

### High Block

**Definition**: The highest score a bowler achieved across a 5-game qualifying block in the Season. Only tournaments with 5 or more qualifying games contribute. For tournaments with more than 5 qualifying games, each sequential 5-game group is evaluated independently.

**In Code**: `BowlerSeasonStats.HighBlock`

---

### Match Play Win

**Definition**: A head-to-head victory in the Finals round of a tournament, typically determined by higher single-game pinfall.

**In Code**: `BowlerSeasonStats.MatchPlayWins`

---

### Match Play Loss

**Definition**: A head-to-head defeat in the Finals round of a tournament.

**In Code**: `BowlerSeasonStats.MatchPlayLosses`

---

### Field Average

**Definition**: A measure of a bowler's average performance relative to the competitive field. Calculated as the bowler's qualifying average minus the field qualifying average for each tournament entered. A positive value indicates above-field performance.

**In Code**: `BowlerSeasonStats.FieldAverage`

---

### High Finish

**Definition**: The best finishing position a bowler achieved in any single tournament during the Season (e.g., 1 for first place).

**In Code**: `BowlerSeasonStats.HighFinish`

---

### Average Finish

**Definition**: The mean finishing position across all tournaments in which the bowler received a finishing position during the Season.

**In Code**: `BowlerSeasonStats.AverageFinish`

---

### Tournament Winnings

**Definition**: Cash prize money earned in the Season: tournament prize money plus saved Series Payouts. Excludes Cup earnings.

**In Code**: `BowlerSeasonStats.TournamentWinnings` holds the tournament money; the season stats query adds the Series Payouts when read (`BowlerSeasonStatsDto.TournamentWinnings`)

---

### Cup

**Definition**: A competition in which points earned across a set of pre-designated tournaments are accumulated over the Season, with prize money paid to the top point earners at conclusion.

Not the Vincent Hall Memorial Series (formerly the Paul Forry Memorial Cup). Cup is a reserved term for the legacy points-based Women's Cup and is not modeled.

---

### Cup Earnings

**Definition**: Prize money earned specifically through Cup events during the Season.

**In Code**: `BowlerSeasonStats.CupEarnings`

---

### Credit

**Definition**: A non-cash award applied as a discount toward a future tournament entry fee. Credits may be earned by achieving a qualifying score above a defined threshold without advancing to Finals, or may be granted by the Tournament Director at their discretion.

**Note**: NEBA no longer gives credits. The term stays for past season stats.

**In Code**: `BowlerSeasonStats.Credits`

---

## Memberships

### Membership Type

**Definition**: A kind of NEBA membership a bowler can hold (New Member, Renewal, Non-Member, Guest, and so on). Defined in code, not in the database. Each type has a permanent code, a display name, a Membership Kind, a cost, an active flag, a Repeat Policy, and two eligibility flags: whether it requires a prior membership, and whether holding it counts as one. Inactive types stay so historical memberships resolve; new memberships cannot use them.

**In Code**:

- Namespace: `Neba.Api.Contracts.Memberships`
- Type: `MembershipType` (SmartEnum, string value = the code, e.g. `NON_MEMBER`)
- Property: `MembershipType.LegacyId` (temporary; removed after cutover)

---

### Bowler Membership

**Definition**: A Membership Type a bowler holds over a date range (start and end, both inclusive), with the cost paid at purchase. Owned by the Bowler; the Bowler adds one only if the bowler's existing memberships allow it:

1. The type is active.
2. The bowler has a prior qualifying membership, if the type requires one.
3. The type's Repeat Policy allows it.
4. No other temporary membership is valid on the start date, when buying a temporary one.
5. The new end date is later than the end date of every membership valid on the start date.

**In Code**:

- Namespace: `Neba.Api.Features.Memberships.Domain`
- Type: `BowlerMembership` (owned by `Bowler`; added through `Bowler.AddMembership`)
- Property: `BowlerMembership.LegacyId` (the nebamgmt-v3 membership id; null for memberships made here)
- Legacy copy: `Bowler.AddLegacyMembership` stores a legacy record as is (cost and dates untouched, no eligibility rules); the migration and feed use it

---

### Membership Kind

**Definition**: How long a membership lasts. **Temporary** memberships last a fixed number of days, counting the start date. **Yearly** memberships last through Dec 31, or through Dec 31 of the next year when bought on or after Nov 1.

**In Code**: `MembershipKind`

---

### Repeat Policy

**Definition**: How often a bowler may buy a Membership Type: unlimited, once per lifetime, or a minimum number of days since the start of the bowler's latest membership of any type.

**In Code**: `RepeatPolicy`, `RepeatPolicyKind`

---

### Membership Year

**Definition**: The calendar year a yearly membership ends in. A yearly membership bought on or after Nov 1 belongs to the next year. The tournaments that count for a membership year are those of the Season that ends in it or, if none does, the Season that covers it. Dates are Eastern.

**In Code**: `MembershipYear`, `MembershipSeason`

---

### Not Renewed

**Definition**: A bowler who held a yearly membership last Membership Year, holds none this year, and bowled 3 or more tournaments in last year's Season. Deceased bowlers are left out.

---

### First Season

**Definition**: A bowler who holds a New Member membership for the Membership Year.

---

## Security

### Application User

**Definition**: An ASP.NET Identity account used to authenticate against the NEBA API — admin/staff login, not a public Bowler profile. Separate bounded context from `Bowlers`; the optional `UsbcId` is a typed link to a bowler's USBC number, not a foreign key to the `Bowler` aggregate. An Application User may turn on Two-Factor Sign-In.

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Type: `ApplicationUser` (extends `IdentityUser<Ulid>`)

---

### Application Role

**Definition**: An ASP.NET Identity role granting a named set of permissions to an Application User (e.g., Admin). Roles drive endpoint authorization via `Roles()`/`Policies()` on FastEndpoints.

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Type: `ApplicationRole` (extends `IdentityRole<Ulid>`)
- Known roles: `Roles.All` — `Admin`, `Webmaster`, `Manager`, `Tournament Director`, `Journalist`, `Member`
- `Admin` — every permission; Permission Overrides never apply to it
- The other roles grant the permissions seeded by `SecurityRoleSeeder`

---

### Permission Overrides

**Definition**: A per-user adjustment to the permissions the user's roles grant. **Added** permissions are granted regardless of role; **Removed** permissions are withheld even when a role grants them. The effective set is `(role permissions ∪ Added) − Removed`, so Removed wins over every other source. A permission can't be in both sets. Admins hold every permission, so overrides don't apply to them. A caller can only add or restore a permission they hold themselves, and can't change their own overrides.

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Type: `UserPermissionOverrides` (`Added`, `Removed`, `ApplyTo`, `GainsOver`)
- Stored as user claims of type `permission` (Added) and `permission.denied` (Removed); the JWT carries only the resolved `permission` values

---

### Token Pair

**Definition**: The pair of credentials issued together on a successful login or refresh — a short-lived signed JWT access token and a longer-lived opaque refresh token. Ephemeral; never persisted as-is (see Stored Refresh Token).

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Type: `TokenPair` (record: `AccessToken`, `RefreshToken`, `ExpiresAt`)
- The access token carries the session's Authentication Methods

---

### Stored Refresh Token

**Definition**: The server-side record of a user's refresh tokens, kept via ASP.NET Identity's authentication token store. Holds SHA-256 hashes of the raw tokens (never the raw values), the issue time and the session's Authentication Methods. One record per user: a new sign-in overwrites it, and a refresh rotates the token within it (see `RefreshTokenStore`).

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Type: `StoredRefreshToken` (record: `Slots`, `IssuedAt`, `AuthenticationMethods`)
- Helper: `RefreshTokenStore` (centralizes the Identity token-provider/name pair and store/retrieve/remove operations)

---

### Two-Factor Sign-In

**Definition**: An optional second step at sign-in. After the password, the user enters a code from an authenticator app, or a Recovery Code. Each user turns it on and off for their own account.

**In Code**:

- Namespace: `Neba.Api.Security.TwoFactor`
- Flag: `ApplicationUser.TwoFactorEnabled`

---

### Authenticator Key

**Definition**: The secret shared between a user's account and their authenticator app, from which both work out the six-digit code. Stored encrypted. It is pending until the user confirms it with a code.

**In Code**:

- Namespace: `Neba.Api.Security.Domain`
- Token names: `TwoFactorTokens`

---

### Recovery Code

**Definition**: A single-use code that stands in for the authenticator app. Ten are issued when Two-Factor Sign-In is turned on, shown once and stored only as hashes. Issuing new ones makes the old ones useless.

**In Code**:

- Namespace: `Neba.Api.Security.TwoFactor`
- Check: `SecondFactorVerifier`

---

### Sign-In Challenge

**Definition**: Proof that the password step succeeded, handed to the caller in place of a Token Pair. Lasts five minutes, works once and is never stored.

**In Code**:

- Namespace: `Neba.Api.Security`
- Type: `SignInChallengeTokenProvider`

---

### Authentication Methods

**Definition**: How the current session signed in: `pwd` (password), `otp` (one-time code) and `mfa` (more than one factor). Carried in the access token as `amr` claims and kept with the Stored Refresh Token.

**In Code**:

- Namespace: `Neba.Api.Contracts.Security`
- Type: `AuthenticationMethods`
- Rule: `SessionAuthenticationMethods` (`Neba.Api.Security.Domain`)

---

### Two-Factor Session

**Definition**: A session whose Authentication Methods include `mfa`. A recovery-code sign-in counts. Turning Two-Factor Sign-In on does not make the current session one.

**In Code**:

- Namespace: `Neba.Api.Contracts.Security`
- Check: `ClaimsPrincipal.SignedInWithTwoFactor`
- Policy: `MfaPermission:{value}`

---

### Two-Factor Reset

**Definition**: A staff action that removes another user's Authenticator Key and Recovery Codes, turns Two-Factor Sign-In off and ends their refresh token. Only an Admin may reset an Admin. No one resets their own account this way.

**In Code**:

- Namespace: `Neba.Api.Security.TwoFactor.ResetTwoFactor`
- Type: `ResetTwoFactorCommand`

---

## Tax Reporting

The Earnings view for staff: what each bowler was paid in a calendar year, who is over the reporting threshold, whether the year is ready to file, and whether each bowler's name and SSN are verified. It reads the website's own tables, never the management software.

### Tax Year

**Definition**: A calendar year of earnings, January 1 to December 31 in Eastern time. A tournament counts in the year of its end date.

**Rules**:

- The range is half open: January 1 of the year is in, January 1 of the next year is out
- The year picker lists 2026 onward that have a tournament or a Finale, plus the current Eastern year, newest first. The API accepts any year from 2000 to 2100, so 2025 stays reachable by address

**In Code**: `TaxYear` (`Neba.Api.Features.TaxReporting.Domain`), `TaxYear.Containing`, `TaxYear.Window`, `TaxYear.ListedYears`; `GET /tax-years`

---

### Reporting Threshold

**Definition**: The yearly amount at or over which a bowler's earnings are reported to the IRS. One amount per [Tax Year](#tax-year).

**Rules**:

- Seeded by migration: 2025 is $600, 2026 is $2,000. No screen or endpoint edits it; a later year gets a row in a new migration once the IRS sets it
- A year with no row shows "No threshold set for this year", counts every bowler as under it, and is not ready
- The 1099-MISC and the 1099-NEC use the same threshold, each on its own money: prizes and payouts for the MISC, [Pay Amount](#pay-amount) for the NEC

**In Code**: `TaxReportingThreshold` (table `tax_reporting_thresholds`, keyed by the year), `TaxReportingThreshold.IsMetBy`

---

### Yearly Earnings

**Definition**: What a [Bowler](#bowler) was paid in a [Tax Year](#tax-year): the sum of two **Earnings Parts**.

**Rules**:

- **Tournament prize money**: the prize money of the bowler's [Tournament Results](#tournament-result) in tournaments that ended in the year and are Completed or Truncated. Scheduled and Cancelled tournaments pay nothing
- **Series payouts**: each [Series Payout](#series-payout) dated in the year by its [Series Payout Date](#series-payout-date)
- Results and payouts of zero are left out of the totals and the bowler's sources
- A [Scholarship Prize](#scholarship-prize) counts as zero in the totals and stays in the bowler's sources
- The total includes [Left Out](#left-out) bowlers; the at-or-over counts do not
- Highest total first, then by bowler id
- [Pay Amount](#pay-amount) is not part of it: pay is never added to prizes or payouts, and never counts toward the 1099-MISC threshold

**In Code**: `YearlyEarningsTotal` (`TournamentPrizeMoney`, `SeriesPayouts`, `Total`), `TournamentEarningsRules.Counts`, `YearlyEarningsReader`

---

### Pay Amount

**Definition**: What NEBA paid one [Bowler](#bowler) for work in one [Tax Year](#tax-year). It is the amount on the 1099-NEC.

**Rules**:

- One per bowler per year, above zero, in whole cents, at most 9,999,999.99
- Staff type the amount. A rate used to work it out is not saved
- The year's [Entry Count](#paid-entry-count) is saved with the amount
- A deceased bowler cannot be added. An amount already saved can still be changed or removed
- Every add, change and removal is kept in a history of its own

**In Code**: `TaxPayAmount`, `TaxPayAmountChange`

---

### Paid Entry Count

**Definition**: How many entries a year's tournaments had, used to work out pay. One paid [Bowler](#bowler) in one squad is one entry, so a doubles team is two. Tournaments count in the year of their end date; Completed and Truncated ones count, Cancelled ones do not.

**Rules**: The count comes from the tournament's paid [Registrations](#registration), for every format. A Baker team is five entries. It is never divided by team size.

**In Code**: `TaxPayCountRules.Total`, `TaxPayEntryCountReader`

---

### Count Not Final

**Definition**: A year's [Paid Entry Count](#paid-entry-count) that may still change: a tournament is not finished, has no results, or has results and no paid registrations.

**In Code**: `TaxPayCountGap` (Unfinished, No results, No registrations), `TaxPayCountRules.IsFinal`

---

### Marked Amount

**Definition**: A [Pay Amount](#pay-amount) saved when the year's [Paid Entry Count](#paid-entry-count) was different from what it is now.

**Rules**: A warning only. Saving the amount again, even unchanged, clears it.

**In Code**: `TaxPayAmount.IsMarkedFor`

---

### Pay Complete

**Definition**: Staff's statement that a year's [Pay Amounts](#pay-amount) are all entered. The 1099-NEC cannot be prepared or filed without it.

**Rules**:

- A count that is [not final](#count-not-final), or a [marked amount](#marked-amount), must be acknowledged; neither blocks
- An add, a removal or a changed value reopens the year. Saving the same value does not

**In Code**: `TaxPayYear`

---

### Scholarship Prize

**Definition**: Tournament prize money paid into a youth bowler's SMART scholarship instead of to the bowler. It is not 1099 earnings.

**Rules**:

- Only a [Bowler](#bowler) under 18 on January 1 of the [Tax Year](#tax-year), with a birth date on file, can have a prize marked
- The result must have paid prize money
- Clearing a mark is always allowed
- A new result of a bowler under 18 on the tournament's end date starts marked
- A [Side Prize](#side-prize) paid in cash can carry its own mark, set on the Prize List
- A later sync never changes the mark
- Series payouts cannot be marked

**In Code**: `TournamentResult.IsScholarship`, `TournamentResult.AllowsScholarship`, `Tournament.SetResultScholarship`; `PUT /tax-years/{year}/earnings/{bowlerId}/scholarships`

---

### At or Over the Threshold

**Definition**: A bowler whose [Yearly Earnings](#yearly-earnings) total equals or exceeds the year's [Reporting Threshold](#reporting-threshold). Exactly the threshold counts.

**Rules**: [Left Out](#left-out) bowlers are never counted. "At or over, no SSN" narrows to those with no [SSN on File](#ssn-on-file).

**In Code**: `TaxReportingThreshold.IsMetBy`; filters `atOrOver` and `atOrOverNoSsn` (`YearlyEarningsFilter`)

---

### Left Out

**Definition**: A bowler with earnings who is not reported in the year, for one or both reasons: they are **deceased**, or their address is **outside the United States**. The list shows them with the reason and their earnings.

**Rules**:

- A bowler with no address on file is not left out. They stay in the normal list
- This is the one place the deceased mark leaves the API: `LeftOutReasons` (`deceased`, `outsideUnitedStates`), served only behind `Tax.ViewReadiness`

**In Code**: `LeftOutReason`, `LeftOutRules.ReasonsFor`, filter `leftOut`

---

### SSN on File

**Definition**: A yes/no answer to "does the website hold an SSN for this bowler". The [Bowler SSN](#bowler-ssn) itself, its last four digits, its ciphertext and its hash are never shown.

**In Code**: `SsnOnFile.BowlerIds` (ids of bowlers with a `bowler_ssns` row); `YearlyEarningsListItemResponse.HasSsnOnFile`

---

### Tax Year Readiness

**Definition**: Whether a [Tax Year](#tax-year) is ready to file, with every [Readiness Check](#readiness-check) that says why not. Ready means no blocking check fails; warnings leave it ready.

**Rules**: Readiness never gates viewing earnings. It only blocks filing, which a later feature adds. The answer is always 200: a year that is not ready is a list of failing checks, not an error.

**In Code**: `TaxYearReadiness.Evaluate`, `TaxYearReadinessReader`; `GET /tax-years/{year}/readiness`

---

### Readiness Check

**Definition**: One reason a year is not ready, or one thing to review. Checks come in eight kinds: no threshold; a tournament not finished; a finished tournament whose results are not recorded; a Series with no usable Placement Round; a Series payout not settled; a Placement Round that is Official but [Stale](#stale) (a warning); skipped result rows; and bowlers who need a form and are not verified (a warning).

**Rules**: The message is fixed for each kind and holds no name or amount. The subject (a tournament or a Series) and the details carry the names. Checks are sorted by kind.

**In Code**: `ReadinessCheck`, `ReadinessCheckKind`, `ReadinessDetail`

---

### Skipped Result

**Definition**: A result row from the management software that the website could not record when it synced a tournament's results: the bowler could not be matched, the bowler has duplicate rows, the row could not be placed, or the website rejected it. The row is kept by the software's bowler id, with the reason, the row count and the software's prize money, never by name.

**Rules**: A sync replaces the tournament's skipped rows. A skipped bowler keeps no result, so earnings never count money the software no longer backs. Each tournament with skipped rows is one [Readiness Check](#readiness-check).

**In Code**: `SkippedTournamentResult` (table `skipped_tournament_results`), `SkippedResultReason`, `Tournament.ReplaceSkippedResults`

---

### Results Recorded At

**Definition**: When a tournament's results were last written by the results sync. A finished tournament with none is a [Readiness Check](#readiness-check).

**Rules**: The migration set it to the migration time for every Completed or Truncated tournament that already had results.

**In Code**: `Tournament.ResultsRecordedAt`, `Tournament.MarkResultsRecorded`

---

### Series Payout Date

**Definition**: The date a [Series Payout](#series-payout) counts in for a [Tax Year](#tax-year): the end date of the Placement Round's tournament for a position the Placement Round settles, the Finale date for a position the Finale settles.

**Rules**: A Series with no Placement Round, or whose Placement tournament was Cancelled, has no known payout date. It is placed in the year of its Finale date, else its latest stage's end date, and fails a [Readiness Check](#readiness-check) there, whether or not it has payouts.

**In Code**: `SeriesPayoutDating`, `SeriesPayoutSettlement.PayoutDate`

---

### TIN Matching

**Definition**: The check that a [Bowler](#bowler)'s legal name and [Bowler SSN](#bowler-ssn) belong together in IRS records. TaxBandits sends it. TIN is the IRS word for the number.

**In Code**: `ITinMatcher`, `TinCheckSubmitter`; `POST /tax-profiles/{bowlerId}/tin-checks`, `POST /tax-years/{year}/tin-checks`

---

### TIN Status

**Definition**: Where a bowler's name and SSN stand: **Unverified**, **Pending**, **Verified** (the IRS matched them), **Manually verified** (staff checked them) or **Failed**. **No SSN** is shown when none is on file.

**Rules**:

- A new name or SSN makes the status Unverified. A change of case alone does not
- A match or a manual verification makes the website the [Name Owner](#name-owner)

**In Code**: `TinStatus`, `BowlerTaxProfile` (table `bowler_tax_profiles`); a bowler with no profile is Unverified

---

### TIN Try

**Definition**: One of the three checks an SSN may fail. After the third, one more is allowed 96 hours later.

**Rules**: A match gives the try back, as does a request TaxBandits canceled or never received. A returned try also returns the status: a failed pair stays Failed. Only a new SSN gives new tries; a new name does not.

**In Code**: `BowlerTaxProfile.MaxTries`, `RetryWait`, `TriesLeft`

---

### Name Owner

**Definition**: Which system's legal name and SSN stand: the **Software**, the **Website**, or the website for the **name only**.

**Rules**:

- While the website owns them, the sync from the Software does not copy them
- A staff edit to a legal name the Software owns moves the name, not the SSN, to the website. SSN fixes in the Software still come over until the bowler is verified
- A match or a manual verification moves both to the website
- A nickname change moves neither. A nickname typed in quotes in the Software still comes over
- Staff can return a bowler to the Software; the next sync copies its values again, and used tries still count

**In Code**: `NameOwner` (`Software`, `Website`, `WebsiteName`), `BowlerTaxProfile.ChangeName`, `BowlerTaxProfile.ReturnToSoftware`

---

### Tax History

**Definition**: Who took an action on a bowler's tax record, when and why. Kept for good.

**Rules**:

- Four actions are recorded: **Manually verified**, **Legal name changed**, **Nickname changed** and **Returned to the Software**. A check sent to TaxBandits is not one
- A reason is required, of up to 500 characters
- Entries are added and never changed or removed

**In Code**: `BowlerTaxHistoryEntry` (child of `BowlerTaxProfile`), `TaxProfileAction`

---

### TIN Fingerprint

**Definition**: Two one-way hashes that say which legal name and SSN a status belongs to, and which SSN the tries belong to. It lets the website see a change without reading the SSN.

**Rules**: Case, outer spaces and the nickname do not count.

**In Code**: `TinFingerprint`, `TinPairHash`

---

### Software Difference

**Definition**: A name field or the SSN that differs in the Software for a bowler the website owns. The field is recorded, never the value.

**Rules**: It goes away when the Software matches again, or the bowler is returned to the Software.

**In Code**: `BowlerTaxDifference` (table `bowler_tax_differences`), `OwnedField`

---

### Tax Return

**Definition**: One IRS information return for one [Bowler](#bowler), form and [Tax Year](#tax-year). The only form today is 1099-MISC, with the bowler's [Yearly Earnings](#yearly-earnings) in box 3.

**Statuses**: Preparing, Prepared, Filing, Filed, Accepted, Rejected, Error, Discarded. A [Draft](#draft) is a Prepared return. Filing means the send result is not known yet.

**Rules**:

- At most one return per bowler, form and year that is not Discarded or Rejected, and at most one per SSN
- The amounts, name and address are kept as filed, even if earnings change later
- A later change of earnings flags a sent return for correction by hand in TaxBandits. A staff member then marks it corrected
- Holds no SSN, only the hash the draft was prepared with

**In Code**: `TaxReturn`, `TaxReturnStatus`, `TaxForm` (`Neba.Api.Features.TaxReporting.Domain`)

---

### Tax Filing

**Definition**: One action on [Tax Returns](#tax-return): Prepare, File, Discard or Mail. It records who did it, when, the two-factor proof, how it ended and how many returns it covered.

**Rules**:

- States: Queued, Running, Completed, Failed
- Not a fixed batch: the returns of one Prepare can be sent in several Files

**In Code**: `TaxFiling`, `TaxFilingKind`, `TaxFilingState` (`Neba.Api.Features.TaxReporting.Domain`)

---

### Filing Candidate

**Definition**: The current facts about one [Bowler](#bowler) that decide whether a [Tax Return](#tax-return) can be prepared or sent.

**Rules**: Read fresh for the filing review, Prepare and File, and never stored.

**In Code**: `FilingCandidate`

---

### Filing Block

**Definition**: Why a [Filing Candidate](#filing-candidate) cannot have a return prepared.

**Rules**: No SSN, TIN not verified, no address, name too long, name not sendable, address too long, or an SSN shared with another bowler.

**In Code**: `FilingBlockReason`

---

### Recipient Name

**Definition**: The first name, last name and suffix of the [Recipient](#recipient), exactly as sent on a return.

**Rules**: First and last names are required, of up to 20 characters each.

**In Code**: `RecipientName`

---

### Recipient Address

**Definition**: The mailing address of the [Recipient](#recipient), exactly as sent on a return.

**Rules**: It must be a complete United States address within the field lengths TaxBandits accepts.

**In Code**: `RecipientAddress`

---

### Return Amounts

**Definition**: The money on a [Tax Return](#tax-return): tournament prize money and series payouts (1099-MISC) or pay (1099-NEC), and their total.

**Rules**: Whole cents, and a total above zero.

**In Code**: `ReturnAmounts`

---

### Filing Failure

**Definition**: Why a [Tax Filing](#tax-filing) failed.

**Rules**: Our own codes only, never text from TaxBandits.

**In Code**: `TaxFilingFailure`

---

### Draft

**Definition**: A [Tax Return](#tax-return) created at TaxBandits but not sent. It can be discarded.

**Rules**: A draft is **out of date** when the bowler's earnings, name, SSN, address or email no longer match it, or the bowler may no longer be filed. It must be discarded and prepared again before anything is sent.

---

### Transmit

**Definition**: Sending a [Draft](#draft) to the IRS through TaxBandits. It cannot be undone. The page calls this **File**.

---

### Payer

**Definition**: The organization that paid the money and files the return: NEBA.

**In Code**: the `TaxBandits:Payer*` settings

---

### Recipient

**Definition**: The person a [Tax Return](#tax-return) is about: a [Bowler](#bowler), with the legal name, [Bowler SSN](#bowler-ssn) and address sent to the IRS.

---

### Online Access Consent

**Definition**: The [Recipient](#recipient)'s agreement to get their copy of the return online instead of on paper. TaxBandits collects it by email.

**Rules**: TaxBandits reports no refusal, so a bowler who says no looks like one who has not answered.

**In Code**: `ConsentStatus` (Not yet consented, Consented)

---

### Mailed Copy

**Definition**: A paper copy of a sent return that TaxBandits mails to the [Recipient](#recipient).

**Rules**:

- A bowler with no email gets one with the send
- On January 25 (Eastern) after the [Tax Year](#tax-year), one is ordered for every sent return without [Online Access Consent](#online-access-consent)
- Staff may order one earlier

**In Code**: `DeliveryMethod`, `MailingStatus`

---

## Maintaining This Document

This is a **living document**. As the project evolves:

**Add New Terms**:

- When introducing new business domain concepts
- When clarifying ambiguous terminology
- When adding new features with user-facing concepts

**Update Existing Terms**:

- When definitions become more precise
- When implementation details change
- When examples need clarification

**Remove Obsolete Terms**:

- When concepts are deprecated or removed
- Keep a "Deprecated Terms" section for reference

**Who Can Update**:

- Developers during implementation
- AI assistants when discovering unclear terminology
- Architects when making design decisions

**Commit Messages**:
Use format: `docs: update ubiquitous language - <term>`

Example: `docs: update ubiquitous language - add Document Refresh definition`

---

## Related Documentation

- **Architecture**: `docs/architecture/backend.md` - Technical implementation details
- **Code Standards**: `CLAUDE.md` - Coding patterns and conventions
- **PR Guidelines**: `.github/instructions/pull-request-review.instructions.md`
- **Migration Docs**: `reference/documents-implementation-overview.md` (during migration work)

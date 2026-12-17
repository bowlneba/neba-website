# 1099 Review and Filing

Issue #299. Staff review who needs a 1099-MISC for a year, file them through TaxBandits (API 2.0.0), and see what happened to each one.

## Implementing this plan

### Read first, in this order

1. This section.
2. "Decisions locked in during scoping" and "TaxBandits 2.0.0: found in the sandbox".
3. "Commit plan".
4. Only the sections your commit needs (table below). **Do not read the whole file: it is over 18,000 lines.** Find a section with `grep -n "^##" docs/plans/1099-filing.md`, or `grep -nF "##### <path>"` for one file.

In headings, `TR/` is `src/Neba.Api/Features/TaxReporting/`, `T/` is `tests/Neba.Api.Tests/`, `F/` is `tests/Neba.TestFactory/`.

### When two parts disagree

1. "Fixes from the code review" wins over everything else in the decisions.
2. Then "Decided while drafting the page", "Decided at the mockups", "Design fixes from the test review", then the other decisions.
3. Then the notes at the end of each code section, then the code, then the "(functional)" summaries and test lists.
4. Then issue #299 and older docs.
5. The repo wins over the plan on a name that does not match. Fix the plan when you find one.

### State of the drafts

- **No code in this plan has been compiled or run.** Expect analyzer fixes (warnings are errors), more than one type per block that must be split into one per file, and some guessed test or factory details.
- Response factories in the UI tests are assumed to be `<ResponseType>Factory.Create()`; the contract and DTO factories are named, not written.
- Vendor shapes never seen: accepted, rejected, `CONSENTED`, 402, 429, postal status after an order, where a 207 transmit puts errors. See "Adapter notes". The tests for these pin a guess; the sandbox run is where they are proved.
- Commit 8 is the first proof of the EF mapping ("Database notes"). Commit 10 is the first proof of the adapter.
- TIN tokenization is built and switched off (`TaxBandits:TinPublicKey` blank). The endpoint works with a lowercase path (see the sandbox findings).

### For each commit

1. Read its entry and sections.
2. Make the changes yourself in this session. A code section often holds more than one commit needs: take only what this commit uses (a service registration, a Refit method, a job registration or a test lands with its own type).
3. Build: `dotnet build Neba.Website.slnx`.
4. Run the tests for the area, showing failures rather than whole logs:
   - API: `dotnet test --filter-trait "Component=TaxReporting"` (integration tests need Docker). Architecture and inventory tests carry other components, so run `dotnet test --filter-trait "Category=Unit"` for commits that add types, endpoints or tables.
   - Website: `dotnet test --filter-trait "Component=Website.Management.TaxFiling"`, and the whole website test project when the module, menu or rename changes.
   - A project with no matching test exits with code 8; read each project's summary.
   - JavaScript: `npm test`. Browser: `npm run test:e2e -- TaxFiling` (commit 2 also: `TaxEarnings ManagementPortal TinMatching`).
5. Fix failures. Never weaken a guard test to make it pass; if the plan's test is wrong, say why.
6. If the code drifted from the plan, correct the plan.
7. Stage files by name, commit with the entry's subject and the attribution lines the session gives, tick the box below.

### Do not

- Spawn subagents. Agents drafted this plan; they do not build it.
- Add a delivery choice, a bulk send, a webhook, a per-bowler picker, a 1099-NEC form picker, state returns or a correction upload.
- Call `form1099misc/get` (it returns the plain TIN), set `IsForced`, add an HTTP or job retry, or log a request or reply body.
- Put an SSN, token, name, address or amount in a log, alert, job argument or audit entry in the clear.
- Adopt a vendor record found by `PayeeRef`, or delete without confirming status first.
- Push, open a PR or call the live TaxBandits environment unless the product owner asks. Sandbox calls use made-up names and SSNs only. Never print a user secret's value.

### Before particular commits

| Commit | Needed |
| --- | --- |
| 1 | The branch is `299-feature-1099-review-and-filing`. A PR to `release/vX.Y.Z` must set `<Version>` in `Directory.Build.props` to `X.Y.Z` (1.5.0 already does). |
| 5 | Ask the product owner to add the five `TaxBandits:Payer*` values to local user secrets, and the secrets to both GitHub environments before any deploy, hotfix included. |
| 8 | The migration cannot ship in a hotfix. No Software database grants are needed. |
| 10 | If TaxBandits has answered about tokenization or mail timing, apply the answer. |
| 24 | Must be deployed before 2027-01-25. |

Outside the code, owed by the product owner: ask TaxBandits about the tokenization 404, the last time mail can be ordered after sending, and how a declined consent reads; submit the production questionnaire by about 2027-01-05; go or no-go on 2027-01-15; send by 2027-01-31 10:00 AM EST.

### Commit to section map

Every commit: its entry in "Commit plan". Names are headings in this file.

| Commit | Sections |
| --- | --- |
| 1 | None. |
| 2 | Phase 2: "Rename to Earnings". |
| 3 | "Permission", "Permission and seeder"; "Edits existing tests need" (permission rows). |
| 4 | "Handlers, jobs, alerts, audit (functional)" (the terms); write the definitions from "Model and behavior". |
| 5 | "Hosts and settings", "Configuration and deploy", "Adapter notes"; test: "F/TaxBandits/TaxBanditsSettingsFactory.cs", "Edits existing tests need" (settings rows), "T/TaxBandits/TaxBanditsSettingsValidatorTests.cs ..." under "Other tests". |
| 6 | "Domain (functional)", "Contracts value classes", "Ids and SmartEnums", "Errors", "Value records and calendar", "MailingCheckValues.cs", "TaxFilingFailureValues.cs"; tests: "Factories", "TR/Domain/RecipientNameTests.cs ...". |
| 7 | "Aggregates", "Candidate rules", "Domain notes"; tests: "Factories", "Guard tests: domain", "TR/Domain/TaxReturnTests.cs", "TaxFilingTests.cs", "FilingCandidateRulesTests.cs". |
| 8 | "Database layer (functional)", "Configurations", "Context, converters, audit", "Migration", "Database notes"; tests: "Guard tests: persistence", "TaxReturnConfigurationTests.cs ...", "TR/TaxFilingSeed.cs", inventory rows of "Edits existing tests need". |
| 9 | "Amount sources", "Readers"; tests: "TR/FilingCandidateReaderTests.cs ...", "F/TaxReporting/TaxFormAmountFactory.cs". |
| 10 | "Contract and adapter (functional)", "Filer contract", all of "Adapter and settings code" not used by commit 5; tests: "TaxBanditsServer.cs", "TaxBanditsHarness.cs", "LostReplyHandler.cs", "Guard tests: adapter", "TaxBanditsReturnFilerTests.cs", "TaxBanditsReturnFilerLeakTests.cs". |
| 11 | "Endpoint groups and shared rules", "FilingLock and shared services" (not the checker, discarder or mail orderer), "TaxFilingAlerts", "Audit log", "TR/TaxFilingActors.cs"; tests: "TR/RecordingTaxFilingAuditLog.cs", "Guard tests: alerts". |
| 12 | "Status refresh and follow-ups", job-code "Notes"; tests: "TR/RecordingBackgroundJobScheduler.cs", the status job tests under "Guard tests: jobs" and "Added after the last review". |
| 13 | "Contracts" (GetFilingReview, counts), "Refit methods", "Use case: GetFilingReview", "Use case: GetTaxReturnCounts"; tests: "Other tests" (request handlers, endpoints). |
| 14 | "TR/VendorDraftChecker.cs", "TR/DraftDiscarder.cs", both discard use cases; tests: "Guard tests: deleting a sent return" (not the mail tests). |
| 15 | "Prepare job", "Use case: PrepareTaxReturns", "Use case: GetTaxFiling"; tests: Prepare handler and job tests. |
| 16 | "File job", "Use case: FileTaxReturns"; tests: File handler and job tests, "Guard tests: leak sweep", "Guard tests: permission and two-factor". |
| 17 | Phase 2: "Behavior", "Mockups", "Module, display and Home line", "Page", "Components", "Edits to existing files"; tests: "TaxFilingHost.cs", module, display and page tests, sidebar edit, e2e mock, mock server and two-factor edits, fixtures. |
| 18 | "Page", "PrepareSection", "FilingProgress"; tests: action and polling tests for Prepare. |
| 19 | "DraftsSection", "FileConfirmModal"; tests: action tests for discard and File, "TaxFiling.spec.ts". |
| 20 | "FiledReturnsTable", "TaxFilingWaitingWork.cs"; tests: waiting work, "TaxFilingErrors.spec.ts". |
| 21 | "BowlerTaxRecord.razor" and ".razor.cs"; test: "TaxRecordBackLinkTests.cs". |
| 22 | "TR/MailOrderer.cs", "Use case: OrderMailedCopy"; "Guard tests: deleting a sent return" (mail tests). |
| 23 | "Consent poll", "Job registration". |
| 24 | "Required mail", "Job registration", the `OrderRequiredMail` lines of "File job". |
| 25 | "Earnings check", "Job registration". |
| 26 | "Use case: MarkTaxReturnCorrected". |
| 27 | Phase 2: "docs/help/1099-filing.md", the screenshot spec, help and architecture edits. |

Where the UI code is one file for several commits (the page, its tests, the e2e specs), add only what the commit uses. The e2e mock and fixtures land whole in commit 17.

### Mockups

`docs/plans/mockups/1099-filing/`. **Option 3 (`option-3.html`) is chosen**; options 1 and 2 are kept for reference. Used by commits 17 to 20 and 22. Where the mockup and the code differ, the code wins.

### Progress

- [x] 1. Add the 1099 filing plan and mockups
- [x] 2. Rename 1099 Earnings to Earnings
- [x] 3. Add the Tax.File permission
- [x] 4. Add filing terms to the ubiquitous language
- [x] 5. Add payer and filing settings
- [x] 6. Add the filing values and rules for what is sent
- [x] 7. Add the tax return and tax filing aggregates
- [x] 8. Add the tax return and filing tables
- [x] 9. Read filing candidates and amounts
- [x] 10. Add the TaxBandits filing adapter
- [x] 11. Add the filing lock, audit log and alerts
- [x] 12. Refresh tax return status
- [x] 13. Show the filing review and return counts
- [x] 14. Discard unsent drafts
- [x] 15. Prepare returns
- [x] 16. File prepared returns
- [x] 17. Add the 1099 Filing page, read-only
- [x] 18. Prepare returns from the page
- [x] 19. Check, discard and file drafts from the page
- [x] 20. Follow sent returns on the page and Home
- [x] 21. Return to Filing from the tax record
- [x] 22. Order a mailed copy
- [x] 23. Poll for online access consent
- [x] 24. Mail those who have not consented
- [x] 25. Check filed returns against earnings
- [x] 26. Mark a return corrected
- [x] 27. Document 1099 filing

## Decisions locked in during scoping

Decided 2026-12-16 with the product owner while planning. Where these differ from issue #299, its comments or older docs, these win.

### Delivery and addresses

- **Consent flow with mail as the fallback** (*supersedes* #299's "email, USPS mail, or both" and any per-bowler choice). There is **no delivery choice** at Prepare or File. A bowler with an email gets email delivery (`ONLINE_ACCESS`); a bowler with none gets `POSTAL_ONLY`.
- **Automatic mail on January 25** (Eastern, of the year after the tax year): a scheduled job orders a mailed copy for every transmitted return whose bowler has not consented, and alerts staff with the count. A return transmitted on or after that date gets mail ordered as soon as TaxBandits allows. Drafts prepared on or after that date are created `POSTAL_AND_ONLINE`.
- A **Mail a copy** button on a filed row orders mail early (`Tax.File` plus recent two-factor code).
- No webhook: a job polls consent and status (see "Consent and mailed copies").
- There is no separate bulk send; the batch being prepared is the bulk send.
- Every unverified address needs a kept reason per bowler, even for an email-only copy, because the address goes to the IRS. For bowlers who will get mail, Prepare also asks "verify first?" and links to `/management/bowlers/addresses?bowler={id}`. An address marked Can't Be Verified is listed with no verify link and still needs a reason.

### Names

- A first or last name over 20 characters blocks that bowler at review. No bowler in production has one (product owner, 2026-12-16), so this is only a safety net: no shortening and no workaround screen.

### Permissions

| Action | Permission | Recent two-factor code | Roles |
| --- | --- | --- | --- |
| See the review, problems, deadlines and statuses | `Tax.ViewReadiness` (exists) | No | Admin, Webmaster, Manager |
| Prepare (with warning reasons) | `Tax.File` (new) | Yes | Admin, Webmaster, Manager |
| File | `Tax.File` | Yes | Admin, Webmaster, Manager |
| Discard drafts | `Tax.File` | Yes | Admin, Webmaster, Manager |
| Order a mailed copy | `Tax.File` | Yes | Admin, Webmaster, Manager |

No new role. Not Tournament Director. The API checks `MfaPermission:Tax.File`.

### UI flow (confirmed before the mockups; where "Decided at the mockups" or "Decided while drafting the page" differ, they win)

Page **Tax Reporting → 1099 Filing**, `/management/tax/filing?year=`. The form (1099-MISC) is named on the page so #301 can add the second.

1. **Review.** Year picker (January to April opens on the year just ended, otherwise the current year). Deadlines: send by January 31, 10:00 AM EST for mailed copies; IRS by March 31. Year readiness (existing panel); a year that is not ready blocks Prepare and File. Bowlers at or over the threshold: name (links to the tax record), total and its parts, SSN status, address status, has email, return status. Blocked bowlers with the reason and where to fix it (no SSN, SSN not verified, no address, name or address too long). Left-out bowlers with the reason.
2. **Prepare.** Every unblocked bowler with no return yet; no picking of individuals and no delivery choice. Address reasons per bowler (with "verify first?"). Two-factor code, then progress until the drafts exist.
3. **Drafts.** Count, total, problems per bowler. A draft goes out of date if earnings, name, SSN or address change. Discard one or all. File is off while any draft is out of date; it warns it cannot be undone and asks for the count to be typed.
4. **After filing.** Filed, Accepted, Rejected or Error with what to do next; rejected or errored can be prepared again. Unknown send result shows "Checking with TaxBandits" with no action. A sent, email-delivery row with no consent and no mail ordered offers "Mail a copy". Earnings changed after filing marks the row "Correct in TaxBandits". Not enough credit says to add credit and try again; nothing changes.
5. **Portal Home** waiting-work line: "N 1099 returns need attention" (rejected, error, changed earnings). Not asked for by #299.

### Non-functional targets (confirmed)

| Area | Target |
| --- | --- |
| Volume | About 30 returns a year; never more than 250 per TaxBandits request. No paging. No caching; `no-store`. |
| Speed | Prepare and File run as background jobs; the page shows progress. |
| Concurrency | Never a second return. Unique index on form, year, bowler is the rule; a lock per form and year, state checks and a version check on top. No automatic HTTP or job retries. |
| Unclear results | Never send again until TaxBandits says what happened. A "Filing" state only a status check can move; alert if stuck. |
| SSNs | Decrypted only in the TaxBandits adapter, just before sending, one batch at a time. Never in the browser, job arguments, logs, traces, errors, alerts, audit entries or job history. Tokens treated the same. No request or reply bodies recorded; keep only vendor error code and field name. Never request or link draft PDFs. |
| Amounts and addresses | Private data. No totals by bowler in logs or alerts; ids only. |
| Who may file | `Tax.File` plus recent two-factor code. The person and the two-factor proof are saved on the filing; the job refuses a filing without them. |
| Record | Every prepare, discard, file and warning override audits who, when, form, count, total. Filed name, address, amounts kept as filed. Staff alert on filing. |
| TaxBandits down | Review still works. Prepare and File fail clearly and can be tried again. |
| Retention | Filings, returns and history kept for good. Nothing new holds an SSN, only its hash. No purge job. |

### Dates

- Go/no-go for tax year 2026: **2027-01-15**, a full sandbox run (#291). If it fails, 2026 is filed with the current process.
- TaxBandits production approval takes 2-3 business days after a review; submit the questionnaire by about January 5 (#291).
- Transmit by **January 31, 2027, 10:00 AM EST** for mailed copies; IRS e-file by March 31, 2027.

### Taken from issue #299 and its comments

**Rules**

- A year that is not ready for a form blocks all filing of that form, and of no other. A bowler with no SSN, or whose TIN status is not Verified or Manually verified, is blocked; so is a bowler with no address. Others can still be filed.
- Two steps: **Prepare** creates drafts for one form and year; **File** sends them and cannot be undone.
- If earnings, name, SSN or address change after Prepare, the draft must be prepared again. One return per bowler, form and year; a double click or a partial failure never files a second. Blocked bowlers can be filed later in the same year.
- Statuses shown: Prepared, Filed, Accepted, Rejected, Error. Filed amounts, name and address are kept as filed. If earnings later change, results still update and staff get an alert and a mark; the correction is made by hand in TaxBandits.
- Not enough TaxBandits credit (402 on Transmit) refuses the whole request: nothing changes status, and File can be tried again.
- 1099-MISC, earnings from #297 in box 3. No state returns, no withholding. Corrections, 1099-NEC (#301), and bowlers who died or live outside the US are out of scope.

**Design (tech lead and security notes)**

- `IInformationReturnFiler` in `Features/TaxReporting` (prepare, discard, file, get status), implemented in `Neba.Api/TaxBandits`; vendor types never leave that folder.
- `TaxFiling` (form, year, batch, state, prepared and filed by and at) and `TaxReturn` (own ID, form, year, bowler, frozen amounts, name, address, vendor record ID, status, warning reason). The form is a SmartEnum with one value here. Unique on form, tax year and bowler, except discarded and rejected returns.
- Review, Prepare and File read amounts and readiness from `ITaxFormAmountSource` / `TaxYearReadinessReader`, never prizes directly.
- `TaxReturn` holds no SSN, only the hash the draft was prepared with.
- Prepare: recheck readiness, save rows, create drafts (at most 250 a request), store record IDs. File: lock keyed by form and year, recheck readiness and frozen values, mark Filing, transmit, store the result. After an unclear result, ask for status; never send again until known. A recurring job refreshes status until final.
- Unknown vendor status: leave ours unchanged and alert.
- Remove default HTTP retries for this client; mark jobs `[NoAutomaticRetry]`; never set `IsForced`. Job arguments hold IDs only. The job acts on saved state, so a re-run files nothing new, and refuses a filing without the saved person and two-factor proof.
- Prepare and File are separate endpoints. Every prepare, discard, file and warning override writes an audit record. Filing alerts staff with form, year, count and who.
- Name suffix "Jr." and "Sr." map to TaxBandits' `Suffix`.
- Before the first live filing: a second review against these lists, and a search of logs, traces, audit tables, job history and Discord for the fake SSNs used in a sandbox run.
- Production needs a whitelisted static domain or IP (domain whitelisting is what the sandbox uses). Rate limit 1,000 a minute.

### Defaults taken (correct any of these)

- The payer is a setting: TaxBandits business ID plus the contact name, phone and email the create call requires.
- TIN tokenization is used when the public key setting is filled; otherwise the SSN is sent over TLS, as TIN matching does.
- Names are converted with the rules in `TaxBanditsName` (accents removed). Its 40-character joined limit does not apply here; 20 per part does.
- The vendor's `PayeeRef` carries the bowler ID, so a create whose reply was lost can be found again.

### Model and behavior (2026-12-16)

- **Two aggregate roots** (*supersedes* #299's single `TaxFiling` batch with prepared and filed columns): `TaxReturn`, one per bowler, form and year; and `TaxFiling`, one staff action (Prepare, File, Discard or Mail) holding who, when, two-factor proof, state and count. A batch can be sent in parts and spans several vendor submissions.
- **Marked corrected:** a row flagged "Correct in TaxBandits" has a button that records who and when (`Tax.File` plus recent two-factor code). The flag returns only if earnings change again.
- Defaults taken (correct any):
  - An errored return stays live in the unique index; preparing again deletes any vendor draft and marks the row Discarded. Only Discarded and Rejected are excluded. "Already transmitted" (`C00-000138`) is never Error.
  - A changed email also makes a draft out of date.
  - A second filtered unique index on form, year and SSN hash stops one SSN being filed twice through duplicate bowler records.
  - **Tokenization** (product owner): built, switched off. Filling `TaxBandits:TinPublicKey` turns it on with no code change; blank means plain SSN over TLS. Unit-test only our encryption; the vendor call is unverified.
  - **Prepare from January 1** (Eastern) after the tax year, else 409, **only when `TaxBandits:Environment` is `Live`** (product owner). The sandbox cannot file a real return, so local and staging can prepare the current year. Local testing: 2026 before January 25 exercises email, consent and "Mail a copy"; 2025 (`?year=2025`) is past it and exercises email-and-mail and the automatic order. Readiness still applies. Tests use a fake clock and cover both settings.
  - Form in the route: `tax-years/{year}/forms/1099-misc/...`. The filer formats the "name as sent", so vendor rules stay in the adapter. The endpoint handler writes the Preparing rows under the lock, then enqueues. Discard and Mail run inside the request; Prepare and File are jobs. File carries `expectedCount` (409 if it differs). Payer settings are checked at Prepare (409 "not configured"), not at startup. Only documented accepted and rejected strings change status; unknown ones alert.
  - History is current columns plus audit events; vendor errors keep the first code and field.

### Design fixes from the test review (2026-12-16; these win over the tables below)

- A Prepare or File job acts only on a `Queued` filing and saves `Running` before any vendor call, so a re-run sends nothing. A filing left `Queued` or `Running` over 30 minutes is failed and alerted.
- A draft found already sent (from TaxBandits' portal) moves to Filed: add transitions Prepared to Filed and Error to Filed, a `sent_outside_at_utc` column, and let the check accept it in place of `filed_filing_id`.
- Counts and the Home line skip a Rejected row once a newer row exists for that bowler.
- Privacy tests reject some response names (`Email`, `Address...`, `Ssn...`). Name them for what the page shows (`Delivery`, `MailingStatus`); if a test still trips, add a second allow list pinned to `Tax.ViewReadiness` endpoints.
- An unclear mail reply is resolved from postal status. If no order shows after 24 hours, alert and let staff press "Mail a copy" again; the job never reorders.
- File stamps `filed_filing_id` on the drafts, which fixes the set the job sends.
- Prepare again on an Error row checks status and deletes inside the request, before the new row is inserted. Error rows can be discarded; Preparing rows cannot until recovery resolves them (grace period 15 minutes). A draft already deleted in the portal counts as deleted.
- Mark corrected clears the changed and alerted times and stores `corrected_total`; any later difference from it flags the row again.
- `tax_filings` gets an "alerted at" column; returns get one each for failed mail and a draft found already sent.
- Audit writes go through `ITaxFilingAuditLog` so tests can record them.

### Fixes from the code review (2026-12-16; these win over everything above)

- **Never adopt a vendor record.** `PayeeRef` belongs to the recipient and is overwritten by later creates, and List returns no amount. For a row still Preparing after the grace period, records listed with `PayeeRef` = bowler id that we do not know and that are `CREATED` are deleted, the row becomes Discarded, staff are alerted and prepare again. A matching record that is not `CREATED` only alerts and the row stays.
- **`C00-000138` is not proof.** A whole-request "already transmitted" is an unknown result: rows stay Filing until status answers per record.
- **Vendor field names** are kept only from a fixed allow list; anything else is dropped (a name could otherwise pass as a field).
- **"Gone" on delete** (`C00-000080`, `C00-000108`) counts only if the list no longer shows the record.
- A Filing row the vendor calls deleted becomes Discarded and alerts **only when the list also no longer shows it** (the status job checks; delete already does). A Filed row still `CREATED` after 24 hours returns to Prepared and alerts.
- Refused rows stay Error even when the whole call also fails. Alerts from status and mail jobs take the alerts lock. Jobs log an exception's type only.
- Left blocked on purpose, with an alert and no screen way out (safe, rare; fix by hand): a Preparing row whose listed match was already sent; a Filed row TaxBandits calls deleted. Orphan cleanup deletes unsent drafts with the bowler's `PayeeRef`, including one made by hand in the portal; production keys must never be shared with another environment. Keep Npgsql "Include Error Detail" off in production, since Hangfire stores a job's exception.
- Accepted limits: a send from TaxBandits' portal between our status call and our delete is lost (no conditional delete exists). A File spread over several submissions can be partly sent before "no credit"; the page says so. The audit event keeps the filing total, as #299's security review asks, which for one return is that bowler's amount.

### Decided at the mockups (2026-12-16)

- **Layout: three stages** (`mockups/1099-filing/option-3.html`): Prepare, Check and file, Follow up.
- **The page "1099 Earnings" becomes "Earnings"** (supersedes #297's name). Change the module name, page title, heading, the tax record's back link, help text (`1099-earnings.md`, `tin-matching.md`, `management-portal.md`), the `Permission:Tax.ViewReadiness` row in `docs/policies/README.md`, `docs/architecture/management-portal.md`, XML summaries and every test that asserts the name. The route, class names and help file name stay. "1099 Filing" keeps its name. Its own commit.
- **One filing page for both forms.** #299 files 1099-MISC only. #301 adds 1099-NEC to the same page with a form picker (`form=` in the address) and its own dates from the review response; this ticket builds no picker. For NEC, #301 also leaves the money total out of the audit record.

### Decided while drafting the page (2026-12-16)

- **The reason box is about the address**, not the SSN. An unverified SSN blocks the bowler; an unverified address needs a reason.
- **Left out** holds only bowlers who have died or live outside the US.
- **Help page is deliberately detailed** (product owner): staff use it once a year. Keep that level when changing it.
- **Arrow keys, Home and End** move between the stage tabs (product owner).
- **Commit order** (product owner approved): consent, mailed copies, the earnings check and marking corrected come last, so the sandbox run is not held up.
- Defaults taken (correct any): one Home line per tax year; a "result unknown" message goes away once nothing is waiting on it, other failure messages stay until the next Prepare or File; the help page suggests filing by January 20.

## TaxBandits 2.0.0: found in the sandbox (2026-12-16)

Tried with made-up names and SSNs against `https://testapi.taxbandits.com/v2.0.0/`. Same token and `Referer` reference ID as the 1.7.3 code. Where these differ from #299's comments or the vendor docs, these win.

### Create (`POST form1099misc/create`)

- Box 3 is `MISCFormData.OtherIncome`. `TaxYear` `"2026"` is accepted.
- The payer is `ReturnHeader.Business.BusinessId` (from `GET Business/List`), **and** `Business.ContactDetails` (at least `LastNm`; we sent first, last, phone, email) or the call is 400 `B00-000070`.
- `ReturnData[].ReturnManifest.DistributionDetails` is honored per return (`POSTAL_AND_ONLINE`, `ONLINE_ACCESS`, `POSTAL_ONLY`), with `PostalType` `USPS_FIRST_CLASS`. Email is required for the online ones (`C00-000054`).
- Partial failure is 207: `SuccessRecords` and `ErrorRecords` (by `SequenceId`; errors are `Id`, `Name`, `Message`). All failed is 400 with `ErrorRecords`. Request-level failures use top-level `Errors`.
- Limits: first and last name 20 each; address line 1 46. `Suffix` `Jr.` is accepted. Apostrophes and hyphens are accepted; accented letters are rejected (`R00-000024`, `R00-000027`). `TaxBandits/TaxBanditsName.cs` already converts to plain letters (it also drops apostrophes).
- Duplicate check: same recipient and same amount is refused (`F01-100032`), whatever the `SequenceId`. A different amount creates a **second** draft, so it does not protect us: an old draft must be deleted before a new one. Deleted returns do not count.
- `Recipient.PayeeRef` (50) is returned by List and Get. The return stores the name, address and TIN **as sent**, even when TaxBandits reuses a `RecipientId` (same SSN, or same `PayeeRef` with a different SSN).
- **`PayeeRef` is per recipient, not per return:** a second create for the same SSN with a new `PayeeRef` changes what List shows for the older returns too.
- `MISCFormData.AccountNum` accepts our own 20-character value, but List does not return it, nor `SequenceId`.

### Finding a return again

- `POST form1099/list` with `TaxYear`, `FormTypes: ["FORM1099MISC"]`, `Business.BusinessId`, `Page`, `PageSize` (100) returns `SubmissionId`, `RecordId`, `PayeeRef`, `RecipientNm`, statuses. With `PayeeRef` = bowler id this finds the draft left by a create whose reply was lost (see "Fixes": it is deleted, never adopted).
- `GET form1099misc/get` takes `SubmissionId` **or** `RecordIds`, not both. **It returns the full TIN in plain text**: never call it from the app.

- **An empty list is 404**, with `Errors[0].Id = "C00-000007"` "No records found" and `TotalPages: 0`. Treat it as a completed, empty result, never a failure.
- `ZipCd` takes 5 digits, `12345-6789` or 9 digits; `Address2` is accepted; suffix `III` is accepted.

### Delete (`DELETE Form1099/delete?submissionId=&recordIds=`)

- **It deletes a transmitted return too** (tried while `TRANSMITTED`). TaxBandits does not protect sent returns, so our code must only ever delete returns in our Draft state, under the form-and-year lock.
- A deleted record then answers status with 400 (`C00-000108`, or `C00-000080` when the submission is empty).

### Transmit (`POST Form1099/transmit`, `{SubmissionId, RecordIds}`)

- Works for some records of a submission; the rest can be sent later.
- Sending records already sent: 400 `C00-000138` "Submission Id is already transmitted". A mix of bad and good: 207, with per-record `Errors`.
- Reply: `Form1099Records[]` with `RecordId`, `FederalStatus { Code "FED-005", Status "TRANSMITTED" }`, `Distribution`.
- One submission per create call, so a batch may span several submissions.

### Status (`GET Form1099/status?submissionId=&recordIds=`)

- Federal status seen: `CREATED`, `TRANSMITTED`. No code in this reply, only `Status`. `Form1099/statusLog?recordId=` uses other codes (`FED_001` CREATERETURN, `FED_002` ORDERPLACED).
- Online access: `CREATED`, `ORDER_RECEIVED`, `EMAIL_SENT`. Postal: `CREATED`, `POSTAL_INITIATED`.
- `ACCEPTED` and rejected were not seen (only in the vendor's samples and docs).

### Consent and mailed copies (1.7.3 calls that work on 2.0.0 returns)

- `POST /v1.7.3/OnlineAccess/Status` with `{SubmissionId, RecordIds}` reads a 2.0.0 return: `ConsentStatus` (seen `NOT_YET_CONSENTED`; docs also give `CONSENTED`), `OnlineAccessStatus` (`EMAIL_SENT`). There is no declined value; a bowler who says no looks like one who has not answered. No webhook is needed.
- `POST /v1.7.3/Utility/RequestPostalByRecordId` with `{RecordIds}` orders a mailed copy after transmission: `Status: "Order Created"`. A few minutes after transmit it answered "has not been transmitted"; about 13 minutes after, it worked. Treat that answer as "try again later".
- List prices (taxbandits.com/pricing, 2026-12-16, not verified against NEBA's account): mail $1.85 a form, online access $0.50. The product owner recalls about $1.30 for mail.

### TIN tokenization

- `POST utility/tintokenization` (2.0.0) returns 200 and a `TKN_` token (2026-12-17; made-up SSN, sandbox public key, nine digits with no dashes). **The path is case-sensitive:** `Utility/TINTokenization` returns 404, which is what the 2026-12-16 attempts sent. A 1099-MISC create through `TaxBanditsReturnFiler` took the token (2026-12-17). `form1099misc/get` then shows the token, not the SSN, but the sandbox console shows the recipient's SSN with the last four digits that were sent (checked by the product owner, 2026-12-17).

### Not verified

- Token expiry.
- Insufficient credit (402) could not be forced. `FormUtility/GetBalance` path returned 404.
- How `CONSENTED`, an IRS rejection and an acceptance look.
- The last time a mailed copy can be ordered after transmission.
- Rate limit reply (429).
- Whether a rejected return counts in TaxBandits' duplicate check (would block refiling the same amount). Try in the sandbox when a rejection can be produced.
- Address characters and ZIP format TaxBandits accepts; whether the 46 and 50 limits fit our address columns; whether create charges credit; name suffixes other than `Jr.`.

## Phase 1: API

The behavior summaries come first; the code drafts follow under "Database code", "Domain code", "Adapter and settings code", "Endpoint and handler code", "Job code" and "Test code". Where a summary and a code draft differ, "Fixes from the code review" and then the code draft win. Nothing has been compiled or run.

### Database layer (functional)

Both tables are in the `financial` schema, with a shadow `id`, a ULID `domain_id` as alternate key, typed ids `TaxReturnId` and `TaxFilingId`, and `xmin` for concurrency. Migration `AddTaxFiling`: new tables only, no backfill, no Software grants, cannot ship in a hotfix. Columns are ordered by meaning.

**`financial.tax_returns`**

| Group | Columns |
| --- | --- |
| Identity | `id`, `domain_id`, `form` (SmartEnum int), `tax_year`, `bowler_id` |
| State | `status`, `status_changed_at_utc`, `status_checked_at_utc` |
| Name as sent | `recipient_first_name` (20), `recipient_last_name` (20), `recipient_suffix` |
| Address as sent | `recipient_street` (46), `recipient_unit`, `recipient_city` (50), `recipient_region` (2), `recipient_postal_code` (10), `recipient_email` (null) |
| Amounts, numeric(9,2) | `tournament_prize_money`, `series_payouts`, `total_amount` |
| Draft input | `ssn_hash` char(44) |
| Warning | `address_override_reason` (500, null) |
| Actions | `prepared_filing_id`, `filed_filing_id` (null), `discarded_filing_id` (null) |
| Vendor | `submission_id`, `record_id`, `error_code` (40), `error_field` |
| Delivery | `delivery_method`, `online_access_status`, `consent_status`, `consent_checked_at_utc` |
| Mail | `mail_filing_id` (null when automatic), `mail_requested_at_utc`, `mail_ordered_at_utc`, `postal_status` |
| After filing | `earnings_changed_at_utc`, `earnings_changed_alerted_at_utc`, `corrected_total`, `corrected_by`, `corrected_at_utc` |
| Alerts | one "alerted at" per repeating condition (rejected, stuck or unknown status), so a failed Discord post is retried and not repeated |

- Statuses: Preparing, Prepared, Filing, Filed, Accepted, Rejected, Error, Discarded.
- Name, address and amounts are complex properties holding the text as sent (names converted as in `TaxBanditsName`), not navigations. Do not reuse `HasAddress`. "Out of date" is computed on read and again at File under the lock: name, address, email, amounts, `ssn_hash`. No SSN, ciphertext or last four anywhere; `ssn_hash` is copied from `bowler_ssns` without decrypting.
- Unique `(form, tax_year, bowler_id)` and unique `(form, tax_year, ssn_hash)`, both where status is not Discarded or Rejected. Unique `record_id` where not null. Indexes on `submission_id` and `(form, tax_year, status)`. FKs to `bowlers` and `tax_filings`, Restrict.
- Checks: `total_amount > 0` and equals its parts; vendor ids present for Prepared, Filing, Filed, Accepted and Rejected (not Error or a Discarded Preparing row); `filed_filing_id` present for Filing, Filed, Accepted, Rejected.
- Discard is allowed only for a never-sent draft, and the row becomes Discarded only after TaxBandits confirms the delete.

**`financial.tax_filings`:** `id`, `domain_id`, `form`, `tax_year`, `kind`, `state` (Queued, Running, Completed, Failed), `requested_by`, `requested_by_name`, `two_factor_accepted_at_utc`, `requested_at_utc`, `completed_at_utc`, `return_count`, `total_amount`, `failure_code` (the page's only way to learn of no credit, vendor down or not sent). A job takes only the filing id and refuses a row without the person and the two-factor proof.

**Concurrency:** keyed lock `tax-filing:{form}:{year}` for Prepare, File, Discard and Mail; polls take it with a short wait; reload after taking it. Save intent before each vendor call (`Preparing`, `Filing`, `mail_requested_at_utc`), store the result in a second save. Never reorder mail automatically after an unclear reply; "not transmitted yet" clears the marker and is retried. A unique violation is `Error.Conflict`.

**Audit:** opt `TaxReturn` and `TaxFiling` in to EF auditing with name, address, email, amounts, `ssn_hash`, override reason and requester name as `[PrivateData]`; add explicit events for prepare, discard, file, override and mail (actor, time, form, year, count, total; bowler id for an override). Jobs set `AmbientActorContext` from `requested_by`. The prepare request's reason field is `[PrivateData]`; no filing reply carries names, addresses or amounts beyond what the page needs. No `ExecuteUpdate`/`ExecuteDelete`. Update `AuditClassificationInventoryTests` and `BowlerForeignKeyInventoryTests`.

**Queries** (`AsNoTracking`, no cache, no paging):

- Review list: union of reportable bowlers (amount sources), left-out bowlers at or over the threshold, and bowlers with any return for the form and year; then batch reads of name, email, address, SSN on file, TIN status, latest return, current totals.
- A Verified TIN status can be stale: compare the profile's `PairHash` with a freshly computed one at review, Prepare and File (through `TinSsnReader`, inside the SSN access tests).
- `ITaxFormAmountSource` needs the two amount parts, and a totals-by-bowler-id read that ignores the threshold and left-out filters (for the earnings-changed check).
- Jobs: status refresh (`Preparing`, `Filing`, `Filed`, grouped by submission; orphan drafts for rows without ids are deleted as in "Fixes"; unknown status changes nothing and alerts); consent poll (sent, email delivery, not consented, no mail ordered); January 25 mail order (same set, after refreshing consent); daily earnings check on Filed and Accepted returns, comparing current totals with `corrected_total` or else `total_amount`, alerting once.

### Domain (functional)

In `Features/TaxReporting/Domain`: `TaxReturn`, `TaxFiling`, `TaxReturnId`, `TaxFilingId`; records `RecipientName`, `RecipientAddress`, `ReturnAmounts` (`Create` checks lengths, total equals parts and is above zero); SmartEnums `TaxForm`, `TaxReturnStatus`, `TaxFilingKind`, `TaxFilingState`, `DeliveryMethod`, `ConsentStatus`; `FilingBlockReason` and `FilingCandidateRules` (no SSN, TIN not verified or stale, no address, name too long or not writable, address too long; which rows need an address reason); error types. Every personal column is marked `[PrivateData]` (unmarked defaults to Public in audit).

| From | To | When |
| --- | --- | --- |
| none | Preparing | Prepare saves intent |
| Preparing | Prepared | create confirmed, ids stored |
| Preparing | Error | vendor refused that record |
| Preparing | Discarded | not sent, or after the grace period nothing is found or the orphan draft is deleted |
| Prepared | Filing | File job, just before transmit |
| Prepared | Discarded | vendor confirms the delete |
| Filing | Filed | transmitted, or status later says sent |
| Filing | Prepared | 402, not sent, or status later says `CREATED` |
| Filing | Error | per-record refusal |
| Filed | Accepted or Rejected | status poll |
| Error | Discarded | prepare again (saved before the new row is inserted) |

Rejected and Discarded are final. `TaxFiling` goes Queued, Running, then Completed or Failed with `failure_code`.

**Delete safety.** Staff can also transmit a draft in TaxBandits' portal, so before any delete (discard, or prepare again on an Error row) ask status; delete only if the vendor says `CREATED`, otherwise move the row to Filed and alert.

**Out of date** (File must refuse): name, address, email, amounts or `ssn_hash` differ; or the bowler is now left out, under the threshold, or no longer Verified (including a changed middle name, which `TinPairHash` covers).

### Contract and adapter (functional)

- `IInformationReturnFiler` (in the feature): format a recipient (or "not sendable"), create (at most 250), transmit, delete, status, find by year and `PayeeRef`, consent, order mail. Call outcome: Completed, NotSent, NoCredit, RateLimited, Refused, Unknown. Per return: Done, Refused (code and field only), AlreadyTransmitted, NotYetAllowed, Unknown. Create takes SSN ciphertext and hash, never digits, and refuses a hash that differs from the draft's. `TinSsnReader` gains a batch read; update its and `BowlerSsn`'s comments.
- `Neba.Api/TaxBandits`: `TaxBanditsReturnFiler` (2.0.0 create, list, status, transmit, delete; 1.7.3 consent and postal; one submission per create; handles 207, all-failed 400 and top-level errors; never calls `form1099misc/get`; logs no bodies), `TaxBanditsFilingWire`, `TaxBanditsFilingStatus`, `TaxBanditsTinTokenizer`. Edit `TaxBanditsHosts` (2.0.0 base; live unverified), settings, validator, configuration (longer timeout, same no-retry, no-redirect, no-logger client), `TaxBanditsName` (per-part, 20 each), log messages. Add the filer to `SsnSecretAccessTests`. Retries are already off for the client and the website's `ITaxReportingApi`.
- Settings: `TaxBandits:PayerBusinessId`, `PayerContactFirstName`, `PayerContactLastName`, `PayerContactPhone`, `PayerContactEmail`, `TinPublicKey` (base64 body on one line; the validator and `check-taxbandits-secrets.sh` refuse whitespace, and contact names may hold spaces, so relax the rule for them). Edit `appsettings.json`, `AppHost.cs` (payer values in `piiSecrets`; public key as a plain environment value, because secret parameters refuse empty), `cd.yml`, `staging.yml`, `hotfix.yml`, the check script and its test, `TaxBanditsSettingsFactory`. The product owner adds GitHub secrets and local user secrets.

### Permission

`Permissions.FileTaxReturns` = `Tax.File`; Webmaster and Manager in `SecurityRoleSeeder`. Docs: `permission-based-security.md`, `docs/policies/README.md`, `mfa-permission.md`. Store the two-factor time from the stored session (`IStoredSessionReader`), which the handler judges, not the token claim.

### Endpoints (functional)

`{f}` = `tax-years/{year}/forms/{form}`. All `no-store`; 401 and 403; 400 where validated.

| Use case | Route | Policy | Success | Errors |
| --- | --- | --- | --- | --- |
| `GetFilingReview` | `GET {f}/returns` | ViewReadiness | 200: deadlines, ready, candidates, blocked, left out, returns, latest filing | 400 |
| `GetTaxReturnCounts` | `GET {f}/returns/counts` | ViewReadiness | 200: rejected, error, changed | 400 |
| `PrepareTaxReturns` | `POST {f}/returns` | Mfa File | 202 filing id, count | 409 too early, not ready, nothing to prepare, running, busy, not configured, reason missing or unwanted, unknown bowler; 422 a stored value cannot go on a return |
| `FileTaxReturns` | `POST {f}/transmissions` | Mfa File | 202 filing id | 409 no drafts, out of date, not ready, count differs, busy |
| `DiscardTaxReturnDrafts` | `DELETE {f}/drafts` | Mfa File | 204 | 409 busy, not confirmed, already sent |
| `DiscardTaxReturn` | `DELETE tax-returns/{id}` | Mfa File | 204, also when gone | 409 not a draft, not confirmed |
| `GetTaxFiling` | `GET tax-filings/{id}` | ViewReadiness | 200 state, failure code, per-return results | 404 |
| `OrderMailedCopy` | `POST tax-returns/{id}/mailed-copy` | Mfa File | 202, 204 if already | 404; 409 not sent, not yet allowed, consented, result unknown |
| `MarkTaxReturnCorrected` | `PUT tax-returns/{id}/correction` | Mfa File | 204, also if marked | 404; 409 not flagged |

Endpoint groups `TaxReturnsEndpointGroup`, `TaxFilingsEndpointGroup`. The prepare reason field is `[PrivateData]`. Responses carry names, amounts, "has email" and address status; never address text, email, SSN or tokens. The review endpoint joins the `BowlerContactExposureTests` left-out allow list under the same property name.

### Handlers, jobs, alerts, audit (functional)

- `FilingCandidateReader` is the one read behind review, Prepare and File. Also `FilingLock`, `TaxFilingAlerts`, `Auditing/TaxFilingAuditLog`. Edit `YearlyEarningsReader`, `ITaxFormAmountSource`, `TaxFormAmount`, `TaxFormAmounts`, `PrizeAmountSource`, `TinSsnReader`, `TaxReportingFeatureConfiguration`.
- Jobs (ids only, `[NoAutomaticRetry]`, set `AmbientActorContext`): `PrepareTaxReturnsJob(filingId)`; `FileTaxReturnsJob(filingId)`; `RefreshTaxReturnStatus` (1, 5, 15, 30, 60 minutes after a send, then every 4 hours while any row is Preparing, Filing or Filed; recovery; postal status; fails a filing left Running over 30 minutes); `PollConsent` (daily); `OrderRequiredMail` (daily, plus delayed runs after a File on or after January 25); `CheckFiledEarnings` (daily). Register in a `UseTaxFilingJobs` call in `InfrastructureConfiguration`.
- Alerts (ids, form, year, counts, codes): sent, failed (including no credit), per-return errors or rejections, unknown after 24 hours, unknown status, mail ordered or failed, earnings changed, draft found already sent.
- Audit events: `Tax:Prepare`, `Tax:Discard`, `Tax:File`, `Tax:WarningOverride`, `Tax:Mail`, `Tax:MarkCorrected`; automatic mail uses the actor `tax-filing`.
- Contracts: one folder per use case, value classes like `TinStatusValues`, nine `ITaxReportingApi` methods.
- Ubiquitous language: Tax Return, Tax Filing, Draft, Transmit, Payer, Recipient, Online Access Consent, Mailed Copy.

### Tests (functional), one group per piece of work

U = unit, I = integration.

1. **Permission** (U): `Tax.File` exists; Webmaster, Manager, Admin get it; Tournament Director does not.
2. **Domain** (U): `TaxReturnTests` (every allowed transition, every other refused; finals; discard only never-sent; earnings flag once, cleared, raised again); `TaxFilingTests`; `RecipientNameTests`, `RecipientAddressTests`, `ReturnAmountsTests` (limits, total equals parts); `FilingCandidateRulesTests` (each block reason, stale Verified after a middle-name change, address reasons).
3. **Persistence** (I): `TaxReturnConfigurationTests` (one live return per bowler and per SSN hash, Error still blocks, checks, `xmin`), `TaxFilingConfigurationTests`, `TaxFilingAuditTests` (personal columns masked).
4. **Readers** (I): amount sources give two parts and unfiltered totals; `FilingCandidateReaderTests` (union; every out-of-date cause).
5. **Settings and adapter** (U, WireMock): validator; tokenizer round-trip with a test key, blank key sends plain; `TaxBanditsReturnFilerTests` (207, all-failed 400, `C00-000138`, 402, 429, dropped reply and 5xx are Unknown, one POST each, no `form1099misc/get`, nothing sensitive in logs or errors even when echoed).
6. **Prepare** (I): every refusal (including the Live-only January 1 edge in Eastern time); rows saved before any vendor call; job gets the filing id only; batches of 250 (251 bowlers); lost reply stays Preparing and never re-creates; second run calls nothing; missing proof refused.
7. **File** (I): refusals; `Filing` saved before transmit; 402 and NotSent return to Prepared; Unknown stays Filing; re-run transmits nothing; vendor succeeds but the save fails and nothing is sent twice.
8. **Discard** (I): status before delete; delete only when `CREATED`; a sent draft moves to Filed and is never deleted.
9. **Status refresh** (I): orphan drafts deleted, never adopted; mixed matches only alert; documented strings only; unknown alerts once; timeouts; a failed Discord post retries, a sent one does not repeat.
10. **Consent and mail** (I): intent saved first; unclear never reordered; not-yet-allowed clears the marker; one order for job plus button; January 25 Eastern edge; consent refreshed first.
11. **Earnings and corrected** (I): flag and alert once; compares with `corrected_total`; a total of zero is flagged.
12. **Endpoints**: endpoint (Verify, fixed seed), summary and validator tests for all nine; `TaxFilingAuthorizationTests` (401, 403, read cannot act, every write refuses a missing or stale code, session time used, `no-store`); client retries none of the writes.
13. **Wiring and leak sweep** (I): `[NoAutomaticRetry]`, id-only job records; `TaxFilingLeakTests` runs prepare, file, poll and mail with a known fake SSN and sweeps logs, traces, alerts, audit, job arguments and new columns (`SsnLeakAssertions`).

**Support:** factories for every new type (domain states reached through real transitions), `TaxFilingSeed`, `TaxBanditsSettingsFactory` and `TaxFormAmountFactory` updates, `TaxBanditsServer` 2.0.0 routes, a handler that forwards then throws (lost reply). 402, 429, Accepted, Rejected and `CONSENTED` shapes were never seen, so those tests pin our guess.

**Will break:** `SsnSecretAccessTests`, `BowlerContactExposureTests`, audit and foreign-key inventory snapshots, `SecurityRoleSeederTests`, `TaxBanditsHostsTests`, the settings validator and check-script tests, `PiiVaultAccessTests`, users of `TaxFormAmount`.

### Domain code

Not compiled. `TR/` is `src/Neba.Api/Features/TaxReporting/`.

#### Contracts value classes

##### src/Neba.Api.Contracts/TaxReporting/TaxFormValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The tax forms, as the API names them in routes and replies. The website shares these.</summary>
public static class TaxFormValues
{
    /// <summary>1099-MISC.</summary>
    public const string Misc1099 = "1099-misc";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Misc1099];
}
```

##### src/Neba.Api.Contracts/TaxReporting/TaxReturnStatusValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The names of a tax return's statuses, as the API sends them.</summary>
public static class TaxReturnStatusValues
{
    /// <summary>A draft is being created.</summary>
    public const string Preparing = "preparing";

    /// <summary>A draft exists and has not been sent.</summary>
    public const string Prepared = "prepared";

    /// <summary>The return is being sent, or the result is not known yet.</summary>
    public const string Filing = "filing";

    /// <summary>The return was sent.</summary>
    public const string Filed = "filed";

    /// <summary>The IRS accepted the return.</summary>
    public const string Accepted = "accepted";

    /// <summary>The IRS rejected the return.</summary>
    public const string Rejected = "rejected";

    /// <summary>TaxBandits refused the return.</summary>
    public const string Error = "error";

    /// <summary>The draft was discarded.</summary>
    public const string Discarded = "discarded";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [Preparing, Prepared, Filing, Filed, Accepted, Rejected, Error, Discarded];
}
```

##### src/Neba.Api.Contracts/TaxReporting/TaxFilingKindValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The kinds of staff filing action.</summary>
public static class TaxFilingKindValues
{
    /// <summary>Create drafts.</summary>
    public const string Prepare = "prepare";

    /// <summary>Send drafts.</summary>
    public const string File = "file";

    /// <summary>Delete drafts.</summary>
    public const string Discard = "discard";

    /// <summary>Order a mailed copy.</summary>
    public const string Mail = "mail";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Prepare, File, Discard, Mail];
}
```

##### src/Neba.Api.Contracts/TaxReporting/TaxFilingStateValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The states of a filing action.</summary>
public static class TaxFilingStateValues
{
    /// <summary>Waiting to run.</summary>
    public const string Queued = "queued";

    /// <summary>Running.</summary>
    public const string Running = "running";

    /// <summary>Finished. Single returns may still have errors.</summary>
    public const string Completed = "completed";

    /// <summary>Stopped before it finished.</summary>
    public const string Failed = "failed";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Queued, Running, Completed, Failed];
}
```

##### src/Neba.Api.Contracts/TaxReporting/TaxFilingFailureValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a filing action failed.</summary>
public static class TaxFilingFailureValues
{
    /// <summary>TaxBandits could not be reached. Nothing was sent.</summary>
    public const string NotSent = "notSent";

    /// <summary>Not enough TaxBandits credit.</summary>
    public const string NoCredit = "noCredit";

    /// <summary>TaxBandits was limiting requests.</summary>
    public const string RateLimited = "rateLimited";

    /// <summary>TaxBandits refused the whole request.</summary>
    public const string Refused = "refused";

    /// <summary>The result is not known yet. The website is checking.</summary>
    public const string ResultUnknown = "resultUnknown";

    /// <summary>The action did not finish in time.</summary>
    public const string TimedOut = "timedOut";

    /// <summary>The action held no person or two-factor proof.</summary>
    public const string NotAuthorized = "notAuthorized";

    /// <summary>A draft changed after the File request, so nothing was sent for it.</summary>
    public const string OutOfDate = "outOfDate";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [NotSent, NoCredit, RateLimited, Refused, ResultUnknown, TimedOut, NotAuthorized, OutOfDate];
}
```

##### src/Neba.Api.Contracts/TaxReporting/DeliveryMethodValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>How a bowler gets their copy.</summary>
public static class DeliveryMethodValues
{
    /// <summary>By email.</summary>
    public const string OnlineAccess = "onlineAccess";

    /// <summary>By email and mail.</summary>
    public const string PostalAndOnline = "postalAndOnline";

    /// <summary>By mail.</summary>
    public const string PostalOnly = "postalOnly";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [OnlineAccess, PostalAndOnline, PostalOnly];
}
```

##### src/Neba.Api.Contracts/TaxReporting/ConsentStatusValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Whether a bowler has agreed to get their copy online.</summary>
public static class ConsentStatusValues
{
    /// <summary>No answer. A refusal looks the same.</summary>
    public const string NotYetConsented = "notYetConsented";

    /// <summary>Agreed.</summary>
    public const string Consented = "consented";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [NotYetConsented, Consented];
}
```

##### src/Neba.Api.Contracts/TaxReporting/OnlineAccessStatusValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Where the emailed copy stands.</summary>
public static class OnlineAccessStatusValues
{
    /// <summary>Not sent.</summary>
    public const string Created = "created";

    /// <summary>Ordered.</summary>
    public const string Ordered = "ordered";

    /// <summary>The email was sent.</summary>
    public const string EmailSent = "emailSent";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Created, Ordered, EmailSent];
}
```

##### src/Neba.Api.Contracts/TaxReporting/MailingStatusValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Where the mailed copy stands.</summary>
public static class MailingStatusValues
{
    /// <summary>Not ordered.</summary>
    public const string Created = "created";

    /// <summary>Mailing has started.</summary>
    public const string Initiated = "initiated";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Created, Initiated];
}
```

##### src/Neba.Api.Contracts/TaxReporting/FilingBlockReasonValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a bowler's return cannot be prepared.</summary>
public static class FilingBlockReasonValues
{
    /// <summary>No SSN is on file.</summary>
    public const string NoSsn = "noSsn";

    /// <summary>The name and SSN are not verified.</summary>
    public const string TinNotVerified = "tinNotVerified";

    /// <summary>No mailing address.</summary>
    public const string NoAddress = "noAddress";

    /// <summary>A first or last name is too long.</summary>
    public const string NameTooLong = "nameTooLong";

    /// <summary>The name holds characters TaxBandits does not take.</summary>
    public const string NameNotSendable = "nameNotSendable";

    /// <summary>The street or city is too long.</summary>
    public const string AddressTooLong = "addressTooLong";

    /// <summary>Another bowler record holds the same SSN.</summary>
    public const string SharedSsn = "sharedSsn";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [NoSsn, TinNotVerified, NoAddress, NameTooLong, NameNotSendable, AddressTooLong, SharedSsn];
}
```

#### Ids and SmartEnums

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturnId.cs

```csharp
using StronglyTypedIds;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Unique identifier for a tax return.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxReturnId;
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingId.cs

```csharp
using StronglyTypedIds;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Unique identifier for a tax filing action.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxFilingId;
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxForm.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A tax form the website files.</summary>
internal sealed class TaxForm
    : SmartEnum<TaxForm>
{
    public static readonly TaxForm Misc1099 = new(TaxFormValues.Misc1099, 1);

    private TaxForm(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturnStatus.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where a tax return stands. The values are stored, and the unique indexes filter on them.</summary>
internal sealed class TaxReturnStatus
    : SmartEnum<TaxReturnStatus>
{
    public static readonly TaxReturnStatus Preparing = new(TaxReturnStatusValues.Preparing, 1);
    public static readonly TaxReturnStatus Prepared = new(TaxReturnStatusValues.Prepared, 2);
    public static readonly TaxReturnStatus Filing = new(TaxReturnStatusValues.Filing, 3);
    public static readonly TaxReturnStatus Filed = new(TaxReturnStatusValues.Filed, 4);
    public static readonly TaxReturnStatus Accepted = new(TaxReturnStatusValues.Accepted, 5);
    public static readonly TaxReturnStatus Rejected = new(TaxReturnStatusValues.Rejected, 6);
    public static readonly TaxReturnStatus Error = new(TaxReturnStatusValues.Error, 7);
    public static readonly TaxReturnStatus Discarded = new(TaxReturnStatusValues.Discarded, 8);

    private TaxReturnStatus(string name, int value)
        : base(name, value)
    {
    }

    /// <summary>A live return holds its bowler's place for the form and year.</summary>
    public bool IsLive => this != Rejected && this != Discarded;

    public bool IsSent => this == Filed || this == Accepted;
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingKind.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The staff action a filing records.</summary>
internal sealed class TaxFilingKind
    : SmartEnum<TaxFilingKind>
{
    public static readonly TaxFilingKind Prepare = new(TaxFilingKindValues.Prepare, 1);
    public static readonly TaxFilingKind File = new(TaxFilingKindValues.File, 2);
    public static readonly TaxFilingKind Discard = new(TaxFilingKindValues.Discard, 3);
    public static readonly TaxFilingKind Mail = new(TaxFilingKindValues.Mail, 4);

    private TaxFilingKind(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingState.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>How far a filing action has got.</summary>
internal sealed class TaxFilingState
    : SmartEnum<TaxFilingState>
{
    public static readonly TaxFilingState Queued = new(TaxFilingStateValues.Queued, 1);
    public static readonly TaxFilingState Running = new(TaxFilingStateValues.Running, 2);
    public static readonly TaxFilingState Completed = new(TaxFilingStateValues.Completed, 3);
    public static readonly TaxFilingState Failed = new(TaxFilingStateValues.Failed, 4);

    private TaxFilingState(string name, int value)
        : base(name, value)
    {
    }

    public bool IsFinished => this == Completed || this == Failed;
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingFailure.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a filing action failed. Our own codes only, never vendor text.</summary>
internal sealed class TaxFilingFailure
    : SmartEnum<TaxFilingFailure>
{
    public static readonly TaxFilingFailure NotSent = new(TaxFilingFailureValues.NotSent, 1);
    public static readonly TaxFilingFailure NoCredit = new(TaxFilingFailureValues.NoCredit, 2);
    public static readonly TaxFilingFailure RateLimited = new(TaxFilingFailureValues.RateLimited, 3);
    public static readonly TaxFilingFailure Refused = new(TaxFilingFailureValues.Refused, 4);
    public static readonly TaxFilingFailure ResultUnknown = new(TaxFilingFailureValues.ResultUnknown, 5);
    public static readonly TaxFilingFailure TimedOut = new(TaxFilingFailureValues.TimedOut, 6);
    public static readonly TaxFilingFailure NotAuthorized = new(TaxFilingFailureValues.NotAuthorized, 7);
    public static readonly TaxFilingFailure OutOfDate = new(TaxFilingFailureValues.OutOfDate, 8);

    private TaxFilingFailure(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/DeliveryMethod.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>How a bowler gets their copy. Fixed when the draft is prepared.</summary>
internal sealed class DeliveryMethod
    : SmartEnum<DeliveryMethod>
{
    public static readonly DeliveryMethod OnlineAccess = new(DeliveryMethodValues.OnlineAccess, 1);
    public static readonly DeliveryMethod PostalAndOnline = new(DeliveryMethodValues.PostalAndOnline, 2);
    public static readonly DeliveryMethod PostalOnly = new(DeliveryMethodValues.PostalOnly, 3);

    private DeliveryMethod(string name, int value)
        : base(name, value)
    {
    }

    public bool IncludesMail => this != OnlineAccess;

    public bool IncludesEmail => this != PostalOnly;

    public static DeliveryMethod For(bool hasEmail, int taxYear, DateTimeOffset now)
    {
        if (!hasEmail)
        {
            return PostalOnly;
        }

        return TaxFilingCalendar.IsAutomaticMailDue(taxYear, now) ? PostalAndOnline : OnlineAccess;
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/ConsentStatus.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Whether the bowler has agreed to get their copy online.</summary>
internal sealed class ConsentStatus
    : SmartEnum<ConsentStatus>
{
    public static readonly ConsentStatus NotYetConsented = new(ConsentStatusValues.NotYetConsented, 1);
    public static readonly ConsentStatus Consented = new(ConsentStatusValues.Consented, 2);

    private ConsentStatus(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/OnlineAccessStatus.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where the emailed copy stands.</summary>
internal sealed class OnlineAccessStatus
    : SmartEnum<OnlineAccessStatus>
{
    public static readonly OnlineAccessStatus Created = new(OnlineAccessStatusValues.Created, 1);
    public static readonly OnlineAccessStatus Ordered = new(OnlineAccessStatusValues.Ordered, 2);
    public static readonly OnlineAccessStatus EmailSent = new(OnlineAccessStatusValues.EmailSent, 3);

    private OnlineAccessStatus(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/MailingStatus.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where the mailed copy stands.</summary>
internal sealed class MailingStatus
    : SmartEnum<MailingStatus>
{
    public static readonly MailingStatus Created = new(MailingStatusValues.Created, 1);
    public static readonly MailingStatus Initiated = new(MailingStatusValues.Initiated, 2);

    private MailingStatus(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturnAlert.cs

```csharp
using Ardalis.SmartEnum;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A condition staff are told about once. Each has its own "alerted at" column.</summary>
internal sealed class TaxReturnAlert
    : SmartEnum<TaxReturnAlert>
{
    public static readonly TaxReturnAlert Rejected = new(nameof(Rejected), 1);
    public static readonly TaxReturnAlert Stuck = new(nameof(Stuck), 2);
    public static readonly TaxReturnAlert UnknownStatus = new(nameof(UnknownStatus), 3);
    public static readonly TaxReturnAlert MailFailed = new(nameof(MailFailed), 4);
    public static readonly TaxReturnAlert FoundSent = new(nameof(FoundSent), 5);

    /// <summary>A draft removed, or a send that never happened.</summary>
    public static readonly TaxReturnAlert Reset = new(nameof(Reset), 6);

    private TaxReturnAlert(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/FilingBlockReason.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a bowler's return cannot be prepared.</summary>
internal sealed class FilingBlockReason
    : SmartEnum<FilingBlockReason>
{
    public static readonly FilingBlockReason NoSsn = new(FilingBlockReasonValues.NoSsn, 1);
    public static readonly FilingBlockReason TinNotVerified = new(FilingBlockReasonValues.TinNotVerified, 2);
    public static readonly FilingBlockReason NoAddress = new(FilingBlockReasonValues.NoAddress, 3);
    public static readonly FilingBlockReason NameTooLong = new(FilingBlockReasonValues.NameTooLong, 4);
    public static readonly FilingBlockReason NameNotSendable = new(FilingBlockReasonValues.NameNotSendable, 5);
    public static readonly FilingBlockReason AddressTooLong = new(FilingBlockReasonValues.AddressTooLong, 6);
    public static readonly FilingBlockReason SharedSsn = new(FilingBlockReasonValues.SharedSsn, 7);

    private FilingBlockReason(string name, int value)
        : base(name, value)
    {
    }
}
```

#### Errors

##### src/Neba.Api.Contracts/TaxReporting/StaleDraftReasonValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a draft is out of date.</summary>
public static class StaleDraftReasonValues
{
    /// <summary>The earnings changed.</summary>
    public const string Amount = "amount";

    /// <summary>The bowler's name changed.</summary>
    public const string Name = "name";

    /// <summary>The bowler's email changed.</summary>
    public const string Email = "email";

    /// <summary>The mailing address changed.</summary>
    public const string Address = "address";

    /// <summary>The SSN changed.</summary>
    public const string Ssn = "ssn";

    /// <summary>The bowler can no longer be filed as things stand.</summary>
    public const string NoLongerEligible = "noLongerEligible";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Amount, Name, Email, Address, Ssn, NoLongerEligible];
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/StaleDraftReason.cs

```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a draft is out of date.</summary>
internal sealed class StaleDraftReason
    : SmartEnum<StaleDraftReason>
{
    public static readonly StaleDraftReason Amount = new(StaleDraftReasonValues.Amount, 1);
    public static readonly StaleDraftReason BowlerName = new(StaleDraftReasonValues.Name, 2);
    public static readonly StaleDraftReason Email = new(StaleDraftReasonValues.Email, 3);
    public static readonly StaleDraftReason Address = new(StaleDraftReasonValues.Address, 4);
    public static readonly StaleDraftReason Ssn = new(StaleDraftReasonValues.Ssn, 5);
    public static readonly StaleDraftReason NoLongerEligible = new(StaleDraftReasonValues.NoLongerEligible, 6);

    private StaleDraftReason(string name, int value)
        : base(name, value)
    {
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturnErrors.cs

```csharp
using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a tax return action was refused.</summary>
internal static class TaxReturnErrors
{
    private const string Prefix = "TaxReporting.TaxReturn.";

    public static readonly Error NotDraft = Conflict("NotDraft", "Only a draft that was never sent can be discarded.");

    public static readonly Error NotSent = Conflict("NotSent", "This return has not been sent.");

    public static readonly Error NotEmailDelivery = Conflict("NotEmailDelivery", "This bowler's copy already goes by mail.");

    public static readonly Error Consented = Conflict("Consented", "This bowler agreed to get their copy online.");

    public static readonly Error MailAlreadyOrdered = Conflict("MailAlreadyOrdered", "A mailed copy is already ordered.");

    public static readonly Error MailResultUnknown = Conflict(
        "MailResultUnknown", "A mail order was sent and its result is not known yet.");

    public static readonly Error NotFlagged = Conflict("NotFlagged", "This return is not marked for correction.");

    public static readonly Error NoVendorRecord = Conflict("NoVendorRecord", "TaxBandits holds no record for this return.");

    public static readonly Error FilingMismatch = Conflict("FilingMismatch", "This action does not apply to this return.");

    public static readonly Error AddressReasonRequired = Validation(
        "AddressReasonRequired", "A reason is required for an address that is not verified.");

    public static readonly Error AddressReasonNotWanted = Validation(
        "AddressReasonNotWanted", "This address is verified and takes no reason.");

    public static readonly Error AddressReasonTooLong = Validation("AddressReasonTooLong", "The reason is too long.");

    public static readonly Error EmailRequired = Validation("EmailRequired", "Email delivery needs an email address.");

    public static readonly Error NameRequired = Validation("NameRequired", "A first and last name are required.");

    public static readonly Error NameTooLong = Validation("NameTooLong", "A first or last name is too long.");

    public static readonly Error SuffixUnknown = Validation("SuffixUnknown", "The name suffix is not known.");

    public static readonly Error AddressRequired = Validation("AddressRequired", "A complete United States address is required.");

    public static readonly Error AddressTooLong = Validation("AddressTooLong", "The street or city is too long.");

    public static readonly Error AmountsInvalid = Validation(
        "AmountsInvalid", "The amounts must be whole cents, not negative, and total more than zero.");

    public static Error NotFound(TaxReturnId id)
        => Error.NotFound(
            Prefix + "NotFound",
            "The tax return was not found.",
            new Dictionary<string, object> { ["TaxReturnId"] = id.ToString() });

    public static Error InvalidTransition(TaxReturnStatus from)
        => Error.Conflict(
            Prefix + "InvalidTransition",
            "The return's status does not allow this.",
            new Dictionary<string, object> { ["Status"] = from.Name });

    private static Error Conflict(string name, string description)
        => Error.Conflict(Prefix + name, description);

    private static Error Validation(string name, string description)
        => Error.Validation(Prefix + name, description);
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingErrors.cs

```csharp
using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a filing action was refused.</summary>
internal static class TaxFilingErrors
{
    private const string Prefix = "TaxReporting.TaxFiling.";

    public static readonly Error NotAuthorized = Error.Forbidden(
        Prefix + "NotAuthorized", "A filing needs the person and their two-factor proof.");

    public static readonly Error NoReturns = Error.Conflict(Prefix + "NoReturns", "There are no returns to act on.");

    public static readonly Error NotQueued = Error.Conflict(Prefix + "NotQueued", "This filing has already started.");

    public static readonly Error AlreadyFinished = Error.Conflict(Prefix + "AlreadyFinished", "This filing has finished.");

    public static Error NotFound(TaxFilingId id)
        => Error.NotFound(
            Prefix + "NotFound",
            "The filing was not found.",
            new Dictionary<string, object> { ["TaxFilingId"] = id.ToString() });
}
```

#### Value records and calendar

##### src/Neba.Api/Features/TaxReporting/Domain/RecipientName.cs

```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A bowler's name exactly as sent on a return.</summary>
internal sealed record RecipientName
{
    public const int MaxPartLength = 20;

    private RecipientName()
    {
    }

    public string FirstName { get; private init; } = null!;

    public string LastName { get; private init; } = null!;

    public string? Suffix { get; private init; }

    public static ErrorOr<RecipientName> Create(string firstName, string lastName, NameSuffix? suffix)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            return TaxReturnErrors.NameRequired;
        }

        return firstName.Length > MaxPartLength || lastName.Length > MaxPartLength
            ? TaxReturnErrors.NameTooLong
            : new RecipientName { FirstName = firstName, LastName = lastName, Suffix = suffix?.Value };
    }

    public override string ToString() => "[REDACTED]";
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/RecipientNameFormat.cs

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A legal name written the way the filer takes it, or why it cannot be.</summary>
internal sealed record RecipientNameFormat
{
    private RecipientNameFormat()
    {
    }

    public RecipientName? Name { get; private init; }

    public FilingBlockReason? Problem { get; private init; }

    public static RecipientNameFormat Formatted(RecipientName name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new() { Name = name };
    }

    public static RecipientNameFormat TooLong { get; } = new() { Problem = FilingBlockReason.NameTooLong };

    public static RecipientNameFormat NotSendable { get; } = new() { Problem = FilingBlockReason.NameNotSendable };

    public override string ToString() => "[REDACTED]";
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/RecipientAddress.cs

```csharp
using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A United States mailing address exactly as sent on a return.</summary>
internal sealed record RecipientAddress
{
    public const int MaxStreetLength = 46;

    public const int MaxCityLength = 50;

    public const int MaxUnitLength = 46;

    public const int RegionLength = 2;

    public const int MaxPostalCodeLength = 10;

    private RecipientAddress()
    {
    }

    public string Street { get; private init; } = null!;

    public string? Unit { get; private init; }

    public string City { get; private init; } = null!;

    public string Region { get; private init; } = null!;

    public string PostalCode { get; private init; } = null!;

    public static ErrorOr<RecipientAddress> Create(Address? address)
    {
        if (address is null
            || address.Country != Country.UnitedStates
            || string.IsNullOrWhiteSpace(address.Street)
            || string.IsNullOrWhiteSpace(address.City)
            || address.Region.Length != RegionLength
            || string.IsNullOrWhiteSpace(address.PostalCode)
            || address.PostalCode.Length > MaxPostalCodeLength)
        {
            return TaxReturnErrors.AddressRequired;
        }

        var street = address.Street.Trim();
        var city = address.City.Trim();

        var unit = string.IsNullOrWhiteSpace(address.Unit) ? null : address.Unit.Trim();

        if (street.Length > MaxStreetLength || city.Length > MaxCityLength || unit?.Length > MaxUnitLength)
        {
            return TaxReturnErrors.AddressTooLong;
        }

        return new RecipientAddress
        {
            Street = street,
            Unit = unit,
            City = city,
            Region = address.Region,
            PostalCode = address.PostalCode,
        };
    }

    public override string ToString() => "[REDACTED]";
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/ReturnAmounts.cs

```csharp
using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The amounts on a return, by part.</summary>
internal sealed record ReturnAmounts
{
    // numeric(9,2)
    private const decimal Max = 9_999_999.99m;

    private ReturnAmounts()
    {
    }

    public decimal TournamentPrizeMoney { get; private init; }

    public decimal SeriesPayouts { get; private init; }

    public decimal Total { get; private init; }

    public static ErrorOr<ReturnAmounts> Create(YearlyEarningsTotal earnings)
    {
        ArgumentNullException.ThrowIfNull(earnings);

        if (!IsWholeCents(earnings.TournamentPrizeMoney)
            || !IsWholeCents(earnings.SeriesPayouts)
            || earnings.Total <= 0
            || earnings.Total > Max)
        {
            return TaxReturnErrors.AmountsInvalid;
        }

        return new ReturnAmounts
        {
            TournamentPrizeMoney = earnings.TournamentPrizeMoney,
            SeriesPayouts = earnings.SeriesPayouts,
            Total = earnings.Total,
        };
    }

    public override string ToString() => "[REDACTED]";

    private static bool IsWholeCents(decimal amount)
        => amount >= 0 && decimal.Round(amount, 2) == amount;
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturnDraftInput.cs

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Everything a draft was built from. A difference makes the draft out of date.</summary>
internal sealed record TaxReturnDraftInput(
    RecipientName Name,
    RecipientAddress Address,
    string? Email,
    ReturnAmounts Amounts,
    string SsnHash)
{
    public override string ToString() => "[REDACTED]";
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFilingCalendar.cs

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The filing dates for a tax year, in Eastern time.</summary>
internal static class TaxFilingCalendar
{
    /// <summary>The first day a return can be prepared when returns are real.</summary>
    public static DateOnly PrepareOpensOn(int taxYear) => new(taxYear + 1, 1, 1);

    /// <summary>The day mail is ordered for every bowler who has not consented.</summary>
    public static DateOnly AutomaticMailOn(int taxYear) => new(taxYear + 1, 1, 25);

    /// <summary>The last day to send for mailed copies, at 10:00 AM Eastern.</summary>
    public static DateOnly SendBy(int taxYear) => new(taxYear + 1, 1, 31);

    public static DateOnly IrsDeadline(int taxYear) => new(taxYear + 1, 3, 31);

    public static bool IsAutomaticMailDue(int taxYear, DateTimeOffset now)
        => EasternDate(now) >= AutomaticMailOn(taxYear);

    public static bool CanPrepare(int taxYear, DateTimeOffset now, bool filesRealReturns)
        => !filesRealReturns || EasternDate(now) >= PrepareOpensOn(taxYear);

    private static DateOnly EasternDate(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).DateTime);
}
```

#### Aggregates

##### src/Neba.Api/Features/TaxReporting/Domain/FilingActor.cs

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The person behind a filing and when their two-factor code was accepted.</summary>
internal sealed record FilingActor(string Id, string Name, DateTimeOffset? TwoFactorAcceptedAtUtc)
{
    public override string ToString() => Id;
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxFiling.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One staff action on returns: who, when, with what proof, and how it ended.</summary>
internal sealed class TaxFiling
    : AggregateRoot
{
    /// <summary>A filing still queued or running after this long is failed.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(30);

    private TaxFiling()
    {
    }

    public TaxFilingId Id { get; private init; }

    public TaxForm Form { get; private init; } = null!;

    public int TaxYear { get; private init; }

    public TaxFilingKind Kind { get; private init; } = null!;

    public TaxFilingState State { get; private set; } = TaxFilingState.Queued;

    public string RequestedBy { get; private init; } = null!;

    [PrivateData]
    public string RequestedByName { get; private init; } = null!;

    public DateTimeOffset TwoFactorAcceptedAtUtc { get; private init; }

    public DateTimeOffset RequestedAtUtc { get; private init; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public int ReturnCount { get; private init; }

    [PrivateData]
    public decimal TotalAmount { get; private init; }

    public TaxFilingFailure? FailureCode { get; private set; }

    public DateTimeOffset? AlertedAtUtc { get; private set; }

    /// <summary>The row version. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    public static ErrorOr<TaxFiling> Create(
        TaxFilingKind kind, TaxForm form, int taxYear, FilingActor actor, int returnCount, decimal totalAmount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(actor.Id)
            || string.IsNullOrWhiteSpace(actor.Name)
            || actor.TwoFactorAcceptedAtUtc is not { } acceptedAt)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        if (returnCount <= 0)
        {
            return TaxFilingErrors.NoReturns;
        }

        return new TaxFiling
        {
            Id = TaxFilingId.New(),
            Kind = kind,
            Form = form,
            TaxYear = taxYear,
            RequestedBy = actor.Id,
            RequestedByName = actor.Name,
            TwoFactorAcceptedAtUtc = acceptedAt,
            RequestedAtUtc = now,
            ReturnCount = returnCount,
            TotalAmount = totalAmount,
        };
    }

    /// <summary>Only a queued filing starts, so a job that runs again sends nothing. Save before any vendor call.</summary>
    public ErrorOr<Success> Start(DateTimeOffset now)
    {
        if (State != TaxFilingState.Queued)
        {
            return TaxFilingErrors.NotQueued;
        }

        // Checked again for a row written some other way.
        if (string.IsNullOrWhiteSpace(RequestedBy) || TwoFactorAcceptedAtUtc == default)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        State = TaxFilingState.Running;
        StartedAtUtc = now;

        return Result.Success;
    }

    public ErrorOr<Success> Complete(DateTimeOffset now)
        => Finish(TaxFilingState.Completed, null, now);

    public ErrorOr<Success> Fail(TaxFilingFailure failure, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return Finish(TaxFilingState.Failed, failure, now);
    }

    public bool IsStuck(DateTimeOffset now)
        => !State.IsFinished && now - (StartedAtUtc ?? RequestedAtUtc) > StuckAfter;

    public void MarkAlerted(DateTimeOffset now) => AlertedAtUtc = now;

    private ErrorOr<Success> Finish(TaxFilingState state, TaxFilingFailure? failure, DateTimeOffset now)
    {
        if (State.IsFinished)
        {
            return TaxFilingErrors.AlreadyFinished;
        }

        State = state;
        FailureCode = failure;
        CompletedAtUtc = now;

        return Result.Success;
    }
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/TaxReturn.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One bowler's return for a form and tax year, with what was sent kept as sent.</summary>
internal sealed class TaxReturn
    : AggregateRoot
{
    public const int MaxAddressReasonLength = 500;

    public const int MaxErrorCodeLength = 40;

    public const int MaxErrorFieldLength = 100;

    public const int MaxVendorIdLength = 50;

    /// <summary>How long a lost create is left alone before its draft is given up.</summary>
    public static readonly TimeSpan RecoveryGrace = TimeSpan.FromMinutes(15);

    /// <summary>How long a sent return may still show as a draft at the vendor.</summary>
    public static readonly TimeSpan UnsentWait = TimeSpan.FromHours(24);

    /// <summary>How long an unclear mail order waits before staff may order again.</summary>
    public static readonly TimeSpan MailResultWait = TimeSpan.FromHours(24);

    private TaxReturn()
    {
    }

    public TaxReturnId Id { get; private init; }

    public TaxForm Form { get; private init; } = null!;

    public int TaxYear { get; private init; }

    public BowlerId BowlerId { get; private init; }

    public TaxReturnStatus Status { get; private set; } = TaxReturnStatus.Preparing;

    public DateTimeOffset StatusChangedAtUtc { get; private set; }

    public DateTimeOffset? StatusCheckedAtUtc { get; private set; }

    [PrivateData]
    public RecipientName RecipientName { get; private init; } = null!;

    [PrivateData]
    public RecipientAddress RecipientAddress { get; private init; } = null!;

    [PrivateData]
    public string? RecipientEmail { get; private init; }

    [PrivateData]
    public ReturnAmounts Amounts { get; private init; } = null!;

    [PrivateData]
    public string SsnHash { get; private init; } = null!;

    [PrivateData]
    public string? AddressOverrideReason { get; private init; }

    public TaxFilingId PreparedFilingId { get; private init; }

    public TaxFilingId? FiledFilingId { get; private set; }

    public TaxFilingId? DiscardedFilingId { get; private set; }

    /// <summary>Set when the draft was sent from TaxBandits' own portal.</summary>
    public DateTimeOffset? SentOutsideAtUtc { get; private set; }

    public string? SubmissionId { get; private set; }

    public string? RecordId { get; private set; }

    public string? ErrorCode { get; private set; }

    public string? ErrorField { get; private set; }

    public DeliveryMethod DeliveryMethod { get; private init; } = null!;

    public OnlineAccessStatus? OnlineAccessStatus { get; private set; }

    public ConsentStatus? ConsentStatus { get; private set; }

    public DateTimeOffset? ConsentCheckedAtUtc { get; private set; }

    public TaxFilingId? MailFilingId { get; private set; }

    public DateTimeOffset? MailRequestedAtUtc { get; private set; }

    public DateTimeOffset? MailOrderedAtUtc { get; private set; }

    public MailingStatus? MailingStatus { get; private set; }

    public DateTimeOffset? EarningsChangedAtUtc { get; private set; }

    public DateTimeOffset? EarningsChangedAlertedAtUtc { get; private set; }

    [PrivateData]
    public decimal? CorrectedTotal { get; private set; }

    public string? CorrectedBy { get; private set; }

    public DateTimeOffset? CorrectedAtUtc { get; private set; }

    public DateTimeOffset? RejectedAlertedAtUtc { get; private set; }

    public DateTimeOffset? StuckAlertedAtUtc { get; private set; }

    public DateTimeOffset? UnknownStatusAlertedAtUtc { get; private set; }

    public DateTimeOffset? MailFailedAlertedAtUtc { get; private set; }

    public DateTimeOffset? FoundSentAlertedAtUtc { get; private set; }

    /// <summary>When the vendor's answer moved the return back, so staff must be told.</summary>
    public DateTimeOffset? ResetAtUtc { get; private set; }

    public DateTimeOffset? ResetAlertedAtUtc { get; private set; }

    /// <summary>The row version. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    public bool CanDiscard => Status == TaxReturnStatus.Prepared || Status == TaxReturnStatus.Error;

    public bool NeedsCorrection => Status.IsSent && EarningsChangedAtUtc is not null;

    /// <summary>Sent by email only, not consented, and no mail ordered.</summary>
    public bool NeedsMail
        => Status.IsSent
            && DeliveryMethod == DeliveryMethod.OnlineAccess
            && ConsentStatus != ConsentStatus.Consented
            && MailOrderedAtUtc is null;

    public static ErrorOr<TaxReturn> Create(
        TaxFiling filing,
        BowlerId bowlerId,
        TaxReturnDraftInput input,
        DeliveryMethod delivery,
        bool addressIsVerified,
        string? addressOverrideReason,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(filing);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(delivery);

        if (filing.Kind != TaxFilingKind.Prepare)
        {
            return TaxReturnErrors.FilingMismatch;
        }

        var reason = string.IsNullOrWhiteSpace(addressOverrideReason) ? null : addressOverrideReason.Trim();

        if (reason is null && !addressIsVerified)
        {
            return TaxReturnErrors.AddressReasonRequired;
        }

        if (reason is not null && addressIsVerified)
        {
            return TaxReturnErrors.AddressReasonNotWanted;
        }

        if (reason is { Length: > MaxAddressReasonLength })
        {
            return TaxReturnErrors.AddressReasonTooLong;
        }

        if (delivery.IncludesEmail && string.IsNullOrWhiteSpace(input.Email))
        {
            return TaxReturnErrors.EmailRequired;
        }

        return new TaxReturn
        {
            Id = TaxReturnId.New(),
            Form = filing.Form,
            TaxYear = filing.TaxYear,
            BowlerId = bowlerId,
            StatusChangedAtUtc = now,
            RecipientName = input.Name,
            RecipientAddress = input.Address,
            RecipientEmail = input.Email,
            Amounts = input.Amounts,
            SsnHash = input.SsnHash,
            AddressOverrideReason = reason,
            PreparedFilingId = filing.Id,
            DeliveryMethod = delivery,
        };
    }

    public TaxReturnDraftInput ReadDraftInput()
        => new(RecipientName, RecipientAddress, RecipientEmail, Amounts, SsnHash);

    public ErrorOr<Success> RecordCreated(string submissionId, string recordId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(submissionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordId);

        var moved = Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Prepared, now);

        if (!moved.IsError)
        {
            SubmissionId = submissionId;
            RecordId = recordId;
        }

        return moved;
    }

    public ErrorOr<Success> RefuseCreate(string? code, string? field, DateTimeOffset now)
        => Refuse(TaxReturnStatus.Preparing, code, field, now);

    /// <summary>For a create that was certainly not sent.</summary>
    public ErrorOr<Success> AbandonUnsent(DateTimeOffset now)
        => Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Discarded, now);

    public bool CanAbandonLost(DateTimeOffset now)
        => Status == TaxReturnStatus.Preparing && now - StatusChangedAtUtc >= RecoveryGrace;

    /// <summary>For an unclear create the vendor still does not list after the grace period.</summary>
    public ErrorOr<Success> AbandonLost(DateTimeOffset now)
        => CanAbandonLost(now)
            ? Transition(TaxReturnStatus.Preparing, TaxReturnStatus.Discarded, now)
            : TaxReturnErrors.InvalidTransition(Status);

    /// <summary>For an unclear create whose unknown vendor drafts were all deleted. Call only after that.</summary>
    public ErrorOr<Success> DiscardAfterOrphanDelete(DateTimeOffset now)
    {
        if (!CanAbandonLost(now))
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        MoveTo(TaxReturnStatus.Discarded, now);
        MarkReset(now);

        return Result.Success;
    }

    /// <summary>For a send with an unclear result whose record the vendor calls deleted.</summary>
    public ErrorOr<Success> DiscardDeletedAtVendor(DateTimeOffset now)
    {
        var moved = Transition(TaxReturnStatus.Filing, TaxReturnStatus.Discarded, now);

        if (!moved.IsError)
        {
            MarkReset(now);
        }

        return moved;
    }

    /// <summary>For a Filed row the vendor still holds as a draft after <see cref="UnsentWait"/>.</summary>
    public ErrorOr<Success> ReturnToPrepared(DateTimeOffset now)
    {
        if (Status != TaxReturnStatus.Filed || now - StatusChangedAtUtc < UnsentWait)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        // It was not sent, so nothing recorded about a sent copy holds.
        SentOutsideAtUtc = null;
        FoundSentAlertedAtUtc = null;
        MailFilingId = null;
        MailRequestedAtUtc = null;
        MailOrderedAtUtc = null;
        MailingStatus = null;
        EarningsChangedAtUtc = null;
        EarningsChangedAlertedAtUtc = null;
        CorrectedTotal = null;
        CorrectedBy = null;
        CorrectedAtUtc = null;
        MoveTo(TaxReturnStatus.Prepared, now);
        MarkReset(now);

        return Result.Success;
    }

    /// <summary>Fixes the set of drafts a File job sends.</summary>
    public ErrorOr<Success> StampForFiling(TaxFiling filing)
    {
        ArgumentNullException.ThrowIfNull(filing);

        if (!Accepts(filing, TaxFilingKind.File))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (Status != TaxReturnStatus.Prepared)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        FiledFilingId = filing.Id;

        return Result.Success;
    }

    public ErrorOr<Success> MarkFiling(TaxFilingId filingId, DateTimeOffset now)
        => FiledFilingId == filingId
            ? Transition(TaxReturnStatus.Prepared, TaxReturnStatus.Filing, now)
            : TaxReturnErrors.FilingMismatch;

    /// <summary>For a confirmed send, or a per-record "already transmitted".</summary>
    public ErrorOr<Success> MarkFiled(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filing, TaxReturnStatus.Filed, now);

    /// <summary>For a draft or errored row that the vendor says was sent.</summary>
    public ErrorOr<Success> MarkSentOutside(DateTimeOffset now)
    {
        if (!CanDiscard)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        if (RecordId is null)
        {
            return TaxReturnErrors.NoVendorRecord;
        }

        SentOutsideAtUtc = now;
        ErrorCode = null;
        ErrorField = null;
        MoveTo(TaxReturnStatus.Filed, now);

        return Result.Success;
    }

    /// <summary>For no credit, not sent, or a status check that says the record is still a draft.</summary>
    public ErrorOr<Success> RevertToPrepared(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filing, TaxReturnStatus.Prepared, now);

    public ErrorOr<Success> RefuseTransmit(string? code, string? field, DateTimeOffset now)
        => Refuse(TaxReturnStatus.Filing, code, field, now);

    public ErrorOr<Success> Accept(DateTimeOffset now)
        => Transition(TaxReturnStatus.Filed, TaxReturnStatus.Accepted, now);

    public ErrorOr<Success> Reject(string? code, string? field, DateTimeOffset now)
    {
        var moved = Transition(TaxReturnStatus.Filed, TaxReturnStatus.Rejected, now);

        if (!moved.IsError)
        {
            SetError(code, field);
        }

        return moved;
    }

    /// <summary>Call only after the vendor confirms the delete.</summary>
    public ErrorOr<Success> Discard(TaxFiling filing, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(filing);

        if (!Accepts(filing, TaxFilingKind.Discard) && !Accepts(filing, TaxFilingKind.Prepare))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (!CanDiscard)
        {
            return TaxReturnErrors.NotDraft;
        }

        DiscardedFilingId = filing.Id;
        MoveTo(TaxReturnStatus.Discarded, now);

        return Result.Success;
    }

    public void RecordStatusCheck(DateTimeOffset now) => StatusCheckedAtUtc = now;

    /// <summary>A null value says nothing new. Consent is never taken back.</summary>
    public void RecordOnlineAccess(OnlineAccessStatus? onlineAccess, ConsentStatus? consent, DateTimeOffset now)
    {
        if (!Status.IsSent)
        {
            return;
        }

        OnlineAccessStatus = onlineAccess ?? OnlineAccessStatus;

        if (consent is null)
        {
            return;
        }

        ConsentCheckedAtUtc = now;

        if (ConsentStatus != ConsentStatus.Consented)
        {
            ConsentStatus = consent;
        }
    }

    /// <summary>A started mailing settles an unclear order.</summary>
    public void RecordMailingStatus(MailingStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(status);

        MailingStatus = status;

        if (status == MailingStatus.Initiated)
        {
            MailOrderedAtUtc ??= now;
        }
    }

    /// <summary>Saves the intent to order mail. <paramref name="filing"/> is null for the automatic order.</summary>
    public ErrorOr<Success> RequestMail(TaxFiling? filing, DateTimeOffset now)
    {
        if (filing is not null && !Accepts(filing, TaxFilingKind.Mail))
        {
            return TaxReturnErrors.FilingMismatch;
        }

        if (!Status.IsSent)
        {
            return TaxReturnErrors.NotSent;
        }

        if (DeliveryMethod != DeliveryMethod.OnlineAccess)
        {
            return TaxReturnErrors.NotEmailDelivery;
        }

        if (ConsentStatus == ConsentStatus.Consented)
        {
            return TaxReturnErrors.Consented;
        }

        if (MailOrderedAtUtc is not null)
        {
            return TaxReturnErrors.MailAlreadyOrdered;
        }

        // The automatic order never repeats an unclear one. Staff may after the wait.
        if (MailRequestedAtUtc is { } requestedAt && (filing is null || now - requestedAt < MailResultWait))
        {
            return TaxReturnErrors.MailResultUnknown;
        }

        MailFilingId = filing?.Id;
        MailRequestedAtUtc = now;

        return Result.Success;
    }

    public void ConfirmMailOrdered(DateTimeOffset now)
    {
        if (MailRequestedAtUtc is not null)
        {
            MailOrderedAtUtc ??= now;
        }
    }

    /// <summary>For an order the vendor certainly did not take.</summary>
    public void ClearMailRequest()
    {
        if (MailOrderedAtUtc is null)
        {
            MailFilingId = null;
            MailRequestedAtUtc = null;
        }
    }

    /// <summary>True when this call newly flags the return.</summary>
    public bool CheckEarnings(decimal currentTotal, DateTimeOffset now)
    {
        if (!Status.IsSent)
        {
            return false;
        }

        if (currentTotal == (CorrectedTotal ?? Amounts.Total))
        {
            // Earnings went back to what is on file, so nothing needs correcting.
            EarningsChangedAtUtc = null;
            EarningsChangedAlertedAtUtc = null;

            return false;
        }

        if (EarningsChangedAtUtc is not null)
        {
            return false;
        }

        EarningsChangedAtUtc = now;

        return true;
    }

    public ErrorOr<Success> MarkCorrected(decimal currentTotal, string actorId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);

        if (!Status.IsSent)
        {
            return TaxReturnErrors.NotSent;
        }

        if (EarningsChangedAtUtc is null)
        {
            // A repeat of the button succeeds.
            return CorrectedAtUtc is null ? TaxReturnErrors.NotFlagged : Result.Success;
        }

        CorrectedTotal = currentTotal;
        CorrectedBy = actorId;
        CorrectedAtUtc = now;
        EarningsChangedAtUtc = null;
        EarningsChangedAlertedAtUtc = null;

        return Result.Success;
    }

    public void MarkEarningsAlerted(DateTimeOffset now) => EarningsChangedAlertedAtUtc = now;

    public bool IsAlerted(TaxReturnAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);

        if (alert == TaxReturnAlert.Rejected)
        {
            return RejectedAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.Stuck)
        {
            return StuckAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.UnknownStatus)
        {
            return UnknownStatusAlertedAtUtc is not null;
        }

        if (alert == TaxReturnAlert.Reset)
        {
            return ResetAlertedAtUtc is not null;
        }

        return alert == TaxReturnAlert.MailFailed
            ? MailFailedAlertedAtUtc is not null
            : FoundSentAlertedAtUtc is not null;
    }

    public void MarkAlerted(TaxReturnAlert alert, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(alert);

        if (alert == TaxReturnAlert.Rejected)
        {
            RejectedAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.Stuck)
        {
            StuckAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.UnknownStatus)
        {
            UnknownStatusAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.MailFailed)
        {
            MailFailedAlertedAtUtc = now;
        }
        else if (alert == TaxReturnAlert.Reset)
        {
            ResetAlertedAtUtc = now;
        }
        else
        {
            FoundSentAlertedAtUtc = now;
        }
    }

    private void MarkReset(DateTimeOffset now)
    {
        ResetAtUtc = now;
        ResetAlertedAtUtc = null;
    }

    private static string? Cut(string? value, int max)
        => value is not null && value.Length > max ? value[..max] : value;

    private bool Accepts(TaxFiling filing, TaxFilingKind kind)
        => filing.Kind == kind && filing.Form == Form && filing.TaxYear == TaxYear;

    private ErrorOr<Success> Transition(TaxReturnStatus from, TaxReturnStatus to, DateTimeOffset now)
    {
        if (Status != from)
        {
            return TaxReturnErrors.InvalidTransition(Status);
        }

        MoveTo(to, now);

        return Result.Success;
    }

    private ErrorOr<Success> Refuse(TaxReturnStatus from, string? code, string? field, DateTimeOffset now)
    {
        var moved = Transition(from, TaxReturnStatus.Error, now);

        if (!moved.IsError)
        {
            SetError(code, field);
        }

        return moved;
    }

    private void SetError(string? code, string? field)
    {
        ErrorCode = Cut(code, MaxErrorCodeLength);
        ErrorField = Cut(field, MaxErrorFieldLength);
    }

    private void MoveTo(TaxReturnStatus status, DateTimeOffset now)
    {
        Status = status;
        StatusChangedAtUtc = now;

        // These belong to the old status, so a new one can alert again.
        StuckAlertedAtUtc = null;
        UnknownStatusAlertedAtUtc = null;
    }
}
```

#### Candidate rules

##### src/Neba.Api/Features/TaxReporting/Domain/FilingCandidate.cs

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The current facts about one bowler, read for review, Prepare and File.</summary>
internal sealed record FilingCandidate
{
    public required BowlerId BowlerId { get; init; }

    public required bool IsAtOrOverThreshold { get; init; }

    public required bool IsLeftOut { get; init; }

    public required bool HasSsnOnFile { get; init; }

    public required TinStatus TinStatus { get; init; }

    /// <summary>True when the stored pair hash no longer matches the name and SSN.</summary>
    public required bool TinPairChanged { get; init; }

    public required RecipientNameFormat Name { get; init; }

    public required Address? Address { get; init; }

    public required bool AddressCannotBeVerified { get; init; }

    public required string? Email { get; init; }

    public required YearlyEarningsTotal Earnings { get; init; }

    public required string? SsnHash { get; init; }

    /// <summary>True when another bowler with the same SSN hash has a live return or is also a candidate.</summary>
    public required bool SharesSsn { get; init; }

    public override string ToString() => BowlerId.ToString();
}
```

##### src/Neba.Api/Features/TaxReporting/Domain/FilingCandidateRules.cs

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Who can be prepared, and when a draft is out of date. Review, Prepare and File all use these.</summary>
internal static class FilingCandidateRules
{
    public static IReadOnlyList<FilingBlockReason> BlockReasons(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        List<FilingBlockReason> reasons = [];

        if (!candidate.HasSsnOnFile || candidate.SsnHash is null)
        {
            reasons.Add(FilingBlockReason.NoSsn);
        }
        else if (candidate.TinPairChanged
            || (candidate.TinStatus != TinStatus.Verified && candidate.TinStatus != TinStatus.ManuallyVerified))
        {
            reasons.Add(FilingBlockReason.TinNotVerified);
        }

        var address = RecipientAddress.Create(candidate.Address);

        if (address.IsError)
        {
            reasons.Add(address.FirstError == TaxReturnErrors.AddressTooLong
                ? FilingBlockReason.AddressTooLong
                : FilingBlockReason.NoAddress);
        }

        if (candidate.Name.Problem is { } problem)
        {
            reasons.Add(problem);
        }

        if (candidate.SharesSsn)
        {
            reasons.Add(FilingBlockReason.SharedSsn);
        }

        return reasons;
    }

    /// <summary>What a draft would be built from now. Null when the bowler is not to be filed.</summary>
    public static TaxReturnDraftInput? DraftInput(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        if (candidate.IsLeftOut || !candidate.IsAtOrOverThreshold || BlockReasons(candidate).Count > 0)
        {
            return null;
        }

        var address = RecipientAddress.Create(candidate.Address);
        var amounts = ReturnAmounts.Create(candidate.Earnings);

        return address.IsError || amounts.IsError || candidate.Name.Name is not { } name || candidate.SsnHash is not { } ssnHash
            ? null
            : new TaxReturnDraftInput(name, address.Value, candidate.Email, amounts.Value, ssnHash);
    }

    /// <summary>True when the bowler's latest return does not stop a new one. An Error row is discarded first.</summary>
    public static bool IsOpenToPrepare(TaxReturn? latest)
        => latest is null || !latest.Status.IsLive || latest.Status == TaxReturnStatus.Error;

    public static bool NeedsAddressReason(FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        return candidate.Address is { Coordinates: null };
    }

    /// <summary>Whether Prepare asks staff to verify the address before mailing to it.</summary>
    public static bool AsksToVerifyFirst(FilingCandidate candidate, DeliveryMethod delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);

        return NeedsAddressReason(candidate) && !candidate.AddressCannotBeVerified && delivery.IncludesMail;
    }

    /// <summary>A draft that File must refuse.</summary>
    public static bool IsDraftStale(TaxReturn draft, FilingCandidate candidate)
        => StaleReasons(draft, candidate).Count > 0;

    /// <summary>What changed since the draft was made. Empty when the draft is current.</summary>
    public static IReadOnlyList<StaleDraftReason> StaleReasons(TaxReturn draft, FilingCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var now = DraftInput(candidate);

        if (now is null)
        {
            return [StaleDraftReason.NoLongerEligible];
        }

        var then = draft.ReadDraftInput();
        List<StaleDraftReason> reasons = [];

        if (now.Amounts != then.Amounts)
        {
            reasons.Add(StaleDraftReason.Amount);
        }

        if (now.Name != then.Name)
        {
            reasons.Add(StaleDraftReason.BowlerName);
        }

        if (now.Email != then.Email)
        {
            reasons.Add(StaleDraftReason.Email);
        }

        if (now.Address != then.Address)
        {
            reasons.Add(StaleDraftReason.Address);
        }

        if (now.SsnHash != then.SsnHash)
        {
            reasons.Add(StaleDraftReason.Ssn);
        }

        return reasons;
    }
}
```

#### Filer contract

##### src/Neba.Api/Features/TaxReporting/IInformationReturnFiler.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Files information returns through a vendor. Vendor shapes and text stay behind it. No method resends.
/// </summary>
internal interface IInformationReturnFiler
{
    /// <summary>False when the payer settings are missing.</summary>
    bool IsPayerConfigured { get; }

    /// <summary>True when a sent return reaches the IRS.</summary>
    bool FilesRealReturns { get; }

    RecipientNameFormat FormatRecipient(Name name);

    /// <summary>Creates one vendor submission of drafts.</summary>
    Task<FilerReply<CreatedReturn>> CreateAsync(CreateReturnsRequest request, CancellationToken ct);

    Task<FilerReply<FilerDone>> TransmitAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    /// <summary>
    /// The vendor deletes sent returns too, so check status first. A record it calls gone is Done only when the list
    /// for the form and year no longer shows it; otherwise Unknown.
    /// </summary>
    Task<FilerReply<FilerDone>> DeleteAsync(
        TaxForm form, int taxYear, string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    Task<FilerReply<VendorReturnStatus>> GetStatusAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    /// <summary>Every return the vendor holds for the form and year. Completed only when all pages were read.</summary>
    Task<FilerList> ListAsync(TaxForm form, int taxYear, CancellationToken ct);

    Task<FilerReply<VendorConsent>> GetConsentAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct);

    Task<FilerReply<FilerDone>> OrderMailAsync(IReadOnlyList<VendorReturn> returns, CancellationToken ct);
}
```

##### src/Neba.Api/Features/TaxReporting/CreateReturnsRequest.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record CreateReturnsRequest(TaxForm Form, int TaxYear, IReadOnlyList<NewReturn> Returns)
{
    public const int MaxReturns = 250;
}
```

##### src/Neba.Api/Features/TaxReporting/NewReturn.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One draft to create. Holds the SSN's ciphertext, never digits. The filer refuses it when the SSN's hash differs
/// from the draft's.
/// </summary>
internal sealed record NewReturn
{
    public required TaxReturnId Id { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required TaxReturnDraftInput Draft { get; init; }

    public required DeliveryMethod Delivery { get; init; }

    public required TinSsn Ssn { get; init; }

    public override string ToString() => Id.ToString();
}
```

##### src/Neba.Api/Features/TaxReporting/VendorReturn.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Our return and the vendor's record of it.</summary>
internal sealed record VendorReturn(TaxReturnId Id, string RecordId);
```

##### src/Neba.Api/Features/TaxReporting/FilerCallOutcome.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>How a whole vendor request ended.</summary>
internal enum FilerCallOutcome
{
    /// <summary>The vendor answered. Read each return's result.</summary>
    Completed,

    /// <summary>Nothing left the API.</summary>
    NotSent,

    NoCredit,

    RateLimited,

    /// <summary>The vendor refused the whole request.</summary>
    Refused,

    /// <summary>No readable answer. The request may have taken effect.</summary>
    Unknown,
}
```

##### src/Neba.Api/Features/TaxReporting/FilerReturnOutcome.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>How a request ended for one return.</summary>
internal enum FilerReturnOutcome
{
    Done,
    Refused,
    AlreadyTransmitted,

    /// <summary>Try again later.</summary>
    NotYetAllowed,

    /// <summary>The reply did not name this return.</summary>
    Unknown,
}
```

##### src/Neba.Api/Features/TaxReporting/FilerError.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>The vendor's error code and field name. Never its message.</summary>
internal sealed record FilerError(string? Code, string? Field);
```

##### src/Neba.Api/Features/TaxReporting/FilerReturnResult.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record FilerReturnResult<TValue>(
    TaxReturnId Id, FilerReturnOutcome Outcome, TValue? Value = null, FilerError? Error = null)
    where TValue : class;
```

##### src/Neba.Api/Features/TaxReporting/FilerReply.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A reply to a request about several returns. <see cref="Error"/> is set for a whole-request refusal.</summary>
internal sealed record FilerReply<TValue>(
    FilerCallOutcome Outcome, IReadOnlyList<FilerReturnResult<TValue>> Returns, FilerError? Error = null)
    where TValue : class
{
    public FilerReturnResult<TValue> For(TaxReturnId id)
        => Returns.FirstOrDefault(result => result.Id == id)
            ?? new FilerReturnResult<TValue>(id, FilerReturnOutcome.Unknown);
}
```

##### src/Neba.Api/Features/TaxReporting/FilerDone.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>A result with nothing to report beyond its outcome.</summary>
internal sealed record FilerDone;
```

##### src/Neba.Api/Features/TaxReporting/CreatedReturn.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

internal sealed record CreatedReturn(string SubmissionId, string RecordId);
```

##### src/Neba.Api/Features/TaxReporting/VendorFilingStatus.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>The vendor's federal status, in our words.</summary>
internal enum VendorFilingStatus
{
    /// <summary>A status the website does not know. Change nothing.</summary>
    Unrecognized,
    Draft,
    Transmitted,
    Accepted,
    Rejected,

    /// <summary>The vendor no longer holds the record.</summary>
    Deleted,
}
```

##### src/Neba.Api/Features/TaxReporting/VendorReturnStatus.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record VendorReturnStatus(
    VendorFilingStatus Filing,
    OnlineAccessStatus? OnlineAccess = null,
    MailingStatus? Mailing = null,
    FilerError? Rejection = null);
```

##### src/Neba.Api/Features/TaxReporting/VendorConsent.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record VendorConsent(ConsentStatus? Consent, OnlineAccessStatus? OnlineAccess);
```

##### src/Neba.Api/Features/TaxReporting/FoundReturn.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// A return the vendor holds. <see cref="PayeeReference"/> belongs to the recipient and later creates overwrite it, so
/// it never proves a record is ours.
/// </summary>
internal sealed record FoundReturn(
    string SubmissionId, string RecordId, string? PayeeReference, VendorFilingStatus Filing);
```

##### src/Neba.Api/Features/TaxReporting/FilerList.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>Anything but Completed says nothing about what the vendor holds.</summary>
internal sealed record FilerList(FilerCallOutcome Outcome, IReadOnlyList<FoundReturn> Returns);
```

#### Domain notes

Not verified:

- Nothing was compiled or run. Analyzer warnings are errors in this repo, so expect some fixes on the first build.
- EF mapping of the three complex records with private constructors and private init setters, and of `TaxReturn.Amounts.Total` as a stored column.
- No vendor shape for `Accepted`, `Rejected`, `CONSENTED`, a 402 or a 429 has been seen. `VendorReturnStatus.Rejection` is a guess.
- Whether TaxBandits takes suffixes other than `Jr.`, the ZIP format as we store it (digits only, 5 or 9), and unit length or characters. I set no unit limit; the column needs a size.

Where the plan does not work as written, or this draft adds to it:

- **Shared SSN.** The unique index on SSN hash would fail a whole Prepare when two bowler records hold one SSN, on every retry. I added the block reason `SharedSsn`. The plan's list does not have it.
- **Vendor status name `Created`.** The contract calls it `VendorFilingStatus.Draft`; the adapter maps `CREATED` to it.
- **Review fixes.** New transitions: Preparing to Discarded after orphan drafts are deleted, Filing to Discarded, Filed to Prepared (after 24 hours). Each sets `reset_at_utc` so the alert survives a failed post (`reset_alerted_at_utc`). No vendor record is ever adopted.
- **Staff re-order of mail after 24 hours.** If the second order answers "not yet allowed", clearing the marker lets the automatic job order, although the first order may have gone through. A postal status check first closes most of this.
- **Earnings returning to the filed total** clears the flag. The plan does not say; this is my choice.
- **Discard of an Error row from a transmit refusal** is allowed, since that record was never sent. The handler must still check status first.
- **A Prepared row keeps `filed_filing_id` after a 402 or NotSent**, so the failed filing can still list its returns. The next File overwrites it, and the older filing then lists none.
- **`MarkSentOutside` needs a vendor record.** An Error row from a refused create has none and can only be discarded.
- **Discard and Mail filings** are still created `Queued`; the handler calls `Start`, then `Complete` or `Fail`, inside the request. The stuck check covers a crashed request.
- **A filing needs a count above zero**, so "discard all" with no drafts returns 204 without writing a filing.
- **Columns beyond the plan's table:** `sent_outside_at_utc` and five alert stamps (rejected, stuck, unknown status, mail failed, found sent).

### Database code

Not compiled. `API/` is `src/Neba.Api/`.

#### Configurations

##### src/Neba.Api/Database/Configurations/TaxFilingConfiguration.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxFilingConfiguration : IEntityTypeConfiguration<TaxFiling>
{
    internal const string TableName = "tax_filings";

    public void Configure(EntityTypeBuilder<TaxFiling> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema);

        builder.ConfigureShadowId();

        builder.Property(filing => filing.Id).IsUlid();
        builder.HasAlternateKey(filing => filing.Id);

        builder.Property(filing => filing.Form).IsRequired();
        builder.Property(filing => filing.TaxYear).IsRequired();
        builder.Property(filing => filing.Kind).IsRequired();
        builder.Property(filing => filing.State).IsRequired();
        builder.Property(filing => filing.RequestedBy).HasMaxLength(64).IsRequired();
        builder.Property(filing => filing.RequestedByName).HasMaxLength(256).IsRequired();
        builder.Property(filing => filing.TwoFactorAcceptedAtUtc).IsRequired();
        builder.Property(filing => filing.RequestedAtUtc).IsRequired();
        builder.Property(filing => filing.StartedAtUtc);
        builder.Property(filing => filing.CompletedAtUtc);
        builder.Property(filing => filing.ReturnCount).IsRequired();
        // A filing totals many returns, so it is wider than one return's numeric(9,2).
        builder.Property(filing => filing.TotalAmount).HasPrecision(11, 2).IsRequired();
        builder.Property(filing => filing.FailureCode);
        builder.Property(filing => filing.AlertedAtUtc);

        // As Bowler.Version.
        builder.Property(filing => filing.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
}
```

##### src/Neba.Api/Database/Configurations/TaxReturnConfiguration.cs

```csharp
using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxReturnConfiguration : IEntityTypeConfiguration<TaxReturn>
{
    internal const string TableName = "tax_returns";

    // A live return holds its bowler's (and SSN's) place for the form and year. Copies TaxReturnStatus.IsLive.
    private static readonly string LiveFilter =
        $"status NOT IN ({TaxReturnStatus.Rejected.Value}, {TaxReturnStatus.Discarded.Value})";

    public void Configure(EntityTypeBuilder<TaxReturn> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_tax_returns_amounts",
                "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts");

            table.HasCheckConstraint(
                "ck_tax_returns_vendor_ids",
                $"status NOT IN ({TaxReturnStatus.Prepared.Value}, {TaxReturnStatus.Filing.Value}, " +
                $"{TaxReturnStatus.Filed.Value}, {TaxReturnStatus.Accepted.Value}, {TaxReturnStatus.Rejected.Value}) " +
                "OR (submission_id IS NOT NULL AND record_id IS NOT NULL)");

            table.HasCheckConstraint(
                "ck_tax_returns_filed_by",
                $"status NOT IN ({TaxReturnStatus.Filing.Value}, {TaxReturnStatus.Filed.Value}, " +
                $"{TaxReturnStatus.Accepted.Value}, {TaxReturnStatus.Rejected.Value}) " +
                "OR filed_filing_id IS NOT NULL OR sent_outside_at_utc IS NOT NULL");
        });

        builder.ConfigureShadowId();

        builder.Property(taxReturn => taxReturn.Id).IsUlid();
        builder.HasAlternateKey(taxReturn => taxReturn.Id);

        builder.Property(taxReturn => taxReturn.Form).IsRequired();
        builder.Property(taxReturn => taxReturn.TaxYear).IsRequired();
        builder.Property(taxReturn => taxReturn.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);

        builder.Property(taxReturn => taxReturn.Status).IsRequired();
        builder.Property(taxReturn => taxReturn.StatusChangedAtUtc).IsRequired();
        builder.Property(taxReturn => taxReturn.StatusCheckedAtUtc);

        ConfigureSentValues(builder);

        builder.Property(taxReturn => taxReturn.SsnHash)
            .HasMaxLength(EncryptedValueConfiguration.HashLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(taxReturn => taxReturn.AddressOverrideReason).HasMaxLength(TaxReturn.MaxAddressReasonLength);

        builder.Property(taxReturn => taxReturn.PreparedFilingId)
            .HasColumnName("prepared_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.FiledFilingId)
            .HasColumnName("filed_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.DiscardedFilingId)
            .HasColumnName("discarded_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.SentOutsideAtUtc);

        builder.Property(taxReturn => taxReturn.SubmissionId).HasMaxLength(TaxReturn.MaxVendorIdLength);
        builder.Property(taxReturn => taxReturn.RecordId).HasMaxLength(TaxReturn.MaxVendorIdLength);
        builder.Property(taxReturn => taxReturn.ErrorCode).HasMaxLength(TaxReturn.MaxErrorCodeLength);
        builder.Property(taxReturn => taxReturn.ErrorField).HasMaxLength(TaxReturn.MaxErrorFieldLength);

        builder.Property(taxReturn => taxReturn.DeliveryMethod).IsRequired();
        builder.Property(taxReturn => taxReturn.OnlineAccessStatus);
        builder.Property(taxReturn => taxReturn.ConsentStatus);
        builder.Property(taxReturn => taxReturn.ConsentCheckedAtUtc);

        builder.Property(taxReturn => taxReturn.MailFilingId)
            .HasColumnName("mail_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.MailRequestedAtUtc);
        builder.Property(taxReturn => taxReturn.MailOrderedAtUtc);
        builder.Property(taxReturn => taxReturn.MailingStatus);

        builder.Property(taxReturn => taxReturn.EarningsChangedAtUtc);
        builder.Property(taxReturn => taxReturn.EarningsChangedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.CorrectedTotal).HasPrecision(9, 2);
        builder.Property(taxReturn => taxReturn.CorrectedBy).HasMaxLength(64);
        builder.Property(taxReturn => taxReturn.CorrectedAtUtc);

        builder.Property(taxReturn => taxReturn.RejectedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.StuckAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.UnknownStatusAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.MailFailedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.FoundSentAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.ResetAtUtc);
        builder.Property(taxReturn => taxReturn.ResetAlertedAtUtc);

        // As Bowler.Version.
        builder.Property(taxReturn => taxReturn.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.BowlerId })
            .IsUnique()
            .HasFilter(LiveFilter);
        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.SsnHash })
            .IsUnique()
            .HasFilter(LiveFilter);
        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.Status });
        builder.HasIndex(taxReturn => taxReturn.RecordId)
            .IsUnique()
            .HasFilter("record_id IS NOT NULL");
        builder.HasIndex(taxReturn => taxReturn.SubmissionId);

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(taxReturn => taxReturn.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        HasFiling(builder, taxReturn => taxReturn.PreparedFilingId);
        HasFiling(builder, taxReturn => taxReturn.FiledFilingId);
        HasFiling(builder, taxReturn => taxReturn.DiscardedFilingId);
        HasFiling(builder, taxReturn => taxReturn.MailFilingId);
    }

    // What was sent, as text. Complex properties, not navigations, and not HasAddress (which requires coordinates).
    private static void ConfigureSentValues(EntityTypeBuilder<TaxReturn> builder)
    {
        builder.ComplexProperty(taxReturn => taxReturn.RecipientName, name =>
        {
            name.Property(n => n.FirstName)
                .HasColumnName("recipient_first_name").HasMaxLength(RecipientName.MaxPartLength).IsRequired();
            name.Property(n => n.LastName)
                .HasColumnName("recipient_last_name").HasMaxLength(RecipientName.MaxPartLength).IsRequired();
            name.Property(n => n.Suffix)
                .HasColumnName("recipient_suffix").HasMaxLength(7);
        });

        builder.ComplexProperty(taxReturn => taxReturn.RecipientAddress, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("recipient_street").HasMaxLength(RecipientAddress.MaxStreetLength).IsRequired();
            address.Property(a => a.Unit)
                .HasColumnName("recipient_unit").HasMaxLength(RecipientAddress.MaxUnitLength);
            address.Property(a => a.City)
                .HasColumnName("recipient_city").HasMaxLength(RecipientAddress.MaxCityLength).IsRequired();
            address.Property(a => a.Region)
                .HasColumnName("recipient_region").HasMaxLength(RecipientAddress.RegionLength).IsFixedLength().IsRequired();
            address.Property(a => a.PostalCode)
                .HasColumnName("recipient_postal_code").HasMaxLength(RecipientAddress.MaxPostalCodeLength).IsRequired();
        });

        // As EmailAddressConfiguration's length.
        builder.Property(taxReturn => taxReturn.RecipientEmail).HasMaxLength(255);

        builder.ComplexProperty(taxReturn => taxReturn.Amounts, amounts =>
        {
            amounts.Property(a => a.TournamentPrizeMoney)
                .HasColumnName("tournament_prize_money").HasPrecision(9, 2).IsRequired();
            amounts.Property(a => a.SeriesPayouts)
                .HasColumnName("series_payouts").HasPrecision(9, 2).IsRequired();
            amounts.Property(a => a.Total)
                .HasColumnName("total_amount").HasPrecision(9, 2).IsRequired();
        });
    }

    private static void HasFiling(EntityTypeBuilder<TaxReturn> builder, Expression<Func<TaxReturn, object?>> foreignKey)
        => builder.HasOne<TaxFiling>()
            .WithMany()
            .HasForeignKey(foreignKey)
            .HasPrincipalKey(filing => filing.Id)
            .OnDelete(DeleteBehavior.Restrict);
}
```

#### Context, converters, audit

##### src/Neba.Api/Database/AppDbContext.cs (edits)

No new converter class: `UlidTypedIdConverter<TId>` covers both ids, and `ConfigureSmartEnum()` covers the SmartEnums.

```csharp
// DbSets, after BowlerTaxProfiles
internal DbSet<TaxReturn> TaxReturns
    => Set<TaxReturn>();

internal DbSet<TaxFiling> TaxFilings
    => Set<TaxFiling>();

// OnModelCreating, after BowlerTaxDifferenceConfiguration
modelBuilder.ApplyConfiguration(new TaxFilingConfiguration());
modelBuilder.ApplyConfiguration(new TaxReturnConfiguration());

// ConfigureConventions
configurationBuilder.Properties<TaxReturnId>()
    .HaveConversion<UlidTypedIdConverter<TaxReturnId>>();

configurationBuilder.Properties<TaxFilingId>()
    .HaveConversion<UlidTypedIdConverter<TaxFilingId>>();
```

##### src/Neba.Api/Auditing/AuditingConfiguration.cs (edit)

Add `using Neba.Api.Features.TaxReporting.Domain;`. Complex properties need no entry; the `[PrivateData]` marks on the domain properties cover their columns.

```csharp
typeof(PendingUpload), typeof(Squad), typeof(SquadScore), typeof(TournamentResult),
typeof(TaxReturn), typeof(TaxFiling)
```

#### Migration

##### src/Neba.Api/Database/Migrations/{timestamp}_AddTaxFiling.cs (expected content)

Generate with `dotnet ef migrations add AddTaxFiling --context AppDbContext --output-dir Database/Migrations`, then put columns in this order. No existing rows change. The literals below come from the SmartEnum values (Prepared 2, Filing 3, Filed 4, Accepted 5, Rejected 6, Discarded 8).

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateTable(
        name: "tax_filings",
        schema: "financial",
        columns: table => new
        {
            id = table.Column<int>(type: "integer", nullable: false)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
            domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
            form = table.Column<int>(type: "integer", nullable: false),
            tax_year = table.Column<int>(type: "integer", nullable: false),
            kind = table.Column<int>(type: "integer", nullable: false),
            state = table.Column<int>(type: "integer", nullable: false),
            requested_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
            requested_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
            two_factor_accepted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            return_count = table.Column<int>(type: "integer", nullable: false),
            total_amount = table.Column<decimal>(type: "numeric(11,2)", precision: 11, scale: 2, nullable: false),
            failure_code = table.Column<int>(type: "integer", nullable: true),
            alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
        },
        constraints: table =>
        {
            table.PrimaryKey("pk_tax_filings", x => x.id);
            table.UniqueConstraint("ak_tax_filings_domain_id", x => x.domain_id);
        });

    migrationBuilder.CreateTable(
        name: "tax_returns",
        schema: "financial",
        columns: table => new
        {
            id = table.Column<int>(type: "integer", nullable: false)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
            domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
            form = table.Column<int>(type: "integer", nullable: false),
            tax_year = table.Column<int>(type: "integer", nullable: false),
            bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),

            status = table.Column<int>(type: "integer", nullable: false),
            status_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            status_checked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),

            recipient_first_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
            recipient_last_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
            recipient_suffix = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),

            recipient_street = table.Column<string>(type: "character varying(46)", maxLength: 46, nullable: false),
            recipient_unit = table.Column<string>(type: "character varying(46)", maxLength: 46, nullable: true),
            recipient_city = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
            recipient_region = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
            recipient_postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
            recipient_email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),

            tournament_prize_money = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
            series_payouts = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
            total_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),

            ssn_hash = table.Column<string>(type: "character(44)", fixedLength: true, maxLength: 44, nullable: false),
            address_override_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),

            prepared_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
            filed_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
            discarded_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
            sent_outside_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),

            submission_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
            record_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
            error_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
            error_field = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),

            delivery_method = table.Column<int>(type: "integer", nullable: false),
            online_access_status = table.Column<int>(type: "integer", nullable: true),
            consent_status = table.Column<int>(type: "integer", nullable: true),
            consent_checked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),

            mail_filing_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: true),
            mail_requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            mail_ordered_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            mailing_status = table.Column<int>(type: "integer", nullable: true),

            earnings_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            earnings_changed_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            corrected_total = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
            corrected_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
            corrected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),

            rejected_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            stuck_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            unknown_status_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            mail_failed_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            found_sent_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            reset_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            reset_alerted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),

            xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
        },
        constraints: table =>
        {
            table.PrimaryKey("pk_tax_returns", x => x.id);
            table.UniqueConstraint("ak_tax_returns_domain_id", x => x.domain_id);
            table.CheckConstraint("ck_tax_returns_amounts", "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts");
            table.CheckConstraint("ck_tax_returns_filed_by", "status NOT IN (3, 4, 5, 6) OR filed_filing_id IS NOT NULL OR sent_outside_at_utc IS NOT NULL");
            table.CheckConstraint("ck_tax_returns_vendor_ids", "status NOT IN (2, 3, 4, 5, 6) OR (submission_id IS NOT NULL AND record_id IS NOT NULL)");
            table.ForeignKey(
                name: "fk_tax_returns_bowlers_bowler_id",
                column: x => x.bowler_id,
                principalSchema: "app",
                principalTable: "bowlers",
                principalColumn: "domain_id",
                onDelete: ReferentialAction.Restrict);
            table.ForeignKey(
                name: "fk_tax_returns_tax_filings_prepared_filing_id",
                column: x => x.prepared_filing_id,
                principalSchema: "financial",
                principalTable: "tax_filings",
                principalColumn: "domain_id",
                onDelete: ReferentialAction.Restrict);
            table.ForeignKey(
                name: "fk_tax_returns_tax_filings_filed_filing_id",
                column: x => x.filed_filing_id,
                principalSchema: "financial",
                principalTable: "tax_filings",
                principalColumn: "domain_id",
                onDelete: ReferentialAction.Restrict);
            table.ForeignKey(
                name: "fk_tax_returns_tax_filings_discarded_filing_id",
                column: x => x.discarded_filing_id,
                principalSchema: "financial",
                principalTable: "tax_filings",
                principalColumn: "domain_id",
                onDelete: ReferentialAction.Restrict);
            table.ForeignKey(
                name: "fk_tax_returns_tax_filings_mail_filing_id",
                column: x => x.mail_filing_id,
                principalSchema: "financial",
                principalTable: "tax_filings",
                principalColumn: "domain_id",
                onDelete: ReferentialAction.Restrict);
        });

    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_form_tax_year_bowler_id", schema: "financial", table: "tax_returns",
        columns: new[] { "form", "tax_year", "bowler_id" }, unique: true, filter: "status NOT IN (6, 8)");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_form_tax_year_ssn_hash", schema: "financial", table: "tax_returns",
        columns: new[] { "form", "tax_year", "ssn_hash" }, unique: true, filter: "status NOT IN (6, 8)");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_form_tax_year_status", schema: "financial", table: "tax_returns",
        columns: new[] { "form", "tax_year", "status" });
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_record_id", schema: "financial", table: "tax_returns",
        column: "record_id", unique: true, filter: "record_id IS NOT NULL");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_submission_id", schema: "financial", table: "tax_returns", column: "submission_id");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_bowler_id", schema: "financial", table: "tax_returns", column: "bowler_id");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_prepared_filing_id", schema: "financial", table: "tax_returns", column: "prepared_filing_id");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_filed_filing_id", schema: "financial", table: "tax_returns", column: "filed_filing_id");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_discarded_filing_id", schema: "financial", table: "tax_returns", column: "discarded_filing_id");
    migrationBuilder.CreateIndex(
        name: "ix_tax_returns_mail_filing_id", schema: "financial", table: "tax_returns", column: "mail_filing_id");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropTable(name: "tax_returns", schema: "financial");
    migrationBuilder.DropTable(name: "tax_filings", schema: "financial");
}
```

#### Amount sources

##### src/Neba.Api/Features/TaxReporting/TaxFormAmount.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What a tax form would report for one bowler.</summary>
internal sealed record TaxFormAmount(BowlerId BowlerId, Name Name, YearlyEarningsTotal Earnings, bool HasSsnOnFile)
{
    public decimal Amount
        => Earnings.Total;
}
```

##### src/Neba.Api/Features/TaxReporting/ITaxFormAmountSource.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The amounts behind one kind of tax form.</summary>
internal interface ITaxFormAmountSource
{
    /// <summary>Bowlers at or over the year's threshold for this form, not left out.</summary>
    Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct);

    /// <summary>Bowlers at or over the threshold who are left out.</summary>
    Task<IReadOnlyList<TaxFormAmount>> ListLeftOutAsync(int year, CancellationToken ct);

    /// <summary>These bowlers' earnings, whatever the threshold or left-out rules. A bowler with none is absent.</summary>
    Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct);
}
```

##### src/Neba.Api/Features/TaxReporting/PrizeAmountSource.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Tournament prize money and Series payouts, the 1099-MISC amounts.</summary>
internal sealed class PrizeAmountSource(YearlyEarningsReader reader)
    : ITaxFormAmountSource
{
    public async Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct)
        => await reader.ListAtOrOverAsync(year, await reader.ReadThresholdAsync(year, ct), ct);

    public async Task<IReadOnlyList<TaxFormAmount>> ListLeftOutAsync(int year, CancellationToken ct)
        => await reader.ListLeftOutAtOrOverAsync(year, await reader.ReadThresholdAsync(year, ct), ct);

    public Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        => reader.ReadTotalsAsync(year, bowlerIds, ct);
}
```

##### src/Neba.Api/Features/TaxReporting/TaxFormAmounts.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFormAmounts
{
    extension(IEnumerable<ITaxFormAmountSource> sources)
    {
        /// <summary>One row per reportable bowler, amounts from every source added.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, TaxFormAmount>> ReadReportableAsync(int year, CancellationToken ct)
        {
            List<TaxFormAmount> all = [];

            // One at a time: the sources share a database context.
            foreach (var source in sources)
            {
                all.AddRange(await source.ListReportableAsync(year, ct));
            }

            return Merge(all);
        }

        /// <summary>One row per left-out bowler at or over the threshold.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, TaxFormAmount>> ReadLeftOutAsync(int year, CancellationToken ct)
        {
            List<TaxFormAmount> all = [];

            foreach (var source in sources)
            {
                all.AddRange(await source.ListLeftOutAsync(year, ct));
            }

            return Merge(all);
        }

        /// <summary>Every bowler asked for, with zero for one who earned nothing.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
            int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        {
            var totals = bowlerIds.Distinct().ToDictionary(id => id, _ => YearlyEarningsTotal.None);

            if (totals.Count == 0)
            {
                return totals;
            }

            foreach (var source in sources)
            {
                foreach (var (bowlerId, part) in await source.ReadTotalsAsync(year, bowlerIds, ct))
                {
                    totals[bowlerId] = Add(totals[bowlerId], part);
                }
            }

            return totals;
        }
    }

    private static Dictionary<BowlerId, TaxFormAmount> Merge(IEnumerable<TaxFormAmount> amounts)
        => amounts.GroupBy(amount => amount.BowlerId)
            .ToDictionary(
                group => group.Key,
                group => group.First() with
                {
                    Earnings = group.Select(amount => amount.Earnings).Aggregate(YearlyEarningsTotal.None, Add),
                });

    private static YearlyEarningsTotal Add(YearlyEarningsTotal left, YearlyEarningsTotal right)
        => new(left.TournamentPrizeMoney + right.TournamentPrizeMoney, left.SeriesPayouts + right.SeriesPayouts);
}
```

##### src/Neba.Api/Features/TaxReporting/YearlyEarningsReader.cs (edits)

Replace `ListAtOrOverAsync` and add the two reads below it.

```csharp
    /// <summary>Every bowler at or over the threshold and not left out.</summary>
    public async Task<IReadOnlyList<TaxFormAmount>> ListAtOrOverAsync(
        int year, TaxReportingThreshold? threshold, CancellationToken cancellationToken)
        => ToAmounts(await Matching(Classify(year, threshold), YearlyEarningsFilter.AtOrOver).ToListAsync(cancellationToken));

    /// <summary>Every left-out bowler at or over the threshold.</summary>
    public async Task<IReadOnlyList<TaxFormAmount>> ListLeftOutAtOrOverAsync(
        int year, TaxReportingThreshold? threshold, CancellationToken cancellationToken)
        => ToAmounts(await Matching(Classify(year, threshold), YearlyEarningsFilter.LeftOut)
            .Where(state => state.IsAtOrOverThreshold)
            .ToListAsync(cancellationToken));

    /// <summary>These bowlers' totals, ignoring the threshold and left-out rules. A bowler with none is absent.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken cancellationToken)
    {
        var ids = bowlerIds.ToList();

        var states = await Classify(year, threshold: null)
            .Where(state => ids.Contains(state.BowlerId))
            .ToListAsync(cancellationToken);

        return states.ToDictionary(
            state => state.BowlerId,
            state => new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts));
    }

    private static IReadOnlyList<TaxFormAmount> ToAmounts(IEnumerable<EarningsState> states)
        => [.. states.Select(state => new TaxFormAmount(
            state.BowlerId,
            state.Name,
            new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts),
            state.HasSsnOnFile))];
```

#### Readers

##### src/Neba.Api/Features/TaxReporting/TinSsnReader.cs (add; update the class summary to "for a TIN check or a return")

```csharp
    /// <summary>Ciphertext and hash for each bowler with an SSN on file, each pair from one row.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, TinSsn>> ReadForSendAsync(
        IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken cancellationToken)
    {
        var rows = await appDbContext.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => bowlerIds.Contains(ssn.BowlerId))
            .Select(ssn => new { ssn.BowlerId, ssn.Ssn.Value, ssn.Ssn.Hash })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            row => row.BowlerId,
            row => new TinSsn(new Encrypted<BowlerPii>(row.Value), new Hashed<BowlerPii>(row.Hash)));
    }
```

Also in `BowlerSsn`'s summary: "reads the hash and ciphertext for a TIN check or a return."

##### src/Neba.Api/Features/TaxReporting/FilingCandidateRow.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A candidate with what the page shows beside it. <see cref="Latest"/> is untracked.</summary>
internal sealed record FilingCandidateRow(
    FilingCandidate Candidate,
    Name BowlerName,
    IReadOnlyCollection<LeftOutReason> LeftOutReasons,
    TaxReturn? Latest)
{
    public override string ToString() => Candidate.BowlerId.ToString();
}
```

##### src/Neba.Api/Features/TaxReporting/FilingCandidateReader.cs

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The one read behind the review, Prepare and File. Untracked and never cached.</summary>
internal sealed class FilingCandidateReader(
    AppDbContext db,
    TinProfiles profiles,
    IEnumerable<ITaxFormAmountSource> sources,
    IInformationReturnFiler filer)
{
    /// <summary>Reportable bowlers, left-out bowlers at or over the threshold, and anyone with a return.</summary>
    public async Task<IReadOnlyList<FilingCandidateRow>> ReadAsync(TaxForm form, int taxYear, CancellationToken ct)
    {
        var reportable = await sources.ReadReportableAsync(taxYear, ct);
        var leftOut = await sources.ReadLeftOutAsync(taxYear, ct);
        var returns = await ReadReturnsAsync(form, taxYear, ct);

        BowlerId[] ids = [.. reportable.Keys.Union(leftOut.Keys).Union(returns.Select(taxReturn => taxReturn.BowlerId))];

        return await BuildAsync(taxYear, ids, reportable, leftOut, returns, ct);
    }

    /// <summary>The same facts for these bowlers only. An unknown id has no row.</summary>
    public async Task<IReadOnlyList<FilingCandidateRow>> ReadAsync(
        TaxForm form, int taxYear, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
    {
        var reportable = await sources.ReadReportableAsync(taxYear, ct);
        var leftOut = await sources.ReadLeftOutAsync(taxYear, ct);
        // Every return for the year: another bowler's live return decides SharesSsn.
        var returns = await ReadReturnsAsync(form, taxYear, ct);

        return await BuildAsync(taxYear, [.. bowlerIds.Distinct()], reportable, leftOut, returns, ct);
    }

    // Oldest first, so the last row for a bowler is the latest.
    private async Task<List<TaxReturn>> ReadReturnsAsync(TaxForm form, int taxYear, CancellationToken ct)
        => await db.TaxReturns
            .AsNoTracking()
            .Where(taxReturn => taxReturn.Form == form && taxReturn.TaxYear == taxYear)
            .OrderBy(taxReturn => EF.Property<int>(taxReturn, ShadowIdConfiguration.DefaultPropertyName))
            .ToListAsync(ct);

    private async Task<IReadOnlyList<FilingCandidateRow>> BuildAsync(
        int taxYear,
        BowlerId[] ids,
        IReadOnlyDictionary<BowlerId, TaxFormAmount> reportable,
        IReadOnlyDictionary<BowlerId, TaxFormAmount> leftOut,
        List<TaxReturn> returns,
        CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        var bowlers = await db.Bowlers
            .AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .Select(bowler => new
            {
                bowler.Id,
                bowler.Name,
                bowler.Address,
                bowler.EmailAddress,
                bowler.AddressCannotBeVerified,
                bowler.IsDeceased,
            })
            .ToListAsync(ct);

        var tinProfiles = await db.BowlerTaxProfiles
            .AsNoTracking()
            .Where(profile => ids.Contains(profile.BowlerId))
            .Select(profile => new { profile.BowlerId, profile.Status, profile.PairHash })
            .ToDictionaryAsync(profile => profile.BowlerId, ct);

        // Present only for a bowler with an SSN on file.
        var fingerprints = await profiles.ReadFingerprintsAsync(ids, ct);

        var others = ids.Where(id => !reportable.ContainsKey(id) && !leftOut.ContainsKey(id)).ToArray();
        var otherTotals = await sources.ReadTotalsAsync(taxYear, others, ct);

        var latest = returns.GroupBy(taxReturn => taxReturn.BowlerId)
            .ToDictionary(group => group.Key, group => group.Last());
        var liveBySsn = returns.Where(taxReturn => taxReturn.Status.IsLive)
            .ToLookup(taxReturn => taxReturn.SsnHash, taxReturn => taxReturn.BowlerId, StringComparer.Ordinal);

        return [.. bowlers.Select(bowler =>
        {
            var amount = reportable.GetValueOrDefault(bowler.Id) ?? leftOut.GetValueOrDefault(bowler.Id);
            var fingerprint = fingerprints.GetValueOrDefault(bowler.Id);
            var profile = tinProfiles.GetValueOrDefault(bowler.Id);
            var reasons = LeftOutRules.ReasonsFor(bowler.IsDeceased, bowler.Address?.Country);

            var candidate = new FilingCandidate
            {
                BowlerId = bowler.Id,
                IsAtOrOverThreshold = amount is not null,
                IsLeftOut = reasons.Count > 0,
                HasSsnOnFile = fingerprint is not null,
                TinStatus = profile?.Status ?? TinStatus.Unverified,
                TinPairChanged = profile?.PairHash is { } stored
                    && fingerprint is not null
                    && !string.Equals(stored, fingerprint.PairHash, StringComparison.Ordinal),
                Name = filer.FormatRecipient(bowler.Name),
                Address = bowler.Address,
                AddressCannotBeVerified = bowler.AddressCannotBeVerified,
                Email = bowler.EmailAddress?.Value,
                Earnings = amount?.Earnings ?? otherTotals[bowler.Id],
                SsnHash = fingerprint?.SsnHash,
                SharesSsn = fingerprint is not null && liveBySsn[fingerprint.SsnHash].Any(holder => holder != bowler.Id),
            };

            return new FilingCandidateRow(candidate, bowler.Name, reasons, latest.GetValueOrDefault(bowler.Id));
        })];
    }
}
```

##### src/Neba.Api/Features/TaxReporting/TaxFilingKey.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A form and year: what the filing lock covers.</summary>
internal sealed record TaxFilingKey(TaxForm Form, int TaxYear);
```

##### src/Neba.Api/Features/TaxReporting/TaxReturnCounts.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>Returns that need attention.</summary>
internal sealed record TaxReturnCounts(int Rejected, int Error, int Changed);
```

##### src/Neba.Api/Features/TaxReporting/TaxReturnQueries.cs

Jobs read the keys first, take each key's lock, then load the tracked rows.

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The return and filing loads the handlers and jobs share. Tracked unless the summary says otherwise.</summary>
internal static class TaxReturnQueries
{
    extension(AppDbContext db)
    {
        public Task<TaxReturn?> FindTaxReturnAsync(TaxReturnId id, CancellationToken ct)
            => db.TaxReturns.SingleOrDefaultAsync(taxReturn => taxReturn.Id == id, ct);

        /// <summary>Prepared and Error rows of one form and year: what "discard all" acts on.</summary>
        public Task<List<TaxReturn>> ListDiscardableAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.Status == TaxReturnStatus.Prepared || taxReturn.Status == TaxReturnStatus.Error)
                .ToListAsync(ct);

        public Task<List<TaxReturn>> ListDraftsAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.Status == TaxReturnStatus.Prepared)
                .ToListAsync(ct);

        /// <summary>The rows the Prepare job creates.</summary>
        public Task<List<TaxReturn>> ListToCreateAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn => taxReturn.PreparedFilingId == filingId && taxReturn.Status == TaxReturnStatus.Preparing)
                .ToListAsync(ct);

        /// <summary>The drafts the File job sends.</summary>
        public Task<List<TaxReturn>> ListToTransmitAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn => taxReturn.FiledFilingId == filingId && taxReturn.Status == TaxReturnStatus.Prepared)
                .ToListAsync(ct);

        /// <summary>Untracked: every return a filing touched, for its results.</summary>
        public Task<List<TaxReturn>> ListByFilingAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .AsNoTracking()
                .Where(taxReturn => taxReturn.PreparedFilingId == filingId
                    || taxReturn.FiledFilingId == filingId
                    || taxReturn.DiscardedFilingId == filingId
                    || taxReturn.MailFilingId == filingId)
                .ToListAsync(ct);

        public Task<List<TaxFilingKey>> ListStatusKeysAsync(CancellationToken ct)
            => db.NeedingStatus()
                .Select(taxReturn => new TaxFilingKey(taxReturn.Form, taxReturn.TaxYear))
                .Distinct()
                .ToListAsync(ct);

        public Task<List<TaxReturn>> ListNeedingStatusAsync(TaxFilingKey key, CancellationToken ct)
            => db.NeedingStatus()
                .Where(taxReturn => taxReturn.Form == key.Form && taxReturn.TaxYear == key.TaxYear)
                .ToListAsync(ct);

        public Task<bool> HasStatusWorkAsync(CancellationToken ct)
            => db.NeedingStatus().AnyAsync(ct);

        /// <summary>Untracked: our record ids, so recovery never deletes one.</summary>
        public Task<HashSet<string>> ReadKnownRecordIdsAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.RecordId != null)
                .Select(taxReturn => taxReturn.RecordId!)
                .ToHashSetAsync(StringComparer.Ordinal, ct);

        public Task<List<TaxReturn>> ListAwaitingConsentAsync(CancellationToken ct)
            => db.AwaitingConsent().ToListAsync(ct);

        /// <summary>For the automatic order, through <paramref name="latestDueTaxYear"/>. Never an unclear one again.</summary>
        public Task<List<TaxReturn>> ListNeedingMailAsync(int latestDueTaxYear, CancellationToken ct)
            => db.AwaitingConsent()
                .Where(taxReturn => taxReturn.TaxYear <= latestDueTaxYear && taxReturn.MailRequestedAtUtc == null)
                .ToListAsync(ct);

        /// <summary>Sent returns, for the daily earnings check and its unsent alerts.</summary>
        public Task<List<TaxReturn>> ListSentAsync(CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn => taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted)
                .ToListAsync(ct);

        /// <summary>Rows that left the polled set, or changed, with an alert still owed.</summary>
        public Task<List<TaxReturn>> ListOwedAlertsAsync(CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn =>
                    (taxReturn.Status == TaxReturnStatus.Rejected && taxReturn.RejectedAlertedAtUtc == null)
                    || (taxReturn.SentOutsideAtUtc != null && taxReturn.FoundSentAlertedAtUtc == null)
                    || (taxReturn.ResetAtUtc != null && taxReturn.ResetAlertedAtUtc == null))
                .ToListAsync(ct);

        /// <summary>Untracked. A Rejected row stops counting once the bowler has a newer one.</summary>
        public async Task<TaxReturnCounts> CountNeedingAttentionAsync(TaxFilingKey key, CancellationToken ct)
        {
            var rejected = await db.InKey(key)
                .CountAsync(
                    taxReturn => taxReturn.Status == TaxReturnStatus.Rejected
                        && !db.TaxReturns.Any(newer => newer.Form == taxReturn.Form
                            && newer.TaxYear == taxReturn.TaxYear
                            && newer.BowlerId == taxReturn.BowlerId
                            && EF.Property<int>(newer, ShadowIdConfiguration.DefaultPropertyName)
                                > EF.Property<int>(taxReturn, ShadowIdConfiguration.DefaultPropertyName)),
                    ct);

            var error = await db.InKey(key).CountAsync(taxReturn => taxReturn.Status == TaxReturnStatus.Error, ct);

            var changed = await db.InKey(key)
                .CountAsync(
                    taxReturn => (taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted)
                        && taxReturn.EarningsChangedAtUtc != null,
                    ct);

            return new TaxReturnCounts(rejected, error, changed);
        }

        public Task<TaxFiling?> FindTaxFilingAsync(TaxFilingId id, CancellationToken ct)
            => db.TaxFilings.SingleOrDefaultAsync(filing => filing.Id == id, ct);

        /// <summary>Untracked: the newest Prepare or File still queued or running.</summary>
        public Task<TaxFiling?> FindUnfinishedFilingAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .AsNoTracking()
                .Where(filing => filing.Form == key.Form
                    && filing.TaxYear == key.TaxYear
                    && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                    && (filing.State == TaxFilingState.Queued || filing.State == TaxFilingState.Running))
                .OrderByDescending(filing => EF.Property<int>(filing, ShadowIdConfiguration.DefaultPropertyName))
                .FirstOrDefaultAsync(ct);

        /// <summary>The newest Prepare or File in any state, for the review page.</summary>
        public Task<TaxFiling?> FindLatestFilingAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .AsNoTracking()
                .Where(filing => filing.Form == key.Form
                    && filing.TaxYear == key.TaxYear
                    && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File))
                .OrderByDescending(filing => EF.Property<int>(filing, ShadowIdConfiguration.DefaultPropertyName))
                .FirstOrDefaultAsync(ct);

        /// <summary>For the stuck check, and failed filings whose alert is still owed.</summary>
        public Task<List<TaxFiling>> ListFilingsToSettleAsync(CancellationToken ct)
            => db.TaxFilings
                .Where(filing => filing.State == TaxFilingState.Queued
                    || filing.State == TaxFilingState.Running
                    || (filing.State == TaxFilingState.Failed && filing.AlertedAtUtc == null))
                .ToListAsync(ct);

        private IQueryable<TaxReturn> InKey(TaxFilingKey key)
            => db.TaxReturns.Where(taxReturn => taxReturn.Form == key.Form && taxReturn.TaxYear == key.TaxYear);

        // Accepted rows stay while a mail order is unclear: only postal status settles it.
        private IQueryable<TaxReturn> NeedingStatus()
            => db.TaxReturns.Where(taxReturn => taxReturn.Status == TaxReturnStatus.Preparing
                || taxReturn.Status == TaxReturnStatus.Filing
                || taxReturn.Status == TaxReturnStatus.Filed
                || (taxReturn.Status == TaxReturnStatus.Accepted
                    && taxReturn.MailRequestedAtUtc != null
                    && taxReturn.MailOrderedAtUtc == null));

        // Copies TaxReturn.NeedsMail.
        private IQueryable<TaxReturn> AwaitingConsent()
            => db.TaxReturns.Where(taxReturn =>
                (taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted)
                && taxReturn.DeliveryMethod == DeliveryMethod.OnlineAccess
                && taxReturn.ConsentStatus != ConsentStatus.Consented
                && taxReturn.MailOrderedAtUtc == null);
    }
}
```

##### src/Neba.Api/Features/TaxReporting/TaxReportingFeatureConfiguration.cs (add)

```csharp
services.AddScoped<FilingCandidateReader>();
```

#### Database notes

Unverified:

- Nothing was compiled, and the migration was not generated. Index names, column types and the generated filter text are my expectation.
- EF behaviour to prove with the first integration test: complex properties on records with private constructors and `private init`; nullable `TaxFilingId?` as a foreign key to the alternate key; `HasForeignKey(Expression<Func<TaxReturn, object?>>)`; projecting the optional `Address` (with nested `Coordinates`) and `EmailAddress`; `Distinct` over a `new TaxFilingKey(...)` projection (switch to an anonymous type if it does not translate); `Where` on `BowlerId` over the grouped earnings query.
- That `Audit.EntityFramework` records complex-property columns under the names the classifier expects. `TaxFilingAuditTests` must prove masking before real data.

Domain changes this needed (all four are already in the domain code above; do not add them twice):

- `TaxReturn`: `ResetAtUtc`, `ResetAlertedAtUtc` (both nullable).
- `TaxFiling`: add `StartedAtUtc` (nullable); `Start(DateTimeOffset now)` sets it; `IsStuck` measures from `StartedAtUtc ?? RequestedAtUtc`.
- `RecipientAddress`: add `MaxUnitLength = 46` and refuse a longer unit with `AddressTooLong`. Bowler units allow 50, so without the check the save fails.
- `TaxFormAmountFactory` and the strict mocks of `ITaxFormAmountSource` need the new shape.

Plan and domain problems:

- `bowler_ssns.ssn_hash` is already unique, so two bowler records cannot hold one SSN at once. `SharedSsn` and the second unique index only catch an SSN that moved to another record after a live return was made. The domain summary "or is also a candidate" describes a case that cannot happen.
- An unclear mail order on an Accepted row needs status polling. The plan polls only Preparing, Filing and Filed; `NeedingStatus` adds those Accepted rows.
- `tax_filings.total_amount` is numeric(11,2), wider than one return. The plan gives no size.
- After a 402 or NotSent, the next File overwrites `filed_filing_id`, so the failed filing lists no returns.
- `tax_returns` has its own `ssn_hash` column, so any query that loads returns names `ssn_hash` in SQL. The review reader must not be added to `TaxReportingReader_ShouldNotNameSsnColumns`.
- `FilingCandidateReader` depends on `IInformationReturnFiler`, so the adapter must be registered before the review page works, and `FormatRecipient` must not need payer settings.
- The candidate read runs the earnings query several times (reportable, left out, others). Fine at about 30 returns.
- No config, migration or reader tests are written here; `test-writer` owns them. Update the two audit and foreign-key snapshots.

### Adapter and settings code

Not compiled. `TB/` is `src/Neba.Api/TaxBandits/`.

#### Hosts and settings

##### src/Neba.Api/TaxBandits/TaxBanditsHosts.cs

`Api` stays on 1.7.3 (TIN matching, consent, mailed copies). `FilingApi` is new.

```csharp
namespace Neba.Api.TaxBandits;

/// <summary>
/// TaxBandits' token and API addresses. Fixed in code, so no setting can point the keys anywhere else.
/// <see cref="Api"/> is API 1.7.3 and <see cref="FilingApi"/> is 2.0.0.
/// </summary>
internal sealed record TaxBanditsHosts(Uri Token, Uri Api, Uri FilingApi)
{
    public static readonly TaxBanditsHosts Sandbox = new(
        new("https://testoauth.expressauth.net/v2/tbsauth"),
        new("https://testapi.taxbandits.com/v1.7.3/"),
        new("https://testapi.taxbandits.com/v2.0.0/"));

    public static readonly TaxBanditsHosts Live = new(
        new("https://oauth.expressauth.net/v2/tbsauth"),
        new("https://api.taxbandits.com/v1.7.3/"),
        new("https://api.taxbandits.com/v2.0.0/"));

    public static TaxBanditsHosts? For(string environment)
    {
        return environment?.ToUpperInvariant() switch
        {
            "SANDBOX" => Sandbox,
            "LIVE" => Live,
            _ => null,
        };
    }
}
```

##### src/Neba.Api/TaxBandits/TaxBanditsSettings.cs

```csharp
namespace Neba.Api.TaxBandits;

/// <summary>
/// The TaxBandits keys, which of its two hosts to call, and who files. The keys and environment are required at
/// startup. The payer is checked when staff prepare returns.
/// </summary>
// A class, not a record: a record would print the secrets from ToString().
internal sealed class TaxBanditsSettings
{
    public const string SectionName = "TaxBandits";

    public string ClientId { get; init; } = string.Empty;

    public string ClientSecret { get; init; } = string.Empty;

    public string UserToken { get; init; } = string.Empty;

    /// <summary>Domain Reference Id of the whitelisted domain, sent as the <c>Referer</c> header.</summary>
    public string ReferenceId { get; init; } = string.Empty;

    /// <summary><c>Sandbox</c> or <c>Live</c>.</summary>
    public string Environment { get; init; } = string.Empty;

    /// <summary>TaxBandits' id for the business that files.</summary>
    public string PayerBusinessId { get; init; } = string.Empty;

    public string PayerContactFirstName { get; init; } = string.Empty;

    public string PayerContactLastName { get; init; } = string.Empty;

    public string PayerContactPhone { get; init; } = string.Empty;

    public string PayerContactEmail { get; init; } = string.Empty;

    /// <summary>
    /// The base64 body of TaxBandits' public key, on one line. Blank sends the SSN itself over TLS; filled turns TIN
    /// tokenization on.
    /// </summary>
    public string TinPublicKey { get; init; } = string.Empty;

    public bool HasPayer
        => !string.IsNullOrWhiteSpace(PayerBusinessId)
            && !string.IsNullOrWhiteSpace(PayerContactFirstName)
            && !string.IsNullOrWhiteSpace(PayerContactLastName)
            && !string.IsNullOrWhiteSpace(PayerContactPhone)
            && !string.IsNullOrWhiteSpace(PayerContactEmail);
}
```

##### src/Neba.Api/TaxBandits/TaxBanditsSettingsValidator.cs

```csharp
using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Checks the TaxBandits settings at startup. Messages name the setting and never its value.
/// </summary>
internal sealed class TaxBanditsSettingsValidator(IHostEnvironment environment)
    : IValidateOptions<TaxBanditsSettings>
{
    public ValidateOptionsResult Validate(string? name, TaxBanditsSettings options)
    {
        (string Key, string Value)[] required =
        [
            (nameof(TaxBanditsSettings.ClientId), options.ClientId),
            (nameof(TaxBanditsSettings.ClientSecret), options.ClientSecret),
            (nameof(TaxBanditsSettings.UserToken), options.UserToken),
            (nameof(TaxBanditsSettings.ReferenceId), options.ReferenceId),
        ];

        List<string> failures =
        [
            .. required
                .Where(setting => string.IsNullOrWhiteSpace(setting.Value) || setting.Value.Any(char.IsWhiteSpace))
                .Select(setting => $"{TaxBanditsSettings.SectionName}:{setting.Key} is required and holds no spaces.")
        ];

        (string Key, string Value)[] unspaced =
        [
            (nameof(TaxBanditsSettings.PayerBusinessId), options.PayerBusinessId),
            (nameof(TaxBanditsSettings.PayerContactPhone), options.PayerContactPhone),
            (nameof(TaxBanditsSettings.PayerContactEmail), options.PayerContactEmail),
            (nameof(TaxBanditsSettings.TinPublicKey), options.TinPublicKey),
        ];

        failures.AddRange(unspaced
            .Where(setting => setting.Value.Any(char.IsWhiteSpace))
            .Select(setting => $"{TaxBanditsSettings.SectionName}:{setting.Key} holds no spaces."));

        // Names may hold spaces inside, but no line breaks and none at either end.
        (string Key, string Value)[] names =
        [
            (nameof(TaxBanditsSettings.PayerContactFirstName), options.PayerContactFirstName),
            (nameof(TaxBanditsSettings.PayerContactLastName), options.PayerContactLastName),
        ];

        failures.AddRange(names
            .Where(setting => setting.Value != setting.Value.Trim() || setting.Value.Any(char.IsControl))
            .Select(setting =>
                $"{TaxBanditsSettings.SectionName}:{setting.Key} holds no line breaks or outer spaces."));

        if (options.TinPublicKey.Length > 0 && !TaxBanditsTinTokenizer.IsUsableKey(options.TinPublicKey))
        {
            failures.Add($"{TaxBanditsSettings.SectionName}:TinPublicKey is not an RSA public key of 2048 bits or more.");
        }

        var hosts = TaxBanditsHosts.For(options.Environment);

        if (hosts is null)
        {
            failures.Add($"{TaxBanditsSettings.SectionName}:Environment must be Sandbox or Live.");
        }
        else if (hosts == TaxBanditsHosts.Live && environment.IsDevelopment())
        {
            failures.Add($"{TaxBanditsSettings.SectionName} Live is not allowed in Development.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
```

##### src/Neba.Api/TaxBandits/TaxBanditsConfiguration.cs

Changed parts only.

```csharp
    internal const string TokenClient = "taxbandits-token";
    internal const string ApiClient = "taxbandits-api";
    internal const string FilingClient = "taxbandits-filing";

            // in AddTaxBandits(), after the two AddClient lines
            // Longer: one request holds up to 250 returns. A timeout is an unknown result and is never resent.
            AddClient(builder.Services, FilingClient, TimeSpan.FromSeconds(100));

            // after the ITinMatcher line
            builder.Services.AddSingleton<TaxBanditsTinTokenizer>();
            builder.Services.AddScoped<IInformationReturnFiler, TaxBanditsReturnFiler>();
```

`AddClient` is unchanged: no redirect, no loggers, no resilience handlers.

#### Name

##### src/Neba.Api/TaxBandits/TaxBanditsName.cs

Replace `TryFormat` with these two. `MaxLength`, `Letters`, `Dropped` and `TryClean` stay.

```csharp
    /// <summary>First and last name joined, as TIN matching takes them.</summary>
    public static bool TryFormat(Name name, out string formatted)
    {
        formatted = string.Empty;
        if (!TryFormatParts(name, out var first, out var last)) return false;

        // That TaxBandits takes spaces is unconfirmed; the sandbox checkout settles it.
        var full = $"{first} {last}";
        if (full.Length > MaxLength) return false;       // never cut a name short

        formatted = full;
        return true;
    }

    /// <summary>First and last name apart, as a return takes them. Lengths are the caller's to check.</summary>
    public static bool TryFormatParts(Name name, out string first, out string last)
    {
        last = string.Empty;

        return TryClean(name.FirstName, out first) && TryClean(name.LastName, out last);
    }
```

#### Wire types

##### src/Neba.Api/TaxBandits/TaxBanditsFilingWire.cs

```csharp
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

    public bool IsFederal => true;

    public bool IsState => false;

    public bool IsDistribution => true;

    public required DistributionDetails DistributionDetails { get; init; }

    public bool IsScheduleFiling => false;
}

internal sealed class DistributionDetails
{
    public required string DistributionType { get; init; }

    public string PostalType => "USPS_FIRST_CLASS";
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

    public required MiscFormData MISCFormData { get; init; }
}

internal sealed class ReturnManifest
{
    public bool IsFederal => true;

    public bool IsState => false;

    public bool IsDistribution => true;

    public required DistributionDetails DistributionDetails { get; init; }

    // Never true: it would skip TaxBandits' duplicate check.
    public bool IsForced => false;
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

    public string Country => "US";
}

internal sealed class MiscFormData
{
    /// <summary>Box 3.</summary>
    public required decimal OtherIncome { get; init; }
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
```

#### Status mapping

##### src/Neba.Api/TaxBandits/TaxBanditsFilingStatus.cs

```csharp
using System.Collections.Frozen;
using System.Text.RegularExpressions;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Turns TaxBandits' filing strings into our words. Anything unknown is not an answer.
/// </summary>
internal static partial class TaxBanditsFilingStatus
{
    public static VendorFilingStatus Filing(string? status)
        => Normalize(status) switch
        {
            "CREATED" => VendorFilingStatus.Draft,
            "TRANSMITTED" or "SENTTOAGENCY" => VendorFilingStatus.Transmitted,
            "ACCEPTED" => VendorFilingStatus.Accepted,
            "REJECTED" => VendorFilingStatus.Rejected,
            "DELETED" => VendorFilingStatus.Deleted,
            // ACCEPTEDWITHERRORS and YETTORETRANSMIT land here, so staff are told.
            _ => VendorFilingStatus.Unrecognized,
        };

    public static OnlineAccessStatus? OnlineAccess(string? status)
        => Normalize(status) switch
        {
            "CREATED" => OnlineAccessStatus.Created,
            // The vendor's docs spell it "RECIEVED".
            "ORDERRECIEVED" or "ORDERRECEIVED" or "ORDERCREATED" => OnlineAccessStatus.Ordered,
            "EMAILSENT" or "PDFVIEWED" => OnlineAccessStatus.EmailSent,
            _ => null,
        };

    public static MailingStatus? Mailing(string? status)
        => Normalize(status) switch
        {
            "CREATED" => MailingStatus.Created,
            "ORDERCREATED" or "ORDERRECEIVED" or "POSTALINITIATED" or "HANDEDOVERTOUSPS" or "MAILED" or "INTRANSIT"
                or "OUTFORDELIVERY" or "ASSUMEDDELIVERED" or "DELIVERED" or "REROUTED" or "INTERNATIONALEXIT"
                => MailingStatus.Initiated,
            _ => null,
        };

    public static ConsentStatus? Consent(string? status)
        => Normalize(status) switch
        {
            "CONSENTED" => ConsentStatus.Consented,
            "NOTYETCONSENTED" => ConsentStatus.NotYetConsented,
            _ => null,
        };

    public static string Distribution(DeliveryMethod delivery)
    {
        if (delivery == DeliveryMethod.OnlineAccess)
        {
            return "ONLINE_ACCESS";
        }

        return delivery == DeliveryMethod.PostalOnly ? "POSTAL_ONLY" : "POSTAL_AND_ONLINE";
    }

    // The only field names kept. A shape check would let a person's name through.
    private static readonly FrozenSet<string> Fields = new[]
    {
        "TIN", "TINType", "FirstNm", "MiddleNm", "LastNm", "Suffix", "Address1", "Address2", "City",
        "ProvinceOrState", "ZipCd", "Country", "Email", "PayeeRef", "OtherIncome", "DistributionType", "PostalType",
        "BusinessId", "TaxYear", "SubmissionId", "RecordId",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The vendor's code, if shaped like one, and its field, if on the list.</summary>
    public static FilerError? Error(WireError? error)
        => error is null ? null : new FilerError(Code(error.Id), Field(error.Name));

    public static string? Code(string? value)
        => value is not null && CodeShape().IsMatch(value) ? value : null;

    private static string? Field(string? value)
        => value is not null && Fields.TryGetValue(value, out var known) ? known : null;

    private static string Normalize(string? status)
        => new([.. (status ?? string.Empty).Where(c => c is not (' ' or '_')).Select(char.ToUpperInvariant)]);

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9_-]{0,39}\z")]
    private static partial Regex CodeShape();
}
```

#### Tokenizer

##### src/Neba.Api/TaxBandits/TaxBanditsTinTokenizer.cs

Pure encryption. The filer makes the call, so there is one send path.

```csharp
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

/// <summary>A TIN about to be encrypted. A class, so nothing prints it.</summary>
internal sealed class TinToTokenize(string sequenceId, string tinType, string digits)
{
    public string SequenceId { get; } = sequenceId;

    public string TinType { get; } = tinType;

    public string Digits { get; } = digits;
}

/// <summary>
/// Encrypts TINs for TaxBandits' tokenization: AES-256-GCM with the tag after the ciphertext, the AES key wrapped
/// with TaxBandits' RSA key (OAEP SHA-256). On only when the public key setting is filled.
/// </summary>
internal sealed class TaxBanditsTinTokenizer(IOptions<TaxBanditsSettings> options)
{
    private const int KeyBytes = 32;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int MinRsaBits = 2048;

    public bool IsOn => !string.IsNullOrWhiteSpace(options.Value.TinPublicKey);

    public static bool IsUsableKey(string publicKey)
    {
        try
        {
            using var rsa = ImportKey(publicKey);

            return rsa.KeySize >= MinRsaBits;
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public TokenizeRequest Encrypt(IReadOnlyList<TinToTokenize> tins)
    {
        using var rsa = ImportKey(options.Value.TinPublicKey);
        var key = RandomNumberGenerator.GetBytes(KeyBytes);

        try
        {
            using var aes = new AesGcm(key, TagBytes);

            return new TokenizeRequest
            {
                EncryptedKey = Convert.ToBase64String(rsa.Encrypt(key, RSAEncryptionPadding.OaepSHA256)),
                EncryptedTINDetails = [.. tins.Select(tin => Seal(aes, tin))],
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static EncryptedTin Seal(AesGcm aes, TinToTokenize tin)
    {
        var plain = Encoding.ASCII.GetBytes(tin.Digits);
        // A new nonce for every TIN: one must never repeat under a key.
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var sealedBytes = new byte[plain.Length + TagBytes];

        try
        {
            aes.Encrypt(nonce, plain, sealedBytes.AsSpan(0, plain.Length), sealedBytes.AsSpan(plain.Length));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }

        return new EncryptedTin
        {
            SequenceId = tin.SequenceId,
            TINType = tin.TinType,
            EncryptedTIN = Convert.ToBase64String(sealedBytes),
            Nonce = Convert.ToBase64String(nonce),
        };
    }

    private static RSA ImportKey(string publicKey)
    {
        var der = Convert.FromBase64String(publicKey);
        var rsa = RSA.Create();

        try
        {
            rsa.ImportSubjectPublicKeyInfo(der, out _);

            return rsa;
        }
        catch
        {
            rsa.Dispose();

            throw;
        }
    }
}
```

#### Filer

##### src/Neba.Api/TaxBandits/TaxBanditsReturnFiler.cs

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Options;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Files 1099-MISC returns: API 2.0.0, with consent and mailed copies on 1.7.3. Sends each request once, never
/// records a request or reply body, and never calls <c>form1099misc/get</c>, which returns the full TIN.
/// </summary>
internal sealed class TaxBanditsReturnFiler(
    IHttpClientFactory clients, TaxBanditsTokenProvider tokens, IEncryptor<BowlerPii> encryptor,
    TaxBanditsTinTokenizer tokenizer, IOptions<TaxBanditsSettings> options, TaxBanditsHosts hosts,
    ILogger<TaxBanditsReturnFiler> logger) : IInformationReturnFiler
{
    private const string FormType = "FORM1099MISC";
    private const string ExpiredTokenError = "AUTH-100018";
    private const string NoCreditError = "CreditsNotSufficient";
    private const string AlreadyTransmittedError = "C00-000138";
    private const string DeletedRecordError = "C00-000108";
    private const string EmptySubmissionError = "C00-000080";
    private const string NotTransmittedText = "not been transmitted";
    private const string SsnChangedError = "SsnChanged";
    private const string NoTokenError = "NoToken";
    private const int RecordsPerQuery = 50; // keeps the query string short
    private const int PageSize = 100;
    private const int MaxPages = 20;

    public bool IsPayerConfigured => options.Value.HasPayer;

    public bool FilesRealReturns => TaxBanditsHosts.For(options.Value.Environment) == TaxBanditsHosts.Live;

    public RecipientNameFormat FormatRecipient(Name name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!TaxBanditsName.TryFormatParts(name, out var first, out var last))
        {
            return RecipientNameFormat.NotSendable;
        }

        var recipient = RecipientName.Create(first, last, name.Suffix);

        return recipient.IsError ? RecipientNameFormat.TooLong : RecipientNameFormat.Formatted(recipient.Value);
    }

    public async Task<FilerReply<CreatedReturn>> CreateAsync(CreateReturnsRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.Returns.Count, CreateReturnsRequest.MaxReturns);

        if (!IsPayerConfigured)
        {
            return new(FilerCallOutcome.NotSent, []);
        }

        List<FilerReturnResult<CreatedReturn>> refused = [];
        var tins = await ReadTinsAsync(request.Returns, refused, ct);

        if (tins is null)
        {
            // Rows already refused stay refused.
            return new(FilerCallOutcome.NotSent, refused);
        }

        if (tins.Count == 0)
        {
            return new(FilerCallOutcome.Completed, refused);
        }

        List<(NewReturn Return, TinDetails Tin)> ready;

        if (tokenizer.IsOn)
        {
            var tokenized = await TokenizeAsync(tins, refused, ct);

            // No draft was asked for, so even an unreadable tokenize reply leaves nothing to check.
            if (tokenized.Outcome != FilerCallOutcome.Completed)
            {
                var outcome = tokenized.Outcome == FilerCallOutcome.Unknown ? FilerCallOutcome.NotSent : tokenized.Outcome;

                return new(outcome, refused, tokenized.Error);
            }

            ready = tokenized.Ready;
        }
        else
        {
            ready = [.. tins.Select(tin => (tin.Return, new TinDetails
            {
                Format = "PLAIN_TIN",
                TINType = TinType(tin.Digits),
                TIN = $"{tin.Digits[..3]}-{tin.Digits[3..5]}-{tin.Digits[5..]}",
            }))];
        }

        if (ready.Count == 0)
        {
            return new(FilerCallOutcome.Completed, refused);
        }

        var exchange = await ExchangeAsync(
            "Create", HttpMethod.Post, new Uri(hosts.FilingApi, "form1099misc/create"),
            BuildCreate(request.TaxYear, ready), ct);
        var reply = ReadReply<CreatedReturn>(
            exchange,
            [.. ready.Select(item => (item.Return.Id, item.Return.Id.ToString()))],
            record => record.SequenceId,
            (id, record, failed) => failed
                ? Refused<CreatedReturn>(id, record)
                : exchange.SubmissionId is { } submissionId && record.RecordId is { } recordId
                    ? new(id, FilerReturnOutcome.Done, new CreatedReturn(submissionId, recordId))
                    : new(id, FilerReturnOutcome.Unknown));

        return reply with { Returns = [.. refused, .. reply.Returns] };
    }

    public async Task<FilerReply<FilerDone>> TransmitAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Transmit", HttpMethod.Post, new Uri(hosts.FilingApi, "Form1099/transmit"),
            new SubmissionRecordsRequest { SubmissionId = submissionId, RecordIds = RecordIds(returns) }, ct);

        // Said of the whole request, this is not proof about any one record. Only status settles it.
        if (exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count == 0
            && exchange.Has(AlreadyTransmittedError))
        {
            return new(FilerCallOutcome.Unknown, []);
        }

        return ReadReply<FilerDone>(
            exchange,
            Keys(returns),
            record => record.RecordId,
            (id, record, failed) =>
            {
                if (!failed)
                {
                    return new(id, FilerReturnOutcome.Done, new FilerDone());
                }

                return HasError(record, AlreadyTransmittedError)
                    ? new(id, FilerReturnOutcome.AlreadyTransmitted)
                    : Refused<FilerDone>(id, record);
            });
    }

    public async Task<FilerReply<FilerDone>> DeleteAsync(
        TaxForm form, int taxYear, string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        List<FilerReturnResult<FilerDone>> results = [];
        HashSet<TaxReturnId> gone = [];
        FilerReply<FilerDone>? stopped = null;

        foreach (var chunk in returns.Chunk(RecordsPerQuery))
        {
            var exchange = await ExchangeAsync(
                "Delete", HttpMethod.Delete, SubmissionUri("Form1099/delete", submissionId, chunk), null, ct);

            // Said to be gone already, say from TaxBandits' portal. Checked against the list below.
            if (IsGone(exchange, chunk.Length))
            {
                gone.UnionWith(chunk.Select(item => item.Id));
                results.AddRange(chunk.Select(item => Done(item.Id)));

                continue;
            }

            var reply = ReadReply<FilerDone>(
                exchange,
                Keys(chunk),
                record => record.RecordId,
                (id, record, failed) =>
                {
                    if (!failed)
                    {
                        return Done(id);
                    }

                    if (HasError(record, DeletedRecordError) || HasError(record, EmptySubmissionError))
                    {
                        gone.Add(id);

                        return Done(id);
                    }

                    return Refused<FilerDone>(id, record);
                });

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                // Earlier chunks did delete, so keep their results; the rest read as unknown.
                stopped = reply;

                break;
            }

            results.AddRange(reply.Returns);
        }

        if (results.Count == 0 && stopped is not null)
        {
            return stopped;
        }

        if (gone.Count == 0)
        {
            return new(FilerCallOutcome.Completed, results);
        }

        // "Gone" counts only when the list agrees.
        var list = await ListAsync(form, taxYear, ct);
        var listed = list.Returns
            .Where(found => found.Filing != VendorFilingStatus.Deleted)
            .Select(found => found.RecordId)
            .ToHashSet(StringComparer.Ordinal);
        var unconfirmed = returns
            .Where(item => gone.Contains(item.Id)
                && (list.Outcome != FilerCallOutcome.Completed || listed.Contains(item.RecordId)))
            .Select(item => item.Id)
            .ToHashSet();

        return new(
            FilerCallOutcome.Completed,
            [.. results.Select(result => unconfirmed.Contains(result.Id)
                ? new FilerReturnResult<FilerDone>(result.Id, FilerReturnOutcome.Unknown)
                : result)]);
    }

    public async Task<FilerReply<VendorReturnStatus>> GetStatusAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        List<FilerReturnResult<VendorReturnStatus>> results = [];
        Queue<VendorReturn[]> chunks = new(returns.Chunk(RecordsPerQuery));

        while (chunks.TryDequeue(out var chunk))
        {
            var exchange = await ExchangeAsync(
                "Status", HttpMethod.Get, SubmissionUri("Form1099/status", submissionId, chunk), null, ct);

            // The reply does not say which of several is gone, so ask one at a time. Reads are safe to repeat.
            if (chunk.Length > 1 && exchange.Outcome == FilerCallOutcome.Refused
                && exchange.Records.Count == 0 && exchange.Has(DeletedRecordError))
            {
                foreach (var item in chunk)
                {
                    chunks.Enqueue([item]);
                }

                continue;
            }

            var reply = IsGone(exchange, chunk.Length)
                ? new FilerReply<VendorReturnStatus>(
                    FilerCallOutcome.Completed,
                    [.. chunk.Select(item => Gone(item.Id))])
                : ReadReply<VendorReturnStatus>(
                    exchange,
                    Keys(chunk),
                    record => record.RecordId,
                    (id, record, failed) =>
                    {
                        if (failed)
                        {
                            return HasError(record, DeletedRecordError) || HasError(record, EmptySubmissionError)
                                ? Gone(id)
                                : Refused<VendorReturnStatus>(id, record);
                        }

                        return new(id, FilerReturnOutcome.Done, ReadStatus(record));
                    });

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                return results.Count == 0 ? reply : new(FilerCallOutcome.Completed, results);
            }

            results.AddRange(reply.Returns);
        }

        return new(FilerCallOutcome.Completed, results);
    }

    public async Task<FilerList> ListAsync(TaxForm form, int taxYear, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);

        if (!IsPayerConfigured)
        {
            return new(FilerCallOutcome.NotSent, []);
        }

        List<FoundReturn> found = [];

        for (var page = 1; page <= MaxPages; page++)
        {
            var exchange = await ExchangeAsync(
                "List", HttpMethod.Post, new Uri(hosts.FilingApi, "form1099/list"),
                new ListRequest
                {
                    TaxYear = taxYear.ToString(CultureInfo.InvariantCulture),
                    FormTypes = [FormType], // TaxForm has one value
                    Business = new ListBusiness { BusinessId = options.Value.PayerBusinessId },
                    Page = page,
                    PageSize = PageSize,
                },
                ct);

            // Observed in the sandbox: an empty list is 404 "No records found", not an empty 200.
            if (exchange.Outcome == FilerCallOutcome.Refused && exchange.Has("C00-000007"))
            {
                return new(FilerCallOutcome.Completed, found);
            }

            if (exchange.Outcome != FilerCallOutcome.Completed)
            {
                return new(exchange.Outcome, []);
            }

            foreach (var (record, _) in exchange.Records)
            {
                // A row we cannot read means the list is not whole.
                if (record.SubmissionId is null || record.RecordId is null)
                {
                    return new(FilerCallOutcome.Unknown, []);
                }

                found.Add(new FoundReturn(
                    record.SubmissionId, record.RecordId, record.PayeeRef,
                    TaxBanditsFilingStatus.Filing(record.FederalStatus?.Status)));
            }

            if (page >= exchange.TotalPages && exchange.Records.Count < PageSize)
            {
                return new(FilerCallOutcome.Completed, found);
            }
        }

        return new(FilerCallOutcome.Unknown, []);
    }

    public async Task<FilerReply<VendorConsent>> GetConsentAsync(
        string submissionId, IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Consent", HttpMethod.Post, new Uri(hosts.Api, "OnlineAccess/Status"),
            new SubmissionRecordsRequest { SubmissionId = submissionId, RecordIds = RecordIds(returns) }, ct);

        return ReadReply<VendorConsent>(
            exchange,
            Keys(returns),
            record => record.RecordId,
            (id, record, failed) => failed
                ? Refused<VendorConsent>(id, record)
                : new(id, FilerReturnOutcome.Done, new VendorConsent(
                    TaxBanditsFilingStatus.Consent(record.ConsentStatus),
                    TaxBanditsFilingStatus.OnlineAccess(record.OnlineAccessStatus))));
    }

    public async Task<FilerReply<FilerDone>> OrderMailAsync(IReadOnlyList<VendorReturn> returns, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(
            "Mail", HttpMethod.Post, new Uri(hosts.Api, "Utility/RequestPostalByRecordId"),
            new RecordIdsRequest { RecordIds = RecordIds(returns) }, ct);

        // Seen for a few minutes after a send: the whole request answers "not transmitted".
        if (exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count == 0
            && exchange.Errors.Any(error => IsNotTransmitted(error.Message)))
        {
            return new(
                FilerCallOutcome.Completed,
                [.. returns.Select(item => new FilerReturnResult<FilerDone>(item.Id, FilerReturnOutcome.NotYetAllowed))]);
        }

        return ReadReply<FilerDone>(
            exchange,
            Keys(returns),
            record => record.RecordId,
            (id, record, failed) =>
            {
                if (!failed)
                {
                    return Done(id);
                }

                return IsNotTransmitted(record.Info)
                    || (record.Errors?.Any(error => IsNotTransmitted(error.Message)) ?? false)
                    ? new(id, FilerReturnOutcome.NotYetAllowed)
                    : Refused<FilerDone>(id, record);
            });
    }

    // The SSNs are decrypted here and nowhere else, one batch at a time, just before the send.
    [SuppressMessage("Design", "CA1031", Justification = "Any failure means nothing was sent; no request data may travel.")]
    private async Task<List<(NewReturn Return, string Digits)>?> ReadTinsAsync(
        IReadOnlyList<NewReturn> returns, List<FilerReturnResult<CreatedReturn>> refused, CancellationToken ct)
    {
        try
        {
            List<(NewReturn, string)> tins = new(returns.Count);

            foreach (var item in returns)
            {
                if (!string.Equals(item.Ssn.Hash.Value, item.Draft.SsnHash, StringComparison.Ordinal))
                {
                    logger.LogTaxBanditsSsnChanged(item.Id.ToString());
                    refused.Add(new(item.Id, FilerReturnOutcome.Refused, Error: new FilerError(SsnChangedError, "TIN")));

                    continue;
                }

                tins.Add((item, await encryptor.DecryptAsync(item.Ssn.Encrypted, ct)));
            }

            return tins;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Prepare", exception.GetType().Name);

            return null;
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Any failure means nothing was sent; no request data may travel.")]
    private async Task<(FilerCallOutcome Outcome, FilerError? Error, List<(NewReturn, TinDetails)> Ready)> TokenizeAsync(
        List<(NewReturn Return, string Digits)> tins, List<FilerReturnResult<CreatedReturn>> refused, CancellationToken ct)
    {
        TokenizeRequest body;

        try
        {
            body = tokenizer.Encrypt(
                [.. tins.Select(tin => new TinToTokenize(tin.Return.Id.ToString(), TinType(tin.Digits), tin.Digits))]);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogTaxBanditsCallFailed("Tokenize", exception.GetType().Name);

            return (FilerCallOutcome.NotSent, null, []);
        }

        var exchange = await ExchangeAsync(
            "Tokenize", HttpMethod.Post, new Uri(hosts.FilingApi, "Utility/TINTokenization"), body, ct);

        if (exchange.Outcome != FilerCallOutcome.Completed
            && !(exchange.Outcome == FilerCallOutcome.Refused && exchange.Records.Count > 0))
        {
            return (exchange.Outcome, exchange.FirstError, []);
        }

        List<(NewReturn, TinDetails)> ready = new(tins.Count);

        foreach (var (item, digits) in tins)
        {
            var key = item.Id.ToString();
            var (record, failed) = exchange.Records.FirstOrDefault(entry => entry.Record.SequenceId == key);

            if (record is not null && !failed && !string.IsNullOrEmpty(record.TINToken))
            {
                ready.Add((item, new TinDetails
                {
                    Format = "TOKENIZED_TIN",
                    TINType = TinType(digits),
                    TIN = record.TINToken,
                }));
            }
            else
            {
                var error = TaxBanditsFilingStatus.Error(record?.Errors?.FirstOrDefault())
                    ?? new FilerError(NoTokenError, "TIN");
                refused.Add(new(item.Id, FilerReturnOutcome.Refused, Error: error));
            }
        }

        return (FilerCallOutcome.Completed, null, ready);
    }

    private CreateRequest BuildCreate(int taxYear, List<(NewReturn Return, TinDetails Tin)> ready)
    {
        var settings = options.Value;

        return new CreateRequest
        {
            SubmissionManifest = new SubmissionManifest
            {
                TaxYear = taxYear.ToString(CultureInfo.InvariantCulture),
                // Each return carries its own, which TaxBandits honors.
                DistributionDetails = new DistributionDetails
                {
                    DistributionType = TaxBanditsFilingStatus.Distribution(DeliveryMethod.PostalAndOnline),
                },
            },
            ReturnHeader = new ReturnHeader
            {
                Business = new PayerBusiness
                {
                    BusinessId = settings.PayerBusinessId,
                    ContactDetails = new PayerContact
                    {
                        FirstNm = settings.PayerContactFirstName,
                        LastNm = settings.PayerContactLastName,
                        Phone = settings.PayerContactPhone,
                        Email = settings.PayerContactEmail,
                    },
                },
            },
            ReturnData = [.. ready.Select(item => BuildReturn(item.Return, item.Tin))],
        };
    }

    private static ReturnData BuildReturn(NewReturn item, TinDetails tin)
    {
        var draft = item.Draft;
        var zip = draft.Address.PostalCode;

        return new ReturnData
        {
            SequenceId = item.Id.ToString(),
            ReturnManifest = new ReturnManifest
            {
                DistributionDetails = new DistributionDetails
                {
                    DistributionType = TaxBanditsFilingStatus.Distribution(item.Delivery),
                },
            },
            Recipient = new ReturnRecipient
            {
                TINDetails = tin,
                IndividualNm = new IndividualName
                {
                    FirstNm = draft.Name.FirstName,
                    LastNm = draft.Name.LastName,
                    Suffix = draft.Name.Suffix,
                },
                Address = new ReturnAddress
                {
                    Address1 = draft.Address.Street,
                    Address2 = draft.Address.Unit,
                    City = draft.Address.City,
                    ProvinceOrState = draft.Address.Region,
                    ZipCd = zip.Length == 9 ? $"{zip[..5]}-{zip[5..]}" : zip,
                },
                Email = draft.Email,
                // How a create whose reply was lost is found again.
                PayeeRef = item.BowlerId.ToString(),
            },
            MISCFormData = new MiscFormData { OtherIncome = draft.Amounts.Total },
        };
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes our own outcome; no vendor text or request data may travel.")]
    private async Task<Exchange> ExchangeAsync(
        string operation, HttpMethod method, Uri uri, object? body, CancellationToken ct)
    {
        string token;

        try
        {
            var result = await tokens.GetAsync(ct);

            if (result.IsError)
            {
                return new(FilerCallOutcome.NotSent);
            }

            token = result.Value;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogTaxBanditsCallFailed("Token", exception.GetType().Name);

            return new(FilerCallOutcome.NotSent);
        }

        try
        {
            using var request = new HttpRequestMessage(method, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation("Referer", options.Value.ReferenceId);

            if (body is not null)
            {
                request.Content = JsonContent.Create(body, options: TaxBanditsFilingJson.Options);
            }

            using var response = await clients.CreateClient(TaxBanditsConfiguration.FilingClient).SendAsync(request, ct);

            return await ReadAsync(operation, response, ct);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError
            is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            logger.LogTaxBanditsCallFailed(operation, exception.HttpRequestError.ToString());

            return new(FilerCallOutcome.NotSent);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // The type name only: a JSON error can quote the body.
            logger.LogTaxBanditsCallFailed(operation, exception.GetType().Name);

            return new(FilerCallOutcome.Unknown);
        }
    }

    private async Task<Exchange> ReadAsync(string operation, HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;

        switch (status)
        {
            case StatusCodes.Status401Unauthorized:
                tokens.Drop();
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.NotSent);
            case StatusCodes.Status402PaymentRequired:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.NoCredit);
            case StatusCodes.Status429TooManyRequests:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.RateLimited);
            case StatusCodes.Status408RequestTimeout or >= StatusCodes.Status500InternalServerError
                or >= StatusCodes.Status300MultipleChoices and < StatusCodes.Status400BadRequest:
                logger.LogTaxBanditsError(operation, status, null);
                return new(FilerCallOutcome.Unknown);
            default:
                break;
        }

        WireReply? reply = null;
        IReadOnlyList<(WireRecord Record, bool Failed)> records = [];

        try
        {
            reply = await response.Content.ReadFromJsonAsync<WireReply>(TaxBanditsFilingJson.Options, ct);
            records = reply?.ReadRecords() ?? [];
        }
        catch (JsonException)
        {
            // Not the exception: its message can quote the body.
            logger.LogTaxBanditsCallFailed(operation, nameof(JsonException));
        }

        var errors = reply?.Errors ?? [];

        foreach (var code in errors.Concat(records.SelectMany(entry => entry.Record.Errors ?? []))
            .Select(error => TaxBanditsFilingStatus.Code(error.Id))
            .Distinct())
        {
            logger.LogTaxBanditsError(operation, status, code);
        }

        if (errors.Any(error => error.Id == ExpiredTokenError))
        {
            tokens.Drop();

            return new(FilerCallOutcome.NotSent);
        }

        if (errors.Any(error => error.Id == NoCreditError))
        {
            return new(FilerCallOutcome.NoCredit);
        }

        if (!response.IsSuccessStatusCode)
        {
            if (errors.Length == 0)
            {
                logger.LogTaxBanditsError(operation, status, null);
            }

            return new(FilerCallOutcome.Refused)
            {
                SubmissionId = reply?.SubmissionId,
                Records = records,
                Errors = errors,
            };
        }

        return reply is null
            ? new(FilerCallOutcome.Unknown)
            : new(FilerCallOutcome.Completed)
            {
                SubmissionId = reply.SubmissionId,
                Records = records,
                Errors = errors,
                TotalPages = reply.TotalPages,
            };
    }

    // A refusal that names our returns (all failed, status 400) is an answer about each of them.
    private static FilerReply<T> ReadReply<T>(
        Exchange exchange,
        IReadOnlyList<(TaxReturnId Id, string Key)> requested,
        Func<WireRecord, string?> keyOf,
        Func<TaxReturnId, WireRecord, bool, FilerReturnResult<T>> read)
        where T : class
    {
        if (exchange.Outcome is not (FilerCallOutcome.Completed or FilerCallOutcome.Refused))
        {
            return new(exchange.Outcome, []);
        }

        List<FilerReturnResult<T>> results = [];

        foreach (var (id, key) in requested)
        {
            var (record, failed) = exchange.Records.FirstOrDefault(entry => keyOf(entry.Record) == key);

            if (record is not null)
            {
                results.Add(read(id, record, failed));
            }
        }

        return results.Count == 0 && exchange.Outcome == FilerCallOutcome.Refused
            ? new(FilerCallOutcome.Refused, [], exchange.FirstError)
            : new(FilerCallOutcome.Completed, results);
    }

    private static bool IsGone(Exchange exchange, int asked)
        => exchange.Outcome == FilerCallOutcome.Refused
            && exchange.Records.Count == 0
            && (exchange.Has(EmptySubmissionError) || (asked == 1 && exchange.Has(DeletedRecordError)));

    private static VendorReturnStatus ReadStatus(WireRecord record)
    {
        var filing = TaxBanditsFilingStatus.Filing(record.FederalStatus?.Status);

        return new(
            filing,
            TaxBanditsFilingStatus.OnlineAccess(record.Distribution?.OnlineAccessStatus?.Status),
            TaxBanditsFilingStatus.Mailing(record.Distribution?.PostalStatus?.Status),
            filing == VendorFilingStatus.Rejected
                ? TaxBanditsFilingStatus.Error(record.FederalStatus?.Errors?.FirstOrDefault())
                : null);
    }

    private static FilerReturnResult<FilerDone> Done(TaxReturnId id)
        => new(id, FilerReturnOutcome.Done, new FilerDone());

    private static FilerReturnResult<VendorReturnStatus> Gone(TaxReturnId id)
        => new(id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Deleted));

    private static FilerReturnResult<T> Refused<T>(TaxReturnId id, WireRecord record)
        where T : class
        => new(id, FilerReturnOutcome.Refused, Error: TaxBanditsFilingStatus.Error(record.Errors?.FirstOrDefault()));

    private static bool HasError(WireRecord record, string code)
        => record.Errors?.Any(error => error.Id == code) ?? false;

    private static bool IsNotTransmitted(string? text)
        => text?.Contains(NotTransmittedText, StringComparison.OrdinalIgnoreCase) ?? false;

    private static string TinType(string digits) => digits[0] == '9' ? "ITIN" : "SSN";

    private static IReadOnlyList<string> RecordIds(IReadOnlyList<VendorReturn> returns)
        => [.. returns.Select(item => item.RecordId)];

    private static IReadOnlyList<(TaxReturnId Id, string Key)> Keys(IReadOnlyList<VendorReturn> returns)
        => [.. returns.Select(item => (item.Id, item.RecordId))];

    private Uri SubmissionUri(string path, string submissionId, IReadOnlyList<VendorReturn> returns)
        => new(
            hosts.FilingApi,
            $"{path}?submissionId={Uri.EscapeDataString(submissionId)}"
            + $"&recordIds={string.Join(',', returns.Select(item => Uri.EscapeDataString(item.RecordId)))}");

    // A class, not a record: a record would print the reply's records.
    private sealed class Exchange(FilerCallOutcome outcome)
    {
        public FilerCallOutcome Outcome { get; } = outcome;

        public string? SubmissionId { get; init; }

        public IReadOnlyList<(WireRecord Record, bool Failed)> Records { get; init; } = [];

        public IReadOnlyList<WireError> Errors { get; init; } = [];

        public int TotalPages { get; init; }

        public FilerError? FirstError => TaxBanditsFilingStatus.Error(Errors.Count > 0 ? Errors[0] : null);

        public bool Has(string code) => Errors.Any(error => error.Id == code);
    }
}
```

#### Log messages

##### src/Neba.Api/TaxBandits/TaxBanditsLogMessages.cs

Add one. The filer reuses `LogTaxBanditsCallFailed` and `LogTaxBanditsError`; no message takes a body, name, SSN, token or amount.

```csharp
    [LoggerMessage(Level = LogLevel.Warning, Message = "Tax return {TaxReturnId} not created: the SSN on file changed.")]
    public static partial void LogTaxBanditsSsnChanged(this ILogger logger, string taxReturnId);
```

#### Configuration and deploy

##### src/Neba.Api/appsettings.json

```json
  "TaxBandits": {
    "ClientId": "",
    "ClientSecret": "",
    "UserToken": "",
    "ReferenceId": "",
    "Environment": "",
    "PayerBusinessId": "",
    "PayerContactFirstName": "",
    "PayerContactLastName": "",
    "PayerContactPhone": "",
    "PayerContactEmail": "",
    "TinPublicKey": ""
  },
```

`appsettings.Development.json` needs no change.

##### src/Neba.AppHost/AppHost.cs

Append to `piiSecrets`:

```csharp
        // Who files the 1099s with TaxBandits.
        ("TaxBandits--PayerBusinessId", "taxBanditsPayerBusinessId"),
        ("TaxBandits--PayerContactFirstName", "taxBanditsPayerContactFirstName"),
        ("TaxBandits--PayerContactLastName", "taxBanditsPayerContactLastName"),
        ("TaxBandits--PayerContactPhone", "taxBanditsPayerContactPhone"),
        ("TaxBandits--PayerContactEmail", "taxBanditsPayerContactEmail"),
```

After the `api....WithEnvironment("TaxBandits__Environment", ...)` chain:

```csharp
    // TaxBandits' public key, not a secret. A plain value because a secret parameter refuses a blank one, and blank
    // means tokenization is off.
    var tinPublicKey = builder.Configuration["TaxBandits:TinPublicKey"];

    if (!string.IsNullOrWhiteSpace(tinPublicKey))
    {
        api.WithEnvironment("TaxBandits__TinPublicKey", tinPublicKey);
    }
```

##### .github/workflows/cd.yml

In "Check the TaxBandits secrets", add to `env`:

```yaml
          TAXBANDITS_PAYER_BUSINESS_ID: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          TAXBANDITS_PAYER_CONTACT_FIRST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          TAXBANDITS_PAYER_CONTACT_LAST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          TAXBANDITS_PAYER_CONTACT_PHONE: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          TAXBANDITS_PAYER_CONTACT_EMAIL: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TAXBANDITS_TIN_PUBLIC_KEY: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

In the `aspire deploy` step, add to `env`:

```yaml
          Parameters__taxBanditsPayerBusinessId: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          Parameters__taxBanditsPayerContactFirstName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          Parameters__taxBanditsPayerContactLastName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          Parameters__taxBanditsPayerContactPhone: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          Parameters__taxBanditsPayerContactEmail: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TaxBandits__TinPublicKey: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

##### .github/workflows/staging.yml

In "Check the TaxBandits secrets", add to `env`:

```yaml
          TAXBANDITS_PAYER_BUSINESS_ID: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          TAXBANDITS_PAYER_CONTACT_FIRST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          TAXBANDITS_PAYER_CONTACT_LAST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          TAXBANDITS_PAYER_CONTACT_PHONE: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          TAXBANDITS_PAYER_CONTACT_EMAIL: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TAXBANDITS_TIN_PUBLIC_KEY: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

In the deploy step (`aspire deploy` / `aspire do`), add to `env`:

```yaml
          Parameters__taxBanditsPayerBusinessId: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          Parameters__taxBanditsPayerContactFirstName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          Parameters__taxBanditsPayerContactLastName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          Parameters__taxBanditsPayerContactPhone: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          Parameters__taxBanditsPayerContactEmail: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TaxBandits__TinPublicKey: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

##### .github/workflows/hotfix.yml

In "Check the TaxBandits secrets", add to `env`:

```yaml
          TAXBANDITS_PAYER_BUSINESS_ID: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          TAXBANDITS_PAYER_CONTACT_FIRST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          TAXBANDITS_PAYER_CONTACT_LAST_NAME: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          TAXBANDITS_PAYER_CONTACT_PHONE: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          TAXBANDITS_PAYER_CONTACT_EMAIL: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TAXBANDITS_TIN_PUBLIC_KEY: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

In the `aspire do` deploy step, add to `env`:

```yaml
          Parameters__taxBanditsPayerBusinessId: ${{ secrets.TAXBANDITS_PAYER_BUSINESS_ID }}
          Parameters__taxBanditsPayerContactFirstName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_FIRST_NAME }}
          Parameters__taxBanditsPayerContactLastName: ${{ secrets.TAXBANDITS_PAYER_CONTACT_LAST_NAME }}
          Parameters__taxBanditsPayerContactPhone: ${{ secrets.TAXBANDITS_PAYER_CONTACT_PHONE }}
          Parameters__taxBanditsPayerContactEmail: ${{ secrets.TAXBANDITS_PAYER_CONTACT_EMAIL }}
          TaxBandits__TinPublicKey: ${{ vars.TAXBANDITS_TIN_PUBLIC_KEY }}
```

##### .github/scripts/check-taxbandits-secrets.sh

```bash
#!/usr/bin/env bash
# Checks the TaxBandits secrets before a deploy. A missing or changed one would otherwise show up only when the
# new api asks for a token, or when staff prepare 1099s. Never prints a value.
set -euo pipefail

failures=0

fail() {
  local message="$1"
  echo "::error::$message" >&2
  failures=$((failures + 1))
}

for name in TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID \
  TAXBANDITS_PAYER_BUSINESS_ID TAXBANDITS_PAYER_CONTACT_PHONE TAXBANDITS_PAYER_CONTACT_EMAIL; do
  value="${!name:-}"

  if [[ -z "$value" || "$value" =~ [[:space:]] ]]; then
    fail "$name must be set and hold no whitespace."
  fi
done

# Names may hold spaces inside.
for name in TAXBANDITS_PAYER_CONTACT_FIRST_NAME TAXBANDITS_PAYER_CONTACT_LAST_NAME; do
  value="${!name:-}"

  if [[ -z "$value" || "$value" =~ ^[[:space:]] || "$value" =~ [[:space:]]$ || "$value" =~ [[:cntrl:]] ]]; then
    fail "$name must be set, with no line breaks and no spaces at either end."
  fi
done

# Optional: blank leaves TIN tokenization off.
if [[ "${TAXBANDITS_TIN_PUBLIC_KEY:-}" =~ [[:space:]] ]]; then
  fail "TAXBANDITS_TIN_PUBLIC_KEY must hold no whitespace: use the key's base64 body on one line."
fi

[[ "$failures" -eq 0 ]] || exit 1
echo "The TaxBandits secrets are set and well formed."
```

##### .github/scripts/check-taxbandits-secrets.test.sh

```bash
#!/usr/bin/env bash
# Tests check-taxbandits-secrets.sh with made-up values.
set -euo pipefail

script="$(dirname "${BASH_SOURCE[0]}")/check-taxbandits-secrets.sh"
unspaced=(TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID
  TAXBANDITS_PAYER_BUSINESS_ID TAXBANDITS_PAYER_CONTACT_PHONE TAXBANDITS_PAYER_CONTACT_EMAIL)
spaced=(TAXBANDITS_PAYER_CONTACT_FIRST_NAME TAXBANDITS_PAYER_CONTACT_LAST_NAME)
optional=TAXBANDITS_TIN_PUBLIC_KEY
failures=0

fail() {
  local message="$1"
  echo "FAIL: $message" >&2
  failures=$((failures + 1))
}

# Runs the script with every secret set to "made-up", except the one named, which gets the value given.
run_with() {
  local changed="$1" value="$2" name
  local settings=()

  for name in "${unspaced[@]}" "${spaced[@]}" "$optional"; do
    if [[ "$name" == "$changed" ]]; then
      settings+=("$name=$value")
    else
      settings+=("$name=made-up")
    fi
  done

  env "${settings[@]}" "$script" 2>&1
}

expect_failure() {
  local case="$1" changed="$2" value="$3" output
  if output="$(run_with "$changed" "$value")"; then
    fail "$changed $case: expected failure"
  elif [[ "$output" != *"$changed"* ]]; then
    fail "$changed $case: the output does not name the secret"
  elif [[ -n "${value//[[:space:]]/}" && "$output" == *"${value//[[:space:]]/}"* ]]; then
    fail "$changed $case: the output shows the value"
  fi
}

run_with none "" > /dev/null || fail "all set: expected success"
run_with "$optional" "" > /dev/null || fail "no public key: expected success"
expect_failure "inner space" "$optional" "secret value"

for name in "${unspaced[@]}"; do
  expect_failure "empty" "$name" ""
  expect_failure "inner space" "$name" "secret value"
  expect_failure "trailing newline" "$name" $'secret\n'
done

for name in "${spaced[@]}"; do
  run_with "$name" "two words" > /dev/null || fail "$name inner space: expected success"
  expect_failure "empty" "$name" ""
  expect_failure "leading space" "$name" " secret"
  expect_failure "trailing newline" "$name" $'secret\n'
done

[[ "$failures" -eq 0 ]] || exit 1
echo "check-taxbandits-secrets.sh: all tests passed."
```

#### Adapter notes

Not verified:

- Nothing was compiled or run. Expect analyzer fixes (warnings are errors; likely on method length or complexity in the filer).
- Reply shapes taken from vendor docs, not seen: status (`FederalStatus`, `Distribution.PostalStatus`, `OnlineAccessStatus`), list paging (`TotalPages`), delete, consent and postal success and error records. The plan records only some values seen.
- Where a 207 transmit puts its per-record errors. The reader accepts `Form1099Records` as an array or as success and error sets, plus top-level `ErrorRecords`.
- "Not transmitted yet" is matched on the text "not been transmitted" (`Info` or a message), since the postal reply has no code.
- 402, 429, `AUTH-100018` and `CreditsNotSufficient` on 2.0.0 calls (the last two are from the 1.7.3 code).
- Comma-joined `recordIds` for status and delete with more than one id (only the delete doc shows it).
- Tokenization: the endpoint returned 404. Whether the plain text is 9 digits or dashed (I send 9; the doc masks 9 characters, but its sample ciphertext is one byte longer). Whether a create takes the token. With the key set, every Prepare fails as `refused` until TaxBandits enables it.
- ZIP+4 sent as `12345-6789`; unit sent as `Address2`; suffixes other than `Jr.`; payer phone format.
- The field allow list holds the names we send. Which names TaxBandits puts in `Errors.Name` was not seen; an unlisted one is dropped and only the code is kept.
- A delete answered "gone" reads the list; if the list cannot be read the result is Unknown.
- An empty `form1099/list` is 404 `C00-000007` (sandbox, 2026-12-16); handled. Not checked: whether the list shows deleted records.
- ACA may or may not take the AppHost's payer names with spaces as secret values; I expect it does.

Problems and choices to check:

- `ACCEPTED_WITH_ERRORS` and `YET_TO_RETRANSMIT` map to Unrecognized: the row stays Filed and staff are alerted once. The IRS did accept the first, so you may want its own status later.
- `SENT_TO_AGENCY` maps to Transmitted. `PDF_VIEWED` maps to EmailSent.
- `TaxBanditsHosts` gains a third argument, so `TaxBanditsServer` and `TaxBanditsHostsTests` will not compile until updated. The server needs `/v2.0.0/` routes and `ApiRequests` must include them.
- The five payer secrets are required at deploy, though the API treats them as optional. The product owner must add them to both GitHub environments before the next deploy of any workflow, hotfix included. The public key is a GitHub variable, not a secret.
- Handlers: `CreateAsync` can return per-return refusals (hash changed, no token) together with a whole-call outcome other than Completed. Apply the refusals first, then treat the rest by outcome.
- Handlers: a status or delete call of more than 50 records is split. A later chunk's failure shows as Unknown for those returns, under a Completed outcome.
- Not in this file: `TinSsnReader`'s batch read, `SsnSecretAccessTests` (add `TaxBanditsReturnFiler`), `PiiVaultAccessTests` (five new secret names), `TaxBanditsSettingsFactory` (six new values), `TaxBanditsHarness` (settings keys, `FilingClient` handler for the lost-reply test). Local user secrets need the five `TaxBandits:Payer*` values.

### Endpoint and handler code

Not compiled. `TR/` is `src/Neba.Api/Features/TaxReporting/`.

#### Permission and seeder

##### src/Neba.Api.Contracts/Security/Permission.cs (add to the Tax region)

```csharp
    /// <summary>
    /// Permission to prepare, send, discard, mail and mark 1099 returns. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions FileTaxReturns = new("Tax.File", "File Tax Returns");
```

##### src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs (both `[Roles.Webmaster]` and `[Roles.Manager]`)

```csharp
            Permissions.ViewTaxReadiness,
            Permissions.VerifyTin,
            Permissions.FileTaxReturns,
```

#### Contracts

`Neba.Api.Contracts/TaxReporting/`. The value classes are in the domain draft, plus the two below.

##### src/Neba.Api.Contracts/TaxReporting/MailingCheckValues.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Whether a bowler's mail can be trusted to reach them.</summary>
public static class MailingCheckValues
{
    /// <summary>Checked.</summary>
    public const string Verified = "verified";

    /// <summary>Not checked.</summary>
    public const string Unverified = "unverified";

    /// <summary>Marked as impossible to check.</summary>
    public const string CannotBeVerified = "cannotBeVerified";

    /// <summary>Nothing on file.</summary>
    public const string Missing = "missing";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Verified, Unverified, CannotBeVerified, Missing];
}
```

##### src/Neba.Api.Contracts/TaxReporting/TaxFilingFailureValues.cs (add, and append to `All`)

```csharp
    /// <summary>A draft changed after File was pressed. Nothing was sent.</summary>
    public const string OutOfDate = "outOfDate";
```

##### src/Neba.Api.Contracts/TaxReporting/GetFilingReview/FilingReviewResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>Everything the filing page shows for one form and year.</summary>
public sealed record FilingReviewResponse
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int TaxYear { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>Last day to send for mailed copies, 10:00 AM Eastern.</summary>
    /// <example>2027-01-31</example>
    public required DateOnly SendBy { get; init; }

    /// <summary>The IRS filing deadline.</summary>
    /// <example>2027-03-31</example>
    public required DateOnly IrsDeadline { get; init; }

    /// <summary>The day mail is ordered for bowlers who have not consented.</summary>
    /// <example>2027-01-25</example>
    public required DateOnly AutomaticMailOn { get; init; }

    /// <summary>Whether the year is ready to file.</summary>
    /// <example>true</example>
    public required bool IsReady { get; init; }

    /// <summary>Whether the calendar allows Prepare today.</summary>
    /// <example>true</example>
    public required bool IsPrepareOpen { get; init; }

    /// <summary>Bowlers Prepare would take.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingCandidateResponse> Candidates { get; init; }

    /// <summary>Bowlers who cannot be prepared.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingCandidateResponse> Blocked { get; init; }

    /// <summary>Bowlers at or over the threshold who are left out.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<LeftOutBowlerResponse> LeftOut { get; init; }

    /// <summary>Each bowler's latest return.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<FilingReturnResponse> Returns { get; init; }

    /// <summary>The newest Prepare or File for this form and year, in any state.</summary>
    /// <example>null</example>
    public LatestFilingResponse? LatestFiling { get; init; }
}

/// <summary>The newest Prepare or File.</summary>
public sealed record LatestFilingResponse
{
    /// <summary>The filing.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>What was asked.</summary>
    /// <example>file</example>
    public required string Kind { get; init; }

    /// <summary>How far it has got.</summary>
    /// <example>failed</example>
    public required string State { get; init; }

    /// <summary>Why it failed.</summary>
    /// <example>noCredit</example>
    public string? FailureCode { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/GetFilingReview/FilingCandidateResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler with no live return.</summary>
public sealed record FilingCandidateResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>Tournament prize money.</summary>
    /// <example>2100.00</example>
    public required decimal TournamentPrizeMoney { get; init; }

    /// <summary>Series payouts.</summary>
    /// <example>400.00</example>
    public required decimal SeriesPayouts { get; init; }

    /// <summary>The amount to report.</summary>
    /// <example>2500.00</example>
    public required decimal TotalAmount { get; init; }

    /// <summary>Where the name and SSN check stands.</summary>
    /// <example>verified</example>
    public required string TinStatus { get; init; }

    /// <summary>Whether mail can be trusted to reach them.</summary>
    /// <example>verified</example>
    public required string MailingCheck { get; init; }

    /// <summary>How they would get their copy.</summary>
    /// <example>onlineAccess</example>
    public required string Delivery { get; init; }

    /// <summary>Whether Prepare needs a reason for this bowler.</summary>
    /// <example>false</example>
    public required bool NeedsReason { get; init; }

    /// <summary>Whether to ask staff to verify first.</summary>
    /// <example>false</example>
    public required bool VerifyFirst { get; init; }

    /// <summary>Why they cannot be prepared. Empty when they can.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<string> BlockReasons { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/GetFilingReview/LeftOutBowlerResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler left out of filing.</summary>
public sealed record LeftOutBowlerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000002</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Jones, Lee</example>
    public required string BowlerName { get; init; }

    /// <summary>What they earned.</summary>
    /// <example>2500.00</example>
    public required decimal TotalAmount { get; init; }

    /// <summary>Why they are left out.</summary>
    /// <example>["outsideUnitedStates"]</example>
    public required IReadOnlyCollection<string> LeftOutReasons { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/GetFilingReview/FilingReturnResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler's latest return.</summary>
public sealed record FilingReturnResponse
{
    /// <summary>The return.</summary>
    /// <example>01000000000000000000000003</example>
    public required string ReturnId { get; init; }

    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>The return's status.</summary>
    /// <example>filed</example>
    public required string Status { get; init; }

    /// <summary>The amount on the return.</summary>
    /// <example>2500.00</example>
    public required decimal TotalAmount { get; init; }

    /// <summary>How the bowler gets their copy.</summary>
    /// <example>onlineAccess</example>
    public required string Delivery { get; init; }

    /// <summary>Where the online copy stands.</summary>
    /// <example>emailSent</example>
    public string? OnlineAccessStatus { get; init; }

    /// <summary>Whether they agreed to get it online.</summary>
    /// <example>notYetConsented</example>
    public string? ConsentStatus { get; init; }

    /// <summary>Where the mailed copy stands.</summary>
    /// <example>initiated</example>
    public string? MailedCopyStatus { get; init; }

    /// <summary>When a mailed copy was ordered.</summary>
    /// <example>2027-01-25T14:00:00+00:00</example>
    public DateTimeOffset? MailOrderedAtUtc { get; init; }

    /// <summary>A draft that File would refuse.</summary>
    /// <example>false</example>
    public required bool IsOutOfDate { get; init; }

    /// <summary>What changed since the draft was made.</summary>
    /// <example>["amount"]</example>
    public required IReadOnlyCollection<string> OutOfDateReasons { get; init; }

    /// <summary>Earnings now. Set when the draft or sent return no longer matches them.</summary>
    /// <example>2750.00</example>
    public decimal? CurrentTotalAmount { get; init; }

    /// <summary>Tournament prize money now, with <see cref="CurrentTotalAmount"/>.</summary>
    /// <example>2250.00</example>
    public decimal? CurrentTournamentPrizeMoney { get; init; }

    /// <summary>Series payouts now, with <see cref="CurrentTotalAmount"/>.</summary>
    /// <example>500.00</example>
    public decimal? CurrentSeriesPayouts { get; init; }

    /// <summary>When a mailed copy was last asked for, confirmed or not.</summary>
    /// <example>2027-01-25T14:00:00+00:00</example>
    public DateTimeOffset? MailRequestedAtUtc { get; init; }

    /// <summary>Earnings changed after the return was sent.</summary>
    /// <example>false</example>
    public required bool NeedsCorrection { get; init; }

    /// <summary>Whether the draft can be discarded.</summary>
    /// <example>false</example>
    public required bool CanDiscard { get; init; }

    /// <summary>Whether to offer "Mail a copy".</summary>
    /// <example>true</example>
    public required bool CanOrderMail { get; init; }

    /// <summary>TaxBandits' error code.</summary>
    /// <example>R00-000024</example>
    public string? ErrorCode { get; init; }

    /// <summary>The field TaxBandits named.</summary>
    /// <example>FirstNm</example>
    public string? ErrorField { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/GetTaxReturnCounts/TaxReturnCountsResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;

/// <summary>Returns that need attention.</summary>
public sealed record TaxReturnCountsResponse
{
    /// <summary>Rejected by the IRS.</summary>
    /// <example>0</example>
    public required int RejectedCount { get; init; }

    /// <summary>Refused by TaxBandits.</summary>
    /// <example>1</example>
    public required int ErrorCount { get; init; }

    /// <summary>Earnings changed after filing.</summary>
    /// <example>0</example>
    public required int ChangedCount { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/PrepareTaxReturns/ (three files)

```csharp
namespace Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

/// <summary>Prepares drafts for a form and year.</summary>
public sealed record PrepareTaxReturnsRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>What staff entered.</summary>
    /// <example>{ "overrideReasons": [] }</example>
    public required PrepareTaxReturnsInput Preparation { get; init; }
}

/// <summary>What staff entered before preparing.</summary>
public sealed record PrepareTaxReturnsInput
{
    /// <summary>One reason for each bowler whose mail is not verified.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<OverrideReasonInput> OverrideReasons { get; init; }
}

/// <summary>Why a bowler is filed without a verified location.</summary>
public sealed record OverrideReasonInput
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>Why.</summary>
    /// <example>Confirmed by phone.</example>
    [PrivateData]
    public required string Reason { get; init; }
}
```

```csharp
/// <summary>The queued preparation.</summary>
public sealed record PrepareTaxReturnsResponse
{
    /// <summary>The filing to watch.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>How many drafts are being created.</summary>
    /// <example>30</example>
    public required int ReturnCount { get; init; }
}
```

(`using Neba.Api.Contracts.Compliance;` for `[PrivateData]`.)

##### src/Neba.Api.Contracts/TaxReporting/FileTaxReturns/ (two files)

```csharp
namespace Neba.Api.Contracts.TaxReporting.FileTaxReturns;

/// <summary>Sends the drafts of a form and year. Cannot be undone.</summary>
public sealed record FileTaxReturnsRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>What staff confirmed.</summary>
    /// <example>{ "expectedCount": 30 }</example>
    public required FileTaxReturnsInput Transmission { get; init; }
}

/// <summary>What staff confirmed.</summary>
public sealed record FileTaxReturnsInput
{
    /// <summary>The number of drafts staff typed.</summary>
    /// <example>30</example>
    public required int ExpectedCount { get; init; }
}

/// <summary>The queued send.</summary>
public sealed record FileTaxReturnsResponse
{
    /// <summary>The filing to watch.</summary>
    /// <example>01000000000000000000000005</example>
    public required string FilingId { get; init; }
}
```

##### src/Neba.Api.Contracts/TaxReporting/GetTaxFiling/TaxFilingResponse.cs

```csharp
namespace Neba.Api.Contracts.TaxReporting.GetTaxFiling;

/// <summary>A filing action and its results.</summary>
public sealed record TaxFilingResponse
{
    /// <summary>The filing.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>What was asked.</summary>
    /// <example>prepare</example>
    public required string Kind { get; init; }

    /// <summary>How far it has got.</summary>
    /// <example>completed</example>
    public required string State { get; init; }

    /// <summary>Why it failed.</summary>
    /// <example>noCredit</example>
    public string? FailureCode { get; init; }

    /// <summary>How many returns it covers.</summary>
    /// <example>30</example>
    public required int ReturnCount { get; init; }

    /// <summary>Each return it covers.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<TaxFilingResultResponse> Returns { get; init; }
}

/// <summary>One return in a filing.</summary>
public sealed record TaxFilingResultResponse
{
    /// <summary>The return.</summary>
    /// <example>01000000000000000000000003</example>
    public required string ReturnId { get; init; }

    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>The return's status.</summary>
    /// <example>prepared</example>
    public required string Status { get; init; }

    /// <summary>TaxBandits' error code.</summary>
    /// <example>R00-000024</example>
    public string? ErrorCode { get; init; }

    /// <summary>The field TaxBandits named.</summary>
    /// <example>FirstNm</example>
    public string? ErrorField { get; init; }
}
```

#### Refit methods

##### src/Neba.Api.Contracts/TaxReporting/ITaxReportingApi.cs (add, with the usings)

```csharp
    /// <summary>Everything the filing page shows.</summary>
    [Get("/tax-years/{year}/forms/{form}/returns")]
    Task<IApiResponse<FilingReviewResponse>> GetFilingReviewAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Returns that need attention, numbers only.</summary>
    [Get("/tax-years/{year}/forms/{form}/returns/counts")]
    Task<IApiResponse<TaxReturnCountsResponse>> GetTaxReturnCountsAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Prepares drafts. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-years/{year}/forms/{form}/returns")]
    Task<IApiResponse<PrepareTaxReturnsResponse>> PrepareTaxReturnsAsync(
        int year, string form, PrepareTaxReturnsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends the drafts. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-years/{year}/forms/{form}/transmissions")]
    Task<IApiResponse<FileTaxReturnsResponse>> FileTaxReturnsAsync(
        int year, string form, FileTaxReturnsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Discards every unsent draft. Requires Tax.File and a recent two-factor code.</summary>
    [Delete("/tax-years/{year}/forms/{form}/drafts")]
    Task<IApiResponse> DiscardTaxReturnDraftsAsync(int year, string form, CancellationToken cancellationToken = default);

    /// <summary>Discards one unsent draft. Requires Tax.File and a recent two-factor code.</summary>
    [Delete("/tax-returns/{id}")]
    Task<IApiResponse> DiscardTaxReturnAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>A filing action and its results.</summary>
    [Get("/tax-filings/{id}")]
    Task<IApiResponse<TaxFilingResponse>> GetTaxFilingAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Orders a mailed copy. Requires Tax.File and a recent two-factor code.</summary>
    [Post("/tax-returns/{id}/mailed-copy")]
    Task<IApiResponse> OrderMailedCopyAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Records that a return was corrected in TaxBandits. Requires Tax.File and a recent two-factor code.</summary>
    [Put("/tax-returns/{id}/correction")]
    Task<IApiResponse> MarkTaxReturnCorrectedAsync(string id, CancellationToken cancellationToken = default);
```

#### Endpoint groups and shared rules

##### TR/TaxReturnsEndpointGroup.cs

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxReturnsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxReturnsEndpointGroup()
    {
        VersionSets.CreateApi("TaxReturns", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-returns", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
```

##### TR/TaxFilingsEndpointGroup.cs

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxFilingsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxFilingsEndpointGroup()
    {
        VersionSets.CreateApi("TaxFilings", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-filings", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
```

##### TR/TaxFilingRequestRules.cs

```csharp
using FluentValidation;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFilingRequestRules
{
    // Type parameter names are unique on purpose (FeatureBoundaryTests).
    extension<TFilingRequest>(IRuleBuilder<TFilingRequest, string> rule)
    {
        public IRuleBuilderOptions<TFilingRequest, string> IsTaxForm(string prefix)
            => rule.Must(form => TaxFormValues.All.Contains(form))
                .WithErrorCode($"{prefix}.FormInvalid")
                .WithMessage("The form is not known.");

        public IRuleBuilderOptions<TFilingRequest, string> IsFilingRecordId(string prefix)
            => rule.Must(BowlerIdFormat.IsUlid)
                .WithErrorCode($"{prefix}.IdInvalid")
                .WithMessage("The ID must be a 26-character ULID.");
    }
}
```

##### TR/TaxFilingRequestErrors.cs

```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Refusals that need more than one aggregate to decide.</summary>
internal static class TaxFilingRequestErrors
{
    private const string Prefix = "TaxReporting.Filing.";

    public static readonly Error Busy = Conflict("Busy", "Another filing action is in progress. Try again.");
    public static readonly Error Running = Conflict("Running", "A prepare or send is still running.");
    public static readonly Error NotReady = Conflict("NotReady", "This year is not ready to file.");
    public static readonly Error TooEarly = Conflict("TooEarly", "Returns can be prepared from January 1 after the tax year.");
    public static readonly Error NotConfigured = Conflict("NotConfigured", "The payer details are not configured.");
    public static readonly Error NothingToPrepare = Conflict("NothingToPrepare", "There is no one to prepare.");
    public static readonly Error NoDrafts = Conflict("NoDrafts", "There are no drafts to send.");
    public static readonly Error OutOfDate = Conflict("OutOfDate", "A draft is out of date. Discard it and prepare again.");
    public static readonly Error CountDiffers = Conflict("CountDiffers", "The number of drafts has changed.");
    public static readonly Error NotConfirmed = Conflict("NotConfirmed", "TaxBandits did not confirm the delete. Try again.");
    public static readonly Error AlreadySent = Conflict("AlreadySent", "A draft was already sent from TaxBandits. It was not deleted.");
    public static readonly Error ConcurrentChange = Conflict("ConcurrentChange", "The record changed. Try again.");
    public static readonly Error MailNotYetAllowed = Conflict("MailNotYetAllowed", "TaxBandits cannot mail this yet. Try again later.");
    public static readonly Error MailNoCredit = Conflict("MailNoCredit", "Add TaxBandits credit and try again.");
    public static readonly Error MailNotSent = Conflict("MailNotSent", "The order was not placed. Try again.");

    public static Error UnknownBowler(BowlerId bowlerId)
        => Error.Validation(
            Prefix + "UnknownBowler",
            "A reason names a bowler who is not being prepared.",
            new Dictionary<string, object> { ["BowlerId"] = bowlerId.ToString() });

    private static Error Conflict(string name, string description)
        => Error.Conflict(Prefix + name, description);
}
```

##### TR/TaxFilingResultSender.cs

```csharp
using ErrorOr;

namespace Neba.Api.Features.TaxReporting;

// Maps a failed filing command onto 403, 404, 409 or 422. Takes the endpoint's own senders.
internal static class TaxFilingResultSender
{
    public static Task SendAsync(
        IReadOnlyCollection<Error> errors,
        Action<string> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendNotFoundAsync,
        CancellationToken ct)
    {
        var first = errors.First();

        if (first.Type == ErrorType.NotFound)
        {
            return sendNotFoundAsync(ct);
        }

        foreach (var error in errors)
        {
            addError(error.Description);
        }

        var status = first.Type switch
        {
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        return sendErrorsAsync(status, ct);
    }
}
```

#### FilingLock and shared services

##### TR/FilingLock.cs

```csharp
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting;

/// <summary>One lock per form and year. Load tracked rows only after taking it.</summary>
internal sealed class FilingLock(IKeyedLockProvider locks)
{
    public static readonly TimeSpan RequestWait = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan JobWait = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan PollWait = TimeSpan.FromSeconds(5);

    public static string Key(TaxFilingKey key) => $"tax-filing:{key.Form.Name}:{key.TaxYear}";

    public Task<IDisposable?> AcquireAsync(TaxFilingKey key, TimeSpan wait, CancellationToken ct)
        => locks.TryAcquireAsync(Key(key), wait, ct);
}
```

##### TR/TaxFilingSaves.cs

```csharp
using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFilingSaves
{
    extension(AppDbContext db)
    {
        public async Task<ErrorOr<Success>> SaveOrConflictAsync(CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);

                return Result.Success;
            }
            catch (DbUpdateConcurrencyException)
            {
                return TaxFilingRequestErrors.ConcurrentChange;
            }
            catch (UniqueConstraintException)
            {
                return TaxFilingRequestErrors.ConcurrentChange;
            }
        }
    }
}
```

##### TR/FilingCaller.cs and TR/FilingActorReader.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

/// <summary>Who is calling, from the token.</summary>
internal sealed record FilingCaller(Ulid? UserId, string Name)
{
    public override string ToString() => UserId?.ToString() ?? "unknown";
}
```

```csharp
using ErrorOr;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security.Infrastructure.Authorization;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Takes the two-factor time from the stored session, not the token. The endpoint policy judged its age.</summary>
internal sealed class FilingActorReader(IStoredSessionReader sessions)
{
    public async Task<ErrorOr<FilingActor>> ReadAsync(FilingCaller caller, CancellationToken ct)
    {
        if (caller.UserId is not { } userId)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        var stored = await sessions.ReadAsync(userId, ct);

        return stored?.TwoFactorCodeAcceptedAt is { } acceptedAt
            ? new FilingActor(userId.ToString(), caller.Name, acceptedAt)
            : TaxFilingErrors.NotAuthorized;
    }
}
```

##### TR/VendorDraftChecker.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What happened when drafts were removed at the vendor.</summary>
internal sealed record VendorDraftCheck(
    IReadOnlyList<TaxReturn> Removed, IReadOnlyList<TaxReturn> Sent, IReadOnlyList<TaxReturn> Unconfirmed);

/// <summary>
/// The only caller of the vendor delete. The vendor deletes sent returns too, so it asks status first and deletes
/// only what the vendor says is a draft. The caller holds the filing lock and passes only Prepared and Error rows.
/// </summary>
internal sealed class VendorDraftChecker(IInformationReturnFiler filer)
{
    public async Task<VendorDraftCheck> RemoveAsync(IReadOnlyList<TaxReturn> rows, CancellationToken ct)
    {
        // A refused create left nothing at the vendor.
        List<TaxReturn> removed = [.. rows.Where(row => row.CanDiscard && row.RecordId is null)];
        List<TaxReturn> sent = [];
        List<TaxReturn> unconfirmed = [];

        foreach (var submission in rows.Where(row => row.CanDiscard && row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var status = await filer.GetStatusAsync(submission.Key, ToVendor(submission), ct);
            List<TaxReturn> drafts = [];
            List<TaxReturn> saidGone = [];

            foreach (var row in submission)
            {
                var result = status.Outcome == FilerCallOutcome.Completed ? status.For(row.Id) : null;

                if (result is not { Outcome: FilerReturnOutcome.Done, Value: { } value })
                {
                    unconfirmed.Add(row);
                }
                else if (value.Filing == VendorFilingStatus.Draft)
                {
                    drafts.Add(row);
                }
                else if (value.Filing == VendorFilingStatus.Deleted)
                {
                    // Still put through delete, which counts it gone only once the list agrees.
                    saidGone.Add(row);
                }
                else if (value.Filing is VendorFilingStatus.Transmitted
                         or VendorFilingStatus.Accepted or VendorFilingStatus.Rejected)
                {
                    sent.Add(row);
                }
                else
                {
                    unconfirmed.Add(row);
                }
            }

            // A record said to be gone goes alone: a call naming one can be refused as a whole.
            foreach (var call in saidGone.Select(row => new List<TaxReturn> { row }).Prepend(drafts))
            {
                // Never call delete with no record ids: that could mean the whole submission.
                if (call.Count == 0)
                {
                    continue;
                }

                var reply = await filer.DeleteAsync(
                    call[0].Form, call[0].TaxYear, submission.Key, ToVendor(call), ct);

                foreach (var row in call)
                {
                    var done = reply.Outcome == FilerCallOutcome.Completed
                        && reply.For(row.Id).Outcome == FilerReturnOutcome.Done;

                    (done ? removed : unconfirmed).Add(row);
                }
            }
        }

        return new VendorDraftCheck(removed, sent, unconfirmed);
    }

    private static List<VendorReturn> ToVendor(IEnumerable<TaxReturn> rows)
        => [.. rows.Select(row => new VendorReturn(row.Id, row.RecordId!))];
}
```

##### TR/DraftDiscarder.cs

```csharp
using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Discard for one draft or all of them. The caller holds the filing lock.</summary>
internal sealed class DraftDiscarder(
    AppDbContext db,
    VendorDraftChecker checker,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
{
    public async Task<ErrorOr<Deleted>> DiscardAsync(
        TaxFilingKey key, IReadOnlyList<TaxReturn> rows, FilingActor actor, CancellationToken ct)
    {
        var check = await checker.RemoveAsync(rows, ct);
        var now = clock.GetUtcNow();

        foreach (var row in check.Sent)
        {
            var marked = row.MarkSentOutside(now);
            if (marked.IsError)
            {
                return marked.Errors;
            }
        }

        TaxFiling? filing = null;

        if (check.Removed.Count > 0)
        {
            var created = TaxFiling.Create(
                TaxFilingKind.Discard, key.Form, key.TaxYear, actor,
                check.Removed.Count, check.Removed.Sum(row => row.Amounts.Total), now);

            if (created.IsError)
            {
                return created.Errors;
            }

            filing = created.Value;

            // Runs inside the request, and staff see the result, so nothing is owed an alert.
            filing.Start(now);
            filing.Complete(now);
            filing.MarkAlerted(now);
            db.TaxFilings.Add(filing);

            foreach (var row in check.Removed)
            {
                var discarded = row.Discard(filing, now);
                if (discarded.IsError)
                {
                    return discarded.Errors;
                }
            }
        }

        // The vendor has already acted, so a closed browser must not lose this.
        var saved = await db.SaveOrConflictAsync(CancellationToken.None);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        if (filing is not null)
        {
            await audit.RecordFilingAsync(filing, CancellationToken.None);
        }

        if (check.Sent.Count > 0)
        {
            // The job sends the "found sent" alert and follows the status.
            scheduler.ScheduleStatusFollowUps();

            return TaxFilingRequestErrors.AlreadySent;
        }

        return check.Unconfirmed.Count > 0 ? TaxFilingRequestErrors.NotConfirmed : Result.Deleted;
    }
}
```

##### TR/MailOrderer.cs

```csharp
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What a mail order did. <see cref="Ordered"/> and <see cref="Refused"/> hold rows of this call only.</summary>
internal sealed record MailOrderResult(
    FilerCallOutcome Outcome,
    IReadOnlyList<TaxReturn> Ordered,
    IReadOnlyList<TaxReturn> NotYetAllowed,
    IReadOnlyList<TaxReturn> Refused,
    IReadOnlyList<TaxReturn> Unknown);

/// <summary>Consent refresh and mail orders, for the button and the jobs. The caller holds the filing lock.</summary>
internal sealed class MailOrderer(AppDbContext db, IInformationReturnFiler filer, TimeProvider clock)
{
    /// <summary>Updates the tracked rows. The caller saves. A failed call changes nothing.</summary>
    public async Task RefreshConsentAsync(IReadOnlyList<TaxReturn> rows, CancellationToken ct)
    {
        foreach (var submission in rows.Where(row => row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var reply = await filer.GetConsentAsync(
                submission.Key, [.. submission.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                continue;
            }

            foreach (var row in submission)
            {
                if (reply.For(row.Id) is { Outcome: FilerReturnOutcome.Done, Value: { } value })
                {
                    row.RecordOnlineAccess(value.OnlineAccess, value.Consent, clock.GetUtcNow());
                }
            }
        }
    }

    /// <summary>
    /// Orders mail for rows that already passed <see cref="TaxReturn.RequestMail"/>. Saves that intent, calls once, and
    /// saves the answer. A row in <paramref name="wasUnclear"/> keeps its marker unless this order succeeds: the
    /// earlier one may have gone through.
    /// </summary>
    public async Task<MailOrderResult?> SendAsync(
        IReadOnlyList<TaxReturn> requested, IReadOnlySet<TaxReturnId> wasUnclear, CancellationToken ct)
    {
        if ((await db.SaveOrConflictAsync(ct)).IsError)
        {
            return null;
        }

        var reply = await filer.OrderMailAsync(
            [.. requested.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

        List<TaxReturn> ordered = [];
        List<TaxReturn> notYet = [];
        List<TaxReturn> refused = [];
        List<TaxReturn> unknown = [];

        foreach (var row in requested)
        {
            if (reply.Outcome == FilerCallOutcome.Unknown)
            {
                unknown.Add(row);
                continue;
            }

            var outcome = reply.Outcome == FilerCallOutcome.Completed ? reply.For(row.Id).Outcome : FilerReturnOutcome.Refused;

            switch (outcome)
            {
                case FilerReturnOutcome.Done:
                    row.ConfirmMailOrdered(clock.GetUtcNow());
                    ordered.Add(row);
                    continue;
                case FilerReturnOutcome.NotYetAllowed:
                    notYet.Add(row);
                    break;
                case FilerReturnOutcome.Refused:
                    refused.Add(row);
                    break;
                default:
                    unknown.Add(row);
                    continue;
            }

            if (!wasUnclear.Contains(row.Id))
            {
                row.ClearMailRequest();
            }
        }

        // The vendor has answered. A conflict here leaves the marker set, which is the safe side.
        await db.SaveOrConflictAsync(CancellationToken.None);

        return new MailOrderResult(reply.Outcome, ordered, notYet, refused, unknown);
    }
}
```

#### Use case: GetFilingReview

##### TR/GetFilingReview/GetFilingReviewRequest.cs, validator and query

```csharp
using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record GetFilingReviewRequest
{
    public int Year { get; init; }

    public string Form { get; init; } = string.Empty;
}

internal sealed class GetFilingReviewRequestValidator
    : Validator<GetFilingReviewRequest>
{
    public GetFilingReviewRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetFilingReviewRequest");
        RuleFor(r => r.Form).IsTaxForm("GetFilingReviewRequest");
    }
}
```

```csharp
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record GetFilingReviewQuery(TaxForm Form, int TaxYear) : IQuery<FilingReviewDto>;
```

##### TR/GetFilingReview/FilingReviewDto.cs

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record FilingReviewDto
{
    public required bool IsReady { get; init; }
    public required bool IsPrepareOpen { get; init; }
    public required IReadOnlyCollection<CandidateDto> Candidates { get; init; }
    public required IReadOnlyCollection<CandidateDto> Blocked { get; init; }
    public required IReadOnlyCollection<LeftOutDto> LeftOut { get; init; }
    public required IReadOnlyCollection<ReturnDto> Returns { get; init; }
    public LatestFilingDto? LatestFiling { get; init; }
}

internal sealed record LatestFilingDto(TaxFilingId Id, string Kind, string State, string? FailureCode);

internal sealed record CandidateDto
{
    public required BowlerId BowlerId { get; init; }
    public required string BowlerName { get; init; }
    public required decimal TournamentPrizeMoney { get; init; }
    public required decimal SeriesPayouts { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string TinStatus { get; init; }
    public required string MailingCheck { get; init; }
    public required string Delivery { get; init; }
    public required bool NeedsReason { get; init; }
    public required bool VerifyFirst { get; init; }
    public required IReadOnlyCollection<string> BlockReasons { get; init; }
}

internal sealed record LeftOutDto(
    BowlerId BowlerId, string BowlerName, decimal TotalAmount, IReadOnlyCollection<string> LeftOutReasons);

internal sealed record ReturnDto
{
    public required TaxReturnId Id { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required string BowlerName { get; init; }
    public required string Status { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string Delivery { get; init; }
    public string? OnlineAccessStatus { get; init; }
    public string? ConsentStatus { get; init; }
    public string? MailedCopyStatus { get; init; }
    public DateTimeOffset? MailOrderedAtUtc { get; init; }
    public required bool IsOutOfDate { get; init; }
    public required IReadOnlyCollection<string> OutOfDateReasons { get; init; }
    public decimal? CurrentTotalAmount { get; init; }
    public decimal? CurrentTournamentPrizeMoney { get; init; }
    public decimal? CurrentSeriesPayouts { get; init; }
    public DateTimeOffset? MailRequestedAtUtc { get; init; }
    public required bool NeedsCorrection { get; init; }
    public required bool CanDiscard { get; init; }
    public required bool CanOrderMail { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorField { get; init; }
}
```

##### TR/GetFilingReview/GetFilingReviewQueryHandler.cs

```csharp
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewQueryHandler(
    AppDbContext db,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    IInformationReturnFiler filer,
    TimeProvider clock)
    : IQueryHandler<GetFilingReviewQuery, FilingReviewDto>
{
    public async Task<FilingReviewDto> HandleAsync(GetFilingReviewQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var readiness = await readinessReader.ReadAsync(query.TaxYear, cancellationToken);
        var rows = await reader.ReadAsync(query.Form, query.TaxYear, cancellationToken);
        var latestFiling = await db.FindLatestFilingAsync(new TaxFilingKey(query.Form, query.TaxYear), cancellationToken);

        var ordered = rows
            .OrderByDescending(row => row.Candidate.Earnings.Total)
            .ThenBy(row => row.BowlerName.ToListName(), StringComparer.OrdinalIgnoreCase)
            .ToList();

        var open = ordered
            .Where(row => row.Candidate is { IsAtOrOverThreshold: true, IsLeftOut: false }
                && FilingCandidateRules.IsOpenToPrepare(row.Latest))
            .Select(row => ToCandidate(row, query.TaxYear, now))
            .ToList();

        return new FilingReviewDto
        {
            IsReady = readiness.IsReady,
            IsPrepareOpen = TaxFilingCalendar.CanPrepare(query.TaxYear, now, filer.FilesRealReturns),
            Candidates = [.. open.Where(candidate => candidate.BlockReasons.Count == 0)],
            Blocked = [.. open.Where(candidate => candidate.BlockReasons.Count > 0)],
            LeftOut = [.. ordered
                .Where(row => row.Candidate is { IsAtOrOverThreshold: true, IsLeftOut: true })
                .Select(row => new LeftOutDto(
                    row.Candidate.BowlerId,
                    row.BowlerName.ToListName(),
                    row.Candidate.Earnings.Total,
                    [.. row.LeftOutReasons.Select(reason => reason.Name)]))],
            Returns = [.. ordered
                .Where(row => row.Latest is not null && row.Latest.Status != TaxReturnStatus.Discarded)
                .Select(row => ToReturn(row, row.Latest!, now))],
            LatestFiling = latestFiling is null
                ? null
                : new LatestFilingDto(
                    latestFiling.Id, latestFiling.Kind.Name, latestFiling.State.Name, latestFiling.FailureCode?.Name),
        };
    }

    private static CandidateDto ToCandidate(FilingCandidateRow row, int taxYear, DateTimeOffset now)
    {
        var candidate = row.Candidate;
        var delivery = DeliveryMethod.For(candidate.Email is not null, taxYear, now);

        return new CandidateDto
        {
            BowlerId = candidate.BowlerId,
            BowlerName = row.BowlerName.ToListName(),
            TournamentPrizeMoney = candidate.Earnings.TournamentPrizeMoney,
            SeriesPayouts = candidate.Earnings.SeriesPayouts,
            TotalAmount = candidate.Earnings.Total,
            // A changed pair is no longer what was verified.
            TinStatus = candidate.TinPairChanged ? Domain.TinStatus.Unverified.Name : candidate.TinStatus.Name,
            MailingCheck = candidate switch
            {
                { Address: null } => MailingCheckValues.Missing,
                { Address.Coordinates: not null } => MailingCheckValues.Verified,
                { AddressCannotBeVerified: true } => MailingCheckValues.CannotBeVerified,
                _ => MailingCheckValues.Unverified,
            },
            Delivery = delivery.Name,
            NeedsReason = FilingCandidateRules.NeedsAddressReason(candidate),
            VerifyFirst = FilingCandidateRules.AsksToVerifyFirst(candidate, delivery),
            BlockReasons = [.. FilingCandidateRules.BlockReasons(candidate).Select(reason => reason.Name)],
        };
    }

    private static ReturnDto ToReturn(FilingCandidateRow row, TaxReturn latest, DateTimeOffset now)
    {
        var staleReasons = latest.Status == TaxReturnStatus.Prepared
            ? FilingCandidateRules.StaleReasons(latest, row.Candidate)
            : [];
        var amountDiffers = latest.NeedsCorrection || staleReasons.Contains(StaleDraftReason.Amount);
        var earnings = row.Candidate.Earnings;

        return new()
        {
            Id = latest.Id,
            BowlerId = latest.BowlerId,
            BowlerName = row.BowlerName.ToListName(),
            Status = latest.Status.Name,
            TotalAmount = latest.Amounts.Total,
            Delivery = latest.DeliveryMethod.Name,
            OnlineAccessStatus = latest.OnlineAccessStatus?.Name,
            ConsentStatus = latest.ConsentStatus?.Name,
            MailedCopyStatus = latest.MailingStatus?.Name,
            MailOrderedAtUtc = latest.MailOrderedAtUtc,
            IsOutOfDate = staleReasons.Count > 0,
            OutOfDateReasons = [.. staleReasons.Select(reason => reason.Name)],
            CurrentTotalAmount = amountDiffers ? earnings.Total : null,
            CurrentTournamentPrizeMoney = amountDiffers ? earnings.TournamentPrizeMoney : null,
            CurrentSeriesPayouts = amountDiffers ? earnings.SeriesPayouts : null,
            MailRequestedAtUtc = latest.MailRequestedAtUtc,
            NeedsCorrection = latest.NeedsCorrection,
            CanDiscard = latest.CanDiscard,
            CanOrderMail = latest.NeedsMail
                && (latest.MailRequestedAtUtc is null || now - latest.MailRequestedAtUtc >= TaxReturn.MailResultWait),
            ErrorCode = latest.ErrorCode,
            ErrorField = latest.ErrorField,
        };
    }
}
```

##### TR/GetFilingReview/GetFilingReviewEndpoint.cs

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewEndpoint(IQueryHandler<GetFilingReviewQuery, FilingReviewDto> queryHandler)
    : Endpoint<GetFilingReviewRequest, FilingReviewResponse>
{
    public override void Configure()
    {
        Get("{year}/forms/{form}/returns");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetFilingReviewRequest>>();

        Description(description => description
            .WithName("GetFilingReview")
            .WithTags("Admin")
            .Produces<FilingReviewResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetFilingReviewRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetFilingReviewQuery(TaxForm.FromName(req.Form), req.Year), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new FilingReviewResponse
        {
            TaxYear = req.Year,
            Form = req.Form,
            SendBy = TaxFilingCalendar.SendBy(req.Year),
            IrsDeadline = TaxFilingCalendar.IrsDeadline(req.Year),
            AutomaticMailOn = TaxFilingCalendar.AutomaticMailOn(req.Year),
            IsReady = dto.IsReady,
            IsPrepareOpen = dto.IsPrepareOpen,
            Candidates = [.. dto.Candidates.Select(ToResponse)],
            Blocked = [.. dto.Blocked.Select(ToResponse)],
            LeftOut = [.. dto.LeftOut.Select(row => new LeftOutBowlerResponse
            {
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                TotalAmount = row.TotalAmount,
                LeftOutReasons = row.LeftOutReasons,
            })],
            Returns = [.. dto.Returns.Select(row => new FilingReturnResponse
            {
                ReturnId = row.Id.Value.ToString(),
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                Status = row.Status,
                TotalAmount = row.TotalAmount,
                Delivery = row.Delivery,
                OnlineAccessStatus = row.OnlineAccessStatus,
                ConsentStatus = row.ConsentStatus,
                MailedCopyStatus = row.MailedCopyStatus,
                MailOrderedAtUtc = row.MailOrderedAtUtc,
                IsOutOfDate = row.IsOutOfDate,
                OutOfDateReasons = row.OutOfDateReasons,
                CurrentTotalAmount = row.CurrentTotalAmount,
                CurrentTournamentPrizeMoney = row.CurrentTournamentPrizeMoney,
                CurrentSeriesPayouts = row.CurrentSeriesPayouts,
                MailRequestedAtUtc = row.MailRequestedAtUtc,
                NeedsCorrection = row.NeedsCorrection,
                CanDiscard = row.CanDiscard,
                CanOrderMail = row.CanOrderMail,
                ErrorCode = row.ErrorCode,
                ErrorField = row.ErrorField,
            })],
            LatestFiling = dto.LatestFiling is { } latest
                ? new LatestFilingResponse
                {
                    FilingId = latest.Id.Value.ToString(),
                    Kind = latest.Kind,
                    State = latest.State,
                    FailureCode = latest.FailureCode,
                }
                : null,
        }, ct);
    }

    private static FilingCandidateResponse ToResponse(CandidateDto row)
        => new()
        {
            BowlerId = row.BowlerId.Value.ToString(),
            BowlerName = row.BowlerName,
            TournamentPrizeMoney = row.TournamentPrizeMoney,
            SeriesPayouts = row.SeriesPayouts,
            TotalAmount = row.TotalAmount,
            TinStatus = row.TinStatus,
            MailingCheck = row.MailingCheck,
            Delivery = row.Delivery,
            NeedsReason = row.NeedsReason,
            VerifyFirst = row.VerifyFirst,
            BlockReasons = row.BlockReasons,
        };
}
```

##### TR/GetFilingReview/GetFilingReviewSummary.cs

```csharp
using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewSummary
    : Summary<GetFilingReviewEndpoint>
{
    public GetFilingReviewSummary()
    {
        Summary = "Gets the filing review for a form and year.";
        Description = "Who can be prepared, who is blocked or left out, and each return. Requires Tax.ViewReadiness.";
        Response(200, "The review.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
    }
}
```

#### Use case: GetTaxReturnCounts

##### TR/GetTaxReturnCounts/ (request, validator, query, DTO, handler)

```csharp
using FastEndpoints;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed record GetTaxReturnCountsRequest
{
    public int Year { get; init; }

    public string Form { get; init; } = string.Empty;
}

internal sealed class GetTaxReturnCountsRequestValidator
    : Validator<GetTaxReturnCountsRequest>
{
    public GetTaxReturnCountsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxReturnCountsRequest");
        RuleFor(r => r.Form).IsTaxForm("GetTaxReturnCountsRequest");
    }
}

internal sealed record GetTaxReturnCountsQuery(TaxForm Form, int TaxYear) : IQuery<TaxReturnCountsDto>;

internal sealed record TaxReturnCountsDto(int Rejected, int Error, int Changed);

internal sealed class GetTaxReturnCountsQueryHandler(AppDbContext db)
    : IQueryHandler<GetTaxReturnCountsQuery, TaxReturnCountsDto>
{
    public async Task<TaxReturnCountsDto> HandleAsync(GetTaxReturnCountsQuery query, CancellationToken cancellationToken)
    {
        var counts = await db.CountNeedingAttentionAsync(new TaxFilingKey(query.Form, query.TaxYear), cancellationToken);

        return new TaxReturnCountsDto(counts.Rejected, counts.Error, counts.Changed);
    }
}
```

##### TR/GetTaxReturnCounts/GetTaxReturnCountsEndpoint.cs and Summary

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed class GetTaxReturnCountsEndpoint(IQueryHandler<GetTaxReturnCountsQuery, TaxReturnCountsDto> queryHandler)
    : Endpoint<GetTaxReturnCountsRequest, TaxReturnCountsResponse>
{
    public override void Configure()
    {
        Get("{year}/forms/{form}/returns/counts");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxReturnCountsRequest>>();

        Description(description => description
            .WithName("GetTaxReturnCounts")
            .WithTags("Admin")
            .Produces<TaxReturnCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxReturnCountsRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxReturnCountsQuery(TaxForm.FromName(req.Form), req.Year), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxReturnCountsResponse
        {
            RejectedCount = dto.Rejected,
            ErrorCount = dto.Error,
            ChangedCount = dto.Changed,
        }, ct);
    }
}

internal sealed class GetTaxReturnCountsSummary
    : Summary<GetTaxReturnCountsEndpoint>
{
    public GetTaxReturnCountsSummary()
    {
        Summary = "Counts returns that need attention.";
        Description = "Rejected, refused and changed returns. Requires Tax.ViewReadiness.";
        Response(200, "The counts.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
    }
}
```

#### Use case: PrepareTaxReturns

##### TR/PrepareTaxReturns/ (validator, command, DTO)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed class PrepareTaxReturnsRequestValidator
    : Validator<PrepareTaxReturnsRequest>
{
    private const string Prefix = "PrepareTaxReturnsRequest";

    public PrepareTaxReturnsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear(Prefix);
        RuleFor(r => r.Form).IsTaxForm(Prefix);

        RuleFor(r => r.Preparation)
            .NotNull()
            .WithErrorCode($"{Prefix}.PreparationRequired")
            .WithMessage("The preparation is required.");

        When(r => r.Preparation is not null, () =>
        {
            RuleFor(r => r.Preparation.OverrideReasons)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithErrorCode($"{Prefix}.ReasonsRequired")
                .WithMessage("The list of reasons is required.")
                .Must(reasons => reasons.All(reason => reason is not null)
                    && reasons.Select(reason => reason.BowlerId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == reasons.Count)
                .WithErrorCode($"{Prefix}.ReasonsRepeated")
                .WithMessage("Give one reason per bowler.");

            RuleForEach(r => r.Preparation.OverrideReasons).ChildRules(reason =>
            {
                reason.RuleFor(x => x.BowlerId).IsFilingRecordId(Prefix);
                reason.RuleFor(x => x.Reason)
                    .NotEmpty()
                    .WithErrorCode($"{Prefix}.ReasonRequired")
                    .WithMessage("A reason is required.")
                    .MaximumLength(TaxReturn.MaxAddressReasonLength)
                    .WithErrorCode($"{Prefix}.ReasonTooLong")
                    .WithMessage("The reason must be 500 characters or fewer.");
            });
        });
    }
}

internal sealed record PrepareTaxReturnsCommand : ICommand<PreparedFilingDto>
{
    public required TaxForm Form { get; init; }
    public required int TaxYear { get; init; }
    public required IReadOnlyDictionary<BowlerId, string> OverrideReasons { get; init; }
    public required FilingCaller Caller { get; init; }
}

internal sealed record PreparedFilingDto(TaxFilingId FilingId, int ReturnCount);
```

##### TR/PrepareTaxReturns/PrepareTaxReturnsCommandHandler.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class PrepareTaxReturnsCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    VendorDraftChecker draftChecker,
    IInformationReturnFiler filer,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<PrepareTaxReturnsCommand, PreparedFilingDto>
{
    public async Task<ErrorOr<PreparedFilingDto>> HandleAsync(
        PrepareTaxReturnsCommand command, CancellationToken cancellationToken)
    {
        if (!filer.IsPayerConfigured)
        {
            return TaxFilingRequestErrors.NotConfigured;
        }

        if (!TaxFilingCalendar.CanPrepare(command.TaxYear, clock.GetUtcNow(), filer.FilesRealReturns))
        {
            return TaxFilingRequestErrors.TooEarly;
        }

        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var key = new TaxFilingKey(command.Form, command.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        if (!(await readinessReader.ReadAsync(command.TaxYear, cancellationToken)).IsReady)
        {
            return TaxFilingRequestErrors.NotReady;
        }

        var rows = await reader.ReadAsync(command.Form, command.TaxYear, cancellationToken);

        var chosen = rows
            .Where(row => FilingCandidateRules.IsOpenToPrepare(row.Latest))
            .Select(row => (Row: row, Draft: FilingCandidateRules.DraftInput(row.Candidate)))
            .Where(pair => pair.Draft is not null)
            .ToList();

        // All reasons are judged before anything is deleted or saved.
        var chosenIds = chosen.Select(pair => pair.Row.Candidate.BowlerId).ToHashSet();

        foreach (var bowlerId in command.OverrideReasons.Keys.Where(id => !chosenIds.Contains(id)))
        {
            return TaxFilingRequestErrors.UnknownBowler(bowlerId);
        }

        foreach (var (row, _) in chosen)
        {
            var needs = FilingCandidateRules.NeedsAddressReason(row.Candidate);
            var given = command.OverrideReasons.ContainsKey(row.Candidate.BowlerId);

            if (needs != given)
            {
                return needs ? TaxReturnErrors.AddressReasonRequired : TaxReturnErrors.AddressReasonNotWanted;
            }
        }

        if (chosen.Count == 0)
        {
            return TaxFilingRequestErrors.NothingToPrepare;
        }

        // Error rows leave before their replacements are inserted.
        var errorIds = chosen
            .Where(pair => pair.Row.Latest?.Status == TaxReturnStatus.Error)
            .Select(pair => pair.Row.Latest!.Id)
            .ToHashSet();

        var check = new VendorDraftCheck([], [], []);

        if (errorIds.Count > 0)
        {
            var errorRows = (await db.ListDiscardableAsync(key, cancellationToken))
                .Where(row => errorIds.Contains(row.Id))
                .ToList();

            check = await draftChecker.RemoveAsync(errorRows, cancellationToken);

            var kept = check.Sent.Concat(check.Unconfirmed).Select(row => row.BowlerId).ToHashSet();
            chosen = [.. chosen.Where(pair => !kept.Contains(pair.Row.Candidate.BowlerId))];
        }

        var now = clock.GetUtcNow();

        foreach (var sent in check.Sent)
        {
            var marked = sent.MarkSentOutside(now);
            if (marked.IsError)
            {
                return marked.Errors;
            }
        }

        if (chosen.Count == 0)
        {
            var kept = await db.SaveOrConflictAsync(CancellationToken.None);
            scheduler.ScheduleStatusFollowUps();

            return kept.IsError ? kept.Errors : TaxFilingRequestErrors.NothingToPrepare;
        }

        var created = TaxFiling.Create(
            TaxFilingKind.Prepare, command.Form, command.TaxYear, actor.Value,
            chosen.Count, chosen.Sum(pair => pair.Draft!.Amounts.Total), now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;

        List<TaxReturn> returns = [];

        foreach (var (row, draft) in chosen)
        {
            var candidate = row.Candidate;
            var taxReturn = TaxReturn.Create(
                filing,
                candidate.BowlerId,
                draft!,
                DeliveryMethod.For(draft!.Email is not null, command.TaxYear, now),
                !FilingCandidateRules.NeedsAddressReason(candidate),
                command.OverrideReasons.GetValueOrDefault(candidate.BowlerId),
                now);

            if (taxReturn.IsError)
            {
                return taxReturn.Errors;
            }

            returns.Add(taxReturn.Value);
        }

        db.TaxFilings.Add(filing);

        foreach (var row in check.Removed)
        {
            // A removed row whose bowler is no longer chosen is still discarded: the vendor record is gone.
            var discarded = row.Discard(filing, now);
            if (discarded.IsError)
            {
                return discarded.Errors;
            }
        }

        // First save: the filing and the discards. Second: the new rows, so the unique index sees the old ones gone.
        var first = await db.SaveOrConflictAsync(CancellationToken.None);
        if (first.IsError)
        {
            return first.Errors;
        }

        db.TaxReturns.AddRange(returns);

        var second = await db.SaveOrConflictAsync(CancellationToken.None);
        if (second.IsError)
        {
            db.ChangeTracker.Clear();
            var orphan = await db.FindTaxFilingAsync(filing.Id, CancellationToken.None);
            orphan?.Fail(TaxFilingFailure.NotSent, now);
            await db.SaveOrConflictAsync(CancellationToken.None);

            return second.Errors;
        }

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        foreach (var taxReturn in returns.Where(row => row.AddressOverrideReason is not null))
        {
            await audit.RecordWarningOverrideAsync(filing, taxReturn.BowlerId, CancellationToken.None);
        }

        // Watch first: if the enqueue is lost, the refresh job fails the filing.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();
        scheduler.Enqueue(new PrepareTaxReturnsJob(filing.Id));

        return new PreparedFilingDto(filing.Id, returns.Count);
    }
}
```

##### TR/PrepareTaxReturns/PrepareTaxReturnsEndpoint.cs and Summary

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed class PrepareTaxReturnsEndpoint(Messaging.ICommandHandler<PrepareTaxReturnsCommand, PreparedFilingDto> commandHandler)
    : Endpoint<PrepareTaxReturnsRequest, PrepareTaxReturnsResponse>
{
    public override void Configure()
    {
        Post("{year}/forms/{form}/returns");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<PrepareTaxReturnsRequest>>();

        Description(description => description
            .WithName("PrepareTaxReturns")
            .WithTags("Admin")
            .Produces<PrepareTaxReturnsResponse>(StatusCodes.Status202Accepted)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(PrepareTaxReturnsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new PrepareTaxReturnsCommand
        {
            Form = TaxForm.FromName(req.Form),
            TaxYear = req.Year,
            OverrideReasons = req.Preparation.OverrideReasons
                .ToDictionary(reason => new BowlerId(reason.BowlerId), reason => reason.Reason),
            Caller = new FilingCaller(User.CallerUserId, User.CallerDisplayName),
        }, ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResponseAsync(new PrepareTaxReturnsResponse
        {
            FilingId = result.Value.FilingId.Value.ToString(),
            ReturnCount = result.Value.ReturnCount,
        }, StatusCodes.Status202Accepted, ct);
    }
}

internal sealed class PrepareTaxReturnsSummary
    : Summary<PrepareTaxReturnsEndpoint>
{
    public PrepareTaxReturnsSummary()
    {
        Summary = "Prepares drafts for a form and year.";
        Description = "Queues a draft for every unblocked bowler. Requires Tax.File and a two-factor code from the last 15 minutes.";
        ExampleRequest = new PrepareTaxReturnsRequest
        {
            Year = 2026,
            Form = "1099-misc",
            Preparation = new PrepareTaxReturnsInput { OverrideReasons = [] },
        };
        Response(202, "Queued.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Too early, not ready, nothing to prepare, running, busy, or not configured.");
        Response(422, "A reason is missing or unwanted, or names an unknown bowler.");
    }
}
```

#### Use case: FileTaxReturns

##### TR/FileTaxReturns/ (validator, command, DTO, handler)

```csharp
using ErrorOr;

using FastEndpoints;

using FluentValidation;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed class FileTaxReturnsRequestValidator
    : Validator<FileTaxReturnsRequest>
{
    public FileTaxReturnsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("FileTaxReturnsRequest");
        RuleFor(r => r.Form).IsTaxForm("FileTaxReturnsRequest");

        RuleFor(r => r.Transmission)
            .NotNull()
            .WithErrorCode("FileTaxReturnsRequest.TransmissionRequired")
            .WithMessage("The transmission is required.");

        When(r => r.Transmission is not null, ()
            => RuleFor(r => r.Transmission.ExpectedCount)
                .GreaterThan(0)
                .WithErrorCode("FileTaxReturnsRequest.ExpectedCountInvalid")
                .WithMessage("The count must be more than zero."));
    }
}

internal sealed record FileTaxReturnsCommand(TaxForm Form, int TaxYear, int ExpectedCount, FilingCaller Caller)
    : ICommand<QueuedFilingDto>;

internal sealed record QueuedFilingDto(TaxFilingId FilingId);

internal sealed class FileTaxReturnsCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<FileTaxReturnsCommand, QueuedFilingDto>
{
    public async Task<ErrorOr<QueuedFilingDto>> HandleAsync(FileTaxReturnsCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var key = new TaxFilingKey(command.Form, command.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        if (!(await readinessReader.ReadAsync(command.TaxYear, cancellationToken)).IsReady)
        {
            return TaxFilingRequestErrors.NotReady;
        }

        var drafts = await db.ListDraftsAsync(key, cancellationToken);

        if (drafts.Count == 0)
        {
            return TaxFilingRequestErrors.NoDrafts;
        }

        var rows = (await reader.ReadAsync(
                command.Form, command.TaxYear, [.. drafts.Select(draft => draft.BowlerId)], cancellationToken))
            .ToDictionary(row => row.Candidate.BowlerId);

        if (drafts.Exists(draft => !rows.TryGetValue(draft.BowlerId, out var row)
                || FilingCandidateRules.IsDraftStale(draft, row.Candidate)))
        {
            return TaxFilingRequestErrors.OutOfDate;
        }

        if (drafts.Count != command.ExpectedCount)
        {
            return TaxFilingRequestErrors.CountDiffers;
        }

        var now = clock.GetUtcNow();
        var created = TaxFiling.Create(
            TaxFilingKind.File, command.Form, command.TaxYear, actor.Value,
            drafts.Count, drafts.Sum(draft => draft.Amounts.Total), now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;
        db.TaxFilings.Add(filing);

        foreach (var draft in drafts)
        {
            var stamped = draft.StampForFiling(filing);
            if (stamped.IsError)
            {
                return stamped.Errors;
            }
        }

        var saved = await db.SaveOrConflictAsync(cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();
        scheduler.Enqueue(new FileTaxReturnsJob(filing.Id));

        return new QueuedFilingDto(filing.Id);
    }
}
```

##### TR/FileTaxReturns/FileTaxReturnsEndpoint.cs and Summary

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed class FileTaxReturnsEndpoint(Messaging.ICommandHandler<FileTaxReturnsCommand, QueuedFilingDto> commandHandler)
    : Endpoint<FileTaxReturnsRequest, FileTaxReturnsResponse>
{
    public override void Configure()
    {
        Post("{year}/forms/{form}/transmissions");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<FileTaxReturnsRequest>>();

        Description(description => description
            .WithName("FileTaxReturns")
            .WithTags("Admin")
            .Produces<FileTaxReturnsResponse>(StatusCodes.Status202Accepted)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(FileTaxReturnsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new FileTaxReturnsCommand(
            TaxForm.FromName(req.Form),
            req.Year,
            req.Transmission.ExpectedCount,
            new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResponseAsync(
            new FileTaxReturnsResponse { FilingId = result.Value.FilingId.Value.ToString() },
            StatusCodes.Status202Accepted, ct);
    }
}

internal sealed class FileTaxReturnsSummary
    : Summary<FileTaxReturnsEndpoint>
{
    public FileTaxReturnsSummary()
    {
        Summary = "Sends the drafts of a form and year.";
        Description = "Queues the send, which cannot be undone. Requires Tax.File and a two-factor code from the last 15 minutes.";
        ExampleRequest = new FileTaxReturnsRequest
        {
            Year = 2026,
            Form = "1099-misc",
            Transmission = new FileTaxReturnsInput { ExpectedCount = 30 },
        };
        Response(202, "Queued.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "No drafts, out of date, not ready, count differs, running or busy.");
    }
}
```

#### Use case: DiscardTaxReturnDrafts

##### TR/DiscardTaxReturnDrafts/ (all files)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;

internal sealed record DiscardTaxReturnDraftsRequest
{
    public int Year { get; init; }

    public string Form { get; init; } = string.Empty;
}

internal sealed class DiscardTaxReturnDraftsRequestValidator
    : Validator<DiscardTaxReturnDraftsRequest>
{
    public DiscardTaxReturnDraftsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("DiscardTaxReturnDraftsRequest");
        RuleFor(r => r.Form).IsTaxForm("DiscardTaxReturnDraftsRequest");
    }
}

internal sealed record DiscardTaxReturnDraftsCommand(TaxForm Form, int TaxYear, FilingCaller Caller) : ICommand<Deleted>;

internal sealed class DiscardTaxReturnDraftsCommandHandler(
    AppDbContext db, FilingLock filingLock, FilingActorReader actors, DraftDiscarder discarder)
    : ICommandHandler<DiscardTaxReturnDraftsCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DiscardTaxReturnDraftsCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var key = new TaxFilingKey(command.Form, command.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        // A queued File has not taken the lock yet, and its drafts must not vanish under it.
        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        var rows = await db.ListDiscardableAsync(key, cancellationToken);

        return rows.Count == 0
            ? Result.Deleted
            : await discarder.DiscardAsync(key, rows, actor.Value, cancellationToken);
    }
}

internal sealed class DiscardTaxReturnDraftsEndpoint(
    Messaging.ICommandHandler<DiscardTaxReturnDraftsCommand, Deleted> commandHandler)
    : Endpoint<DiscardTaxReturnDraftsRequest>
{
    public override void Configure()
    {
        Delete("{year}/forms/{form}/drafts");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<DiscardTaxReturnDraftsRequest>>();

        Description(description => description
            .WithName("DiscardTaxReturnDrafts")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DiscardTaxReturnDraftsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new DiscardTaxReturnDraftsCommand(
            TaxForm.FromName(req.Form), req.Year, new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}

internal sealed class DiscardTaxReturnDraftsSummary
    : Summary<DiscardTaxReturnDraftsEndpoint>
{
    public DiscardTaxReturnDraftsSummary()
    {
        Summary = "Discards every unsent draft of a form and year.";
        Description = "Deletes drafts at TaxBandits, never a sent return. Requires Tax.File and a recent two-factor code.";
        Response(204, "Discarded, or there were none.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Running, busy, not confirmed, or already sent.");
    }
}
```

#### Use case: DiscardTaxReturn

##### TR/DiscardTaxReturn/ (all files)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturn;

internal sealed record DiscardTaxReturnRequest
{
    public string Id { get; init; } = string.Empty;
}

internal sealed class DiscardTaxReturnRequestValidator
    : Validator<DiscardTaxReturnRequest>
{
    public DiscardTaxReturnRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("DiscardTaxReturnRequest");
}

internal sealed record DiscardTaxReturnCommand(TaxReturnId Id, FilingCaller Caller) : ICommand<Deleted>;

internal sealed class DiscardTaxReturnCommandHandler(
    AppDbContext db, FilingLock filingLock, FilingActorReader actors, DraftDiscarder discarder)
    : ICommandHandler<DiscardTaxReturnCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DiscardTaxReturnCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var found = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (found is null)
        {
            return Result.Deleted;
        }

        var key = new TaxFilingKey(found.Form, found.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        // Read again under the lock.
        db.ChangeTracker.Clear();
        var row = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (row is null || row.Status == TaxReturnStatus.Discarded)
        {
            return Result.Deleted;
        }

        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        return row.CanDiscard
            ? await discarder.DiscardAsync(key, [row], actor.Value, cancellationToken)
            : TaxReturnErrors.NotDraft;
    }
}

internal sealed class DiscardTaxReturnEndpoint(Messaging.ICommandHandler<DiscardTaxReturnCommand, Deleted> commandHandler)
    : Endpoint<DiscardTaxReturnRequest>
{
    public override void Configure()
    {
        Delete("{id}");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<DiscardTaxReturnRequest>>();

        Description(description => description
            .WithName("DiscardTaxReturn")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DiscardTaxReturnRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new DiscardTaxReturnCommand(
            new TaxReturnId(req.Id), new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}

internal sealed class DiscardTaxReturnSummary
    : Summary<DiscardTaxReturnEndpoint>
{
    public DiscardTaxReturnSummary()
    {
        Summary = "Discards one unsent draft.";
        Description = "Deletes the draft at TaxBandits, never a sent return. Requires Tax.File and a recent two-factor code.";
        Response(204, "Discarded, or already gone.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Not a draft, not confirmed, already sent, running or busy.");
    }
}
```

#### Use case: GetTaxFiling

##### TR/GetTaxFiling/ (all files)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed record GetTaxFilingRequest
{
    public string Id { get; init; } = string.Empty;
}

internal sealed class GetTaxFilingRequestValidator
    : Validator<GetTaxFilingRequest>
{
    public GetTaxFilingRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("GetTaxFilingRequest");
}

internal sealed record GetTaxFilingQuery(TaxFilingId Id) : IQuery<ErrorOr<TaxFilingDto>>;

internal sealed record TaxFilingDto(
    TaxFilingId Id, string Kind, string State, string? FailureCode, int ReturnCount,
    IReadOnlyCollection<TaxFilingResultDto> Returns);

internal sealed record TaxFilingResultDto(
    TaxReturnId Id, BowlerId BowlerId, string BowlerName, string Status, string? ErrorCode, string? ErrorField);

internal sealed class GetTaxFilingQueryHandler(AppDbContext db)
    : IQueryHandler<GetTaxFilingQuery, ErrorOr<TaxFilingDto>>
{
    public async Task<ErrorOr<TaxFilingDto>> HandleAsync(GetTaxFilingQuery query, CancellationToken cancellationToken)
    {
        var filing = await db.TaxFilings.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == query.Id, cancellationToken);

        if (filing is null)
        {
            return TaxFilingErrors.NotFound(query.Id);
        }

        var rows = await db.ListByFilingAsync(filing.Id, cancellationToken);

        // A Prepare also discards old Error rows; they are not its results.
        if (filing.Kind == TaxFilingKind.Prepare)
        {
            rows = [.. rows.Where(row => row.PreparedFilingId == filing.Id)];
        }

        var ids = rows.ConvertAll(row => row.BowlerId);
        var names = await db.Bowlers.AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .Select(bowler => new { bowler.Id, bowler.Name })
            .ToDictionaryAsync(bowler => bowler.Id, bowler => bowler.Name, cancellationToken);

        return new TaxFilingDto(
            filing.Id,
            filing.Kind.Name,
            filing.State.Name,
            filing.FailureCode?.Name,
            filing.ReturnCount,
            [.. rows
                .Select(row => new TaxFilingResultDto(
                    row.Id, row.BowlerId, names[row.BowlerId].ToListName(), row.Status.Name, row.ErrorCode, row.ErrorField))
                .OrderBy(row => row.BowlerName, StringComparer.OrdinalIgnoreCase)]);
    }
}

internal sealed class GetTaxFilingEndpoint(IQueryHandler<GetTaxFilingQuery, ErrorOr<TaxFilingDto>> queryHandler)
    : Endpoint<GetTaxFilingRequest, TaxFilingResponse>
{
    public override void Configure()
    {
        Get("{id}");
        Group<TaxFilingsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxFilings")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxFilingRequest>>();

        Description(description => description
            .WithName("GetTaxFiling")
            .WithTags("Admin")
            .Produces<TaxFilingResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetTaxFilingRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(new GetTaxFilingQuery(new TaxFilingId(req.Id)), ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new TaxFilingResponse
        {
            FilingId = dto.Id.Value.ToString(),
            Kind = dto.Kind,
            State = dto.State,
            FailureCode = dto.FailureCode,
            ReturnCount = dto.ReturnCount,
            Returns = [.. dto.Returns.Select(row => new TaxFilingResultResponse
            {
                ReturnId = row.Id.Value.ToString(),
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                Status = row.Status,
                ErrorCode = row.ErrorCode,
                ErrorField = row.ErrorField,
            })],
        }, ct);
    }
}

internal sealed class GetTaxFilingSummary
    : Summary<GetTaxFilingEndpoint>
{
    public GetTaxFilingSummary()
    {
        Summary = "Gets a filing action and its results.";
        Description = "State, failure code and each return. Requires Tax.ViewReadiness.";
        Response(200, "The filing.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
        Response(404, "No such filing.");
    }
}
```

#### Use case: OrderMailedCopy

##### TR/OrderMailedCopy/ (request, validator, command, handler)

```csharp
using ErrorOr;

using FastEndpoints;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

internal sealed record OrderMailedCopyRequest
{
    public string Id { get; init; } = string.Empty;
}

internal sealed class OrderMailedCopyRequestValidator
    : Validator<OrderMailedCopyRequest>
{
    public OrderMailedCopyRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("OrderMailedCopyRequest");
}

internal sealed record OrderMailedCopyCommand(TaxReturnId Id, FilingCaller Caller) : ICommand<MailOrderDto>;

internal sealed record MailOrderDto(bool AlreadyOrdered);

internal sealed class OrderMailedCopyCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    MailOrderer orderer,
    IInformationReturnFiler filer,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<OrderMailedCopyCommand, MailOrderDto>
{
    public async Task<ErrorOr<MailOrderDto>> HandleAsync(OrderMailedCopyCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var found = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (found is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        db.ChangeTracker.Clear();
        var row = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (row is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        if (row.MailOrderedAtUtc is not null)
        {
            return new MailOrderDto(AlreadyOrdered: true);
        }

        var wasUnclear = row.MailRequestedAtUtc is not null;

        // An earlier order with no readable reply: ask for postal status before ordering again.
        if (wasUnclear)
        {
            var status = await filer.GetStatusAsync(row.SubmissionId!, [new VendorReturn(row.Id, row.RecordId!)], cancellationToken);

            if (status.Outcome != FilerCallOutcome.Completed
                || status.For(row.Id) is not { Outcome: FilerReturnOutcome.Done, Value: { } value })
            {
                return TaxReturnErrors.MailResultUnknown;
            }

            if (value.Mailing == MailingStatus.Initiated)
            {
                row.RecordMailingStatus(value.Mailing, clock.GetUtcNow());
                var settled = await db.SaveOrConflictAsync(cancellationToken);

                return settled.IsError ? settled.Errors : new MailOrderDto(AlreadyOrdered: true);
            }
        }

        await orderer.RefreshConsentAsync([row], cancellationToken);

        var now = clock.GetUtcNow();
        var created = TaxFiling.Create(
            TaxFilingKind.Mail, row.Form, row.TaxYear, actor.Value, 1, row.Amounts.Total, now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;
        var requested = row.RequestMail(filing, now);

        if (requested.IsError)
        {
            // Keeps a newly read consent.
            await db.SaveOrConflictAsync(cancellationToken);

            return requested.Errors;
        }

        filing.Start(now);
        filing.MarkAlerted(now);
        db.TaxFilings.Add(filing);

        var sent = await orderer.SendAsync(
            [row], wasUnclear ? new HashSet<TaxReturnId> { row.Id } : [], cancellationToken);

        if (sent is null)
        {
            return TaxFilingRequestErrors.ConcurrentChange;
        }

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        var (failure, error) = sent switch
        {
            { Ordered.Count: > 0 } => ((TaxFilingFailure?)null, (Error?)null),
            { Unknown.Count: > 0 } => (TaxFilingFailure.ResultUnknown, TaxReturnErrors.MailResultUnknown),
            { Outcome: FilerCallOutcome.NoCredit } => (TaxFilingFailure.NoCredit, TaxFilingRequestErrors.MailNoCredit),
            { Outcome: FilerCallOutcome.RateLimited } => (TaxFilingFailure.RateLimited, TaxFilingRequestErrors.MailNotSent),
            { Outcome: FilerCallOutcome.NotSent } => (TaxFilingFailure.NotSent, TaxFilingRequestErrors.MailNotSent),
            { NotYetAllowed.Count: > 0 } => (TaxFilingFailure.Refused, TaxFilingRequestErrors.MailNotYetAllowed),
            _ => (TaxFilingFailure.Refused, TaxFilingRequestErrors.MailNotSent),
        };

        if (failure is null)
        {
            filing.Complete(clock.GetUtcNow());
        }
        else
        {
            filing.Fail(failure, clock.GetUtcNow());
        }

        await db.SaveOrConflictAsync(CancellationToken.None);

        // Postal status settles an unclear order.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        return error is { } refused ? refused : new MailOrderDto(AlreadyOrdered: false);
    }
}
```

##### TR/OrderMailedCopy/OrderMailedCopyEndpoint.cs and Summary

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

internal sealed class OrderMailedCopyEndpoint(Messaging.ICommandHandler<OrderMailedCopyCommand, MailOrderDto> commandHandler)
    : Endpoint<OrderMailedCopyRequest>
{
    public override void Configure()
    {
        Post("{id}/mailed-copy");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<OrderMailedCopyRequest>>();

        Description(description =>
        {
            description.ClearDefaultAccepts();
            description
                .WithName("OrderMailedCopy")
                .WithTags("Admin")
                .Produces(StatusCodes.Status202Accepted)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(OrderMailedCopyRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new OrderMailedCopyCommand(
            new TaxReturnId(req.Id), new FilingCaller(User.CallerUserId, User.CallerDisplayName)), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        if (result.Value.AlreadyOrdered)
        {
            await Send.NoContentAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.ResultAsync(Results.Accepted());
    }
}

internal sealed class OrderMailedCopySummary
    : Summary<OrderMailedCopyEndpoint>
{
    public OrderMailedCopySummary()
    {
        Summary = "Orders a mailed copy of a sent return.";
        Description = "For an email-only return with no consent. Requires Tax.File and a recent two-factor code.";
        Response(202, "Ordered.");
        Response(204, "Already ordered.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(404, "No such return.");
        Response(409, "Not sent, not yet allowed, consented, result unknown, or busy.");
    }
}
```

#### Use case: MarkTaxReturnCorrected

##### TR/MarkTaxReturnCorrected/ (all files)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;

internal sealed record MarkTaxReturnCorrectedRequest
{
    public string Id { get; init; } = string.Empty;
}

internal sealed class MarkTaxReturnCorrectedRequestValidator
    : Validator<MarkTaxReturnCorrectedRequest>
{
    public MarkTaxReturnCorrectedRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("MarkTaxReturnCorrectedRequest");
}

internal sealed record MarkTaxReturnCorrectedCommand(TaxReturnId Id, string ActorId) : ICommand<Updated>;

internal sealed class MarkTaxReturnCorrectedCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    IEnumerable<ITaxFormAmountSource> sources,
    ITaxFilingAuditLog audit,
    TimeProvider clock)
    : ICommandHandler<MarkTaxReturnCorrectedCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(MarkTaxReturnCorrectedCommand command, CancellationToken cancellationToken)
    {
        var found = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (found is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        db.ChangeTracker.Clear();
        var row = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (row is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        var totals = await sources.ReadTotalsAsync(row.TaxYear, [row.BowlerId], cancellationToken);
        var wasFlagged = row.NeedsCorrection;
        var marked = row.MarkCorrected(totals[row.BowlerId].Total, command.ActorId, clock.GetUtcNow());

        if (marked.IsError)
        {
            return marked.Errors;
        }

        if (!wasFlagged)
        {
            return Result.Updated;
        }

        var saved = await db.SaveOrConflictAsync(cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        await audit.RecordMarkedCorrectedAsync(row, CancellationToken.None);

        return Result.Updated;
    }
}

internal sealed class MarkTaxReturnCorrectedEndpoint(Messaging.ICommandHandler<MarkTaxReturnCorrectedCommand, Updated> commandHandler)
    : Endpoint<MarkTaxReturnCorrectedRequest>
{
    public override void Configure()
    {
        Put("{id}/correction");
        Group<TaxReturnsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReturns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.FileTaxReturns.MfaPolicyName);
        PreProcessor<NoStorePreProcessor<MarkTaxReturnCorrectedRequest>>();

        Description(description =>
        {
            description.ClearDefaultAccepts();
            description
                .WithName("MarkTaxReturnCorrected")
                .WithTags("Admin")
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(MarkTaxReturnCorrectedRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new MarkTaxReturnCorrectedCommand(
            new TaxReturnId(req.Id), User.CallerUserId?.ToString() ?? User.CallerDisplayName), ct);

        if (result.IsError)
        {
            await TaxFilingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}

internal sealed class MarkTaxReturnCorrectedSummary
    : Summary<MarkTaxReturnCorrectedEndpoint>
{
    public MarkTaxReturnCorrectedSummary()
    {
        Summary = "Records that a return was corrected in TaxBandits.";
        Description = "Clears the flag until earnings change again. Requires Tax.File and a recent two-factor code.";
        Response(204, "Marked, or already marked.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(404, "No such return.");
        Response(409, "The return is not sent or not flagged, or another action is in progress.");
    }
}
```

#### Feature configuration

##### TR/TaxReportingFeatureConfiguration.cs (add to `AddTaxReporting`)

```csharp
            services.AddScoped<FilingCandidateReader>();
            services.AddScoped<FilingLock>();
            services.AddScoped<FilingActorReader>();
            services.AddScoped<VendorDraftChecker>();
            services.AddScoped<DraftDiscarder>();
            services.AddScoped<MailOrderer>();
            services.AddScoped<TaxFilingAlerts>();
```

`ITaxFilingAuditLog` is registered in `AuditingConfiguration` and `UseTaxFilingJobs` is added here (job file). The adapter registers `IInformationReturnFiler`.

#### Notes

Domain edits these rely on (already in the domain code; shown here for reference, do not add twice):

1. `TaxFiling` start time.

```csharp
    public DateTimeOffset? StartedAtUtc { get; private set; }

    public ErrorOr<Success> Start(DateTimeOffset now)
    {
        // existing Queued and two-factor checks
        State = TaxFilingState.Running;
        StartedAtUtc = now;

        return Result.Success;
    }

    public bool IsStuck(DateTimeOffset now)
        => !State.IsFinished && now - (StartedAtUtc ?? RequestedAtUtc) > StuckAfter;
```

2. `RecipientAddress` unit length (in `Create`, after the street and city check).

```csharp
    public const int MaxUnitLength = 46;

        var unit = string.IsNullOrWhiteSpace(address.Unit) ? null : address.Unit.Trim();

        if (street.Length > MaxStreetLength || city.Length > MaxCityLength || unit?.Length > MaxUnitLength)
        {
            return TaxReturnErrors.AddressTooLong;
        }
        // ... Unit = unit,
```

3. Postal status before a re-order: no domain change. It is in `OrderMailedCopyCommandHandler`. A re-order that fails keeps the mail marker (`MailOrderer.SendAsync`, `wasUnclear`), so the automatic job cannot order over an unclear first order.

4. An unclear mail order on an Accepted row is polled: already in the database draft's `NeedingStatus()`.

5. New failure code.

```csharp
    public static readonly TaxFilingFailure OutOfDate = new(TaxFilingFailureValues.OutOfDate, 8);
```

Unverified or problems:

- Nothing compiled or run. Expect analyzer fixes (S107, S3776 on the Prepare handler, CA1859, unused usings).
- The nine use cases group several types per block; split into one type per file.
- `TaxForm.FromName` parses the route segment, since the name is the route value. This departs from "commands use FromValue".
- `BowlerContactExposureTests.LeftOutReasons_...` pins one endpoint: add `GetFilingReviewEndpoint`. Response names avoid `Address`, `Email`, `Postal` (`MailingCheck`, `MailedCopyStatus`, `Delivery`). `IsPrepareOpen` and `IsOutOfDate` were not checked against other name tests.
- Accepted limit: a send from TaxBandits' portal between our status call and our delete is lost. The vendor offers no conditional delete.
- For `blazor-ui`: the page must say that a File spread over several submissions can be partly sent before "no credit".
- The adapter must: report a deleted record per return as `Deleted` even when the whole status call answers 400 (`C00-000108`, `C00-000080`); count a delete answered "gone" only when the list no longer shows the record; never send a delete without record ids.
- A status reply with no postal block for an email-only return is read as "no order shows". Never seen after a mail order.
- `IStoredSessionReader` is in `Security/Infrastructure`; no architecture test was checked for that dependency.
- Test factories needed: every new Contracts response and input, the nine DTOs, `FilingCaller`, `VendorDraftCheck`, `MailOrderResult`.

### Job code

Not compiled. `TR/` is `src/Neba.Api/Features/TaxReporting/`. Job records hold ids only, and every one is `[NoAutomaticRetry]`.

#### Prepare job

##### TR/PrepareTaxReturns/PrepareTaxReturnsJob.cs

```csharp
using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

/// <summary>Creates the drafts of one Prepare filing at TaxBandits.</summary>
[NoAutomaticRetry] // A second create could make a second draft.
internal sealed record PrepareTaxReturnsJob(TaxFilingId FilingId) : IBackgroundJob
{
    public string JobName => $"Prepare 1099 drafts ({FilingId})";
}
```

##### TR/PrepareTaxReturns/PrepareTaxReturnsJobHandler.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class PrepareTaxReturnsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    TinSsnReader ssnReader,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<PrepareTaxReturnsJob>
{
    private static readonly TimeSpan BusyWait = TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(PrepareTaxReturnsJob job, CancellationToken cancellationToken)
    {
        var found = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (found is null || found.Kind != TaxFilingKind.Prepare)
        {
            return;
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.JobWait, cancellationToken);

        if (held is null)
        {
            // Nothing has been sent. The refresh job fails a filing that never gets its turn.
            scheduler.Schedule(job, BusyWait);

            return;
        }

        db.ChangeTracker.Clear();
        var filing = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (filing is null || filing.State != TaxFilingState.Queued)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(filing.RequestedBy);

        if (filing.Start(clock.GetUtcNow()).IsError)
        {
            filing.Fail(TaxFilingFailure.NotAuthorized, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Running is saved before any vendor call, so a second run does nothing.
            await db.SaveChangesAsync(cancellationToken);
            await CreateAsync(filing, cancellationToken);
        }

        await alerts.SendOwedAsync(cancellationToken);
    }

    private async Task CreateAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListToCreateAsync(filing.Id, ct);
        var ssns = await ssnReader.ReadForSendAsync([.. rows.Select(row => row.BowlerId)], ct);

        // An SSN removed since the request: nothing was sent for this row.
        foreach (var row in rows.Where(row => !ssns.ContainsKey(row.BowlerId)))
        {
            row.AbandonUnsent(clock.GetUtcNow());
        }

        TaxFilingFailure? failure = null;

        foreach (var batch in rows.Where(row => ssns.ContainsKey(row.BowlerId)).Chunk(CreateReturnsRequest.MaxReturns))
        {
            // After one failed call, later batches are not sent.
            if (failure is not null)
            {
                Abandon(batch);
                continue;
            }

            var request = new CreateReturnsRequest(filing.Form, filing.TaxYear, [.. batch.Select(row => new NewReturn
            {
                Id = row.Id,
                BowlerId = row.BowlerId,
                Draft = row.ReadDraftInput(),
                Delivery = row.DeliveryMethod,
                Ssn = ssns[row.BowlerId],
            })]);

            var reply = await filer.CreateAsync(request, ct);

            // First, so a refused row stays Error even when the whole call also failed.
            Apply(batch, reply);

            if (reply.Outcome == FilerCallOutcome.Unknown)
            {
                // The rest stay Preparing for the status job. Nothing is created again.
                failure = TaxFilingFailure.ResultUnknown;
            }
            else if (reply.Outcome != FilerCallOutcome.Completed)
            {
                failure = ToFailure(reply.Outcome);
                Abandon(batch.Where(row => row.Status == TaxReturnStatus.Preparing));
            }

            // The vendor has acted: store its ids even if the server is stopping.
            await db.SaveChangesAsync(CancellationToken.None);
        }

        if (failure is null)
        {
            filing.Complete(clock.GetUtcNow());
        }
        else
        {
            filing.Fail(failure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(CancellationToken.None);
        scheduler.ScheduleStatusFollowUps();
    }

    private void Apply(IEnumerable<TaxReturn> batch, FilerReply<CreatedReturn> reply)
    {
        foreach (var row in batch)
        {
            var result = reply.For(row.Id);

            if (result is { Outcome: FilerReturnOutcome.Done, Value: { } created })
            {
                row.RecordCreated(created.SubmissionId, created.RecordId, clock.GetUtcNow());
            }
            else if (result.Outcome == FilerReturnOutcome.Refused)
            {
                row.RefuseCreate(result.Error?.Code, result.Error?.Field, clock.GetUtcNow());
            }

            // Anything else stays Preparing.
        }
    }

    private void Abandon(IEnumerable<TaxReturn> batch)
    {
        foreach (var row in batch)
        {
            row.AbandonUnsent(clock.GetUtcNow());
        }
    }

    private static TaxFilingFailure ToFailure(FilerCallOutcome outcome)
        => outcome switch
        {
            FilerCallOutcome.NoCredit => TaxFilingFailure.NoCredit,
            FilerCallOutcome.RateLimited => TaxFilingFailure.RateLimited,
            FilerCallOutcome.Refused => TaxFilingFailure.Refused,
            _ => TaxFilingFailure.NotSent,
        };
}
```

#### File job

##### TR/FileTaxReturns/FileTaxReturnsJob.cs

```csharp
using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

/// <summary>Sends the drafts stamped with one File filing.</summary>
[NoAutomaticRetry] // Never send again until TaxBandits says what happened.
internal sealed record FileTaxReturnsJob(TaxFilingId FilingId) : IBackgroundJob
{
    public string JobName => $"File 1099 returns ({FilingId})";
}
```

##### TR/FileTaxReturns/FileTaxReturnsJobHandler.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class FileTaxReturnsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<FileTaxReturnsJob>
{
    private static readonly TimeSpan BusyWait = TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(FileTaxReturnsJob job, CancellationToken cancellationToken)
    {
        var found = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (found is null || found.Kind != TaxFilingKind.File)
        {
            return;
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.JobWait, cancellationToken);

        if (held is null)
        {
            scheduler.Schedule(job, BusyWait);

            return;
        }

        db.ChangeTracker.Clear();
        var filing = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (filing is null || filing.State != TaxFilingState.Queued)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(filing.RequestedBy);

        if (filing.Start(clock.GetUtcNow()).IsError)
        {
            filing.Fail(TaxFilingFailure.NotAuthorized, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);
            await SendAsync(filing, cancellationToken);
        }

        await alerts.SendOwedAsync(cancellationToken);
    }

    private async Task SendAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListToTransmitAsync(filing.Id, ct);

        if (!await IsStillCurrentAsync(filing, rows, ct))
        {
            filing.Fail(TaxFilingFailure.OutOfDate, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);

            return;
        }

        TaxFilingFailure? failure = null;

        foreach (var submission in rows.GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            List<TaxReturn> batch = [.. submission];

            foreach (var row in batch)
            {
                if (row.MarkFiling(filing.Id, clock.GetUtcNow()).IsError)
                {
                    throw new InvalidOperationException($"Return {row.Id} cannot be marked for sending.");
                }
            }

            // Filing is saved before transmit. If this save fails, nothing is sent.
            await db.SaveChangesAsync(ct);

            var reply = await filer.TransmitAsync(
                submission.Key, [.. batch.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            switch (reply.Outcome)
            {
                case FilerCallOutcome.Completed:
                    Apply(batch, reply);
                    break;
                case FilerCallOutcome.Unknown:
                    // Rows stay Filing. Only a status check moves them.
                    failure = TaxFilingFailure.ResultUnknown;
                    break;
                default:
                    failure = reply.Outcome switch
                    {
                        FilerCallOutcome.NoCredit => TaxFilingFailure.NoCredit,
                        FilerCallOutcome.RateLimited => TaxFilingFailure.RateLimited,
                        FilerCallOutcome.Refused => TaxFilingFailure.Refused,
                        _ => TaxFilingFailure.NotSent,
                    };
                    // A refused row stays Error even when the whole call also failed.
                    foreach (var row in batch)
                    {
                        if (reply.For(row.Id) is { Outcome: FilerReturnOutcome.Refused } refused)
                        {
                            row.RefuseTransmit(refused.Error?.Code, refused.Error?.Field, clock.GetUtcNow());
                        }
                        else
                        {
                            row.RevertToPrepared(clock.GetUtcNow());
                        }
                    }

                    break;
            }

            await db.SaveChangesAsync(CancellationToken.None);

            // Later submissions stay Prepared and are not sent.
            if (failure is not null)
            {
                break;
            }
        }

        if (failure is null)
        {
            filing.Complete(clock.GetUtcNow());
        }
        else
        {
            filing.Fail(failure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(CancellationToken.None);

        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        if (TaxFilingCalendar.IsAutomaticMailDue(filing.TaxYear, clock.GetUtcNow()))
        {
            scheduler.ScheduleRequiredMail();
        }
    }

    private async Task<bool> IsStillCurrentAsync(TaxFiling filing, List<TaxReturn> rows, CancellationToken ct)
    {
        if (rows.Count != filing.ReturnCount
            || !(await readinessReader.ReadAsync(filing.TaxYear, ct)).IsReady)
        {
            return false;
        }

        var current = (await reader.ReadAsync(filing.Form, filing.TaxYear, [.. rows.Select(row => row.BowlerId)], ct))
            .ToDictionary(row => row.Candidate.BowlerId);

        return rows.TrueForAll(row => current.TryGetValue(row.BowlerId, out var candidate)
            && !FilingCandidateRules.IsDraftStale(row, candidate.Candidate));
    }

    private void Apply(IEnumerable<TaxReturn> batch, FilerReply<FilerDone> reply)
    {
        foreach (var row in batch)
        {
            var result = reply.For(row.Id);
            var now = clock.GetUtcNow();

            switch (result.Outcome)
            {
                case FilerReturnOutcome.Done:
                case FilerReturnOutcome.AlreadyTransmitted:
                    row.MarkFiled(now);
                    break;
                case FilerReturnOutcome.Refused:
                    row.RefuseTransmit(result.Error?.Code, result.Error?.Field, now);
                    break;
                case FilerReturnOutcome.NotYetAllowed:
                    row.RevertToPrepared(now);
                    break;
                default:
                    // Not named in the reply: stays Filing.
                    break;
            }
        }
    }
}
```

#### Status refresh and follow-ups

##### TR/RefreshTaxReturnStatus/RefreshTaxReturnStatusJob.cs

```csharp
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

/// <summary>Settles unknown results, follows sent returns, and fails stuck filings. Recurs only while there is work.</summary>
[NoAutomaticRetry]
internal sealed record RefreshTaxReturnStatusJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-return-status";

    public const string Cron = "0 */4 * * *";

    public string JobName => "Refresh 1099 Status";
}
```

##### TR/RefreshTaxReturnStatus/TaxReturnFollowUps.cs

```csharp
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

internal static class TaxReturnFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        public void ScheduleStatusFollowUps()
        {
            foreach (var minutes in (int[])[1, 5, 15, 30, 60])
            {
                scheduler.Schedule(new RefreshTaxReturnStatusJob(), TimeSpan.FromMinutes(minutes));
            }
        }

        public void WatchTaxReturnStatus()
            => scheduler.AddOrUpdateRecurring(
                RefreshTaxReturnStatusJob.RecurringJobId,
                new RefreshTaxReturnStatusJob(),
                RefreshTaxReturnStatusJob.Cron);

        public void StopWatchingTaxReturnStatus()
            => scheduler.RemoveRecurring(RefreshTaxReturnStatusJob.RecurringJobId);
    }
}
```

##### TR/TaxReturnQueries.cs (replace `ListFilingsToSettleAsync`, add two)

```csharp
        /// <summary>Unfinished filings, and finished Prepare or File filings not yet reported.</summary>
        public Task<List<TaxFiling>> ListFilingsToSettleAsync(CancellationToken ct)
            => db.TaxFilings
                .Where(filing => filing.State == TaxFilingState.Queued
                    || filing.State == TaxFilingState.Running
                    || ((filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                        && filing.AlertedAtUtc == null))
                .ToListAsync(ct);

        public Task<bool> HasUnsettledFilingAsync(CancellationToken ct)
            => db.TaxFilings.AnyAsync(
                filing => filing.State == TaxFilingState.Queued
                    || filing.State == TaxFilingState.Running
                    || ((filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                        && filing.AlertedAtUtc == null),
                ct);

        /// <summary>Ids of the filings still queued or running for one form and year.</summary>
        public Task<List<TaxFilingId>> ListUnfinishedFilingIdsAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .Where(filing => filing.Form == key.Form && filing.TaxYear == key.TaxYear
                    && (filing.State == TaxFilingState.Queued || filing.State == TaxFilingState.Running))
                .Select(filing => filing.Id)
                .ToListAsync(ct);
```

##### TR/RefreshTaxReturnStatus/RefreshTaxReturnStatusJobHandler.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class RefreshTaxReturnStatusJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IKeyedLockProvider locks,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock,
    ILogger<RefreshTaxReturnStatusJobHandler> logger)
    : IBackgroundJobHandler<RefreshTaxReturnStatusJob>
{
    private static readonly TimeSpan UnknownTooLong = TimeSpan.FromHours(24);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "One year's failure is logged and must not stop the rest; the next run tries again.")]
    public async Task ExecuteAsync(RefreshTaxReturnStatusJob job, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            RefreshTaxReturnStatusJob.RecurringJobId, TimeSpan.Zero, cancellationToken);

        if (held is null)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        await FailStuckFilingsAsync(cancellationToken);

        foreach (var key in await db.ListStatusKeysAsync(cancellationToken))
        {
            try
            {
                await RefreshAsync(key, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogTaxStatusRefreshFailed(exception.GetType().Name, key.Form.Name, key.TaxYear);
            }
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);

        db.ChangeTracker.Clear();

        if (await db.HasStatusWorkAsync(cancellationToken)
            || await db.HasUnsettledFilingAsync(cancellationToken)
            || (await db.ListOwedAlertsAsync(cancellationToken)).Count > 0)
        {
            scheduler.WatchTaxReturnStatus();
        }
        else
        {
            scheduler.StopWatchingTaxReturnStatus();
        }
    }

    private async Task FailStuckFilingsAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var stuck = (await db.ListFilingsToSettleAsync(ct))
            .Where(filing => filing.IsStuck(now))
            .Select(filing => (filing.Id, Key: new TaxFilingKey(filing.Form, filing.TaxYear)))
            .ToList();

        foreach (var (id, key) in stuck)
        {
            // A running job holds this lock, so it is never failed under its feet.
            using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, ct);

            if (held is null)
            {
                continue;
            }

            db.ChangeTracker.Clear();
            var filing = await db.FindTaxFilingAsync(id, ct);

            if (filing?.IsStuck(clock.GetUtcNow()) == true)
            {
                filing.Fail(TaxFilingFailure.TimedOut, clock.GetUtcNow());
                await db.SaveOrConflictAsync(ct);
            }
        }
    }

    private async Task RefreshAsync(TaxFilingKey key, CancellationToken ct)
    {
        using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var rows = await db.ListNeedingStatusAsync(key, ct);
        var unfinished = (await db.ListUnfinishedFilingIdsAsync(key, ct)).ToHashSet();
        List<TaxReturn> unrecognized = [];

        // A queued Prepare has not created these yet, so they are not lost.
        var lost = rows
            .Where(row => row.Status == TaxReturnStatus.Preparing && !unfinished.Contains(row.PreparedFilingId))
            .ToList();

        if (lost.Count > 0)
        {
            await RecoverAsync(key, lost, unrecognized, ct);
        }

        List<TaxReturn> saidGone = [];

        foreach (var submission in rows
                     .Where(row => row.Status != TaxReturnStatus.Preparing && row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var reply = await filer.GetStatusAsync(
                submission.Key, [.. submission.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                continue;
            }

            foreach (var row in submission)
            {
                if (reply.For(row.Id) is not { Outcome: FilerReturnOutcome.Done, Value: { } status })
                {
                    continue;
                }

                // One status answer saying "deleted" is not enough: a wrong one would let this bowler be filed twice.
                if (row.Status == TaxReturnStatus.Filing && status.Filing == VendorFilingStatus.Deleted)
                {
                    saidGone.Add(row);
                }
                else if (!Apply(row, status))
                {
                    unrecognized.Add(row);
                }
            }
        }

        if (saidGone.Count > 0)
        {
            await ConfirmGoneAsync(key, saidGone, unrecognized, ct);
        }

        if ((await db.SaveOrConflictAsync(CancellationToken.None)).IsError)
        {
            return;
        }

        var now = clock.GetUtcNow();

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.UnknownStatus, unrecognized,
            "1099 status needs a look", "TaxBandits' answer could not be applied. Nothing was changed.", ct);

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.Stuck,
            [.. rows.Where(row => (row.Status == TaxReturnStatus.Preparing || row.Status == TaxReturnStatus.Filing)
                && now - row.StatusChangedAtUtc >= UnknownTooLong)],
            "1099 result still unknown", "Check these returns in TaxBandits.", ct);

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.MailFailed,
            [.. rows.Where(row => row.MailOrderedAtUtc is null
                && now - row.MailRequestedAtUtc >= TaxReturn.MailResultWait)],
            "1099 mail order not showing", "Check TaxBandits, then use Mail a copy again.", ct);
    }

    // A row is discarded only when the whole list was read and no longer shows its record.
    private async Task ConfirmGoneAsync(
        TaxFilingKey key, List<TaxReturn> saidGone, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        var list = await filer.ListAsync(key.Form, key.TaxYear, ct);

        if (list.Outcome != FilerCallOutcome.Completed)
        {
            return;
        }

        var listed = list.Returns
            .Where(found => found.Filing != VendorFilingStatus.Deleted)
            .Select(found => found.RecordId)
            .ToHashSet(StringComparer.Ordinal);
        var now = clock.GetUtcNow();

        foreach (var row in saidGone)
        {
            row.RecordStatusCheck(now);

            if (listed.Contains(row.RecordId!))
            {
                unrecognized.Add(row);
            }
            else
            {
                row.DiscardDeletedAtVendor(now);
            }
        }
    }

    // For creates whose reply never arrived. A listed record is never taken as ours: PayeeRef belongs to the
    // recipient, later creates overwrite it, and the list shows no amount. Unknown drafts are deleted instead.
    private async Task RecoverAsync(
        TaxFilingKey key, List<TaxReturn> lost, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        var overdue = lost.Where(row => row.CanAbandonLost(clock.GetUtcNow())).ToList();

        if (overdue.Count == 0)
        {
            return;
        }

        var list = await filer.ListAsync(key.Form, key.TaxYear, ct);

        // A partial list says nothing about what is missing.
        if (list.Outcome != FilerCallOutcome.Completed)
        {
            return;
        }

        var known = await db.ReadKnownRecordIdsAsync(key, ct);

        foreach (var row in overdue)
        {
            var bowlerId = row.BowlerId.ToString();
            var unknown = list.Returns
                .Where(found => string.Equals(found.PayeeReference, bowlerId, StringComparison.OrdinalIgnoreCase)
                    && !known.Contains(found.RecordId)
                    && found.Filing != VendorFilingStatus.Deleted)
                .ToList();

            if (unknown.Count == 0)
            {
                row.AbandonLost(clock.GetUtcNow());
            }
            else if (unknown.Exists(found => found.Filing != VendorFilingStatus.Draft))
            {
                // Something here may have been sent: delete nothing, and leave it to staff.
                unrecognized.Add(row);
            }
            else if (await DeleteUnknownDraftsAsync(key, row, unknown, ct))
            {
                row.DiscardAfterOrphanDelete(clock.GetUtcNow());
            }
        }
    }

    // True when every one is gone. One record a call, so each answer is unambiguous.
    private async Task<bool> DeleteUnknownDraftsAsync(
        TaxFilingKey key, TaxReturn row, List<FoundReturn> drafts, CancellationToken ct)
    {
        var allGone = true;

        foreach (var draft in drafts)
        {
            var reply = await filer.DeleteAsync(
                key.Form, key.TaxYear, draft.SubmissionId, [new VendorReturn(row.Id, draft.RecordId)], ct);

            allGone &= reply.Outcome == FilerCallOutcome.Completed
                && reply.For(row.Id).Outcome == FilerReturnOutcome.Done;
        }

        return allGone;
    }

    // False when the answer does not fit the row, which then stays as it is.
    private bool Apply(TaxReturn row, VendorReturnStatus status)
    {
        var now = clock.GetUtcNow();
        row.RecordStatusCheck(now);

        if (row.Status == TaxReturnStatus.Filing)
        {
            switch (status.Filing)
            {
                case VendorFilingStatus.Transmitted:
                    row.MarkFiled(now);
                    break;
                case VendorFilingStatus.Accepted:
                    row.MarkFiled(now);
                    row.Accept(now);
                    break;
                case VendorFilingStatus.Rejected:
                    row.MarkFiled(now);
                    row.Reject(status.Rejection?.Code, status.Rejection?.Field, now);
                    break;
                case VendorFilingStatus.Draft:
                    // A transmit may still be landing, so wait before calling it unsent.
                    if (now - row.StatusChangedAtUtc >= TaxReturn.RecoveryGrace)
                    {
                        row.RevertToPrepared(now);
                    }

                    return true;
                default:
                    return false;
            }
        }
        else if (row.Status == TaxReturnStatus.Filed)
        {
            switch (status.Filing)
            {
                case VendorFilingStatus.Transmitted:
                    break;
                case VendorFilingStatus.Accepted:
                    row.Accept(now);
                    break;
                case VendorFilingStatus.Rejected:
                    row.Reject(status.Rejection?.Code, status.Rejection?.Field, now);
                    break;
                case VendorFilingStatus.Draft:
                    // The send may not show yet, so wait a day before calling it unsent.
                    if (now - row.StatusChangedAtUtc >= TaxReturn.UnsentWait)
                    {
                        row.ReturnToPrepared(now);
                    }

                    return true;
                default:
                    return false;
            }
        }

        if (row.Status.IsSent)
        {
            row.RecordOnlineAccess(status.OnlineAccess, null, now);

            if (status.Mailing is { } mailing)
            {
                row.RecordMailingStatus(mailing, now);
            }
        }

        return true;
    }
}

internal static partial class RefreshTaxReturnStatusLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Refreshing {Form} status for {TaxYear} failed: {ExceptionType}.")]
    public static partial void LogTaxStatusRefreshFailed(
        this ILogger<RefreshTaxReturnStatusJobHandler> logger, string exceptionType, string form, int taxYear);
}
```

##### TR/TaxFilingActors.cs

```csharp
namespace Neba.Api.Features.TaxReporting;

internal static class TaxFilingActors
{
    /// <summary>The audit actor for work no person asked for.</summary>
    public const string Automatic = "tax-filing";
}
```

#### Consent poll

##### TR/PollConsent/PollConsentJob.cs and handler

```csharp
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.PollConsent;

/// <summary>Daily: asks who has agreed to get their copy online.</summary>
[NoAutomaticRetry]
internal sealed record PollConsentJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-consent-poll";

    public const string Cron = "0 12 * * *";

    public string JobName => "Poll 1099 Consent";
}

internal sealed class PollConsentJobHandler(AppDbContext db, FilingLock filingLock, MailOrderer orderer)
    : IBackgroundJobHandler<PollConsentJob>
{
    public async Task ExecuteAsync(PollConsentJob job, CancellationToken cancellationToken)
    {
        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var keys = (await db.ListAwaitingConsentAsync(cancellationToken))
            .Select(row => new TaxFilingKey(row.Form, row.TaxYear))
            .Distinct()
            .ToList();

        foreach (var key in keys)
        {
            using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, cancellationToken);

            if (held is null)
            {
                continue;
            }

            // Loaded again under the lock.
            db.ChangeTracker.Clear();
            var rows = (await db.ListAwaitingConsentAsync(cancellationToken))
                .Where(row => row.Form == key.Form && row.TaxYear == key.TaxYear)
                .ToList();

            await orderer.RefreshConsentAsync(rows, cancellationToken);
            await db.SaveOrConflictAsync(cancellationToken);
        }
    }
}
```

#### Required mail

##### TR/OrderRequiredMail/OrderRequiredMailJob.cs and follow-ups

```csharp
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.OrderRequiredMail;

/// <summary>From January 25: orders mail for every sent email-only return with no consent.</summary>
[NoAutomaticRetry]
internal sealed record OrderRequiredMailJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-required-mail";

    // 9 or 10 AM Eastern, so the January 25 run is on the 25th there.
    public const string Cron = "0 14 * * *";

    public string JobName => "Order Required 1099 Mail";
}

internal static class RequiredMailFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        /// <summary>TaxBandits refuses mail for some minutes after a send (13 minutes seen).</summary>
        public void ScheduleRequiredMail()
        {
            foreach (var minutes in (int[])[15, 30, 60])
            {
                scheduler.Schedule(new OrderRequiredMailJob(), TimeSpan.FromMinutes(minutes));
            }
        }
    }
}
```

##### TR/OrderRequiredMail/OrderRequiredMailJobHandler.cs

```csharp
using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.OrderRequiredMail;

internal sealed class OrderRequiredMailJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    MailOrderer orderer,
    TaxFilingAlerts alerts,
    ITaxFilingAuditLog audit,
    IKeyedLockProvider locks,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<OrderRequiredMailJob>
{
    public async Task ExecuteAsync(OrderRequiredMailJob job, CancellationToken cancellationToken)
    {
        // The daily and delayed runs must not order side by side.
        using var running = await locks.TryAcquireAsync(
            OrderRequiredMailJob.RecurringJobId, TimeSpan.Zero, cancellationToken);

        if (running is null)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var latestDue = LatestDueTaxYear(clock.GetUtcNow());
        var keys = (await db.ListNeedingMailAsync(latestDue, cancellationToken))
            .Select(row => new TaxFilingKey(row.Form, row.TaxYear))
            .Distinct()
            .ToList();

        foreach (var key in keys)
        {
            await OrderAsync(key, latestDue, cancellationToken);
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);
    }

    private static int LatestDueTaxYear(DateTimeOffset now)
    {
        var lastYear = now.Year - 1;

        return TaxFilingCalendar.IsAutomaticMailDue(lastYear, now) ? lastYear : lastYear - 1;
    }

    private async Task OrderAsync(TaxFilingKey key, int latestDue, CancellationToken ct)
    {
        using var held = await filingLock.AcquireAsync(key, FilingLock.JobWait, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var rows = (await db.ListNeedingMailAsync(latestDue, ct))
            .Where(row => row.Form == key.Form && row.TaxYear == key.TaxYear)
            .ToList();

        // Consent first. A failed read leaves the stored "not consented", and mail is still ordered.
        await orderer.RefreshConsentAsync(rows, ct);
        var now = clock.GetUtcNow();

        List<TaxReturn> requested = [.. rows.Where(row => row.NeedsMail && !row.RequestMail(null, now).IsError)];

        if (requested.Count == 0)
        {
            await db.SaveOrConflictAsync(ct);

            return;
        }

        var result = await orderer.SendAsync(requested, new HashSet<TaxReturnId>(), ct);

        if (result is null)
        {
            return;
        }

        // Postal status settles the unclear ones.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        if (result.Ordered.Count > 0)
        {
            await audit.RecordAutomaticMailAsync(
                key.Form, key.TaxYear, result.Ordered.Count, result.Ordered.Sum(row => row.Amounts.Total),
                CancellationToken.None);
            await alerts.SendMailOrderedAsync(key, result.Ordered.Count, ct);
        }

        // "Not yet" is retried without an alert. Refused, or no credit, is reported once per return.
        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.MailFailed, result.Refused,
            "1099 mail order failed", "Check TaxBandits credit and these returns. The order is tried again daily.", ct);
    }
}
```

#### Earnings check

##### TR/CheckFiledEarnings/CheckFiledEarningsJob.cs and handler

```csharp
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.CheckFiledEarnings;

/// <summary>Daily: marks sent returns whose earnings have changed.</summary>
[NoAutomaticRetry]
internal sealed record CheckFiledEarningsJob : IBackgroundJob
{
    public const string RecurringJobId = "tax-filed-earnings";

    public const string Cron = "0 9 * * *";

    public string JobName => "Check Filed 1099 Earnings";
}

internal sealed class CheckFiledEarningsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    IEnumerable<ITaxFormAmountSource> sources,
    TaxFilingAlerts alerts,
    TimeProvider clock)
    : IBackgroundJobHandler<CheckFiledEarningsJob>
{
    public async Task ExecuteAsync(CheckFiledEarningsJob job, CancellationToken cancellationToken)
    {
        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var keys = (await db.ListSentAsync(cancellationToken))
            .Select(row => new TaxFilingKey(row.Form, row.TaxYear))
            .Distinct()
            .ToList();

        foreach (var key in keys)
        {
            using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, cancellationToken);

            if (held is null)
            {
                continue;
            }

            db.ChangeTracker.Clear();
            var rows = (await db.ListSentAsync(cancellationToken))
                .Where(row => row.Form == key.Form && row.TaxYear == key.TaxYear)
                .ToList();
            var totals = await sources.ReadTotalsAsync(key.TaxYear, [.. rows.Select(row => row.BowlerId)], cancellationToken);

            foreach (var row in rows)
            {
                row.CheckEarnings(totals[row.BowlerId].Total, clock.GetUtcNow());
            }

            await db.SaveOrConflictAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);
    }
}
```

#### TaxFilingAlerts

##### TR/TaxFilingAlerts.cs

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Staff alerts: ids, form, year, counts and codes only. Sends, then stamps, so a failed post is sent again. Never
/// throws for a failed post. Used by jobs only.
/// </summary>
internal sealed class TaxFilingAlerts(
    AppDbContext db,
    IKeyedLockProvider locks,
    IManualInterventionNotifier notifier,
    TimeProvider clock,
    ILogger<TaxFilingAlerts> logger)
{
    // Ten lines fit one Discord field, so no line is cut and then stamped as sent.
    private const int PerAlert = 10;

    private const string LockName = "tax-filing-alerts";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    /// <summary>Everything that can be read from saved state. Call after saving.</summary>
    public async Task SendOwedAsync(CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        if (held is null)
        {
            return;
        }

        var filings = await db.TaxFilings
            .Where(filing => filing.AlertedAtUtc == null
                && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                && (filing.State == TaxFilingState.Completed || filing.State == TaxFilingState.Failed))
            .ToListAsync(ct);

        foreach (var filing in filings)
        {
            await SendFilingAsync(filing, ct);
        }

        var owed = await db.ListOwedAlertsAsync(ct);

        await SendOnceAsync(
            TaxReturnAlert.Rejected, [.. owed.Where(row => row.Status == TaxReturnStatus.Rejected)],
            "1099 rejected by the IRS", "Fix the record, then prepare again.", ct);

        await SendOnceAsync(
            TaxReturnAlert.FoundSent, [.. owed.Where(row => row.SentOutsideAtUtc is not null)],
            "1099 draft was already sent", "It was sent from TaxBandits. It was not deleted.", ct);

        await SendOnceAsync(
            TaxReturnAlert.Reset, [.. owed.Where(row => row.ResetAtUtc is not null && row.Status == TaxReturnStatus.Discarded)],
            "1099 draft removed", "TaxBandits no longer holds it. Prepare again.", ct);

        await SendOnceAsync(
            TaxReturnAlert.Reset, [.. owed.Where(row => row.ResetAtUtc is not null && row.Status != TaxReturnStatus.Discarded)],
            "1099 was not sent", "TaxBandits still showed a draft after a day. Check it and send again.", ct);

        var changed = await db.TaxReturns
            .Where(row => (row.Status == TaxReturnStatus.Filed || row.Status == TaxReturnStatus.Accepted)
                && row.EarningsChangedAtUtc != null
                && row.EarningsChangedAlertedAtUtc == null)
            .ToListAsync(ct);

        await SendRowsAsync(
            changed, "Earnings changed after filing", "Correct these returns in TaxBandits.",
            row => row.MarkEarningsAlerted(clock.GetUtcNow()), ct);
    }

    /// <summary>One condition on tracked returns, once each.</summary>
    public async Task SendReturnAlertAsync(
        TaxReturnAlert alert, IReadOnlyCollection<TaxReturn> rows, string title, string body, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        // A later run finds the condition again.
        if (held is null)
        {
            return;
        }

        // Another job may have stamped these since they were read.
        foreach (var row in rows)
        {
            await db.Entry(row).ReloadAsync(ct);
        }

        await SendOnceAsync(alert, rows, title, body, ct);
    }

    // The caller holds the alerts lock, which is not reentrant.
    private Task SendOnceAsync(
        TaxReturnAlert alert, IReadOnlyCollection<TaxReturn> rows, string title, string body, CancellationToken ct)
        => SendRowsAsync(
            [.. rows.Where(row => !row.IsAlerted(alert))], title, body,
            row => row.MarkAlerted(alert, clock.GetUtcNow()), ct);

    public async Task SendMailOrderedAsync(TaxFilingKey key, int count, CancellationToken ct)
    {
        // Nothing stamps this one, so it is posted even if the lock is not free.
        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        await TryPostAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Info,
                "1099 copies ordered by mail",
                "Bowlers who had not agreed to online delivery.",
                new Dictionary<string, string>
                {
                    ["Form"] = key.Form.Name,
                    ["TaxYear"] = key.TaxYear.ToString(CultureInfo.InvariantCulture),
                    ["Count"] = count.ToString(CultureInfo.InvariantCulture),
                }),
            ct);
    }

    private async Task SendFilingAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListByFilingAsync(filing.Id, ct);
        var refused = rows.Where(row => row.Status == TaxReturnStatus.Error
                && (filing.Kind != TaxFilingKind.Prepare || row.PreparedFilingId == filing.Id))
            .ToList();

        // A clean Prepare needs no post, only the stamp.
        if (filing.Kind == TaxFilingKind.File || filing.State == TaxFilingState.Failed || refused.Count > 0)
        {
            var failed = filing.State == TaxFilingState.Failed;
            var fields = new Dictionary<string, string>
            {
                ["FilingId"] = filing.Id.ToString(),
                ["Form"] = filing.Form.Name,
                ["TaxYear"] = filing.TaxYear.ToString(CultureInfo.InvariantCulture),
                ["Returns"] = filing.ReturnCount.ToString(CultureInfo.InvariantCulture),
                ["By"] = filing.RequestedBy,
            };

            if (failed)
            {
                fields["Failure"] = filing.FailureCode!.Name;
            }

            if (refused.Count > 0)
            {
                fields["Refused"] = DiscordFieldFormatter.JoinLines(
                    [.. refused.Select(row => $"{row.BowlerId}: {row.ErrorCode} {row.ErrorField}")]);
            }

            var alert = new DiscordAlert(
                failed || refused.Count > 0 ? DiscordAlertSeverity.Warning : DiscordAlertSeverity.Info,
                (failed, filing.Kind == TaxFilingKind.File) switch
                {
                    (true, _) => "1099 filing action failed",
                    (false, true) => "1099 returns sent",
                    _ => "TaxBandits refused 1099 drafts",
                },
                filing.FailureCode == TaxFilingFailure.NoCredit ? "Add TaxBandits credit and try again." : "See the 1099 Filing page.",
                fields);

            if (!await TryPostAsync(alert, ct))
            {
                return;
            }
        }

        filing.MarkAlerted(clock.GetUtcNow());
        await db.SaveOrConflictAsync(ct);
    }

    private async Task SendRowsAsync(
        IReadOnlyCollection<TaxReturn> rows, string title, string body, Action<TaxReturn> stamp, CancellationToken ct)
    {
        foreach (var batch in rows.Chunk(PerAlert))
        {
            var lines = batch.Select(row =>
                $"{row.Form.Name} {row.TaxYear} return {row.Id} bowler {row.BowlerId} {row.ErrorCode}".TrimEnd());

            var posted = await TryPostAsync(
                new DiscordAlert(
                    DiscordAlertSeverity.Warning, title, body,
                    new Dictionary<string, string> { ["Returns"] = DiscordFieldFormatter.JoinLines([.. lines]) }),
                ct);

            if (!posted)
            {
                return;
            }

            foreach (var row in batch)
            {
                stamp(row);
            }

            // A lost stamp means the post repeats, which is the safe side.
            await db.SaveOrConflictAsync(ct);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "A failed post is logged and sent again by a later run; it must not fail a filing job.")]
    private async Task<bool> TryPostAsync(DiscordAlert alert, CancellationToken ct)
    {
        try
        {
            await notifier.NotifyAsync(alert, ct);

            return true;
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogTaxFilingAlertFailed(exception.GetType().Name, alert.Title);

            return false;
        }
    }
}

internal static partial class TaxFilingAlertsLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Posting the tax filing alert {Title} failed: {ExceptionType}.")]
    public static partial void LogTaxFilingAlertFailed(
        this ILogger<TaxFilingAlerts> logger, string exceptionType, string title);
}
```

#### Audit log

##### src/Neba.Api/Auditing/TaxFilingAuditLog.cs

```csharp
using Audit.Core;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Auditing;

/// <summary>
/// One event per filing action: form, year, count and total. The actor and correlation id are added by
/// AuditEnrichmentAction. Never a name, address, SSN or reason.
/// </summary>
internal interface ITaxFilingAuditLog
{
    /// <summary>Tax:Prepare, Tax:File, Tax:Discard or Tax:Mail, from the filing's kind.</summary>
    Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken);

    Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken);

    Task RecordAutomaticMailAsync(TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken);

    Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken);
}

internal sealed class TaxFilingAuditLog(IAuditScopeFactory auditScopeFactory, TimeProvider clock)
    : ITaxFilingAuditLog
{
    public Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken)
    {
        var eventType = filing.Kind == TaxFilingKind.Prepare ? "Tax:Prepare"
            : filing.Kind == TaxFilingKind.File ? "Tax:File"
            : filing.Kind == TaxFilingKind.Discard ? "Tax:Discard"
            : "Tax:Mail";

        return WriteAsync(
            eventType,
            new
            {
                FilingId = filing.Id.ToString(),
                Form = filing.Form.Name,
                filing.TaxYear,
                Count = filing.ReturnCount,
                Total = filing.TotalAmount,
                At = filing.RequestedAtUtc,
            },
            cancellationToken);
    }

    public Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:WarningOverride",
            new
            {
                FilingId = filing.Id.ToString(),
                Form = filing.Form.Name,
                filing.TaxYear,
                BowlerId = bowlerId.ToString(),
                At = filing.RequestedAtUtc,
            },
            cancellationToken);

    public Task RecordAutomaticMailAsync(
        TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:Mail",
            new { Form = form.Name, TaxYear = taxYear, Count = count, Total = total, At = clock.GetUtcNow() },
            cancellationToken);

    public Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken)
        => WriteAsync(
            "Tax:MarkCorrected",
            new
            {
                ReturnId = taxReturn.Id.ToString(),
                Form = taxReturn.Form.Name,
                taxReturn.TaxYear,
                BowlerId = taxReturn.BowlerId.ToString(),
                At = taxReturn.CorrectedAtUtc,
            },
            cancellationToken);

    private async Task WriteAsync(string eventType, object fields, CancellationToken ct)
    {
        await using var scope = await auditScopeFactory.CreateAsync(
            new AuditScopeOptions { EventType = eventType, ExtraFields = fields, IsCreateAndSave = true },
            ct);
    }
}
```

##### src/Neba.Api/Auditing/AuditingConfiguration.cs (add in `AddAuditing`)

```csharp
            builder.Services.AddSingleton<ITaxFilingAuditLog, TaxFilingAuditLog>();
```

#### Job registration

##### TR/TaxReportingFeatureConfiguration.cs (add)

```csharp
    extension(WebApplication app)
    {
        /// <summary>The daily filing jobs. The status refresh turns itself on when there is work.</summary>
        public void UseTaxFilingJobs()
        {
            using var scope = app.Services.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>();

            scheduler.AddOrUpdateRecurring(PollConsentJob.RecurringJobId, new PollConsentJob(), PollConsentJob.Cron);
            scheduler.AddOrUpdateRecurring(
                OrderRequiredMailJob.RecurringJobId, new OrderRequiredMailJob(), OrderRequiredMailJob.Cron);
            scheduler.AddOrUpdateRecurring(
                CheckFiledEarningsJob.RecurringJobId, new CheckFiledEarningsJob(), CheckFiledEarningsJob.Cron);
        }
    }
```

##### src/Neba.Api/InfrastructureConfiguration.cs (`UseInfrastructure`, after `UseTaxBanditsConnectionCheckJob`)

```csharp
            app.UseTaxFilingJobs();
```

Handlers register by scanning; no per-job DI line.

#### Notes

Unverified:

- Nothing compiled or run.
- Hangfire round-trip of `TaxFilingId` in a job record. Domain events carry typed ids this way; add a serialization test.
- Hangfire PostgreSql removes a distributed lock older than its configured timeout. The limit was not checked; if a filing job could outlast it, the lock no longer protects it.
- `ListNeedingStatusAsync` and the status reply for a record deleted in the portal were not exercised. Accepted, Rejected, 402, 429 and `CONSENTED` were never seen.
- Whether `AuditEnrichmentAction` or `ResilientAuditDataProvider` needs anything for a new custom event type. The pattern copies `BowlerSsnAuditLog`.
- Accepted limit: the audit keeps the filing total in clear, as #299's security review asks; for one return that is the bowler's amount. `ExtraFields` are not classified.

Problems and choices to confirm:

- Accepted limit: a File across several submissions can be partly sent before "no credit"; the page says so.
- A consent read that fails does not stop the automatic mail order (mail is the legal fallback; cost about $1.85 a copy).
- A refused mail order is retried daily with no end; it alerts once per return.
- Recovery and the status job add one query (`ListUnfinishedFilingIdsAsync`) and change `ListFilingsToSettleAsync`: a finished Prepare or File is now owed a report until `alerted_at_utc` is set. Discard and Mail filings are stamped when made.
- A Filing row the vendor calls deleted becomes Discarded; a Filed row still a draft after 24 hours returns to Prepared. Both alert.
- A row still Preparing after the grace period: unknown drafts with its bowler's `PayeeRef` are deleted and the row is Discarded. If any match is not a draft, nothing is deleted (my reading for a mix) and it alerts.
- Jobs without a catch still let exceptions reach Hangfire, which records them whole. Our own log lines carry the type only.
- Tests (`test-writer`): the plan's groups 6 to 11 and 13, plus `[NoAutomaticRetry]` and id-only records for all six jobs, a queued Prepare older than 15 minutes is not abandoned, no listed record is ever adopted, a mix of draft and sent matches deletes nothing, a delete answered gone while still listed is unconfirmed, a whole-request `C00-000138` leaves rows Filing, refused rows stay Error on a failed call, a failed re-order keeps the mail marker, and a failed post is resent. Factories: the six job records.

### Test code

Not compiled. `T/` is `tests/Neba.Api.Tests/`, `F/` is `tests/Neba.TestFactory/`, `TR/` is `T/Features/TaxReporting/`. Files follow the drafted names.

#### Factories

##### F/TaxReporting/FilingActorFactory.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingActorFactory
{
    public const string ValidId = "01JZZZZZZZZZZZZZZZZZZZZZZZ";
    public const string ValidName = "staff@example.com";
    public static readonly DateTimeOffset ValidAcceptedAt = new(2027, 1, 10, 14, 55, 0, TimeSpan.Zero);

    public static FilingActor Create(string? id = null, string? name = null, DateTimeOffset? twoFactorAcceptedAt = null)
        => new(id ?? ValidId, name ?? ValidName, twoFactorAcceptedAt ?? ValidAcceptedAt);

    public static FilingActor CreateWithoutTwoFactor()
        => new(ValidId, ValidName, null);

    public static IReadOnlyCollection<FilingActor> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(Ulid.BogusString(faker), faker.Internet.Email()))];
    }
}
```

##### F/TaxReporting/TaxFilingFactory.cs

```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxFilingFactory
{
    public const int ValidTaxYear = 2026;
    public const int ValidReturnCount = 1;
    public const decimal ValidTotalAmount = 2_500m;
    public static readonly DateTimeOffset ValidAt = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static TaxFiling Create(
        TaxFilingKind? kind = null,
        TaxForm? form = null,
        int? taxYear = null,
        FilingActor? actor = null,
        int? returnCount = null,
        decimal? totalAmount = null,
        DateTimeOffset? requestedAt = null)
        => TaxFiling.Create(
            kind ?? TaxFilingKind.Prepare,
            form ?? TaxForm.Misc1099,
            taxYear ?? ValidTaxYear,
            actor ?? FilingActorFactory.Create(),
            returnCount ?? ValidReturnCount,
            totalAmount ?? ValidTotalAmount,
            requestedAt ?? ValidAt).Value;

    public static TaxFiling CreateRunning(TaxFilingKind? kind = null, int? returnCount = null, DateTimeOffset? at = null)
    {
        var filing = Create(kind: kind, returnCount: returnCount, requestedAt: at);
        filing.Start(at ?? ValidAt);

        return filing;
    }

    public static TaxFiling CreateCompleted(TaxFilingKind? kind = null, int? returnCount = null)
    {
        var filing = CreateRunning(kind, returnCount);
        filing.Complete(ValidAt);

        return filing;
    }

    public static TaxFiling CreateFailed(TaxFilingKind? kind = null, TaxFilingFailure? failure = null)
    {
        var filing = CreateRunning(kind);
        filing.Fail(failure ?? TaxFilingFailure.NotSent, ValidAt);

        return filing;
    }

    public static IReadOnlyCollection<TaxFiling> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            returnCount: faker.Random.Int(1, 50),
            totalAmount: faker.Random.Int(2_000, 90_000)))];
    }
}
```

##### F/TaxReporting/RecipientNameFactory.cs, RecipientAddressFactory.cs, ReturnAmountsFactory.cs, TaxReturnDraftInputFactory.cs

One class per file in the repo; shown together.

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.TaxReporting;

internal static class RecipientNameFactory
{
    public const string ValidFirstName = "John";
    public const string ValidLastName = "Doe";

    public static RecipientName Create(string? firstName = null, string? lastName = null, NameSuffix? suffix = null)
        => RecipientName.Create(firstName ?? ValidFirstName, lastName ?? ValidLastName, suffix).Value;

    public static IReadOnlyCollection<RecipientName> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.String2(8), faker.Random.String2(10)))];
    }
}

internal static class RecipientAddressFactory
{
    public static RecipientAddress Create(Address? address = null)
        => RecipientAddress.Create(address ?? AddressFactory.CreateUsAddress()).Value;

    public static IReadOnlyCollection<RecipientAddress> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            AddressFactory.CreateUsAddress(street: $"{faker.Random.Int(1, 999)} Main St")))];
    }
}

internal static class ReturnAmountsFactory
{
    public const decimal ValidPrizeMoney = 2_500m;

    public static ReturnAmounts Create(decimal? prizeMoney = null, decimal? seriesPayouts = null)
        => ReturnAmounts.Create(YearlyEarningsTotalFactory.Create(
            prizeMoney ?? ValidPrizeMoney, seriesPayouts ?? 0m)).Value;

    public static IReadOnlyCollection<ReturnAmounts> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Int(2_000, 9_000)))];
    }
}

internal static class TaxReturnDraftInputFactory
{
    public const string ValidEmail = "bowler@example.com";

    public static TaxReturnDraftInput Create(
        RecipientName? name = null,
        RecipientAddress? address = null,
        string? email = ValidEmail,
        ReturnAmounts? amounts = null,
        string? ssnHash = null)
        => new(
            name ?? RecipientNameFactory.Create(),
            address ?? RecipientAddressFactory.Create(),
            email,
            amounts ?? ReturnAmountsFactory.Create(),
            ssnHash ?? BowlerTaxProfileFactory.ValidSsnHash);

    public static IReadOnlyCollection<TaxReturnDraftInput> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            amounts: ReturnAmountsFactory.Create(faker.Random.Int(2_000, 9_000)),
            ssnHash: faker.Random.String2(43) + "="))];
    }
}
```

`YearlyEarningsTotalFactory.Create(prize, payouts)`: check its parameter names when compiling.

##### F/TaxReporting/TaxReturnFactory.cs

Every state is reached through domain methods.

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxReturnFactory
{
    public const string ValidSubmissionId = "submission-1";
    public static readonly DateTimeOffset ValidAt = TaxFilingFactory.ValidAt;

    public static TaxReturn Create(
        TaxFiling? prepare = null,
        BowlerId? bowlerId = null,
        TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null,
        string? addressOverrideReason = null,
        DateTimeOffset? at = null)
        => TaxReturn.Create(
            prepare ?? TaxFilingFactory.Create(),
            bowlerId ?? BowlerId.New(),
            draft ?? TaxReturnDraftInputFactory.Create(),
            delivery ?? DeliveryMethod.PostalOnly,
            addressIsVerified: addressOverrideReason is null,
            addressOverrideReason,
            at ?? ValidAt).Value;

    public static TaxReturn CreatePrepared(
        TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, string? submissionId = null, string? recordId = null, DateTimeOffset? at = null)
    {
        var row = Create(prepare, bowlerId, draft, delivery, at: at);
        row.RecordCreated(submissionId ?? ValidSubmissionId, recordId ?? $"record-{row.Id}", at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateFiling(
        TaxFiling file, TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, DateTimeOffset? at = null)
    {
        var row = CreatePrepared(prepare, bowlerId, draft, delivery, at: at);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateFiled(
        TaxFiling? file = null, TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null,
        DeliveryMethod? delivery = null, DateTimeOffset? at = null)
    {
        var row = CreateFiling(
            file ?? TaxFilingFactory.Create(kind: TaxFilingKind.File), prepare, bowlerId, draft, delivery, at);
        row.MarkFiled(at ?? ValidAt);

        return row;
    }

    public static TaxReturn CreateAccepted(TaxFiling? file = null, TaxFiling? prepare = null, DeliveryMethod? delivery = null)
    {
        var row = CreateFiled(file, prepare, delivery: delivery);
        row.Accept(ValidAt);

        return row;
    }

    public static TaxReturn CreateRejected(TaxFiling? file = null, TaxFiling? prepare = null)
    {
        var row = CreateFiled(file, prepare);
        row.Reject("F00-000001", "TIN", ValidAt);

        return row;
    }

    public static TaxReturn CreateError(
        TaxFiling? prepare = null, BowlerId? bowlerId = null, TaxReturnDraftInput? draft = null)
    {
        var row = Create(prepare, bowlerId, draft);
        row.RefuseCreate("F00-000001", "TIN", ValidAt);

        return row;
    }

    public static IReadOnlyCollection<TaxReturn> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);
        var prepare = TaxFilingFactory.Create(returnCount: count);

        return [.. TaxReturnDraftInputFactory.Bogus(count, seed)
            .Select(draft => CreatePrepared(prepare, new BowlerId(Ulid.BogusString(faker)), draft))];
    }
}
```

##### F/TaxReporting/FilingCandidateFactory.cs

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingCandidateFactory
{
    public static FilingCandidate Create(
        BowlerId? bowlerId = null,
        bool isAtOrOverThreshold = true,
        bool isLeftOut = false,
        bool hasSsnOnFile = true,
        TinStatus? tinStatus = null,
        bool tinPairChanged = false,
        RecipientNameFormat? name = null,
        Address? address = null,
        bool noAddress = false,
        bool addressCannotBeVerified = false,
        string? email = TaxReturnDraftInputFactory.ValidEmail,
        decimal? amount = null,
        string? ssnHash = null,
        bool sharesSsn = false)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            IsAtOrOverThreshold = isAtOrOverThreshold,
            IsLeftOut = isLeftOut,
            HasSsnOnFile = hasSsnOnFile,
            TinStatus = tinStatus ?? TinStatus.Verified,
            TinPairChanged = tinPairChanged,
            Name = name ?? RecipientNameFormat.Formatted(RecipientNameFactory.Create()),
            Address = noAddress ? null : address ?? AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            AddressCannotBeVerified = addressCannotBeVerified,
            Email = email,
            Earnings = YearlyEarningsTotalFactory.Create(amount ?? ReturnAmountsFactory.ValidPrizeMoney, 0m),
            SsnHash = hasSsnOnFile ? ssnHash ?? BowlerTaxProfileFactory.ValidSsnHash : null,
            SharesSsn = sharesSsn,
        };

    public static IReadOnlyCollection<FilingCandidate> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)), amount: faker.Random.Int(2_000, 9_000)))];
    }
}
```

##### F/TaxReporting/TaxFormAmountFactory.cs (edit)

```csharp
    public const decimal ValidAmount = 2_500m;

    public static TaxFormAmount Create(
        BowlerId? bowlerId = null, Name? name = null, decimal? amount = null, bool? hasSsnOnFile = null)
        => new(
            bowlerId ?? BowlerId.New(),
            name ?? NameFactory.Create(),
            YearlyEarningsTotalFactory.Create(amount ?? ValidAmount, 0m),
            hasSsnOnFile ?? true);
```

Keep the current `hasSsnOnFile` default if it differs.

##### F/TaxBandits/TaxBanditsSettingsFactory.cs (edit)

```csharp
    public const string ValidPayerBusinessId = "471409de-made-up-business";
    public const string ValidPayerContactFirstName = "Pat";
    public const string ValidPayerContactLastName = "Payer";
    public const string ValidPayerContactPhone = "8605550100";
    public const string ValidPayerContactEmail = "payer@example.com";

    // Add to Create's parameters: all string?, and
    //   string? tinPublicKey = null      (null sends PLAIN_TIN; the tokenized test passes a key)
    // Add to the initializer:
            PayerBusinessId = payerBusinessId ?? ValidPayerBusinessId,
            PayerContactFirstName = payerContactFirstName ?? ValidPayerContactFirstName,
            PayerContactLastName = payerContactLastName ?? ValidPayerContactLastName,
            PayerContactPhone = payerContactPhone ?? ValidPayerContactPhone,
            PayerContactEmail = payerContactEmail ?? ValidPayerContactEmail,
            TinPublicKey = tinPublicKey ?? string.Empty,
```

##### F/TaxReporting/ job record factories

The two jobs that carry an id, shown together (one file each in the repo). The four recurring jobs have no properties: each factory is `public static XxxJob Create() => new();` (`RefreshTaxReturnStatusJob`, `PollConsentJob`, `OrderRequiredMailJob`, `CheckFiledEarningsJob`).

```csharp
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;

namespace Neba.TestFactory.TaxReporting;

internal static class PrepareTaxReturnsJobFactory
{
    public static PrepareTaxReturnsJob Create(TaxFilingId? filingId = null) => new(filingId ?? TaxFilingId.New());

    public static IReadOnlyCollection<PrepareTaxReturnsJob> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(new TaxFilingId(Ulid.BogusString(faker))))];
    }
}

internal static class FileTaxReturnsJobFactory
{
    public static FileTaxReturnsJob Create(TaxFilingId? filingId = null) => new(filingId ?? TaxFilingId.New());

    public static IReadOnlyCollection<FileTaxReturnsJob> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(new TaxFilingId(Ulid.BogusString(faker))))];
    }
}
```

##### Contract and DTO factories (Verify and client tests)

`F/TaxReporting/`: `FilingReviewDtoFactory`, `FilingCandidateDtoFactory`, `LeftOutDtoFactory`, `FilingReturnDtoFactory`, `LatestFilingDtoFactory`, `TaxReturnCountsDtoFactory`, `TaxFilingDtoFactory`, `TaxFilingResultDtoFactory`, and one factory per new contract response and request. Generate with the `test-factory-generator` skill once the types compile. Every default is a constant, so snapshots stay fixed.

#### Test support

##### TR/RecordingBackgroundJobScheduler.cs

```csharp
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>Records what was asked for. Runs nothing.</summary>
internal sealed class RecordingBackgroundJobScheduler : IBackgroundJobScheduler
{
    public List<IBackgroundJob> Enqueued { get; } = [];
    public List<(IBackgroundJob Job, TimeSpan Delay)> Scheduled { get; } = [];
    public List<(string Id, string Cron)> Recurring { get; } = [];
    public List<string> Removed { get; } = [];

    public string Enqueue<TJob>(TJob job) where TJob : IBackgroundJob
    {
        Enqueued.Add(job);

        return "job";
    }

    public void EnqueueOnce<TJob>(TJob job, string deduplicationKey, TimeSpan window) where TJob : IBackgroundJob
        => throw new NotSupportedException();

    public string Schedule<TJob>(TJob job, TimeSpan delay) where TJob : IBackgroundJob
    {
        Scheduled.Add((job, delay));

        return "job";
    }

    public string Schedule<TJob>(TJob job, DateTimeOffset enqueueAt) where TJob : IBackgroundJob
        => throw new NotSupportedException();

    public void AddOrUpdateRecurring<TJob>(string recurringJobId, TJob job, string cronExpression) where TJob : IBackgroundJob
        => Recurring.Add((recurringJobId, cronExpression));

    public void RemoveRecurring(string recurringJobId) => Removed.Add(recurringJobId);

    public string ContinueJobWith<TJob>(string parentJobId, TJob job) where TJob : IBackgroundJob
        => throw new NotSupportedException();

    public bool Delete(string jobId) => throw new NotSupportedException();
}
```

##### TR/RecordingTaxFilingAuditLog.cs

```csharp
using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Tests.Features.TaxReporting;

internal sealed class RecordingTaxFilingAuditLog : ITaxFilingAuditLog
{
    public List<TaxFiling> Filings { get; } = [];
    public List<BowlerId> Overrides { get; } = [];
    public List<(int TaxYear, int Count, decimal Total)> AutomaticMail { get; } = [];
    public List<TaxReturnId> Corrected { get; } = [];

    public Task RecordFilingAsync(TaxFiling filing, CancellationToken cancellationToken)
    {
        Filings.Add(filing);

        return Task.CompletedTask;
    }

    public Task RecordWarningOverrideAsync(TaxFiling filing, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        Overrides.Add(bowlerId);

        return Task.CompletedTask;
    }

    public Task RecordAutomaticMailAsync(TaxForm form, int taxYear, int count, decimal total, CancellationToken cancellationToken)
    {
        AutomaticMail.Add((taxYear, count, total));

        return Task.CompletedTask;
    }

    public Task RecordMarkedCorrectedAsync(TaxReturn taxReturn, CancellationToken cancellationToken)
    {
        Corrected.Add(taxReturn.Id);

        return Task.CompletedTask;
    }
}
```

##### TR/TaxFilingSeed.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

internal sealed record SeededBowler(BowlerId Id, string Ssn);

internal static class TaxFilingSeed
{
    public const int Year = 2026;
    public static readonly DateTimeOffset Now = TaxFilingFactory.ValidAt;
    public static readonly TaxFilingKey Key = new(TaxForm.Misc1099, Year);

    public static FakeTimeProvider Clock() => new(Now);

    public static Mock<IInformationReturnFiler> Filer()
    {
        var filer = new Mock<IInformationReturnFiler>(MockBehavior.Strict);
        filer.SetupGet(f => f.IsPayerConfigured).Returns(true);
        filer.SetupGet(f => f.FilesRealReturns).Returns(false);
        filer.Setup(f => f.FormatRecipient(It.IsAny<Name>()))
            .Returns((Name name) => RecipientNameFormat.Formatted(
                RecipientName.Create(name.FirstName, name.LastName, name.Suffix).Value));

        return filer;
    }

    public static ITaxFormAmountSource[] Sources(AppDbContext db)
        => [new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)))];

    public static FilingCandidateReader Reader(AppDbContext db, IInformationReturnFiler filer)
        => new(db, TinTestServices.Profiles(db), Sources(db), filer);

    public static FilingLock Lock() => new(TinTestLocks.Granting().Object);

    /// <summary>
    /// A ready year with one completed tournament, and one fileable bowler per prize: US address, email, SSN on file
    /// and a verified tax profile. Pass <paramref name="seal"/> to store real ciphertext.
    /// </summary>
    public static async Task<IReadOnlyList<SeededBowler>> BowlersAsync(
        AppDbContextFixture fixture,
        IReadOnlyList<(string First, string Last, string Ssn, decimal Prize)> people,
        CancellationToken ct,
        Func<string, Task<string>>? seal = null)
    {
        var season = TaxReportingSeed.WideSeason();
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var hasher = TestBowlerPii.CreateHasher();

        var bowlers = people.Select((person, index) => BowlerFactory.Create(
            name: NameFactory.Create(person.First, person.Last),
            address: address,
            emailAddress: EmailAddressFactory.Create($"bowler{index}@example.com"))).ToList();

        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(Year, 6, 6),
            endDate: new DateOnly(Year, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            resultsRecordedAt: new DateTimeOffset(Year, 6, 8, 0, 0, 0, TimeSpan.Zero),
            results: [.. bowlers.Select((bowler, index) => TournamentResultFactory.Create(
                bowlerId: bowler.Id, place: index + 1, prizeMoney: people[index].Prize))]);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(bowlers);
        db.Tournaments.Add(tournament);

        for (var index = 0; index < people.Count; index++)
        {
            var ssn = people[index].Ssn;
            var ciphertext = seal is null ? null : await seal(ssn);

            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlers[index].Id, ssn, ciphertext));
            db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateWebsiteOwned(
                bowlers[index].Id,
                TinPairHash.Compute(hasher, bowlers[index].Name, TestBowlerPii.Hash(ssn)),
                Guid.NewGuid()));
        }

        await db.SaveChangesAsync(ct);

        return [.. bowlers.Select((bowler, index) => new SeededBowler(bowler.Id, people[index].Ssn))];
    }

    public static Task<IReadOnlyList<SeededBowler>> OneBowlerAsync(AppDbContextFixture fixture, CancellationToken ct)
        => BowlersAsync(fixture, [("Ann", "Archer", "523456781", 2_500m)], ct);

    /// <summary>Saves a finished Prepare filing and one draft per bowler, built from the same read File uses.</summary>
    public static async Task<IReadOnlyList<TaxReturnId>> DraftsAsync(
        AppDbContextFixture fixture, IReadOnlyList<SeededBowler> bowlers, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var rows = await Reader(db, Filer().Object)
            .ReadAsync(TaxForm.Misc1099, Year, [.. bowlers.Select(b => b.Id)], ct);
        var prepare = TaxFilingFactory.CreateCompleted(returnCount: bowlers.Count);
        prepare.MarkAlerted(Now);

        var drafts = rows.Select(row => TaxReturnFactory.CreatePrepared(
            prepare, row.Candidate.BowlerId, FilingCandidateRules.DraftInput(row.Candidate)!)).ToList();

        db.TaxFilings.Add(prepare);
        db.TaxReturns.AddRange(drafts);
        await db.SaveChangesAsync(ct);

        return [.. drafts.Select(d => d.Id)];
    }

    public static async Task SaveAsync(
        AppDbContextFixture fixture, IEnumerable<TaxFiling> filings, IEnumerable<TaxReturn> returns, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        db.TaxFilings.AddRange(filings);
        await db.SaveChangesAsync(ct);
        db.TaxReturns.AddRange(returns);
        await db.SaveChangesAsync(ct);
    }

    public static async Task<List<TaxReturn>> ReturnsAsync(AppDbContextFixture fixture, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.TaxReturns.AsNoTracking().ToListAsync(ct);
    }

    public static async Task<List<TaxFiling>> FilingsAsync(AppDbContextFixture fixture, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.TaxFilings.AsNoTracking().ToListAsync(ct);
    }
}
```

Tests that seed returns directly (not through `DraftsAsync`) need a saved bowler: use `OneBowlerAsync` and pass its id. Each live return needs its own `SsnHash` (unique index).

##### T/TaxBandits/LostReplyHandler.cs

```csharp
namespace Neba.Api.Tests.TaxBandits;

/// <summary>Sends the request, so the stand-in server acts on it, then drops the reply.</summary>
internal sealed class LostReplyHandler(string pathEnd) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (!request.RequestUri!.AbsolutePath.EndsWith(pathEnd, StringComparison.OrdinalIgnoreCase))
        {
            return response;
        }

        response.Dispose();

        throw new HttpRequestException(HttpRequestError.ResponseEnded, "Reply lost (test).");
    }
}
```

##### T/TaxBandits/TaxBanditsServer.cs (edits)

```csharp
    private const string FilingPath = "/v2.0.0/";

    public TaxBanditsHosts Hosts
        => new(new($"{_server.Url}{TokenPath}"), new($"{_server.Url}{ApiPath}"), new($"{_server.Url}{FilingPath}"));

    public IReadOnlyList<IRequestMessage> ApiRequests
        => [.. Requests.Where(request => request.Path.StartsWith(ApiPath, StringComparison.Ordinal)
            || request.Path.StartsWith(FilingPath, StringComparison.Ordinal))];

    public IReadOnlyList<IRequestMessage> RequestsTo(string pathEnd)
        => [.. Requests.Where(request => request.Path.EndsWith(pathEnd, StringComparison.Ordinal))];

    public TaxBanditsServer Create(int status, string body = "")
        => Reply(Filing("form1099misc/create").UsingPost(), status, body);

    /// <summary>Answers each create with one success row per return sent.</summary>
    public TaxBanditsServer CreateSucceeds(string submissionId = "submission-1")
    {
        _server.Given(Filing("form1099misc/create").UsingPost()).RespondWith(
            Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
                .WithBody(request =>
                {
                    using var sent = JsonDocument.Parse(request.Body!);
                    var rows = sent.RootElement.GetProperty("ReturnData").EnumerateArray()
                        .Select(row => row.GetProperty("SequenceId").GetString())
                        .Select(id => new { SequenceId = id, RecordId = $"record-{id}" });

                    return JsonSerializer.Serialize(new
                    {
                        SubmissionId = submissionId,
                        Form1099Records = new { SuccessRecords = rows },
                    });
                }));

        return this;
    }

    public TaxBanditsServer Transmit(int status, string body = "")
        => Reply(Filing("Form1099/transmit").UsingPost(), status, body);

    public TaxBanditsServer Delete(int status, string body = "")
        => Reply(Filing("Form1099/delete").UsingDelete(), status, body);

    public TaxBanditsServer ReturnStatus(int status, string body = "")
        => Reply(Filing("Form1099/status").UsingGet(), status, body);

    public TaxBanditsServer List(int status, string body = "")
        => Reply(Filing("form1099/list").UsingPost(), status, body);

    public TaxBanditsServer Tokenize(int status, string body = "")
        => Reply(Filing("Utility/TINTokenization").UsingPost(), status, body);

    public TaxBanditsServer Consent(int status, string body = "")
        => Reply(Request.Create().WithPath($"{ApiPath}OnlineAccess/Status").UsingPost(), status, body);

    public TaxBanditsServer Mail(int status, string body = "")
        => Reply(Request.Create().WithPath($"{ApiPath}Utility/RequestPostalByRecordId").UsingPost(), status, body);

    private static IRequestBuilder Filing(string path) => Request.Create().WithPath($"{FilingPath}{path}");
```

##### T/TaxBandits/TaxBanditsHarness.cs (edits)

Add to the in-memory settings `TaxBandits:PayerBusinessId`, `PayerContactFirstName`, `PayerContactLastName`, `PayerContactPhone`, `PayerContactEmail`, `TinPublicKey`, from a new ctor parameter `TaxBanditsSettings? settings = null`. Add a ctor parameter `DelegatingHandler? filingHandler = null`, added with `AddHttpMessageHandler(() => filingHandler)` to `TaxBanditsConfiguration.FilingClient`, and:

```csharp
    public IInformationReturnFiler Filer => _scope.ServiceProvider.GetRequiredService<IInformationReturnFiler>();
```

with `builder.Services.AddScoped<IInformationReturnFiler, TaxBanditsReturnFiler>()` if `AddTaxBandits` does not register it.

#### Edits existing tests need

| File | Edit |
|---|---|
| `T/Architecture/SsnSecretAccessTests.cs` | Add `typeof(TaxBanditsReturnFiler).FullName!` to the expected list. |
| `T/TaxBandits/TaxBanditsHostsTests.cs` | Add a `filingUrl` argument: Sandbox `https://testapi.taxbandits.com/v2.0.0/`, Live `https://api.taxbandits.com/v2.0.0/`; assert `hosts.FilingApi`. |
| `T/TaxBandits/TaxBanditsSettingsValidatorTests.cs` | Cases for the six new keys (listed below). |
| `T/Security/.../SecurityRoleSeederTests.cs` | Add `Permissions.FileTaxReturns` after `Permissions.VerifyTin` in the Webmaster and Manager arrays. |
| `PermissionsTests.cs` (`FromValue_ShouldReturnTaxPermissions`) | `[InlineData("Tax.File", "File Tax Returns", TestDisplayName = "File tax returns")]` |
| `PiiVaultAccessTests.cs` | `InlineData` for `TaxBandits--PayerBusinessId`, `--PayerContactFirstName`, `--PayerContactLastName`, `--PayerContactPhone`, `--PayerContactEmail`. |
| `AuditClassificationInventoryTests`, `BowlerForeignKeyInventoryTests` `.verified.txt` | Accept the new `financial.tax_returns` and `tax_filings` lines; read the diff: every name, address, email, hash, amount and reason must show as private. |
| `TaxReportingFeatureConfigurationTests.cs` | `InlineData` for each new service (`FilingLock`, `FilingActorReader`, `FilingCandidateReader`, `VendorDraftChecker`, `DraftDiscarder`, `MailOrderer`, `TaxFilingAlerts`, `TinSsnReader`). |
| `TinCheckCandidatesTests`, `CheckAllUnverifiedTins*Tests` | Compile after the `TaxFormAmountFactory` change; strict `ITaxFormAmountSource` mocks need no new setup (those paths call `ListReportableAsync` only). |
| `TaxReportingSeed`/reader tests calling `ListAtOrOverAsync` | Return type is now `IReadOnlyList<TaxFormAmount>` with `Earnings`; `.Amount` still works. |

`T/Features/Bowlers/BowlerContactExposureTests.cs`, `LeftOutReasons_ShouldBeServedOnlyBehindViewTaxReadiness`: two endpoints now serve them.

```csharp
        serving.ShouldBe([typeof(GetFilingReviewEndpoint), typeof(ListYearlyEarningsEndpoint)], ignoreOrder: true);

        var review = Factory.Create<GetFilingReviewEndpoint>(
            new Mock<IQueryHandler<GetFilingReviewQuery, FilingReviewDto>>(MockBehavior.Strict).Object);
        review.Definition.AllowedPolicies.ShouldNotBeNull();
        review.Definition.AllowedPolicies.ShouldBe([Permissions.ViewTaxReadiness.PolicyName]);
```

Keep the existing endpoint's assertions; match the file's own names for `serving` and the guard list.

#### Guard tests: domain

##### TR/Domain/TaxReturnGuardTests.cs

```csharp
using ErrorOr;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReturnGuardTests
{
    private static readonly DateTimeOffset At = TaxReturnFactory.ValidAt;

    [Fact(DisplayName = "A filed return should refuse every step that would send it again")]
    public void FiledReturn_ShouldRefuseASecondSend()
    {
        // Arrange
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file);
        var again = TaxFilingFactory.Create(kind: TaxFilingKind.File);

        // Act
        var stamped = row.StampForFiling(again);
        var marked = row.MarkFiling(file.Id, At);

        // Assert
        stamped.IsError.ShouldBeTrue();
        marked.IsError.ShouldBeTrue();
        row.Status.ShouldBe(TaxReturnStatus.Filed);
        row.FiledFilingId.ShouldBe(file.Id);
    }

    [Fact(DisplayName = "MarkFiling should refuse a draft stamped for another filing")]
    public void MarkFiling_ShouldRefuseAnotherFiling()
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        row.StampForFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File));
        var other = TaxFilingFactory.Create(kind: TaxFilingKind.File);

        // Act
        var result = row.MarkFiling(other.Id, At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.FilingMismatch);
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
    }

    [Theory(DisplayName = "Discard should refuse a return that was, or may have been, sent")]
    [InlineData("filing", TestDisplayName = "Filing")]
    [InlineData("filed", TestDisplayName = "Filed")]
    [InlineData("accepted", TestDisplayName = "Accepted")]
    [InlineData("rejected", TestDisplayName = "Rejected")]
    [InlineData("preparing", TestDisplayName = "Preparing")]
    public void Discard_ShouldRefuse(string state)
    {
        // Arrange
        var row = state switch
        {
            "filing" => TaxReturnFactory.CreateFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File)),
            "filed" => TaxReturnFactory.CreateFiled(),
            "accepted" => TaxReturnFactory.CreateAccepted(),
            "rejected" => TaxReturnFactory.CreateRejected(),
            _ => TaxReturnFactory.Create(),
        };
        var before = row.Status;

        // Act
        var result = row.Discard(TaxFilingFactory.Create(kind: TaxFilingKind.Discard), At);

        // Assert
        row.CanDiscard.ShouldBeFalse();
        result.FirstError.ShouldBe(TaxReturnErrors.NotDraft);
        row.Status.ShouldBe(before);
    }

    [Theory(DisplayName = "AbandonLost should wait out the recovery grace period")]
    [InlineData(14, false, TestDisplayName = "Before 15 minutes")]
    [InlineData(15, true, TestDisplayName = "At 15 minutes")]
    public void AbandonLost_ShouldWaitForGrace(int minutes, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.Create(at: At);

        // Act
        var result = row.AbandonLost(At.AddMinutes(minutes));

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Discarded : TaxReturnStatus.Preparing);
    }

    [Theory(DisplayName = "A removed orphan draft should discard the row only after the grace period, and owe an alert")]
    [InlineData(14, false, TestDisplayName = "Before 15 minutes")]
    [InlineData(15, true, TestDisplayName = "At 15 minutes")]
    public void DiscardAfterOrphanDelete_ShouldWaitForGrace(int minutes, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.Create(at: At);
        var now = At.AddMinutes(minutes);

        // Act
        var result = row.DiscardAfterOrphanDelete(now);

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Discarded : TaxReturnStatus.Preparing);
        row.ResetAtUtc.ShouldBe(allowed ? now : null);
    }

    [Theory(DisplayName = "A record deleted at the vendor should discard only a row whose send is unclear")]
    [InlineData("filing", true, TestDisplayName = "Filing")]
    [InlineData("prepared", false, TestDisplayName = "Prepared")]
    [InlineData("filed", false, TestDisplayName = "Filed")]
    [InlineData("accepted", false, TestDisplayName = "Accepted")]
    public void DiscardDeletedAtVendor_ShouldNeedFiling(string state, bool allowed)
    {
        // Arrange
        var row = state switch
        {
            "filing" => TaxReturnFactory.CreateFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File)),
            "prepared" => TaxReturnFactory.CreatePrepared(),
            "filed" => TaxReturnFactory.CreateFiled(),
            _ => TaxReturnFactory.CreateAccepted(),
        };

        // Act
        var result = row.DiscardDeletedAtVendor(At);

        // Assert
        result.IsError.ShouldBe(!allowed);
        (row.Status == TaxReturnStatus.Discarded).ShouldBe(allowed);
        (row.ResetAtUtc is not null).ShouldBe(allowed);
    }

    [Theory(DisplayName = "A filed return should go back to Prepared only after a day")]
    [InlineData(23, false, TestDisplayName = "Before 24 hours")]
    [InlineData(24, true, TestDisplayName = "At 24 hours")]
    public void ReturnToPrepared_ShouldWaitADay(int hours, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(null, At);

        // Act
        var result = row.ReturnToPrepared(At.AddHours(hours));

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Prepared : TaxReturnStatus.Filed);
        (row.MailRequestedAtUtc is null).ShouldBe(allowed);
        (row.ResetAtUtc is not null).ShouldBe(allowed);
    }

    [Theory(DisplayName = "Only a Filed return should go back to Prepared")]
    [InlineData(true, TestDisplayName = "Accepted")]
    [InlineData(false, TestDisplayName = "Rejected")]
    public void ReturnToPrepared_ShouldRefuseSettled(bool accepted)
    {
        // Arrange
        var row = accepted ? TaxReturnFactory.CreateAccepted() : TaxReturnFactory.CreateRejected();

        // Act
        var result = row.ReturnToPrepared(At.AddDays(30));

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "A second reset should owe a new alert")]
    public void Reset_ShouldOweAlertAgain()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();
        row.ReturnToPrepared(At.AddDays(1));
        row.MarkAlerted(TaxReturnAlert.Reset, At.AddDays(1));
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, At.AddDays(1));
        row.MarkFiled(At.AddDays(1));

        // Act
        row.ReturnToPrepared(At.AddDays(2));

        // Assert
        row.IsAlerted(TaxReturnAlert.Reset).ShouldBeFalse();
    }

    [Theory(DisplayName = "RequestMail should not repeat an unclear order unless staff ask after a day")]
    [InlineData(false, 48, false, TestDisplayName = "Automatic, never")]
    [InlineData(true, 23, false, TestDisplayName = "Staff, too soon")]
    [InlineData(true, 24, true, TestDisplayName = "Staff, after a day")]
    public void RequestMail_ShouldGuardAnUnclearOrder(bool byStaff, int hoursLater, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(null, At);
        var filing = byStaff ? TaxFilingFactory.Create(kind: TaxFilingKind.Mail) : null;

        // Act
        var result = row.RequestMail(filing, At.AddHours(hoursLater));

        // Assert
        result.IsError.ShouldBe(!allowed);
        if (!allowed)
        {
            result.FirstError.ShouldBe(TaxReturnErrors.MailResultUnknown);
        }
    }

    [Theory(DisplayName = "Only a queued filing should start")]
    [InlineData("running", TestDisplayName = "Running")]
    [InlineData("completed", TestDisplayName = "Completed")]
    [InlineData("failed", TestDisplayName = "Failed")]
    public void Start_ShouldRefuseASecondRun(string state)
    {
        // Arrange
        var filing = state switch
        {
            "running" => TaxFilingFactory.CreateRunning(),
            "completed" => TaxFilingFactory.CreateCompleted(),
            _ => TaxFilingFactory.CreateFailed(),
        };

        // Act
        var result = filing.Start(At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotQueued);
    }

    [Fact(DisplayName = "A filing should need an actor whose two-factor code was accepted")]
    public void Create_ShouldRequireTwoFactor()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxFiling.Create(
            TaxFilingKind.File, TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, actor, 1, 2_500m, At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotAuthorized);
    }

    [Theory(DisplayName = "Sent values should never print")]
    [InlineData("name", TestDisplayName = "Name")]
    [InlineData("address", TestDisplayName = "Address")]
    [InlineData("amounts", TestDisplayName = "Amounts")]
    [InlineData("draft", TestDisplayName = "Draft input")]
    public void ToString_ShouldRedact(string kind)
    {
        // Arrange
        object value = kind switch
        {
            "name" => RecipientNameFactory.Create(),
            "address" => RecipientAddressFactory.Create(),
            "amounts" => ReturnAmountsFactory.Create(),
            _ => TaxReturnDraftInputFactory.Create(),
        };

        // Act
        var text = value.ToString();

        // Assert
        text.ShouldBe("[REDACTED]");
    }
}
```

#### Guard tests: persistence

##### T/Database/Configurations/TaxReturnGuardConfigurationTests.cs

```csharp
using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
[Collection<AppDbContextFixture>]
public sealed class TaxReturnGuardConfigurationTests(AppDbContextFixture fixture) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = "The database should allow one live return per bowler and per SSN for a form and year")]
    [InlineData(true, TestDisplayName = "Same bowler")]
    [InlineData(false, TestDisplayName = "Same SSN, another bowler")]
    public async Task UniqueIndex_ShouldRefuseASecondLiveReturn(bool sameBowler)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 2_500m)], ct);
        var prepare = TaxFilingFactory.Create(returnCount: 2);
        var draft = TaxReturnDraftInputFactory.Create();
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id, draft)], ct);

        await using var db = fixture.CreateDbContext();
        var otherFiling = TaxFilingFactory.Create();
        var second = sameBowler
            ? TaxReturnFactory.Create(otherFiling, bowlers[0].Id,
                TaxReturnDraftInputFactory.Create(ssnHash: BowlerTaxProfileFactory.OtherSsnHash))
            : TaxReturnFactory.Create(otherFiling, bowlers[1].Id, draft);
        db.TaxFilings.Add(otherFiling);
        db.TaxReturns.Add(second);

        // Act
        var save = () => db.SaveChangesAsync(ct);

        // Assert
        await save.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Fact(DisplayName = "A second writer of the same return should fail on the row version")]
    public async Task RowVersion_ShouldRefuseAStaleWrite()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var mine = await first.TaxReturns.SingleAsync(ct);
        var theirs = await second.TaxReturns.SingleAsync(ct);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var discard = TaxFilingFactory.Create(kind: TaxFilingKind.Discard);
        first.TaxFilings.Add(file);
        mine.StampForFiling(file);
        second.TaxFilings.Add(discard);
        theirs.Discard(discard, TaxFilingSeed.Now);
        await first.SaveChangesAsync(ct);

        // Act
        var save = () => second.SaveChangesAsync(ct);

        // Assert
        await save.ShouldThrowAsync<DbUpdateConcurrencyException>();
    }
}
```

The other fixture tests in the repo use `IClassFixture` with `[Collection]` omitted or present; copy whichever the neighbor uses.

#### Guard tests: requests (no double filing)

##### TR/FileTaxReturns/FileTaxReturnsCommandHandlerTests.cs

```csharp
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();
    private readonly StubStoredSessionReader _sessions = new()
    {
        Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
    };

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private FileTaxReturnsCommandHandler Handler(AppDbContext db)
        => new(db, TaxFilingSeed.Lock(), new FilingActorReader(_sessions),
            TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)),
            _audit, _scheduler, TaxFilingSeed.Clock());

    private static FileTaxReturnsCommand Command(int expected = 1)
        => new(TaxForm.Misc1099, TaxFilingSeed.Year, expected, new FilingCaller(Ulid.NewUlid(), "staff@example.com"));

    private async Task DraftAsync(CancellationToken ct)
        => await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);

    [Fact(DisplayName = "A second File should be refused while the first is queued, and only one job should exist")]
    public async Task HandleAsync_ShouldRefuseSecondFile()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        await Handler(first).HandleAsync(Command(), ct);

        // Act
        var result = await Handler(second).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Running);
        _scheduler.Enqueued.OfType<FileTaxReturnsJob>().Count().ShouldBe(1);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).Count(f => f.Kind == TaxFilingKind.File).ShouldBe(1);
    }

    [Fact(DisplayName = "File should refuse when another request holds the lock")]
    public async Task HandleAsync_ShouldRefuse_WhenLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tax-filing:Misc1099:2026", FilingLock.RequestWait, ct))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var handler = new FileTaxReturnsCommandHandler(
            db, new FilingLock(locks.Object), new FilingActorReader(_sessions),
            TaxFilingSeed.Reader(db, TaxFilingSeed.Filer().Object),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), _audit, _scheduler, TaxFilingSeed.Clock());

        // Act
        var result = await handler.HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Busy);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "File should refuse a count that differs from what staff saw")]
    public async Task HandleAsync_ShouldRefuseCountDifference()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(expected: 2), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.CountDiffers);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "File should refuse a user whose stored session has no two-factor code")]
    public async Task HandleAsync_ShouldRefuseWithoutStoredCode()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await DraftAsync(ct);
        _sessions.Record = StoredRefreshTokenFactory.Create();
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotAuthorized);
        _scheduler.Enqueued.ShouldBeEmpty();
    }
}
```

Add `using Moq;` and `using Neba.Api.BackgroundJobs;`. Check the lock key's form name (`TaxForm.Misc1099.Name`) when compiling.

##### TR/PrepareTaxReturns/PrepareTaxReturnsCommandHandlerTests.cs

```csharp
using ErrorOr;

using Moq;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private PrepareTaxReturnsCommandHandler Handler(AppDbContext db)
        => new(db, TaxFilingSeed.Lock(),
            new FilingActorReader(new StubStoredSessionReader
            {
                Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
            }),
            TaxFilingSeed.Reader(db, _filer.Object),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)),
            new VendorDraftChecker(_filer.Object), _filer.Object,
            new RecordingTaxFilingAuditLog(), _scheduler, TaxFilingSeed.Clock());

    private static PrepareTaxReturnsCommand Command()
        => new()
        {
            Form = TaxForm.Misc1099,
            TaxYear = TaxFilingSeed.Year,
            OverrideReasons = new Dictionary<BowlerId, string>(),
            Caller = new FilingCaller(Ulid.NewUlid(), "staff@example.com"),
        };

    [Fact(DisplayName = "Prepare should not draft a bowler who already has a live return")]
    public async Task HandleAsync_ShouldSkipLiveReturn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.NothingToPrepare);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Count.ShouldBe(1);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A second Prepare should be refused while the first is queued")]
    public async Task HandleAsync_ShouldRefuseSecondPrepare()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        await Handler(first).HandleAsync(Command(), ct);

        // Act
        var result = await Handler(second).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Running);
        _scheduler.Enqueued.OfType<PrepareTaxReturnsJob>().Count().ShouldBe(1);
    }

    [Theory(DisplayName = "Prepare should not delete or replace a refused draft the vendor says was sent or cannot confirm")]
    [InlineData(true, TestDisplayName = "Vendor says sent")]
    [InlineData(false, TestDisplayName = "Vendor does not answer")]
    public async Task HandleAsync_ShouldKeepRow_WhenNotConfirmedDraft(bool sent)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var row = TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id);
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, TaxFilingSeed.Now);
        row.RefuseTransmit("F00-000001", "TIN", TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), ct))
            .ReturnsAsync(sent
                ? new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
                    [new(row.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted))])
                : new FilerReply<VendorReturnStatus>(FilerCallOutcome.Unknown, []));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert (DeleteAsync has no setup, so a delete throws)
        result.FirstError.ShouldBe(TaxFilingRequestErrors.NothingToPrepare);
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem();
        saved.Status.ShouldBe(sent ? TaxReturnStatus.Filed : TaxReturnStatus.Error);
        _scheduler.Enqueued.ShouldBeEmpty();
    }
}
```

#### Guard tests: jobs

##### TR/PrepareTaxReturns/PrepareTaxReturnsJobHandlerTests.cs

```csharp
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private PrepareTaxReturnsJobHandler Handler(AppDbContext db)
    {
        var clock = TaxFilingSeed.Clock();

        return new(db, TaxFilingSeed.Lock(), new TinSsnReader(db), _filer.Object,
            new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                NullLogger<TaxFilingAlerts>.Instance),
            _scheduler, clock);
    }

    private async Task<(TaxFiling Filing, TaxReturn Row)> QueueAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var filing = TaxFilingFactory.Create();
        var row = TaxReturnFactory.Create(filing, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [filing], [row], ct);

        return (filing, row);
    }

    private async Task RunAsync(TaxFilingId id, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        await Handler(db).ExecuteAsync(new PrepareTaxReturnsJob(id), ct);
    }

    [Fact(DisplayName = "Running the Prepare job twice should create drafts once")]
    public async Task ExecuteAsync_ShouldCreateOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.Completed,
                [new(row.Id, FilerReturnOutcome.Done, new CreatedReturn("submission-1", "record-1"))]));
        await RunAsync(filing.Id, ct);

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        _filer.Verify(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct), Times.Once);
    }

    [Fact(DisplayName = "A lost create reply should leave the row Preparing and fail the filing as unknown")]
    public async Task ExecuteAsync_ShouldKeepRow_WhenReplyLost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.Unknown, []));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem().Status.ShouldBe(TaxReturnStatus.Preparing);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem()
            .FailureCode.ShouldBe(TaxFilingFailure.ResultUnknown);
    }

    [Fact(DisplayName = "A refused row should stay Error when the whole create call also fails")]
    public async Task ExecuteAsync_ShouldKeepRefusedRow_WhenCallFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 2_500m)], ct);
        var filing = TaxFilingFactory.Create(returnCount: 2);
        var refused = TaxReturnFactory.Create(filing, bowlers[0].Id);
        var unsent = TaxReturnFactory.Create(
            filing, bowlers[1].Id, TaxReturnDraftInputFactory.Create(ssnHash: BowlerTaxProfileFactory.OtherSsnHash));
        await TaxFilingSeed.SaveAsync(fixture, [filing], [refused, unsent], ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.NotSent,
                [new(refused.Id, FilerReturnOutcome.Refused, Error: new FilerError("SsnChanged", "TIN"))]));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        var rows = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ToDictionary(row => row.Id);
        rows[refused.Id].Status.ShouldBe(TaxReturnStatus.Error);
        rows[refused.Id].ErrorCode.ShouldBe("SsnChanged");
        rows[unsent.Id].Status.ShouldBe(TaxReturnStatus.Discarded);
    }

    [Fact(DisplayName = "A filing already running should send nothing")]
    public async Task ExecuteAsync_ShouldSendNothing_WhenAlreadyRunning()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var filing = TaxFilingFactory.CreateRunning();
        await TaxFilingSeed.SaveAsync(fixture, [filing], [TaxReturnFactory.Create(filing, bowlers[0].Id)], ct);

        // Act
        await RunAsync(filing.Id, ct);

        // Assert (CreateAsync has no setup, so a call throws)
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem().State.ShouldBe(TaxFilingState.Running);
    }
}
```

##### TR/FileTaxReturns/FileTaxReturnsJobHandlerTests.cs

```csharp
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Tests.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

using Microsoft.EntityFrameworkCore;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private FileTaxReturnsJobHandler Handler(AppDbContext db, IInformationReturnFiler? filer = null)
    {
        var clock = TaxFilingSeed.Clock();
        var sender = filer ?? _filer.Object;

        return new(db, TaxFilingSeed.Lock(), TaxFilingSeed.Reader(db, sender),
            new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), sender,
            new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                NullLogger<TaxFilingAlerts>.Instance),
            _scheduler, clock);
    }

    // Drafts stamped with a queued File filing, as the request leaves them.
    private async Task<(TaxFilingId Filing, TaxReturnId Row)> QueueAsync(CancellationToken ct)
    {
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        await using var db = fixture.CreateDbContext();
        var draft = await db.FindTaxReturnAsync(ids[0], ct);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        db.TaxFilings.Add(file);
        draft!.StampForFiling(file);
        await db.SaveChangesAsync(ct);

        return (file.Id, ids[0]);
    }

    private async Task RunAsync(TaxFilingId id, CancellationToken ct, IInformationReturnFiler? filer = null)
    {
        await using var db = fixture.CreateDbContext();
        await Handler(db, filer).ExecuteAsync(new FileTaxReturnsJob(id), ct);
    }

    private void Transmits(FilerReply<FilerDone> reply)
        => _filer.Setup(f => f.TransmitAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reply);

    private async Task<(TaxReturn Row, TaxFiling File)> ReadAsync(CancellationToken ct)
        => ((await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single(),
            (await TaxFilingSeed.FilingsAsync(fixture, ct)).Single(f => f.Kind == TaxFilingKind.File));

    [Fact(DisplayName = "Running the File job twice should transmit once")]
    public async Task ExecuteAsync_ShouldTransmitOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.Completed, [new(row, FilerReturnOutcome.Done, new FilerDone())]));
        await RunAsync(filing, ct);

        // Act
        await RunAsync(filing, ct);

        // Assert
        _filer.Verify(
            f => f.TransmitAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        (await ReadAsync(ct)).Row.Status.ShouldBe(TaxReturnStatus.Filed);
    }

    [Theory(DisplayName = "The File job should leave a row Filing when the result is unknown, and Prepared when nothing was sent")]
    [InlineData("Unknown", "Filing", "ResultUnknown", TestDisplayName = "Unknown")]
    [InlineData("NotSent", "Prepared", "NotSent", TestDisplayName = "Not sent")]
    [InlineData("NoCredit", "Prepared", "NoCredit", TestDisplayName = "No credit")]
    [InlineData("RateLimited", "Prepared", "RateLimited", TestDisplayName = "Rate limited")]
    public async Task ExecuteAsync_ShouldSettleByOutcome(string outcome, string status, string failure)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        Transmits(new(Enum.Parse<FilerCallOutcome>(outcome), []));

        // Act
        await RunAsync(filing, ct);

        // Assert
        var (row, file) = await ReadAsync(ct);
        row.Status.Name.ShouldBe(status);
        file.FailureCode!.Name.ShouldBe(failure);
    }

    [Fact(DisplayName = "A refused row should stay Error when the whole transmit call also fails")]
    public async Task ExecuteAsync_ShouldKeepRefusedRow_WhenCallFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.NoCredit,
            [new(row, FilerReturnOutcome.Refused, Error: new FilerError("F00-000001", "TIN"))]));

        // Act
        await RunAsync(filing, ct);

        // Assert
        var (saved, file) = await ReadAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Error);
        file.FailureCode.ShouldBe(TaxFilingFailure.NoCredit);
    }

    [Fact(DisplayName = "A lost transmit reply should send once and leave the row Filing")]
    public async Task ExecuteAsync_ShouldNotResend_WhenReplyIsLost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        using var server = new TaxBanditsServer();
        server.Token().Transmit(200, "{}");
        await using var harness = new TaxBanditsHarness(server, filingHandler: new LostReplyHandler("/transmit"));
        await RunAsync(filing, ct, harness.Filer);

        // Act
        await RunAsync(filing, ct, harness.Filer);

        // Assert
        server.RequestsTo("/transmit").Count.ShouldBe(1);
        (await ReadAsync(ct)).Row.Status.ShouldBe(TaxReturnStatus.Filing);
    }

    [Fact(DisplayName = "The File job should send nothing when a draft is out of date")]
    public async Task ExecuteAsync_ShouldSendNothing_WhenOutOfDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        await using (var change = fixture.CreateDbContext())
        {
            await change.Database.ExecuteSqlRawAsync("UPDATE app.tournament_results SET prize_money = 2600", ct);
        }

        // Act
        await RunAsync(filing, ct);

        // Assert (TransmitAsync has no setup, so a call throws)
        var (row, file) = await ReadAsync(ct);
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
        file.FailureCode.ShouldBe(TaxFilingFailure.OutOfDate);
    }
}
```

Check the results table name for the raw update (`add using Microsoft.EntityFrameworkCore`). `TaxBanditsHarness` is used with `await using` only if it is `IAsyncDisposable`; match it.

##### TR/RefreshTaxReturnStatus/RefreshTaxReturnStatusJobHandlerTests.cs

```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RefreshTaxReturnStatus;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class RefreshTaxReturnStatusJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly FakeTimeProvider _clock = TaxFilingSeed.Clock();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task RunAsync(CancellationToken ct, ILogger<RefreshTaxReturnStatusJobHandler>? logger = null)
    {
        await using var db = fixture.CreateDbContext();
        var locks = TinTestLocks.Granting().Object;
        var handler = new RefreshTaxReturnStatusJobHandler(
            db, TaxFilingSeed.Lock(), _filer.Object,
            new TaxFilingAlerts(db, locks, _notifier.Object, _clock, NullLogger<TaxFilingAlerts>.Instance),
            locks, _scheduler, _clock, logger ?? NullLogger<RefreshTaxReturnStatusJobHandler>.Instance);

        await handler.ExecuteAsync(new RefreshTaxReturnStatusJob(), ct);
    }

    // A row whose create reply never arrived, under a filing that has ended.
    private async Task<TaxReturn> LostCreateAsync(CancellationToken ct, TaxFiling? filing = null)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = filing ?? TaxFilingFactory.CreateFailed(failure: TaxFilingFailure.ResultUnknown);
        var row = TaxReturnFactory.Create(prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [row], ct);

        return row;
    }

    private void Lists(params FoundReturn[] found)
        => _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingSeed.Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(FilerCallOutcome.Completed, found));

    private void Answers(TaxReturnId id, VendorFilingStatus status)
        => _filer.Setup(f => f.GetStatusAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(
                FilerCallOutcome.Completed, [new(id, FilerReturnOutcome.Done, new VendorReturnStatus(status))]));

    private async Task<TaxReturn> ReadRowAsync(CancellationToken ct)
        => (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();

    private static FoundReturn Found(TaxReturn row, string recordId, VendorFilingStatus status)
        => new("submission-9", recordId, row.BowlerId.ToString(), status);

    private void Deletes(TaxReturnId id, string recordId, FilerReturnOutcome outcome)
        => _filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingSeed.Year, "submission-9",
                It.Is<IReadOnlyList<VendorReturn>>(list => list.Count == 1 && list[0].RecordId == recordId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(FilerCallOutcome.Completed, [new(id, outcome)]));

    [Fact(DisplayName = "Recovery should delete an unknown draft, discard the row and alert, never adopting it")]
    public async Task ExecuteAsync_ShouldDeleteOrphanDraft()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        Lists(Found(row, "record-9", VendorFilingStatus.Draft));
        Deletes(row.Id, "record-9", FilerReturnOutcome.Done);

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Discarded);
        saved.RecordId.ShouldBeNull();
        saved.SubmissionId.ShouldBeNull();
        saved.ResetAlertedAtUtc.ShouldNotBeNull();
        _notifier.Verify(
            n => n.NotifyAsync(It.Is<DiscordAlert>(a => a.Title == "1099 draft removed"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory(DisplayName = "Recovery should delete nothing when a listed record may have been sent")]
    [InlineData("Transmitted", false, TestDisplayName = "Sent")]
    [InlineData("Unrecognized", false, TestDisplayName = "Unknown status")]
    [InlineData("Transmitted", true, TestDisplayName = "A draft and a sent record")]
    public async Task ExecuteAsync_ShouldOnlyAlert_WhenNotAllDrafts(string status, bool alsoDraft)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        List<FoundReturn> found = [Found(row, "record-9", Enum.Parse<VendorFilingStatus>(status))];
        if (alsoDraft)
        {
            found.Add(Found(row, "record-10", VendorFilingStatus.Draft));
        }

        Lists([.. found]);

        // Act
        await RunAsync(ct);

        // Assert (DeleteAsync has no setup, so a delete throws and the alert would be missing)
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Preparing);
        saved.UnknownStatusAlertedAtUtc.ShouldNotBeNull();
        _filer.Verify(f => f.DeleteAsync(
            It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Recovery should keep the row when a delete is not confirmed")]
    public async Task ExecuteAsync_ShouldKeepRow_WhenDeleteUnconfirmed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        Lists(Found(row, "record-9", VendorFilingStatus.Draft));
        Deletes(row.Id, "record-9", FilerReturnOutcome.Unknown);

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.ShouldBe(TaxReturnStatus.Preparing);
    }

    [Theory(DisplayName = "Recovery should give up a lost row only after the grace period and only on a whole list")]
    [InlineData(14, true, "Preparing", 0, TestDisplayName = "Too soon")]
    [InlineData(16, true, "Discarded", 1, TestDisplayName = "Past grace")]
    [InlineData(16, false, "Preparing", 1, TestDisplayName = "List incomplete")]
    public async Task ExecuteAsync_ShouldAbandonOnlyWhenSure(int minutes, bool whole, string expected, int listCalls)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(minutes));
        _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingSeed.Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(whole ? FilerCallOutcome.Completed : FilerCallOutcome.Unknown, []));

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected);
        _filer.Verify(
            f => f.ListAsync(It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Exactly(listCalls));
    }

    [Fact(DisplayName = "A queued Prepare older than the grace period should not be abandoned")]
    public async Task ExecuteAsync_ShouldNotAbandonQueuedPrepare()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LostCreateAsync(ct, TaxFilingFactory.Create());
        _clock.Advance(TimeSpan.FromMinutes(20));

        // Act
        await RunAsync(ct);

        // Assert (ListAsync has no setup, so a call would fail the year and be logged; the row is what matters)
        (await ReadRowAsync(ct)).Status.ShouldBe(TaxReturnStatus.Preparing);
        _filer.Verify(
            f => f.ListAsync(It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "A Filing row the vendor still calls a draft should wait before it reverts")]
    [InlineData(14, "Filing", TestDisplayName = "A send may still be landing")]
    [InlineData(16, "Prepared", TestDisplayName = "Not sent")]
    public async Task ExecuteAsync_ShouldWaitBeforeRevert(int minutes, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateFailed(TaxFilingKind.File, TaxFilingFailure.ResultUnknown);
        var row = TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);
        _clock.Advance(TimeSpan.FromMinutes(minutes));
        Answers(row.Id, VendorFilingStatus.Draft);

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected);
    }

    private async Task<TaxReturn> SentAsync(bool filed, CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        var row = filed
            ? TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id)
            : TaxReturnFactory.CreateFiling(file, prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row;
    }

    [Fact(DisplayName = "A Filing row the vendor calls deleted should be discarded and alerted")]
    public async Task ExecuteAsync_ShouldDiscardDeletedFiling()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: false, ct);
        Answers(row.Id, VendorFilingStatus.Deleted);

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Discarded);
        saved.ResetAlertedAtUtc.ShouldNotBeNull();
    }

    [Theory(DisplayName = "A Filed row the vendor still holds as a draft should return to Prepared after a day")]
    [InlineData(23, "Filed", TestDisplayName = "Before 24 hours")]
    [InlineData(25, "Prepared", TestDisplayName = "After 24 hours")]
    public async Task ExecuteAsync_ShouldReturnUnsentFiled(int hours, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: true, ct);
        _clock.Advance(TimeSpan.FromHours(hours));
        Answers(row.Id, VendorFilingStatus.Draft);

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.Name.ShouldBe(expected);
        (saved.ResetAlertedAtUtc is not null).ShouldBe(expected == "Prepared");
    }

    [Fact(DisplayName = "A failed refresh should log the exception's type and none of its text")]
    public async Task ExecuteAsync_ShouldLogTypeOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SentAsync(filed: true, ct);
        _filer.Setup(f => f.GetStatusAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Zebulon Quillfeather 523456789"));
        var logger = new FakeLogger<RefreshTaxReturnStatusJobHandler>();

        // Act
        await RunAsync(ct, logger);

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldContain(nameof(InvalidOperationException));
        record.Message.ShouldNotContain("Quillfeather");
        record.Message.ShouldNotContain("523456789");
        record.Exception.ShouldBeNull();
    }
}
```

`TaxFilingFactory.CreateFailed` must stamp before the filing is failed only if `StampForFiling` checks state; it checks kind, form and year only.

#### Guard tests: deleting a sent return

##### TR/VendorDraftCheckerTests.cs

The checker is not a handler and takes no context: unit tests.

```csharp
using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class VendorDraftCheckerTests
{
    private readonly Mock<IInformationReturnFiler> _filer = new(MockBehavior.Strict);

    private void Says(TaxReturnId id, VendorFilingStatus status)
        => _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(
                FilerCallOutcome.Completed, [new(id, FilerReturnOutcome.Done, new VendorReturnStatus(status))]));

    [Theory(DisplayName = "RemoveAsync should never delete a record the vendor does not call a draft")]
    [InlineData("Transmitted", TestDisplayName = "Sent")]
    [InlineData("Accepted", TestDisplayName = "Accepted")]
    [InlineData("Rejected", TestDisplayName = "Rejected")]
    [InlineData("Unrecognized", TestDisplayName = "Unknown status")]
    public async Task RemoveAsync_ShouldNotDelete(string status)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        Says(row.Id, Enum.Parse<VendorFilingStatus>(status));

        // Act (DeleteAsync has no setup, so a delete throws)
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldBeEmpty();
        result.Sent.Concat(result.Unconfirmed).ShouldHaveSingleItem().ShouldBeSameAs(row);
    }

    [Theory(DisplayName = "RemoveAsync should not delete when the status is not known")]
    [InlineData("Unknown", TestDisplayName = "Reply lost")]
    [InlineData("NotSent", TestDisplayName = "Not sent")]
    [InlineData("Completed", TestDisplayName = "Record missing from the reply")]
    public async Task RemoveAsync_ShouldNotDelete_WhenStatusUnknown(string outcome)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(Enum.Parse<FilerCallOutcome>(outcome), []));

        // Act
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Unconfirmed.ShouldHaveSingleItem();
        result.Removed.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A record the vendor calls deleted should be removed only when delete confirms it")]
    [InlineData("Done", true, TestDisplayName = "Confirmed")]
    [InlineData("Unknown", false, TestDisplayName = "Still listed")]
    public async Task RemoveAsync_ShouldConfirmDeleted(string outcome, bool removed)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        Says(row.Id, VendorFilingStatus.Deleted);
        _filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, "submission-1",
                It.Is<IReadOnlyList<VendorReturn>>(list => list.Count == 1 && list[0].RecordId == row.RecordId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(
                FilerCallOutcome.Completed, [new(row.Id, Enum.Parse<FilerReturnOutcome>(outcome))]));

        // Act
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.Count.ShouldBe(removed ? 1 : 0);
        result.Unconfirmed.Count.ShouldBe(removed ? 0 : 1);
    }

    [Fact(DisplayName = "RemoveAsync should ignore a sent row and call nothing")]
    public async Task RemoveAsync_ShouldIgnoreSentRow()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();

        // Act
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldBeEmpty();
    }

    [Fact(DisplayName = "RemoveAsync should delete only the records confirmed as drafts")]
    public async Task RemoveAsync_ShouldDeleteOnlyDrafts()
    {
        // Arrange
        var prepare = TaxFilingFactory.Create(returnCount: 2);
        var draft = TaxReturnFactory.CreatePrepared(prepare);
        var sent = TaxReturnFactory.CreatePrepared(prepare);
        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
            [
                new(draft.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Draft)),
                new(sent.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted)),
            ]));
        _filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, "submission-1",
                It.Is<IReadOnlyList<VendorReturn>>(list => list.Count == 1 && list[0].RecordId == draft.RecordId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(
                FilerCallOutcome.Completed, [new(draft.Id, FilerReturnOutcome.Done, new FilerDone())]));

        // Act
        var result = await new VendorDraftChecker(_filer.Object)
            .RemoveAsync([draft, sent], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldHaveSingleItem().ShouldBeSameAs(draft);
        result.Sent.ShouldHaveSingleItem().ShouldBeSameAs(sent);
    }
}
```

##### TR/DraftDiscarderTests.cs

```csharp
using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class DraftDiscarderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "Discard should keep a draft found sent, mark it Filed and say so")]
    public async Task DiscardAsync_ShouldKeepSentRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        var filer = TaxFilingSeed.Filer();
        filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), ct))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
                [new(ids[0], FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted))]));
        var scheduler = new RecordingBackgroundJobScheduler();
        await using var db = fixture.CreateDbContext();
        var discarder = new DraftDiscarder(
            db, new VendorDraftChecker(filer.Object), new RecordingTaxFilingAuditLog(), scheduler, TaxFilingSeed.Clock());

        // Act
        var result = await discarder.DiscardAsync(
            TaxFilingSeed.Key, await db.ListDiscardableAsync(TaxFilingSeed.Key, ct), FilingActorFactory.Create(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.AlreadySent);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().Status.ShouldBe(TaxReturnStatus.Filed);
        scheduler.Scheduled.ShouldNotBeEmpty();
    }
}
```

##### TR/MailOrdererTests.cs

```csharp
using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class MailOrdererTests(AppDbContextFixture fixture) : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Theory(DisplayName = "SendAsync should keep the marker unless the vendor certainly took no order, now or before")]
    [InlineData("Unknown", false, true, TestDisplayName = "Reply lost")]
    [InlineData("NotSent", false, false, TestDisplayName = "Not sent")]
    [InlineData("NotSent", true, true, TestDisplayName = "Failed re-order of an unclear one")]
    public async Task SendAsync_ShouldGuardTheMarker(string outcome, bool wasUnclear, bool keeps)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var seeded = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, delivery: DeliveryMethod.OnlineAccess);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [seeded], ct);
        var filer = TaxFilingSeed.Filer();
        filer.Setup(f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), ct))
            .ReturnsAsync(new FilerReply<FilerDone>(Enum.Parse<FilerCallOutcome>(outcome), []));
        await using var db = fixture.CreateDbContext();
        var row = (await db.FindTaxReturnAsync(seeded.Id, ct))!;
        row.RequestMail(null, TaxFilingSeed.Now);
        var unclear = wasUnclear ? new HashSet<TaxReturnId> { row.Id } : [];

        // Act
        await new MailOrderer(db, filer.Object, TaxFilingSeed.Clock()).SendAsync([row], unclear, ct);

        // Assert
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
        (saved.MailRequestedAtUtc is not null).ShouldBe(keeps);
        saved.MailOrderedAtUtc.ShouldBeNull();
    }
}
```

#### Guard tests: alerts

##### TR/TaxFilingAlertsGuardTests.cs

```csharp
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingAlertsGuardTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private TaxFilingAlerts Alerts(AppDbContext db, IKeyedLockProvider? locks = null)
        => new(db, locks ?? TinTestLocks.Granting().Object, _notifier.Object, TaxFilingSeed.Clock(),
            NullLogger<TaxFilingAlerts>.Instance);

    // A send found unsent after a day: Prepared again, with a Reset alert owed.
    private async Task<TaxReturnId> ResetRowAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id);
        row.ReturnToPrepared(TaxFilingSeed.Now.AddDays(1));
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row.Id;
    }

    [Fact(DisplayName = "A Reset alert whose post failed should be sent again")]
    public async Task SendOwedAsync_ShouldResendReset()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ResetRowAsync(ct);
        _notifier.SetupSequence(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), ct))
            .ThrowsAsync(new HttpRequestException("down"))
            .Returns(Task.CompletedTask);
        await using var first = fixture.CreateDbContext();
        await Alerts(first).SendOwedAsync(ct);
        await using var second = fixture.CreateDbContext();

        // Act
        await Alerts(second).SendOwedAsync(ct);

        // Assert
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), ct), Times.Exactly(2));
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().ResetAlertedAtUtc.ShouldNotBeNull();
    }

    [Fact(DisplayName = "An alert another job already stamped should not be posted again")]
    public async Task SendReturnAlertAsync_ShouldReloadUnderTheLock()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await ResetRowAsync(ct);
        await using var mine = fixture.CreateDbContext();
        var stale = (await mine.FindTaxReturnAsync(id, ct))!;
        await using (var other = fixture.CreateDbContext())
        {
            (await other.FindTaxReturnAsync(id, ct))!.MarkAlerted(TaxReturnAlert.Stuck, TaxFilingSeed.Now);
            await other.SaveChangesAsync(ct);
        }

        // Act
        await Alerts(mine).SendReturnAlertAsync(TaxReturnAlert.Stuck, [stale], "title", "body", ct);

        // Assert (NotifyAsync has no setup, so a post would throw inside TryPostAsync and still count)
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A return alert should wait for a later run when the alerts lock is taken")]
    public async Task SendReturnAlertAsync_ShouldSkip_WhenLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await ResetRowAsync(ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tax-filing-alerts", It.IsAny<TimeSpan>(), ct))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var row = (await db.FindTaxReturnAsync(id, ct))!;

        // Act
        await Alerts(db, locks.Object).SendReturnAlertAsync(TaxReturnAlert.Stuck, [row], "title", "body", ct);

        // Assert
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()), Times.Never);
        row.IsAlerted(TaxReturnAlert.Stuck).ShouldBeFalse();
    }
}
```

#### Guard tests: adapter

##### T/TaxBandits/TaxBanditsReturnFilerGuardTests.cs

```csharp
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsReturnFilerGuardTests : IDisposable
{
    private static readonly TaxReturnId Id = TaxReturnId.New();
    private static readonly IReadOnlyList<VendorReturn> One = [new(Id, "record-1")];

    private readonly TaxBanditsServer _server = new();

    public void Dispose() => _server.Dispose();

    [Theory(DisplayName = "TransmitAsync should report Unknown, after one request, for a reply that says nothing sure")]
    [InlineData(500, TestDisplayName = "Server error")]
    [InlineData(408, TestDisplayName = "Request timeout")]
    [InlineData(503, TestDisplayName = "Unavailable")]
    [InlineData(307, TestDisplayName = "Redirect")]
    public async Task TransmitAsync_ShouldNotRetry(int status)
    {
        // Arrange
        _server.Token().Transmit(status);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        _server.RequestsTo("/transmit").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "TransmitAsync should report Unknown for a reply lost after the server acted")]
    public async Task TransmitAsync_ShouldReportUnknown_WhenReplyLost()
    {
        // Arrange
        _server.Token().Transmit(200, "{}");
        await using var harness = new TaxBanditsHarness(_server, filingHandler: new LostReplyHandler("/transmit"));

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        _server.RequestsTo("/transmit").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A whole-request 'already transmitted' should be Unknown, not sent")]
    public async Task TransmitAsync_ShouldReportUnknown_WhenWholeRequestAlreadyTransmitted()
    {
        // Arrange
        _server.Token().Transmit(400, """{"Errors":[{"Id":"C00-000138","Message":"Submission Id is already transmitted"}]}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.Outcome.ShouldBe(FilerCallOutcome.Unknown);
        reply.Returns.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A per-record 'already transmitted' should report that record sent")]
    public async Task TransmitAsync_ShouldReportAlreadyTransmitted_PerRecord()
    {
        // Arrange
        _server.Token().Transmit(400,
            """{"Form1099Records":{"ErrorRecords":[{"RecordId":"record-1","Errors":[{"Id":"C00-000138"}]}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await harness.Filer.TransmitAsync("submission-1", One, TestContext.Current.CancellationToken);

        // Assert
        reply.For(Id).Outcome.ShouldBe(FilerReturnOutcome.AlreadyTransmitted);
    }

    private Task<FilerReply<FilerDone>> DeleteAsync(TaxBanditsHarness harness, IReadOnlyList<VendorReturn> returns)
        => harness.Filer.DeleteAsync(
            TaxForm.Misc1099, 2026, "submission-1", returns, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "DeleteAsync with no records should call nothing")]
    public async Task DeleteAsync_ShouldNotCall_WhenEmpty()
    {
        // Arrange
        _server.Token();
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        await DeleteAsync(harness, []);

        // Assert
        _server.RequestsTo("/delete").ShouldBeEmpty();
        _server.RequestsTo("/list").ShouldBeEmpty();
    }

    [Fact(DisplayName = "DeleteAsync should name every record it deletes")]
    public async Task DeleteAsync_ShouldNameRecords()
    {
        // Arrange
        _server.Token().Delete(200, """{"Form1099Records":{"SuccessRecords":[{"RecordId":"record-1","Status":"DELETED"}]}}""");
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await DeleteAsync(harness, One);

        // Assert
        var request = _server.RequestsTo("/delete").ShouldHaveSingleItem();
        request.Query!["recordIds"].ToString().ShouldBe("record-1");
        reply.For(Id).Outcome.ShouldBe(FilerReturnOutcome.Done);
    }

    [Theory(DisplayName = "An answer of 'gone' should count only when the list no longer shows the record")]
    [InlineData("C00-000080", 404, """{"Errors":[{"Id":"C00-000007"}]}""", "Done", TestDisplayName = "Empty list")]
    [InlineData("C00-000108", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"DELETED"}}],"TotalPages":1}""",
        "Done", TestDisplayName = "Listed as deleted")]
    [InlineData("C00-000080", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"CREATED"}}],"TotalPages":1}""",
        "Unknown", TestDisplayName = "Still listed as a draft")]
    [InlineData("C00-000108", 200,
        """{"Form1099Records":[{"SubmissionId":"submission-1","RecordId":"record-1","FederalStatus":{"Status":"TRANSMITTED"}}],"TotalPages":1}""",
        "Unknown", TestDisplayName = "Still listed as sent")]
    [InlineData("C00-000080", 500, "", "Unknown", TestDisplayName = "List unreadable")]
    public async Task DeleteAsync_ShouldCheckList(string code, int listStatus, string listBody, string expected)
    {
        // Arrange
        _server.Token()
            .Delete(400, $$"""{"Errors":[{"Id":"{{code}}"}]}""")
            .List(listStatus, listBody);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var reply = await DeleteAsync(harness, One);

        // Assert
        reply.For(Id).Outcome.ShouldBe(Enum.Parse<FilerReturnOutcome>(expected));
    }

    [Theory(DisplayName = "ListAsync should not call a partial or unreadable list complete")]
    [InlineData(500, "", TestDisplayName = "Server error")]
    [InlineData(200, "not json", TestDisplayName = "Unreadable")]
    [InlineData(200, """{"Form1099Records":[{"RecordId":"record-1"}],"TotalPages":1}""", TestDisplayName = "Row without ids")]
    public async Task ListAsync_ShouldReportIncomplete(int status, string body)
    {
        // Arrange
        _server.Token().List(status, body);
        await using var harness = new TaxBanditsHarness(_server);

        // Act
        var list = await harness.Filer.ListAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        list.Outcome.ShouldNotBe(FilerCallOutcome.Completed);
    }
}
```

`request.Query!["recordIds"]` is WireMock's `WireMockList<string>`; join it if `ToString()` does not.

#### Guard tests: leak sweep

##### TR/TaxFilingLeakTests.cs

The real handlers, jobs, adapter and database; a stand-in server; every place text can leave is read back.

```csharp
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.Api.Tests.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingLeakTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string Ssn = "523456789";
    private const string First = "Zebulon";
    private const string Last = "Quillfeather";
    private const decimal Prize = 4_321.09m;

    private readonly List<DiscordAlert> _alerts = [];
    private readonly FakeLogCollector _logs = new();
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private FakeLogger<T> Logger<T>() => new(_logs);

    [Theory(DisplayName = "Preparing and filing should put no SSN, name or amount in a log, alert, job or stored error")]
    [InlineData(false, TestDisplayName = "Every call succeeds")]
    [InlineData(true, TestDisplayName = "The vendor echoes the request in its errors")]
    public async Task PrepareAndFile_ShouldLeakNothing(bool refuses)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        string ciphertext = null!;
        await TaxFilingSeed.BowlersAsync(fixture, [(First, Last, Ssn, Prize)], ct, async digits =>
            ciphertext = (await TestBowlerPii.CreateEncryptor().EncryptAsync(digits, ct)).Value);

        using var server = new TaxBanditsServer();
        server.Token().CreateSucceeds();
        var echo = $$"""{"Errors":[{"Id":"F00-000001","Name":"{{Ssn}}","Message":"{{First}} {{Last}} {{Ssn}} 523-45-6789"}]}""";
        server.Transmit(refuses ? 400 : 200, refuses ? echo : "{}");
        await using var harness = new TaxBanditsHarness(server);

        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
        var actors = new FilingActorReader(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
        });
        var clock = TaxFilingSeed.Clock();
        var caller = new FilingCaller(Ulid.NewUlid(), "staff@example.com");

        TaxFilingAlerts Alerts(AppDbContext db)
            => new(db, TinTestLocks.Granting().Object, notifier.Object, clock, Logger<TaxFilingAlerts>());

        // Act
        await using (var db = fixture.CreateDbContext())
        {
            await new PrepareTaxReturnsCommandHandler(
                    db, TaxFilingSeed.Lock(), actors, TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), new VendorDraftChecker(harness.Filer),
                    harness.Filer, _audit, _scheduler, clock)
                .HandleAsync(new PrepareTaxReturnsCommand
                {
                    Form = TaxForm.Misc1099,
                    TaxYear = TaxFilingSeed.Year,
                    OverrideReasons = new Dictionary<BowlerId, string>(),
                    Caller = caller,
                }, ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new PrepareTaxReturnsJobHandler(
                    db, TaxFilingSeed.Lock(), new TinSsnReader(db), harness.Filer, Alerts(db), _scheduler, clock)
                .ExecuteAsync(_scheduler.Enqueued.OfType<PrepareTaxReturnsJob>().Single(), ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new FileTaxReturnsCommandHandler(
                    db, TaxFilingSeed.Lock(), actors, TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), _audit, _scheduler, clock)
                .HandleAsync(new FileTaxReturnsCommand(TaxForm.Misc1099, TaxFilingSeed.Year, 1, caller), ct);
        }

        await using (var db = fixture.CreateDbContext())
        {
            await new FileTaxReturnsJobHandler(
                    db, TaxFilingSeed.Lock(), TaxFilingSeed.Reader(db, harness.Filer),
                    new TaxYearReadinessReader(db, TaxFilingSeed.Sources(db)), harness.Filer, Alerts(db), _scheduler, clock)
                .ExecuteAsync(_scheduler.Enqueued.OfType<FileTaxReturnsJob>().Single(), ct);
        }

        // Assert
        server.RequestsTo("/create").ShouldHaveSingleItem(); // the sweep ran the real path
        server.RequestsTo("/transmit").ShouldHaveSingleItem();
        var secrets = SsnLeakAssertions.SecretsFor(Ssn, ciphertext);
        string[] personal = [First, Last, "4321.09", "4,321.09"];
        var logs = _logs.GetSnapshot().Concat(harness.Logs.GetSnapshot()).ToList();
        var logText = string.Join('\n', logs.Select(record =>
            $"{record.Message} {record.Exception} {JsonSerializer.Serialize(record.StructuredState)}"));
        var alertText = JsonSerializer.Serialize(_alerts.Select(a => new { a.Title, a.Body, a.Metadata }));
        var jobText = JsonSerializer.Serialize(_scheduler.Enqueued.Cast<object>().ToList());

        SsnLeakAssertions.ShouldHoldNone(logs, secrets);
        _alerts.ShouldNotBeEmpty();
        _alerts.ForEach(alert => SsnLeakAssertions.ShouldHoldNone(alert, secrets));
        SsnLeakAssertions.ShouldHoldNone(jobText, secrets);
        SsnLeakAssertions.ShouldHoldNone(await StoredErrorsAsync(ct), secrets);
        foreach (var value in personal)
        {
            logText.ShouldNotContain(value);
            alertText.ShouldNotContain(value);
            jobText.ShouldNotContain(value);
        }
    }

    [Fact(DisplayName = "The financial tables should hold no SSN and no SSN ciphertext")]
    public async Task FinancialTables_ShouldHoldNoSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(fixture, [(First, Last, Ssn, Prize)], ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var rows = await db.Database.SqlQueryRaw<string>(
            """
            SELECT to_jsonb(r)::text AS "Value" FROM financial.tax_returns r
            UNION ALL SELECT to_jsonb(f)::text FROM financial.tax_filings f
            """).ToListAsync(ct);

        // Assert (the SSN hash is stored by design)
        var text = string.Join('\n', rows);
        text.ShouldNotBeEmpty();
        text.ShouldNotContain(Ssn);
        text.ShouldNotContain("523-45-6789");
        text.ShouldNotContain(BowlerSsnCiphertext);
    }

    private const string BowlerSsnCiphertext = "test-ciphertext-not-decryptable";

    private async Task<string> StoredErrorsAsync(CancellationToken ct)
        => string.Join(' ', (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Select(r => $"{r.ErrorCode} {r.ErrorField}"));
}
```

`SsnLeakAssertions.ShouldHoldNone` overloads are for `string?`, log records and `DiscordAlert?`. Remove `using Microsoft.Extensions.Logging` if unused.

##### T/TaxBandits/TaxBanditsReturnFilerLeakTests.cs (other half of the sweep: the wire)

```csharp
using Microsoft.Extensions.Logging;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxBandits;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsReturnFilerLeakTests : IDisposable
{
    private const string Ssn = "523456789";

    private readonly TaxBanditsServer _server = new();

    public void Dispose() => _server.Dispose();

    private static async Task<CreateReturnsRequest> RequestAsync(TaxBanditsHarness harness, CancellationToken ct)
    {
        var sealedSsn = await harness.SealAsync(Ssn, ct);
        var hash = TestBowlerPii.Hash(Ssn);

        return new(TaxForm.Misc1099, 2026,
        [
            new NewReturn
            {
                Id = TaxReturnId.New(),
                BowlerId = BowlerId.New(),
                Draft = TaxReturnDraftInputFactory.Create(ssnHash: hash.Value),
                Delivery = DeliveryMethod.PostalOnly,
                Ssn = new TinSsn(sealedSsn, hash),
            },
        ]);
    }

    [Fact(DisplayName = "With a public key, the create request should carry a token and never the SSN")]
    public async Task CreateAsync_ShouldSendNoSsn_WhenTokenized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var rsa = RSA.Create(2048);
        var settings = TaxBanditsSettingsFactory.Create(
            tinPublicKey: Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()));
        await using var harness = new TaxBanditsHarness(_server, settings: settings);
        var request = await RequestAsync(harness, ct);
        var id = request.Returns[0].Id;
        _server.Token()
            .Tokenize(200, $$"""{"SuccessRecords":[{"SequenceId":"{{id}}","TINToken":"token-made-up"}]}""")
            .CreateSucceeds();

        // Act
        await harness.Filer.CreateAsync(request, ct);

        // Assert
        var secrets = SsnLeakAssertions.SecretsFor(Ssn);
        foreach (var sent in _server.Requests)
        {
            SsnLeakAssertions.ShouldHoldNone(sent.Body, secrets);
            SsnLeakAssertions.ShouldHoldNone(sent.Url, secrets);
        }

        _server.RequestsTo("/create").ShouldHaveSingleItem().Body!.ShouldContain("token-made-up");
    }

    [Theory(DisplayName = "Only a field name on the allow list should be kept from a vendor error")]
    [InlineData("TIN", "TIN", TestDisplayName = "Listed field")]
    [InlineData("zipcd", "ZipCd", TestDisplayName = "Listed field, other case")]
    [InlineData("Quillfeather", null, TestDisplayName = "A person's name")]
    [InlineData("523-45-6789", null, TestDisplayName = "An SSN")]
    public async Task CreateAsync_ShouldDropUnlistedField(string sent, string? kept)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var harness = new TaxBanditsHarness(_server);
        var request = await RequestAsync(harness, ct);
        var id = request.Returns[0].Id;
        _server.Token().Create(400,
            $$"""{"Form1099Records":{"ErrorRecords":[{"SequenceId":"{{id}}","Errors":[{"Id":"F00-000001","Name":"{{sent}}"}]}]}}""");

        // Act
        var reply = await harness.Filer.CreateAsync(request, ct);

        // Assert
        var result = reply.For(id);
        result.Outcome.ShouldBe(FilerReturnOutcome.Refused);
        result.Error!.Code.ShouldBe("F00-000001");
        result.Error.Field.ShouldBe(kept);
    }

    [Theory(DisplayName = "No outcome of a create should log the SSN or ciphertext")]
    [InlineData(200, "not json", TestDisplayName = "Unreadable reply")]
    [InlineData(400, """{"Errors":[{"Id":"F00-000001","Message":"TIN 523-45-6789 is bad"}]}""", TestDisplayName = "Echoed SSN")]
    [InlineData(500, "523456789", TestDisplayName = "Server error")]
    public async Task CreateAsync_ShouldLogNoSsn(int status, string body)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().Create(status, body);
        await using var harness = new TaxBanditsHarness(_server);
        var request = await RequestAsync(harness, ct);

        // Act
        var reply = await harness.Filer.CreateAsync(request, ct);

        // Assert
        var secrets = SsnLeakAssertions.SecretsFor(Ssn, request.Returns[0].Ssn.Encrypted.Value);
        SsnLeakAssertions.ShouldHoldNone(harness.Logs.GetSnapshot(), secrets);
        SsnLeakAssertions.ShouldHoldNone($"{reply.Error}{string.Concat(reply.Returns)}", secrets);
    }
}
```

Add `using System.Security.Cryptography;`, `using Neba.Api.Features.Bowlers.Domain;`, `using Neba.TestFactory.Encryption;`, and match the tokenize reply's JSON shape to `TaxBanditsFilingWire`.

#### Guard tests: permission and two-factor

##### TR/TaxFilingAuthorizationTests.cs

Host setup follows `TaxYearsAuthorizationTests`.

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.TaxReporting.DiscardTaxReturn;
using Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.Api.Features.TaxReporting.GetTaxFiling;
using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;
using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

using Npgsql;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
[Collection<SecurityDbContextFixture>]
[SuppressMessage("Reliability", "CA2213", Justification = "The app is stopped, never disposed.")]
public sealed class TaxFilingAuthorizationTests(SecurityDbContextFixture fixture) : IAsyncLifetime
{
    private const string Returns = "/tax-years/2026/forms/1099-misc/returns";
    private static readonly string Id = "01JZZZZZZZZZZZZZZZZZZZZZZZ";

    public static TheoryData<string, string, string?> Writes => new()
    {
        { "POST", Returns, """{"year":2026,"form":"1099-misc","preparation":{"overrideReasons":[]}}""" },
        { "POST", "/tax-years/2026/forms/1099-misc/transmissions", """{"year":2026,"form":"1099-misc","transmission":{"expectedCount":1}}""" },
        { "DELETE", "/tax-years/2026/forms/1099-misc/drafts", null },
        { "DELETE", $"/tax-returns/{Id}", null },
        { "POST", $"/tax-returns/{Id}/mailed-copy", null },
        { "PUT", $"/tax-returns/{Id}/correction", null },
    };

    public static TheoryData<string> Reads => new()
    {
        Returns,
        $"{Returns}/counts",
        $"/tax-filings/{Id}",
    };

    private readonly StubStoredSessionReader _sessions = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });
        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());

        Command<PrepareTaxReturnsCommand, PreparedFilingDto>(
            builder.Services, new PreparedFilingDto(TaxFilingId.New(), 1));
        Command<FileTaxReturnsCommand, QueuedFilingDto>(builder.Services, new QueuedFilingDto(TaxFilingId.New()));
        Command<DiscardTaxReturnDraftsCommand, Deleted>(builder.Services, Result.Deleted);
        Command<DiscardTaxReturnCommand, Deleted>(builder.Services, Result.Deleted);
        Command<OrderMailedCopyCommand, MailOrderDto>(builder.Services, new MailOrderDto(false));
        Command<MarkTaxReturnCorrectedCommand, Updated>(builder.Services, Result.Updated);
        Query<GetFilingReviewQuery, FilingReviewDto>(builder.Services, FilingReviewDtoFactory.Create());
        Query<GetTaxReturnCountsQuery, TaxReturnCountsDto>(builder.Services, TaxReturnCountsDtoFactory.Create());
        Query<GetTaxFilingQuery, ErrorOr<TaxFilingDto>>(builder.Services, TaxFilingDtoFactory.Create());

        Type[] endpoints =
        [
            typeof(GetFilingReviewEndpoint), typeof(GetTaxReturnCountsEndpoint), typeof(GetTaxFilingEndpoint),
            typeof(PrepareTaxReturnsEndpoint), typeof(FileTaxReturnsEndpoint), typeof(DiscardTaxReturnDraftsEndpoint),
            typeof(DiscardTaxReturnEndpoint), typeof(OrderMailedCopyEndpoint), typeof(MarkTaxReturnCorrectedEndpoint),
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(FileTaxReturnsEndpoint).Assembly];
                options.Filter = endpoints.Contains;
            })
            .AddVersioning();
        builder.Services.AddFusionCache();
        builder.AddSecurity();
        builder.Services.RemoveAll<IStoredSessionReader>();
        builder.Services.AddSingleton<IStoredSessionReader>(_sessions);

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // Left false so FastEndpoints' process-wide validator options are not changed for other tests.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);
        await _app.StartAsync();

        _client = new HttpClient
        {
            BaseAddress = new Uri(_app.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses.First()),
        };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();

        // Stopped, never disposed: FastEndpoints' static service resolver points at this host.
        await _app.StopAsync();
    }

    private static void Command<TCommand, TResult>(IServiceCollection services, TResult result)
        where TCommand : ICommand<TResult>
    {
        var handler = new Mock<ICommandHandler<TCommand, TResult>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<TCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<TResult>)result);
        services.AddSingleton(handler.Object);
    }

    private static void Query<TQuery, TResult>(IServiceCollection services, TResult result)
        where TQuery : IQuery<TResult>
    {
        var handler = new Mock<IQueryHandler<TQuery, TResult>>(MockBehavior.Strict);
        handler.Setup(h => h.HandleAsync(It.IsAny<TQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);
        services.AddSingleton(handler.Object);
    }

    private static string Token(Permissions permission, DateTimeOffset? acceptedAt)
        => TestAccessTokenFactory.Create(
            permissions: [permission],
            authenticationMethods: acceptedAt is null ? null : AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: acceptedAt);

    private async Task<HttpStatusCode> SendAsync(string method, string path, string? body, string? token)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private void StoreCode(DateTimeOffset? acceptedAt)
        => _sessions.Record = StoredRefreshTokenFactory.Create(
            authenticationMethods: acceptedAt is null ? null : AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: acceptedAt);

    [Theory(DisplayName = "A filing write should refuse an anonymous caller")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn401_WhenAnonymous(string method, string path, string? body)
    {
        // Arrange
        StoreCode(null);

        // Act
        var status = await SendAsync(method, path, body, token: null);

        // Assert
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A filing write should refuse a caller who can only view tax readiness")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithViewPermissionOnly(string method, string path, string? body)
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        StoreCode(now);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.ViewTaxReadiness, now));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should refuse Tax.File without a two-factor code")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithoutTwoFactor(string method, string path, string? body)
    {
        // Arrange
        StoreCode(null);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, null));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should refuse a two-factor code older than 15 minutes")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldReturn403_WithStaleCode(string method, string path, string? body)
    {
        // Arrange
        var old = DateTimeOffset.UtcNow.AddMinutes(-16);
        StoreCode(old);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, old));

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A filing write should accept Tax.File with a recent code")]
    [MemberData(nameof(Writes))]
    public async Task Write_ShouldSucceed_WithRecentCode(string method, string path, string? body)
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        StoreCode(now);

        // Act
        var status = await SendAsync(method, path, body, Token(Permissions.FileTaxReturns, now));

        // Assert
        ((int)status).ShouldBeInRange(200, 299);
    }

    [Theory(DisplayName = "A filing read should need Tax.ViewReadiness and no code")]
    [MemberData(nameof(Reads))]
    public async Task Read_ShouldNeedViewPermission(string path)
    {
        // Arrange
        StoreCode(null);

        // Act
        var allowed = await SendAsync("GET", path, null, Token(Permissions.ViewTaxReadiness, null));
        var refused = await SendAsync("GET", path, null, Token(Permissions.VerifyTin, null));
        var anonymous = await SendAsync("GET", path, null, null);

        // Assert
        allowed.ShouldBe(HttpStatusCode.OK);
        refused.ShouldBe(HttpStatusCode.Forbidden);
        anonymous.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
```

Grep the exact name of the view permission value before writing the DisplayName. If the 401 and 403 cases pass but a success case returns 400, the body binding is wrong (see notes).

#### Other tests

Each line: method | DisplayName | arrange, then assert. `TR/` = `T/Features/TaxReporting/`.

##### TR/Domain/TaxReturnTests.cs
- `Create_ShouldStartPreparing` | "Create should start a return Preparing with the draft's values" | factory input; fields copied.
- `Create_ShouldRefuseFilingOfAnotherKind` | "Create should need a Prepare filing" | File filing; FilingMismatch.
- `Create_ShouldJudgeAddressReason` | "Create should need a reason exactly when the address is unverified" | theory verified/reason/501 chars; three errors or success.
- `Create_ShouldRequireEmail` | "Create should need an email for online delivery" | OnlineAccess, null email; EmailRequired.
- `RecordCreated_ShouldStoreVendorIds` | "RecordCreated should move to Prepared and keep the ids" | Preparing; ids, Prepared.
- `RefuseCreate_ShouldCutLongCodes` | "A refusal should keep a code and field within their limits" | 60 and 150 chars; lengths 40, 100.
- `MarkSentOutside_ShouldNeedRecord` | "MarkSentOutside should need a vendor record" | refused create; NoVendorRecord.
- `Reject_ShouldKeepError` | "Reject should keep the code and field" | Filed; Rejected with both.
- `RecordOnlineAccess_ShouldNeverTakeConsentBack` | "Consent should never be taken back" | Consented then NotYetConsented; stays.
- `RecordOnlineAccess_ShouldIgnoreUnsentRow` | "Consent should be ignored before the return is sent" | Prepared; null.
- `RecordMailingStatus_ShouldSettleOrder` | "A started mailing should set the order time once" | Initiated twice; first time kept.
- `RequestMail_ShouldRefuse` | "Mail should be refused when it is not wanted" | theory unsent, postal, consented, ordered; matching errors.
- `CheckEarnings_ShouldFlagOnce` | "A changed total should flag once and clear when it returns" | change, change, revert; true, false, cleared.
- `MarkCorrected_ShouldBeRepeatable` | "Marking corrected twice should succeed" | flagged; both succeed, CorrectedTotal set.
- `ReturnToPrepared_ShouldClearSentData` | "A return put back to Prepared should drop what was recorded about a sent copy" | sent-outside, mailed, corrected row; all null.
- `MarkAlerted_ShouldBePerAlert` | "Each alert should be stamped on its own" | theory over TaxReturnAlert; only that one.
- `Transition_ShouldClearStuckAlerts` | "A new status should allow a new stuck alert" | alerted then moved; false.

##### TR/Domain/TaxFilingTests.cs
- `Create_ShouldRefuseNoReturns` | "A filing should need at least one return" | 0; NoReturns.
- `Start_ShouldRecordStartTime` | "Start should save when the work began" | StartedAtUtc.
- `Finish_ShouldRefuseSecondFinish` | "A finished filing should not finish again" | AlreadyFinished.
- `IsStuck_ShouldUseStartTime` | "A filing should be stuck 30 minutes after it started, or was requested" | theory; bool.

##### TR/Domain/FilingCandidateRulesTests.cs
- `BlockReasons_ShouldName` | "Each missing fact should block with its own reason" | theory no SSN, unverified, pair changed, no address, long street, long unit (47), name problems, shared SSN.
- `DraftInput_ShouldBeNull` | "A left-out or under-threshold bowler should have no draft" | theory.
- `IsOpenToPrepare_ShouldFollowStatus` | "Only no return, a rejected, discarded or refused one should be open" | theory per status.
- `IsDraftStale_ShouldSeeEveryField` | "A change to any sent value should make a draft out of date" | theory name, address, email, amount, SSN.
- `AsksToVerifyFirst_ShouldNeedMail` | "Staff should be asked to verify only when a copy is mailed" | theory.

##### TR/Domain/RecipientNameTests.cs, RecipientAddressTests.cs, ReturnAmountsTests.cs, DeliveryMethodTests.cs, TaxFilingCalendarTests.cs
- `Create_ShouldHonorLimit` | "A name part over 20 characters should be refused, never cut" | 20 ok, 21 NameTooLong.
- `Create_ShouldHonorAddressLimits` | "Street and unit hold 46 characters" | theory 46/47; non-US; null; 9-digit ZIP.
- `Create_ShouldRefuseAmounts` | "Amounts should be whole cents, over zero and within the column" | theory 0, 1.001, 10,000,000.
- `For_ShouldChooseDelivery` | "Delivery should follow email and the date" | theory around January 25.
- `CanPrepare_ShouldOpenJanuaryFirstEastern` | "Real returns should open January 1 Eastern; sandbox any day" | theory 04:59Z/05:00Z.
- `IsAutomaticMailDue_ShouldStartOnThe25th` | "Required mail should start January 25 Eastern" | theory.

##### T/Database/Configurations/TaxReturnConfigurationTests.cs, TaxFilingConfigurationTests.cs
- `Save_ShouldRoundTrip` | "Every column should read back" | full row, new context; values equal.
- `CheckConstraints_ShouldRefuse` | "The database should refuse a row that cannot be true" | raw SQL theory: total not the sum, sent without ids, sent without filing.
- `UniqueIndex_ShouldAllowAfterRejection` | "A rejected or discarded return should free the bowler" | succeeds.
- `Delete_ShouldRestrict` | "A bowler or filing with a return should not be deleted" | DbUpdateException.

##### TR/FilingCandidateReaderTests.cs, TaxReturnQueriesTests.cs, PrizeAmountSourceTests.cs, TaxFormAmountsTests.cs, TinSsnReaderTests.cs
- `ReadAsync_ShouldListReportableLeftOutAndReturned` | "The read should hold reportable, left-out and returned bowlers" | three kinds; three rows.
- `ReadAsync_ShouldFlagSharedSsn` | "An SSN on another bowler's live return should be flagged" | SharesSsn.
- `ReadAsync_ShouldTakeLatestReturn` | "The newest return should decide" | rejected then prepared.
- `ReadTotalsAsync_ShouldAddSeries` | "Totals should add prizes and Series payouts and give zero for none" | seed series; parts.
- `ReadForSendAsync_ShouldPairRow` | "Ciphertext and hash should come from one row" | two bowlers; pairs.
- one test per query in `TaxReturnQueries`: seed every status, assert the ids returned ("Each load should return only its statuses"); include `ListNeedingMailAsync` skipping an unclear order and `CountNeedingAttentionAsync` dropping a replaced rejection.

##### T/TaxBandits/TaxBanditsSettingsValidatorTests.cs, TaxBanditsNameTests.cs, TaxBanditsFilingStatusTests.cs, TaxBanditsTinTokenizerTests.cs
- `Validate_ShouldRequirePayer` | "Each payer key should follow its rule" | theory per message.
- `Validate_ShouldRefuseBadKey` | "A short or unreadable public key should be refused" | RSA 1024, junk.
- `TryFormatParts_ShouldRefuse` | "A name TaxBandits cannot take should be refused, never cut" | theory.
- `Map_ShouldTranslate` | "Each vendor status should map, and an unseen one to Unrecognized or null" | theory for filing, mailing, consent, online access.
- `Error_ShouldKeepOnlyListed` | "Only a well-shaped code and a listed field should pass" | theory over every listed name, an unlisted word, a bad code.
- `Encrypt_ShouldRoundTrip` | "The tokenizer's output should decrypt with the private key" | RSA pair; digits back, 12-byte nonce, no digits in JSON.

##### T/TaxBandits/TaxBanditsReturnFilerTests.cs
- `CreateAsync_ShouldBuildRequest` | "Create should send the payer, recipient, amount, delivery and PayeeRef" | Verify the body with fixed values.
- `CreateAsync_ShouldRefuseChangedSsn` | "A changed SSN should be refused and not sent" | hash differs; no create request.
- `CreateAsync_ShouldReportPartial` | "Failed records should be refused one by one" | mixed reply.
- `CreateAsync_ShouldNotSend` | "No payer, no token or no decrypt should send nothing" | theory; NotSent.
- `ExchangeAsync_ShouldMapOutcomes` | "401, 402, 429 and vendor codes should map" | theory.
- `TransmitAsync_ShouldReadPartial` | "Each record should get its own result" |.
- `GetStatusAsync_ShouldReadEveryPart` | "Status should read filing, online access, mailing and rejection" | docs reply.
- `GetStatusAsync_ShouldAskOneByOne` | "A deleted record in a group should be found" | two calls.
- `ListAsync_ShouldReadPages` | "List should read every page" and "An empty list is a 404" |.
- `GetConsentAsync_ShouldRead`, `OrderMailAsync_ShouldRead`, `OrderMailAsync_ShouldReportNotYet` | docs replies.

##### Request handlers (integration)
- Prepare: `HandleAsync_ShouldRefuse` ("Prepare should refuse when not configured, too early, not ready or locked", theory); `..._ShouldJudgeReasonsFirst` (missing, unwanted, unknown bowler; nothing saved); `..._ShouldReplaceErrorRow`; `..._ShouldAuditOverride`; `..._ShouldWatchBeforeEnqueue`.
- File: `..._ShouldQueue` (stamps, audit, job); `..._ShouldRefuseStale`, `..._NoDrafts`, `..._NotReady`.
- `DiscardTaxReturnDraftsCommandHandlerTests`, `DiscardTaxReturnCommandHandlerTests`: removed and recorded; NotFound id succeeds (204 rule); non-draft NotDraft; locked Busy; running filing refused.
- `OrderMailedCopyCommandHandlerTests`: not found; already ordered; consented since; unclear within a day; success audits.
- `MarkTaxReturnCorrectedCommandHandlerTests`: success, repeat, not flagged, not sent.
- `GetFilingReviewQueryHandlerTests`: lists, IsReady, IsPrepareOpen, flags per return; `LatestFiling` for none, running and failed; current amounts only when a draft's amount differs or a return needs correction.
- `StaleReasons_ShouldNameWhatChanged` | theory: one change per reason, two changes, and no longer eligible.
- `GetTaxReturnCountsQueryHandlerTests`, `GetTaxFilingQueryHandlerTests`: counts; results; NotFound.

##### Jobs
- Prepare: `..._ShouldAbandonRowWithoutSsn`, `..._ShouldStopAfterFailedBatch` (251 rows), `..._ShouldRefuseRows`, `..._ShouldRescheduleWhenLocked`.
- File: `..._ShouldStopAfterFailedSubmission`, `..._ShouldMarkRefused`, `..._ShouldScheduleMailAfterThe25th`, `..._ShouldAlertOnce`.
- Status: `..._ShouldFailStuckFiling`, `..._ShouldMapVendorStatus` (theory), `..._ShouldLeaveFiledDeletedRowAndAlert`, `..._ShouldDeleteEveryOrphanDraft` (two unknown drafts, one unconfirmed: row stays), `..._ShouldIgnoreKnownAndDeletedListRows`, `..._ShouldNotRepeatAlert`, `..._ShouldResendFailedPost`, `..._ShouldStopWatching`, `..._ShouldContinuePastOneYearsFailure` (FakeLogger).
- `PollConsentJobHandlerTests`: stores consent; failed read changes nothing.
- `OrderRequiredMailJobHandlerTests`: nothing before the 25th; orders unconsented online-only; skips consented and unclear; orders after a failed consent read; audits and alerts counts; second run orders nothing.
- `CheckFiledEarningsJobHandlerTests`: flags and alerts once; clears on revert.
- `TaxFilingAlertsTests`: ids, counts and codes only; ten per post; failed post unstamped and resent.
- `TaxFilingJobTests` (unit): "Every filing job should carry NoAutomaticRetry and only ids" (reflection over six); "A job's TaxFilingId should survive Hangfire serialization" (serialize with the repo's Hangfire settings, `HangfireSettingsFactory`).
- `TaxFilingAuditLogTests`: copy `BowlerSsnAuditLog`'s test; event types and no name, address or reason.

##### Endpoints (unit, one folder per use case)
For each of the nine: `Configure_ShouldSetRouteAndPolicy` ("... should need {permission} and set no-store"), `HandleAsync_ShouldReturn...` (Verify snapshot, fixed DTO), `HandleAsync_ShouldMapError` (theory: 404, 409, 422, 403). Plus `<UseCase>SummaryTests` and, where there is a validator, `<UseCase>RequestValidatorTests` (each error code; 500 and 501 characters; repeated bowler ids ignoring case; expected count 0).

##### T/Features/TaxReporting/TaxReportingApiTests.cs (or the Contracts client test the repo already has)
- "The filing writes should never be retried by the client" | the website's Refit pipeline against `StubHttpMessageHandler` returning 500; one request each for Prepare, File, mail.

##### Wiring
- `TaxReportingFeatureConfigurationTests`: `UseTaxFilingJobs` adds the three recurring jobs with their cron strings.
- Audit scrub: "A Prepare request's reason should not reach the API audit" | `AuditPayloadScrubber` with `PrepareTaxReturnsRequest`; reason absent.
- `FeatureBoundaryTests` and the other architecture tests run unchanged.

##### Added after the last review: status job, "deleted" needs the list

- `RefreshTaxReturnStatusJobHandlerTests.RunAsync_ShouldKeepFilingRow_WhenStatusSaysDeletedButListStillShowsIt` (DisplayName "Refresh should not discard a row the list still shows"): arrange a Filing row, status answers Deleted, list holds its record id; assert the row stays Filing, is not Discarded, and one alert is sent.
- `RunAsync_ShouldKeepFilingRow_WhenStatusSaysDeletedAndListFails` ("Refresh should not discard a row when the list cannot be read"): list outcome Unknown; assert the row stays Filing.
- `RunAsync_ShouldDiscardFilingRow_WhenStatusAndListAgree` ("Refresh should discard a row only when the list agrees"): list without the record; assert Discarded.

#### Test notes

Unverified:
- Nothing compiled or run.
- Not grepped: `YearlyEarningsTotalFactory` parameter names, the results table name in one raw update, the tokenize reply's JSON shape, which `bowler_tax_profiles` columns are unique with several seeded profiles.
- WireMock `WithBody(func)` and `request.Query` shapes are assumed.
- FastEndpoints binding of `required` `Year`/`Form` from the route; the auth success cases send them in the body too.
- That the seeded year counts as ready comes from reading `TaxYearReadiness`.
- Contract and DTO factories are named, not written.

Settled after this review: the status job now confirms "deleted" against the list before discarding; the state table is corrected. The other points (a row left blocked, orphan cleanup deleting a hand-made draft, Hangfire storing a job's exception) are accepted limits, listed under "Fixes from the code review". `VendorDraftChecker`'s comment should not claim to be the only caller of delete.

## Phase 2: UI

### Behavior

- Year default: January to April opens last year (Eastern, from `TimeProvider`). Deadlines shown: January 25 automatic mail, January 31 10:00 AM EST send, March 31 IRS.
- Three numbered stage tabs, each showing its counts: **Prepare** (ready, blocked, left out), **Check and file** (drafts), **Follow up** (sent). Deadlines, progress and messages sit above them.
- The page opens on Check and file when drafts exist; on Follow up when returns are sent, nothing is ready to prepare and nothing is running; otherwise on Prepare.
- Typed reasons live in the page, so switching stages keeps them.
- A rejected or errored bowler appears once, in Prepare, marked, with a tax record link; the Prepare card counts them. View-only users see data with no actions. Disabled buttons say why (not ready, before January 1, filing running, nothing to prepare).
- Fix links: SSN and TIN problems to the tax record; address problems to `/management/bowlers/addresses?bowler={id}` (holders of `Bowlers.ViewAddresses`), opened in a new tab so typed reasons stay. The tax record's back link returns to Filing when opened from it.
- `RecentCodeGate` wraps Prepare, File, discard one, discard all, mail a copy and mark corrected. It asks for a code **only when the last one is older than 15 minutes** (or the sign-in used none), never once per step (#328). Every destructive or paid action confirms first.
- Prepare sends one reason per candidate that needs one; the single Prepare button also re-prepares rejected and errored bowlers. One reason box per bowler.
- Progress polls `GetTaxFiling`, resumes from `LatestFiling` when it is queued or running (a failed one shows its message), then reloads the review. A completed filing with errors says "28 prepared, 2 had errors".
- File stays off until the typed number equals the draft count, and while any draft is out of date.
- 409 and 422 show the API description and reload. Filing failure codes get page wording (`noCredit` on File adds "Some may already have been sent").
- Phone: `neba-data-table` (name, total, status first); reason inputs in a stacked list, not table cells; "Correct in TaxBandits" sits in the status cell.
- Home reads counts for both the current and the previous tax year and shows one line per year ("N 1099 returns for {year} need attention"), each linking to that year.
- A "result unknown" message goes away once no return is waiting on it. Other failure messages stay until the next Prepare or File.
- An empty required reason shows "Enter a reason." under the box; Prepare stays on.
- Arrow keys, Home and End move between the stage tabs and select them; only the chosen tab is in the Tab order.
- The help page is deliberately detailed: staff use this once a year (product owner).

### Mockups

Option 3 chosen on 2026-12-16; build from it. Open each in a browser; the bar at the bottom switches page state, view-only and whether the last two-factor code is over 15 minutes old. Shared: `mockups/1099-filing/filing.css`, `filing.js` (mockup only).

- `mockups/1099-filing/option-1.html`: stacked sections on one page.
- `mockups/1099-filing/option-2.html`: tabs (Review, Drafts, Sent).
- `mockups/1099-filing/option-3.html`: three numbered stages (Prepare, Check and file, Follow up). **Chosen.** Where the mockup and the code below differ, the code wins.

### Test coverage

bUnit (`tests/Neba.Website.Tests/Management/TaxReporting/Filing/`): load, error, unknown year, year default edge; every block and left-out reason and link; view-only and disabled states; rejected shown once; only required reasons sent, dirty state, reasons kept after 409; recent-code refusal opens the gate for all six actions; progress, completion, each failure code, resume, stop on dispose; File confirm gating; row actions per status; waiting work; module, portal and policy tests.

Playwright (`TaxFiling.spec.ts`, `TaxFilingErrors.spec.ts`): review to prepare to drafts to File to filed rows; mail, mark corrected, discard, prepare again; leave prompt; 409 and failed filing; permission refusal; phone expand; Home line and sidebar. The mock needs all nine endpoints with stateful filings, a data set per year, `useMockLock`, a recent-code 403 and zero counts by default.

### Page code

Nothing here has been compiled or run. `Permissions.FileTaxReturns`, the Refit methods and the response types come from Phase 1. The rename also covers `docs/learnings/backend.md` and `docs/ubiquitous-language.md`.

Not compiled. `FL/` is `src/Neba.Website.Server/Management/TaxReporting/Filing/`. Needs Phase 1's contracts, `ITaxReportingApi` methods and `Permissions.FileTaxReturns`. Markup, layout and wording follow `mockups/1099-filing/option-3.html`; where the mockup's sample data disagrees with the contracts, the contracts win.

#### Module, display and Home line

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingModule.cs

```csharp
using System.Globalization;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

internal static class TaxFilingModule
{
    public const string Route = "/management/tax/filing";

    public const string Policy = "Permission:Tax.ViewReadiness";

    /// <summary>The tax record's <c>from</c> value when it was opened from Filing.</summary>
    public const string Origin = "filing";

    public static readonly ManagementModule Module = new()
    {
        Name = "1099 Filing",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "send",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The page's address. A null year means the page's own default.</summary>
    public static string Href(int? year)
        => year is { } value ? Route + "?year=" + value.ToString(CultureInfo.InvariantCulture) : Route;

    /// <summary>A bowler's tax record, with a way back here.</summary>
    public static string TaxRecordHref(string bowlerId, int year)
        => TaxEarningsModule.TaxRecordHref(bowlerId) + "?from=" + Origin + "&year=" + year.ToString(CultureInfo.InvariantCulture);
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingDisplay.cs

```csharp
using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>Text for the 1099 Filing page. Unknown API values fall back to the raw string.</summary>
internal static class TaxFilingDisplay
{
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    public static DateOnly EasternDate(DateTimeOffset utc)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, Eastern).DateTime);

    /// <summary>January to April opens on the year just ended.</summary>
    public static int DefaultYear(DateTimeOffset utcNow)
    {
        var today = EasternDate(utcNow);
        return today.Month <= 4 ? today.Year - 1 : today.Year;
    }

    public static string ShortDate(DateTimeOffset utc) => EasternDate(utc).ToString("MMM d", DisplayCulture.English);

    public static string Returns(int count) => "return".ToQuantity(count, "N0", DisplayCulture.English);

    public static string Drafts(int count) => "draft".ToQuantity(count, "N0", DisplayCulture.English);

    public static string StatusLabel(string status)
        => status switch
        {
            TaxReturnStatusValues.Preparing => "Being prepared",
            TaxReturnStatusValues.Prepared => "Prepared",
            TaxReturnStatusValues.Filing => "Checking with TaxBandits",
            TaxReturnStatusValues.Filed => "Filed",
            TaxReturnStatusValues.Accepted => "Accepted",
            TaxReturnStatusValues.Rejected => "Rejected",
            TaxReturnStatusValues.Error => "Error",
            TaxReturnStatusValues.Discarded => "Discarded",
            _ => status,
        };

    public static string? StatusPillClass(string status)
        => status switch
        {
            TaxReturnStatusValues.Accepted => "mgmt-pill-good",
            TaxReturnStatusValues.Rejected or TaxReturnStatusValues.Error => "mgmt-pill-bad",
            TaxReturnStatusValues.Filing or TaxReturnStatusValues.Preparing => "mgmt-pill-warn",
            _ => null,
        };

    public static bool IsFailed(string status)
        => status is TaxReturnStatusValues.Rejected or TaxReturnStatusValues.Error;

    public static string BlockReason(string reason)
        => reason switch
        {
            FilingBlockReasonValues.NoSsn => "No SSN on file",
            FilingBlockReasonValues.TinNotVerified => "SSN is not verified",
            FilingBlockReasonValues.NoAddress => "No mailing address",
            FilingBlockReasonValues.NameTooLong => "A first or last name is over 20 characters",
            FilingBlockReasonValues.NameNotSendable => "The name has characters TaxBandits does not take",
            FilingBlockReasonValues.AddressTooLong => "The street or city is too long",
            FilingBlockReasonValues.SharedSsn => "SSN is shared with another bowler",
            _ => reason,
        };

    /// <summary>Address problems are fixed under Addresses; the rest on the tax record.</summary>
    public static bool IsAddressReason(string reason)
        => reason is FilingBlockReasonValues.NoAddress or FilingBlockReasonValues.AddressTooLong;

    public static string LeftOutReason(string reason)
        => reason switch
        {
            LeftOutReasonValues.Deceased => "Deceased",
            LeftOutReasonValues.OutsideUnitedStates => "Address outside the US",
            _ => reason,
        };

    public static string StaleReason(string reason, decimal? currentTotal)
        => reason switch
        {
            StaleDraftReasonValues.Amount => currentTotal is { } total
                ? "Amount changed: now " + TaxEarningsDisplay.Money(total)
                : "Amount changed",
            StaleDraftReasonValues.Name => "Name changed",
            StaleDraftReasonValues.Email => "Email changed",
            StaleDraftReasonValues.Address => "Address changed",
            StaleDraftReasonValues.Ssn => "SSN changed",
            StaleDraftReasonValues.NoLongerEligible => "Can no longer be filed",
            _ => reason,
        };

    public static string MailingCheck(string check)
        => check switch
        {
            MailingCheckValues.Verified => "Address checked",
            MailingCheckValues.Unverified => "Address not checked",
            MailingCheckValues.CannotBeVerified => "Address can't be verified",
            MailingCheckValues.Missing => "No address",
            _ => check,
        };

    /// <summary>Why a filing action failed. <paramref name="kind"/> is a <see cref="TaxFilingKindValues"/> value.</summary>
    public static string FailureText(string? code, string kind)
    {
        var isFile = kind == TaxFilingKindValues.File;

        return code switch
        {
            TaxFilingFailureValues.NotSent => "TaxBandits could not be reached. Nothing was sent. Try again.",
            TaxFilingFailureValues.NoCredit => isFile
                ? "TaxBandits credit ran out. Some may already have been sent. Add credit in TaxBandits, then file the drafts that are left."
                : "TaxBandits credit ran out. Add credit in TaxBandits, then try again.",
            TaxFilingFailureValues.RateLimited => "TaxBandits was limiting requests. Wait a few minutes, then try again.",
            TaxFilingFailureValues.Refused => "TaxBandits refused the request. Try again. If it keeps happening, email website@bowlneba.com.",
            TaxFilingFailureValues.ResultUnknown => "TaxBandits did not answer. The website is checking what "
                + (isFile ? "was sent. Do not send again; " : "was created. ") + "you do not need to do anything.",
            TaxFilingFailureValues.TimedOut => "The action did not finish in time. Check the list before you try again.",
            TaxFilingFailureValues.NotAuthorized => "The action had no two-factor proof, so nothing was done. Try again.",
            TaxFilingFailureValues.OutOfDate => "A draft changed after you pressed File, so nothing was sent for it. Discard it and prepare again.",
            _ => "The action did not finish. Check the list before you try again.",
        };
    }

    /// <summary>What a rejected or errored return means and what to do.</summary>
    public static string ProblemText(FilingReturnResponse row)
    {
        var code = row.ErrorCode is null ? string.Empty : " (" + row.ErrorCode + ")";
        var field = FieldLabel(row.ErrorField);

        return row.Status == TaxReturnStatusValues.Rejected
            ? "Rejected: the IRS did not accept " + (field is null ? "the return" : "the " + field) + code
                + ". Fix it, then prepare again."
            : "Error: TaxBandits refused " + (field is null ? "the return" : "the " + field) + code
                + ". Prepare again after fixing it.";
    }

    /// <summary>The line under a sent return's status.</summary>
    public static string SentDetail(FilingReturnResponse row)
    {
        if (IsFailed(row.Status))
        {
            return ProblemText(row);
        }

        if (row.NeedsCorrection)
        {
            return "Correct in TaxBandits: earnings changed"
                + (row.CurrentTotalAmount is { } total ? " to " + TaxEarningsDisplay.Money(total) : string.Empty);
        }

        if (row.Status == TaxReturnStatusValues.Filing)
        {
            return "Sent; no answer yet";
        }

        if (row.MailOrderedAtUtc is { } ordered)
        {
            return "Mail ordered " + ShortDate(ordered);
        }

        if (row.MailRequestedAtUtc is not null)
        {
            return "Mail asked for; waiting for TaxBandits to confirm";
        }

        if (row.ConsentStatus == ConsentStatusValues.Consented)
        {
            return "Consented online";
        }

        return row.Delivery switch
        {
            DeliveryMethodValues.PostalOnly => "Goes by mail",
            DeliveryMethodValues.PostalAndOnline => "Goes by email and mail",
            _ => row.OnlineAccessStatus == OnlineAccessStatusValues.EmailSent
                ? "Email sent; waiting for consent"
                : "Email not sent yet",
        };
    }

    // The names are the adapter's allow list; anything else reads as "the return".
    private static string? FieldLabel(string? field)
        => field?.ToUpperInvariant() switch
        {
            "TIN" or "TINTYPE" => "SSN",
            "FIRSTNM" => "first name",
            "MIDDLENM" => "middle name",
            "LASTNM" => "last name",
            "SUFFIX" => "suffix",
            "ADDRESS1" or "ADDRESS2" => "street",
            "CITY" => "city",
            "PROVINCEORSTATE" => "state",
            "ZIPCD" => "ZIP code",
            "COUNTRY" => "country",
            "EMAIL" => "email",
            _ => null,
        };
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingWaitingWork.cs

```csharp
using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

internal sealed class TaxFilingWaitingWork(ApiExecutor executor, ITaxReportingApi taxReportingApi) : IWaitingWorkSource
{
    private const string ApiName = "TaxReporting";

    public ManagementModule Owner => TaxFilingModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        // The API owns the Eastern-time rule for which year is current.
        var years = await executor.ExecuteAsync(ApiName, "ListTaxYears", taxReportingApi.ListTaxYearsAsync, cancellationToken);

        if (years.IsError)
        {
            return years.Errors;
        }

        if (years.Value.Items.FirstOrDefault(year => year.IsCurrent) is not { } current)
        {
            return Error.Failure("TaxReporting.NoCurrentYear", "The API listed no current tax year.");
        }

        List<WaitingWork> lines = [];

        foreach (var year in new[] { current.Year - 1, current.Year })
        {
            var counts = await executor.ExecuteAsync(
                ApiName, "GetTaxReturnCounts",
                ct => taxReportingApi.GetTaxReturnCountsAsync(year, TaxFormValues.Misc1099, ct), cancellationToken);

            if (counts.IsError)
            {
                return counts.Errors;
            }

            var text = TaxEarningsDisplay.YearText(year);
            lines.Add(new(
                counts.Value.RejectedCount + counts.Value.ErrorCount + counts.Value.ChangedCount,
                "1099 return for " + text + " needs attention",
                "1099 returns for " + text + " need attention",
                TaxFilingModule.Href(year)));
        }

        IReadOnlyCollection<WaitingWork> found = lines;

        return found.ToErrorOr();
    }
}
```

#### Page

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingStage.cs

```csharp
namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>The page's three numbered stages.</summary>
public enum FilingStage
{
    /// <summary>Who can be prepared, is blocked or is left out.</summary>
    Prepare = 1,

    /// <summary>Drafts, not sent.</summary>
    CheckAndFile = 2,

    /// <summary>Sent returns.</summary>
    FollowUp = 3,
}

/// <summary>Typing in one bowler's reason box.</summary>
public sealed record ReasonChange(string BowlerId, string Text);
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingPage.razor

```razor
@page "/management/tax/filing"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Account.TwoFactor
@using Neba.Website.Server.Management.TaxReporting.Earnings
@using Neba.Website.Server.Management.TaxReporting.Filing
@attribute [Authorize(Policy = TaxFilingModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>1099 Filing - BowlNEBA</PageTitle>

<ManagementPageHeader Title="1099 Filing" Description="@HeaderText" HelpDocName="1099-filing">
    <Actions>
        @if (_year is { } year)
        {
            if (_yearsState == EarningsLoadState.Failed)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadYearsAsync">Reload years</button>
            }
            <TaxYearReadinessPill State="@_readinessState" Readiness="@_readiness" IsOpen="@_readinessOpen"
                                  PanelId="@ReadinessPanelId" OnToggle="ToggleReadiness" />
            <TaxYearPicker Years="@_years" Selected="@year" OnChange="ChangeYear" />
        }
    </Actions>
</ManagementPageHeader>

<div class="tf">
    @if (_outOfRangeYear is { } missing)
    {
        <div class="mgmt-sheet mgmt-state" role="status">
            <p>There is no tax year @missing.</p>
            <a class="neba-btn neba-btn-secondary" href="@TaxFilingModule.Href(null)">Go to the current year</a>
        </div>
    }
    else if (_year is { } year)
    {
        <TaxYearReadinessPanel Id="@ReadinessPanelId" IsOpen="@_readinessOpen" State="@_readinessState"
                               Readiness="@_readiness" OnRetry="LoadReadinessAsync" />

        if (_review is null && _loadFailed)
        {
            <section class="mgmt-sheet mgmt-state" role="alert">
                <h2>The filing page did not load</h2>
                <p>Nothing was changed or sent. Try again.</p>
                <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadReviewAsync">Try again</button>
            </section>
        }
        else if (_review is not { } review)
        {
            <DelayedSkeleton IsLoading="@true" Label="Loading the filing review">
                <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
                <ChildContent></ChildContent>
            </DelayedSkeleton>
        }
        else
        {
            <FilingDeadlines Year="@year" SendBy="@review.SendBy" IrsDeadline="@review.IrsDeadline"
                             AutomaticMailOn="@review.AutomaticMailOn" Today="@Today"
                             HasSent="@(_sent.Count > 0)" HasDrafts="@(_drafts.Count > 0)" />

            if (FailureText is { } failure)
            {
                <p class="mgmt-note mgmt-note-bad" role="alert">@failure</p>
            }
            if (_summary is not null)
            {
                <p class="mgmt-note @(_summaryHasErrors ? "mgmt-note-warn" : null)" role="status">@_summary</p>
            }
            if (_notice is not null)
            {
                <p class="mgmt-note mgmt-note-bad" role="alert">@_notice</p>
            }
            if (_loadFailed)
            {
                <div class="mgmt-note mgmt-note-warn" role="alert">
                    <span>The list could not be reloaded and may be old.</span>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadReviewAsync">Reload</button>
                </div>
            }

            if (IsRunning && _watchTotal > 0)
            {
                <FilingProgress Verb="@(_watchKind == TaxFilingKindValues.File ? "Filing" : "Preparing")"
                                Done="@_done" Total="@_watchTotal" />
            }

            if (IsNobody)
            {
                <section class="mgmt-sheet mgmt-state">
                    <h2>Nobody needs a 1099 for @year</h2>
                    <p>No bowler reached the threshold. <a class="neba-link" href="@TaxEarningsModule.Href(year)">See Earnings</a>.</p>
                </section>
            }
            else
            {
                <FilingStages Selected="@Stage" ReadyCount="@review.Candidates.Count" FailedCount="@FailedReadyCount"
                              BlockedCount="@review.Blocked.Count" LeftOutCount="@review.LeftOut.Count"
                              DraftCount="@_drafts.Count" OutOfDateCount="@OutOfDateCount" SentCount="@_sent.Count"
                              OnSelect="@(stage => _chosenStage = stage)" />

                <div class="tf-stack" role="tabpanel" id="filing-stage" aria-labelledby="@("filing-tab-" + (int)Stage)">
                    @switch (Stage)
                    {
                        case FilingStage.Prepare:
                            if (review.Candidates.Count == 0 && review.Blocked.Count == 0 && review.LeftOut.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>Nothing is waiting to be prepared.</p></section>
                            }
                            else
                            {
                                if (review.Candidates.Count > 0 || review.Blocked.Count > 0)
                                {
                                    <PrepareSection Year="@year" Candidates="@review.Candidates" Latest="@_latest"
                                                    Reasons="@_reasons" ReasonErrors="@_reasonErrors" CanAct="@_canFile"
                                                    CanOpenAddresses="@_canViewAddresses" BlockedReason="@PrepareBlockedReason"
                                                    IsBusy="@_isBusy" OnReason="SetReason" OnPrepare="PrepareAsync" />
                                }
                                <BlockedBowlers Year="@year" Blocked="@review.Blocked" LeftOut="@review.LeftOut" Latest="@_latest"
                                                CanAct="@_canFile" CanOpenAddresses="@_canViewAddresses" />
                            }
                            break;

                        case FilingStage.CheckAndFile:
                            if (_drafts.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>There are no drafts. Prepare returns first.</p></section>
                            }
                            else
                            {
                                <DraftsSection Year="@year" Rows="@_drafts" CanAct="@_canFile" IsRunning="@IsRunning"
                                               FileBlockedReason="@FileBlockedReason" FileCount="@PreparedCount"
                                               OnDiscard="AskDiscard" OnDiscardAll="AskDiscardAll"
                                               OnFile="@(() => _isFileConfirmOpen = true)" />
                            }
                            break;

                        default:
                            if (_sent.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>Nothing has been sent for @year.</p></section>
                            }
                            else
                            {
                                <FiledReturnsTable Year="@year" Rows="@_sent" CanAct="@_canFile" IsRunning="@IsRunning"
                                                   OnMail="AskMail" OnCorrected="AskCorrected" OnDiscard="AskDiscard" />
                            }
                            break;
                    }
                </div>
            }
        }
    }
</div>

<FileConfirmModal IsOpen="@_isFileConfirmOpen" Count="@PreparedCount" Year="@(_year ?? 0)"
                  OnConfirm="FileAsync" OnCancel="@(() => _isFileConfirmOpen = false)" />

<ConfirmActionModal IsOpen="@(_confirm is not null)" Title="@(_confirm?.Title ?? string.Empty)"
                    Message="@(_confirm?.Message ?? string.Empty)" ConfirmLabel="@(_confirm?.Label ?? "Confirm")"
                    BusyLabel="Working..." ConfirmButtonClass="@(_confirm?.ButtonClass ?? "neba-btn-primary")"
                    OnConfirm="ConfirmAsync" OnCancel="@(() => _confirm = null)" />

<RecentCodeGate @ref="_gate" Activity="@_activity" Verb="@_verb" />

<DirtyFormGuard IsDirty="@IsDirty" />
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingPage.razor.cs

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>Tax Reporting &gt; 1099 Filing: prepare, check and file, and follow up a year's 1099-MISC returns.</summary>
public sealed partial class TaxFilingPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";
    private const string Form = TaxFormValues.Misc1099;
    private const string ReadinessPanelId = "filing-readiness";
    private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(3);

    private sealed record Confirmation(string Title, string Message, string Label, string ButtonClass, Func<Task> Run);

    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _readinessWork;
    private CancellationTokenSource? _reviewWork;
    private CancellationTokenSource? _poll;
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _canFile;
    private bool _canViewAddresses;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;
    private TaxYearReadinessResponse? _readiness;
    private EarningsLoadState _readinessState = EarningsLoadState.Loading;
    private bool _readinessOpen;

    private FilingReviewResponse? _review;
    private bool _loadFailed;
    private Dictionary<string, FilingReturnResponse> _latest = [with(StringComparer.Ordinal)];
    private IReadOnlyList<FilingReturnResponse> _drafts = [];
    private IReadOnlyList<FilingReturnResponse> _sent = [];

    // Null until a review loads, so the default is chosen from data.
    private FilingStage? _chosenStage;
    private FilingStage Stage => _chosenStage ?? FilingStage.Prepare;

    private readonly Dictionary<string, string> _reasons = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _reasonErrors = [with(StringComparer.Ordinal)];

    private string? _watching;
    private string _watchKind = TaxFilingKindValues.Prepare;
    private int _watchTotal;
    private int _done;
    private string? _summary;
    private bool _summaryHasErrors;

    private bool _isBusy;
    private string? _notice;
    private Confirmation? _confirm;
    private bool _isFileConfirmOpen;
    private string _activity = "This action";
    private string _verb = "continue";
    private RecentCodeGate? _gate;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the page's default.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? "1099-MISC for tax year " + TaxEarningsDisplay.YearText(year) : null;

    private DateOnly Today => TaxFilingDisplay.EasternDate(TimeProvider.GetUtcNow());

    private bool IsRunning => _watching is not null;

    private int PreparedCount => _drafts.Count(row => row.Status == TaxReturnStatusValues.Prepared);

    private int OutOfDateCount => _drafts.Count(row => row.IsOutOfDate);

    private int FailedReadyCount
        => _review?.Candidates.Concat(_review.Blocked).Count(row => _latest.TryGetValue(row.BowlerId, out var latest)
            && TaxFilingDisplay.IsFailed(latest.Status)) ?? 0;

    private bool IsNobody
        => _review is { Candidates.Count: 0, Blocked.Count: 0, LeftOut.Count: 0, Returns.Count: 0 } && !IsRunning;

    private bool IsDirty
        => _review?.Candidates.Any(row => row.NeedsReason
            && !string.IsNullOrWhiteSpace(_reasons.GetValueOrDefault(row.BowlerId))) == true;

    // An unknown result stops being news once no return is waiting on it.
    private string? FailureText
        => _review?.LatestFiling is { State: TaxFilingStateValues.Failed } filing
            && (filing.FailureCode != TaxFilingFailureValues.ResultUnknown
                || _review.Returns.Any(row => row.Status is TaxReturnStatusValues.Filing or TaxReturnStatusValues.Preparing))
            ? TaxFilingDisplay.FailureText(filing.FailureCode, filing.Kind)
            : null;

    private string? NotReadyReason
    {
        get
        {
            if (_review is not { IsReady: false } || _year is not { } year)
            {
                return null;
            }

            var failing = _readiness is null ? 0 : TaxEarningsDisplay.BlockingCount(_readiness);
            var start = TaxEarningsDisplay.YearText(year) + " is not ready";

            return failing == 0
                ? start + " to file."
                : start + ": " + TaxEarningsDisplay.Number(failing) + (failing == 1 ? " check fails." : " checks fail.");
        }
    }

    private string? RunningReason => IsRunning ? "Wait for the current action to finish." : null;

    private string? PrepareBlockedReason
        => NotReadyReason
            ?? (_review is { IsPrepareOpen: false } ? "Preparing opens January 1." : null)
            ?? RunningReason
            ?? (_review is { Candidates.Count: 0 } ? "There is no one to prepare." : null);

    private string? FileBlockedReason
    {
        get
        {
            var stale = OutOfDateCount;

            if (stale > 0)
            {
                return TaxFilingDisplay.Drafts(stale) + (stale == 1 ? " is" : " are")
                    + " out of date. Discard " + (stale == 1 ? "it" : "them") + " and prepare again.";
            }

            return NotReadyReason ?? RunningReason ?? (PreparedCount == 0 ? "There are no drafts to send." : null);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canFile = (await Authorization.AuthorizeAsync(state.User, Permissions.FileTaxReturns.PolicyName)).Succeeded;
        _canViewAddresses = (await Authorization.AuthorizeAsync(state.User, Permissions.ViewBowlerAddresses.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        if (!string.Equals(
                Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxFilingModule.Route, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var year = Year ?? TaxFilingDisplay.DefaultYear(TimeProvider.GetUtcNow());

        if (!TaxEarningsDisplay.IsTaxYear(year))
        {
            ClearYear();
            _outOfRangeYear = year;
            return Task.CompletedTask;
        }

        _outOfRangeYear = null;

        if (year == _year)
        {
            return Task.CompletedTask;
        }

        ClearYear();
        _year = year;

        List<Task> work = [LoadReviewAsync(), LoadReadinessAsync()];

        if (_years is null)
        {
            work.Add(LoadYearsAsync());
        }

        return Task.WhenAll(work);
    }

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxFilingModule.Href(year));

    private void ToggleReadiness() => _readinessOpen = !_readinessOpen;

    private async Task LoadYearsAsync()
    {
        var token = Restart(ref _yearsWork);
        _yearsState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(ApiName, "ListTaxYears", TaxReportingApi.ListTaxYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _years = result.IsError ? null : [.. result.Value.Items];
        _yearsState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadReadinessAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _readinessWork);
        _readinessState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxYearReadiness", ct => TaxReportingApi.GetTaxYearReadinessAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _readiness = result.IsError ? null : result.Value;
        _readinessState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    // A reload keeps what is shown until the answer arrives.
    private async Task LoadReviewAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _reviewWork);
        _loadFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetFilingReview", ct => TaxReportingApi.GetFilingReviewAsync(year, Form, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _loadFailed = true;
            ShowChanges();
            return;
        }

        Apply(result.Value);
        ShowChanges();
    }

    private void Apply(FilingReviewResponse review)
    {
        _review = review;
        _latest = review.Returns.ToDictionary(row => row.BowlerId, StringComparer.Ordinal);

        _drafts = [.. review.Returns.Where(row =>
            row.Status is TaxReturnStatusValues.Prepared or TaxReturnStatusValues.Preparing)];

        // A rejected or errored bowler who is back in Prepare is shown there only.
        var inPrepare = review.Candidates.Concat(review.Blocked).Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);

        _sent = [.. review.Returns.Where(row =>
            row.Status is TaxReturnStatusValues.Filing or TaxReturnStatusValues.Filed or TaxReturnStatusValues.Accepted
            || (TaxFilingDisplay.IsFailed(row.Status) && !inPrepare.Contains(row.BowlerId)))];

        var latest = review.LatestFiling;
        var isLatestRunning = latest?.State is TaxFilingStateValues.Queued or TaxFilingStateValues.Running;

        if (isLatestRunning && _watching != latest!.FilingId)
        {
            Watch(latest.FilingId, latest.Kind, total: 0);
        }

        _chosenStage ??= DefaultStage(review);
    }

    private FilingStage DefaultStage(FilingReviewResponse review)
    {
        if (PreparedCount > 0)
        {
            return FilingStage.CheckAndFile;
        }

        return _sent.Count > 0 && !IsRunning && review.Candidates.Count == 0 ? FilingStage.FollowUp : FilingStage.Prepare;
    }

    private void Watch(string filingId, string kind, int total)
    {
        Stop(ref _poll);
        _watching = filingId;
        _watchKind = kind;
        _watchTotal = total;
        _done = 0;
        _summary = null;
        _poll = new CancellationTokenSource();
        _ = PollAsync(filingId, _poll.Token);
    }

    private async Task PollAsync(string filingId, CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(PollEvery, TimeProvider);

            while (await timer.WaitForNextTickAsync(token))
            {
                await InvokeAsync(() => PollOnceAsync(filingId, token));
            }
        }
        catch (OperationCanceledException)
        {
            // The filing finished, the year changed or the page closed.
        }
    }

    private async Task PollOnceAsync(string filingId, CancellationToken token)
    {
        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxFiling", ct => TaxReportingApi.GetTaxFilingAsync(filingId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            // A missed poll is tried again; a missing filing is not.
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await FinishWatchingAsync(null);
            }

            return;
        }

        var filing = result.Value;
        _watchKind = filing.Kind;
        _watchTotal = filing.ReturnCount;
        _done = Done(filing);

        if (filing.State is TaxFilingStateValues.Completed or TaxFilingStateValues.Failed)
        {
            await FinishWatchingAsync(filing);
            return;
        }

        ShowChanges();
    }

    private static int Done(TaxFilingResponse filing)
        => filing.Returns.Count(row => filing.Kind == TaxFilingKindValues.File
            ? row.Status is not (TaxReturnStatusValues.Prepared or TaxReturnStatusValues.Filing)
            : row.Status != TaxReturnStatusValues.Preparing);

    private async Task FinishWatchingAsync(TaxFilingResponse? filing)
    {
        _watching = null;
        Stop(ref _poll);

        // A failed filing's message comes from the reloaded review's latest filing.
        if (filing is { State: TaxFilingStateValues.Completed })
        {
            var errors = filing.Returns.Count(row => TaxFilingDisplay.IsFailed(row.Status));
            var verb = filing.Kind == TaxFilingKindValues.File ? " filed" : " prepared";

            _summaryHasErrors = errors > 0;
            _summary = TaxEarningsDisplay.Number(filing.ReturnCount - errors) + verb
                + (errors > 0 ? ", " + TaxEarningsDisplay.Number(errors) + " had errors." : ".");
        }

        _chosenStage = null;
        await LoadReviewAsync();
    }

    private void SetReason(ReasonChange change)
    {
        _reasons[change.BowlerId] = change.Text;
        _reasonErrors.Remove(change.BowlerId);
    }

    private Task PrepareAsync()
    {
        if (_review is null || _year is not { } year || PrepareBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        var needed = _review.Candidates.Where(row => row.NeedsReason).Select(row => row.BowlerId).ToList();

        _reasonErrors.Clear();
        _reasonErrors.UnionWith(needed.Where(id => string.IsNullOrWhiteSpace(_reasons.GetValueOrDefault(id))));

        if (_reasonErrors.Count > 0)
        {
            return Task.CompletedTask;
        }

        // Built once, so the run after a two-factor code sends the same request.
        var request = new PrepareTaxReturnsRequest
        {
            Year = year,
            Form = Form,
            Preparation = new()
            {
                OverrideReasons = [.. needed.Select(id => new OverrideReasonInput { BowlerId = id, Reason = _reasons[id].Trim() })],
            },
        };

        return ActAsync(
            "Preparing returns", "prepare",
            token => Executor.ExecuteAsync(
                ApiName, "PrepareTaxReturns", ct => TaxReportingApi.PrepareTaxReturnsAsync(year, Form, request, ct), token),
            response =>
            {
                // Sent, so nothing typed is left to lose.
                _reasons.Clear();
                Watch(response.FilingId, TaxFilingKindValues.Prepare, response.ReturnCount);
            });
    }

    private Task FileAsync()
    {
        _isFileConfirmOpen = false;

        if (_year is not { } year || FileBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        var count = PreparedCount;
        var request = new FileTaxReturnsRequest
        {
            Year = year,
            Form = Form,
            Transmission = new() { ExpectedCount = count },
        };

        return ActAsync(
            "Filing", "file",
            token => Executor.ExecuteAsync(
                ApiName, "FileTaxReturns", ct => TaxReportingApi.FileTaxReturnsAsync(year, Form, request, ct), token),
            response => Watch(response.FilingId, TaxFilingKindValues.File, count));
    }

    private void AskDiscard(FilingReturnResponse row)
        => _confirm = new(
            "Discard this draft?", "It is removed from TaxBandits. The bowler can be prepared again.",
            "Discard draft", "neba-btn-danger",
            () => ActAsync(
                "Discarding a draft", "discard",
                token => Executor.ExecuteAsync(
                    ApiName, "DiscardTaxReturn", ct => TaxReportingApi.DiscardTaxReturnAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Discarded", "The draft was discarded.", NotifySeverity.Success)));

    private void AskDiscardAll()
    {
        if (_year is not { } year)
        {
            return;
        }

        _confirm = new(
            "Discard all " + TaxFilingDisplay.Drafts(PreparedCount) + "?",
            "They are removed from TaxBandits. Nothing has been sent.",
            "Discard all drafts", "neba-btn-danger",
            () => ActAsync(
                "Discarding drafts", "discard",
                token => Executor.ExecuteAsync(
                    ApiName, "DiscardTaxReturnDrafts",
                    ct => TaxReportingApi.DiscardTaxReturnDraftsAsync(year, Form, ct), token),
                _ => Toasts.Show("Discarded", "The drafts were discarded.", NotifySeverity.Success)));
    }

    private void AskMail(FilingReturnResponse row)
        => _confirm = new(
            "Mail a paper copy?", "TaxBandits charges for each mailed copy. It goes to the address on the return.",
            "Mail a copy", "neba-btn-primary",
            () => ActAsync(
                "Ordering a mailed copy", "order the copy",
                token => Executor.ExecuteAsync(
                    ApiName, "OrderMailedCopy", ct => TaxReportingApi.OrderMailedCopyAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Mail ordered", "A mailed copy is ordered.", NotifySeverity.Success)));

    private void AskCorrected(FilingReturnResponse row)
        => _confirm = new(
            "Mark this return corrected?", "Do this only after you have filed the correction in TaxBandits.",
            "Marked corrected", "neba-btn-primary",
            () => ActAsync(
                "Marking a return corrected", "mark it corrected",
                token => Executor.ExecuteAsync(
                    ApiName, "MarkTaxReturnCorrected",
                    ct => TaxReportingApi.MarkTaxReturnCorrectedAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Saved", "Marked as corrected.", NotifySeverity.Success)));

    private Task ConfirmAsync()
    {
        var confirm = _confirm;

        // Closed first, so the code prompt is not under it.
        _confirm = null;
        return confirm?.Run() ?? Task.CompletedTask;
    }

    // The API decides whether the last two-factor code is recent enough; the gate asks only when it refuses.
    private async Task ActAsync<T>(
        string activity, string verb, Func<CancellationToken, Task<ErrorOr<T>>> send, Action<T> onDone)
    {
        if (_isBusy || _gate is null)
        {
            return;
        }

        _isBusy = true;
        _activity = activity;
        _verb = verb;
        _notice = null;
        _summary = null;
        var year = _year;

        // Not cancelled: TaxBandits may already have acted when the person leaves.
        var result = await _gate.RunAsync(send, CancellationToken.None);

        if (_isDisposed || _year != year)
        {
            return;
        }

        _isBusy = false;

        if (result.IsError)
        {
            _notice = ErrorText(result.FirstError);

            // A cancelled code prompt or a permission refusal changed nothing.
            if (result.FirstError.IsRecentCodeRequired || IsPermissionRefusal(result.FirstError))
            {
                return;
            }
        }
        else
        {
            onDone(result.Value);
        }

        await Task.WhenAll(LoadReviewAsync(), LoadReadinessAsync());
    }

    private static bool IsPermissionRefusal(Error error)
        => error.Metadata?.ContainsKey(ApiExecutor.PermissionRefusalKey) == true;

    private static string ErrorText(Error error)
    {
        if (error.IsRecentCodeRequired || error.IsTooManyRequests || error.Type is ErrorType.Conflict or ErrorType.Validation)
        {
            return error.Description;
        }

        if (error.Type == ErrorType.NotFound)
        {
            return "That return is no longer there.";
        }

        return IsPermissionRefusal(error)
            ? "You do not have permission to do this."
            : "It may or may not have gone through. Check the list before you try again.";
    }

    private void ClearYear()
    {
        Stop(ref _reviewWork);
        Stop(ref _readinessWork);
        Stop(ref _poll);
        _year = null;
        _review = null;
        _loadFailed = false;
        _latest.Clear();
        _drafts = [];
        _sent = [];
        _chosenStage = null;
        _reasons.Clear();
        _reasonErrors.Clear();
        _watching = null;
        _summary = null;
        _notice = null;
        _confirm = null;
        _isFileConfirmOpen = false;
        _isBusy = false;
        _readiness = null;
        _readinessState = EarningsLoadState.Loading;
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Stop(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Stop(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Stop(ref _yearsWork);
        Stop(ref _readinessWork);
        Stop(ref _reviewWork);
        Stop(ref _poll);
    }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/TaxFilingPage.razor.css

```css
/* Shared by the section components, so scoped from the page. */
.tf ::deep .tf-stack, .tf-stack { display: grid; gap: 1rem; }
.tf ::deep .tf-head { display: flex; flex-wrap: wrap; gap: 0.625rem 1rem; align-items: center; padding: 0.875rem 1.125rem; border-bottom: 1px solid var(--neba-border); }
.tf ::deep .tf-head h2 { margin: 0; }
.tf ::deep .tf-head p { margin: 0; font-size: 0.84375rem; color: var(--neba-text-muted); }
.tf ::deep .tf-foot { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; padding: 0.75rem 1.125rem; border-top: 1px solid var(--neba-border); }
.tf ::deep .tf-foot-end { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; margin-left: auto; }
.tf ::deep .tf-count { display: inline-block; min-width: 1.25rem; margin-left: 0.375rem; padding: 0 0.375rem; border-radius: 99px; background: #eceff4; font-size: 0.75rem; line-height: 1.25rem; text-align: center; }
.tf ::deep .tf-count-bad { background: #fbe6e6; color: #b00608; }
.tf ::deep .tf-scroll { overflow-x: auto; }
.tf ::deep .tf-table { font-size: 0.875rem; }
.tf ::deep .tf-num { text-align: right; font-variant-numeric: tabular-nums; }
.tf ::deep .tf-sub { display: block; font-size: 0.78125rem; font-weight: 400; color: var(--neba-text-muted); }
.tf ::deep .tf-sub-bad { color: #b00608; }
.tf ::deep .tf-sub-warn { color: #b45309; }
.tf ::deep .tf-flag > td { background: #fffaf1; }
.tf ::deep .tf-acts { text-align: right; white-space: nowrap; }

@media (max-width: 767px) {
    .tf ::deep .tf-foot-end { margin-left: 0; }
    .tf ::deep .tf-table .mgmt-pill { width: fit-content; white-space: normal; line-height: 1.25; }
    .tf ::deep .tf-table {
        --neba-data-table-first-col: minmax(0, 2fr);
        --neba-data-table-detail-left: 1 / 3;
        --neba-data-table-detail-inset: 1rem;
    }
}
```

#### Components

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingDeadlines.razor

```razor
@using Neba.Website.Server.Management.TaxReporting.Earnings

<ol class="dates" aria-label="@("Deadlines for tax year " + TaxEarningsDisplay.YearText(Year))">
    <li class="@MailClass">
        <b>@TaxEarningsDisplay.Date(AutomaticMailOn)</b>
        <span>Copies are mailed to anyone who has not consented</span>
    </li>
    <li class="@(HasSent && !HasDrafts ? "done" : "next")">
        <b>@(TaxEarningsDisplay.Date(SendBy) + ", 10:00 AM EST")</b>
        <span>Send to TaxBandits by this time</span>
    </li>
    <li>
        <b>@TaxEarningsDisplay.Date(IrsDeadline)</b>
        <span>IRS filing deadline</span>
    </li>
</ol>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public DateOnly SendBy { get; set; }
    [Parameter, EditorRequired] public DateOnly IrsDeadline { get; set; }
    [Parameter, EditorRequired] public DateOnly AutomaticMailOn { get; set; }
    [Parameter, EditorRequired] public DateOnly Today { get; set; }
    [Parameter, EditorRequired] public bool HasSent { get; set; }
    [Parameter, EditorRequired] public bool HasDrafts { get; set; }

    private string? MailClass
    {
        get
        {
            if (Today > AutomaticMailOn)
            {
                return "done";
            }

            return HasSent ? "next" : null;
        }
    }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingDeadlines.razor.css

```css
.dates { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); margin: 0 0 1rem; padding: 0; list-style: none; }
.dates li { display: grid; gap: 1px; align-content: start; padding: 0.5rem 0.75rem 0 0; border-top: 3px solid var(--neba-border); }
.dates li b { font: 700 1rem/1.3 var(--neba-font-display); }
.dates li span { font-size: 0.8125rem; color: var(--neba-text-muted); }
.dates li.next { border-top-color: var(--neba-blue-700); }
.dates li.next b { color: var(--neba-blue-700); }
.dates li.done { border-top-color: #15803d; }

@media (max-width: 767px) {
    .dates { grid-template-columns: 1fr; gap: 0.5rem; }
    .dates li { padding: 0 0 0 0.625rem; border-top: 0; border-left: 3px solid var(--neba-border); }
    .dates li.next { border-left-color: var(--neba-blue-700); }
    .dates li.done { border-left-color: #15803d; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingStages.razor

```razor
@using Neba.Website.Server.Management.TaxReporting.Earnings
@inject IJSRuntime JsRuntime
@inject ILogger<FilingStages> Logger
@implements IAsyncDisposable

<div class="stages" role="tablist" aria-label="Filing stages" @ref="_list">
    @foreach (var stage in Stages)
    {
        <button type="button" role="tab" id="@("filing-tab-" + (int)stage)" aria-controls="filing-stage"
                aria-selected="@(stage == Selected ? "true" : "false")" tabindex="@(stage == Selected ? "0" : "-1")"
                @onclick="() => OnSelect.InvokeAsync(stage)">
            <span class="corner" aria-hidden="true">@((int)stage)</span>
            <b>@Label(stage)</b>
            <span class="summary">@Summary(stage)</span>
        </button>
    }
</div>

@code {
    private static readonly FilingStage[] Stages = [FilingStage.Prepare, FilingStage.CheckAndFile, FilingStage.FollowUp];

    private ElementReference _list;
    private IJSObjectReference? _module;

    [Parameter, EditorRequired] public FilingStage Selected { get; set; }
    [Parameter, EditorRequired] public int ReadyCount { get; set; }
    [Parameter, EditorRequired] public int FailedCount { get; set; }
    [Parameter, EditorRequired] public int BlockedCount { get; set; }
    [Parameter, EditorRequired] public int LeftOutCount { get; set; }
    [Parameter, EditorRequired] public int DraftCount { get; set; }
    [Parameter, EditorRequired] public int OutOfDateCount { get; set; }
    [Parameter, EditorRequired] public int SentCount { get; set; }
    [Parameter, EditorRequired] public EventCallback<FilingStage> OnSelect { get; set; }

    private static string Label(FilingStage stage)
        => stage switch
        {
            FilingStage.Prepare => "Prepare",
            FilingStage.CheckAndFile => "Check and file",
            _ => "Follow up",
        };

    private string Summary(FilingStage stage)
        => stage switch
        {
            FilingStage.Prepare => PrepareSummary(),
            FilingStage.CheckAndFile => DraftCount == 0
                ? "No drafts"
                : TaxFilingDisplay.Drafts(DraftCount)
                    + (OutOfDateCount > 0 ? ", " + TaxEarningsDisplay.Number(OutOfDateCount) + " out of date" : string.Empty),
            _ => SentCount == 0 ? "Nothing sent" : TaxEarningsDisplay.Number(SentCount) + " sent",
        };

    private string PrepareSummary()
    {
        if (ReadyCount + BlockedCount + LeftOutCount == 0)
        {
            return "Nothing waiting";
        }

        var failed = FailedCount > 0 ? " (" + TaxEarningsDisplay.Number(FailedCount) + " failed)" : string.Empty;
        var leftOut = LeftOutCount > 0 ? ", " + TaxEarningsDisplay.Number(LeftOutCount) + " left out" : string.Empty;

        return TaxEarningsDisplay.Number(ReadyCount) + " ready" + failed + ", "
            + TaxEarningsDisplay.Number(BlockedCount) + " blocked" + leftOut;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _module = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import", "./Management/TaxReporting/Filing/FilingStages.razor.js");
            await _module.InvokeVoidAsync("initialize", _list);
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogInformation(ex, "[FilingStages] Arrow key setup skipped because the circuit disconnected.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogInformation(ex, "[FilingStages] Module disposal skipped because the circuit disconnected.");
        }
    }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingStages.razor.js

The listener goes with the element, so there is nothing to remove. Selection follows focus. Up and Down are included because the stages stack on a phone.

```javascript
const STEPS = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 };

/** The tab to move to for a key, or null when the key is not ours. Left and right wrap. */
export function targetIndex(key, index, count) {
    if (key === 'Home') {
        return 0;
    }

    if (key === 'End') {
        return count - 1;
    }

    return key in STEPS ? (index + STEPS[key] + count) % count : null;
}

export function initialize(list) {
    list.addEventListener('keydown', (event) => {
        if (event.altKey || event.ctrlKey || event.metaKey) {
            return;
        }

        const tabs = [...list.querySelectorAll('[role="tab"]')];
        const index = tabs.indexOf(event.target.closest('[role="tab"]'));
        const next = index < 0 ? null : targetIndex(event.key, index, tabs.length);

        if (next === null) {
            return;
        }

        event.preventDefault();
        tabs[next].focus();
        tabs[next].click();
    });
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingStages.razor.tests.js

```javascript
import { describe, test, expect, beforeEach, jest } from '@jest/globals';
import { initialize, targetIndex } from './FilingStages.razor.js';

describe('targetIndex', () => {
    test.each([
        ['ArrowRight', 0, 1],
        ['ArrowRight', 2, 0],
        ['ArrowLeft', 0, 2],
        ['ArrowDown', 1, 2],
        ['ArrowUp', 1, 0],
        ['Home', 2, 0],
        ['End', 0, 2],
        ['Enter', 0, null],
    ])('%s from %i goes to %s', (key, index, expected) => {
        expect(targetIndex(key, index, 3)).toBe(expected);
    });
});

describe('initialize', () => {
    let tabs;
    const clicked = jest.fn();

    beforeEach(() => {
        clicked.mockClear();
        document.body.innerHTML = '<div role="tablist"><button role="tab"><b>1</b></button><button role="tab">2</button></div>';
        tabs = [...document.querySelectorAll('[role="tab"]')];
        tabs[1].addEventListener('click', clicked);
        initialize(document.querySelector('[role="tablist"]'));
    });

    const press = (key, extra = {}) => {
        const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...extra });
        tabs[0].dispatchEvent(event);
        return event;
    };

    test('should focus and select the next tab', () => {
        const event = press('ArrowRight');

        expect(document.activeElement).toBe(tabs[1]);
        expect(clicked).toHaveBeenCalledTimes(1);
        expect(event.defaultPrevented).toBe(true);
    });

    test.each([['a', {}], ['ArrowRight', { altKey: true }]])('should leave %s %o alone', (key, extra) => {
        const event = press(key, extra);

        expect(clicked).not.toHaveBeenCalled();
        expect(event.defaultPrevented).toBe(false);
    });
});
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingStages.razor.css

```css
.stages { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 0.625rem; margin-bottom: 1rem; }
.stages button { position: relative; display: grid; gap: 2px; align-content: start; padding: 0.625rem 2.75rem 0.625rem 0.875rem; border: 1.5px solid var(--neba-border); background: var(--neba-surface); text-align: left; cursor: pointer; }
.stages .corner { position: absolute; top: 0; right: 0; display: grid; place-items: center; width: 2rem; height: 1.75rem; border-left: 1.5px solid; border-bottom: 1.5px solid; border-color: inherit; font-weight: 700; font-size: 0.875rem; }
.stages b { font: 700 1rem/1.3 var(--neba-font-display); }
.stages .summary { font-size: 0.8125rem; color: var(--neba-text-muted); }
.stages button[aria-selected=true] { border-color: var(--neba-blue-700); background: rgba(62, 79, 217, 0.05); box-shadow: inset 0 -4px 0 var(--neba-blue-700); }
.stages button:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: 2px; }

@media (max-width: 900px) {
    .stages { grid-template-columns: 1fr; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingProgress.razor

```razor
@using Neba.Website.Server.Management.TaxReporting.Earnings

<section class="mgmt-sheet mgmt-pad progress" aria-live="polite">
    <h2>@(Verb + " " + TaxFilingDisplay.Returns(Total))</h2>
    <progress max="@Total" value="@Done" aria-label="@Verb"></progress>
    <p class="mgmt-muted mgmt-small">@(TaxEarningsDisplay.Number(Done) + " of " + TaxEarningsDisplay.Number(Total) + " done. You can leave this page; the work carries on.")</p>
</section>

@code {
    [Parameter, EditorRequired] public string Verb { get; set; } = string.Empty;
    [Parameter, EditorRequired] public int Done { get; set; }
    [Parameter, EditorRequired] public int Total { get; set; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FilingProgress.razor.css

```css
.progress { margin-bottom: 1rem; }
.progress progress { width: 100%; height: 0.5rem; accent-color: var(--neba-blue-700); }
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/PrepareSection.razor

```razor
@using Neba.Api.Contracts.TaxReporting
@using Neba.Api.Contracts.TaxReporting.GetFilingReview
@using Neba.Website.Server.Management.Bowlers.Addresses
@using Neba.Website.Server.Management.TaxReporting.Earnings
@using Neba.Website.Server.Management.TaxReporting.TinMatching

<section class="mgmt-sheet" aria-labelledby="h-prepare">
    <div class="tf-head">
        <h2 id="h-prepare">Ready to prepare <span class="tf-count">@Candidates.Count</span></h2>
        <p>Preparing makes a draft in TaxBandits. Nothing goes to the IRS or the bowler yet.</p>
    </div>

    @if (Candidates.Count > 0)
    {
        <div class="tf-scroll">
            <table class="neba-table neba-data-table tf-table">
                <thead>
                    <tr>
                        <th scope="col">Bowler</th>
                        <th scope="col" class="tf-num">Total</th>
                        <th scope="col">SSN</th>
                        <th scope="col">Address</th>
                        <th scope="col" class="reason-cell">Reason</th>
                    </tr>
                </thead>
                <tbody>
                    @foreach (var row in Candidates)
                    {
                        var failed = Failed(row.BowlerId);

                        <tr @key="row.BowlerId" class="@(failed is null ? null : "tf-flag")">
                            <td>
                                <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">@row.BowlerName</a>
                                @if (failed is not null)
                                {
                                    <span class="tf-sub tf-sub-bad">
                                        @TaxFilingDisplay.ProblemText(failed)
                                        @if (CanAct)
                                        {
                                            <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)" target="_blank">Tax record<span class="sr-only">@(" for " + row.BowlerName + ", opens in a new tab")</span></a>
                                        }
                                    </span>
                                }
                                else if (row.VerifyFirst)
                                {
                                    <span class="tf-sub tf-sub-warn">
                                        Address not verified.
                                        @if (CanAct && CanOpenAddresses)
                                        {
                                            <a class="neba-link" href="@BowlerAddressesModule.Href(bowlerId: row.BowlerId)" target="_blank">Verify it first?<span class="sr-only">@(" for " + row.BowlerName + ", opens in a new tab")</span></a>
                                        }
                                    </span>
                                }
                            </td>
                            <td class="tf-num">@TaxEarningsDisplay.Money(row.TotalAmount)</td>
                            <td><TinStatusPill Status="@row.TinStatus" /></td>
                            <td>
                                <span>
                                    @TaxFilingDisplay.MailingCheck(row.MailingCheck)
                                    @if (row.Delivery == DeliveryMethodValues.PostalOnly)
                                    {
                                        <span class="tf-sub">No email: copy goes by mail</span>
                                    }
                                </span>
                            </td>
                            <td class="reason-cell">
                                @if (row.NeedsReason && CanAct)
                                {
                                    <input type="text" class="neba-input reason" maxlength="500" placeholder="Why use this address?"
                                           aria-label="@ReasonLabel(row)" aria-invalid="@(Invalid(row))"
                                           @bind:get="Reason(row.BowlerId)" @bind:set="value => SetAsync(row.BowlerId, value)"
                                           @bind:event="oninput" />
                                    @if (ReasonErrors.Contains(row.BowlerId))
                                    {
                                        <span class="tf-sub tf-sub-bad" role="alert">Enter a reason.</span>
                                    }
                                }
                                else
                                {
                                    <span class="mgmt-muted">@(row.NeedsReason ? "Needed to prepare" : "Not needed")</span>
                                }
                            </td>
                        </tr>
                    }
                </tbody>
            </table>
        </div>

        if (CanAct && Candidates.Any(row => row.NeedsReason))
        {
            <ul class="phone-reasons">
                @foreach (var row in Candidates.Where(row => row.NeedsReason))
                {
                    <li @key="row.BowlerId">
                        <label class="mgmt-small">
                            @ReasonLabel(row)
                            <input type="text" class="neba-input" maxlength="500" aria-invalid="@(Invalid(row))"
                                   @bind:get="Reason(row.BowlerId)" @bind:set="value => SetAsync(row.BowlerId, value)"
                                   @bind:event="oninput" />
                        </label>
                        @if (ReasonErrors.Contains(row.BowlerId))
                        {
                            <span class="tf-sub tf-sub-bad" role="alert">Enter a reason.</span>
                        }
                    </li>
                }
            </ul>
        }
    }

    @if (CanAct)
    {
        <div class="tf-foot">
            <span class="tf-foot-end">
                <BlockableButton BlockedReason="@BlockedReason" IsBusy="@IsBusy" OnClick="OnPrepare">
                    @("Prepare " + TaxFilingDisplay.Returns(Candidates.Count))
                </BlockableButton>
            </span>
        </div>
    }
</section>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public IReadOnlyCollection<FilingCandidateResponse> Candidates { get; set; } = [];

    /// <summary>Each bowler's latest return, by bowler id.</summary>
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, FilingReturnResponse> Latest { get; set; } = default!;

    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Reasons { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyCollection<string> ReasonErrors { get; set; } = [];
    [Parameter, EditorRequired] public bool CanAct { get; set; }
    [Parameter, EditorRequired] public bool CanOpenAddresses { get; set; }
    [Parameter, EditorRequired] public string? BlockedReason { get; set; }
    [Parameter, EditorRequired] public bool IsBusy { get; set; }
    [Parameter, EditorRequired] public EventCallback<ReasonChange> OnReason { get; set; }
    [Parameter, EditorRequired] public EventCallback OnPrepare { get; set; }

    private FilingReturnResponse? Failed(string bowlerId)
        => Latest.TryGetValue(bowlerId, out var row) && TaxFilingDisplay.IsFailed(row.Status) ? row : null;

    private static string ReasonLabel(FilingCandidateResponse row)
        => "Reason for filing " + row.BowlerName + " without a verified address";

    private string Reason(string bowlerId) => Reasons.TryGetValue(bowlerId, out var text) ? text : string.Empty;

    private string? Invalid(FilingCandidateResponse row) => ReasonErrors.Contains(row.BowlerId) ? "true" : null;

    private Task SetAsync(string bowlerId, string text) => OnReason.InvokeAsync(new ReasonChange(bowlerId, text));
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/PrepareSection.razor.css

```css
.reason { width: 100%; min-width: 13rem; }
.phone-reasons { display: none; }

@media (max-width: 767px) {
    /* Reason boxes are a stacked list on a phone, never table cells. */
    .tf-table th.reason-cell,
    .tf-table td.reason-cell { display: none !important; }

    .phone-reasons { display: grid; gap: 0.75rem; margin: 0; padding: 0.75rem 1rem; list-style: none; }
    .phone-reasons label { display: grid; gap: 0.25rem; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/BlockedBowlers.razor

```razor
@using Neba.Api.Contracts.TaxReporting.GetFilingReview
@using Neba.Website.Server.Management.Bowlers.Addresses
@using Neba.Website.Server.Management.TaxReporting.Earnings

@if (Blocked.Count > 0 || LeftOut.Count > 0)
{
    <section class="mgmt-sheet" aria-label="Blocked and left out">
        @if (Blocked.Count > 0)
        {
            <div class="tf-head">
                <h2>Cannot be prepared yet <span class="tf-count tf-count-bad">@Blocked.Count</span></h2>
                <p>Fix each one, then prepare. Links open in a new tab, so typed reasons stay here.</p>
            </div>
            <div class="tf-scroll">
                <table class="neba-table tf-table">
                    <thead>
                        <tr><th scope="col">Bowler</th><th scope="col" class="tf-num">Total</th><th scope="col">What is wrong</th></tr>
                    </thead>
                    <tbody>
                        @foreach (var row in Blocked)
                        {
                            <tr @key="row.BowlerId">
                                <td>
                                    <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">@row.BowlerName</a>
                                    @if (Latest.TryGetValue(row.BowlerId, out var latest) && TaxFilingDisplay.IsFailed(latest.Status))
                                    {
                                        <span class="tf-sub tf-sub-bad">@TaxFilingDisplay.ProblemText(latest)</span>
                                    }
                                </td>
                                <td class="tf-num">@TaxEarningsDisplay.Money(row.TotalAmount)</td>
                                <td>
                                    @(string.Join(". ", row.BlockReasons.Select(TaxFilingDisplay.BlockReason)) + ".")
                                    @if (CanAct)
                                    {
                                        if (row.BlockReasons.Any(reason => !TaxFilingDisplay.IsAddressReason(reason)))
                                        {
                                            <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)" target="_blank">Tax record<span class="sr-only">@(" for " + row.BowlerName + ", opens in a new tab")</span></a>
                                        }
                                        if (CanOpenAddresses && row.BlockReasons.Any(TaxFilingDisplay.IsAddressReason))
                                        {
                                            <a class="neba-link" href="@BowlerAddressesModule.Href(bowlerId: row.BowlerId)" target="_blank">Fix address<span class="sr-only">@(" for " + row.BowlerName + ", opens in a new tab")</span></a>
                                        }
                                    }
                                </td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        }

        @if (LeftOut.Count > 0)
        {
            <details class="left-out">
                <summary>@("bowler".ToQuantity(LeftOut.Count, "N0", DisplayCulture.English) + (LeftOut.Count == 1 ? " is left out" : " are left out"))</summary>
                <ul>
                    @foreach (var row in LeftOut)
                    {
                        <li @key="row.BowlerId">
                            <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">@row.BowlerName</a>@(", " + TaxEarningsDisplay.Money(row.TotalAmount) + ": " + string.Join(", ", row.LeftOutReasons.Select(TaxFilingDisplay.LeftOutReason)))
                        </li>
                    }
                </ul>
            </details>
        }
    </section>
}

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public IReadOnlyCollection<FilingCandidateResponse> Blocked { get; set; } = [];
    [Parameter, EditorRequired] public IReadOnlyCollection<LeftOutBowlerResponse> LeftOut { get; set; } = [];
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, FilingReturnResponse> Latest { get; set; } = default!;
    [Parameter, EditorRequired] public bool CanAct { get; set; }
    [Parameter, EditorRequired] public bool CanOpenAddresses { get; set; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/BlockedBowlers.razor.css

```css
.left-out { padding: 0.625rem 1.125rem; border-top: 1px solid var(--neba-border); font-size: 0.875rem; }
.left-out summary { color: var(--neba-blue-700); cursor: pointer; }
.left-out ul { margin: 0.5rem 0 0; padding-left: 1.125rem; color: var(--neba-text-muted); }
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/DraftsSection.razor

```razor
@using Neba.Api.Contracts.TaxReporting
@using Neba.Api.Contracts.TaxReporting.GetFilingReview
@using Neba.Website.Server.Management.TaxReporting.Earnings

<section class="mgmt-sheet" aria-labelledby="h-drafts">
    <div class="tf-head">
        <h2 id="h-drafts">Drafts, not sent <span class="tf-count">@Rows.Count</span></h2>
        <p>Check names and amounts. Filing sends them to the IRS and each bowler.</p>
    </div>
    <div class="tf-scroll">
        <table class="neba-table neba-data-table tf-table">
            <thead>
                <tr>
                    <th scope="col">Bowler</th>
                    <th scope="col" class="tf-num">Total</th>
                    <th scope="col">Status</th>
                    @if (CanAct)
                    {
                        <th scope="col"><span class="sr-only">Actions</span></th>
                    }
                </tr>
            </thead>
            <tbody>
                @foreach (var row in Rows)
                {
                    <tr @key="row.ReturnId" class="@(row.IsOutOfDate ? "tf-flag" : null)">
                        <td><a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">@row.BowlerName</a></td>
                        <td class="tf-num">@TaxEarningsDisplay.Money(row.TotalAmount)</td>
                        <td>
                            <span>
                                @if (row.IsOutOfDate)
                                {
                                    <span class="mgmt-pill mgmt-pill-warn">Out of date</span>
                                    foreach (var reason in row.OutOfDateReasons)
                                    {
                                        <span class="tf-sub tf-sub-warn">@TaxFilingDisplay.StaleReason(reason, row.CurrentTotalAmount)</span>
                                    }
                                }
                                else
                                {
                                    <span class="mgmt-pill @TaxFilingDisplay.StatusPillClass(row.Status)">@TaxFilingDisplay.StatusLabel(row.Status)</span>
                                }
                            </span>
                        </td>
                        @if (CanAct)
                        {
                            <td class="tf-acts">
                                @if (row.CanDiscard)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled="@IsRunning"
                                            aria-label="@("Discard the draft for " + row.BowlerName)" @onclick="() => OnDiscard.InvokeAsync(row)">Discard</button>
                                }
                            </td>
                        }
                    </tr>
                }
            </tbody>
        </table>
    </div>

    @if (CanAct)
    {
        <div class="tf-foot">
            <button type="button" class="neba-btn neba-btn-secondary" disabled="@(IsRunning || !Rows.Any(row => row.CanDiscard))"
                    @onclick="OnDiscardAll">Discard all drafts</button>
            <span class="tf-foot-end">
                <BlockableButton BlockedReason="@FileBlockedReason" OnClick="OnFile">
                    @("File " + TaxFilingDisplay.Returns(FileCount))
                </BlockableButton>
            </span>
        </div>
    }
</section>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public IReadOnlyCollection<FilingReturnResponse> Rows { get; set; } = [];
    [Parameter, EditorRequired] public bool CanAct { get; set; }
    [Parameter, EditorRequired] public bool IsRunning { get; set; }
    [Parameter, EditorRequired] public string? FileBlockedReason { get; set; }

    /// <summary>Drafts File would send; rows still being prepared are not counted.</summary>
    [Parameter, EditorRequired] public int FileCount { get; set; }

    [Parameter, EditorRequired] public EventCallback<FilingReturnResponse> OnDiscard { get; set; }
    [Parameter, EditorRequired] public EventCallback OnDiscardAll { get; set; }
    [Parameter, EditorRequired] public EventCallback OnFile { get; set; }
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FileConfirmModal.razor

```razor
@using System.Globalization
@using Neba.Website.Server.Management.TaxReporting.Earnings

<ConfirmActionModal IsOpen="@IsOpen" Title="@("File " + TaxFilingDisplay.Returns(Count) + " for " + TaxEarningsDisplay.YearText(Year) + "?")"
                    Message="This sends them to the IRS. Bowlers with an email get one; the rest are mailed a copy. It cannot be undone here."
                    ConfirmLabel="@("File " + TaxFilingDisplay.Returns(Count))" BusyLabel="Filing..."
                    ConfirmDisabled="@(!Matches)" OnConfirm="ConfirmAsync" OnCancel="OnCancel">
    <label class="file-count">
        Type @Count to confirm
        <input type="text" inputmode="numeric" autocomplete="off" class="neba-input"
               @bind:get="_typed" @bind:set="value => _typed = value" @bind:event="oninput" />
    </label>
</ConfirmActionModal>

@code {
    private string _typed = string.Empty;

    [Parameter, EditorRequired] public bool IsOpen { get; set; }
    [Parameter, EditorRequired] public int Count { get; set; }
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public EventCallback OnConfirm { get; set; }
    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }

    private bool Matches => Count > 0 && _typed.Trim() == Count.ToString(CultureInfo.InvariantCulture);

    protected override void OnParametersSet()
    {
        if (!IsOpen)
        {
            _typed = string.Empty;
        }
    }

    private Task ConfirmAsync() => Matches ? OnConfirm.InvokeAsync() : Task.CompletedTask;
}
```

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FileConfirmModal.razor.css

```css
.file-count { display: grid; gap: 0.25rem; margin-top: 0.75rem; font-size: 0.875rem; }
```

Implementation note: the label sits inside `NebaModal`, but this component's markup renders it, so it carries this scope.

##### src/Neba.Website.Server/Management/TaxReporting/Filing/FiledReturnsTable.razor

```razor
@using Neba.Api.Contracts.TaxReporting
@using Neba.Api.Contracts.TaxReporting.GetFilingReview
@using Neba.Website.Server.Management.TaxReporting.Earnings

<section class="mgmt-sheet" aria-labelledby="h-sent">
    <div class="tf-head">
        <h2 id="h-sent">Sent <span class="tf-count">@Rows.Count</span></h2>
        <p>Bowlers who have not consented to online delivery by January 25 are mailed a copy.</p>
        @if (CanAct && IsRunning)
        {
            <p>Wait for the current action to finish.</p>
        }
    </div>
    <div class="tf-scroll">
        <table class="neba-table neba-data-table tf-table">
            <thead>
                <tr>
                    <th scope="col">Bowler</th>
                    <th scope="col" class="tf-num">Total</th>
                    <th scope="col">Status</th>
                    @if (CanAct)
                    {
                        <th scope="col"><span class="sr-only">Actions</span></th>
                    }
                </tr>
            </thead>
            <tbody>
                @foreach (var row in Rows)
                {
                    <tr @key="row.ReturnId">
                        <td><a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">@row.BowlerName</a></td>
                        <td class="tf-num">@TaxEarningsDisplay.Money(row.TotalAmount)</td>
                        <td>
                            <span>
                                <span class="mgmt-pill @TaxFilingDisplay.StatusPillClass(row.Status)">@TaxFilingDisplay.StatusLabel(row.Status)</span>
                                <span class="@SubClass(row)">@TaxFilingDisplay.SentDetail(row)</span>
                                @if (CanAct && row.NeedsCorrection)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary"
                                            aria-label="@("Marked corrected: " + row.BowlerName)" @onclick="() => OnCorrected.InvokeAsync(row)">Marked corrected</button>
                                }
                            </span>
                        </td>
                        @if (CanAct)
                        {
                            <td class="tf-acts">
                                @if (row.CanOrderMail)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary"
                                            aria-label="@("Mail a copy to " + row.BowlerName)" @onclick="() => OnMail.InvokeAsync(row)">Mail a copy</button>
                                }
                                @if (TaxFilingDisplay.IsFailed(row.Status))
                                {
                                    <a class="neba-link" href="@TaxFilingModule.TaxRecordHref(row.BowlerId, Year)">Tax record</a>
                                }
                                @if (row.CanDiscard)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled="@IsRunning"
                                            aria-label="@("Discard the return for " + row.BowlerName)" @onclick="() => OnDiscard.InvokeAsync(row)">Discard</button>
                                }
                            </td>
                        }
                    </tr>
                }
            </tbody>
        </table>
    </div>
</section>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public IReadOnlyCollection<FilingReturnResponse> Rows { get; set; } = [];
    [Parameter, EditorRequired] public bool CanAct { get; set; }
    [Parameter, EditorRequired] public bool IsRunning { get; set; }
    [Parameter, EditorRequired] public EventCallback<FilingReturnResponse> OnMail { get; set; }
    [Parameter, EditorRequired] public EventCallback<FilingReturnResponse> OnCorrected { get; set; }
    [Parameter, EditorRequired] public EventCallback<FilingReturnResponse> OnDiscard { get; set; }

    private static string SubClass(FilingReturnResponse row)
    {
        if (TaxFilingDisplay.IsFailed(row.Status))
        {
            return "tf-sub tf-sub-bad";
        }

        return row.NeedsCorrection ? "tf-sub tf-sub-warn" : "tf-sub";
    }
}
```

#### Edits to existing files

##### src/Neba.Website.Server/Management/ManagementModuleCatalog.cs

Add `using Neba.Website.Server.Management.TaxReporting.Filing;` and:

```csharp
            BowlerAddressesModule.Module, MembershipModule.Module, BowlingCentersModule.Module, TaxEarningsModule.Module,
            TaxFilingModule.Module, UsersModule.Module
```

##### src/Neba.Website.Server/Management/ManagementPortalConfiguration.cs

Add the same `using` and, after the `TaxEarningsWaitingWork` line:

```csharp
            services.AddScoped<IWaitingWorkSource, TaxFilingWaitingWork>();
```

##### src/Neba.Website.Server/Management/TaxReporting/TinMatching/BowlerTaxRecord.razor

Add `@using Neba.Website.Server.Management.TaxReporting.Filing`. Replace the back link (this replaces the text the rename commit changes):

```razor
<p class="mgmt-small tax-back"><a class="neba-link" href="@BackHref">@BackText</a></p>
```

##### src/Neba.Website.Server/Management/TaxReporting/TinMatching/BowlerTaxRecord.razor.cs

Add `using Neba.Website.Server.Management.TaxReporting.Earnings;` and `...Filing;`, then:

```csharp
    /// <summary>"filing" when opened from 1099 Filing.</summary>
    [SupplyParameterFromQuery(Name = "from")]
    public string? From { get; set; }

    /// <summary>The year to go back to.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private bool IsFromFiling => From == TaxFilingModule.Origin;

    private string BackHref => IsFromFiling ? TaxFilingModule.Href(Year) : TaxEarningsModule.Route;

    private string BackText => IsFromFiling ? "Back to 1099 Filing" : "Back to Earnings";
```

##### docs/help/management-portal.md

Under **Tax Reporting**, after the Earnings bullet:

```markdown
- **1099 Filing**: [prepare, file and follow up 1099-MISC returns](1099-filing.md).
```

##### docs/help/1099-earnings.md

Under **Related**:

```markdown
- [File 1099 returns](1099-filing.md)
```

##### docs/policies/README.md

In the `Permission:Tax.ViewReadiness` row, after the rename, add to the last clause: "the **1099 Filing** page, the filing review, return counts and filing endpoints". The `Tax.File` row comes with Phase 1.

##### docs/architecture/management-portal.md

No change beyond the rename: Filing's count endpoint takes a year and form, and Home reads it for two years. Change the "One exception" line to:

```markdown
Exceptions: Earnings and 1099 Filing first list the tax years, because the API owns which year is current. Earnings then reads that year's counts; Filing reads the current and previous year's.
```

##### Existing test assertions the new module changes

- `tests/Neba.Website.Tests/Management/ManagementModuleCatalogTests.cs`: after the Earnings tuple add `("1099 Filing", "Tax Reporting", "/management/tax/filing", "send", Permissions.ViewTaxReadiness),`.
- `tests/Neba.Website.Tests/Management/ManagementPortalPolicyTests.cs`: add `typeof(Neba.Website.Server.Management.TaxReporting.Filing.TaxFilingWaitingWork),` after `TaxEarningsWaitingWork`.
- `tests/e2e/ManagementPortal.spec.ts`: the two `toHaveText` link lists gain `/1099 Filing/` after `/Earnings/`.
- `tests/e2e/mock-api/mock-api-server.ts` and new `mock-tax-filing.ts`: zero counts by default, or Home specs for `Tax.ViewReadiness` show "Could not check".
- `ManagementHome` bUnit tests that build the real catalog need the counts call set up on the strict `ITaxReportingApi` mock.

##### docs/help/1099-filing.md

Staff use this page once a year, so the help page assumes they remember nothing from last time. Keep that level of detail when the page changes. The four images come from the screenshot spec that follows.

```markdown
# 1099 Filing

1099 Filing sends each bowler's 1099-MISC for a tax year to the IRS through TaxBandits, gets a copy to the bowler, and shows what happened to each one. You do this once a year, in January, for the year just ended.

A **1099-MISC** is the tax form that reports prize money. **TaxBandits** is the service that sends the forms to the IRS. You work on this page; you do not need to type anything into TaxBandits.

## The short version

1. In December, make sure you can sign in and that names, SSNs and addresses are in order.
2. From January 1, **Prepare** the returns. Nothing is sent yet.
3. Check them, then **File** them. This cannot be undone.
4. Watch the results until every return says **Accepted** and every bowler has a copy.

Aim to file by **January 20**. That leaves time to fix a rejected return before the January 31 deadline.

## Deadlines

All dates are in the year after the tax year. For 2026 returns, they are in 2027.

| Date | What happens |
| --- | --- |
| January 1 | You can prepare returns. |
| January 25 | The website orders a mailed copy for each sent return whose bowler has not agreed to get it online. |
| January 31, 10:00 AM EST | Send to TaxBandits by this time, so copies can be mailed. |
| March 31 | IRS filing deadline. |

## Before January

Do these in December. Each one takes longer than you expect if it waits.

1. **Sign in.** Turn on [two-factor sign-in](two-factor-sign-in.md) and check that your codes work.
2. **Check your access.** Under **Management**, **Tax Reporting**, you should see **1099 Filing**.
3. **Check TaxBandits.** Sign in to TaxBandits and check there is enough credit for one return for each bowler, plus mailed copies.
4. **Verify names and SSNs.** Open [Earnings](1099-earnings.md), pick the year and [check the bowlers](tin-matching.md). Results can take hours, and an SSN gets only a few tries.
5. **Verify addresses.** [Verify bowler addresses](verify-bowler-address.md) for bowlers at or over the threshold.
6. **Look at 1099 Filing.** Before January the **Prepare** button is off, but the page already lists who cannot be prepared and why.

## Who can do what

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Tax.ViewReadiness` | Admin, Webmaster, Manager | See who needs a return, problems, deadlines and statuses. |
| `Tax.File` | Admin, Webmaster, Manager | Prepare, file, discard, mail a copy and mark a return corrected. |

Prepare, File, discard, **Mail a copy** and **Marked corrected** need a two-factor code from the last 15 minutes. The page asks for one only if your last code is older.

## Find your way around

Open **Management**, then **Tax Reporting**, then **1099 Filing**. From January to April the page opens on the year just ended. Use **Tax year** to pick another.

The top of the page shows the deadlines. Below them are three numbered stages, each with its counts:

1. **Prepare**: bowlers who still need a return.
2. **Check and file**: returns made but not sent.
3. **Follow up**: returns sent.

Click a stage to see it. With the keyboard, Tab to the stages and use the arrow keys. You can leave the page at any time; work already started carries on.

## Stage 1: Prepare

![The Prepare stage with bowlers ready to prepare](images/1099-filing/prepare.png)

Preparing makes a **draft** of each return in TaxBandits. Nothing goes to the IRS or to the bowler.

1. Look at **Cannot be prepared yet** and fix what you can (see the table below). **Tax record** and **Fix address** open in a new tab. Reload the page after a fix.
2. Some rows under **Ready to prepare** ask for a reason, because the address is not verified. Click **Verify it first?** to verify it, or type why the address is right. The reason is kept with the return.
3. Click **Prepare {n} returns**. Enter your two-factor code if asked.
4. Wait for the progress bar. If some bowlers have errors, they stay in Prepare, marked with what TaxBandits refused.

You do not have to fix every blocked bowler first. Prepare and file the others, then come back for the rest.

| What is wrong | How to fix it |
| --- | --- |
| No SSN on file | Get the SSN from the bowler. It is entered in the Software. |
| SSN is not verified | Open the tax record and [check it](tin-matching.md). |
| SSN is shared with another bowler | Two records hold the same SSN: often one person entered twice. Fix the wrong record. |
| No mailing address | Get the address from the bowler and add it. |
| The street or city is too long | Shorten it on the bowler's address, for example "Street" to "St". |
| A first or last name is over 20 characters | Email website@bowlneba.com. |
| The name has characters TaxBandits does not take | Correct the name on the tax record. |

**Left out** lists bowlers over the threshold who get no return from this page: those who have died or live outside the US. Ask the accountant what to do for them.

If the list of bowlers is missing someone you expected, check their total on [Earnings](1099-earnings.md).

## Stage 2: Check and file

![The Check and file stage with drafts](images/1099-filing/drafts.png)

1. Check each name and amount. The total here should match what you expect to report.
2. If a draft says **Out of date**, its earnings, name, email, address or SSN changed after you prepared it. Click **Discard** on that row, go to Prepare and prepare it again.
3. Click **File {n} returns**.
4. Type the number of returns, then confirm.

![The box that asks you to type the number of returns](images/1099-filing/confirm.png)

**Filing cannot be undone.** Every return in the list is sent. **File** stays off while any draft is out of date.

**Discard** removes a draft from TaxBandits. It has no effect on the bowler, who goes back to Prepare. **Discard all drafts** does the same for every draft.

## Stage 3: Follow up

![The Follow up stage with sent returns](images/1099-filing/follow-up.png)

The website asks TaxBandits for news and updates each row. Come back every day or two until the list is settled.

| Status | What it means | What to do |
| --- | --- | --- |
| Checking with TaxBandits | Sent, with no answer yet. | Wait. Do not send it again. |
| Filed | TaxBandits has it. The IRS has not answered. | Wait. |
| Accepted | The IRS accepted it. | Nothing. |
| Rejected | The IRS refused it. | Fix what the row names, then prepare and file it again. |
| Error | TaxBandits refused it. | Fix what the row names, then prepare and file it again. |

A rejected or errored bowler moves back to **Prepare**, marked, so you can do it again. If something else now blocks them, they stay under Follow up with a link to their tax record.

The Management home page shows how many returns need attention.

### How bowlers get their copy

- **A bowler with an email** gets an email asking them to agree to get the form online.
- **If they have not agreed by January 25**, the website orders a paper copy by mail. You do nothing.
- **A bowler with no email** gets a paper copy.
- **Returns sent on or after January 25** are mailed as well, as soon as TaxBandits allows.
- **Mail a copy** orders a paper copy early, for example when a bowler says the email never arrived. TaxBandits charges for it.

If an order says **Mail asked for; waiting for TaxBandits to confirm**, wait. If it cannot be confirmed within a day, the website sends an alert and the **Mail a copy** button returns.

### If something changes after filing

**Correct in TaxBandits** on a row means the bowler's earnings changed after the return was sent.

1. Check the change is right.
2. Make the correction in TaxBandits. This page does not send corrections.
3. Come back and click **Marked corrected**.

## Bowlers you file later

You can prepare and file in several rounds. A bowler fixed after the first round appears under Prepare; prepare and file them the same way. After January 25 their copy is mailed automatically.

## Do not do these in TaxBandits

- Do not create a return for a bowler by hand. The website may delete it, or it may file a second one.
- Do not send or delete the website's drafts there. Use this page.

Corrections are the one thing you do in TaxBandits.

## Troubleshooting

| What you see | What to do |
| --- | --- |
| "… is not ready" | Open the readiness button beside **Tax year** and fix what it names. See [Earnings](1099-earnings.md). |
| "Preparing opens January 1." | Wait until the tax year is over. |
| "TaxBandits could not be reached. Nothing was sent." | Try again in a few minutes. |
| "TaxBandits credit ran out." | Add credit in TaxBandits, then try again. When filing, some returns may already have been sent: file only the drafts that are left. |
| "TaxBandits did not answer." | Wait. The website checks what happened. Do not send again. |
| "A draft changed after you pressed File" | Discard that draft and prepare it again. |
| "The number of drafts has changed." | Someone else changed the list. Read it again, then file. |
| "Another filing action is in progress." | Wait, then try again. |
| "Too many tries." | Wait as long as the message says. |
| "The payer details are not configured." | Email website@bowlneba.com. |
| "It may or may not have gone through." | Read the list before you try again. |
| "The filing page did not load" | Click **Try again**. If it stays, email website@bowlneba.com. |

If the page cannot be made to work and a deadline is close, email website@bowlneba.com at once. The returns can still be filed outside the website, but check first what has already been sent, so no bowler gets two.

## Related

- [Earnings](1099-earnings.md)
- [Name and SSN checks](tin-matching.md)
- [Verify a bowler's address](verify-bowler-address.md)
- [Two-factor sign-in](two-factor-sign-in.md)
- [`docs/policies/README.md`](../policies/README.md)
```

##### tests/e2e/docs-screenshots/1099-filing.spec.ts

Run with `npm run docs:screenshots` and commit the four images.

```typescript
import path from 'node:path';
import { test, expect } from '@playwright/test';
import {
  MOCK_FILING_FOLLOW_UP_YEAR, MOCK_FILING_PROBLEM_YEAR, MOCK_FILING_YEAR,
} from '../mock-api/mock-tax-filing';
import { filingPage, panel, resetFiling, signInToFile, stage } from '../fixtures/tax-filing';

/** Generates the screenshots embedded in docs/help/1099-filing.md (ADR-0007). */

const outDir = path.join('docs', 'help', 'images', '1099-filing');
const shot = (name: string) => path.join(outDir, `${name}.png`);

test.describe('1099-filing help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('prepare', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_YEAR));
    await expect(panel(page).getByRole('button', { name: /^Prepare \d+ return/ })).toBeVisible();
    await page.screenshot({ path: shot('prepare') });
  });

  test('drafts and follow up', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_FOLLOW_UP_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_FOLLOW_UP_YEAR));
    await stage(page, 'Check and file').click();
    await expect(panel(page).getByRole('table')).toBeVisible();
    await page.screenshot({ path: shot('drafts') });
    await stage(page, 'Follow up').click();
    await expect(panel(page).getByRole('table')).toBeVisible();
    await page.screenshot({ path: shot('follow-up') });
  });

  test('file confirmation', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_PROBLEM_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_PROBLEM_YEAR));
    await stage(page, 'Check and file').click();
    await panel(page).getByRole('button', { name: 'File 2 returns' }).click();
    await expect(page.getByRole('dialog')).toBeVisible();
    await page.screenshot({ path: shot('confirm') });
  });
});
```


### Rename to Earnings

Its own commit, before the Filing page. Route, class names, file names and `HelpDocName="1099-earnings"` stay. Lower-case "1099 earnings" that names the data (XML summary on `Permissions.ViewTaxReadiness`, `permission-based-security.md`, `backend.md` lines 139, 162 and 262, root `README.md`, `BowlerContactExposureTests`) stays.

| File and line | From | To |
| --- | --- | --- |
| `src/.../TaxReporting/Earnings/YearlyEarnings.razor` 9 | `<PageTitle>1099 Earnings - BowlNEBA</PageTitle>` | `<PageTitle>Earnings - BowlNEBA</PageTitle>` |
| same, 11 | `Title="1099 Earnings"` | `Title="Earnings"` |
| `.../Earnings/YearlyEarnings.razor.cs` 26 | `Tax Reporting &gt; 1099 Earnings:` | `Tax Reporting &gt; Earnings:` |
| `.../Earnings/TaxEarningsModule.cs` 16 | `Name = "1099 Earnings",` | `Name = "Earnings",` |
| `.../Earnings/TaxEarningsDisplay.cs` 12 | `Text for the 1099 Earnings page.` | `Text for the Earnings page.` |
| `.../TinMatching/BowlerTaxRecord.razor` 12 | `Back to 1099 Earnings` | `Back to Earnings` |
| `docs/help/1099-earnings.md` 1 | `# 1099 Earnings` | `# Earnings` |
| same, 3 | `1099 Earnings lists what each bowler won` | `Earnings lists what each bowler won` |
| same, 11 | `then **1099 Earnings**.` | `then **Earnings**.` |
| `docs/help/tin-matching.md` 18, 45, 108 | `**1099 Earnings**` | `**Earnings**` |
| same, 130 | `[1099 Earnings](1099-earnings.md)` | `[Earnings](1099-earnings.md)` |
| `docs/help/management-portal.md` 45 | `- **1099 Earnings**:` | `- **Earnings**:` |
| `docs/policies/README.md` 43 | `**1099 Earnings** page` | `**Earnings** page` |
| `docs/architecture/management-portal.md` 34 | `One exception: 1099 Earnings first lists` | `One exception: Earnings first lists` |
| `docs/learnings/backend.md` 156 | `Tax record search on 1099 Earnings` | `Tax record search on Earnings` |
| `docs/ubiquitous-language.md` 2910 | `The 1099 earnings view for staff:` | `The Earnings view for staff:` |
| `tests/.../Earnings/YearlyEarningsTests.cs` 380 | `ShouldBe("1099 Earnings - BowlNEBA")` | `ShouldBe("Earnings - BowlNEBA")` |
| same, 381 | `ShouldBe("1099 Earnings")` | `ShouldBe("Earnings")` |
| `tests/.../Layout/ManagementSidebarTests.cs` 208 | `Tax Reporting with 1099 Earnings` | `Tax Reporting with Earnings` |
| same, 221 | `ShouldContain("1099 Earnings")` | `ShouldContain("Earnings")` |
| `tests/.../Management/ManagementModuleCatalogTests.cs` 136 | `("1099 Earnings", ...` | `("Earnings", ...` |
| `tests/.../Management/ManagementPortalPolicyTests.cs` 57 | `TestDisplayName = "1099 Earnings"` | `TestDisplayName = "Earnings"` |
| `tests/.../Earnings/TaxEarningsHost.cs` 34 | `the 1099 Earnings page` | `the Earnings page` |
| `tests/.../Earnings/TaxEarningsModuleTests.cs` 13 | `"1099 Earnings should be a registered module..."` | `"Earnings should be a registered module..."` |
| same, 24 | `ShouldBe("1099 Earnings")` | `ShouldBe("Earnings")` |
| `tests/e2e/TaxEarningsErrors.spec.ts` 19 | `'1099 Earnings failures'` | `'Earnings failures'` |
| `tests/e2e/TinMatchingRecord.spec.ts` 146 | `name: 'Back to 1099 Earnings'` | `name: 'Back to Earnings'` |
| `tests/e2e/TinMatching.spec.ts` 16, 70 | `'1099 Earnings: ...'` | `'Earnings: ...'` |
| `tests/e2e/TaxEarnings.spec.ts` 43, 189 | `'1099 Earnings'`, `'1099 Earnings on a phone'` | `'Earnings'`, `'Earnings on a phone'` |
| `tests/e2e/ManagementPortal.spec.ts` 148 | `someone with 1099 Earnings sees it` | `someone with Earnings sees it` |
| same, 153, 175 | `/1099 Earnings/` | `/Earnings/` |
| same, 155 | `{ name: '1099 Earnings' }` | `{ name: 'Earnings' }` |
| same, 158 | `{ name: '1099 Earnings', level: 1 }` | `{ name: 'Earnings', level: 1 }` |
| `tests/e2e/ManagementPortalHome.spec.ts` 86 | `'Management Portal home: 1099 earnings'` | `'Management Portal home: earnings'` |
| `tests/e2e/mock-api/mock-tax-reporting.ts` 4 | `// 1099 Earnings (#297).` | `// Earnings (#297).` |

The help screenshots in `docs/help/images/1099-earnings/`, `management-portal/` and `tin-matching/` show the old name; retake those that include the menu or heading.

### Test code

Nothing here has been compiled or run. Response factories are assumed to be `<ResponseType>Factory.Create()`; set any field a test asserts on. Not checked: whether `neba-data-table` attaches to a table shown after a stage switch (the phone spec depends on it), whether other specs count permissions or two-factor users in a way `Tax.File` or the new mock user would break, and screenshot specs for the help page.

Not compiled. Needs Phase 1's contracts, `Permissions.FileTaxReturns`, and these Phase 1 factories in `Neba.TestFactory.TaxReporting`, each with a `Create()` that takes no arguments: `FilingReviewResponseFactory`, `FilingCandidateResponseFactory`, `LeftOutBowlerResponseFactory`, `FilingReturnResponseFactory`, `LatestFilingResponseFactory`, `TaxReturnCountsResponseFactory`, `PrepareTaxReturnsResponseFactory`, `FileTaxReturnsResponseFactory`, `TaxFilingResponseFactory`, `TaxFilingResultResponseFactory`. The tests set every field they assert on with `with`, so they do not depend on the factories' defaults. No new factories here.

#### bUnit

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingHost.cs

```csharp
using System.Net;
using System.Text;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

/// <summary>
/// Renders the 1099 Filing page against a strict ITaxReportingApi. The clock is January 10, 2027, so the page's
/// default year is 2026. Years and readiness have defaults; each test sets up its review.
/// </summary>
internal sealed class TaxFilingHost : IDisposable
{
    public const int Year = 2026;
    public const string Pat = "01JSTX00000000000000000001";
    public const string Lee = "01JSTX00000000000000000002";
    public const string Sam = "01JSTX00000000000000000003";
    public const string FilingId = "01JSTF00000000000000000001";

    public TaxFilingHost(bool canFile = true, bool canViewAddresses = true)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var auth = Ctx.AddAuthorization();
        auth.SetAuthorized("staff");
        List<string> policies = [];
        if (canFile) { policies.Add(Permissions.FileTaxReturns.PolicyName); }
        if (canViewAddresses) { policies.Add(Permissions.ViewBowlerAddresses.PolicyName); }
        auth.SetPolicies([.. policies]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        CookieSync.Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Security.Object);
        Ctx.Services.AddSingleton(CookieSync.Object);
        Ctx.Services.AddSingleton(new SessionTokenCache());
        Ctx.Services.AddScoped<SessionReplacement>();
        Ctx.Services.AddSingleton<TimeProvider>(Time);
        Ctx.Services.AddSingleton<ToastService>();
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items =
                [
                    TaxYearResponseFactory.Create(year: Year, isCurrent: true),
                    TaxYearResponseFactory.Create(year: Year - 1, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
                ],
            }));
        Api.Setup(x => x.GetTaxYearReadinessAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, CancellationToken _) => Responses.Ok(TaxYearReadinessResponseFactory.Create(year: year)));
    }

    public BunitContext Ctx { get; } = new();
    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);
    public Mock<ISecurityApi> Security { get; } = new(MockBehavior.Strict);
    public Mock<ISessionCookieSync> CookieSync { get; } = new(MockBehavior.Strict);
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));
    public ApiResponses Responses { get; } = new();
    public List<int> ReviewYears { get; } = [];
    public int FilingCalls { get; private set; }
    public ToastService Toasts => Ctx.Services.GetRequiredService<ToastService>();
    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    /// <summary>The review loads return <paramref name="reviews"/> in order, then repeat the last.</summary>
    public void SetupReviews(params FilingReviewResponse[] reviews)
        => SetupReviewAnswers([.. reviews.Select(review => Responses.Ok(review))]);

    public void SetupReviewAnswers(params IApiResponse<FilingReviewResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<FilingReviewResponse>>(responses);
        Api.Setup(x => x.GetFilingReviewAsync(It.IsAny<int>(), TaxFormValues.Misc1099, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, string _, CancellationToken _) =>
            {
                ReviewYears.Add(year);
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }

    /// <summary>The polls return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupFilings(params IApiResponse<TaxFilingResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxFilingResponse>>(responses);
        Api.Setup(x => x.GetTaxFilingAsync(FilingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                FilingCalls++;
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }

    public void SetupCodePrompt()
    {
        Security.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(GetTwoFactorStatusResponseFactory.Create()));
        Security.Setup(x => x.VerifyTwoFactorCodeAsync(
                It.IsAny<Neba.Api.Contracts.Security.VerifyTwoFactorCode.VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(VerifyTwoFactorCodeResponseFactory.Create()));
    }

    public static async Task<IApiResponse<T>> RecentCodeRefusalAsync<T>()
        where T : class
    {
        const string body = "{\"status\":403,\"code\":\"Security.RecentTwoFactorCodeRequired\",\"detail\":\"This action needs a recent two-factor code.\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/test");
        using var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/problem+json"),
        };
        var error = await ApiException.Create(request, HttpMethod.Post, response, new RefitSettings());

        return new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.Forbidden, Error = error };
    }

    public IRenderedComponent<TaxFilingPage> Render(string query = "?year=2026")
    {
        Navigation.NavigateTo(TaxFilingModule.Route + query);
        return Ctx.Render<TaxFilingPage>();
    }

    public static FilingCandidateResponse Candidate(
        string bowlerId = Pat, string name = "Smith, Pat", bool needsReason = false, bool verifyFirst = false,
        string[]? blockReasons = null)
        => FilingCandidateResponseFactory.Create() with
        {
            BowlerId = bowlerId,
            BowlerName = name,
            TotalAmount = 2_500m,
            TinStatus = TinStatusValues.Verified,
            MailingCheck = needsReason ? MailingCheckValues.Unverified : MailingCheckValues.Verified,
            Delivery = DeliveryMethodValues.OnlineAccess,
            NeedsReason = needsReason,
            VerifyFirst = verifyFirst,
            BlockReasons = blockReasons ?? [],
        };

    public static LeftOutBowlerResponse LeftOut(string reason, string bowlerId = Sam, string name = "Stone, Sam")
        => LeftOutBowlerResponseFactory.Create() with
        {
            BowlerId = bowlerId,
            BowlerName = name,
            TotalAmount = 2_100m,
            LeftOutReasons = [reason],
        };

    public static FilingReturnResponse Return(
        string status, string bowlerId = Pat, string name = "Smith, Pat", string returnId = "01JSTR00000000000000000001")
        => FilingReturnResponseFactory.Create() with
        {
            ReturnId = returnId,
            BowlerId = bowlerId,
            BowlerName = name,
            Status = status,
            TotalAmount = 2_500m,
            Delivery = DeliveryMethodValues.OnlineAccess,
            OnlineAccessStatus = null,
            ConsentStatus = null,
            MailedCopyStatus = null,
            MailOrderedAtUtc = null,
            MailRequestedAtUtc = null,
            IsOutOfDate = false,
            OutOfDateReasons = [],
            CurrentTotalAmount = null,
            NeedsCorrection = false,
            CanDiscard = status == TaxReturnStatusValues.Prepared,
            CanOrderMail = false,
            ErrorCode = null,
            ErrorField = null,
        };

    public static FilingReviewResponse Review(
        FilingCandidateResponse[]? candidates = null,
        FilingCandidateResponse[]? blocked = null,
        LeftOutBowlerResponse[]? leftOut = null,
        FilingReturnResponse[]? returns = null,
        LatestFilingResponse? latest = null,
        bool isReady = true,
        bool isPrepareOpen = true)
        => FilingReviewResponseFactory.Create() with
        {
            TaxYear = Year,
            Form = TaxFormValues.Misc1099,
            SendBy = new DateOnly(2027, 1, 31),
            IrsDeadline = new DateOnly(2027, 3, 31),
            AutomaticMailOn = new DateOnly(2027, 1, 25),
            IsReady = isReady,
            IsPrepareOpen = isPrepareOpen,
            Candidates = candidates ?? [],
            Blocked = blocked ?? [],
            LeftOut = leftOut ?? [],
            Returns = returns ?? [],
            LatestFiling = latest,
        };

    public static LatestFilingResponse Latest(string kind, string state, string? failureCode = null)
        => LatestFilingResponseFactory.Create() with
        {
            FilingId = FilingId,
            Kind = kind,
            State = state,
            FailureCode = failureCode,
        };

    public static TaxFilingResponse Filing(string kind, string state, params string[] statuses)
        => TaxFilingResponseFactory.Create() with
        {
            FilingId = FilingId,
            Kind = kind,
            State = state,
            FailureCode = null,
            ReturnCount = statuses.Length,
            Returns = [.. statuses.Select(status => TaxFilingResultResponseFactory.Create() with { Status = status })],
        };

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingModuleTests.cs

```csharp
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Filing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingModuleTests
{
    [Fact(DisplayName = "1099 Filing should be a registered Tax Reporting module, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxFiling_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxFilingModule.Route);

        // Assert
        module.ShouldBe(TaxFilingModule.Module);
        module!.Name.ShouldBe("1099 Filing");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/filing");
        module.Icon.ShouldBe("send");
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
        TaxFilingModule.Policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
    }

    [Theory(DisplayName = "The page's address should carry the year only when given")]
    [InlineData(null, "/management/tax/filing", TestDisplayName = "No year")]
    [InlineData(2026, "/management/tax/filing?year=2026", TestDisplayName = "A year")]
    public void Href_ShouldBuildAddress(int? year, string expected)
    {
        // Arrange
        // Act
        var href = TaxFilingModule.Href(year);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "A tax record opened from Filing should carry the way back")]
    public void TaxRecordHref_ShouldCarryOriginAndYear()
    {
        // Arrange
        // Act
        var href = TaxFilingModule.TaxRecordHref(TaxFilingHost.Pat, 2026);

        // Assert
        href.ShouldBe("/management/tax/earnings/tax-record/" + TaxFilingHost.Pat + "?from=filing&year=2026");
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingDisplayTests.cs

```csharp
using System.Globalization;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Filing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingDisplayTests
{
    [Theory(DisplayName = "January to April Eastern should open the year just ended")]
    [InlineData("2027-01-01T04:59:00Z", 2026, TestDisplayName = "Still December Eastern")]
    [InlineData("2027-01-10T15:00:00Z", 2026, TestDisplayName = "January")]
    [InlineData("2027-05-01T03:59:00Z", 2026, TestDisplayName = "Still April Eastern")]
    [InlineData("2027-05-01T04:00:00Z", 2027, TestDisplayName = "May")]
    public void DefaultYear_ShouldFollowEasternMonth(string utc, int expected)
    {
        // Arrange
        var now = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);

        // Act
        var year = TaxFilingDisplay.DefaultYear(now);

        // Assert
        year.ShouldBe(expected);
    }

    [Theory(DisplayName = "Each filing failure should have its own wording")]
    [InlineData(TaxFilingFailureValues.NotSent, TaxFilingKindValues.File, "Nothing was sent. Try again.", TestDisplayName = "Not sent")]
    [InlineData(TaxFilingFailureValues.NoCredit, TaxFilingKindValues.File, "Some may already have been sent.", TestDisplayName = "No credit, File")]
    [InlineData(TaxFilingFailureValues.NoCredit, TaxFilingKindValues.Prepare, "credit ran out. Add credit in TaxBandits, then try again.", TestDisplayName = "No credit, Prepare")]
    [InlineData(TaxFilingFailureValues.RateLimited, TaxFilingKindValues.File, "limiting requests", TestDisplayName = "Rate limited")]
    [InlineData(TaxFilingFailureValues.Refused, TaxFilingKindValues.File, "website@bowlneba.com", TestDisplayName = "Refused")]
    [InlineData(TaxFilingFailureValues.ResultUnknown, TaxFilingKindValues.File, "checking what was sent. Do not send again", TestDisplayName = "Unknown, File")]
    [InlineData(TaxFilingFailureValues.ResultUnknown, TaxFilingKindValues.Prepare, "checking what was created.", TestDisplayName = "Unknown, Prepare")]
    [InlineData(TaxFilingFailureValues.TimedOut, TaxFilingKindValues.File, "did not finish in time", TestDisplayName = "Timed out")]
    [InlineData(TaxFilingFailureValues.NotAuthorized, TaxFilingKindValues.File, "no two-factor proof", TestDisplayName = "Not authorized")]
    [InlineData(TaxFilingFailureValues.OutOfDate, TaxFilingKindValues.File, "Discard it and prepare again.", TestDisplayName = "Out of date")]
    [InlineData("somethingNew", TaxFilingKindValues.File, "The action did not finish.", TestDisplayName = "Unknown code")]
    public void FailureText_ShouldExplainCode(string code, string kind, string expected)
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.FailureText(code, kind);

        // Assert
        text.ShouldContain(expected);
    }

    [Theory(DisplayName = "A rejected or errored return should name the field and code")]
    [InlineData(TaxReturnStatusValues.Rejected, "TIN", "Rejected: the IRS did not accept the SSN (F00-1). Fix it, then prepare again.", TestDisplayName = "Rejected SSN")]
    [InlineData(TaxReturnStatusValues.Error, "FirstNm", "Error: TaxBandits refused the first name (F00-1). Prepare again after fixing it.", TestDisplayName = "Error name")]
    [InlineData(TaxReturnStatusValues.Error, "Other", "Error: TaxBandits refused the return (F00-1). Prepare again after fixing it.", TestDisplayName = "Unknown field")]
    public void ProblemText_ShouldNameField(string status, string field, string expected)
    {
        // Arrange
        var row = TaxFilingHost.Return(status) with { ErrorCode = "F00-1", ErrorField = field };

        // Act
        var text = TaxFilingDisplay.ProblemText(row);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "A sent return should say where its copy stands")]
    [InlineData(TaxReturnStatusValues.Filing, DeliveryMethodValues.OnlineAccess, null, null, "Sent; no answer yet", TestDisplayName = "Filing")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.PostalOnly, null, null, "Goes by mail", TestDisplayName = "Mail only")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.PostalAndOnline, null, null, "Goes by email and mail", TestDisplayName = "Both")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.OnlineAccess, OnlineAccessStatusValues.EmailSent, null, "Email sent; waiting for consent", TestDisplayName = "Emailed")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.OnlineAccess, OnlineAccessStatusValues.Created, null, "Email not sent yet", TestDisplayName = "Not emailed")]
    [InlineData(TaxReturnStatusValues.Accepted, DeliveryMethodValues.OnlineAccess, null, ConsentStatusValues.Consented, "Consented online", TestDisplayName = "Consented")]
    public void SentDetail_ShouldDescribeDelivery(string status, string delivery, string? online, string? consent, string expected)
    {
        // Arrange
        var row = TaxFilingHost.Return(status) with { Delivery = delivery, OnlineAccessStatus = online, ConsentStatus = consent };

        // Act
        var text = TaxFilingDisplay.SentDetail(row);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "An ordered or requested mail copy, and a needed correction, should show first")]
    public void SentDetail_ShouldPreferCorrectionThenMail()
    {
        // Arrange
        var ordered = TaxFilingHost.Return(TaxReturnStatusValues.Filed) with
        {
            MailOrderedAtUtc = new DateTimeOffset(2027, 1, 25, 14, 0, 0, TimeSpan.Zero),
        };
        var requested = TaxFilingHost.Return(TaxReturnStatusValues.Filed) with { MailRequestedAtUtc = ordered.MailOrderedAtUtc };
        var changed = ordered with { NeedsCorrection = true, CurrentTotalAmount = 2_750m };

        // Act
        var texts = new[] { ordered, requested, changed }.Select(TaxFilingDisplay.SentDetail).ToList();

        // Assert
        texts.ShouldBe(
        [
            "Mail ordered Jan 25",
            "Mail asked for; waiting for TaxBandits to confirm",
            "Correct in TaxBandits: earnings changed to $2,750.00",
        ]);
    }

    [Theory(DisplayName = "An out-of-date draft should say what changed")]
    [InlineData(StaleDraftReasonValues.Amount, "Amount changed: now $2,750.00", TestDisplayName = "Amount")]
    [InlineData(StaleDraftReasonValues.Name, "Name changed", TestDisplayName = "Name")]
    [InlineData(StaleDraftReasonValues.Email, "Email changed", TestDisplayName = "Email")]
    [InlineData(StaleDraftReasonValues.Address, "Address changed", TestDisplayName = "Address")]
    [InlineData(StaleDraftReasonValues.Ssn, "SSN changed", TestDisplayName = "SSN")]
    [InlineData(StaleDraftReasonValues.NoLongerEligible, "Can no longer be filed", TestDisplayName = "Not eligible")]
    public void StaleReason_ShouldDescribeChange(string reason, string expected)
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.StaleReason(reason, 2_750m);

        // Assert
        text.ShouldBe(expected);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingWaitingWorkTests.cs

```csharp
using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingWaitingWorkTests : IDisposable
{
    private readonly Mock<ITaxReportingApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly TaxFilingWaitingWork _source;

    public TaxFilingWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _source = new TaxFilingWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    private void SetupYears(bool anyCurrent = true)
        => _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items =
                [
                    TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
                    TaxYearResponseFactory.Create(year: 2026, isCurrent: anyCurrent),
                ],
            }));

    private void SetupCounts(int year, int rejected = 0, int errors = 0, int changed = 0)
        => _api.Setup(x => x.GetTaxReturnCountsAsync(year, TaxFormValues.Misc1099, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(TaxReturnCountsResponseFactory.Create() with
            {
                RejectedCount = rejected,
                ErrorCount = errors,
                ChangedCount = changed,
            }));

    [Fact(DisplayName = "Home should count the previous and current year's returns that need attention")]
    public async Task GetAsync_ShouldReturnALinePerYear()
    {
        // Arrange
        SetupYears();
        SetupCounts(2025, rejected: 1);
        SetupCounts(2026, rejected: 1, errors: 2, changed: 3);

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(TaxFilingModule.Module);
        result.Value.Select(line => (line.Count, line.Href)).ShouldBe(
        [
            (1, "/management/tax/filing?year=2025"),
            (6, "/management/tax/filing?year=2026"),
        ]);
        result.Value.First().Text.ShouldBe("1099 return for 2025 needs attention");
        result.Value.Last().Text.ShouldBe("1099 returns for 2026 need attention");
    }

    [Fact(DisplayName = "A failed count should be an error, not zero lines")]
    public async Task GetAsync_ShouldReturnError_WhenACountFails()
    {
        // Arrange
        SetupYears();
        SetupCounts(2025);
        _api.Setup(x => x.GetTaxReturnCountsAsync(2026, TaxFormValues.Misc1099, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<TaxReturnCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "With no current year Home should get an error and ask for no counts")]
    public async Task GetAsync_ShouldReturnError_WhenNoYearIsCurrent()
    {
        // Arrange
        SetupYears(anyCurrent: false);

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetTaxReturnCountsAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A failed year list should be an error")]
    public async Task GetAsync_ShouldReturnError_WhenYearsFail()
    {
        // Arrange
        _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingPageTests.cs

```csharp
using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.TaxReporting.Filing;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPageTests : IDisposable
{
    private readonly List<TaxFilingHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxFilingHost Host(bool canFile = true, bool canViewAddresses = true)
    {
        var host = new TaxFilingHost(canFile, canViewAddresses);
        _hosts.Add(host);
        return host;
    }

    private static string Body(IRenderedComponent<TaxFilingPage> cut) => cut.Find(".tf").TextContent;

    private static string SelectedStage(IRenderedComponent<TaxFilingPage> cut)
        => cut.Find("[role=tab][aria-selected=true] b").TextContent;

    private static Task OpenStageAsync(IRenderedComponent<TaxFilingPage> cut, int stage)
        => cut.Find("#filing-tab-" + stage).ClickAsync(new());

    [Fact(DisplayName = "With no year in the address the page should open the default year")]
    public void Render_ShouldLoadDefaultYear_WhenNoYearGiven()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        host.Render(query: "");

        // Assert
        host.ReviewYears.ShouldBe([2026]);
    }

    [Fact(DisplayName = "A year outside the tax years should say so and ask the API nothing about it")]
    public void Render_ShouldRefuseYear_WhenOutOfRange()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render("?year=1999");

        // Assert
        Body(cut).ShouldContain("There is no tax year 1999.");
        cut.Find(".tf a").GetAttribute("href").ShouldBe("/management/tax/filing");
        host.ReviewYears.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed load should offer to try again")]
    public async Task Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        var host = Host();
        host.SetupReviewAnswers(
            host.Responses.Failed<FilingReviewResponse>(HttpStatusCode.InternalServerError),
            host.Responses.Ok(Review(candidates: [Candidate()])));
        var cut = host.Render();
        Body(cut).ShouldContain("The filing page did not load");

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        Body(cut).ShouldContain("Smith, Pat");
        Body(cut).ShouldNotContain("The filing page did not load");
    }

    [Fact(DisplayName = "A year with nobody to file should say so")]
    public void Render_ShouldSayNobody_WhenReviewIsEmpty()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review());

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain("Nobody needs a 1099 for 2026");
        cut.FindAll("[role=tab]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The deadlines should show mail, send and IRS dates")]
    public void Render_ShouldShowDeadlines()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("ol.dates b").Select(date => date.TextContent)
            .ShouldBe(["Jan 25, 2027", "Jan 31, 2027, 10:00 AM EST", "Mar 31, 2027"]);
    }

    [Theory(DisplayName = "The page should open on the stage that has work")]
    [InlineData("candidates", "Prepare", TestDisplayName = "Candidates")]
    [InlineData("drafts", "Check and file", TestDisplayName = "Drafts")]
    [InlineData("sent", "Follow up", TestDisplayName = "Sent, nothing ready")]
    [InlineData("sentAndCandidates", "Prepare", TestDisplayName = "Sent and candidates")]
    public void Render_ShouldOpenStageWithWork(string data, string expected)
    {
        // Arrange
        var host = Host();
        var filed = Return(TaxReturnStatusValues.Filed, Lee, "Lane, Lee");
        host.SetupReviews(data switch
        {
            "candidates" => Review(candidates: [Candidate()]),
            "drafts" => Review(candidates: [Candidate()], returns: [Return(TaxReturnStatusValues.Prepared, Lee, "Lane, Lee")]),
            "sent" => Review(returns: [filed]),
            _ => Review(candidates: [Candidate()], returns: [filed]),
        });

        // Act
        var cut = host.Render();

        // Assert
        SelectedStage(cut).ShouldBe(expected);
    }

    [Fact(DisplayName = "Each stage card should show its counts")]
    public void Render_ShouldShowStageCounts()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            candidates: [Candidate()],
            blocked: [Candidate(Lee, "Lane, Lee", blockReasons: [FilingBlockReasonValues.NoSsn])],
            leftOut: [LeftOut(LeftOutReasonValues.Deceased)],
            returns: [Return(TaxReturnStatusValues.Rejected)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("[role=tab] .summary").Select(summary => summary.TextContent)
            .ShouldBe(["1 ready (1 failed), 1 blocked, 1 left out", "No drafts", "Nothing sent"]);
    }

    [Theory(DisplayName = "A blocked bowler should show why and link to where it is fixed, in a new tab")]
    [InlineData(FilingBlockReasonValues.NoSsn, "No SSN on file", false, TestDisplayName = "No SSN")]
    [InlineData(FilingBlockReasonValues.TinNotVerified, "SSN is not verified", false, TestDisplayName = "Unverified SSN")]
    [InlineData(FilingBlockReasonValues.NoAddress, "No mailing address", true, TestDisplayName = "No address")]
    [InlineData(FilingBlockReasonValues.NameTooLong, "A first or last name is over 20 characters", false, TestDisplayName = "Long name")]
    [InlineData(FilingBlockReasonValues.NameNotSendable, "The name has characters TaxBandits does not take", false, TestDisplayName = "Characters")]
    [InlineData(FilingBlockReasonValues.AddressTooLong, "The street or city is too long", true, TestDisplayName = "Long address")]
    [InlineData(FilingBlockReasonValues.SharedSsn, "SSN is shared with another bowler", false, TestDisplayName = "Shared SSN")]
    public void Blocked_ShouldShowReasonAndFixLink(string reason, string text, bool isAddress)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(blocked: [Candidate(blockReasons: [reason])]));

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain(text + ".");
        var link = cut.Find("tbody a[target=_blank]");
        link.TextContent.ShouldStartWith(isAddress ? "Fix address" : "Tax record");
        link.GetAttribute("href").ShouldBe(isAddress
            ? BowlerAddressesModule.Href(bowlerId: Pat)
            : TaxFilingModule.TaxRecordHref(Pat, Year));
    }

    [Fact(DisplayName = "Without the address permission an address problem should have no fix link")]
    public void Blocked_ShouldHideAddressLink_WithoutPermission()
    {
        // Arrange
        var host = Host(canViewAddresses: false);
        host.SetupReviews(Review(blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoAddress])]));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("tbody a[target=_blank]").ShouldBeEmpty();
    }

    [Theory(DisplayName = "A left-out bowler should be listed with the reason")]
    [InlineData(LeftOutReasonValues.Deceased, "Deceased", TestDisplayName = "Deceased")]
    [InlineData(LeftOutReasonValues.OutsideUnitedStates, "Address outside the US", TestDisplayName = "Outside the US")]
    public void LeftOut_ShouldShowReason(string reason, string text)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(leftOut: [LeftOut(reason)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find("details summary").TextContent.ShouldBe("1 bowler is left out");
        cut.Find("details li").TextContent.ShouldContain("$2,100.00: " + text);
    }

    [Fact(DisplayName = "A rejected bowler should appear once, in Prepare, and an errored one not ready again in Follow up")]
    public async Task Rejected_ShouldAppearOnce()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            candidates: [Candidate()],
            returns:
            [
                Return(TaxReturnStatusValues.Rejected) with { ErrorCode = "F00-1", ErrorField = "TIN" },
                Return(TaxReturnStatusValues.Error, Lee, "Lane, Lee", "01JSTR00000000000000000002"),
            ]));
        var cut = host.Render();
        var prepare = cut.Find("[role=tabpanel]").TextContent;
        var recordLink = cut.FindAll("tbody a[target=_blank]").Single().GetAttribute("href");

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        prepare.ShouldContain("Rejected: the IRS did not accept the SSN (F00-1).");
        recordLink.ShouldBe(TaxFilingModule.TaxRecordHref(Pat, Year));
        var sent = cut.Find("[role=tabpanel] tbody").TextContent;
        sent.ShouldContain("Lane, Lee");
        sent.ShouldNotContain("Smith, Pat");
    }

    [Fact(DisplayName = "A viewer should see the data and no actions")]
    public async Task ViewOnly_ShouldShowNoActions()
    {
        // Arrange
        var host = Host(canFile: false);
        host.SetupReviews(Review(
            candidates: [Candidate(needsReason: true, verifyFirst: true)],
            blocked: [Candidate(Lee, "Lane, Lee", blockReasons: [FilingBlockReasonValues.NoSsn])],
            returns:
            [
                Return(TaxReturnStatusValues.Prepared, Sam, "Stone, Sam"),
                Return(TaxReturnStatusValues.Filed, "01JSTX00000000000000000004", "Fay, Finn", "01JSTR00000000000000000002")
                    with { CanOrderMail = true, NeedsCorrection = true },
            ]));
        var cut = host.Render();
        List<string> buttons = [];
        var inputs = 0;

        // Act
        foreach (var stage in new[] { 1, 2, 3 })
        {
            await OpenStageAsync(cut, stage);
            buttons.AddRange(cut.FindAll("[role=tabpanel] button").Select(button => button.TextContent.Trim()));
            inputs += cut.FindAll("[role=tabpanel] input").Count;
        }

        // Assert
        buttons.ShouldBeEmpty();
        inputs.ShouldBe(0);
        cut.Find("[role=tabpanel]").TextContent.ShouldContain("Fay, Finn");
    }

    [Fact(DisplayName = "A viewer should not be told a needed reason is not needed")]
    public async Task ViewOnly_ShouldSayReasonIsNeeded()
    {
        // Arrange
        var host = Host(canFile: false);
        host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 1);

        // Assert
        cut.Find("[role=tabpanel] .reason-cell:not(th)").TextContent.Trim().ShouldBe("Needed to prepare");
    }

    [Fact(DisplayName = "A failed bowler who is now blocked should still count as failed")]
    public void PrepareCard_ShouldCountFailed_WhenBlocked()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoSsn])],
            returns: [Return(TaxReturnStatusValues.Rejected)]));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find("#filing-tab-1").TextContent.ShouldContain("1 failed");
    }

    [Fact(DisplayName = "Sent should say why Discard is off while a filing runs")]
    public async Task Sent_ShouldSayWhy_WhenRunning()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(
            returns: [Return(TaxReturnStatusValues.Error)],
            latest: LatestFilingResponseFactory.Create() with { State = TaxFilingStateValues.Running }));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        cut.Find("[role=tabpanel]").TextContent.ShouldContain("Wait for the current action to finish.");
    }

    [Fact(DisplayName = "Only the chosen stage should be in the tab order")]
    public async Task Stages_ShouldKeepOneTabStop()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));
        var cut = host.Render();

        // Act
        await OpenStageAsync(cut, 3);

        // Assert
        cut.FindAll("[role=tab]").Select(tab => tab.GetAttribute("tabindex")).ShouldBe(["-1", "-1", "0"]);
    }

    [Theory(DisplayName = "Prepare should say why it is off and send nothing")]
    [InlineData("notReady", "2026 is not ready to file.", TestDisplayName = "Not ready")]
    [InlineData("beforeJanuary", "Preparing opens January 1.", TestDisplayName = "Before January")]
    [InlineData("running", "Wait for the current action to finish.", TestDisplayName = "Running")]
    [InlineData("nobody", "There is no one to prepare.", TestDisplayName = "Nothing to prepare")]
    public async Task Prepare_ShouldBeBlocked_WithReason(string state, string reason)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(state switch
        {
            "notReady" => Review(candidates: [Candidate()], isReady: false),
            "beforeJanuary" => Review(candidates: [Candidate()], isPrepareOpen: false),
            "running" => Review(
                candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            _ => Review(blocked: [Candidate(blockReasons: [FilingBlockReasonValues.NoSsn])]),
        });
        var cut = host.Render();
        var button = cut.Find(".blockable button");

        // Act
        await button.ClickAsync(new());

        // Assert
        cut.Find(".blockable-reason").TextContent.ShouldBe(reason);
        cut.Find(".blockable button").GetAttribute("aria-disabled").ShouldBe("true");
        host.Api.Verify(
            x => x.PrepareTaxReturnsAsync(
                It.IsAny<int>(), It.IsAny<string>(),
                It.IsAny<Neba.Api.Contracts.TaxReporting.PrepareTaxReturns.PrepareTaxReturnsRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "A not-ready year should count the failing checks")]
    public void Prepare_ShouldCountFailingChecks_WhenNotReady()
    {
        // Arrange
        var host = Host();
        host.Api.Setup(x => x.GetTaxYearReadinessAsync(Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(host.Responses.Ok(TaxYearReadinessResponseFactory.Create(
                year: Year,
                checks: [ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished)])));
        host.SetupReviews(Review(candidates: [Candidate()], isReady: false));

        // Act
        var cut = host.Render();

        // Assert
        cut.Find(".blockable-reason").TextContent.ShouldBe("2026 is not ready: 1 check fails.");
    }

    [Fact(DisplayName = "An out-of-date draft should turn File off and say what changed")]
    public void File_ShouldBeBlocked_WhenADraftIsOutOfDate()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Prepared) with
            {
                IsOutOfDate = true,
                OutOfDateReasons = [StaleDraftReasonValues.Amount],
                CurrentTotalAmount = 2_750m,
            },
        ]));

        // Act
        var cut = host.Render();

        // Assert
        Body(cut).ShouldContain("Amount changed: now $2,750.00");
        cut.Find(".blockable-reason").TextContent.ShouldBe("1 draft is out of date. Discard it and prepare again.");
    }

    [Fact(DisplayName = "Each sent status should offer only its own actions")]
    public void Sent_ShouldOfferActionsByRow()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Filed) with { CanOrderMail = true },
            Return(TaxReturnStatusValues.Accepted, Lee, "Lane, Lee", "01JSTR00000000000000000002") with { NeedsCorrection = true },
            Return(TaxReturnStatusValues.Filing, Sam, "Stone, Sam", "01JSTR00000000000000000003"),
            Return(TaxReturnStatusValues.Error, "01JSTX00000000000000000004", "Fay, Finn", "01JSTR00000000000000000004")
                with { CanDiscard = true },
        ]));

        // Act
        var cut = host.Render();

        // Assert
        var rows = cut.FindAll("[role=tabpanel] tbody tr").Select(row => string.Join(
            ",", row.QuerySelectorAll("button, td.tf-acts a").Select(action => action.TextContent.Trim())));
        rows.ShouldBe(["Mail a copy", "Marked corrected", "", "Tax record,Discard"]);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingPageActionTests.cs

```csharp
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Components;
using Neba.Website.Server.Management.TaxReporting.Filing;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPageActionTests : IDisposable
{
    private const string DraftId = "01JSTR00000000000000000001";
    private const string FiledId = "01JSTR00000000000000000002";
    private const string AcceptedId = "01JSTR00000000000000000003";

    private readonly TaxFilingHost _host = new();
    private readonly List<object?> _sent = [];

    public void Dispose() => _host.Dispose();

    // Something for all six actions.
    private static FilingReviewResponse Everything()
        => Review(
            candidates: [Candidate()],
            returns:
            [
                Return(TaxReturnStatusValues.Prepared, Lee, "Drew, Dana", DraftId),
                Return(TaxReturnStatusValues.Filed, Sam, "Fay, Finn", FiledId) with { CanOrderMail = true },
                Return(TaxReturnStatusValues.Accepted, "01JSTX00000000000000000004", "Gale, Gus", AcceptedId)
                    with { NeedsCorrection = true },
            ]);

    private async Task<IApiResponse<T>> AnswerAsync<T>(HttpStatusCode status, T ok)
        where T : class
        => status switch
        {
            HttpStatusCode.OK => _host.Responses.Ok(ok),
            HttpStatusCode.Forbidden => await RecentCodeRefusalAsync<T>(),
            _ => await _host.Responses.ProblemAsync<T>(status, "The number of drafts has changed."),
        };

    private async Task<IApiResponse> AnswerAsync(HttpStatusCode status)
        => status switch
        {
            HttpStatusCode.OK => _host.Responses.Accepted(),
            HttpStatusCode.Forbidden => await RecentCodeRefusalAsync<object>(),
            _ => await _host.Responses.ProblemWriteAsync(status, "The number of drafts has changed."),
        };

    // Each call takes the next status, then repeats the last, and records what was sent.
    private void SetupAction(string action, params HttpStatusCode[] statuses)
    {
        var queue = new Queue<HttpStatusCode>(statuses);
        HttpStatusCode Next(object? sent)
        {
            _sent.Add(sent);
            return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
        }

        var api = _host.Api;
        switch (action)
        {
            case "prepare":
                api.Setup(x => x.PrepareTaxReturnsAsync(Year, TaxFormValues.Misc1099, It.IsAny<PrepareTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
                    .Returns((int _, string _, PrepareTaxReturnsRequest request, CancellationToken _) => AnswerAsync(
                        Next(request),
                        PrepareTaxReturnsResponseFactory.Create() with { FilingId = FilingId, ReturnCount = 1 }));
                break;
            case "file":
                api.Setup(x => x.FileTaxReturnsAsync(Year, TaxFormValues.Misc1099, It.IsAny<FileTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
                    .Returns((int _, string _, FileTaxReturnsRequest request, CancellationToken _) => AnswerAsync(
                        Next(request), FileTaxReturnsResponseFactory.Create() with { FilingId = FilingId }));
                break;
            case "discard":
                api.Setup(x => x.DiscardTaxReturnAsync(DraftId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(id)));
                break;
            case "discardAll":
                api.Setup(x => x.DiscardTaxReturnDraftsAsync(Year, TaxFormValues.Misc1099, It.IsAny<CancellationToken>()))
                    .Returns((int _, string _, CancellationToken _) => AnswerAsync(Next("all")));
                break;
            case "mail":
                api.Setup(x => x.OrderMailedCopyAsync(FiledId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(id)));
                break;
            default:
                api.Setup(x => x.MarkTaxReturnCorrectedAsync(AcceptedId, It.IsAny<CancellationToken>()))
                    .Returns((string id, CancellationToken _) => AnswerAsync(Next(id)));
                break;
        }
    }

    private static Task ConfirmAsync(IRenderedComponent<TaxFilingPage> cut)
        => cut.Find("button.confirm-action-modal-confirm").ClickAsync(new());

    private static Task ClickLabelAsync(IRenderedComponent<TaxFilingPage> cut, string label)
        => cut.Find($"button[aria-label='{label}']").ClickAsync(new());

    private static Task TypeCountAsync(IRenderedComponent<TaxFilingPage> cut, string text)
        => cut.Find(".file-count input").InputAsync(new ChangeEventArgs { Value = text });

    // Returns the click that sends, not awaited, so a code prompt can be answered while it waits.
    private static async Task<Task> StartAsync(IRenderedComponent<TaxFilingPage> cut, string action)
    {
        await cut.Find("#filing-tab-" + action switch { "prepare" => 1, "mail" or "correct" => 3, _ => 2 })
            .ClickAsync(new());

        switch (action)
        {
            case "prepare":
                return ClickAsync(cut, "Prepare 1 return");
            case "file":
                await ClickAsync(cut, "File 1 return");
                await TypeCountAsync(cut, "1");
                break;
            case "discard":
                await ClickLabelAsync(cut, "Discard the draft for Drew, Dana");
                break;
            case "discardAll":
                await ClickAsync(cut, "Discard all drafts");
                break;
            case "mail":
                await ClickLabelAsync(cut, "Mail a copy to Fay, Finn");
                break;
            default:
                await ClickLabelAsync(cut, "Marked corrected: Gale, Gus");
                break;
        }

        return ConfirmAsync(cut);
    }

    private static Task ReasonAsync(IRenderedComponent<TaxFilingPage> cut, string name, string text)
        => cut.Find($"table input[aria-label='Reason for filing {name} without a verified address']")
            .InputAsync(new ChangeEventArgs { Value = text });

    private static bool IsDirty(IRenderedComponent<TaxFilingPage> cut)
        => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    [Theory(DisplayName = "A refusal for an old code should ask for one, then run the same action again")]
    [InlineData("prepare", TestDisplayName = "Prepare")]
    [InlineData("file", TestDisplayName = "File")]
    [InlineData("discard", TestDisplayName = "Discard one")]
    [InlineData("discardAll", TestDisplayName = "Discard all")]
    [InlineData("mail", TestDisplayName = "Mail a copy")]
    [InlineData("correct", TestDisplayName = "Mark corrected")]
    public async Task Action_ShouldRunAgain_WhenCodeIsAccepted(string action)
    {
        // Arrange
        _host.SetupReviews(Everything());
        _host.SetupCodePrompt();
        SetupAction(action, HttpStatusCode.Forbidden, HttpStatusCode.OK);
        var cut = _host.Render();

        // Act
        var sending = await StartAsync(cut, action);
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.Find("#two-factor-code").InputAsync(new() { Value = "123456" });
        await gate.Find("form").SubmitAsync();
        await sending;

        // Assert
        _sent.Count.ShouldBe(2);
        _sent[1].ShouldBeSameAs(_sent[0]);
        _host.ReviewYears.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Closing the code prompt should change nothing and keep typed reasons")]
    public async Task Prepare_ShouldKeepReasons_WhenPromptIsClosed()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        _host.SetupCodePrompt();
        SetupAction("prepare", HttpStatusCode.Forbidden);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", "Confirmed by phone.");

        // Act
        var sending = ClickAsync(cut, "Prepare 1 return");
        var gate = cut.FindComponent<RecentCodeGate>();
        await gate.WaitForAssertionAsync(() => gate.Find("#two-factor-code"));
        await gate.FindAll("button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync(new());
        await sending;

        // Assert
        _sent.Count.ShouldBe(1);
        _host.ReviewYears.Count.ShouldBe(1);
        IsDirty(cut).ShouldBeTrue();
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("recent two-factor code");
    }

    [Fact(DisplayName = "Prepare should send a trimmed reason for each candidate that needs one, and no other")]
    public async Task Prepare_ShouldSendOnlyRequiredReasons()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true), Candidate(Lee, "Lane, Lee")]));
        SetupAction("prepare", HttpStatusCode.OK);
        var cut = _host.Render();
        var cleanBefore = IsDirty(cut);
        await ReasonAsync(cut, "Smith, Pat", "  Confirmed by phone.  ");
        var dirtyAfterTyping = IsDirty(cut);

        // Act
        await ClickAsync(cut, "Prepare 2 returns");

        // Assert
        var request = _sent.ShouldHaveSingleItem().ShouldBeOfType<PrepareTaxReturnsRequest>();
        request.Year.ShouldBe(Year);
        request.Form.ShouldBe(TaxFormValues.Misc1099);
        var reason = request.Preparation.OverrideReasons.ShouldHaveSingleItem();
        reason.BowlerId.ShouldBe(Pat);
        reason.Reason.ShouldBe("Confirmed by phone.");
        cleanBefore.ShouldBeFalse();
        dirtyAfterTyping.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Theory(DisplayName = "A missing reason should send nothing and say so")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces")]
    public async Task Prepare_ShouldSendNothing_WhenReasonIsMissing(string typed)
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        SetupAction("prepare", HttpStatusCode.OK);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", typed);

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        _sent.ShouldBeEmpty();
        cut.Find("table .reason-cell [role=alert]").TextContent.ShouldBe("Enter a reason.");
    }

    [Theory(DisplayName = "A 409 or 422 should show the API's words, reload and keep typed reasons")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task Prepare_ShouldKeepReasonsAndReload_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        SetupAction("prepare", status);
        var cut = _host.Render();
        await ReasonAsync(cut, "Smith, Pat", "Confirmed by phone.");

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("The number of drafts has changed.");
        cut.Find("table input.reason").GetAttribute("value").ShouldBe("Confirmed by phone.");
        _host.ReviewYears.Count.ShouldBe(2);
    }

    [Theory(DisplayName = "Another refusal should say whether it may have gone through")]
    [InlineData(HttpStatusCode.NotFound, "That return is no longer there.", TestDisplayName = "Not found")]
    [InlineData(HttpStatusCode.InternalServerError, "It may or may not have gone through.", TestDisplayName = "Server error")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many tries.", TestDisplayName = "Rate limited")]
    public async Task Discard_ShouldExplainFailure(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction("discard", status);
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, "discard");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain(expected);
        _host.ReviewYears.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A permission refusal should say so and not reload")]
    public async Task Discard_ShouldSayNoPermission_WhenRefused()
    {
        // Arrange
        _host.SetupReviews(Everything());
        _host.Api.Setup(x => x.DiscardTaxReturnAsync(DraftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.FailedWrite(HttpStatusCode.Forbidden));
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, "discard");

        // Assert
        cut.Find(".tf [role=alert]").TextContent.ShouldContain("You do not have permission to do this.");
        _host.ReviewYears.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A done action should toast what happened")]
    [InlineData("discard", "The draft was discarded.", TestDisplayName = "Discard one")]
    [InlineData("discardAll", "The drafts were discarded.", TestDisplayName = "Discard all")]
    [InlineData("mail", "A mailed copy is ordered.", TestDisplayName = "Mail")]
    [InlineData("correct", "Marked as corrected.", TestDisplayName = "Corrected")]
    public async Task Action_ShouldToast_WhenDone(string action, string message)
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction(action, HttpStatusCode.OK);
        var cut = _host.Render();

        // Act
        await await StartAsync(cut, action);

        // Assert
        _host.Toasts.Current.ShouldNotBeNull().Message.ShouldBe(message);
    }

    [Theory(DisplayName = "An action behind a confirmation should send nothing when cancelled")]
    [InlineData("discard", TestDisplayName = "Discard one")]
    [InlineData("mail", TestDisplayName = "Mail a copy")]
    public async Task Confirmation_ShouldSendNothing_WhenCancelled(string action)
    {
        // Arrange
        _host.SetupReviews(Everything());
        var cut = _host.Render();
        await cut.Find("#filing-tab-" + (action == "mail" ? 3 : 2)).ClickAsync(new());
        await ClickLabelAsync(cut, action == "mail" ? "Mail a copy to Fay, Finn" : "Discard the draft for Drew, Dana");

        // Act
        await cut.Find("button.confirm-action-modal-cancel").ClickAsync(new());

        // Assert
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _host.ReviewYears.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "File should stay off until the typed number is the draft count")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData("1", false, TestDisplayName = "Too few")]
    [InlineData("3", false, TestDisplayName = "Too many")]
    [InlineData("two", false, TestDisplayName = "Words")]
    [InlineData(" 2 ", true, TestDisplayName = "Right, with spaces")]
    public async Task File_ShouldNeedTheCount(string typed, bool enabled)
    {
        // Arrange
        _host.SetupReviews(Review(returns:
        [
            Return(TaxReturnStatusValues.Prepared),
            Return(TaxReturnStatusValues.Prepared, Lee, "Lane, Lee", FiledId),
        ]));
        var cut = _host.Render();
        await ClickAsync(cut, "File 2 returns");

        // Act
        await TypeCountAsync(cut, typed);

        // Assert
        cut.Find("button.confirm-action-modal-confirm").HasAttribute("disabled").ShouldBe(!enabled);
    }

    [Fact(DisplayName = "File should send the typed count, and reopening should start empty")]
    public async Task File_ShouldSendExpectedCount()
    {
        // Arrange
        _host.SetupReviews(Everything());
        SetupAction("file", HttpStatusCode.OK);
        var cut = _host.Render();
        await ClickAsync(cut, "File 1 return");
        await TypeCountAsync(cut, "1");
        await cut.Find("button.confirm-action-modal-cancel").ClickAsync(new());
        await ClickAsync(cut, "File 1 return");
        var reopened = cut.Find(".file-count input").GetAttribute("value");
        await TypeCountAsync(cut, "1");

        // Act
        await ConfirmAsync(cut);

        // Assert
        reopened.ShouldBeNullOrEmpty();
        _sent.ShouldHaveSingleItem().ShouldBeOfType<FileTaxReturnsRequest>().Transmission.ExpectedCount.ShouldBe(1);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxFilingPagePollingTests.cs

```csharp
using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Filing;

using static Neba.Website.Tests.Management.TaxReporting.Filing.TaxFilingHost;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingPagePollingTests : IDisposable
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(3);

    private readonly TaxFilingHost _host = new();

    public void Dispose() => _host.Dispose();

    [Theory(DisplayName = "A queued or running filing should be picked up, show progress and reload when done")]
    [InlineData(TaxFilingStateValues.Queued, TestDisplayName = "Queued")]
    [InlineData(TaxFilingStateValues.Running, TestDisplayName = "Running")]
    public async Task Poll_ShouldShowProgressThenSummary(string state)
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, state)),
            Review(
                returns: [Return(TaxReturnStatusValues.Prepared)],
                latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Completed)));
        _host.SetupFilings(
            _host.Responses.Ok(Filing(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running,
                TaxReturnStatusValues.Preparing, TaxReturnStatusValues.Prepared)),
            _host.Responses.Ok(Filing(TaxFilingKindValues.Prepare, TaxFilingStateValues.Completed,
                TaxReturnStatusValues.Error, TaxReturnStatusValues.Prepared)));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => cut.Find(".progress").TextContent.ShouldContain("1 of 2 done"));
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".progress").ShouldBeEmpty());

        // Assert
        cut.Find("p.mgmt-note[role=status]").TextContent.ShouldBe("1 prepared, 1 had errors.");
        cut.Find("[role=tab][aria-selected=true] b").TextContent.ShouldBe("Check and file");
        _host.FilingCalls.ShouldBe(2);
    }

    [Fact(DisplayName = "A filing that fails should show why, from the reloaded review")]
    public async Task Poll_ShouldShowFailure_WhenFilingFails()
    {
        // Arrange
        var draft = Return(TaxReturnStatusValues.Prepared);
        _host.SetupReviews(
            Review(returns: [draft], latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Running)),
            Review(returns: [draft], latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxFilingFailureValues.NoCredit)));
        _host.SetupFilings(_host.Responses.Ok(
            Filing(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxReturnStatusValues.Prepared)));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tf [role=alert]").TextContent.ShouldContain("Some may already have been sent."));
        cut.FindAll(".progress").ShouldBeEmpty();
    }

    [Theory(DisplayName = "An unknown result should show only while a return is still waiting on it")]
    [InlineData(TaxReturnStatusValues.Filing, true, TestDisplayName = "Still waiting")]
    [InlineData(TaxReturnStatusValues.Filed, false, TestDisplayName = "Settled")]
    public void Failure_ShouldHide_WhenNothingWaitsOnIt(string status, bool shown)
    {
        // Arrange
        _host.SetupReviews(Review(
            returns: [Return(status)],
            latest: Latest(TaxFilingKindValues.File, TaxFilingStateValues.Failed, TaxFilingFailureValues.ResultUnknown)));

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(".tf .mgmt-note-bad").Count.ShouldBe(shown ? 1 : 0);
    }

    [Fact(DisplayName = "A missed poll should be tried again")]
    public void Poll_ShouldRetry_AfterAnError()
    {
        // Arrange
        _host.SetupReviews(Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)));
        _host.SetupFilings(_host.Responses.Failed<TaxFilingResponse>(HttpStatusCode.InternalServerError));
        var cut = _host.Render();

        // Act
        // A failed poll renders nothing, so wait on the call count and not on a render.
        _host.Time.Advance(Tick);
        var first = SpinWait.SpinUntil(() => _host.FilingCalls == 1, TimeSpan.FromSeconds(5));
        _host.Time.Advance(Tick);
        var second = SpinWait.SpinUntil(() => _host.FilingCalls == 2, TimeSpan.FromSeconds(5));

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
    }

    [Fact(DisplayName = "A filing that is gone should stop the watch and reload")]
    public async Task Poll_ShouldStop_WhenFilingIsGone()
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            Review(candidates: [Candidate()]));
        _host.SetupFilings(_host.Responses.Failed<TaxFilingResponse>(HttpStatusCode.NotFound));
        var cut = _host.Render();

        // Act
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => _host.ReviewYears.Count.ShouldBe(2));
        _host.Time.Advance(TimeSpan.FromMinutes(1));

        // Assert
        _host.FilingCalls.ShouldBe(1);
    }

    [Theory(DisplayName = "Leaving the year or the page should stop the watch")]
    [InlineData(true, TestDisplayName = "Another year")]
    [InlineData(false, TestDisplayName = "Page removed")]
    public async Task Poll_ShouldStop_WhenPageMovesOn(bool changeYear)
    {
        // Arrange
        _host.SetupReviews(
            Review(candidates: [Candidate()], latest: Latest(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running)),
            Review(candidates: [Candidate()]));
        _host.SetupFilings(_host.Responses.Ok(
            Filing(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running, TaxReturnStatusValues.Preparing)));
        var cut = _host.Render();
        _host.Time.Advance(Tick);
        await cut.WaitForAssertionAsync(() => _host.FilingCalls.ShouldBe(1));

        // Act
        if (changeYear)
        {
            await cut.InvokeAsync(() => _host.Navigation.NavigateTo(TaxFilingModule.Href(2025)));
        }
        else
        {
            await _host.Ctx.DisposeComponentsAsync();
        }

        _host.Time.Advance(TimeSpan.FromMinutes(1));

        // Assert
        _host.FilingCalls.ShouldBe(1);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Filing/TaxRecordBackLinkTests.cs

```csharp
using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Tests.Management.TaxReporting.TinMatching;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxRecordBackLinkTests : IDisposable
{
    private readonly BowlerTaxRecordHost _host = new();

    public void Dispose() => _host.Dispose();

    [Theory(DisplayName = "The tax record's back link should return where it was opened from")]
    [InlineData("?from=filing&year=2025", "/management/tax/filing?year=2025", "Back to 1099 Filing", TestDisplayName = "Filing")]
    [InlineData("?from=filing", "/management/tax/filing", "Back to 1099 Filing", TestDisplayName = "Filing, no year")]
    [InlineData("", "/management/tax/earnings", "Back to Earnings", TestDisplayName = "Earnings")]
    [InlineData("?from=elsewhere", "/management/tax/earnings", "Back to Earnings", TestDisplayName = "Unknown origin")]
    public async Task BackLink_ShouldFollowOrigin(string query, string href, string text)
    {
        // Arrange
        _host.SetupProfiles(BowlerTaxRecordHost.Profile(TinStatusValues.Verified));
        _host.Ctx.Services.GetRequiredService<NavigationManager>()
            .NavigateTo("/management/tax/earnings/tax-record/" + BowlerTaxRecordHost.BowlerId + query);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tax-back a").TextContent.ShouldBe(text));
        cut.Find(".tax-back a").GetAttribute("href").ShouldBe(href);
    }
}
```

#### Existing test edits for the new module

##### tests/Neba.Website.Tests/Layout/ManagementSidebarTests.cs

In `Render_ShouldShowTaxReporting_WhenPersonMayViewTaxReadiness` (the new module adds a link, so this fails without the edit):

```csharp
        cut.FindAll("a").Select(link => link.GetAttribute("href"))
            .ShouldBe(["management", "management/tax/earnings", "management/tax/filing", "management/users"]);
        cut.Find("a[href='management/tax/earnings']").TextContent.ShouldContain("Earnings");
        cut.Find("a[href='management/tax/filing']").TextContent.ShouldContain("1099 Filing");
```

The other existing-test edits are under Page code and Rename to Earnings. No `ManagementHome` bUnit test builds the real catalog (they use their own modules), so none needs a counts setup.

#### Playwright

##### tests/e2e/mock-api/mock-tax-filing.ts

```typescript
import type { IncomingMessage, ServerResponse } from 'node:http';
import { mockTaxEarnerName } from './mock-tax-reporting';

// 1099 Filing (#298). One data set per year, changed by writes and restored by /__mock/tax-filing/reset?year=.
// 2025: review to filed. 2024: follow up, one out-of-date draft. 2018: refusals and a failed File. 2017: nobody.
// Counts are zero unless a spec sets them, so Home shows no filing line by default.
export const MOCK_FILING_YEAR = 2025;
export const MOCK_FILING_FOLLOW_UP_YEAR = 2024;
export const MOCK_FILING_PROBLEM_YEAR = 2018;
export const MOCK_FILING_EMPTY_YEAR = 2017;

const AT = '2027-01-10T15:00:00+00:00';
const bowlerId = (index: number) => `01JX00000000000000000${50000 + index}`;
const bowlerName = (index: number) => mockTaxEarnerName(index)!;

export const MOCK_FILING_CLEAN = mockTaxEarnerName(0)!;
export const MOCK_FILING_NEEDS_REASON = mockTaxEarnerName(1)!;
export const MOCK_FILING_BLOCKED = mockTaxEarnerName(2)!;
export const MOCK_FILING_LEFT_OUT = mockTaxEarnerName(3)!;
export const MOCK_FILING_STALE = mockTaxEarnerName(4)!;
export const MOCK_FILING_FILED = mockTaxEarnerName(5)!;
export const MOCK_FILING_CHANGED = mockTaxEarnerName(6)!;

interface Candidate {
  bowlerId: string; bowlerName: string; tournamentPrizeMoney: number; seriesPayouts: number; totalAmount: number;
  tinStatus: string; mailingCheck: string; delivery: string; needsReason: boolean; verifyFirst: boolean;
  blockReasons: string[];
}

interface Return {
  returnId: string; bowlerId: string; bowlerName: string; status: string; totalAmount: number; delivery: string;
  onlineAccessStatus: string | null; consentStatus: string | null; mailedCopyStatus: string | null;
  mailOrderedAtUtc: string | null; mailRequestedAtUtc: string | null; isOutOfDate: boolean; outOfDateReasons: string[];
  currentTotalAmount: number | null; currentTournamentPrizeMoney: number | null; currentSeriesPayouts: number | null;
  needsCorrection: boolean; canDiscard: boolean; canOrderMail: boolean; errorCode: string | null;
  errorField: string | null;
}

interface Filing {
  filingId: string; year: number; kind: 'prepare' | 'file'; state: string; failureCode: string | null;
  returnIds: string[];
}

interface YearState {
  candidates: Candidate[];
  blocked: Candidate[];
  leftOut: object[];
  returns: Return[];
  latest: Filing | null;
}

let issued = 0;
const nextId = (kind: 'TR' | 'TF') => `01JX${kind}${String(++issued).padStart(20, '0')}`;

function candidate(index: number, extra: Partial<Candidate> = {}): Candidate {
  return {
    bowlerId: bowlerId(index), bowlerName: bowlerName(index), tournamentPrizeMoney: 2500, seriesPayouts: 0,
    totalAmount: 2500, tinStatus: 'verified', mailingCheck: 'verified', delivery: 'onlineAccess', needsReason: false,
    verifyFirst: false, blockReasons: [], ...extra,
  };
}

const needsReason = { mailingCheck: 'unverified', needsReason: true, verifyFirst: true, delivery: 'postalOnly' };

function taxReturn(index: number, status: string, extra: Partial<Return> = {}): Return {
  return {
    returnId: nextId('TR'), bowlerId: bowlerId(index), bowlerName: bowlerName(index), status, totalAmount: 2500,
    delivery: 'onlineAccess', onlineAccessStatus: null, consentStatus: null, mailedCopyStatus: null,
    mailOrderedAtUtc: null, mailRequestedAtUtc: null, isOutOfDate: false, outOfDateReasons: [],
    currentTotalAmount: null, currentTournamentPrizeMoney: null, currentSeriesPayouts: null, needsCorrection: false,
    canDiscard: status === 'prepared', canOrderMail: false, errorCode: null, errorField: null, ...extra,
  };
}

function seed(year: number): YearState {
  const empty: YearState = { candidates: [], blocked: [], leftOut: [], returns: [], latest: null };
  switch (year) {
    case MOCK_FILING_YEAR:
      return {
        ...empty,
        candidates: [candidate(0), candidate(1, needsReason)],
        blocked: [candidate(2, { tinStatus: 'unverified', blockReasons: ['tinNotVerified'] })],
        leftOut: [{ bowlerId: bowlerId(3), bowlerName: bowlerName(3), totalAmount: 3800, leftOutReasons: ['deceased'] }],
      };
    case MOCK_FILING_FOLLOW_UP_YEAR:
      return {
        ...empty,
        returns: [
          taxReturn(4, 'prepared', {
            isOutOfDate: true, outOfDateReasons: ['amount'], currentTotalAmount: 2750,
            currentTournamentPrizeMoney: 2750, currentSeriesPayouts: 0,
          }),
          taxReturn(5, 'filed', { onlineAccessStatus: 'emailSent', consentStatus: 'notYetConsented', canOrderMail: true }),
          taxReturn(6, 'accepted', { needsCorrection: true, currentTotalAmount: 2900 }),
        ],
      };
    case MOCK_FILING_PROBLEM_YEAR:
      return {
        ...empty,
        candidates: [candidate(7, needsReason)],
        returns: [taxReturn(8, 'prepared'), taxReturn(9, 'prepared')],
      };
    default:
      return empty;
  }
}

const years = new Map<number, YearState>();
const filings = new Map<string, Filing>();
const counts = new Map<number, { rejectedCount: number; errorCount: number; changedCount: number }>();
const NO_COUNTS = { rejectedCount: 0, errorCount: 0, changedCount: 0 };

function stateOf(year: number): YearState {
  let state = years.get(year);
  if (!state) {
    state = seed(year);
    years.set(year, state);
  }

  return state;
}

function review(year: number): object {
  const { candidates, blocked, leftOut, returns, latest } = stateOf(year);
  return {
    taxYear: year, form: '1099-misc', sendBy: `${year + 1}-01-31`, irsDeadline: `${year + 1}-03-31`,
    automaticMailOn: `${year + 1}-01-25`, isReady: true, isPrepareOpen: true, candidates, blocked, leftOut, returns,
    latestFiling: latest && {
      filingId: latest.filingId, kind: latest.kind, state: latest.state, failureCode: latest.failureCode,
    },
  };
}

function start(year: number, kind: Filing['kind'], rows: Return[]): Filing {
  const filing: Filing = {
    filingId: nextId('TF'), year, kind, state: 'running', failureCode: null, returnIds: rows.map((r) => r.returnId),
  };
  filings.set(filing.filingId, filing);
  stateOf(year).latest = filing;
  return filing;
}

// The first poll finishes the work.
function finish(filing: Filing): object {
  const rows = stateOf(filing.year).returns.filter((r) => filing.returnIds.includes(r.returnId));

  if (filing.state === 'running') {
    const noCredit = filing.kind === 'file' && filing.year === MOCK_FILING_PROBLEM_YEAR;
    filing.state = noCredit ? 'failed' : 'completed';
    filing.failureCode = noCredit ? 'noCredit' : null;

    for (const row of rows) {
      const filed = filing.kind === 'file' && !noCredit;
      Object.assign(row, filed
        ? { status: 'filed', canDiscard: false, canOrderMail: true, onlineAccessStatus: 'emailSent' }
        : { status: 'prepared', canDiscard: true });
    }
  }

  return {
    filingId: filing.filingId, kind: filing.kind, state: filing.state, failureCode: filing.failureCode,
    returnCount: filing.returnIds.length,
    returns: rows.map((r) => ({
      returnId: r.returnId, bowlerId: r.bowlerId, bowlerName: r.bowlerName, status: r.status,
      errorCode: r.errorCode, errorField: r.errorField,
    })),
  };
}

// A discarded draft's bowler can be prepared again, at the current amount.
function discard(state: YearState, row: Return): void {
  state.returns = state.returns.filter((r) => r !== row);
  const index = Number(row.bowlerId.slice(-3));
  const amount = row.currentTotalAmount ?? row.totalAmount;
  state.candidates.push(candidate(index, { totalAmount: amount, tournamentPrizeMoney: amount }));
}

export interface TaxFilingMockDeps {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown, statusCode?: number): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
}

function sendEmpty(res: ServerResponse, status: number): true {
  res.writeHead(status);
  res.end();
  return true;
}

function sendProblem(res: ServerResponse, status: number, body: object): true {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, ...body }));
  return true;
}

const conflict = (res: ServerResponse, reason: string) =>
  sendProblem(res, 409, { errors: [{ name: 'generalErrors', reason }] });

function hasRecentCode(req: IncomingMessage): boolean {
  const payload = req.headers.authorization?.split('.')[1];
  return !!payload && 'two_factor_at' in JSON.parse(Buffer.from(payload, 'base64url').toString());
}

// The specs' own controls, not part of the API.
function handleControl(res: ServerResponse, url: URL): boolean {
  const year = Number(url.searchParams.get('year'));

  if (url.pathname === '/__mock/tax-filing/reset') {
    years.delete(year);
    counts.delete(year);
    return sendEmpty(res, 204);
  }

  if (url.pathname === '/__mock/tax-filing/counts') {
    counts.set(year, {
      rejectedCount: Number(url.searchParams.get('rejected') ?? 0),
      errorCount: Number(url.searchParams.get('errors') ?? 0),
      changedCount: Number(url.searchParams.get('changed') ?? 0),
    });
    return sendEmpty(res, 204);
  }

  return false;
}

const FORM_ROUTE = /^\/tax-years\/(\d{4})\/forms\/1099-misc\/(returns\/counts|returns|transmissions|drafts)$/;
const RETURN_ROUTE = /^\/tax-returns\/([^/]+?)(\/mailed-copy|\/correction)?$/;
const FILING_ROUTE = /^\/tax-filings\/([^/]+)$/;

async function handleForm(
  req: IncomingMessage, res: ServerResponse, year: number, action: string, pathname: string,
  deps: TaxFilingMockDeps): Promise<boolean> {
  const route = `${req.method} ${action}`;

  // 1. counts  2. review
  if (route === 'GET returns/counts') {
    deps.sendJson(res, counts.get(year) ?? NO_COUNTS);
    return true;
  }

  if (route === 'GET returns') {
    deps.sendJson(res, review(year));
    return true;
  }

  if (!hasRecentCode(req)) {
    return sendProblem(res, 403, {
      code: 'Security.RecentTwoFactorCodeRequired', detail: 'This action needs a recent two-factor code.',
    });
  }

  const state = stateOf(year);
  const prepared = state.returns.filter((r) => r.status === 'prepared');

  // 3. prepare
  if (route === 'POST returns') {
    const body = await deps.readBody(req);
    if (year === MOCK_FILING_PROBLEM_YEAR) return conflict(res, 'Another filing action is in progress.');
    deps.record(`POST ${pathname}`, body);

    const rows = state.candidates.map((c) => taxReturn(Number(c.bowlerId.slice(-3)), 'preparing', {
      totalAmount: c.totalAmount, delivery: c.delivery, canDiscard: false,
    }));
    state.returns = [...state.returns.filter((r) => !rows.some((n) => n.bowlerId === r.bowlerId)), ...rows];
    state.candidates = [];
    const filing = start(year, 'prepare', rows);
    deps.sendJson(res, { filingId: filing.filingId, returnCount: rows.length });
    return true;
  }

  // 4. file
  if (route === 'POST transmissions') {
    const body = await deps.readBody(req);
    const input = JSON.parse(body) as { transmission: { expectedCount: number } };
    if (input.transmission.expectedCount !== prepared.length) return conflict(res, 'The number of drafts has changed.');
    deps.record(`POST ${pathname}`, body);

    for (const row of prepared) Object.assign(row, { status: 'filing', canDiscard: false });
    deps.sendJson(res, { filingId: start(year, 'file', prepared).filingId });
    return true;
  }

  // 5. discard all
  if (route === 'DELETE drafts') {
    if (year === MOCK_FILING_PROBLEM_YEAR) return sendEmpty(res, 403); // a plain refusal: no permission
    for (const row of prepared) discard(state, row);
    return sendEmpty(res, 204);
  }

  return sendEmpty(res, 404);
}

// 6. discard one  7. mail a copy  8. mark corrected
function handleReturn(req: IncomingMessage, res: ServerResponse, id: string, action: string | undefined): true {
  if (!hasRecentCode(req)) {
    return sendProblem(res, 403, {
      code: 'Security.RecentTwoFactorCodeRequired', detail: 'This action needs a recent two-factor code.',
    });
  }

  const state = [...years.values()].find((y) => y.returns.some((r) => r.returnId === id));
  const row = state?.returns.find((r) => r.returnId === id);
  if (!state || !row) return sendEmpty(res, 404);

  if (req.method === 'DELETE' && !action) discard(state, row);
  else if (req.method === 'POST' && action === '/mailed-copy') {
    Object.assign(row, {
      canOrderMail: false, mailedCopyStatus: 'initiated', mailOrderedAtUtc: AT, mailRequestedAtUtc: AT,
    });
  } else if (req.method === 'PUT' && action === '/correction') {
    Object.assign(row, { needsCorrection: false, currentTotalAmount: null });
  } else return sendEmpty(res, 404);

  return sendEmpty(res, 204);
}

export async function handleTaxFilingRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, deps: TaxFilingMockDeps): Promise<boolean> {
  const { pathname } = url;
  if (req.method === 'POST' && handleControl(res, url)) return true;

  const form = FORM_ROUTE.exec(pathname);
  const one = RETURN_ROUTE.exec(pathname);
  const poll = FILING_ROUTE.exec(pathname);
  if (!form && !one && !poll) return false;
  if (deps.sendOverride(res, pathname)) return true;

  if (form) return handleForm(req, res, Number(form[1]), form[2], pathname, deps);
  if (one) return handleReturn(req, res, one[1], one[2]);

  // 9. one filing
  const filing = filings.get(poll![1]);
  if (!filing) return sendEmpty(res, 404);
  deps.sendJson(res, finish(filing));
  return true;
}
```

##### tests/e2e/mock-api/mock-api-server.ts (edits)

Beside the other imports:

```typescript
import { handleTaxFilingRequest } from './mock-tax-filing';
export * from './mock-tax-filing';
```

In `ALL_PERMISSION_VALUES`, and in the `Manager` and `Webmaster` lists of `MOCK_ROLES`, before `'Tax.VerifyTin'`:

```typescript
  'Tax.File',
```

In `handleRequest`, after the `handledTin` block:

```typescript
  const handledFiling = await handleTaxFilingRequest(req, res, requestUrl, {
    readBody: readRequestBody,
    sendJson: sendJsonResponse,
    sendOverride: sendMockOverrideErrorIfSet,
    record: (key, body) => lastRequestBodies.set(key, body),
  });
  if (handledFiling) return;
```

##### tests/e2e/mock-api/mock-two-factor.ts (edits)

Writes need a real token. A code sign-in gives no `two_factor_at`, so the first write asks for a code and later ones do not. A `file` user per project:

```typescript
export type MockTwoFactorKind = 'on' | 'off' | 'tin' | 'file';
```

In `mockTwoFactorUserId`, the map becomes `{ off: 0, on: 1, tin: 2, file: 3 }[kind]`. The seeding loop becomes `for (const kind of ['on', 'off', 'tin', 'file'] as const)`, and its permissions:

```typescript
        permissions: kind === 'tin' ? ['Tax.ViewReadiness', 'Tax.VerifyTin']
          : kind === 'file' ? ['Tax.ViewReadiness', 'Tax.File'] : undefined,
```

##### tests/e2e/fixtures/tax-filing.ts

```typescript
import { expect, type Locator, type Page, type TestInfo } from '@playwright/test';
import { MOCK_TWO_FACTOR_APP_CODE } from '../mock-api/mock-two-factor';
import { enterPassword, resetTwoFactorUser, twoFactorUser } from './two-factor-sign-in';

const MOCK_API = 'http://localhost:5151';

export const filingPage = (year: number) => `/management/tax/filing?year=${year}`;
export const panel = (page: Page) => page.getByRole('tabpanel');
export const stage = (page: Page, name: string) => page.getByRole('tab', { name: new RegExp(`^${name}`) });
export const rowOf = (page: Page, name: string) => panel(page).getByRole('row').filter({ hasText: name });

export async function resetFiling(page: Page, info: TestInfo, year: number): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${year}`);
  await resetTwoFactorUser(page, twoFactorUser('file', info).userId);
}

// __test/login sets no token, so writes need a real sign-in.
export async function signInToFile(page: Page, info: TestInfo, url: string): Promise<void> {
  await page.goto(`/account/login?ReturnUrl=${encodeURIComponent(url)}`);
  await enterPassword(page, twoFactorUser('file', info).email);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByLabel('Code from your app').press('Enter');
  await page.waitForURL((current) => current.pathname + current.search === url);
  await page.waitForFunction(() => 'nebaNavigationHold' in window);
}

export async function enterCode(page: Page): Promise<void> {
  await page.getByRole('dialog').getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: 'Confirm code' }).click();
}

// On a phone a row's fourth column is hidden until the row is opened.
export async function reveal(page: Page, row: Locator, control: Locator): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) < 768) {
    await expect(panel(page).getByRole('table')).toHaveAttribute('data-compact', 'expandable');
    if (!(await control.isVisible())) await row.getByRole('cell').nth(1).click();
  }

  await expect(control).toBeVisible();
}
```

##### tests/e2e/TaxFiling.spec.ts

```typescript
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  enterCode, filingPage, panel, resetFiling, reveal, rowOf, signInToFile, stage,
} from './fixtures/tax-filing';
import {
  MOCK_FILING_BLOCKED, MOCK_FILING_CHANGED, MOCK_FILING_CLEAN, MOCK_FILING_EMPTY_YEAR, MOCK_FILING_FILED,
  MOCK_FILING_FOLLOW_UP_YEAR, MOCK_FILING_LEFT_OUT, MOCK_FILING_NEEDS_REASON, MOCK_FILING_STALE, MOCK_FILING_YEAR,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

// These tests change the mock's filing years and Home counts.
useMockLock('tax-filing');

async function open(page: Page, year: number, permissions = 'Tax.ViewReadiness,Tax.File'): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, filingPage(year));
}

const reason = (page: Page) =>
  page.getByLabel(`Reason for filing ${MOCK_FILING_NEEDS_REASON} without a verified address`).filter({ visible: true });
const prompt = (page: Page) => page.locator('.neba-modal-backdrop').filter({ hasText: 'Discard unsaved changes?' });

test.describe('1099 Filing', () => {
  test('review, prepare, file, then the returns show as filed', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_YEAR));
    await expect(stage(page, 'Prepare')).toHaveAttribute('aria-selected', 'true');
    await expect(rowOf(page, MOCK_FILING_BLOCKED)).toContainText('SSN is not verified');
    await page.getByText('1 bowler is left out').click();
    await expect(page.getByRole('listitem').filter({ hasText: MOCK_FILING_LEFT_OUT })).toContainText('Deceased');

    await reason(page).fill('Confirmed by phone.');
    await page.getByRole('button', { name: 'Prepare 2 returns' }).click();
    await enterCode(page);

    await expect(page.getByRole('status').filter({ hasText: '2 prepared.' })).toBeVisible({ timeout: 15_000 });
    await expect(stage(page, 'Check and file')).toHaveAttribute('aria-selected', 'true');
    await expect(rowOf(page, MOCK_FILING_CLEAN)).toContainText('Prepared');

    await page.getByRole('button', { name: 'File 2 returns' }).click();
    const dialog = page.getByRole('dialog');
    const confirm = dialog.getByRole('button', { name: 'File 2 returns' });
    await expect(confirm).toBeDisabled();
    await dialog.getByRole('textbox').fill('2');
    await confirm.click();

    // The code is recent now, so File asks for none.
    await expect(page.getByRole('status').filter({ hasText: '2 filed.' })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await expect(stage(page, 'Follow up')).toContainText('2 sent');
    await stage(page, 'Follow up').click();
    await expect(rowOf(page, MOCK_FILING_CLEAN)).toContainText('Filed');
  });

  test('mail a copy, mark corrected, discard and prepare again', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_FOLLOW_UP_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_FOLLOW_UP_YEAR));

    await expect(rowOf(page, MOCK_FILING_STALE)).toContainText('Amount changed: now $2,750.00');
    await expect(page.locator('.blockable-reason')).toContainText('out of date');
    const discard = page.getByRole('button', { name: `Discard the draft for ${MOCK_FILING_STALE}` });
    await reveal(page, rowOf(page, MOCK_FILING_STALE), discard);
    await discard.click();
    await page.getByRole('dialog').getByRole('button', { name: 'Discard draft' }).click();
    await enterCode(page);
    await expect(panel(page)).toContainText('There are no drafts.');

    await stage(page, 'Prepare').click();
    await page.getByRole('button', { name: 'Prepare 1 return' }).click();
    await expect(page.getByRole('status').filter({ hasText: '1 prepared.' })).toBeVisible({ timeout: 15_000 });
    await expect(rowOf(page, MOCK_FILING_STALE)).toContainText('$2,750.00');

    await stage(page, 'Follow up').click();
    const mail = page.getByRole('button', { name: `Mail a copy to ${MOCK_FILING_FILED}` });
    await reveal(page, rowOf(page, MOCK_FILING_FILED), mail);
    await mail.click();
    await page.getByRole('dialog').getByRole('button', { name: 'Mail a copy' }).click();
    await expect(rowOf(page, MOCK_FILING_FILED)).toContainText('Mail ordered');
    await expect(mail).toHaveCount(0);

    await expect(rowOf(page, MOCK_FILING_CHANGED)).toContainText('Correct in TaxBandits');
    await page.getByRole('button', { name: `Marked corrected: ${MOCK_FILING_CHANGED}` }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Marked corrected' }).click();
    await expect(rowOf(page, MOCK_FILING_CHANGED)).not.toContainText('Correct in TaxBandits');
  });

  test('a typed reason survives a stage switch and a new tab, and leaving asks first', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}`);
    await open(page, MOCK_FILING_YEAR);
    await reason(page).fill('Keep me');

    await stage(page, 'Follow up').click();
    await stage(page, 'Prepare').click();
    await expect(reason(page)).toHaveValue('Keep me');

    const popup = page.waitForEvent('popup');
    await panel(page).getByRole('link', { name: /^Tax record for/ }).first().click();
    await (await popup).close();
    await expect(prompt(page)).toHaveCount(0);

    await panel(page).getByRole('link', { name: MOCK_FILING_CLEAN, exact: true }).click();
    await expect(prompt(page)).toBeVisible();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(reason(page)).toHaveValue('Keep me');

    await panel(page).getByRole('link', { name: MOCK_FILING_CLEAN, exact: true }).click();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/tax-record\/.*from=filing/);
    await page.getByRole('link', { name: 'Back to 1099 Filing' }).click();
    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}$`));
  });

  test('a viewer sees the returns and no actions', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_FOLLOW_UP_YEAR}`);
    await open(page, MOCK_FILING_FOLLOW_UP_YEAR, 'Tax.ViewReadiness');

    await expect(rowOf(page, MOCK_FILING_STALE)).toContainText('Out of date');
    await expect(panel(page).getByRole('button', { name: /File|Discard/ })).toHaveCount(0);
  });

  test('a year with nobody to file says so', async ({ page }) => {
    await open(page, MOCK_FILING_EMPTY_YEAR);

    await expect(page.getByRole('heading', { name: `Nobody needs a 1099 for ${MOCK_FILING_EMPTY_YEAR}` })).toBeVisible();
  });
});

test.describe('1099 Filing on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('reasons are a list, and a row opens to its actions', async ({ page }) => {
    for (const year of [MOCK_FILING_YEAR, MOCK_FILING_FOLLOW_UP_YEAR]) {
      await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${year}`);
    }

    await open(page, MOCK_FILING_YEAR);
    await expect(page.locator('.phone-reasons input')).toBeVisible();
    await expect(page.locator('td.reason-cell').first()).toBeHidden();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);

    await gotoInteractive(page, filingPage(MOCK_FILING_FOLLOW_UP_YEAR));
    await stage(page, 'Follow up').click();
    await expect(rowOf(page, MOCK_FILING_CHANGED)).toContainText('Correct in TaxBandits');
    const mail = page.getByRole('button', { name: `Mail a copy to ${MOCK_FILING_FILED}` });
    await reveal(page, rowOf(page, MOCK_FILING_FILED), mail);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

test.describe('1099 Filing from the portal', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}`);
  });

  test('Home links a year with returns that need attention', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/counts?year=${MOCK_FILING_YEAR}&rejected=1`);
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await page.goto('/management');

    await page.getByRole('link', { name: new RegExp(`1099 return for ${MOCK_FILING_YEAR} needs attention`) }).click();

    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}$`));
  });

  test('the sidebar opens Filing under Tax Reporting', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await gotoInteractive(page, '/management');
    const menu = page.getByRole('navigation', { name: 'Management' });

    await expect(menu.getByRole('link')).toHaveText([/Home/, /Earnings/, /1099 Filing/]);
    await menu.getByRole('link', { name: '1099 Filing' }).click();

    await expect(page.getByRole('heading', { name: '1099 Filing', level: 1 })).toBeVisible();
  });
});

test.describe('1099 Filing with the keyboard', () => {
  test('arrow keys should move between the stages and select them', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_YEAR));
    await stage(page, 'Prepare').click();

    await page.keyboard.press('ArrowRight');

    await expect(stage(page, 'Check and file')).toBeFocused();
    await expect(stage(page, 'Check and file')).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('End');
    await expect(stage(page, 'Follow up')).toHaveAttribute('aria-selected', 'true');
  });
});
```

##### tests/e2e/TaxFilingErrors.spec.ts

```typescript
import { test, expect } from '@playwright/test';
import { enterCode, filingPage, panel, resetFiling, signInToFile, stage } from './fixtures/tax-filing';
import { MOCK_FILING_PROBLEM_YEAR, mockTaxEarnerName } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

// Each test resets the one problem year, so they run one at a time.
useMockLock('tax-filing-errors');

test.describe('1099 Filing refusals', () => {
  test.beforeEach(async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_PROBLEM_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_PROBLEM_YEAR));
  });

  test('a 409 on Prepare shows the reason and keeps what was typed', async ({ page }) => {
    await stage(page, 'Prepare').click();
    const reason = page.getByLabel(/^Reason for filing/).filter({ visible: true });
    await reason.fill('Confirmed by phone.');

    await page.getByRole('button', { name: 'Prepare 1 return' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'Another filing action is in progress.' })).toBeVisible();
    await expect(reason).toHaveValue('Confirmed by phone.');
    await expect(panel(page)).toContainText(mockTaxEarnerName(7)!);
  });

  test('a File that runs out of credit says some may have been sent', async ({ page }) => {
    await page.getByRole('button', { name: 'File 2 returns' }).click();
    await page.getByRole('dialog').getByRole('textbox').fill('2');
    await page.getByRole('dialog').getByRole('button', { name: 'File 2 returns' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'Some may already have been sent.' }))
      .toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('button', { name: 'File 2 returns' })).toBeVisible();
  });

  test('a permission refusal says so and changes nothing', async ({ page }) => {
    await page.getByRole('button', { name: 'Discard all drafts' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Discard all drafts' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'You do not have permission to do this.' })).toBeVisible();
    await expect(panel(page).locator('tbody tr')).toHaveCount(2);
  });
});
```

Run after compiling: `dotnet test --filter-trait "Component=Website.Management.TaxFiling"`, then `npm run test:e2e`.

## Commit plan

Commits land in this order. Each builds and passes its own tests, and holds the code and tests for its own idea; a shared test file grows commit by commit. End every message with the attribution lines the session gives.

Consent, mailed copies, the earnings check and marking corrected come last (commits 22 to 26), so the sandbox run for the 2027-01-15 go/no-go can start after commit 21.

**Groundwork**

1. **Add the 1099 filing plan and mockups.** `docs/plans/1099-filing.md`, `docs/plans/mockups/1099-filing/`. Why: the design travels with the code.
2. **Rename 1099 Earnings to Earnings.** Everything under "Rename to Earnings". Why: the menu reads better beside 1099 Filing.
3. **Add the Tax.File permission.** `Permission.cs`, `SecurityRoleSeeder`, permission and policy docs, `PermissionsTests`, `SecurityRoleSeederTests`. Why: every filing write checks it.
4. **Add filing terms to the ubiquitous language.** Tax Return, Tax Filing, Draft, Transmit, Payer, Recipient, Online Access Consent, Mailed Copy. Why: the code that follows uses these names.
5. **Add payer and filing settings.** Settings, validator, hosts, `appsettings.json`, `AppHost.cs`, the three workflows, the secrets check script and its test, `PiiVaultAccessTests`, `TaxBanditsSettingsFactory`. Why: the adapter reads them. **Before this deploys, the product owner adds the five payer secrets to both GitHub environments.**

**Domain and data**

6. **Add the filing values and rules for what is sent.** Contracts value classes, typed ids, SmartEnums, errors, `RecipientName`, `RecipientNameFormat`, `RecipientAddress`, `ReturnAmounts`, `TaxReturnDraftInput`, `TaxFilingCalendar`, their tests. Why: pure types that everything else builds on.
7. **Add the tax return and tax filing aggregates.** `FilingActor`, `TaxFiling`, `TaxReturn`, `FilingCandidate`, `FilingCandidateRules`, factories, domain and guard tests. Why: the state changes that stop a second filing.
8. **Add the tax return and filing tables.** Configurations, `AppDbContext`, auditing opt-in, the `AddTaxFiling` migration, persistence and audit tests, inventory snapshots. Why: the unique indexes are the last guard against a double filing.
9. **Read filing candidates and amounts.** Amount sources, `TaxFormAmounts`, `YearlyEarningsReader`, `TinSsnReader`, `FilingCandidateRow`, `FilingCandidateReader`, `TaxReturnQueries`, the "Filer contract" types (the reader needs `IInformationReturnFiler`), their tests. The reader is not registered until commit 10. Why: review, Prepare and File must read the same facts.

**API**

10. **Add the TaxBandits filing adapter.** `FilingCandidateReader`'s registration, name rules, wire types, status mapping, tokenizer, the validator's public key check (left out of commit 5), `TaxBanditsReturnFiler`, `SsnSecretAccessTests`, adapter and leak tests. Why: the only place an SSN is decrypted for filing.
11. **Add the filing lock, audit log and alerts.** `FilingLock`, `TaxFilingSaves`, `FilingActorReader`, `TaxFilingAuditLog`, `TaxFilingAlerts`, `TaxFilingActors`, endpoint groups and shared request rules. Why: shared by every write.
12. **Refresh tax return status.** `RefreshTaxReturnStatus/`. Why: Prepare and File schedule it, so it must exist first.
13. **Show the filing review and return counts.** `GetFilingReview`, `GetTaxReturnCounts`, contracts, Refit methods, `BowlerContactExposureTests`. Why: read-only, safe to ship alone.
14. **Discard unsent drafts.** `VendorDraftChecker`, `DraftDiscarder`, `DiscardTaxReturn`, `DiscardTaxReturnDrafts`. Why: the way back from a bad draft exists before drafts can be made, and Prepare uses the checker.
15. **Prepare returns.** `PrepareTaxReturns` job and handler, then the endpoint; `GetTaxFiling`. Why: first write to TaxBandits.
16. **File prepared returns.** `FileTaxReturns` job, handler and endpoint; authorization and leak tests for the writes so far. Add the File, Discard and Prepare endpoints to the table in `docs/policies/mfa-permission.md`. **Leave out the `OrderRequiredMail` scheduling in the job handler and its tests; commit 24 adds them.** Why: the step that cannot be undone, kept in a commit of its own.

**UI core**

17. **Add the 1099 Filing page, read-only.** Module, catalog, portal configuration, page, deadlines, stages with arrow keys and their Jest test, blocked and left-out lists, display text, the e2e mock and fixtures. No action buttons yet. Why: review can be checked before anything can be sent. **As built:** the ready list is here without reason boxes or its button; the drafts and sent panels show only their empty messages; no polling, progress or `ReasonChange`. These `TaxFilingPageTests` wait: the Prepare-blocked and not-ready tests (commit 18), out-of-date File (19), rejected shown once, view-only, Discard reason and actions by row (20, 22, 26). `TaxFilingHost` gains its filing, code-prompt and toast parts in 18. `ManagementPortal.spec.ts` link lists gained "1099 Filing".
18. **Prepare returns from the page.** `PrepareSection`, `FilingProgress`, recent-code gate, dirty guard. Why: matches commit 15. **As built:** `TaxFilingPageActionTests` covers Prepare only; 19, 22 and 26 add their actions back to it (the full theories are in the code section). The test helper `TaxFilingHost.Filing` is `FilingResult`, because `Filing` is also the test namespace. A spec that writes mock filing data must use `useMockLock`.
19. **Check, discard and file drafts from the page.** `DraftsSection`, `FileConfirmModal`. Why: matches commits 14 and 16. **As built:** `TaxFiling.spec.ts` and the errors spec are in. Still to add to `TaxFiling.spec.ts`: filed rows after File (20), Home link (20), back link from the tax record (21), phone layout and the follow-up year flow (20, 22, 26).
20. **Follow sent returns on the page and Home.** `FiledReturnsTable` without mail or corrected buttons, `TaxFilingWaitingWork`. Why: results and what needs attention. **As built:** `ManagementPortalPolicyTests` lists the new waiting work source. Commits 22 and 26 put their buttons back in `FiledReturnsTable` and their expected values in `Sent_ShouldOfferActionsByRow`.
21. **Return to Filing from the tax record.** `BowlerTaxRecord` back link. Why: fixing a blocked bowler should lead back.

**Run the sandbox test here if the date is close.**

**Consent, mail and after filing**

22. **Order a mailed copy.** `MailOrderer`, `OrderMailedCopy`, the **Mail a copy** button. Add its route, command stand-in and endpoint type to `TaxFilingAuthorizationTests`. Why: the manual path before the automatic one. **As built:** also adds the "never resent by the website" cases to `ApiServicesTaxReportingClientTests` (the client already disables unsafe retries), and the mailed-copy route to `mfa-permission.md`.
23. **Poll for online access consent.** `PollConsent`, its registration. Why: mail is ordered only for those who have not consented.
24. **Mail those who have not consented.** `OrderRequiredMail`, its registration, the scheduling left out of commit 16. Why: the January 25 rule; **must be deployed before 2027-01-25.**
25. **Check filed returns against earnings.** `CheckFiledEarnings`, its registration. Why: flags a return that needs correcting.
26. **Mark a return corrected.** `MarkTaxReturnCorrected` and its button. Add its route, command stand-in and endpoint type to `TaxFilingAuthorizationTests`. Why: clears the flag.

**Docs**

27. **Document 1099 filing.** `docs/help/1099-filing.md`, the screenshot spec and images, `management-portal.md` help and architecture lines. Why: staff use this once a year and need the full guide.

**Follow-up, not in this work:** turn on TIN tokenization once TaxBandits explains the 404 (fill `TaxBandits:TinPublicKey`; no code change).

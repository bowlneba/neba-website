# ADR-0012: QuestPDF for Printed Reports

## Status

Proposed

## Context

The Tournament Portal (#305) is where staff run one tournament, and over several releases it takes over setup, check-in, lanes, scores, finals and closing out from the management software. Its first reports replace the Tournament Director's Excel workbook, and more will follow. Several of those first reports are printed or sent as files to someone outside the website:

- The lineage statement goes to the bowling center with its payment (#316).
- The prize and award list (#317), the tournament financial report (#318) and the cut sheet and bracket (#320) go to bowlers and to USBC.
- The USBC wrap-up attaches the prize list (#319).

Each one is saved as a tournament artifact (#313), so everyone gets the same copy and staff can find it later. That means the API must make the file, not the browser's print dialog. A page printed from a browser changes with the browser, the paper size and the screen layout, and it cannot be stored.

[QuestPDF](https://www.questpdf.com) builds PDFs in C# with a fluent layout API. It needs no browser, no HTML-to-PDF step and no external service, and it runs in the Linux containers the API deploys to (ADR-0001).

### License

QuestPDF is not MIT licensed. Its Community license is free for organizations with annual gross revenue under USD 1,000,000, with no key, watermark or network call. NEBA qualifies on revenue. We do not rely on the charitable category: the license excludes organizations that mainly serve their members' interests, and NEBA may count as one. If NEBA's revenue ever passes the limit, the license allows 90 days to buy a paid license.

## Decision

Use **QuestPDF** for every report the website prints or saves as a file.

- The API makes the PDFs, in `Neba.Api`. The website server and client do not reference QuestPDF.
- Set `QuestPDF.Settings.License = LicenseType.Community` once at startup.
- One document class per report. It takes the report's query DTO and lays it out; it runs no queries and holds no business rules. Totals and cuts are worked out before the document sees them, so the screen and the PDF show the same numbers.
- Pages are US Letter, portrait unless a report needs landscape (the bracket).
- Fonts ship with the app and are registered with `FontManager`. The containers have no system fonts we can count on, so `UseSystemFonts` stays off.
- Every report shows the same header (NEBA logo, tournament, center, dates) and footer (page number, when it was made).
- Optional sections are options on the print request, not separate reports. Example: the lineage statement always shows games by squad on screen and prints them only when asked (#316).

### Where we do not use it

- **Pages people read on the website.** Those stay Blazor pages. The PDF is for printing and for sending.
- **Files staff upload** to a tournament artifact. Those are stored as uploaded.
- **Emails.** Those keep using HTML (`docs/learnings/backend.md`).

## Consequences

### Positive

- The center, bowlers and USBC get the same file, made from the same data, every time.
- Reports can be stored as tournament artifacts and made again after a correction.
- Layout lives in C# next to the data, with no HTML-to-PDF step and no headless browser in the container.

### Negative

- The license is source-available, not open source. Someone must check NEBA's eligibility if its revenue or legal status changes.
- Each report's layout is written twice: a Blazor page for the screen and a document class for the PDF.
- QuestPDF ships native libraries for each platform. A change of container base image must keep them working.

### Mitigation

- A test makes each report's PDF from a fixed DTO, so a broken layout or missing font fails the build.
- The document classes take the same DTOs as the pages, so the two views cannot show different numbers.

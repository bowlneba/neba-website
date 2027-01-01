# Champions page: search by bowler name

Add a search box to `/history/champions` that filters both views (By Titles, By Year) by bowler name, so a visitor can find a champion without scanning the whole list. GitHub issue #413, milestone v1.5.0, base branch `release/v1.5.0`.

## Implementing this plan

**Read first**, in order: this section, "Decisions locked in during scoping" (with its Flow), "Commit plan". Then read only the sections your commit needs (map below). Do not read the whole file: it is about 800 lines.

**If two parts disagree:** decisions, then "Not yet verified", then the code drafts, then issue #413. The repo wins over the plan on a name that does not match; fix the plan when you find one.

**State of the drafts:** the script and its Jest tests passed (10 of 10) on 2027-01-01. The Razor, CSS, bUnit and Playwright code has never been built or run. The Razor blocks show only the changed lines; `...` stands for existing markup that stays.

**Setup:** if `node_modules` is missing, run `npm ci`. Never `npm install`: it rewrites the lock file wrongly on macOS. If Playwright reports a missing browser, run `npx playwright install`.

**For each commit:**

1. Read its entry under "Commit plan" and the sections in the map.
2. Make the changes yourself.
3. Build and run only that commit's tests. Show failures, not whole logs.
   - Build: `dotnet build tests/Neba.Website.Tests`
   - bUnit: `dotnet test --project tests/Neba.Website.Tests --filter-namespace "Neba.Website.Tests.History.Champions"`
   - Jest: `npx jest History/Champions`
   - Playwright (commit 5): `npm run test:e2e -- tests/e2e/Champions.spec.ts`. It reuses any server already on ports 5200 and 5151, so first check that none is running from another worktree.
4. Fix failures. Update this plan if the code drifted.
5. Stage files by name, commit with the subject and the `Co-Authored-By` line, and tick the box below.

After commit 5, run `npm test`, `dotnet test --project tests/Neba.Website.Tests` and the Champions Playwright spec once more.

**Do not:**

- Spawn subagents.
- Change the API, contracts, database or e2e mock data.
- Filter in C# instead of the script.
- Let the script rewrite text Blazor renders; it writes only into its own empty slots.
- Add permissions, a help page or a new route.
- Push or open a PR unless asked.

No data checks, secrets, licences or deploy steps are needed, so `docs/go-live/v1.5.0.md` does not change. The PR targets `release/v1.5.0`; say in its description that Jest and Playwright cover the filtering, not bUnit alone as issue #413 asks.

### Commit to section map

All section names are under "Phase 2: UI".

| Commit | Sections |
|---|---|
| 1 | None: commit the plan and mockups as they are |
| 2 | "`TitleCountView.razor`": only the `ToQuantity` call in the tier count, without the `data-champ-*` spans. "Tests", bUnit: the "1 bowler" test |
| 3 | "Script"; "Tests", Jest |
| 4 | "`TitleCountView.razor`", "`YearView.razor`", "Styles" (the `TitleCountView` and `YearView` blocks); "Tests", bUnit: the marker tests |
| 5 | "`Champions.razor`", "Styles" (the `Champions` block); "Tests", bUnit `ChampionsPageTests.cs` and Playwright; "Not yet verified" |

### Mockups

[Option 1](mockups/champions-name-search/option-1.html) is chosen; use it for commit 5's layout and check commit 4 and 5 against how it behaves. Option 2 was rejected.

### Progress

- [x] 1. Add the Champions name search plan
- [x] 2. Say "1 bowler" in Champions tier headings
- [ ] 3. Add the Champions name search script
- [ ] 4. Mark the Champions lists for name search
- [ ] 5. Add name search to the Champions page

## Decisions locked in during scoping

Confirmed 2027-01-01.

- **UI only.** The page already loads all champions and titles. No API, contract or database change.
- **Public page, no permission or role.** Not high-stakes, so no performance or security targets.
- **Filtering runs in a colocated script**, as on the two Hall of Fame pages, not in C#. No server trip per keystroke, and the open or closed state held in C# is left alone. *Supersedes* the issue's "bUnit tests cover filtering": Jest covers the filter rules, bUnit the markup the script reads, Playwright the behaviour in a browser.
- **Accents are ignored** ("jose" finds "José"), as on the Hall of Fame pages.
- **Sections with matches stay open during a search.** Section headers, Expand All and Collapse All do nothing until the box is cleared. Clearing restores the earlier open or closed state.
- The search text stays when switching views. The hero totals do not change.
- **Layout: mockup Option 1**, the search box in the toolbar row.
- **Year counts are for the names shown**, so co-champions on a matching row count. The status line counts matching champions only.
- Fix: tier headings say "1 bowlers"; use `ToQuantity`.

### Flow

1. The page loads with a labelled "Search by name" box in the toolbar, disabled while loading or while an error shows.
2. Typing filters both views. By Titles shows only matching bowlers and hides empty title-count groups and tiers. By Year shows only events with a matching champion (all co-champions stay) and hides empty years. Counts reflect what is shown.
3. With no match, a "No champions found" message shows.
4. Clicking a bowler opens the title history window as now.
5. Clearing the box restores the full list.

## Phase 1: API

No work. `GET /tournaments/champions` already returns every champion's name, and `GET /bowlers/{id}/titles` serves the title history window.

## Phase 2: UI

Paths are under `src/Neba.Website.Server/History/Champions/` unless given. Use [Option 1](mockups/champions-name-search/option-1.html) for layout.

### Script

New `Champions.razor.js`:

```js
import { normalize } from '../../HallOfFame/HallOfFame.razor.js';

const HEADS = '.tier-head, .year-head';
const instances = new WeakMap();

/** Reads the names once, so typing does not re-normalize them on every keystroke. */
export function buildIndex(root) {
    const entry = (el) => ({ el, name: normalize(el.dataset.name) });

    return {
        cards: [...root.querySelectorAll('[data-champ-item]')].map(entry),
        rows: [...root.querySelectorAll('[data-champ-row]')].map((row) => ({
            row,
            champions: [...row.querySelectorAll('[data-champ-name]')].map(entry),
        })),
    };
}

/** Fills a slot the page leaves empty, for example "2 bowlers". The slot's data-champ-shown names the word. */
function writeCount(slot, count) {
    const word = slot.dataset.champShown;
    const number = document.createElement(word === 'bowler' ? 'span' : 'b');
    number.textContent = String(count);
    slot.replaceChildren(number, ` ${count === 1 ? word : `${word}s`}`);
}

/** Writes only hidden, disabled, aria-disabled, classes and the slots the script owns, never text Blazor renders. */
export function applyFilter(root, search, index = buildIndex(root)) {
    const term = normalize(search);
    const searching = term !== '';
    root.classList.toggle('is-searching', searching);

    let shown = 0;
    index.cards.forEach(({ el, name }) => {
        el.hidden = !name.includes(term);
        if (!el.hidden) {
            shown += 1;
        }
    });

    // Tiers and count groups. Empty ones hide only during a search.
    root.querySelectorAll('[data-champ-group]').forEach((group) => {
        const count = group.querySelectorAll('[data-champ-item]:not([hidden])').length;
        group.hidden = searching && count === 0;

        const slot = group.querySelector(':scope > * > * > [data-champ-shown]');
        if (!slot) {
            return;
        }

        if (searching) {
            writeCount(slot, count);
        } else {
            slot.replaceChildren();
        }
    });

    index.rows.forEach(({ row, champions }) => {
        row.hidden = !champions.some((champion) => champion.name.includes(term));
    });

    // A shown row keeps its co-champions, and they count toward the year's champions.
    root.querySelectorAll('[data-champ-year]').forEach((year) => {
        const rows = [...year.querySelectorAll('[data-champ-row]:not([hidden])')];
        year.hidden = searching && rows.length === 0;

        const ids = rows.flatMap((row) => [...row.querySelectorAll('[data-champ-name]')].map((c) => c.dataset.bowlerId));
        const counts = { event: rows.length, champion: new Set(ids).size };

        year.querySelectorAll('[data-champ-shown]').forEach((slot) => {
            if (searching) {
                writeCount(slot, counts[slot.dataset.champShown]);
            } else {
                slot.replaceChildren();
            }
        });
    });

    const status = root.querySelector('[data-champ-status]');
    if (status) {
        const none = searching && shown === 0;
        status.classList.toggle('champ-status--empty', none);

        if (none) {
            status.textContent = 'No champions found.';
        } else {
            status.textContent = searching ? `Showing ${shown} of ${index.cards.length} champions` : '';
        }
    }

    root.querySelectorAll('.toolbar-btn').forEach((button) => {
        button.disabled = searching;
    });

    root.querySelectorAll(HEADS).forEach((head) => {
        if (searching) {
            head.setAttribute('aria-disabled', 'true');
        } else {
            head.removeAttribute('aria-disabled');
        }
    });
}

export function initialize(root) {
    if (!root || instances.has(root)) {
        return;
    }

    const input = root.querySelector('[data-champ-search]');
    if (!input) {
        return;
    }

    const index = buildIndex(root);
    const onInput = () => applyFilter(root, input.value, index);

    // Blazor listens on the document, so stopping the event here keeps a header from toggling during a search.
    const blockHead = (event) => {
        if (!root.classList.contains('is-searching') || !event.target.closest(HEADS)) {
            return;
        }

        if (event.type === 'keydown') {
            if (event.key !== 'Enter' && event.key !== ' ') {
                return;
            }

            event.preventDefault();
        }

        event.stopPropagation();
    };

    input.addEventListener('input', onInput);
    root.addEventListener('click', blockHead);
    root.addEventListener('keydown', blockHead);

    instances.set(root, () => {
        input.removeEventListener('input', onInput);
        root.removeEventListener('click', blockHead);
        root.removeEventListener('keydown', blockHead);
    });

    applyFilter(root, input.value, index);
}

export function dispose(root) {
    instances.get(root)?.();
    instances.delete(root);
}
```

### `Champions.razor`

Add to the directives:

```razor
@implements IAsyncDisposable
@inject ILogger<Champions> Logger
```

Give the page element a reference, and put the box between the view buttons and the spacer:

```razor
<div class="page" @ref="_page">
    ...
        </div> @* .segmented *@
        <div class="champ-search">
            <span class="msym" aria-hidden="true">search</span>
            <input type="search"
                   placeholder="Search by name"
                   aria-label="Search champions by name"
                   autocomplete="off"
                   disabled="@(!_searchReady || _busy)"
                   data-champ-search />
        </div>
        <div class="toolbar-spacer"></div>
```

Move `aria-live` from the view container to a status line:

```razor
        <p class="champ-status" role="status" aria-live="polite" data-champ-status></p>
        <div id="champions-view-container">
```

In `@code`, replace `_spaceKeyGuardAttached` and `OnAfterRenderAsync`, and add disposal:

```csharp
private ElementReference _page;
private IJSObjectReference? _searchModule;
private bool _attachAttempted;
private bool _searchReady;

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    // The lists exist only once the data has loaded. One attempt: a later render must not try again.
    if (_attachAttempted || _busy)
    {
        return;
    }

    _attachAttempted = true;

    try
    {
        var guard = await JSInterop.InvokeAsync<IJSObjectReference>("import", "./js/RoleButtonSpaceGuard.js");
        await guard.InvokeVoidAsync("guardSpaceKey", "champions-view-container");

        _searchModule = await JSInterop.InvokeAsync<IJSObjectReference>("import", "./History/Champions/Champions.razor.js");
        await _searchModule.InvokeVoidAsync("initialize", _page);

        _searchReady = true;
        StateHasChanged();
    }
    catch (Exception ex) when (ex is JSException or JSDisconnectedException)
    {
        Logger.LogWarning(ex, "[Champions] The page scripts could not be attached.");
    }
}

public async ValueTask DisposeAsync()
{
    if (_searchModule is null)
    {
        return;
    }

    try
    {
        await _searchModule.InvokeVoidAsync("dispose", _page);
        await _searchModule.DisposeAsync();
    }
    catch (JSDisconnectedException ex)
    {
        Logger.LogInformation(ex, "[Champions] Script cleanup skipped because the circuit disconnected.");
    }
}
```

### `TitleCountView.razor`

Apply to all three tiers (`elite`, `mid`, `std`). Each count keeps Blazor's text in `data-champ-total` and gets an empty `data-champ-shown` slot for the script.

```razor
<div class="@TierSectionClass("elite")" data-tier="elite" data-champ-group>
    ...
        <span class="tier-head__count">
            <span data-champ-total>@("bowler".ToQuantity(GetEliteBowlers().Count, formatProvider: DisplayCulture.English))</span>
            <span data-champ-shown="bowler"></span>
        </span>
    ...
            <div class="count-group" @key="@group.Count" data-champ-group>
                ...
                    <span class="count-group__tally">
                        <span data-champ-total>@("bowler".ToQuantity(group.Bowlers.Count, formatProvider: DisplayCulture.English))</span>
                        <span data-champ-shown="bowler"></span>
                    </span>
                ...
                        <button class="bowler-card"
                                @key="@bowler.BowlerId"
                                data-champ-item
                                data-name="@bowler.BowlerName"
                                @onclick="@(() => OnBowlerSelected.InvokeAsync(bowler))">
```

### `YearView.razor`

```razor
<div class="@YearSectionClass(year.Year)" @key="@year.Year" data-champ-year>
    ...
        <span class="year-head__meta">
            <span>
                <span data-champ-total><b>@eventRows.Count</b> @("event".ToQuantity(eventRows.Count, ShowQuantityAs.None))</span>
                <span data-champ-shown="event"></span>
            </span>
            <span>
                <span data-champ-total><b>@champCount</b> @("champion".ToQuantity(champCount, ShowQuantityAs.None))</span>
                <span data-champ-shown="champion"></span>
            </span>
        </span>
    ...
                    <tr @key="@row.TournamentId" data-champ-row>
                    ...
                                <a class="champ-link"
                                   @key="@champion.BowlerId"
                                   data-champ-name
                                   data-name="@champion.BowlerName"
                                   data-bowler-id="@champion.BowlerId"
                                   href="javascript:void(0)"
```

### Styles

Append to `Champions.razor.css`:

```css
/* Name search */
.champ-search {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    width: 18rem;
    padding: 0 0.9rem;
    background: #fff;
    border: 1px solid var(--neba-gray-300);
    border-radius: var(--radius-md);
}

.champ-search .msym {
    color: var(--neba-gray-500);
    font-size: 1.2rem;
}

.champ-search input {
    flex: 1;
    min-width: 0;
    padding: 0.5rem 0;
    border: 0;
    outline: 0;
    background: transparent;
    font: inherit;
    font-size: 1rem; /* under 16px, iOS zooms the page on focus */
    color: var(--t-ink);
}

.champ-search:focus-within {
    outline: 3px solid var(--neba-blue-700);
    outline-offset: 2px;
}

.champ-status {
    margin: -0.75rem 0 1rem;
    font-size: 0.85rem;
    color: var(--neba-gray-600);
}

.champ-status:empty {
    margin: 0;
}

.champ-status--empty {
    margin: 0;
    padding: 2.5rem 0;
    text-align: center;
    font-size: 1rem;
}

@media (max-width: 760px) {
    .champ-search {
        order: 3;
        width: 100%;
    }
}
```

Append to `TitleCountView.razor.css`:

```css
/* Name search: Champions.razor.js sets is-searching and hidden */
.is-searching .tier-section.is-collapsed .tier-body { display: block; }
.is-searching .tier-head { cursor: default; }
.is-searching .tier-head__chevron { visibility: hidden; }
.is-searching [data-champ-total] { display: none; }
.bowler-card[hidden] { display: none; }
```

Append to `YearView.razor.css` (after the phone media query, so the row rule wins):

```css
/* Name search: Champions.razor.js sets is-searching and hidden */
.is-searching .year-section.is-collapsed .year-body { display: block; }
.is-searching .year-head { cursor: default; }
.is-searching .year-head__chevron { visibility: hidden; }
.is-searching [data-champ-total] { display: none; }
.year-table tbody tr[hidden] { display: none; }
```

### Tests

**Jest**, new `Champions.razor.tests.js`:

```js
import { describe, test, expect, beforeEach } from '@jest/globals';
import { applyFilter, initialize, dispose } from './Champions.razor.js';

const card = (name) => `<button data-champ-item data-name="${name}">${name}</button>`;
const link = (id, name) => `<a data-champ-name data-bowler-id="${id}" data-name="${name}">${name}</a>`;
const slot = (word) => `<span data-champ-shown="${word}"></span>`;

function render() {
    document.body.innerHTML = `
        <div id="root">
            <input data-champ-search type="search">
            <button class="toolbar-btn">Expand All</button>
            <p data-champ-status></p>
            <div id="elite" data-champ-group>
                <div class="tier-head"><span>${slot('bowler')}</span></div>
                <div><div id="g21" data-champ-group><div><span>${slot('bowler')}</span></div><div>${card('José Marchetti')}</div></div></div>
            </div>
            <div id="std" data-champ-group>
                <div class="tier-head"><span>${slot('bowler')}</span></div>
                <div><div data-champ-group><div><span>${slot('bowler')}</span></div><div>${card('Dana Pelletier')}${card('Lee Fontaine')}</div></div></div>
            </div>
            <div id="y2026" data-champ-year>
                <div class="year-head">${slot('event')}${slot('champion')}</div>
                <table><tbody>
                    <tr id="doubles" data-champ-row><td>${link('1', 'José Marchetti')}${link('3', 'Lee Fontaine')}</td></tr>
                    <tr id="singles" data-champ-row><td>${link('2', 'Dana Pelletier')}</td></tr>
                </tbody></table>
            </div>
            <div id="y2025" data-champ-year>
                <div class="year-head">${slot('event')}${slot('champion')}</div>
                <table><tbody><tr data-champ-row><td>${link('2', 'Dana Pelletier')}</td></tr></tbody></table>
            </div>
        </div>`;
    return document.getElementById('root');
}

const $ = (selector) => document.querySelector(selector);
const text = (selector) => $(selector).textContent.trim();

describe('Champions name search', () => {
    let root;

    beforeEach(() => {
        root = render();
    });

    test.each(['jose', 'JOSÉ', 'che', 'josé mar'])('matches part of a name, ignoring case and accents: %s', (term) => {
        applyFilter(root, term);

        expect($('[data-name="José Marchetti"]').hidden).toBe(false);
        expect($('[data-name="Dana Pelletier"]').hidden).toBe(true);
    });

    test('hides empty groups, tiers, rows and years', () => {
        applyFilter(root, 'jose');

        expect($('#std').hidden).toBe(true);
        expect($('#singles').hidden).toBe(true);
        expect($('#y2025').hidden).toBe(true);
    });

    test('keeps co-champions on a matching row and counts them', () => {
        applyFilter(root, 'jose');

        expect($('#doubles').hidden).toBe(false);
        expect(text('#y2026 [data-champ-shown="event"]')).toBe('1 event');
        expect(text('#y2026 [data-champ-shown="champion"]')).toBe('2 champions');
    });

    test('writes bowler counts and the status line', () => {
        applyFilter(root, 'jose');

        expect(text('#elite .tier-head [data-champ-shown]')).toBe('1 bowler');
        expect(text('#g21 [data-champ-shown]')).toBe('1 bowler');
        expect(text('[data-champ-status]')).toBe('Showing 1 of 3 champions');
    });

    test('says when nothing matches', () => {
        applyFilter(root, 'zzz');

        expect(text('[data-champ-status]')).toBe('No champions found.');
    });

    test('restores everything when the box is cleared', () => {
        applyFilter(root, 'jose');
        applyFilter(root, '');

        expect(document.querySelectorAll('[hidden]')).toHaveLength(0);
        expect(root.classList.contains('is-searching')).toBe(false);
        expect($('.toolbar-btn').disabled).toBe(false);
        expect(text('#y2026 [data-champ-shown="event"]')).toBe('');
        expect(text('[data-champ-status]')).toBe('');
    });

    test('blocks headers and toolbar buttons only during a search, and stops after dispose', () => {
        let clicks = 0;
        const onClick = () => { clicks += 1; };
        document.addEventListener('click', onClick);
        initialize(root);
        const input = $('[data-champ-search]');

        $('.tier-head').click();
        input.value = 'jose';
        input.dispatchEvent(new Event('input'));
        $('.tier-head').click();

        expect(clicks).toBe(1);
        expect($('.toolbar-btn').disabled).toBe(true);
        expect($('.tier-head').getAttribute('aria-disabled')).toBe('true');

        dispose(root);
        $('.tier-head').click();

        expect(clicks).toBe(2);
        document.removeEventListener('click', onClick);
    });
});
```

**bUnit**, `tests/Neba.Website.Tests/History/Champions/`.

`ChampionsPageTests.cs`: register the logger in the constructor, rename `Render_ShouldMarkLoadedContentAriaLivePolite_WhenLoaded` to `Render_ShouldMarkSearchStatusAriaLivePolite_WhenLoaded` (DisplayName "Should announce search results through a live status line", assert `cut.Find("[data-champ-status][aria-live='polite']")`), and add:

```csharp
_ctx.Services.AddSingleton<ILogger<ChampionsPage>>(NullLogger<ChampionsPage>.Instance);
```

```csharp
[Fact(DisplayName = "Should keep the search box disabled while loading")]
public void Render_ShouldDisableSearchBox_WhenLoading()
{
    // Arrange
    var pending = new TaskCompletionSource<ErrorOr<(IReadOnlyCollection<BowlerTitleSummaryViewModel>, IReadOnlyCollection<TitlesByYearViewModel>)>>();
    RegisterService(new FakeChampionsService(pending.Task));

    // Act
    var cut = _ctx.Render<ChampionsPage>();

    // Assert
    cut.Find("input[aria-label='Search champions by name']").HasAttribute("disabled").ShouldBeTrue();
}

[Fact(DisplayName = "Should attach the search script and enable the box once data has loaded")]
public void Render_ShouldEnableSearchBox_WhenLoaded()
{
    // Arrange
    var module = _ctx.JSInterop.SetupModule("./History/Champions/Champions.razor.js");
    IReadOnlyCollection<BowlerTitleSummaryViewModel> summaries = [BowlerTitleSummaryViewModelFactory.Create()];
    IReadOnlyCollection<TitlesByYearViewModel> years = [];
    RegisterService(new FakeChampionsService(Task.FromResult<ErrorOr<(IReadOnlyCollection<BowlerTitleSummaryViewModel>, IReadOnlyCollection<TitlesByYearViewModel>)>>((summaries, years))));

    // Act
    var cut = _ctx.Render<ChampionsPage>();

    // Assert
    cut.WaitForAssertion(() => cut.Find("[data-champ-search]").HasAttribute("disabled").ShouldBeFalse());
    module.VerifyInvoke("initialize");
}
```

`TitleCountViewTests.cs`:

```csharp
[Fact(DisplayName = "Should mark each bowler card with the name the search reads")]
public void Render_ShouldMarkCardWithName()
{
    // Arrange
    var bowler = BowlerTitleSummaryViewModelFactory.Create(bowlerName: "Std Bowler", titleCount: 5);

    // Act
    var cut = Render([bowler]);

    // Assert
    cut.Find("[data-champ-item]").GetAttribute("data-name").ShouldBe("Std Bowler");
}

[Fact(DisplayName = "Should say '1 bowler' in a tier heading with one bowler")]
public void Render_ShouldUseSingularTierCount_WhenTierHasOneBowler()
{
    // Arrange
    var bowler = BowlerTitleSummaryViewModelFactory.Create(titleCount: 5);

    // Act
    var cut = Render([bowler]);

    // Assert
    cut.Find("[data-tier=\"std\"] .tier-head__count").TextContent.Trim().ShouldBe("1 bowler");
}
```

`YearViewTests.cs`:

```csharp
[Fact(DisplayName = "Should mark rows and champion links with what the search reads")]
public void Render_ShouldMarkRowsAndChampionLinks()
{
    // Arrange
    var title = BowlerTitleViewModelFactory.Create(bowlerName: "Jane Smith");
    var year = TitlesByYearViewModelFactory.Create(year: 2024, titles: [title]);

    // Act
    var cut = Render([year], []);

    // Assert
    var link = cut.Find("[data-champ-year] [data-champ-row] [data-champ-name]");
    link.GetAttribute("data-name").ShouldBe("Jane Smith");
    link.GetAttribute("data-bowler-id").ShouldBe(title.BowlerId);
}
```

**Playwright**, append to `tests/e2e/Champions.spec.ts`. The mock has two bowlers with two titles each, so only the `std` tier matches. No mock change.

```ts
test.describe('Champions page — Name Search', () => {
  test.use({ viewport: { width: 1280, height: 900 } });

  test.beforeEach(async ({ page }) => {
    await page.goto('/history/champions');
    await expect(page.getByLabel('Search champions by name')).toBeEnabled();
  });

  test('filters By Titles as the visitor types', async ({ page }) => {
    await page.getByLabel('Search champions by name').pressSequentially('rival');

    await expect(page.locator('.bowler-card:visible')).toHaveCount(1);
    await expect(page.locator('.tier-section:visible')).toHaveCount(1);
    await expect(page.getByRole('status').filter({ hasText: 'Showing 1 of 2 champions' })).toBeVisible();
  });

  test('keeps the text in By Year, with co-champions and matching counts', async ({ page }) => {
    await page.getByLabel('Search champions by name').pressSequentially('rival');
    await page.click('button:has-text("By Year")');

    const year2024 = page.locator('.year-section').filter({ has: page.locator('.year-head__title', { hasText: '2024' }) });
    await expect(year2024.locator('tbody tr:visible')).toHaveCount(1);
    await expect(year2024.locator('.champ-link:visible')).toHaveCount(2);
    await expect(year2024.locator('.year-head__meta')).toContainText('1 event');
    await expect(year2024.locator('.year-head__meta')).toContainText('2 champions');
  });

  test('says when nothing matches', async ({ page }) => {
    await page.getByLabel('Search champions by name').pressSequentially('zzz');

    await expect(page.getByText('No champions found.')).toBeVisible();
    await expect(page.locator('.bowler-card:visible')).toHaveCount(0);
  });

  test('opens a collapsed section for a match and restores it on clear', async ({ page }) => {
    const std = page.locator('.tier-section[data-tier="std"]');
    await std.locator('.tier-head').click();
    await expect(std).toHaveClass(/is-collapsed/);

    await page.getByLabel('Search champions by name').pressSequentially('rival');
    await expect(std.locator('.bowler-card:visible')).toHaveCount(1);
    await expect(page.getByRole('button', { name: 'Expand All' })).toBeDisabled();
    await std.locator('.tier-head').click({ force: true });
    await std.locator('.tier-head').press('Enter');

    await page.getByLabel('Search champions by name').fill('');

    await expect(std).toHaveClass(/is-collapsed/);
    await expect(page.getByRole('button', { name: 'Expand All' })).toBeEnabled();
  });
});

test.describe('Champions page — Name Search on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('hides rows that do not match in By Year', async ({ page }) => {
    await page.goto('/history/champions');
    await expect(page.getByLabel('Search champions by name')).toBeEnabled();
    await page.click('button:has-text("By Year")');

    await page.getByLabel('Search champions by name').pressSequentially('leader');

    await expect(page.locator('.year-table tbody tr:visible')).toHaveCount(2);
    await expect(page.locator('.year-section:visible')).toHaveCount(1);
  });
});
```

### Not yet verified

The script and its Jest tests ran on 2027-01-01 from a scratch copy: 10 of 10 pass. The Razor, CSS, bUnit and Playwright code has not been built or run.

- That `stopPropagation` on the page element keeps Blazor's header handlers from firing. The Playwright collapse test in commit 5 proves it. If it fails, block in the capture phase on `window` instead, or have the Razor handlers return early while a search is on, and update this plan.
- That bUnit resolves `ILogger<Champions>` and `VerifyInvoke` matches the module call as written. Commit 5's bUnit run shows it.
- That `normalize` imports from the Hall of Fame script in the running app, as it does for `HallOfFamePoints.razor.js`. Commit 5's Playwright run shows it.

### Mockups

Static files with invented bowlers; search, view switching and collapsing work. Open them from the repo, since they load the site's stylesheets by relative path.

- **Chosen:** [Option 1](mockups/champions-name-search/option-1.html): search box in the toolbar row, between the view buttons and Expand/Collapse All (drops to its own line on phones).
- [Option 2](mockups/champions-name-search/option-2.html): larger full-width search box on its own row above the view buttons.

## Commit plan

In this order. Each commit builds and passes its own tests. End each message with `Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>`.

1. **Add the Champions name search plan**
   - `docs/plans/champions-name-search.md`, `docs/plans/mockups/champions-name-search/`
   - Records the decisions and the design before the code.

2. **Say "1 bowler" in Champions tier headings**
   - `src/Neba.Website.Server/History/Champions/TitleCountView.razor` (the three tier counts), `tests/Neba.Website.Tests/History/Champions/TitleCountViewTests.cs` (`Render_ShouldUseSingularTierCount_WhenTierHasOneBowler`)
   - A fix that stands alone.

3. **Add the Champions name search script**
   - `src/Neba.Website.Server/History/Champions/Champions.razor.js`, `src/Neba.Website.Server/History/Champions/Champions.razor.tests.js`
   - Lands with its tests before anything loads it.

4. **Mark the Champions lists for name search**
   - `src/Neba.Website.Server/History/Champions/TitleCountView.razor`, `YearView.razor` (markers and count slots), `TitleCountView.razor.css`, `YearView.razor.css`
   - `tests/Neba.Website.Tests/History/Champions/TitleCountViewTests.cs`, `YearViewTests.cs` (marker tests)
   - Gives the script what it reads. Nothing changes on screen.

5. **Add name search to the Champions page**
   - `src/Neba.Website.Server/History/Champions/Champions.razor`, `Champions.razor.css`
   - `tests/Neba.Website.Tests/History/Champions/ChampionsPageTests.cs`, `tests/e2e/Champions.spec.ts`
   - Turns the search on, with the browser tests that prove it.

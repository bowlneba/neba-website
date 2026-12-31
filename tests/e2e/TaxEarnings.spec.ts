import { test, expect, type Locator, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_TAX_CURRENT_YEAR, MOCK_TAX_FIRST_UNDER, MOCK_TAX_LAST_AT_OR_OVER, MOCK_TAX_NEXT_YEAR,
  MOCK_TAX_READINESS_FAILS_YEAR, MOCK_TAX_READY_YEAR, MOCK_TAX_SCHOLARSHIP_EARNER,
  MOCK_TAX_SCHOLARSHIP_REFUSAL, MOCK_TAX_SCHOLARSHIP_REFUSED_EARNER, MOCK_TAX_SECOND_EARNER, MOCK_TAX_SLOW_READINESS_MS,
  MOCK_TAX_SLOW_READINESS_YEAR, MOCK_TAX_TOP_EARNER, MOCK_TAX_TOP_EARNER_TOURNAMENT, mockTaxSeriesName,
} from './mock-api/mock-api-server';

// The list failure is in TaxEarningsErrors.spec.ts and Home's line in ManagementPortalHome.spec.ts. Wording, plurals,
// money and ordinals are checked in bUnit. Nothing here changes mock state: every year's data is fixed.
const EARNINGS_PAGE = '/management/tax/earnings';
const NO_THRESHOLD_YEAR = 2030;

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
}

async function open(page: Page, search = ''): Promise<void> {
  await gotoInteractive(page, `${EARNINGS_PAGE}${search}`);
  await page.waitForSelector('table.neba-data-table tbody tr');
}

const query = (page: Page) => Object.fromEntries(new URL(page.url()).searchParams);
const description = (page: Page) => page.locator('.page-head p');
const yearPicker = (page: Page) => page.getByRole('combobox', { name: 'Tax year' });
const filter = (page: Page) => page.getByRole('combobox', { name: 'Show' });
const earnings = (page: Page) => page.getByRole('region', { name: 'Earnings' });
const table = (page: Page) => earnings(page).getByRole('table');
const bowlerButtons = (page: Page) => table(page).getByRole('button');
const bowler = (page: Page, name: string) => table(page).getByRole('button', { name });
const pager = (page: Page) => page.getByRole('navigation', { name: 'Earnings pages' });
// The pill's name starts "Readiness: " (screen-reader text); while loading it is "Readiness is loading".
const readinessPill = (page: Page) => page.getByRole('button', { name: /^Readiness(: | did not load)/ });
const readinessLoading = (page: Page) => page.getByRole('button', { name: 'Readiness is loading' });
const thresholdLine = (page: Page) => table(page).getByRole('row', { name: /Bowlers above this line are at or over it/ });

async function controlled(page: Page, button: Locator): Promise<Locator> {
  const id = await button.getAttribute('aria-controls');
  expect(id).toBeTruthy();
  return page.locator(`[id="${id}"]`);
}

test.describe('Earnings', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test('opens on the current year with its summary, table and readiness, and leaves the address alone', async ({ page }) => {
    await open(page);

    await expect(yearPicker(page)).toHaveValue(String(MOCK_TAX_CURRENT_YEAR));
    await expect(description(page)).toContainText('$2,000.00');
    await expect(bowlerButtons(page).first()).toHaveAccessibleName(`Show what ${MOCK_TAX_TOP_EARNER} was paid`);
    await expect(table(page).getByRole('link').first()).toHaveText(MOCK_TAX_TOP_EARNER);
    await expect(readinessPill(page)).toContainText('Not ready');
    expect(new URL(page.url()).search).toBe('');
  });

  test('the readiness pill opens and closes the named checks', async ({ page }) => {
    await open(page);
    const pill = readinessPill(page);
    await expect(pill).toHaveAttribute('aria-expanded', 'false');
    const panel = await controlled(page, pill);
    await expect(panel).toBeHidden();

    await pill.click();

    await expect(pill).toHaveAttribute('aria-expanded', 'true');
    await expect(panel).toBeVisible();
    for (const subject of ['Holiday Doubles', mockTaxSeriesName(MOCK_TAX_CURRENT_YEAR), 'Fall Doubles']) {
      await expect(panel).toContainText(subject);
    }
    await expect(panel).toContainText('This tournament is not finished.');
    await expect(panel).toContainText('marked stale'); // the warning
    await expect(panel).toContainText('Readiness only matters when you file.');

    await pill.click();
    await expect(pill).toHaveAttribute('aria-expanded', 'false');
    await expect(panel).toBeHidden();
  });

  test('the red line sits between the last bowler at or over the threshold and the first under it', async ({ page }) => {
    await open(page);
    const line = thresholdLine(page);

    await expect(line).toBeVisible();
    await expect(line).toHaveCount(1);
    await expect(line).toContainText('$2,000.00');
    await expect(line.locator('xpath=preceding-sibling::tr[1]')).toContainText(MOCK_TAX_LAST_AT_OR_OVER);
    await expect(line.locator('xpath=following-sibling::tr[1]')).toContainText(MOCK_TAX_FIRST_UNDER);
  });

  test('the red line shows on neither another filter nor a page wholly under the threshold', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&page=2`);
    await expect(thresholdLine(page)).toHaveCount(0);

    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&filter=atOrOver`);
    await expect(thresholdLine(page)).toHaveCount(0);
  });

  test('a year and filter in the address open that view', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_READY_YEAR}&filter=atOrOver`);

    await expect(yearPicker(page)).toHaveValue(String(MOCK_TAX_READY_YEAR));
    await expect(filter(page)).toHaveValue('atOrOver');
    await expect(description(page)).toContainText('$600.00');
    await expect(bowlerButtons(page)).toHaveCount(4);
    await expect(readinessPill(page)).toHaveAccessibleName('Readiness: Ready');
  });

  test('the filter and the pager write the address', async ({ page }) => {
    await open(page);

    await filter(page).selectOption('atOrOverNoSsn');
    await expect.poll(() => query(page)).toEqual({ year: '2026', filter: 'atOrOverNoSsn' });
    await expect(bowlerButtons(page)).toHaveCount(3);

    await filter(page).selectOption('all');
    await expect.poll(() => query(page)).toEqual({ year: '2026' });

    await pager(page).getByRole('link', { name: 'Next' }).click();
    await expect.poll(() => query(page)).toEqual({ year: '2026', page: '2' });
    await expect(pager(page)).toContainText('26–30 of 30');
  });

  test('a year change goes back to page 1', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&page=2`);

    await yearPicker(page).selectOption(String(MOCK_TAX_NEXT_YEAR));

    await expect.poll(() => query(page)).toEqual({ year: String(MOCK_TAX_NEXT_YEAR) });
    await expect(earnings(page)).toContainText(`No bowler has earnings in ${MOCK_TAX_NEXT_YEAR} yet.`);
  });

  test('a row opens its sources by click and by Enter, and several stay open', async ({ page }) => {
    await open(page);
    const first = bowler(page, MOCK_TAX_TOP_EARNER);
    await expect(first).toHaveAttribute('aria-expanded', 'false');

    await first.click();

    await expect(first).toHaveAttribute('aria-expanded', 'true');
    const sources = await controlled(page, first);
    await expect(sources).toContainText(MOCK_TAX_TOP_EARNER_TOURNAMENT);
    await expect(sources).toContainText(mockTaxSeriesName(MOCK_TAX_CURRENT_YEAR));
    await expect(sources).toContainText('high side cut');

    const second = bowler(page, MOCK_TAX_SECOND_EARNER);
    await second.focus();
    await page.keyboard.press('Enter');

    await expect(second).toHaveAttribute('aria-expanded', 'true');
    await expect(await controlled(page, second)).toBeVisible();
    await expect(first).toHaveAttribute('aria-expanded', 'true');

    await first.click();
    await expect(first).toHaveAttribute('aria-expanded', 'false');
    await expect(sources).toBeHidden();
  });

  test('the table shows while readiness is still loading', async ({ page }) => {
    // The mock holds this year's readiness for 3 s; the list must not wait for it.
    await open(page, `?year=${MOCK_TAX_SLOW_READINESS_YEAR}`);

    await expect(readinessLoading(page)).toBeVisible();
    await expect(readinessPill(page)).toBeVisible({ timeout: MOCK_TAX_SLOW_READINESS_MS + 5_000 });
  });

  test('a readiness failure leaves the list in place', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_READINESS_FAILS_YEAR}`);
    const pill = readinessPill(page);

    await expect(pill).toContainText('Readiness did not load');
    await expect(bowlerButtons(page)).toHaveCount(3);

    await pill.click();
    await expect((await controlled(page, pill)).getByRole('button', { name: 'Try again' })).toBeVisible();
  });

  test('a year with no threshold says so and draws no line', async ({ page }) => {
    await gotoInteractive(page, `${EARNINGS_PAGE}?year=${NO_THRESHOLD_YEAR}`);

    await expect(description(page)).toContainText('No threshold set');
    await expect(earnings(page)).toContainText(`No bowler has earnings in ${NO_THRESHOLD_YEAR} yet.`);
    await expect(readinessPill(page)).toContainText('Not ready');
    await expect(thresholdLine(page)).toHaveCount(0);
  });
});

test.describe('Earnings on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await open(page);
  });

  test('the name opens the sources, and a tap on the row shows its other columns', async ({ page }) => {
    // neba-data-table.js applies the phone layout a frame after the table renders.
    await expect(table(page)).toHaveAttribute('data-compact', 'expandable');
    const name = bowler(page, MOCK_TAX_TOP_EARNER);
    const row = table(page).getByRole('row').filter({ has: page.getByRole('button', { name: MOCK_TAX_TOP_EARNER }) });

    await name.click();

    await expect(name).toHaveAttribute('aria-expanded', 'true');
    await expect(await controlled(page, name)).toBeVisible();
    await expect(row).toHaveAttribute('aria-expanded', 'false'); // the script leaves button clicks alone

    await row.getByRole('cell').nth(1).click();

    await expect(row).toHaveAttribute('aria-expanded', 'true');
    await expect(row.getByRole('cell').nth(4)).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

test.describe('Earnings scholarship marks', () => {
  const ticks = (page: Page) => page.getByRole('checkbox', { name: /^Scholarship \(SMART\)/ });
  const save = (page: Page) => page.getByRole('button', { name: 'Save', exact: true });
  const prompt = (page: Page) => page.locator('.neba-modal-backdrop').filter({ hasText: 'Discard unsaved changes?' });

  async function openBowler(page: Page, name: string, permissions = 'Tax.ViewReadiness,Tax.File'): Promise<void> {
    await page.request.post(`/__test/login?permissions=${permissions}`);
    await open(page, `?year=${MOCK_TAX_READY_YEAR}`);
    await bowler(page, name).click();
    await expect(page.locator('tr.earn-detail .srcs').first()).toBeVisible();
  }

  test('a tick is saved and leaves nothing to save', async ({ page }) => {
    await openBowler(page, MOCK_TAX_SCHOLARSHIP_EARNER);
    await ticks(page).first().check();

    await save(page).click();

    await expect(save(page)).toBeHidden();
  });

  test('a refused save says why and keeps the tick', async ({ page }) => {
    await openBowler(page, MOCK_TAX_SCHOLARSHIP_REFUSED_EARNER);
    await ticks(page).first().check();

    await save(page).click();

    await expect(page.getByText(MOCK_TAX_SCHOLARSHIP_REFUSAL)).toBeVisible();
    await expect(ticks(page).first()).toBeChecked();
    await expect(save(page)).toBeVisible();
  });

  test('leaving with an unsaved tick asks first', async ({ page }) => {
    await openBowler(page, MOCK_TAX_SCHOLARSHIP_EARNER);
    await ticks(page).first().check();

    await table(page).getByRole('link').first().click();

    await expect(prompt(page)).toBeVisible();
    await prompt(page).getByRole('button', { name: 'Stay' }).click();
    await expect(ticks(page).first()).toBeChecked();
  });

  test('without Tax.File there is nothing to tick', async ({ page }) => {
    await openBowler(page, MOCK_TAX_SCHOLARSHIP_EARNER, 'Tax.ViewReadiness');

    await expect(ticks(page)).toHaveCount(0);
  });
});

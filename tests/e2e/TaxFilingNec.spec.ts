import { test, expect, type Page } from '@playwright/test';
import { enterCode, filingPage, panel, resetFiling, rowOf, signInToFile, stage } from './fixtures/tax-filing';
import {
  MOCK_FILING_EMPTY_YEAR, MOCK_FILING_NEC_BLOCKED_YEAR, MOCK_FILING_NEC_YEAR, MOCK_FILING_YEAR, mockTaxEarnerName,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';
const NEC = '1099-nec' as const;
const CLEAN = mockTaxEarnerName(0)!;
const CORRECTION = mockTaxEarnerName(6)!;

// The same lock name as TaxFiling.spec.ts: both sign in the one two-factor user and share the filing mock.
useMockLock('tax-filing');

const formPicker = (page: Page) => page.getByRole('combobox', { name: 'Form', exact: true });

async function viewer(page: Page, year: number, form?: typeof NEC): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
  await page.goto(filingPage(year, form));
}

test.describe('1099 Filing: 1099-NEC', () => {
  test('the form select opens MISC by default, switches to NEC and keeps the year, and back drops the form', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}&form=misc`);
    await viewer(page, MOCK_FILING_YEAR);
    await expect(formPicker(page)).toHaveValue('1099-misc');

    await formPicker(page).selectOption(NEC);
    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}&form=1099-nec$`));
    await expect(page.getByText(`No pay at or over the threshold for ${MOCK_FILING_YEAR}. See Pay.`)).toBeVisible();

    await formPicker(page).selectOption('1099-misc');
    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}$`));
  });

  test('a ready NEC year shows a Pay column, the weekend-rolled deadline and the correction wording', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_YEAR, 'nec');
    await viewer(page, MOCK_FILING_NEC_YEAR, NEC);

    await expect(panel(page).getByRole('columnheader', { name: 'Pay' })).toBeVisible();
    await expect(rowOf(page, CLEAN)).toContainText('$2,500.00');
    // Jan 31, 2016 is a Sunday, so the IRS deadline moves to Monday, Feb 1.
    await expect(page.locator('ol.dates b')).toHaveText(['Jan 25, 2016', 'Jan 31, 2016, 10:00 AM EST', 'Feb 1, 2016']);

    await stage(page, 'Follow up').click();
    await expect(rowOf(page, CORRECTION)).toContainText('Correct in TaxBandits: pay changed to $2,900.00');
  });

  test('prepare and file the 1099-NEC returns', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_YEAR, 'nec');
    await signInToFile(page, info, filingPage(MOCK_FILING_NEC_YEAR, NEC));
    await expect(stage(page, 'Prepare')).toHaveAttribute('aria-selected', 'true');

    await page.getByRole('button', { name: 'Prepare 2 returns' }).click();
    await enterCode(page);
    await expect(page.getByRole('status').filter({ hasText: '2 prepared.' })).toBeVisible({ timeout: 15_000 });
    await expect(stage(page, 'Check and file')).toHaveAttribute('aria-selected', 'true');

    await page.getByRole('button', { name: 'File 2 returns' }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('1099-NEC');
    await dialog.getByRole('textbox').fill('2');
    await dialog.getByRole('button', { name: 'File 2 returns' }).click();

    await expect(page.getByRole('status').filter({ hasText: '2 filed.' })).toBeVisible({ timeout: 15_000 });
    await stage(page, 'Follow up').click();
    await expect(rowOf(page, CLEAN)).toContainText('Filed');
  });

  test('a year whose pay is not complete says so, links to Pay and keeps Prepare off', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_BLOCKED_YEAR, 'nec');
    await signInToFile(page, info, filingPage(MOCK_FILING_NEC_BLOCKED_YEAR, NEC));

    await expect(page.getByText(`Pay for ${MOCK_FILING_NEC_BLOCKED_YEAR} is not marked complete.`)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Prepare 1 return' })).toHaveAttribute('aria-disabled', 'true');
    await expect(page.locator('.blockable-reason')).toContainText('Pay is not marked complete.');

    await page.locator(`.tf a[href="/management/tax/pay?year=${MOCK_FILING_NEC_BLOCKED_YEAR}"]`).click();
    await expect(page).toHaveURL(new RegExp(`/management/tax/pay\\?year=${MOCK_FILING_NEC_BLOCKED_YEAR}$`));
  });

  test('a year with nobody at the threshold says so and links to Pay', async ({ page }) => {
    await viewer(page, MOCK_FILING_EMPTY_YEAR, NEC);

    await expect(page.getByText(`No pay at or over the threshold for ${MOCK_FILING_EMPTY_YEAR}. See Pay.`)).toBeVisible();
    await expect(page.locator(`.tf a[href="/management/tax/pay?year=${MOCK_FILING_EMPTY_YEAR}"]`)).toBeVisible();
  });
});

test.describe('1099 Filing: 1099-NEC from Home', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}&form=nec`);
  });

  test('Home links an NEC year with returns that need attention, with the form in the address', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/counts?year=${MOCK_FILING_YEAR}&form=nec&rejected=1`);
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await page.goto('/management');

    await page.getByRole('link', { name: new RegExp(`1099-NEC return for ${MOCK_FILING_YEAR} needs attention`) }).click();

    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}&form=1099-nec$`));
  });
});

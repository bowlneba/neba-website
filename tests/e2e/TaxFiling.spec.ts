import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  enterCode, filingPage, panel, resetFiling, reveal, rowOf, signInToFile, stage,
} from './fixtures/tax-filing';
import {
  MOCK_FILING_BLOCKED, MOCK_FILING_CHANGED, MOCK_FILING_CLEAN, MOCK_FILING_EMPTY_YEAR, MOCK_FILING_FILED,
  MOCK_FILING_FOLLOW_UP_YEAR, MOCK_FILING_LEFT_OUT,
  MOCK_FILING_NEEDS_REASON, MOCK_FILING_STALE, MOCK_FILING_YEAR,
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

    await expect(menu.getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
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

import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { enterPassword, resetTwoFactorUser, twoFactorUser } from '../fixtures/two-factor-sign-in';
import { MOCK_TAX_CURRENT_YEAR } from '../mock-api/mock-api-server';
import { MOCK_TWO_FACTOR_APP_CODE } from '../mock-api/mock-two-factor';

/**
 * Generates the screenshots embedded in docs/help/tin-matching.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'tin-matching');
const EARNINGS_PAGE = '/management/tax/earnings';
// A list bowler whose check failed, so the record offers every kind of action.
const FAILED_RECORD = `${EARNINGS_PAGE}/tax-record/01JX0000000000000000050002`;

const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });

async function openAs(page: Page, url: string): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness,Tax.VerifyTin');
  await gotoInteractive(page, url);
}

async function shot(page: Page, name: string): Promise<void> {
  // Finishes CSS transitions first, so a dialog is not captured while it fades in.
  await page.screenshot({ path: path.join(outDir, `${name}.png`), animations: 'disabled' });
}

test.describe('tin-matching help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('record', async ({ page }) => {
    await openAs(page, FAILED_RECORD);
    await expect(page.getByRole('region', { name: 'What you can do' })).toBeVisible();
    await shot(page, 'record');
  });

  test('mark as verified', async ({ page }) => {
    await openAs(page, FAILED_RECORD);
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Checked against a signed W-9.');
    await expect(page.getByLabel(/^Reason/)).toHaveValue('Checked against a signed W-9.');
    await shot(page, 'mark-as-verified');
  });

  test('check all', async ({ page }) => {
    await openAs(page, `${EARNINGS_PAGE}?year=${MOCK_TAX_CURRENT_YEAR}`);
    await page.getByRole('region', { name: 'Unverified bowlers' }).getByRole('button', { name: /^Check / }).click();
    await expect(page.getByText(/will be sent to TaxBandits/)).toBeVisible();
    await shot(page, 'check-all');
  });

  test('differs from the Software', async ({ page }) => {
    await openAs(page, `${EARNINGS_PAGE}?year=${MOCK_TAX_CURRENT_YEAR}&filter=differs`);
    await expect(page.getByRole('region', { name: 'Differs from the Software' }).locator('tbody tr').first()).toBeVisible();
    await shot(page, 'differences');
  });

  // __test/login sets no token, so the code prompt needs a real sign-in.
  test('two-factor code', async ({ page }, info) => {
    const user = twoFactorUser('tin', info);
    await resetTwoFactorUser(page, user.userId);
    await page.goto(`/account/login?ReturnUrl=${encodeURIComponent(FAILED_RECORD)}`);
    await enterPassword(page, user.email);
    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
    await page.getByLabel('Code from your app').press('Enter');
    await page.waitForURL(`**${FAILED_RECORD}`);
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Checked against a signed W-9.');
    await button(page, 'Mark as verified').click();
    await expect(page.getByRole('dialog')).toBeVisible();
    await shot(page, 'two-factor-code');
  });
});

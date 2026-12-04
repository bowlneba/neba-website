import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { MOCK_CENTER_OPEN } from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/verify-bowling-center-address.md. Every name and address is made up by
 * the mock API, and nothing is saved.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'verify-bowling-center-address');
const CENTERS_PAGE = '/management/bowling-centers';

const shot = (page: Page, name: string) => page.screenshot({ path: path.join(outDir, `${name}.png`) });

test.describe('verify-bowling-center-address help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.VerifyAddress');
  });

  test('grid', async ({ page }) => {
    await gotoInteractive(page, CENTERS_PAGE);
    await expect(page.getByRole('link', { name: 'Birchwood Lanes' })).toBeVisible();
    await shot(page, 'grid');
  });

  test('record and matches', async ({ page }) => {
    await gotoInteractive(page, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`);
    await expect(page.locator('.record-address')).toBeVisible();
    await shot(page, 'record');

    await page.getByRole('button', { name: 'Check address' }).click();
    await page.getByRole('button', { name: 'Look up' }).click();
    await page.getByRole('radio').first().check();
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();
    await shot(page, 'matches');
  });

  test('phone', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await gotoInteractive(page, CENTERS_PAGE);
    const row = page.locator('tbody tr').filter({ hasText: 'Harbor Bowl' });
    await row.locator('td').nth(1).click();
    await expect(row.locator('td').nth(3)).toBeVisible();
    await shot(page, 'phone');
  });
});

import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import {
  MOCK_TAX_CURRENT_YEAR, MOCK_TAX_READY_YEAR, MOCK_TAX_SCHOLARSHIP_EARNER, MOCK_TAX_TOP_EARNER,
} from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/1099-earnings.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', '1099-earnings');
const EARNINGS_PAGE = '/management/tax/earnings';

async function open(page: Page): Promise<void> {
  await gotoInteractive(page, `${EARNINGS_PAGE}?year=${MOCK_TAX_CURRENT_YEAR}`);
  await page.waitForSelector('table.neba-data-table tbody tr');
}

test.describe('1099-earnings help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
  });

  test('earnings list', async ({ page }) => {
    await open(page);
    await expect(page.getByRole('region', { name: 'Earnings' }).getByRole('button', { name: MOCK_TAX_TOP_EARNER })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'list.png') });
  });

  test('readiness panel', async ({ page }) => {
    await open(page);
    await page.getByRole('button', { name: /^Readiness(: | did not load)/ }).click();
    await expect(page.getByRole('region', { name: 'Readiness' })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'readiness.png') });
  });

  test('bowler sources', async ({ page }) => {
    await open(page);
    await page.getByRole('region', { name: 'Earnings' }).getByRole('button', { name: MOCK_TAX_TOP_EARNER }).click();
    await expect(page.locator('tr.earn-detail .srcs').first()).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'sources.png') });
  });

  test('scholarship tick', async ({ page }) => {
    await page.setViewportSize({ width: 1200, height: 860 });
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness,Tax.File');
    await gotoInteractive(page, `${EARNINGS_PAGE}?year=${MOCK_TAX_READY_YEAR}`);
    await page.getByRole('region', { name: 'Earnings' })
      .getByRole('button', { name: MOCK_TAX_SCHOLARSHIP_EARNER }).click();
    await page.getByRole('checkbox', { name: /^Scholarship \(SMART\)/ }).first().check();
    await expect(page.getByRole('button', { name: 'Save', exact: true })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'scholarship.png') });
  });
});

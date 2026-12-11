import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { MOCK_MEMBERSHIP_NOT_RENEWED, mockNonRenewalName } from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/membership-dashboard.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'membership-dashboard');
const DASHBOARD = '/management/membership';

async function openDashboard(page: Page): Promise<void> {
  await gotoInteractive(page, DASHBOARD);
  await expect(page.getByRole('region', { name: 'Members' }).locator('.apexcharts-canvas')).toBeVisible();
  await expect(page.getByRole('link', { name: `All ${MOCK_MEMBERSHIP_NOT_RENEWED} not renewed` })).toBeVisible();
  // The lines draw themselves in; wait so the picture shows them whole.
  const line = page.getByRole('region', { name: 'Members' }).locator('.apexcharts-line-series path').first();
  let previous = '';
  await expect
    .poll(async () => {
      const current = (await line.getAttribute('d')) ?? '';
      const settled = current !== '' && current === previous;
      previous = current;
      return settled;
    })
    .toBe(true);
}

test.describe('membership-dashboard help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Memberships.View');
  });

  test('dashboard', async ({ page }) => {
    // Tall enough for every panel: a full-page shot would cut the sidebar off.
    await page.setViewportSize({ width: 1200, height: 980 });
    await openDashboard(page);
    await page.screenshot({ path: path.join(outDir, 'dashboard.png') });
  });

  test('not renewed list', async ({ page }) => {
    await gotoInteractive(page, `${DASHBOARD}/not-renewed`);
    await expect(page.getByText(mockNonRenewalName(0))).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'not-renewed.png') });
  });
});

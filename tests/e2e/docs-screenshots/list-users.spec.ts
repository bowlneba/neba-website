import { test, expect } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/list-users.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * This page has no mutating action of its own (viewing/filtering only), so the whole
 * script is safe to re-run against the same mock data.
 */

const outDir = path.join('docs', 'help', 'images', 'list-users');

test.describe.configure({ mode: 'serial' });

test.describe('list-users help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.ResetUserPassword,System.CreateUser,System.EditUser');
  });

  test('portal menu + users table + filtered table', async ({ page }) => {
    await gotoInteractive(page, '/management/users');
    await page.waitForSelector('.neba-table');

    await page.getByRole('navigation', { name: 'Management' }).screenshot({ path: path.join(outDir, 'portal-menu.png') });

    await page.screenshot({ path: path.join(outDir, 'users-table.png'), fullPage: true });

    await page.getByRole('searchbox', { name: 'Search by email or role' }).fill('webmaster');

    // Searching round-trips over SignalR (@bind:after on a Blazor Server page), so the table
    // doesn't update synchronously with the fill() call above — wait for the filtered row count
    // before capturing, or the screenshot can catch the pre-filter table mid-round-trip.
    await expect(page.locator('.neba-table tbody tr')).toHaveCount(1);

    await page.screenshot({ path: path.join(outDir, 'users-filtered.png'), fullPage: true });
  });
});

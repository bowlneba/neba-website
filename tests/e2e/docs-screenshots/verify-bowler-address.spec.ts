import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import {
  MOCK_ADDRESS_NONE_BOWLER_ID, MOCK_ADDRESS_STALE_PENDING_BOWLER_ID, MOCK_ADDRESS_VIEW_BOWLER_ID,
} from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/verify-bowler-address.md. Every name and address is made up by the
 * mock API, and nothing is saved.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'verify-bowler-address');

// Most mock bowlers are named for the browser tests. This search leaves the ones with ordinary names.
async function openBowler(page: Page, id: string): Promise<void> {
  await gotoInteractive(page, `/management/bowlers/addresses?filter=all&bowler=${id}`);
  await page.getByRole('searchbox', { name: 'Search by name' }).pressSequentially('w');
  await expect(page.locator('a.list-row').filter({ hasText: 'Filler' })).toHaveCount(0);
  await expect(page.locator('a.list-row[aria-current]')).toBeVisible();
}

const shot = (page: Page, name: string) => page.screenshot({ path: path.join(outDir, `${name}.png`) });

test.describe('verify-bowler-address help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses');
  });

  test('list, bowler and matches', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_VIEW_BOWLER_ID);
    await expect(page.locator('#bowler-street')).toHaveValue('12 Main St');
    await shot(page, 'list-and-bowler');

    await page.getByRole('button', { name: 'Look up' }).click();
    await page.getByRole('radio').first().check();
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();
    await shot(page, 'matches');
  });

  test('keep what I typed', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_NONE_BOWLER_ID);
    await expect(page.locator('#bowler-street')).toBeVisible();
    await page.locator('#bowler-street').fill('7 Dirt Track Rd');
    await page.locator('#bowler-city').fill('Woburn');
    await page.locator('#bowler-region').selectOption('MA');
    await page.getByRole('button', { name: 'Look up' }).click();
    await page.getByRole('radio', { name: /Keep what I typed/ }).check();
    await page.getByRole('checkbox', { name: /can't be verified/ }).check();
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();
    await shot(page, 'keep-typed');
  });

  test('send that did not run', async ({ page }) => {
    await gotoInteractive(page, `/management/bowlers/addresses?filter=all&bowler=${MOCK_ADDRESS_STALE_PENDING_BOWLER_ID}`);
    await page.getByRole('searchbox', { name: 'Search by name' }).pressSequentially('Stale, Stevie');
    await expect(page.locator('a.list-row')).toHaveCount(1);
    await expect(page.getByText('The send did not run.')).toBeVisible();
    await shot(page, 'not-sent');
  });

  test('phone', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await openBowler(page, MOCK_ADDRESS_VIEW_BOWLER_ID);
    await expect(page.locator('#bowler-street')).toBeVisible();
    await shot(page, 'phone');
  });
});

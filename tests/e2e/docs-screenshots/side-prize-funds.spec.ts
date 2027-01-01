import { test, expect } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { mockSideFundTournament } from '../mock-api/mock-side-prizes';

/**
 * Generates the screenshots embedded in docs/help/side-prize-funds.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const dir = path.join('docs', 'help', 'images', 'side-prize-funds');
const MOCK_API = 'http://localhost:5151';

test.use({ viewport: { width: 1200, height: 900 } });

test('side prize funds help screenshots', async ({ page }) => {
  const id = mockSideFundTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/side-prizes/reset?id=${id}`);
  await page.request.post('/__test/login?permissions=Tournaments.ManageSideFunds');

  await gotoInteractive(page, `/tournaments/${id}/portal/side-prize-funds/new`);
  await expect(page.getByRole('heading', { name: 'Add fund', level: 1 })).toBeVisible();

  // A change reaches the server when the field loses focus.
  const enter = async (name: string, value: string) => {
    const field = page.getByRole('spinbutton', { name, exact: true });
    await field.fill(value);
    await field.blur();
  };
  await page.getByRole('textbox', { name: /^Name/ }).fill('Youth Prize Fund');
  await page.getByRole('textbox', { name: /^Name/ }).blur();
  await enter('Oldest', '17');
  await page.getByRole('button', { name: 'Add sponsor' }).click();
  await page.getByRole('combobox', { name: /^Sponsor/ }).click();
  await page.locator('.neba-autocomplete-option').first().click();
  await enter('Amount (required)', '200'); // the sponsor's box
  await enter('NEBA amount', '100');
  await enter('1st place pays', '200');
  await page.getByRole('button', { name: 'Add place' }).click();
  await enter('2nd place pays', '100');
  await expect(page.getByRole('status').filter({ hasText: 'Matches the money.' })).toBeVisible();
  // A full-page picture draws the sticky header wherever the page is scrolled to.
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.screenshot({ path: path.join(dir, 'fund.png'), fullPage: true });

  await page.getByRole('button', { name: 'Save fund' }).click();
  await expect(page.getByRole('row').filter({ hasText: 'Youth Prize Fund' })).toBeVisible();
  // The "saved" message covers the header, so it is closed before the next two pictures.
  await page.locator('.neba-toast-dismiss').click();
  await expect(page.locator('.neba-toast')).toHaveCount(0);
  await page.screenshot({ path: path.join(dir, 'list.png') });

  await page.getByRole('link', { name: 'Choose winners' }).click();
  await expect(page.getByText('Suggested from the final standing.')).toBeVisible();
  await page.screenshot({ path: path.join(dir, 'winners.png'), fullPage: true });
});

test('phone review', async ({ page }) => {
  const id = mockSideFundTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/side-prizes/reset?id=${id}`);
  await page.request.post('/__test/login?permissions=Tournaments.ManageSideFunds');
  await page.setViewportSize({ width: 390, height: 844 });
  const out = '/private/tmp/claude-501/s/937919278449/scratchpad/shots';
  await gotoInteractive(page, `/tournaments/${id}/portal/side-prize-funds/new`);
  await page.getByRole('button', { name: 'Add sponsor' }).click();
  await page.screenshot({ path: `${out}/phone-fund.png`, fullPage: true });
  await page.getByRole('textbox', { name: /^Name/ }).fill('Youth');
  await page.getByRole('textbox', { name: /^Name/ }).blur();
  await page.getByRole('button', { name: /^Remove$/ }).click();
  const enter = async (name: string, value: string) => {
    const field = page.getByRole('spinbutton', { name, exact: true });
    await field.fill(value);
    await field.blur();
  };
  await enter('Oldest', '17');
  await enter('NEBA amount', '100');
  await enter('1st place pays', '100');
  await page.getByRole('button', { name: 'Save fund' }).click();
  await page.getByRole('link', { name: 'Choose winners' }).click();
  await expect(page.getByText('Suggested from the final standing.')).toBeVisible();
  await page.screenshot({ path: `${out}/phone-winners.png`, fullPage: true });
});

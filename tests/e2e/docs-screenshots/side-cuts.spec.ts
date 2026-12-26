import { test, expect } from '@playwright/test';
import path from 'node:path';

import { MOCK_TOURNAMENT_PORTAL_LANES_ID, perProjectTournamentId } from '../mock-api/mock-api-server';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/side-cuts.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * It never saves, so it is safe to run again.
 */

const outDir = path.join('docs', 'help', 'images', 'side-cuts');

test.describe('side-cuts help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('separate and combined side cuts', async ({ page }) => {
    const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, 'chrome');
    await page.request.post('/__test/login?permissions=Tournaments.SetSideCuts');
    await gotoInteractive(page, `/tournaments/${id}/portal/side-cuts`);
    await expect(page.getByRole('button', { name: 'Save side cuts' })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'separate.png'), fullPage: true });

    await page.getByRole('combobox', { name: 'Senior priority', exact: true }).selectOption('2');
    await expect(page.getByRole('spinbutton', { name: 'Ratio for Super Senior and Senior' })).toBeVisible();
    // So the focus ring does not read as a highlight.
    await page.getByRole('combobox', { name: 'Senior priority', exact: true }).blur();
    await page.screenshot({ path: path.join(outDir, 'combined.png'), fullPage: true });
  });
});

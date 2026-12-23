import { test, expect } from '@playwright/test';
import path from 'node:path';

import { MOCK_TOURNAMENT_LANE_PATTERN_ID, perProjectTournamentId } from '../mock-api/mock-api-server';
import { fillDateTimeInput } from '../fixtures/date-input-helpers';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/lane-pattern.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * It saves a pattern on the mock tournament, so it removes any earlier one first.
 */

const outDir = path.join('docs', 'help', 'images', 'lane-pattern');

test.describe('lane-pattern help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('no pattern, a chosen pattern, adding one and a hidden pattern', async ({ page }) => {
    const id = perProjectTournamentId(MOCK_TOURNAMENT_LANE_PATTERN_ID, 'chrome');
    await page.request.delete(`http://localhost:5151/tournaments/${id}/oil-pattern`);
    await page.request.post('/__test/login?permissions=Tournaments.SetLanePattern,OilPatterns.Create');
    await gotoInteractive(page, `/tournaments/${id}/portal/lane-pattern`);
    await expect(page.getByText('No pattern chosen yet')).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'no-pattern.png'), fullPage: true });

    await page.getByRole('button', { name: 'Add new' }).click();
    await expect(page.locator('#new-pattern-name')).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'add-new.png'), fullPage: true });

    await page.getByRole('button', { name: 'Pick existing' }).click();
    await page.locator('#pattern-search').click();
    await page.getByRole('option', { name: 'Typhoon, 40 ft' }).click();
    await expect(page.locator('.pattern:not(.empty) h3')).toHaveText('Typhoon');
    await fillDateTimeInput(page, 'oil-pattern-reveal', '2099-01-15T18:00');
    await page.screenshot({ path: path.join(outDir, 'chosen-pattern.png'), fullPage: true });

    await page.getByRole('button', { name: 'Save pattern' }).click();
    await expect(page.getByText('Hidden from bowlers')).toBeVisible();
    // Loaded again so that the "Pattern Saved" message is not caught half faded.
    await gotoInteractive(page, `/tournaments/${id}/portal/lane-pattern`);
    await expect(page.getByText('Hidden from bowlers')).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'saved-hidden.png'), fullPage: true });
  });
});

import { test, expect } from '@playwright/test';
import path from 'node:path';

import { MOCK_PORTAL_SQUAD_IDS, MOCK_TOURNAMENT_PORTAL_LANES_ID, perProjectTournamentId } from '../mock-api/mock-api-server';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/tournament-scores.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'tournament-scores');
const squadPath = `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, 'chrome')}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/scores`;

test.describe('tournament-scores help screenshots', () => {
  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Scores.View');
  });

  test.describe('on a wide screen', () => {
    test.use({ viewport: { width: 1200, height: 900 } });

    test('a squad', async ({ page }) => {
      await gotoInteractive(page, squadPath);
      await expect(page.getByText('Cut score 1071')).toBeVisible();
      await page.screenshot({ path: path.join(outDir, 'list.png'), fullPage: true });
    });
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 393, height: 852 } });

    test('an opened row', async ({ page }) => {
      await gotoInteractive(page, squadPath);
      const row = page.locator('.neba-data-table tbody tr', { hasText: 'Alex Carter' });
      await row.locator('td.name').click();
      await expect(row.locator('td.total')).toBeVisible();
      await page.screenshot({ path: path.join(outDir, 'games.png'), fullPage: true, animations: 'disabled' });
    });
  });
});

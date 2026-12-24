import { test, expect } from '@playwright/test';
import path from 'node:path';

import { MOCK_PORTAL_SQUAD_IDS, MOCK_TOURNAMENT_PORTAL_LANES_ID, perProjectTournamentId } from '../mock-api/mock-api-server';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/lane-assignments.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'lane-assignments');

test.describe('lane-assignments help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('a squad and a search', async ({ page }) => {
    const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, 'chrome');
    await page.request.post('/__test/login?permissions=Registrations.View');
    await gotoInteractive(page, `/tournaments/${id}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
    await expect(page.getByRole('list', { name: 'Lane pairs' })).toContainText('Jane Doe');
    await expect(page.getByText('Live: changes show here as they happen.')).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'board.png'), fullPage: true });

    const search = page.getByRole('searchbox', { name: 'Find a bowler' });
    await expect(search).toBeVisible();
    await search.pressSequentially('smith');
    await expect(page.getByText('2 bowlers match.')).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'search.png'), fullPage: true });
  });
});

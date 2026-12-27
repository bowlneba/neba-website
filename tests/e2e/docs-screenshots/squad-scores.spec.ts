import { test, expect } from '@playwright/test';
import path from 'node:path';

import { MOCK_TOURNAMENT_SCORES_ID } from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/squad-scores.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'squad-scores');

test.describe('squad-scores help screenshots', () => {
  // A phone's width: most bowlers read this in the center.
  test.use({ viewport: { width: 375, height: 800 } });

  test('the switch, a squad and one bowler', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_ID}`);

    const choice = page.getByRole('group', { name: 'Show' });
    await expect(choice).toBeVisible();
    await choice.screenshot({ path: path.join(outDir, 'switch.png') });

    await choice.getByRole('button', { name: 'Squad scores' }).click();
    const scores = page.locator('.scores');
    await scores.getByRole('button', { name: 'Sat 9 AM' }).click();
    await expect(scores.locator('.scores__summary')).toContainText('7 entries');
    // The sticky site header would be drawn over the top of the picture.
    await scores.screenshot({
      path: path.join(outDir, 'list.png'),
      style: 'header, nav { visibility: hidden !important; }',
    });

    const row = scores.locator('.scores__rows li').first();
    await row.locator('summary').click();
    await expect(row.locator('dl')).toBeVisible();
    await row.screenshot({ path: path.join(outDir, 'games.png') });
  });
});

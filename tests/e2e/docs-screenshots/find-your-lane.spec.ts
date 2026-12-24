import { test, expect, Page } from '@playwright/test';
import path from 'node:path';

import {
  MOCK_TOURNAMENT_LANES_ID,
  MOCK_TOURNAMENT_NO_LANES_ID,
  MOCK_TOURNAMENT_UNREADABLE_LANES_ID,
  perProjectTournamentId,
} from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/find-your-lane.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const MOCK_API = 'http://localhost:5151';
const outDir = path.join('docs', 'help', 'images', 'find-your-lane');

const tournamentId = () => perProjectTournamentId(MOCK_TOURNAMENT_LANES_ID, test.info().project.name);
const section = (page: Page) => page.locator('#lane-assignments');

test.describe.configure({ mode: 'serial' });

test.describe('find-your-lane help screenshots', () => {
  // A phone's width: most bowlers read this in the center, and the help window is that narrow.
  test.use({ viewport: { width: 375, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(`/tournaments/${tournamentId()}/changes`)}`);
    await page.request.post(`${MOCK_API}/__mock/lanes?id=${tournamentId()}&action=reset`);
    await page.goto(`/tournaments/${tournamentId()}`);
    await expect(section(page).locator('.live-status [role="status"]'))
      // A test before this one can leave the server's stream waiting to try again.
      .toHaveText('Live: lane changes show here as they happen.', { timeout: 20_000 });
  });

  test('the lane list, a search and a change', async ({ page }) => {
    await section(page).screenshot({ path: path.join(outDir, 'list.png') });

    await section(page).getByLabel('Find a bowler').pressSequentially('doe');
    await expect(section(page).locator('.lanes__found')).toHaveText('1 bowler matches');
    await section(page).screenshot({ path: path.join(outDir, 'search.png') });

    await page.request.post(`${MOCK_API}/__mock/lanes?id=${tournamentId()}&action=move`);
    await expect(section(page).locator('.live-status [role="status"]')).toHaveText('Updated: lanes 5-6 and 9-10');
    await section(page).screenshot({ path: path.join(outDir, 'updated.png') });
  });

  test('reconnecting', async ({ page }) => {
    const streamPath = `/tournaments/${tournamentId()}/changes`;
    await page.request.post(`${MOCK_API}/__mock/fail?path=${encodeURIComponent(streamPath)}&status=400`);
    await page.request.post(`${MOCK_API}/__mock/lanes?id=${tournamentId()}&action=drop`);

    await expect(section(page).locator('.live-status [role="status"]')).toHaveText('Reconnecting…');
    await section(page).screenshot({ path: path.join(outDir, 'reconnecting.png') });

    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(streamPath)}`);
  });

  test('live updates off', async ({ page }) => {
    // The page says so only after five minutes with no good read, so this test takes that long.
    test.setTimeout(7 * 60_000);
    const paths = ['changes', 'lane-assignments'].map((end) => `/tournaments/${tournamentId()}/${end}`);

    for (const failed of paths) {
      await page.request.post(`${MOCK_API}/__mock/fail?path=${encodeURIComponent(failed)}&status=400`);
    }

    await page.request.post(`${MOCK_API}/__mock/lanes?id=${tournamentId()}&action=drop`);

    await expect(section(page).locator('.live-status [role="status"]'))
      .toHaveText('Live updates are off. Reload the page to see changes.', { timeout: 6 * 60_000 });
    await section(page).screenshot({ path: path.join(outDir, 'off.png') });

    for (const failed of paths) {
      await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(failed)}`);
    }
  });
});

test.describe('find-your-lane help screenshots with no list', () => {
  test.use({ viewport: { width: 375, height: 800 } });

  test('no lanes assigned yet', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_NO_LANES_ID}`);

    await expect(section(page).locator('.lanes__note')).toContainText('No lanes are assigned yet.');
    await section(page).screenshot({ path: path.join(outDir, 'no-lanes.png') });
  });

  test('the list could not be loaded', async ({ page }) => {
    const readPath = `/tournaments/${MOCK_TOURNAMENT_UNREADABLE_LANES_ID}/lane-assignments`;
    await page.request.post(`${MOCK_API}/__mock/fail?path=${encodeURIComponent(readPath)}&status=400`);

    await page.goto(`/tournaments/${MOCK_TOURNAMENT_UNREADABLE_LANES_ID}`);

    await expect(section(page).locator('.lanes__note')).toHaveText('The lane assignments could not be loaded.');
    await section(page).screenshot({ path: path.join(outDir, 'not-loaded.png') });

    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(readPath)}`);
  });
});

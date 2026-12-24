import { test, expect, Page } from '@playwright/test';

import { MOCK_TOURNAMENT_LANES_ID, perProjectTournamentId } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

useMockLock('lane-assignments');

const tournamentId = () => perProjectTournamentId(MOCK_TOURNAMENT_LANES_ID, test.info().project.name);

const changeLanes = (page: Page, action: 'move' | 'drop' | 'reset') =>
  page.request.post(`${MOCK_API}/__mock/lanes?id=${tournamentId()}&action=${action}`);

const section = (page: Page) => page.locator('#lane-assignments');
const status = (page: Page) => section(page).locator('.live-status [role="status"]');
const search = (page: Page) => section(page).getByLabel('Find a bowler');

// The row for one pair of lanes, such as "5-6".
const pair = (page: Page, lanes: string) =>
  section(page).locator('.lane-squad__pair').filter({ has: page.getByRole('heading', { name: `Lanes ${lanes}` }) });

test.describe('Lane assignments on a tournament page', () => {
  test.beforeEach(async ({ page }) => {
    const streamPath = `/tournaments/${tournamentId()}/changes`;
    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(streamPath)}`);
    await changeLanes(page, 'reset');
    await page.request.post(`${MOCK_API}/__mock/reschedule?id=${tournamentId()}`);

    await page.goto(`/tournaments/${tournamentId()}`);
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
    // The reset can reach the page as a change, whose note lasts six seconds.
    await expect(status(page)).toHaveText('Live: lane changes show here as they happen.', { timeout: 10_000 });
  });

  test('shows a lane move with no reload and names the lanes', async ({ page }) => {
    await changeLanes(page, 'move');

    await expect(status(page)).toHaveText('Updated: lanes 5-6 and 9-10');
    await expect(pair(page, '9-10')).toContainText('Jane Doe');
    await expect(pair(page, '5-6')).not.toContainText('Jane Doe');
  });

  test('says nothing about a move that the search hides', async ({ page, context }) => {
    // A second page with no search: once it shows the move, the move has reached the server's open pages.
    const unfiltered = await context.newPage();
    await unfiltered.goto(`/tournaments/${tournamentId()}`);
    await expect(pair(unfiltered, '5-6')).toContainText('Jane Doe');

    await search(page).pressSequentially('smith');
    await expect(section(page).locator('.lanes__found')).toHaveText('1 bowler matches');

    await changeLanes(page, 'move');

    await expect(pair(unfiltered, '9-10')).toContainText('Jane Doe');
    await expect(status(page)).toHaveText('Live: lane changes show here as they happen.');
    await expect(section(page).locator('.lane-squad__name')).toHaveText(['John Smith']);

    await search(page).fill('');

    await expect(pair(page, '9-10')).toContainText('Jane Doe');
  });

  test('keeps the list while reconnecting and returns to live', async ({ page }) => {
    const streamPath = `/tournaments/${tournamentId()}/changes`;
    await page.request.post(`${MOCK_API}/__mock/fail?path=${encodeURIComponent(streamPath)}&status=400`);
    await changeLanes(page, 'drop');

    await expect(status(page)).toHaveText('Reconnecting…');
    await expect(pair(page, '5-6')).toContainText('Jane Doe');

    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(streamPath)}`);

    // The web server tries again every 15 seconds at most.
    await expect(status(page)).toHaveText('Live: lane changes show here as they happen.', { timeout: 20_000 });
  });

  test('goes away when the tournament is truncated', async ({ page }) => {
    await page.request.patch(`${MOCK_API}/tournaments/${tournamentId()}/truncate`);

    await expect(section(page)).toHaveCount(0);
    await expect(page.locator('h1')).toContainText('NEBA Live Lanes Open');
  });

  test('works by keyboard and does not scroll sideways', async ({ page }) => {
    await search(page).focus();
    await page.keyboard.type('doe');
    await expect(section(page).locator('.lane-squad__name')).toHaveText(['Jane Doe']);
    await search(page).fill('');
    await expect(section(page).locator('.lane-squad__name')).toHaveCount(3);

    const firstSquad = section(page).getByRole('button', { name: /9:00 AM/ });
    await firstSquad.focus();
    await page.keyboard.press('Enter');
    await expect(firstSquad).toHaveAttribute('aria-expanded', 'false');
    await page.keyboard.press('Space');
    await expect(firstSquad).toHaveAttribute('aria-expanded', 'true');

    await section(page).getByRole('button', { name: 'Help' }).focus();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('dialog', { name: 'Help' })).toBeVisible();

    // The page is public, so the help pictures must load for someone who is not signed in.
    const pictures = page.getByRole('dialog', { name: 'Help' }).locator('img');
    await expect(pictures).toHaveCount(7);
    for (const picture of await pictures.all()) {
      await picture.scrollIntoViewIfNeeded();
      await expect.poll(() => picture.evaluate((image: HTMLImageElement) => image.naturalWidth)).toBeGreaterThan(0);
    }

    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });
});

import { test, expect, type Page } from '@playwright/test';
import {
  MOCK_TOURNAMENT_STATUS_ACTIONS_ID,
  MOCK_TOURNAMENT_TRUNCATE_ACTIONS_ID,
  perProjectTournamentId,
} from './mock-api/mock-api-server';
import { gotoInteractive } from './blazor';

const MOCK_API = 'http://localhost:5151';
const STATUS = 'Tournaments.ManageTournamentStatus';
const DELETE = 'Tournaments.DeleteTournament';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const zone = (page: Page) => page.getByRole('region', { name: 'Danger zone' });
const button = (page: Page, name: string) => zone(page).getByRole('button', { name });
const confirm = (page: Page) => page.locator('button.confirm-action-modal-confirm');
const toast = (page: Page) => page.locator('.neba-toast');

// Serial: the tests change and fail their own tournaments, one copy for each browser project, which no other file reads.
test.describe('Tournament Portal danger zone', () => {
  test.describe.configure({ mode: 'serial' });

  let statusId: string;
  let truncateId: string;

  test.beforeEach(async ({ page }, testInfo) => {
    statusId = perProjectTournamentId(MOCK_TOURNAMENT_STATUS_ACTIONS_ID, testInfo.project.name);
    truncateId = perProjectTournamentId(MOCK_TOURNAMENT_TRUNCATE_ACTIONS_ID, testInfo.project.name);
    for (const id of [statusId, truncateId]) {
      await page.request.post(`${MOCK_API}/__mock/reschedule?id=${id}`);
    }
  });

  test.afterEach(async ({ page }) => {
    for (const path of [statusId, `${statusId}/truncate`, `${statusId}/cancel`]) {
      await page.request.post(`${MOCK_API}/__mock/reset?path=/tournaments/${path}`);
    }
  });

  test('shows each action only to someone who may do it', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, `/tournaments/${statusId}/portal`);

    await expect(button(page, 'Mark Truncated')).toBeVisible();
    await expect(button(page, 'Cancel Tournament')).toBeVisible();
    await expect(button(page, 'Delete Tournament')).toHaveCount(0);

    await signIn(page, DELETE);
    await gotoInteractive(page, `/tournaments/${statusId}/portal`);

    await expect(button(page, 'Delete Tournament')).toBeVisible();
    await expect(button(page, 'Mark Truncated')).toHaveCount(0);
    await expect(button(page, 'Cancel Tournament')).toHaveCount(0);
  });

  test('never scrolls sideways on a phone', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 700 });
    await signIn(page, STATUS, DELETE);
    await gotoInteractive(page, `/tournaments/${statusId}/portal`);

    await expect(button(page, 'Delete Tournament')).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);
  });

  for (const [action, address, title] of [
    ['Mark Truncated', 'truncate', 'Truncate Failed'],
    ['Cancel Tournament', 'cancel', 'Cancel Failed'],
  ]) {
    test(`says when ${address} fails, and leaves the tournament scheduled`, async ({ page }) => {
      await signIn(page, STATUS);
      await gotoInteractive(page, `/tournaments/${statusId}/portal`);
      await page.request.post(`${MOCK_API}/__mock/fail?path=/tournaments/${statusId}/${address}&status=409`);

      await button(page, action).click();
      await confirm(page).click();

      await expect(toast(page)).toContainText(title);
      await expect(button(page, action)).toBeVisible();
    });
  }

  test('stays on the overview when the delete is refused', async ({ page }) => {
    await signIn(page, DELETE);
    await gotoInteractive(page, `/tournaments/${statusId}/portal`);
    // Set after the page has loaded: the GET and the DELETE share the address.
    await page.request.post(`${MOCK_API}/__mock/fail?path=/tournaments/${statusId}&status=409`);

    await button(page, 'Delete Tournament').click();
    await expect(page.locator('.neba-modal-content')).toContainText('Delete tournament?');
    await confirm(page).click();

    await expect(toast(page)).toContainText('Delete Failed');
    await expect(page).toHaveURL(`/tournaments/${statusId}/portal`);
  });

  test('goes to the schedule after a delete, and says so', async ({ page }) => {
    await signIn(page, DELETE);
    await gotoInteractive(page, `/tournaments/${statusId}/portal`);

    await button(page, 'Delete Tournament').click();
    await confirm(page).click();

    await expect(page).toHaveURL('/tournaments');
    await expect(toast(page)).toContainText('Tournament Deleted');
  });

  for (const [action, done, get] of [
    ['Cancel Tournament', 'Cancelled', () => statusId],
    ['Mark Truncated', 'Truncated', () => truncateId],
  ] as const) {
    test(`shows the tournament as ${done.toLowerCase()} once confirmed, with nothing left to change`, async ({ page }) => {
      await signIn(page, STATUS);
      await gotoInteractive(page, `/tournaments/${get()}/portal`);

      await button(page, action).click();
      await confirm(page).click();

      await expect(toast(page)).toContainText(`Tournament ${done}`);
      await expect(page.locator('.page-head p')).toContainText(`${done}.`);
      await expect(zone(page)).toHaveCount(0);
    });
  }
});

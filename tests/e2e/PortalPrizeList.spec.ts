import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID, MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID, MOCK_PRIZE_LIST_TOURNAMENT_ID,
  mockFailingPrizeListTournament, mockSavingPrizeListTournament,
} from './mock-api/mock-prize-list';

const PERMISSION = 'Tournaments.ManagePrizeList,Tournaments.ViewArtifacts';
const MOCK_API = 'http://localhost:5151';
const PORTAL = `/tournaments/${MOCK_PRIZE_LIST_TOURNAMENT_ID}/portal`;
const PAGE = `${PORTAL}/prize-list`;
const pageFor = (id: string) => `/tournaments/${id}/portal/prize-list`;

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;
const group = (page: Page, name: string) => page.getByRole('group', { name });
const save = (page: Page) => page.getByRole('button', { name: 'Save', exact: true });
const make = (page: Page) => page.getByRole('button', { name: 'Make prize list' });

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

async function open(page: Page, path: string): Promise<void> {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, path);
  await expect(page.getByRole('heading', { name: 'Prize List', level: 1 })).toBeVisible();
}

// The raffle row starts empty, and an empty row stops the save.
const removeRaffleRow = (page: Page) => page.getByRole('button', { name: 'Remove ball 2' }).click();

test('opens from the sidebar with what the scores suggest', async ({ page }) => {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await menu(page).getByRole('link', { name: 'Prize List' }).click();

  await expect(page).toHaveTitle('Prize List - BowlNEBA');
  await expect(page.getByRole('status').filter({ hasText: 'Not saved yet.' })).toBeVisible();
  await expect(group(page, 'High qualifier').getByRole('combobox')).toHaveValue('Dana Ruiz (1,187)');
  await expect(group(page, 'Tournament of Champions entry')).toContainText('Won the Spring Open on April 11');
  await expect(save(page)).toBeEnabled();
  await expect(make(page)).toBeDisabled();
});

test('saves, makes the list, and marks it out of date after a change', async ({ page }) => {
  const id = mockSavingPrizeListTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/prize-list/reset?id=${id}`);
  await open(page, pageFor(id));
  await removeRaffleRow(page);

  await save(page).click();

  await expect(page.getByText('The prize list was saved.')).toBeVisible();
  await expect(save(page)).toBeDisabled();

  await make(page).click();

  await expect(page.getByText('Both copies were saved.')).toBeVisible();
  await expect(page.getByRole('link', { name: /Open the Public list/ })).toBeVisible();
  await expect(page.getByText('Out of date')).toHaveCount(0);

  await page.getByRole('textbox', { name: 'High side cut Total prize' }).fill('60');

  await expect(page.getByText('Out of date: make the list again.').first()).toBeVisible();
  await expect(make(page)).toBeDisabled();
});

test('stops a save while a ball has no bowler', async ({ page }) => {
  await open(page, PAGE);

  await save(page).click();

  await expect(group(page, 'Bowling balls')).toContainText('Choose the bowler for this ball, or remove it.');
  await expect(page.getByText('The prize list was saved.')).toHaveCount(0);
  await expect(page.getByRole('status').filter({ hasText: 'Not saved yet.' })).toBeVisible();
});

test('keeps the input and says so when a save fails', async ({ page }) => {
  const id = mockFailingPrizeListTournament('save', test.info().project.name);
  const api = `/tournaments/${id}/prize-list`;
  await page.request.post(`${MOCK_API}/__mock/prize-list/reset?id=${id}`);
  await open(page, pageFor(id));
  await removeRaffleRow(page);
  await page.request.post(`${MOCK_API}/__mock/fail?path=${api}&status=400`);

  await save(page).click();

  await expect(page.getByRole('alert')).toContainText('Not saved. Try again.');
  await expect(save(page)).toBeEnabled();
  await page.request.post(`${MOCK_API}/__mock/reset?path=${api}`);
});

test('says the last copy is kept when a make fails', async ({ page }) => {
  const id = mockFailingPrizeListTournament('make', test.info().project.name);
  const api = `/tournaments/${id}/prize-list/saved-copies`;
  await page.request.post(`${MOCK_API}/__mock/prize-list/reset?id=${id}`);
  await page.request.post(`${MOCK_API}/__mock/fail?path=${api}&status=400`);
  await open(page, pageFor(id));
  await removeRaffleRow(page);
  await save(page).click();
  await expect(make(page)).toBeEnabled();

  await make(page).click();

  await expect(page.getByRole('alert')).toContainText('The list could not be made. The last copy is kept.');
  await page.request.post(`${MOCK_API}/__mock/reset?path=${api}`);
});

test('says when the list cannot load, and loads it on a second try', async ({ page }) => {
  const id = mockFailingPrizeListTournament('load', test.info().project.name);
  const api = `/tournaments/${id}/prize-list`;
  await page.request.post(`${MOCK_API}/__mock/fail?path=${api}&status=400`);
  await signIn(page, PERMISSION);
  await gotoInteractive(page, pageFor(id));
  await expect(page.getByText('Unable to Load')).toBeVisible();

  await page.request.post(`${MOCK_API}/__mock/reset?path=${api}`);
  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(group(page, 'High qualifier')).toBeVisible();
});

test('asks before leaving unsaved changes', async ({ page }) => {
  await open(page, PAGE);
  await page.getByRole('textbox', { name: 'High side cut Total prize' }).fill('60');
  await expect(save(page)).toBeEnabled();

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await menu(page).getByRole('link', { name: 'Reports' }).or(menu(page).getByRole('link', { name: 'Overview' }))
    .first().click();
  await page.locator('.confirm-action-modal-cancel').click();

  await expect(page).toHaveURL(PAGE);
  await expect(page.getByRole('textbox', { name: 'High side cut Total prize' })).toHaveValue('60');
});

test('shows a doubles tournament its own sections', async ({ page }) => {
  await open(page, pageFor(MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID));

  await expect(group(page, 'High qualifier').getByRole('combobox')).toHaveCount(2);
  await expect(group(page, 'High side cut')).toHaveCount(0);
  await expect(group(page, 'Bowling balls').getByRole('combobox', { name: /Reason/ })).toHaveCount(2);
});

test('says why a tournament is not open for prizes', async ({ page }) => {
  await open(page, pageFor(MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID));

  await expect(page.getByText('Prizes can be entered once the tournament is completed')).toBeVisible();
  await expect(save(page)).toHaveCount(0);
});

test('gives no link and no page to someone without the permission', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await expect(menu(page).getByRole('link', { name: 'Scores' })).toBeVisible();
  await expect(menu(page).getByRole('link', { name: 'Prize List' })).toHaveCount(0);

  await page.goto(PAGE);
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
});

for (const [size, width] of Object.entries({ phone: 390, desktop: 1280 })) {
  test(`fits the screen on a ${size}`, async ({ page }) => {
    await page.setViewportSize({ width, height: 860 });
    await open(page, PAGE);
    await expect(group(page, 'Place prizes')).toBeVisible();

    const sideways = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(sideways).toBe(0);
  });
}

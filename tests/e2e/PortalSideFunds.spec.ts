import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';
import { mockSideFundTournament } from './mock-api/mock-side-prizes';

useMockLock('side-funds');

const MOCK_API = 'http://localhost:5151';
const tournament = () => mockSideFundTournament(test.info().project.name);
const address = () => `/tournaments/${tournament()}/portal/side-prize-funds`;

test.beforeEach(async ({ page }) => {
  await page.request.post(`${MOCK_API}/__mock/side-prizes/reset?id=${tournament()}`);
  await page.request.post('/__test/login?permissions=Tournaments.ManageSideFunds');
});

async function open(page: Page): Promise<void> {
  await gotoInteractive(page, address());
  await expect(page.getByRole('heading', { name: 'Side Prize Funds', level: 1 })).toBeVisible();
}

// A change reaches the server when the field loses focus.
async function enter(page: Page, label: string, value: string): Promise<void> {
  const field = page.getByRole('spinbutton', { name: label });
  await field.fill(value);
  await field.blur();
}

async function addFund(page: Page, pays: string): Promise<void> {
  await page.getByRole('link', { name: 'Add fund' }).click();
  await expect(page.getByRole('heading', { name: 'Add fund', level: 1 })).toBeVisible();
  await page.getByRole('textbox', { name: /^Name/ }).fill('Youth Prize Fund');
  await page.getByRole('textbox', { name: /^Name/ }).blur();
  await enter(page, 'Oldest', '17');
  await enter(page, 'NEBA amount', '100');
  await enter(page, '1st place pays', pays);
}

const saveFund = (page: Page) => page.getByRole('button', { name: 'Save fund' }).click();

test('adds a fund once the places balance, edits it and removes it', async ({ page }) => {
  await open(page);
  await expect(page.getByText('No side prize funds yet.')).toBeVisible();

  await addFund(page, '60');
  await expect(page.getByRole('complementary')).toContainText('Anyone, under 18');
  await saveFund(page);
  await expect(page.getByText('The places must add up to the money before you can save.')).toBeVisible();

  await enter(page, '1st place pays', '100');
  await expect(page.getByRole('status').filter({ hasText: 'Matches the money.' })).toBeVisible();
  await saveFund(page);

  await expect(page).toHaveURL(new RegExp(`${address()}$`));
  await expect(page.getByRole('row').filter({ hasText: 'Youth Prize Fund' })).toContainText('Under 18');

  await page.getByRole('link', { name: 'Youth Prize Fund' }).click();
  await enter(page, 'NEBA amount', '150');
  await enter(page, '1st place pays', '150');
  await saveFund(page);
  await expect(page.getByRole('row').filter({ hasText: 'Youth Prize Fund' })).toContainText('$150');

  await page.getByRole('link', { name: 'Youth Prize Fund' }).click();
  await page.getByRole('button', { name: 'Remove fund' }).click();
  await expect(page.getByText("The fund leaves the tournament's page.")).toBeVisible();
  await page.getByRole('dialog').getByRole('button', { name: 'Remove fund' }).click();
  await expect(page.getByText('No side prize funds yet.')).toBeVisible();
});

test('asks before leaving with unsaved changes', async ({ page }) => {
  await open(page);
  await addFund(page, '100');

  await page.getByRole('link', { name: 'All funds' }).click();

  await expect(page.getByRole('dialog')).toContainText('Discard unsaved changes?');
  await page.getByRole('button', { name: 'Stay' }).click();
  await expect(page.getByRole('textbox', { name: /^Name/ })).toHaveValue('Youth Prize Fund');
});

test('saves the suggested winners and shows them as saved', async ({ page }) => {
  await open(page);
  await addFund(page, '100');
  await saveFund(page);

  await page.getByRole('link', { name: 'Choose winners' }).click();
  await expect(page.getByRole('heading', { name: 'Youth Prize Fund winners', level: 1 })).toBeVisible();
  await expect(page.getByText('Suggested from the final standing.')).toBeVisible();
  await enter(page, 'Alex Sample amount', '80');
  await expect(page.getByRole('status').filter({ hasText: '$20 stays unpaid.' })).toBeVisible();

  await page.getByRole('button', { name: 'Save winners' }).click();
  await expect(page.getByText('The winners were saved.')).toBeVisible();
  await expect(page.getByText('Suggested from the final standing.')).toBeHidden();

  await page.getByRole('link', { name: 'All funds' }).click();
  await expect(page.getByRole('link', { name: '1 saved' })).toBeVisible();
});

test('keeps the input and says so when a save fails', async ({ page }) => {
  const api = `/tournaments/${tournament()}/side-prize-funds`;
  await open(page);
  await addFund(page, '100');
  await page.request.post(`${MOCK_API}/__mock/fail?path=${api}&status=400`);

  await saveFund(page);

  await expect(page.getByRole('alert')).toContainText('Not Saved');
  await expect(page.getByRole('textbox', { name: /^Name/ })).toHaveValue('Youth Prize Fund');
  await page.request.post(`${MOCK_API}/__mock/reset?path=${api}`);
});

test('gives no page to someone without the permission', async ({ page }) => {
  await page.request.post('/__test/login?permissions=Scores.View');

  await page.goto(address());

  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
});

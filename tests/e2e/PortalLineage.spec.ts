import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_LINEAGE_TOURNAMENT_ID, mockFailingLineageTournament, mockWritableLineageTournament,
} from './mock-api/mock-lineage';

const PERMISSION = 'Tournaments.ManageLineage,Tournaments.ViewArtifacts';
const MOCK_API = 'http://localhost:5151';
const PORTAL = `/tournaments/${MOCK_LINEAGE_TOURNAMENT_ID}/portal`;
const PAGE = `${PORTAL}/lineage`;
const pageFor = (id: string) => `/tournaments/${id}/portal/lineage`;

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;
const statement = (page: Page) => page.getByRole('region', { name: 'Lineage statement' });
const line = (page: Page, label: string) =>
  statement(page).getByRole('row').filter({ has: page.getByRole('rowheader', { name: label, exact: true }) })
    .getByRole('cell');
const rate = (page: Page) => page.getByRole('textbox', { name: 'Lineage rate' });
const save = (page: Page) => page.getByRole('button', { name: 'Save amounts' });
const makeOfficial = (page: Page) => page.getByRole('button', { name: 'Make official', exact: true });

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

async function open(page: Page, path: string): Promise<void> {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, path);
  await expect(statement(page)).toBeVisible();
}

test('opens from the sidebar as an estimate', async ({ page }) => {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await menu(page).getByRole('link', { name: 'Lineage' }).click();

  await expect(page).toHaveTitle('Lineage - BowlNEBA');
  await expect(page.getByText('1 squad without all scores, finals not decided.')).toBeVisible();
  await expect(line(page, 'Total games')).toHaveText('710');
  await expect(line(page, 'Total to center')).toHaveText('$2,080.00');
  await expect(page.getByRole('link', { name: 'Print estimate' }))
    .toHaveAttribute('href', `${PAGE}/print?includeSquads=false`);
});

test('saves the rate, then makes the estimate official through the warning', async ({ page }) => {
  const id = mockWritableLineageTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/lineage/reset?id=${id}`);
  await open(page, pageFor(id));
  await expect(makeOfficial(page)).toBeDisabled();
  await expect(page.getByText('Set and save the lineage rate first.')).toBeVisible();

  await rate(page).fill('3.25');
  await save(page).click();

  await expect(page.getByText('The lineage amounts were saved.')).toBeVisible();
  await expect(line(page, 'Total to center')).toHaveText('$2,257.50');

  await makeOfficial(page).click();
  await expect(page.getByText('This statement includes projected games')).toBeVisible();
  await page.getByRole('button', { name: 'Make official anyway' }).click();

  const official = page.getByRole('region', { name: 'Official statement' });
  await expect(official).toContainText('$2,257.50');
  await expect(official.getByRole('link', { name: 'Open PDF' })).toBeVisible();
});

test('refuses an amount that is not a plain number', async ({ page }) => {
  const id = mockFailingLineageTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/lineage/reset?id=${id}`);
  await open(page, pageFor(id));

  await rate(page).fill('3,50');
  await save(page).click();

  await expect(page.getByRole('alert')).toContainText('Enter numbers only.');
  await expect(rate(page)).toHaveValue('3,50');
});

test('keeps the input and says so when a save fails', async ({ page }) => {
  const id = mockFailingLineageTournament(test.info().project.name);
  const api = `/tournaments/${id}/lineage`;
  await page.request.post(`${MOCK_API}/__mock/lineage/reset?id=${id}`);
  await open(page, pageFor(id));
  await rate(page).fill('4');
  await page.request.post(`${MOCK_API}/__mock/fail?path=${api}&status=400`);

  await save(page).click();

  await expect(page.getByRole('alert')).toContainText('Not Saved');
  await expect(rate(page)).toHaveValue('4');
  await expect(save(page)).toBeEnabled();
  await page.request.post(`${MOCK_API}/__mock/reset?path=${api}`);
});

test('gives no link and no page to someone without the permission', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await expect(menu(page).getByRole('link', { name: 'Scores' })).toBeVisible();
  await expect(menu(page).getByRole('link', { name: 'Lineage' })).toHaveCount(0);

  await page.goto(PAGE);
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
});

for (const [size, width] of Object.entries({ phone: 390, desktop: 1280 })) {
  test(`fits the screen on a ${size}`, async ({ page }) => {
    await page.setViewportSize({ width, height: 860 });
    await open(page, PAGE);
    await expect(page.getByRole('region', { name: 'Games by squad' })).toBeVisible();

    const sideways = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(sideways).toBe(0);
  });
}

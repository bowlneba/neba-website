import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { fillDateInput } from './fixtures/date-input-helpers';
import { useMockLock } from './mock-lock';
import { MOCK_FINE_BOWLERS, mockFineSet } from './mock-api/mock-fines';

const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Fines.View,Fines.RecordPayment,FineTemplates.Create,FineTemplates.Edit,FineTemplates.Delete';
const set = mockFineSet('manage', 'chrome');
// Always with the year: after December the current year has no mock fines.
const YEAR_PAGE = `/management/fines?year=${set.year}`;

// The browser projects share the set and Home's count.
useMockLock('fines');

async function reset(page: Page): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/fines/reset?set=${set.name}`);
  await page.request.post(`${MOCK_API}/__mock/fines/counts/reset`);
}

const row = (page: Page, bowler: string) => page.getByRole('row').filter({ hasText: bowler });
const tabs = (page: Page) => page.getByRole('navigation', { name: 'Status' });
const isPhone = (page: Page) => (page.viewportSize()?.width ?? 0) <= 767;

// On a phone the status, tournament and actions show when the row is tapped.
async function openRow(page: Page, bowler: string): Promise<void> {
  await expect(row(page, bowler)).toBeVisible();
  if (!isPhone(page)) return;
  await expect(async () => {
    const cells = row(page, bowler);
    if (!(await cells.getByRole('button').isVisible())) {
      await cells.getByRole('cell').first().click();
    }
    await expect(cells.getByRole('button')).toBeVisible({ timeout: 1000 });
  }).toPass();
}

test.describe('Management Portal: fines', () => {
  test.beforeEach(async ({ page }) => {
    await reset(page);
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  test.afterEach(async ({ page }) => {
    await reset(page);
  });

  test('the status filter is in the address and survives Back', async ({ page }) => {
    await gotoInteractive(page, YEAR_PAGE);
    await expect(row(page, MOCK_FINE_BOWLERS.waived)).toBeVisible();

    await tabs(page).getByRole('link', { name: 'Paid', exact: true }).click();

    await expect(page).toHaveURL(/status=Paid/);
    await expect(row(page, MOCK_FINE_BOWLERS.paidHere)).toBeVisible();
    await expect(row(page, MOCK_FINE_BOWLERS.waived)).toHaveCount(0);

    await page.goBack();

    await expect(page).not.toHaveURL(/status=/);
    await expect(row(page, MOCK_FINE_BOWLERS.waived)).toBeVisible();
  });

  test('the tournament link opens its fines page in the Tournament Portal', async ({ page }) => {
    await gotoInteractive(page, YEAR_PAGE);
    await openRow(page, MOCK_FINE_BOWLERS.owes);

    await row(page, MOCK_FINE_BOWLERS.owes).getByRole('link', { name: set.open.name }).click();

    await expect(page).toHaveURL(`/tournaments/${set.open.id}/portal/fines`);
    await expect(page.getByRole('heading', { name: 'Fines', level: 1 })).toBeVisible();
    await expect(page.getByRole('region', { name: 'Unpaid' })).toContainText(MOCK_FINE_BOWLERS.owes);
  });

  test('a payment between tournaments is marked paid with a date, then undone', async ({ page }) => {
    await gotoInteractive(page, YEAR_PAGE);
    await openRow(page, MOCK_FINE_BOWLERS.owes);
    await row(page, MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Mark paid/ }).click();

    const dialog = page.getByRole('dialog', { name: 'Mark paid' });
    await fillDateInput(page, 'fine-paid-on', `${set.year}-03-15`);
    await dialog.getByRole('button', { name: 'Mark paid' }).click();

    await expect(dialog).toBeHidden();
    await openRow(page, MOCK_FINE_BOWLERS.owes);
    await expect(row(page, MOCK_FINE_BOWLERS.owes)).toContainText(`March 15, ${set.year}`);
    await expect(row(page, MOCK_FINE_BOWLERS.owes)).toContainText('Between tournaments');

    await row(page, MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Undo payment/ }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Undo payment' }).click();

    await openRow(page, MOCK_FINE_BOWLERS.owes);
    await expect(row(page, MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Mark paid/ })).toBeVisible();
  });

  test('a refused payment shows the reason and keeps the dialog open', async ({ page }) => {
    const payment = `/fines/${set.fineId(1)}/payment`;
    await gotoInteractive(page, YEAR_PAGE);
    await page.request.post(`${MOCK_API}/__mock/fail?path=${payment}&status=422&detail=Refused by the mock.`);

    try {
      await openRow(page, MOCK_FINE_BOWLERS.owes);
      await row(page, MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Mark paid/ }).click();
      const dialog = page.getByRole('dialog', { name: 'Mark paid' });
      await dialog.getByRole('button', { name: 'Mark paid' }).click();

      await expect(dialog.getByRole('alert')).toContainText('Refused by the mock.');
    } finally {
      await page.request.post(`${MOCK_API}/__mock/reset?path=${payment}`);
    }
  });

  test('the page has no sideways scroll', async ({ page }) => {
    await gotoInteractive(page, YEAR_PAGE);
    await expect(row(page, MOCK_FINE_BOWLERS.owes)).toBeVisible();

    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test('Home links the unpaid count to the unpaid list', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/fines/counts?unpaid=2`);
    await gotoInteractive(page, '/management');

    await page.getByRole('link', { name: /unpaid fines/ }).click();

    await expect(page).toHaveURL(/\/management\/fines\?status=Unpaid/);
    await expect(page.getByText('From every year')).toBeVisible();
  });

  test('someone without the permission is refused', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers');

    const response = await page.goto(YEAR_PAGE);

    expect(response?.status()).toBe(403);
  });
});

test.describe('Management Portal: list of fines', () => {
  test.beforeEach(async ({ page }) => {
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  test('a fine is added, changed, retired, brought back and deleted', async ({ page }, testInfo) => {
    // The list is one for everyone and the mock keeps it between runs, so the name is this run's own.
    const name = `Late check-in ${testInfo.project.name} ${Date.now()}`;
    const fineRow = page.getByRole('listitem').filter({ hasText: name });

    await gotoInteractive(page, '/management/fines');
    await page.getByRole('link', { name: 'List of fines' }).click();
    await page.getByRole('button', { name: 'Add a fine' }).click();

    const dialog = page.getByRole('dialog');
    await dialog.getByLabel('Name').fill(name);
    await dialog.getByLabel('Description').fill('Checked in after the squad started.');
    await dialog.getByLabel('Default amount').fill('5');
    await dialog.getByRole('button', { name: 'Add fine' }).click();

    await expect(fineRow).toContainText('$5.00');

    await fineRow.getByRole('button', { name: /^Edit/ }).click();
    await dialog.getByLabel('Default amount').fill('7.50');
    await dialog.getByRole('button', { name: 'Save changes' }).click();

    await expect(fineRow).toContainText('$7.50');

    await fineRow.getByRole('button', { name: /^Retire/ }).click();
    await fineRow.getByRole('button', { name: /^Bring back/ }).click();
    await fineRow.getByRole('button', { name: /^Delete/ }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Delete' }).click();

    await expect(fineRow).toHaveCount(0);
  });

  test('an empty fine is not added, and each field says why', async ({ page }) => {
    await gotoInteractive(page, '/management/fines/list');
    await page.getByRole('button', { name: 'Add a fine' }).click();

    const dialog = page.getByRole('dialog', { name: 'Add a fine' });
    await dialog.getByRole('button', { name: 'Add fine' }).click();

    await expect(dialog).toContainText('Enter a name.');
    await expect(dialog).toContainText('Enter a description.');
    await expect(dialog.getByLabel('Name')).toBeFocused();
  });

  test('a refused change shows the reason and keeps the dialog open', async ({ page }) => {
    // Improper shirt. Only this test sets a failure on it, and the specs that read the list do not call this route.
    const template = '/fine-templates/01MAJNHX00GSTKNDXGQV1KTCZM';
    await gotoInteractive(page, '/management/fines/list');
    await page.request.post(`${MOCK_API}/__mock/fail?path=${template}&status=422&detail=Refused by the mock.`);

    try {
      await page.getByRole('listitem').filter({ hasText: 'Improper shirt' }).getByRole('button', { name: /^Edit/ }).click();
      const dialog = page.getByRole('dialog', { name: 'Edit fine' });
      await dialog.getByRole('button', { name: 'Save changes' }).click();

      await expect(dialog.getByRole('alert')).toContainText('Refused by the mock.');
    } finally {
      await page.request.post(`${MOCK_API}/__mock/reset?path=${template}`);
    }
  });

  test('without the other permissions there is nothing to change, and without View no page', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Fines.View');
    await gotoInteractive(page, '/management/fines/list');
    await expect(page.getByRole('listitem').filter({ hasText: 'Improper shirt' })).toBeVisible();
    await expect(page.getByRole('button', { name: /^(Add a fine|Edit|Retire|Delete)/ })).toHaveCount(0);

    await page.request.post('/__test/login?permissions=System.GetUsers');
    const response = await page.goto('/management/fines/list');

    expect(response?.status()).toBe(403);
  });

  test('a fine that has been given cannot be deleted', async ({ page }) => {
    await gotoInteractive(page, '/management/fines/list');
    const given = page.getByRole('listitem').filter({ hasText: 'Improper shirt' });

    await expect(given.getByRole('button', { name: /^Delete/ })).toHaveAttribute('aria-disabled', 'true');
  });
});

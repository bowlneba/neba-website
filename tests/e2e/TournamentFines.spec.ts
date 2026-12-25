import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_FINE_BOWLERS, mockFineSet } from './mock-api/mock-fines';

const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Fines.View,Fines.Give,Fines.Edit,Fines.Delete,Fines.Waive,Fines.RecordPayment';

const portalOf = (tournamentId: string) => `/tournaments/${tournamentId}/portal/fines`;
const unpaid = (page: Page) => page.getByRole('region', { name: 'Unpaid' });
const settled = (page: Page) => page.getByRole('region', { name: 'Paid or waived' });
const rowIn = (region: ReturnType<typeof unpaid>, bowler: string) =>
  region.getByRole('listitem').filter({ hasText: bowler });
const dialogNamed = (page: Page, name: string) => page.getByRole('dialog', { name });

// Each browser project has its own tournaments, so they run beside each other.
test.describe.configure({ mode: 'serial' });

test.describe('Tournament Portal: fines', () => {
  test.beforeEach(async ({ page }, testInfo) => {
    const set = mockFineSet('portal', testInfo.project.name);
    await page.request.post(`${MOCK_API}/__mock/fines/reset?set=${set.name}`);
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  async function open(page: Page, projectName: string, which: 'open' | 'complete' = 'open') {
    await gotoInteractive(page, portalOf(mockFineSet('portal', projectName)[which].id));
    await expect(page.getByRole('heading', { name: 'Fines', level: 1 })).toBeVisible();
    await expect(unpaid(page)).toBeVisible();
  }

  async function chooseRegistered(page: Page, name: string) {
    await page.locator('#fine-bowler').fill(name);
    await page.locator('.neba-autocomplete-option').filter({ hasText: name }).click();
  }

  test('a fine is given, marked paid and the payment undone', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);
    const bowler = MOCK_FINE_BOWLERS.clean;

    await page.getByRole('button', { name: 'Give a fine' }).click();
    const give = dialogNamed(page, 'Give a fine');
    await chooseRegistered(page, bowler);
    await give.getByLabel(/^Fine/).selectOption({ label: 'Improper shirt' });
    await expect(give.getByLabel(/^Amount/)).toHaveValue('10.00');
    await give.getByRole('button', { name: 'Give fine' }).click();

    await expect(give).toBeHidden();
    await rowIn(unpaid(page), bowler).getByRole('button', { name: /^Mark paid/ }).click();
    const pay = dialogNamed(page, 'Mark paid');
    await pay.getByRole('radio', { name: /Squad 1/ }).check();
    await pay.getByRole('button', { name: 'Mark paid' }).click();

    await expect(pay).toBeHidden();
    await expect(rowIn(settled(page), bowler)).toContainText('Squad 1');
    await rowIn(settled(page), bowler).getByRole('button', { name: /^Undo payment/ }).click();
    await dialogNamed(page, 'Undo this payment?').getByRole('button', { name: 'Undo payment' }).click();

    await expect(rowIn(unpaid(page), bowler)).toBeVisible();
    await expect(rowIn(settled(page), bowler)).toHaveCount(0);
  });

  test('a fine is changed and waived with a reason, and another deleted', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);
    const bowler = MOCK_FINE_BOWLERS.owes;

    await rowIn(unpaid(page), bowler).getByRole('button', { name: /^Change/ }).click();
    const change = dialogNamed(page, 'Change fine');
    await change.getByLabel(/^Amount/).fill('15');
    await change.getByRole('button', { name: 'Save changes' }).click();

    await expect(change).toBeHidden();
    await expect(rowIn(unpaid(page), bowler)).toContainText('$15.00');

    await rowIn(unpaid(page), bowler).getByRole('button', { name: /^Waive/ }).click();
    const waive = dialogNamed(page, 'Waive fine');
    await waive.getByLabel(/^Reason/).fill('Fixed the name tag.');
    await waive.getByRole('button', { name: 'Waive fine' }).click();

    await expect(waive).toBeHidden();
    await expect(rowIn(settled(page), bowler)).toContainText('Waived. Fixed the name tag.');

    await page.getByRole('button', { name: 'Give a fine' }).click();
    await chooseRegistered(page, MOCK_FINE_BOWLERS.clean);
    await dialogNamed(page, 'Give a fine').getByLabel(/^Fine/).selectOption({ label: 'Conduct' });
    await dialogNamed(page, 'Give a fine').getByRole('button', { name: 'Give fine' }).click();
    await rowIn(unpaid(page), MOCK_FINE_BOWLERS.clean).getByRole('button', { name: /^Delete/ }).click();
    await dialogNamed(page, 'Delete this fine?').getByRole('button', { name: 'Delete fine' }).click();

    await expect(rowIn(unpaid(page), MOCK_FINE_BOWLERS.clean)).toHaveCount(0);
  });

  test('a bowler who is not registered here is found among all bowlers', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);

    await page.getByRole('button', { name: 'Give a fine' }).click();
    const give = dialogNamed(page, 'Give a fine');
    await give.getByRole('button', { name: 'Not registered here? Search all bowlers' }).click();
    // The box is swapped for another: typing before that happens would go into the old one.
    await expect(give.getByPlaceholder('Find any bowler by name')).toBeVisible();
    await chooseRegistered(page, 'Nina Newcomer');
    await give.getByLabel(/^Fine/).selectOption({ label: 'Conduct' });
    await give.getByRole('button', { name: 'Give fine' }).click();

    await expect(give).toBeHidden();
    await expect(rowIn(unpaid(page), 'Nina Newcomer')).toContainText('$25.00');
  });

  test('a complete tournament has Mark paid off and says why', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name, 'complete');
    const markPaid = rowIn(unpaid(page), MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Mark paid/ });

    await expect(markPaid).toHaveAttribute('aria-disabled', 'true');
    await expect(unpaid(page)).toContainText('This tournament is complete, so payments here are closed.');
    await expect(unpaid(page).getByRole('link', { name: 'Management Portal' })).toBeVisible();
  });

  test('a failed check puts focus on the first field to fix', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);

    await page.getByRole('button', { name: 'Give a fine' }).click();
    const give = dialogNamed(page, 'Give a fine');
    await give.getByRole('button', { name: 'Give fine' }).click();

    await expect(page.locator('#fine-bowler')).toBeFocused();
    await expect(page.locator('#fine-bowler')).toHaveAttribute('aria-invalid', 'true');
  });

  test('a refused save shows the reason and keeps the dialog open', async ({ page }, testInfo) => {
    const set = mockFineSet('portal', testInfo.project.name);
    // The first fine of the set: the owing bowler's. Its waiver route answers nothing else.
    const waiver = `/fines/${set.fineId(1)}/waiver`;
    await open(page, testInfo.project.name);
    await page.request.post(`${MOCK_API}/__mock/fail?path=${waiver}&status=422&detail=Refused by the mock.`);

    try {
      await rowIn(unpaid(page), MOCK_FINE_BOWLERS.owes).getByRole('button', { name: /^Waive/ }).click();
      const waive = dialogNamed(page, 'Waive fine');
      await waive.getByLabel(/^Reason/).fill('Fixed the name tag.');
      await waive.getByRole('button', { name: 'Waive fine' }).click();

      await expect(waive.getByRole('alert')).toContainText('Refused by the mock.');
      await expect(waive.getByLabel(/^Reason/)).toHaveValue('Fixed the name tag.');
    } finally {
      await page.request.post(`${MOCK_API}/__mock/reset?path=${waiver}`);
    }
  });

  test('closing a dialog with unsaved input asks first', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);

    await page.getByRole('button', { name: 'Give a fine' }).click();
    const give = dialogNamed(page, 'Give a fine');
    await give.getByLabel('Note').fill('Half written');
    await give.getByRole('button', { name: 'Cancel' }).click();

    const prompt = dialogNamed(page, 'Discard unsaved changes?');
    await prompt.getByRole('button', { name: 'Keep Editing' }).click();
    await expect(give.getByLabel('Note')).toHaveValue('Half written');

    await give.getByRole('button', { name: 'Cancel' }).click();
    await prompt.getByRole('button', { name: 'Discard' }).click();
    await expect(give).toBeHidden();
  });

  test('the page has no sideways scroll', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);

    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test('someone without the permission is refused', async ({ page }, testInfo) => {
    const address = portalOf(mockFineSet('portal', testInfo.project.name).open.id);
    await page.request.post('/__test/login?permissions=Tournaments.ManageTournamentStatus');

    await page.goto(address);

    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  });
});

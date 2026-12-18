import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { addAmount, countTable, menu, openPay, payPage, payRow, peopleTable, pickBowler, rateBox, resetPay, revealRow, startEdit, writeCount } from './fixtures/tax-pay';
import {
  MOCK_BOWLER_NEWCOMER_ID, MOCK_PAY_BELOW, MOCK_PAY_DECEASED, MOCK_PAY_FIRST, MOCK_PAY_FOLLOW_UP_YEAR,
  MOCK_PAY_NO_COUNT, MOCK_PAY_SECOND, MOCK_PAY_UNFINISHED, MOCK_PAY_WARNINGS_YEAR, MOCK_PAY_YEAR,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

// These tests change the mock's pay years one at a time across projects. The refusal specs are in
// TaxPayErrors.spec.ts, which owns a year of its own.
useMockLock('tax-pay');

const lastRequest = async (page: import('@playwright/test').Page, method: string, path: string) =>
  (await page.request.get(`${MOCK_API}/__mock/last-request?method=${method}&path=${encodeURIComponent(path)}`)).json();
const removeButton = (page: import('@playwright/test').Page, name: string) =>
  payRow(page, name).getByRole('button', { name: 'Remove' });

test.describe('Pay', () => {
  test.beforeEach(async ({ page }) => {
    for (const year of [MOCK_PAY_YEAR, MOCK_PAY_FOLLOW_UP_YEAR, MOCK_PAY_WARNINGS_YEAR]) await resetPay(page, year);
  });

  test('opens on the year in the address with its payees and entry count', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
    await expect(page.locator('.page-head p')).toContainText(`Pay for work in ${MOCK_PAY_YEAR}. Threshold $2,000.00.`);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
    await expect(payRow(page, MOCK_PAY_SECOND)).toContainText('Filed');
    await expect(payRow(page, MOCK_PAY_BELOW)).toContainText('Below $2,000.00: no 1099-NEC');
    await expect(countTable(page).locator('tfoot')).toContainText('150');
  });

  test('the year picker moves to another year', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await page.getByRole('combobox', { name: 'Tax year' }).selectOption('2026');

    await expect(page).toHaveURL(/\/management\/tax\/pay\?year=2026$/);
    await expect(page.locator('.page-head p')).toContainText('Pay for work in 2026');
  });

  test('add a payee end to end and check what was sent', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await pickBowler(page, 'Newc', /Nina Newcomer/);
    await addAmount(page).fill('2500');
    await page.getByRole('button', { name: 'Add person' }).click();

    await expect(payRow(page, 'Nina Newcomer')).toContainText('$2,500.00');
    const sent = await lastRequest(page, 'PUT', `/tax-years/${MOCK_PAY_YEAR}/pay/amounts/${MOCK_BOWLER_NEWCOMER_ID}`);
    expect(sent).toMatchObject({ year: MOCK_PAY_YEAR, bowlerId: MOCK_BOWLER_NEWCOMER_ID, pay: { amount: 2500 } });
    expect(sent.pay.expectedVersion ?? null).toBeNull();
  });

  test('edit in place, then remove', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await startEdit(page, MOCK_PAY_FIRST);
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('5000');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$5,000.00');

    await revealRow(page, payRow(page, MOCK_PAY_BELOW), removeButton(page, MOCK_PAY_BELOW));
    await removeButton(page, MOCK_PAY_BELOW).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Remove amount' }).click();
    await expect(payRow(page, MOCK_PAY_BELOW)).toHaveCount(0);
  });

  test('Escape cancels an edit', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);
    await startEdit(page, MOCK_PAY_FIRST);
    const input = page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true });
    await input.fill('9999');

    await input.press('Escape');

    await expect(input).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
  });

  test('a removal of a filed payee warns before it goes', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await revealRow(page, payRow(page, MOCK_PAY_SECOND), removeButton(page, MOCK_PAY_SECOND));
    await removeButton(page, MOCK_PAY_SECOND).click();

    await expect(page.getByRole('dialog')).toContainText('A 1099-NEC was already sent for this bowler.');
    await page.getByRole('dialog').getByRole('button', { name: 'Cancel' }).click();
    await expect(payRow(page, MOCK_PAY_SECOND)).toHaveCount(1);
  });

  test('start from last year stores nothing until an amount is saved', async ({ page }) => {
    await openPay(page, MOCK_PAY_FOLLOW_UP_YEAR);

    await page.getByRole('button', { name: 'Start from last year' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('Not saved yet');
    await expect(payRow(page, MOCK_PAY_SECOND)).toContainText('Not saved yet');
    await expect(payRow(page, MOCK_PAY_DECEASED)).toHaveCount(0);
    expect(await writeCount(page, MOCK_PAY_FOLLOW_UP_YEAR)).toBe(0);

    await gotoInteractive(page, payPage(MOCK_PAY_FOLLOW_UP_YEAR));
    await expect(page.getByText(`Nobody has pay entered for ${MOCK_PAY_FOLLOW_UP_YEAR}.`)).toBeVisible();

    await page.getByRole('button', { name: 'Start from last year' }).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('4500');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,500.00');
    await expect(payRow(page, MOCK_PAY_FIRST)).not.toContainText('Not saved yet');
    expect(await writeCount(page, MOCK_PAY_FOLLOW_UP_YEAR)).toBe(1);
  });

  test('the rate box suggests a total and sends nothing', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await rateBox(page).fill('5.5');

    await expect(page.getByText('Suggested total:')).toContainText('$825.00'); // 150 entries x 5.5
    expect(await writeCount(page, MOCK_PAY_YEAR)).toBe(0);
  });

  test('Mark complete with warnings asks first, closes by button and backdrop, then confirms', async ({ page }) => {
    await openPay(page, MOCK_PAY_WARNINGS_YEAR);
    await expect(page.getByRole('region', { name: 'Tournaments with entry counts' })).toContainText(MOCK_PAY_UNFINISHED);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('Mark pay complete with warnings?');
    await expect(dialog).toContainText(MOCK_PAY_UNFINISHED);
    await expect(dialog).toContainText(MOCK_PAY_NO_COUNT);
    await dialog.getByRole('button', { name: 'Cancel' }).click();
    await expect(dialog).toHaveCount(0);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    await page.locator('.neba-modal-backdrop').click({ position: { x: 5, y: 5 } });
    await expect(dialog).toHaveCount(0);
    expect(await writeCount(page, MOCK_PAY_WARNINGS_YEAR)).toBe(0);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    await dialog.getByRole('button', { name: 'Mark complete anyway' }).click();
    await expect(page.locator('.page-head')).toContainText('Complete');
    await expect(page.getByText('Changing an amount opens it again.')).toBeVisible();

    await startEdit(page, MOCK_PAY_FIRST);
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('2500');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(page.locator('.page-head')).toContainText('In progress');
    await expect(page.getByText('Pay is open again. Mark it complete when you are done.')).toBeVisible();
  });

  test('a viewer sees pay and no write controls', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR, 'Tax.ViewReadiness');

    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
    await expect(page.getByRole('button', { name: /^(Edit|Remove|Add person|Mark pay complete|Start from last year)$/ })).toHaveCount(0);
    await expect(page.getByText('Add a person')).toHaveCount(0);
    await expect(page.getByText('Pay per entry')).toHaveCount(0);
  });

  test('a person without Tax.ViewReadiness cannot open the page', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.EnterPay');

    await page.goto(payPage(MOCK_PAY_YEAR));

    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
    await expect(peopleTable(page)).toHaveCount(0);
  });

  test('the picker works with the keyboard', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);
    const box = page.getByRole('combobox', { name: /^Bowler/ });
    await expect(box).toBeVisible();

    await box.pressSequentially('Newc');
    await expect(page.getByRole('option', { name: /Nina Newcomer/ })).toBeVisible();
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');

    await expect(page.getByText('Nina Newcomer')).toBeVisible();
    await expect(page.getByText('Choose another')).toBeVisible();
  });
});

test.describe('Pay from the portal', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  // Home gets no Pay line; that source list is pinned in bUnit (ManagementPortalPolicyTests).
  test('the sidebar opens Pay under Tax Reporting, between Earnings and 1099 Filing', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await gotoInteractive(page, '/management');

    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
    await menu(page).getByRole('link', { name: 'Pay' }).click();

    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
  });
});

test.describe('Pay on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('rows open to their actions, the entry list stays inside the screen, and nothing scrolls sideways', async ({ page }) => {
    await resetPay(page, MOCK_PAY_YEAR);
    await openPay(page, MOCK_PAY_YEAR);

    await expect(peopleTable(page)).toHaveAttribute('data-compact', 'expandable');
    await startEdit(page, MOCK_PAY_FIRST);
    await expect(payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' })).toBeVisible();
    await expect(countTable(page)).toBeVisible();

    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

test.describe('Pay: unsaved input', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await resetPay(page, MOCK_PAY_YEAR);
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness,Tax.EnterPay');
    await gotoInteractive(page, '/management');
    await menu(page).getByRole('link', { name: 'Pay' }).click();
    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
    // The guard watches only once the page is interactive, and anything typed before that is lost.
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await addAmount(page).fill('1200');
  });

  test('a link asks first, Stay keeps the input, Leave goes', async ({ page }) => {
    const home = menu(page).getByRole('link', { name: 'Home' });
    await home.click();
    await expect(page.getByRole('dialog')).toContainText('Discard unsaved changes?');

    await page.locator('.confirm-action-modal-cancel').click();
    await expect(addAmount(page)).toHaveValue('1200');
    await expect(page).toHaveURL(/\/management\/tax\/pay/);

    await home.click();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/management$/);
  });

  test('the browser Back button asks first, Stay keeps the input, Leave goes back', async ({ page }) => {
    await page.goBack();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(addAmount(page)).toHaveValue('1200');
    await expect(page).toHaveURL(/\/management\/tax\/pay/);

    await page.goBack();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/management$/);
  });
});

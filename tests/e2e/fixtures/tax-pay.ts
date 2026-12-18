import { expect, type Locator, type Page } from '@playwright/test';
import { gotoInteractive } from '../blazor';

const MOCK_API = 'http://localhost:5151';

export const payPage = (year: number) => `/management/tax/pay?year=${year}`;
export const peopleTable = (page: Page) =>
  page.getByRole('table').filter({ has: page.getByRole('columnheader', { name: 'Bowler' }) });
export const countTable = (page: Page) =>
  page.getByRole('table').filter({ has: page.getByRole('columnheader', { name: 'Ended' }) });
export const payRow = (page: Page, name: string) => peopleTable(page).getByRole('row').filter({ hasText: name });
// The label's "(required)" is spaced by CSS, so the accessible name may carry no space.
export const addAmount = (page: Page) => page.getByRole('textbox', { name: /^Amount\s*\(required\)/ });
export const rateBox = (page: Page) => page.getByLabel('Rate', { exact: true });
export const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });

export async function resetPay(page: Page, year: number): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/tax-pay/reset?year=${year}`);
}

/** How many write requests the mock has received for the year since its reset. */
export async function writeCount(page: Page, year: number): Promise<number> {
  const response = await page.request.get(`${MOCK_API}/__mock/tax-pay/writes?year=${year}`);
  return ((await response.json()) as { writes: number }).writes;
}

export async function openPay(page: Page, year: number, permissions = 'Tax.ViewReadiness,Tax.EnterPay'): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, payPage(year));
}

export async function pickBowler(page: Page, term: string, name: RegExp | string): Promise<void> {
  const box = page.getByRole('combobox', { name: /^Bowler/ }); // GUESS: the picker's label
  await expect(box).toBeVisible();
  await box.pressSequentially(term);
  await page.getByRole('option', { name }).click();
}

export async function startEdit(page: Page, name: string): Promise<void> {
  const edit = payRow(page, name).getByRole('button', { name: 'Edit' });
  await revealRow(page, payRow(page, name), edit);
  await edit.click();
}

// On a phone a row's fourth column, which holds Edit and Remove, is hidden until the row is opened.
export async function revealRow(page: Page, row: Locator, control: Locator): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) < 768) {
    // Wait for the row, not its table: after a stage or year change the old table can still be on screen,
    // and a new row shows every column until the table script reaches it.
    await expect(row).toHaveAttribute('aria-expanded', /true|false/);
    if (!(await control.isVisible())) await row.getByRole('cell').nth(1).click();
  }

  await expect(control).toBeVisible();
}

import { expect, type Locator, type Page, type TestInfo } from '@playwright/test';
import { MOCK_TWO_FACTOR_APP_CODE } from '../mock-api/mock-two-factor';
import { enterPassword, resetTwoFactorUser, twoFactorUser } from './two-factor-sign-in';

const MOCK_API = 'http://localhost:5151';

export const filingPage = (year: number, form?: '1099-nec') => {
  const formQuery = form ? `&form=${form}` : '';
  return `/management/tax/filing?year=${year}${formQuery}`;
};
export const panel = (page: Page) => page.getByRole('tabpanel');
export const stage = (page: Page, name: string) => page.getByRole('tab', { name: new RegExp(`^${name}`) });
export const rowOf = (page: Page, name: string) => panel(page).getByRole('row').filter({ hasText: name });

export async function resetFiling(
  page: Page, info: TestInfo, year: number, form: 'misc' | 'nec' = 'misc'): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${year}&form=${form}`);
  await resetTwoFactorUser(page, twoFactorUser('file', info).userId);
}

// __test/login sets no token, so writes need a real sign-in.
export async function signInToFile(page: Page, info: TestInfo, url: string): Promise<void> {
  await page.goto(`/account/login?ReturnUrl=${encodeURIComponent(url)}`);
  await enterPassword(page, twoFactorUser('file', info).email);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByLabel('Code from your app').press('Enter');
  await page.waitForURL((current) => current.pathname + current.search === url);
  await page.waitForFunction(() => 'nebaNavigationHold' in window);
}

export async function enterCode(page: Page): Promise<void> {
  await page.getByRole('dialog').getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: 'Confirm code' }).click();
}

// On a phone a row's fourth column is hidden until the row is opened.
export async function reveal(page: Page, row: Locator, control: Locator): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) < 768) {
    // Wait for the row, not its table: after a stage or year change the old table can still be on screen,
    // and a new row shows every column until the table script reaches it.
    await expect(row).toHaveAttribute('aria-expanded', /true|false/);
    if (!(await control.isVisible())) await row.getByRole('cell').nth(1).click();
  }

  await expect(control).toBeVisible();
}

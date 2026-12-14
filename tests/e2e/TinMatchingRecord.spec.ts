import { test, expect, type Page, type TestInfo } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { enterPassword, resetTwoFactorUser, twoFactorUser } from './fixtures/two-factor-sign-in';
import { perProjectBowlerId } from './mock-api/mock-addresses';
import {
  MOCK_TIN_CHECK_ID, MOCK_TIN_PENDING_ID, MOCK_TIN_REFUSED_ID, MOCK_TIN_RENAME_ID, MOCK_TIN_RETURN_ID,
  MOCK_TIN_UNKNOWN_ID, MOCK_TIN_VERIFY_ID,
} from './mock-api/mock-tin-matching';
import { MOCK_TWO_FACTOR_APP_CODE } from './mock-api/mock-two-factor';

const MOCK_API = 'http://localhost:5151';
const record = (base: string, info: TestInfo) =>
  `/management/tax/earnings/tax-record/${perProjectBowlerId(base, info.project.name)}`;
const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });
const facts = (page: Page) => page.getByRole('complementary', { name: 'Facts' });

async function open(page: Page, url: string, permissions = 'Tax.ViewReadiness,Tax.VerifyTin'): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, url);
}

// __test/login sets no token, so the code prompt needs a real sign-in.
async function signInWithToken(page: Page, info: TestInfo, url: string): Promise<void> {
  await page.goto(`/account/login?ReturnUrl=${encodeURIComponent(url)}`);
  await enterPassword(page, twoFactorUser('tin', info).email);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByLabel('Code from your app').press('Enter');
  await page.waitForURL(`**${url}`);
  await page.waitForFunction(() => 'nebaNavigationHold' in window);
}

async function enterCode(page: Page): Promise<void> {
  await page.getByRole('dialog').getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: 'Confirm code' }).click();
}

test.describe.configure({ mode: 'serial' });

test.describe('Bowler tax record', () => {
  test.beforeEach(async ({ page }, info) => {
    await page.request.post(`${MOCK_API}/__mock/tin/reset?project=${info.project.name}`);
    await resetTwoFactorUser(page, twoFactorUser('tin', info).userId);
  });

  test('Check moves an unverified bowler to Verified', async ({ page }, info) => {
    await open(page, record(MOCK_TIN_CHECK_ID, info));
    await button(page, 'Check with the IRS').click();
    await expect(facts(page)).toContainText('Verified');
  });

  test('a refused check shows the reason and stays', async ({ page }, info) => {
    await open(page, record(MOCK_TIN_REFUSED_ID, info));
    await button(page, 'Check with the IRS').click();
    await expect(page.getByRole('alert')).toContainText('could not be reached');
    await expect(facts(page)).toContainText('Unverified');
  });

  test('a pending record updates by itself', async ({ page }, info) => {
    await open(page, record(MOCK_TIN_PENDING_ID, info));
    await expect(page.getByText('Waiting for TaxBandits.')).toBeVisible();
    await page.request.post(`${MOCK_API}/__mock/tin/settle?id=${perProjectBowlerId(MOCK_TIN_PENDING_ID, info.project.name)}`);
    await expect(page.getByText('TaxBandits matched the name and SSN. Verified.')).toBeVisible({ timeout: 15_000 });
    await expect(facts(page)).toContainText('Verified');
  });

  test('an unknown bowler shows not found', async ({ page }) => {
    await open(page, `/management/tax/earnings/tax-record/${MOCK_TIN_UNKNOWN_ID}`);
    await expect(page.getByText('Bowler not found.')).toBeVisible();
  });

  test('an empty reason is refused and nothing is sent', async ({ page }, info) => {
    await open(page, record(MOCK_TIN_VERIFY_ID, info));
    await button(page, 'Mark as verified').click();
    await button(page, 'Mark as verified').click();
    await expect(page.getByText('A reason is required.')).toBeVisible();
    await expect(page.getByRole('dialog')).toHaveCount(0);
  });

  test('Mark as verified asks for a code', async ({ page }, info) => {
    await signInWithToken(page, info, record(MOCK_TIN_VERIFY_ID, info));
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Checked against a signed W-9.');
    await button(page, 'Mark as verified').click();
    await enterCode(page);
    await expect(facts(page)).toContainText('Manually verified');
  });

  test('Change name asks for a code and sends the new name', async ({ page }, info) => {
    await signInWithToken(page, info, record(MOCK_TIN_RENAME_ID, info));
    await button(page, 'Change name').click();
    await page.getByLabel(/^Last name/).fill('Married');
    await page.getByLabel(/^Nickname/).fill('Ter');
    await page.getByLabel(/^Reason/).fill('Card shows the married name.');
    await button(page, 'Change name').click();
    await enterCode(page);

    await expect(page.getByRole('heading', { name: 'Married, Terry' })).toBeVisible();
    const path = `/tax-profiles/${perProjectBowlerId(MOCK_TIN_RENAME_ID, info.project.name)}/legal-name`;
    const sent = await (await page.request.get(`${MOCK_API}/__mock/last-request?method=PUT&path=${path}`)).json();
    expect(sent.legalName).toMatchObject({ lastName: 'Married', nickname: 'Ter', reason: 'Card shows the married name.', version: 1 });
  });

  test('Return to the Software asks for a code', async ({ page }, info) => {
    await signInWithToken(page, info, record(MOCK_TIN_RETURN_ID, info));
    await button(page, "Use the Software's record").click();
    await page.getByLabel(/^Reason/).fill('Wrong bowler verified.');
    await button(page, "Use the Software's record").click();
    await enterCode(page);
    await expect(facts(page)).toContainText('The Software');
  });

  test('cancelling the code prompt keeps the reason', async ({ page }, info) => {
    await signInWithToken(page, info, record(MOCK_TIN_VERIFY_ID, info));
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Keep me');
    await button(page, 'Mark as verified').click();
    await page.getByRole('dialog').getByRole('button', { name: 'Cancel' }).click();
    await expect(page.getByLabel(/^Reason/)).toHaveValue('Keep me');
  });

  test('a 409 on a save shows the alert and keeps the form', async ({ page }, info) => {
    const id = perProjectBowlerId(MOCK_TIN_VERIFY_ID, info.project.name);
    const path = `/tax-profiles/${id}/manual-verification`;
    await page.request.post(`${MOCK_API}/__mock/fail?path=${path}&status=409&detail=The%20record%20changed.`);
    await open(page, record(MOCK_TIN_VERIFY_ID, info));
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Checked.');
    await button(page, 'Mark as verified').click();
    await expect(page.getByRole('alert')).toContainText('The record changed.');
    await expect(page.getByLabel(/^Reason/)).toHaveValue('Checked.');
    await page.request.post(`${MOCK_API}/__mock/reset?path=${path}`);
  });

  test('leaving with a typed reason asks first, by link and by Back', async ({ page }, info) => {
    await open(page, '/management/tax/earnings');
    // Within one document, as from a link: a full load would leave Back to the browser's own prompt.
    await page.evaluate(
      (url) => (window as unknown as { Blazor: { navigateTo: (to: string) => void } }).Blazor.navigateTo(url),
      record(MOCK_TIN_VERIFY_ID, info),
    );
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await button(page, 'Mark as verified').click();
    await page.getByLabel(/^Reason/).fill('Half');
    await page.getByLabel(/^Reason/).press('Tab');

    await page.getByRole('link', { name: 'Back to 1099 Earnings' }).click();
    await page.locator('.confirm-action-modal-cancel').click();
    await page.goBack();
    await page.locator('.confirm-action-modal-cancel').click();

    await expect(page.getByLabel(/^Reason/)).toHaveValue('Half');
  });

  test('without Tax.VerifyTin there are no actions', async ({ page }, info) => {
    await open(page, record(MOCK_TIN_VERIFY_ID, info), 'Tax.ViewReadiness');
    await expect(facts(page)).toContainText('Failed');
    await expect(page.getByRole('region', { name: 'What you can do' })).toHaveCount(0);
  });

  test('signed out goes to login', async ({ page }, info) => {
    await page.goto(record(MOCK_TIN_VERIFY_ID, info));
    await expect(page).toHaveURL(/\/account\/login/);
  });
});

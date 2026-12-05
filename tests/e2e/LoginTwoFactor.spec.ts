import { test, expect, type Page } from '@playwright/test';

import { enterPassword, resetTwoFactorUser, signInCodeCalls, twoFactorUser } from './fixtures/two-factor-sign-in';
import {
  MOCK_TWO_FACTOR_APP_CODE,
  MOCK_TWO_FACTOR_EXPIRED_CODE,
  MOCK_TWO_FACTOR_RECOVERY_CODES,
} from './mock-api/mock-two-factor';
import { useMockLock } from './mock-lock';

useMockLock('two-factor');

// The tests share one mock user per project and count its calls.
test.describe.configure({ mode: 'serial' });

// Change Password needs a signed-in user, so landing on it proves the sign-in.
const LOGIN_URL = '/account/login?ReturnUrl=%2Faccount%2Fchange-password';
const LANDED = /\/account\/change-password$/;

async function reachCodeStep(page: Page, email: string, url = LOGIN_URL) {
  await page.goto(url);
  await enterPassword(page, email);
  await expect(page.getByRole('heading', { name: 'Enter your code' })).toBeVisible();
}

test.describe('Login with two-factor sign-in', () => {
  test.beforeEach(async ({ page }, testInfo) => {
    await resetTwoFactorUser(page, twoFactorUser('on', testInfo).userId);
  });

  test('is not cached', async ({ page }) => {
    const response = await page.goto(LOGIN_URL);

    expect(response?.headers()['cache-control']).toContain('no-store');
  });

  test('signs in with Enter, lands on the return address and stays signed in', async ({ page }, testInfo) => {
    await reachCodeStep(page, twoFactorUser('on', testInfo).email);

    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
    await page.getByLabel('Code from your app').press('Enter');

    await expect(page).toHaveURL(LANDED);
    await page.reload();
    await expect(page).toHaveURL(LANDED);
    await expect(page.getByRole('heading', { name: 'Change Password' })).toBeVisible();
  });

  test('switches to a recovery code without a call, then signs in with one', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await reachCodeStep(page, user.email);
    const callsBefore = await signInCodeCalls(page, user.userId);

    await page.getByRole('button', { name: 'Use a recovery code instead' }).click();

    await expect(page.getByLabel('Recovery code', { exact: true })).toBeVisible();
    expect(await signInCodeCalls(page, user.userId)).toBe(callsBefore);

    await page.getByLabel('Recovery code', { exact: true }).fill(MOCK_TWO_FACTOR_RECOVERY_CODES[0]);
    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page).toHaveURL(LANDED);
  });

  test('says a wrong code is wrong and takes the next one', async ({ page }, testInfo) => {
    await reachCodeStep(page, twoFactorUser('on', testInfo).email);

    await page.getByLabel('Code from your app').fill('654321');
    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page.getByText('That code is incorrect or has already been used.')).toBeVisible();
    await expect(page.getByLabel('Code from your app')).toHaveValue('');

    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page).toHaveURL(LANDED);
  });

  test('asks for the code when it is left empty', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await reachCodeStep(page, user.email);
    const callsBefore = await signInCodeCalls(page, user.userId);

    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page.getByText('Enter the code your app shows now.')).toBeVisible();
    expect(await signInCodeCalls(page, user.userId)).toBe(callsBefore);
  });

  test('goes back to the password step when the sign-in has expired', async ({ page }, testInfo) => {
    await reachCodeStep(page, twoFactorUser('on', testInfo).email);

    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_EXPIRED_CODE);
    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page.getByText('Your sign-in has expired. Enter your email and password again.')).toBeVisible();
    await expect(page.getByLabel('Password', { exact: true })).toBeVisible();
  });

  test('leaves through Cancel', async ({ page }, testInfo) => {
    await reachCodeStep(page, twoFactorUser('on', testInfo).email, '/account/login?ReturnUrl=%2Ftournaments');

    await page.getByRole('link', { name: 'Cancel' }).click();

    await expect(page).toHaveURL(/\/tournaments$/);
  });

  test('fits a phone', async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await reachCodeStep(page, twoFactorUser('on', testInfo).email);

    await expect(page.getByRole('button', { name: 'Verify' })).toBeInViewport();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

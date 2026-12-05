import { readFile } from 'node:fs/promises';

import { test, expect, type Page } from '@playwright/test';

import { delayTwoFactorStatus, enterPassword, refuseTwoFactorRoute, resetTwoFactorUser, twoFactorUser } from './fixtures/two-factor-sign-in';
import {
  MOCK_TWO_FACTOR_APP_CODE,
  MOCK_TWO_FACTOR_PASSWORD,
  MOCK_TWO_FACTOR_RECOVERY_CODES,
  MOCK_TWO_FACTOR_SHARED_KEY,
} from './mock-api/mock-two-factor';
import { useMockLock } from './mock-lock';

// Shared with the login spec: both change the same mock users.
useMockLock('two-factor');

test.describe.configure({ mode: 'serial' });

const LOGIN_URL = '/account/login?ReturnUrl=%2Faccount%2Ftwo-factor';
const PAGE_URL = /\/account\/two-factor$/;

// The page isn't prerendered, so anything it shows is already interactive.
const heading = (page: Page, name: string) => page.getByRole('heading', { name, exact: true });

async function signInWithPassword(page: Page, email: string) {
  await page.goto(LOGIN_URL);
  await enterPassword(page, email);
  await expect(page).toHaveURL(PAGE_URL);
}

async function signInWithCode(page: Page, email: string) {
  await page.goto(LOGIN_URL);
  await enterPassword(page, email);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: 'Verify' }).click();
  await expect(page).toHaveURL(PAGE_URL);
}

async function startSetup(page: Page) {
  await page.getByRole('button', { name: 'Turn on' }).click();
  await expect(heading(page, 'Turn on two-factor sign-in')).toBeFocused();
  await page.getByLabel(/^Password\s*\(required\)$/).fill(MOCK_TWO_FACTOR_PASSWORD);
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(heading(page, 'Add BowlNEBA to your app')).toBeFocused();
}

async function turnOn(page: Page) {
  await startSetup(page);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: 'Turn on' }).click();
  await expect(heading(page, 'Save your recovery codes')).toBeFocused();
}

// The browser wires the button just after the step is drawn.
async function clickUntilReported(page: Page, button: string, report: string) {
  await expect(async () => {
    await page.getByRole('button', { name: button }).click();
    await expect(page.getByText(report)).toBeVisible({ timeout: 1000 });
  }).toPass({ timeout: 15000 });
}

async function expectNoSidewaysScroll(page: Page) {
  expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
}

async function prove(page: Page, submit: string) {
  await page.getByLabel(/^Password\s*\(required\)$/).fill(MOCK_TWO_FACTOR_PASSWORD);
  await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
  await page.getByRole('button', { name: submit, exact: true }).click();
}

test.describe('Two-Factor Sign-In page', () => {
  test.beforeEach(async ({ page, context, browserName }, testInfo) => {
    await resetTwoFactorUser(page, twoFactorUser('on', testInfo).userId);
    await resetTwoFactorUser(page, twoFactorUser('off', testInfo).userId);

    if (browserName === 'chromium') {
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    }
  });

  test('sends a visitor who is not signed in to the login page', async ({ page }) => {
    await page.goto('/account/two-factor');

    await expect(page).toHaveURL(/\/account\/login\?/i);
  });

  test('sends a visitor who is not signed in from My Account to the login page', async ({ page }) => {
    await page.goto('/account');

    await expect(page).toHaveURL(/\/account\/login\?/i);
  });

  test('says on My Account that it could not check two-factor', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await signInWithCode(page, user.email);
    await refuseTwoFactorRoute(page, user.userId, 'GET /security/me/two-factor', 403);

    await page.goto('/account');

    await expect(page.getByText("We couldn't check whether it is on.")).toBeVisible();
    await expect(page.getByRole('link', { name: 'Two-factor settings' })).toHaveAttribute('href', '/account/two-factor');
  });

  test('refuses empty fields beside each of them', async ({ page }, testInfo) => {
    await signInWithCode(page, twoFactorUser('on', testInfo).email);
    await page.getByRole('button', { name: 'New codes' }).click();
    await expect(heading(page, 'Make new recovery codes')).toBeFocused();

    await page.getByRole('button', { name: 'Make new codes' }).click();

    await expect(page.getByText('Enter your password.')).toBeVisible();
    await expect(page.getByText('Enter the code your app shows now.')).toBeVisible();
  });

  test('stays on the form when turning off is refused', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await signInWithCode(page, user.email);
    await page.getByRole('button', { name: 'Turn off', exact: true }).click();
    await expect(heading(page, 'Turn off two-factor sign-in')).toBeFocused();
    await refuseTwoFactorRoute(page, user.userId, 'DELETE /security/me/two-factor', 403);

    await prove(page, 'Turn off two-factor sign-in');

    await expect(page.getByText('Something went wrong. Please try again.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Turn off two-factor sign-in' })).toBeEnabled();
  });

  test('focuses the status heading after Done, however slow the status is', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await signInWithCode(page, user.email);
    await page.getByRole('button', { name: 'New codes' }).click();
    await prove(page, 'Make new codes');
    await page.getByLabel('I have saved these codes').check();
    await delayTwoFactorStatus(page, user.userId, 1000);

    await page.getByRole('button', { name: 'Done' }).click();

    await expect(page.getByRole('button', { name: 'Done' })).toBeDisabled();
    await expect(heading(page, 'Two-factor sign-in')).toBeFocused();
  });

  test('is reachable from the account menu', async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 1200, height: 800 });
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    await page.getByRole('link', { name: 'My Account' }).click();
    await expect(page).toHaveTitle('My Account - BowlNEBA');
    await page.getByRole('link', { name: 'Set up two-factor' }).click();

    await expect(page).toHaveTitle('Two-Factor Sign-In - BowlNEBA');
    await expect(page.getByLabel(/^Password\s*\(required\)$/)).toBeVisible();
  });

  test('Change Password is reachable from My Account', async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 1200, height: 800 });
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await page.goto('/account');

    await page.getByRole('link', { name: 'Change password' }).click();

    await expect(page).toHaveURL(/\/account\/change-password$/);
    await expect(page.getByRole('heading', { name: 'Change Password' })).toBeVisible();
  });

  test('shows the QR code and the key to copy, and fits a phone', async ({ page, browserName }, testInfo) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await startSetup(page);

    await expect(page.getByRole('img', { name: 'QR code for your authenticator app' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open in authenticator app' })).toHaveAttribute('href', /^otpauth:\/\/totp\//);
    await clickUntilReported(page, 'Copy key', 'Key copied.');
    if (browserName === 'chromium') {
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(MOCK_TWO_FACTOR_SHARED_KEY);
    }
    await expectNoSidewaysScroll(page);
  });

  test('opens the authenticator app without a leave prompt', async ({ page }, testInfo) => {
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await startSetup(page);
    // The key is wired by script after the step is drawn, and so is the guard.
    await clickUntilReported(page, 'Copy key', 'Key copied.');
    const prompts: string[] = [];
    page.on('dialog', async (dialog) => {
      prompts.push(dialog.type());
      await dialog.dismiss();
    });

    await page.getByRole('link', { name: 'Open in authenticator app' }).click();

    // A prompt is raised as the click is handled and holds the page's script, so once the page has drawn two more
    // frames, any prompt has been seen.
    await page.evaluate(() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))));
    expect(prompts).toEqual([]);
    await expect(heading(page, 'Add BowlNEBA to your app')).toBeVisible();
  });

  test('turns on, keeps the codes until they are saved, then signs in with a code', async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await turnOn(page);

    for (const code of MOCK_TWO_FACTOR_RECOVERY_CODES) {
      await expect(page.getByText(code)).toBeVisible();
    }
    await expectNoSidewaysScroll(page);
    await expect(page.getByRole('button', { name: 'Sign in again' })).toBeDisabled();

    await clickUntilReported(page, 'Copy codes', 'Codes copied.');
    const [download] = await Promise.all([page.waitForEvent('download'), page.getByRole('button', { name: 'Download' }).click()]);
    expect(download.suggestedFilename()).toBe('bowlneba-recovery-codes.txt');
    expect(await readFile(await download.path(), 'utf8')).toBe(`${MOCK_TWO_FACTOR_RECOVERY_CODES.join('\n')}\n`);

    // A link is held by the app's own prompt.
    await page.getByRole('contentinfo').getByRole('link', { name: 'Contact' }).click();
    await expect(page.getByText("Leave without saving your codes? They won't be shown again.")).toBeVisible();
    await page.locator('.confirm-action-modal-cancel').click();

    // Back leaves the document, so the browser's own prompt holds it.
    const dialog = page.waitForEvent('dialog');
    await page.evaluate(() => { setTimeout(() => window.history.back(), 0); });
    const prompt = await dialog;
    expect(prompt.type()).toBe('beforeunload');
    await prompt.dismiss();
    await expect(heading(page, 'Save your recovery codes')).toBeVisible();

    await page.getByLabel('I have saved these codes').check();
    await page.getByRole('link', { name: 'Sign in again' }).click();
    await enterPassword(page, twoFactorUser('off', testInfo).email);
    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
    await page.getByRole('button', { name: 'Verify' }).click();

    await expect(page.getByRole('heading', { name: 'This session signed in with a code' })).toBeVisible();
  });

  test('keeps the new session after a reload', async ({ page }, testInfo) => {
    await signInWithPassword(page, twoFactorUser('off', testInfo).email);
    await turnOn(page);
    await page.getByLabel('I have saved these codes').check();

    await page.reload();

    await expect(page.getByRole('heading', { name: 'Sign in again to finish' })).toBeVisible();
  });

  test('makes new recovery codes', async ({ page }, testInfo) => {
    await signInWithCode(page, twoFactorUser('on', testInfo).email);
    await page.getByRole('button', { name: 'New codes' }).click();
    await expect(page.getByText('Your old codes stop working.')).toBeVisible();

    await prove(page, 'Make new codes');
    await expect(heading(page, 'Save your recovery codes')).toBeFocused();
    await page.getByLabel('I have saved these codes').check();
    await page.getByRole('button', { name: 'Done' }).click();

    await expect(page.getByText('10 of 10 left')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'This session signed in with a code' })).toBeVisible();
  });

  test('turns off and stays signed in', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await signInWithCode(page, user.email);
    await page.getByRole('button', { name: 'Turn off', exact: true }).click();

    await prove(page, 'Turn off two-factor sign-in');
    await expect(page.getByText('Two-factor sign-in is off. Your other sessions have been signed out.')).toBeVisible();
    await page.reload();

    await expect(page).toHaveURL(PAGE_URL);
    await expect(page.getByText(`Off for ${user.email}`)).toBeVisible();
  });
});

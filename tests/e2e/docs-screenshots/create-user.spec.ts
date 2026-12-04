import { test, expect } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/create-user.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * The create form has no natural "undo" step (unlike delete's cancel-confirm dialog), so this
 * script stops at the blank, pre-submit form rather than actually inviting a mock user. The
 * Set Password page is anonymous and doesn't validate its query-string token client-side, so it
 * can be captured directly with placeholder values without a real invite link.
 */

const outDir = path.join('docs', 'help', 'images', 'create-user');

test.describe.configure({ mode: 'serial' });

test.describe('create-user help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('create button + blank create form', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.CreateUser');

    await gotoInteractive(page, '/management/users');
    await page.waitForSelector('.neba-table');

    await page.screenshot({ path: path.join(outDir, 'create-button.png') });

    await page.getByRole('link', { name: 'Create user' }).click();
    await page.waitForSelector('#email');

    await page.screenshot({ path: path.join(outDir, 'create-form.png'), fullPage: true });
  });

  test('set password form', async ({ page }) => {
    await page.goto('/account/set-password?userId=01JXXXXXXXXXXXXXXXXXXXXXXXXX&token=placeholder-token');
    await page.waitForSelector('form');

    await expect(page.locator('form')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'set-password-form.png') });
  });
});

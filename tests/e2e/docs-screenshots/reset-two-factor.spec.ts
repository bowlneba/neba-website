import { test, expect } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/reset-two-factor.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * Stops at the confirmation, so nothing changes.
 */

const outDir = path.join('docs', 'help', 'images', 'reset-two-factor');

test.describe('reset-two-factor help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('edit page and confirmation', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.EditUser');
    await gotoInteractive(page, '/management/users/01JX0000000000000000000499/edit');
    await expect(page.locator('.edit-user-two-factor-state')).toHaveText('On');

    await page.screenshot({ path: path.join(outDir, 'edit-user.png') });

    await page.locator('.edit-user-two-factor').getByRole('button', { name: 'Reset two-factor' }).click();
    await expect(page.locator('.confirm-action-modal-confirm')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'confirm.png'), animations: 'disabled' });
  });
});

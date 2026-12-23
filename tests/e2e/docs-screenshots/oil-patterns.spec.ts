import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';

/**
 * Generates the screenshots embedded in docs/help/oil-patterns.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * The mock keeps nothing, so the script is safe to run again.
 */

const outDir = path.join('docs', 'help', 'images', 'oil-patterns');
const LIST = '/management/oil-patterns';

async function shot(page: Page, name: string): Promise<void> {
  await page.screenshot({ path: path.join(outDir, `${name}.png`), fullPage: true });
}

test.describe('oil-patterns help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('list, filters, add, warning, pattern page and delete', async ({ page }) => {
    await page.request.post('/__test/login?permissions=OilPatterns.View,OilPatterns.Create,OilPatterns.Edit,OilPatterns.Delete');

    await gotoInteractive(page, LIST);
    await expect(page.locator('.patterns-table tbody tr')).toHaveCount(3);
    await shot(page, 'list');

    await gotoInteractive(page, `${LIST}?minLength=35&maxRatio=6&sort=length`);
    await expect(page.locator('.patterns-table tbody tr')).toHaveCount(1);
    // The slider script draws the readouts and the blue range after the page arrives.
    await expect(page.getByText('35 ft or more')).toBeVisible();
    await shot(page, 'filtered');

    await gotoInteractive(page, `${LIST}/new`);
    await page.locator('#pattern-name').fill('Unchecked Pattern');
    await page.locator('#pattern-length').fill('40');
    await page.locator('#pattern-volume').fill('24');
    await page.locator('#pattern-left').fill('5');
    await page.locator('#pattern-right').fill('5');
    await page.locator('#pattern-right').blur();
    await shot(page, 'add');

    await page.getByRole('button', { name: 'Add pattern' }).click();
    await expect(page.getByText('Saved, but the Kegel ID was not checked.')).toBeVisible();
    await expect(page.getByText('was added.')).toBeHidden({ timeout: 15000 });
    await shot(page, 'warning');

    await gotoInteractive(page, `${LIST}/01JX0000000000000000000202`);
    await expect(page.locator('#pattern-name')).toHaveValue('Cheetah');
    await shot(page, 'pattern');

    await page.getByRole('button', { name: 'Delete pattern' }).click();
    await expect(page.getByText('This cannot be undone.')).toBeVisible();
    // The dialog fades in; this finishes the fade before the shot.
    await page.screenshot({ path: path.join(outDir, 'delete-confirm.png'), animations: 'disabled' });

    await gotoInteractive(page, `${LIST}/01JX0000000000000000000201`);
    await expect(page.getByText('Used by 1 tournament')).toBeVisible();
    await shot(page, 'delete-blocked');
  });
});

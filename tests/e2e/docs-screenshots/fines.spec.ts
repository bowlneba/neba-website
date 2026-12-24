import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { fineSetNamed, mockFineSet } from '../mock-api/mock-fines';

/**
 * Generates the screenshots embedded in docs/help/tournament-fines.md and docs/help/manage-fines.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const tournamentDir = path.join('docs', 'help', 'images', 'tournament-fines');
const manageDir = path.join('docs', 'help', 'images', 'manage-fines');
const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Fines.View,Fines.Give,Fines.Edit,Fines.Delete,Fines.Waive,Fines.RecordPayment,'
  + 'FineTemplates.Create,FineTemplates.Edit,FineTemplates.Delete';

// The dialog fades in; capture it once that has finished.
async function settle(page: Page): Promise<void> {
  await page.evaluate(async () => {
    // A cancelled animation rejects, and there is nothing left of it to wait for.
    await Promise.allSettled(document.getAnimations().map((animation) => animation.finished));
  });
}

test.describe('fines help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    for (const set of ['docs', mockFineSet('manage', 'chrome').name]) {
      await page.request.post(`${MOCK_API}/__mock/fines/reset?set=${set}`);
    }
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  test('a tournament', async ({ page }) => {
    await gotoInteractive(page, `/tournaments/${fineSetNamed('docs').open.id}/portal/fines`);
    await expect(page.getByRole('region', { name: 'Unpaid' })).toBeVisible();
    await page.screenshot({ path: path.join(tournamentDir, 'fines.png'), fullPage: true });

    await page.getByRole('button', { name: 'Give a fine' }).click();
    const dialog = page.getByRole('dialog', { name: 'Give a fine' });
    await expect(dialog.getByLabel(/^Fine/)).toBeVisible();
    await settle(page);
    await page.screenshot({ path: path.join(tournamentDir, 'give.png') });

    for (const [region, bowler, button, title, file] of [
      ['Unpaid', 'Pell', /^Mark paid/, 'Mark paid', 'mark-paid'],
      ['Unpaid', 'Pell', /^Change/, 'Change fine', 'change'],
      ['Unpaid', 'Pell', /^Waive/, 'Waive fine', 'waive'],
      ['Unpaid', 'Pell', /^Delete/, 'Delete this fine?', 'delete'],
      ['Paid or waived', 'Haddad', /^Undo payment/, 'Undo this payment?', 'undo'],
    ] as const) {
      await gotoInteractive(page, `/tournaments/${fineSetNamed('docs').open.id}/portal/fines`);
      await page.getByRole('region', { name: region }).getByRole('listitem').filter({ hasText: bowler })
        .getByRole('button', { name: button }).click();
      await expect(page.getByRole('dialog', { name: title })).toBeVisible();
      await settle(page);
      await page.screenshot({ path: path.join(tournamentDir, `${file}.png`) });
    }
  });

  test('the Management Portal', async ({ page }) => {
    const set = mockFineSet('manage', 'chrome');
    await gotoInteractive(page, `/management/fines?year=${set.year}`);
    await expect(page.getByRole('table')).toBeVisible();
    await page.screenshot({ path: path.join(manageDir, 'fines.png'), fullPage: true });

    await page.getByRole('button', { name: /^Mark paid/ }).first().click();
    await expect(page.getByRole('dialog', { name: 'Mark paid' })).toBeVisible();
    await settle(page);
    await page.screenshot({ path: path.join(manageDir, 'mark-paid.png') });

    await gotoInteractive(page, '/management/fines/list');
    await expect(page.getByRole('listitem').filter({ hasText: 'Improper shirt' })).toBeVisible();
    await page.screenshot({ path: path.join(manageDir, 'list.png'), fullPage: true });

    await page.getByRole('button', { name: 'Add a fine' }).click();
    await expect(page.getByRole('dialog', { name: 'Add a fine' })).toBeVisible();
    await settle(page);
    await page.screenshot({ path: path.join(manageDir, 'add.png') });

    await gotoInteractive(page, `/management/fines?year=${set.year}`);
    await page.getByRole('button', { name: /^Undo payment/ }).click();
    await expect(page.getByRole('dialog', { name: 'Undo this payment?' })).toBeVisible();
    await settle(page);
    await page.screenshot({ path: path.join(manageDir, 'undo.png') });
  });
});

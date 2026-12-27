import { test, expect } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { MOCK_CENTER_LANES, perProjectCertificationNumber } from '../mock-api/mock-api-server';

// Screenshots for docs/help/edit-bowling-center-lanes.md. Only the last step saves, to this run's own mock center.
const outDir = path.join('docs', 'help', 'images', 'edit-bowling-center-lanes');

test.describe('edit-bowling-center-lanes help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('view, form, refused and gap', async ({ page }) => {
    // The docs run has one project, chrome, so its center is free.
    const number = perProjectCertificationNumber(MOCK_CENTER_LANES, 'chrome');
    const shot = (name: string) => page.screenshot({ path: path.join(outDir, `${name}.png`), animations: 'disabled' });
    await page.request.post(`http://localhost:5151/__mock/addresses/reset?id=${number}`);
    await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.EditLanes');
    await gotoInteractive(page, `/management/bowling-centers/${number}`);
    await expect(page.getByRole('button', { name: 'Edit lanes' })).toBeVisible();
    await shot('view');
    await page.getByRole('button', { name: 'Edit lanes' }).click();
    await page.locator('#lane-end-0').fill('22');
    await page.getByRole('button', { name: 'Add range' }).click();
    await page.locator('#lane-start-1').fill('27');
    await page.locator('#lane-end-1').fill('60');
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();
    await shot('form');

    // The mock does not check lane rules, so the refused shot uses the form's own check.
    await page.locator('#lane-end-1').fill('');
    await page.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(page.getByText('Range 2: enter both lane numbers.')).toBeVisible();
    await shot('refused');

    await page.locator('#lane-end-1').fill('60');
    await page.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(page.locator('.record-lane-total')).toBeVisible();
    await page.getByRole('button', { name: 'Dismiss toast' }).click();
    await expect(page.locator('.neba-toast')).toHaveCount(0);
    await page.locator('.record-lane-total').scrollIntoViewIfNeeded();
    await shot('gap');
  });
});

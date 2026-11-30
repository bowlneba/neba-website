import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';

test('slow press on Replace finalist', async ({ page }) => {
  const id = '01JX00000000000000000Q2529';
  await page.request.post(`http://localhost:5151/__mock/series-advancement/reset?seriesId=${id}`);
  await page.request.post('/__test/login?permissions=Series.EditSeries,Series.ManagePayouts,Series.ManageFinale');
  await gotoInteractive(page, `/series/${id}`);
  await page.getByTestId('series-finale-panel').getByRole('button', { name: /^Replace / }).first().click();
  await expect(page.getByRole('listbox')).toBeVisible();
  const save = page.getByTestId('replace-save');
  await page.waitForTimeout(1500);
  const state = (tag: string) => page.evaluate((t) => {
    const b = document.querySelector('[data-testid=replace-save]')!.getBoundingClientRect();
    const l = document.querySelector('[role=listbox]')?.getBoundingClientRect();
    const hit = document.elementFromPoint(b.x + b.width / 2, b.y + b.height / 2);
    return `${t}: btn y=${b.y} list h=${l?.height} active=${document.activeElement?.tagName}.${document.activeElement?.className} hit=${hit?.outerHTML.slice(0, 80)}`;
  }, tag).then(console.log);
  await page.evaluate(() => ['mousedown', 'mouseup', 'click', 'focusout'].forEach((n) =>
    document.addEventListener(n, (e) => console.log(n, (e.target as HTMLElement).outerHTML.slice(0, 60)), true)));
  page.on('console', (m) => console.log('browser', m.text()));
  await state('open');
  const before = (await save.boundingBox())!;
  await page.mouse.move(before.x + before.width / 2, before.y + before.height / 2);
  await page.mouse.down();
  await page.waitForTimeout(500);
  await state('held');
  await page.mouse.up();
  await page.waitForTimeout(500);
  await state('after').catch(() => console.log('button gone'));
  await expect(page.locator('.neba-toast')).toContainText('Finalist replaced.');
});

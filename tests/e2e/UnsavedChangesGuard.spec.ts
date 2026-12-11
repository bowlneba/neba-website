import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';

// The router renders on the server only, so a component test cannot show that a real link click or Back is caught.
// Nothing here saves.
test.describe('Unsaved changes on a public page', () => {
  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=News.CreateArticle');
    await gotoInteractive(page, '/news');
    // Through the page's own link, so that Back stays within one document and the browser's own prompt plays no part.
    await page.locator('a[href$="news/new"]').first().click();
    // The guard watches only once the form is interactive, and anything typed before that is lost.
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await page.locator('#title').fill('Half written');
    await page.locator('#title').press('Tab');
  });

  test('a link asks first, Stay keeps the input, Leave goes', async ({ page }) => {
    const link = page.getByRole('contentinfo').getByRole('link', { name: 'Contact' });
    await link.click();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(page.locator('#title')).toHaveValue('Half written');
    await expect(page).toHaveURL('/news/new');

    await link.click();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page).toHaveURL('/contact');
  });

  test('Back pressed twice before the guard answers still lets Leave go', async ({ page }) => {
    // A second entry behind the form, in the same document, for the second Back to land on.
    await page.goBack();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL('/news');
    await page.evaluate(() => window.history.pushState(null, '', '/news?behind=1'));
    await page.locator('a[href$="news/new"]').first().click();
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await page.locator('#title').fill('Half written');
    await page.locator('#title').press('Tab');

    // The second press follows as soon as the guard has heard the first, before the server can answer. Waiting for the
    // address to change instead can miss it, because the guard soon puts it back.
    await page.evaluate(
      () =>
        new Promise<void>((resolve) => {
          const hold = (window as unknown as { nebaNavigationHold: { popState: (event: PopStateEvent) => void } })
            .nebaNavigationHold;
          const popState = hold.popState;
          hold.popState = (event) => {
            hold.popState = popState;
            popState(event);
            window.history.back();
            resolve();
          };
          window.history.back();
        }),
    );

    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page).not.toHaveURL('/news/new');
    await expect(page.locator('#title')).toHaveCount(0);
  });

  test('the browser Back button asks first, Stay keeps the input, Leave goes back', async ({ page }) => {
    await page.goBack();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(page.locator('#title')).toHaveValue('Half written');
    await expect(page).toHaveURL('/news/new');

    await page.goBack();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page).toHaveURL('/news');
  });
});

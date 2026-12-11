import { test, expect } from '@playwright/test';

// Login is a static page, so .NET 11 validates its form in the browser: a bad entry never posts.
test.describe('Login validation', () => {
  let posts: number;

  test.beforeEach(async ({ page }) => {
    posts = 0;
    page.on('request', (request) => {
      if (request.method() === 'POST' && request.url().includes('/account/login')) {
        posts++;
      }
    });
    await page.goto('/account/login');
  });

  test('asks for an email and password without posting the form', async ({ page }) => {
    await page.getByRole('button', { name: 'Log in' }).click();

    await expect(page.getByText('Email is required.')).toBeVisible();
    await expect(page.getByText('Password is required.')).toBeVisible();
    expect(posts).toBe(0);
  });

  test('rejects a badly formed email without posting the form', async ({ page }) => {
    await page.getByLabel('Email').fill('not-an-email');
    await page.getByLabel('Password').fill('made-up-password');
    await page.getByRole('button', { name: 'Log in' }).click();

    await expect(page.getByText('A valid email address is required.')).toBeVisible();
    expect(posts).toBe(0);
  });

  test('shows no message and no gap while the fields are valid', async ({ page }) => {
    await expect(page.locator('#email-error')).toBeHidden();
    await expect(page.locator('#password-error')).toBeHidden();
  });
});

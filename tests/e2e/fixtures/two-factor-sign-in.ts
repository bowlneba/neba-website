import type { Page, TestInfo } from '@playwright/test';

import { MOCK_TWO_FACTOR_PASSWORD, mockTwoFactorEmail, mockTwoFactorUserId, type MockTwoFactorKind } from '../mock-api/mock-two-factor';

const MOCK_API = 'http://localhost:5151';

// Each project has its own users, so projects running side by side don't change each other's two-factor state.
export function twoFactorUser(kind: MockTwoFactorKind, testInfo: TestInfo): { userId: string; email: string } {
  return { userId: mockTwoFactorUserId(kind, testInfo.project.name), email: mockTwoFactorEmail(kind, testInfo.project.name) };
}

export async function resetTwoFactorUser(page: Page, userId: string): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/two-factor/reset?userId=${userId}`);
}

export async function refuseTwoFactorRoute(page: Page, userId: string, route: string, status: number): Promise<void> {
  const query = new URLSearchParams({ userId, route, status: String(status) });
  await page.request.post(`${MOCK_API}/__mock/two-factor/refuse?${query}`);
}

export async function delayTwoFactorStatus(page: Page, userId: string, ms: number): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/two-factor/delay-status?userId=${userId}&ms=${ms}`);
}

export async function signInCodeCalls(page: Page, userId: string): Promise<number> {
  const response = await page.request.get(`${MOCK_API}/__mock/two-factor/sign-in-code-calls?userId=${userId}`);
  return ((await response.json()) as { count: number }).count;
}

// The password step on the login page the page is already on. `__test/login` sets no tokens or `amr`, so two-factor
// specs sign in here.
export async function enterPassword(page: Page, email: string): Promise<void> {
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(MOCK_TWO_FACTOR_PASSWORD);
  await page.getByRole('button', { name: 'Log in' }).click();
}

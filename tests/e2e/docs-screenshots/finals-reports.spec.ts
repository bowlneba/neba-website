import { test, expect } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { MOCK_NO_FINALS_RATIO_TOURNAMENT_ID, mockSavingReportsTournament } from '../mock-api/mock-reports';

/**
 * Generates the screenshots embedded in docs/help/finals-reports.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const dir = path.join('docs', 'help', 'images', 'finals-reports');
const MOCK_API = 'http://localhost:5151';

test.use({ viewport: { width: 1200, height: 800 } });

test('finals reports help screenshots', async ({ page }) => {
  const id = mockSavingReportsTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/reports/reset?id=${id}`);
  await page.request.post('/__test/login?permissions=Tournaments.PrintFinalsReports');

  await gotoInteractive(page, `/tournaments/${id}/portal/reports`);
  await expect(page.getByRole('button', { name: 'Save public copy of Match Play Bracket' })).toBeVisible();
  await page.screenshot({ path: path.join(dir, 'reports.png') });

  const recap = page.locator('.reports-table tbody tr', { hasText: 'Finals Recap Sheet' });
  await recap.getByRole('combobox', { name: 'Round' }).selectOption({ label: 'Round of 8' });
  await expect(recap.getByRole('status')).toContainText('not yet determined');
  await recap.screenshot({ path: path.join(dir, 'recap.png') });

  await gotoInteractive(page, `/tournaments/${MOCK_NO_FINALS_RATIO_TOURNAMENT_ID}/portal`);
  const missing = page.locator('.overview-missing');
  await expect(missing).toContainText('no at-large cut');
  await missing.screenshot({ path: path.join(dir, 'no-finals-ratio.png') });
});
// node tests/load/lane-assignments.mjs <page address> [pages]
// Opens the pages within a minute, waits for you to end the tournament, and times when each page follows.
import { chromium } from '@playwright/test';

const [address, count = '300'] = process.argv.slice(2);
const total = Number(count);
const browser = await chromium.launch();
const open = async (index) => {
  await new Promise((resolve) => setTimeout(resolve, (index * 55_000) / total));
  // A context each, so no two pages share cookies: shared ones would pin every page to one copy of the website.
  const context = await browser.newContext({ viewport: { width: 375, height: 800 } });
  await context.route(/\.(png|jpe?g|webp|woff2?)(\?|$)/, (route) => route.abort());
  const page = await context.newPage();
  await page.goto(address, { timeout: 60_000 });
  await page.locator('#lane-assignments .lane-squad').first().waitFor({ timeout: 60_000 });
  return page;
};

const opened = await Promise.allSettled(Array.from({ length: total }, (_, index) => open(index)));
const pages = opened.filter((result) => result.status === 'fulfilled').map((result) => result.value);
console.log(`${pages.length} of ${total} pages show lanes. End the tournament now.`);

const followed = await Promise.allSettled(pages.map(async (page) => {
  await page.locator('#lane-assignments').waitFor({ state: 'detached', timeout: 10 * 60_000 });
  return Date.now();
}));
const times = followed.filter((result) => result.status === 'fulfilled').map((result) => result.value);
times.sort((a, b) => a - b);
console.log(`${times.length} of ${pages.length} pages followed. Times are UTC.`);
if (times.length > 0) {
  console.log('First:', new Date(times[0]).toISOString());
  console.log('95%:', new Date(times[Math.ceil(times.length * 0.95) - 1]).toISOString());
  console.log('Last:', new Date(times.at(-1)).toISOString());
}
await browser.close();

import type { IncomingMessage, ServerResponse } from 'node:http';
import { mockTinRow } from './mock-tin-matching';

// Earnings (#297). Fixed data: nothing here reads the clock, and no spec writes to it. 2026 is the current year.
// 2026: 30 earners (two pages of 25), the threshold falls inside page 1, not ready. 2025: $600 threshold, ready.
// 2024: TaxEarningsErrors.spec.ts fails its list through /__mock/fail, so no other spec may read it.
// 2023: readiness answers after 3 s. 2022: readiness always answers 400. Any other year: no threshold, no earners.

export const MOCK_TAX_CURRENT_YEAR = 2026;
export const MOCK_TAX_NEXT_YEAR = 2027; // in the picker: it has a tournament but no threshold
export const MOCK_TAX_READY_YEAR = 2025;
export const MOCK_TAX_LIST_FAILS_YEAR = 2024;
export const MOCK_TAX_SLOW_READINESS_YEAR = 2023;
export const MOCK_TAX_READINESS_FAILS_YEAR = 2022;
export const MOCK_TAX_SLOW_READINESS_MS = 3000;

const ulid = (tail: number) => `01JX00000000000000000${tail}`;
const bowlerId = (index: number) => ulid(50000 + index);
const tournamentId = (year: number, index: number) => ulid(60000 + (year - 2000) * 10 + index);
const seriesId = (year: number) => ulid(70000 + (year - 2000));
const round2 = (value: number) => Math.round(value * 100) / 100;

// Two 2025 earners can take scholarship money. A save for the first works; for the second it is refused.
const SCHOLARSHIP_SAVES = 4;
const SCHOLARSHIP_REFUSED = 5;
export const MOCK_TAX_SCHOLARSHIP_REFUSAL = 'This bowler was over 18 when the tournament ended.';

// Made-up names, from the mockup: the help page's screenshots show them.
const NAMES = [
  'Avery Lindqvist', 'Jordan Pelletier', 'Morgan Okafor', 'Casey Brannigan', 'Riley Santangelo', 'Taylor Whitcombe',
  'Jamie Castellano', 'Quinn Ashworth', 'Drew Halvorsen', 'Reese Mancuso', 'Parker Doucette', 'Skyler Varga',
  'Rowan Pemberton', 'Emerson Kowalczyk', 'Hayden Lafleur', 'Sage Moretti', 'Kendall Bouchard', 'Logan Thibodeau',
  'Cameron Iannucci', 'Blake Szymanski', 'Dana Ferreira', 'Elliot Ouellette', 'Frankie Rossetti', 'Harper Lindgren',
  'Jesse Archambault', 'Kai Nakamura', 'Lane Gallagher', 'Micah Desrosiers', 'Noel Brzezinski', 'Robin Castonguay',
];

const TOURNAMENTS: [name: string, monthDay: string][] = [
  ['Tournament of Champions', '01-18'], ['Mixed Doubles', '02-22'], ['Senior Classic', '03-29'],
  ['Masters', '05-03'], ['Fall Doubles', '09-27'], ['Invitational', '10-25'],
];

export const mockTaxSeriesName = (year: number) => `Vincent Hall Memorial Series ${year}`;

interface Earner {
  index: number;
  tournamentPrizeMoney: number;
  seriesPayouts: number;
  hasSsnOnFile: boolean;
  leftOutReasons: string[];
}

function earner(
  index: number, tournamentPrizeMoney: number, seriesPayouts = 0,
  extra: Partial<Pick<Earner, 'hasSsnOnFile' | 'leftOutReasons'>> = {}): Earner {
  return { index, tournamentPrizeMoney, seriesPayouts, hasSsnOnFile: true, leftOutReasons: [], ...extra };
}

const NO_SSN = { hasSsnOnFile: false };
const total = (e: Earner) => round2(e.tournamentPrizeMoney + e.seriesPayouts);
const isLeftOut = (e: Earner) => e.leftOutReasons.length > 0;
const isAtOrOver = (e: Earner, threshold: number | null) => threshold !== null && total(e) >= threshold;

// Highest total first. Rows 1-12 are at or over $2,000 (row 12 exactly), so the red line falls inside page 1.
const EARNERS_2026: Earner[] = [
  earner(0, 4200, 1500), earner(1, 4065, 0, NO_SSN), earner(2, 3930),
  earner(3, 3500, 300, { ...NO_SSN, leftOutReasons: ['deceased'] }), // left out, stays above the line
  earner(4, 3660), earner(5, 3000, 500, NO_SSN), earner(6, 3255), earner(7, 3120), earner(8, 2400, 600),
  earner(9, 2850, 0, NO_SSN), earner(10, 2500),
  earner(11, 2000), // exactly the threshold: the last row above the line
  earner(12, 1995), // the first row under it
  earner(13, 1860, 0, NO_SSN), earner(14, 1725), earner(15, 1200, 400), earner(16, 1455), earner(17, 1320),
  earner(18, 1185), earner(19, 1050, 0, { leftOutReasons: ['outsideUnitedStates'] }), earner(20, 915), earner(21, 780),
  earner(22, 645, 0, NO_SSN), earner(23, 510), earner(24, 375),
  // Page 2: all under the threshold, so no line.
  earner(25, 240), earner(26, 180), earner(27, 125), earner(28, 90.5), earner(29, 40),
];

const EARNERS_2025: Earner[] = [
  earner(0, 1810, 500), earner(1, 1700, 0, NO_SSN), earner(2, 950), earner(4, 600), earner(5, 480), earner(6, 120),
];

const THREE_EARNERS: Earner[] = [earner(20, 900), earner(21, 450), earner(22, 120)];

export const MOCK_TAX_TOP_EARNER = NAMES[0];
export const MOCK_TAX_TOP_EARNER_TOURNAMENT = TOURNAMENTS[0][0];
export const MOCK_TAX_SECOND_EARNER = NAMES[1];
export const MOCK_TAX_LAST_AT_OR_OVER = NAMES[11];
export const MOCK_TAX_FIRST_UNDER = NAMES[12];
export const MOCK_TAX_SCHOLARSHIP_EARNER = NAMES[SCHOLARSHIP_SAVES];
export const MOCK_TAX_SCHOLARSHIP_REFUSED_EARNER = NAMES[SCHOLARSHIP_REFUSED];

interface ReadinessDetail {
  legacyBowlerId: number | null; bowlerId: string | null; bowlerName: string | null; step: string | null;
  reason: string | null; rowCount: number | null; date: string | null; amount: number | null;
}

function detail(fields: Partial<ReadinessDetail>): ReadinessDetail {
  return {
    legacyBowlerId: null, bowlerId: null, bowlerName: null, step: null, reason: null, rowCount: null, date: null,
    amount: null, ...fields,
  };
}

function check(
  kind: string, message: string, subject: { id: string; name: string } | null = null,
  details: ReadinessDetail[] = [], severity = 'blocking') {
  return { kind, severity, message, subjectId: subject?.id ?? null, subjectName: subject?.name ?? null, details };
}

// Messages are the API's fixed ReadinessCheckKind.Message text.
const NO_THRESHOLD = () => check('noThreshold', 'No threshold is set for this year.');

export const mockTaxEarnerName = (index: number): string | undefined => NAMES[index];

function readiness2026(): object[] {
  const series = { id: seriesId(2026), name: mockTaxSeriesName(2026) };
  return [
    check('tournamentNotFinished', 'This tournament is not finished.',
      { id: tournamentId(2026, 9), name: 'Holiday Doubles' }, [detail({ date: '2026-12-06' })]),
    check('seriesPayoutNotSettled', 'These Series payouts are not settled. The step named here is not Official.',
      series, [detail({ step: 'Finale', date: '2026-12-12' })]),
    check('seriesPlacementStale', "This Series' Placement Round is Official but marked stale. Review it.",
      series, [], 'warning'),
    check('skippedResultRows', "Some of this tournament's results could not be recorded on the website.",
      { id: tournamentId(2026, 4), name: 'Fall Doubles' }, [
        detail({ legacyBowlerId: 48213, reason: 'UnmappedBowler', rowCount: 1, amount: 150 }),
        detail({ bowlerId: bowlerId(14), bowlerName: NAMES[14], reason: 'DuplicateRows', rowCount: 2, amount: 320 }),
      ]),
    check('tinNotVerified', 'These bowlers need a 1099, and their name and SSN are not verified.', null,
      [detail({ bowlerId: bowlerId(2), bowlerName: NAMES[2] })], 'warning'),
  ];
}

interface YearData { thresholdAmount: number | null; earners: Earner[]; checks: () => object[] }

const YEARS: Record<number, YearData> = {
  2026: { thresholdAmount: 2000, earners: EARNERS_2026, checks: readiness2026 },
  2025: { thresholdAmount: 600, earners: EARNERS_2025, checks: () => [] },
  2024: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
  2023: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
  2022: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
};

const yearData = (year: number): YearData =>
  YEARS[year] ?? { thresholdAmount: null, earners: [], checks: () => [NO_THRESHOLD()] };

const sorted = (earners: Earner[]) =>
  [...earners].sort((a, b) => total(b) - total(a) || NAMES[a.index].localeCompare(NAMES[b.index]));

function summarize(year: number) {
  const { thresholdAmount, earners } = yearData(year);
  const inList = earners.filter((e) => !isLeftOut(e));
  const atOrOver = inList.filter((e) => isAtOrOver(e, thresholdAmount));
  return {
    year,
    earnerCount: earners.length,
    atOrOverCount: atOrOver.length,
    atOrOverWithoutSsnCount: atOrOver.filter((e) => !e.hasSsnOnFile).length,
    leftOutCount: earners.length - inList.length,
    // 2025 always has one, for the spec that forces its "Check all" to fail: a year no other spec checks.
    tinCheckableCount: year === 2025 ? 1
      : atOrOver.filter((e) => mockTinRow(e.index, e.hasSsnOnFile).tinStatus === 'unverified').length,
  };
}

export const MOCK_TAX_CURRENT_NO_SSN_COUNT = summarize(MOCK_TAX_CURRENT_YEAR).atOrOverWithoutSsnCount; // 3

const TAX_YEARS = [
  { year: MOCK_TAX_NEXT_YEAR, thresholdAmount: null, isCurrent: false },
  { year: MOCK_TAX_CURRENT_YEAR, thresholdAmount: 2000, isCurrent: true },
];

type EarnerFilter = (e: Earner, threshold: number | null) => boolean;

// A Map, so a query value such as "toString" cannot reach an object's built-in members.
const FILTERS = new Map<string, EarnerFilter>(Object.entries<EarnerFilter>({
  all: () => true,
  atOrOver: (e, t) => !isLeftOut(e) && isAtOrOver(e, t),
  atOrOverNoSsn: (e, t) => !isLeftOut(e) && isAtOrOver(e, t) && !e.hasSsnOnFile,
  leftOut: (e) => isLeftOut(e),
}));

function earningsPage(year: number, params: URLSearchParams): object {
  const { thresholdAmount, earners } = yearData(year);
  const requested = FILTERS.get(params.get('filter') ?? 'all');
  const filter = typeof requested === 'function' ? requested : FILTERS.get('all')!;
  const tinStatus = params.get('tinStatus');
  const matching = sorted(earners)
    .filter((e) => filter(e, thresholdAmount))
    .filter((e) => !tinStatus || mockTinRow(e.index, e.hasSsnOnFile).tinStatus === tinStatus);
  const rows = matching.map((e) => ({
    bowlerId: bowlerId(e.index),
    bowlerName: NAMES[e.index],
    total: total(e),
    tournamentPrizeMoney: e.tournamentPrizeMoney,
    seriesPayouts: e.seriesPayouts,
    isAtOrOverThreshold: isAtOrOver(e, thresholdAmount),
    hasSsnOnFile: e.hasSsnOnFile,
    ...mockTinRow(e.index, e.hasSsnOnFile),
    leftOutReasons: e.leftOutReasons,
    isEighteenOrUnder: false,
  }));
  const pageNumber = Number(params.get('page') ?? '1');
  const pageSize = Number(params.get('pageSize') ?? '25');
  return { items: rows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), totalItems: rows.length, pageNumber, pageSize };
}

function tournamentEarnings(year: number, e: Earner): object[] {
  if (e.tournamentPrizeMoney <= 0) return [];
  const first = round2(e.tournamentPrizeMoney * 0.6);
  const amounts = e.tournamentPrizeMoney >= 200 ? [first, round2(e.tournamentPrizeMoney - first)] : [e.tournamentPrizeMoney];
  return amounts.map((amount, k) => {
    const t = (e.index + k * 3) % TOURNAMENTS.length;
    const [name, monthDay] = TOURNAMENTS[t];
    return { tournamentId: tournamentId(year, t), tournamentName: name, endDate: `${year}-${monthDay}`,
      place: 1 + ((e.index + k) % 9), amount, isScholarship: false };
  }).sort((a, b) => a.endDate.localeCompare(b.endDate));
}

function bowlerSources(year: number, id: string): object | null {
  const index = NAMES.findIndex((_, i) => bowlerId(i) === id);
  if (index < 0) return null; // 404
  // A known bowler with nothing in the year gets empty lists, as the API does.
  const found = yearData(year).earners.find((e) => e.index === index);
  return {
    bowlerId: id, bowlerName: NAMES[index], year,
    canTakeScholarship: year === MOCK_TAX_READY_YEAR && (index === SCHOLARSHIP_SAVES || index === SCHOLARSHIP_REFUSED),
    tournamentEarnings: found ? tournamentEarnings(year, found) : [],
    seriesPayoutEarnings: found && found.seriesPayouts > 0
      ? [{ seriesId: seriesId(year), seriesName: mockTaxSeriesName(year), payoutDate: `${year}-11-15`,
          position: 1 + (found.index % 6), amount: found.seriesPayouts }]
      : [],
    sidePrizeEarnings: found?.index === 0
      ? [{ tournamentId: tournamentId(year, 0), tournamentName: TOURNAMENTS[0][0], endDate: `${year}-${TOURNAMENTS[0][1]}`,
          kind: 'HighSideCut', amount: 50, isScholarship: false }]
      : [],
    sideFundEarnings: [],
  };
}

function readiness(year: number): object {
  const checks = yearData(year).checks() as { severity: string }[];
  return { year, isReady: !checks.some((c) => c.severity === 'blocking'), checks };
}

export function resolveTaxReportingGetRoute(pathname: string, params: URLSearchParams): object | null {
  if (pathname === '/tax-years') return { items: TAX_YEARS, totalItems: TAX_YEARS.length };

  const match = /^\/tax-years\/(\d{4})(?:\/(.+))?$/.exec(pathname);
  if (!match) return null;
  const year = Number(match[1]);
  if (year < 2000 || year > 2100) return null; // the API answers 400; the page never asks
  const rest = match[2];

  if (rest === undefined) {
    const { thresholdAmount, earners } = yearData(year);
    return { ...summarize(year), thresholdAmount, isCurrent: year === MOCK_TAX_CURRENT_YEAR,
      totalEarnings: round2(earners.reduce((sum, e) => sum + total(e), 0)) };
  }
  if (rest === 'earnings') return earningsPage(year, params);
  if (rest === 'earnings/counts') return summarize(year); // before {bowlerId}
  if (rest === 'readiness') return readiness(year);

  const bowler = /^earnings\/([^/]+)$/.exec(rest);
  return bowler ? bowlerSources(year, bowler[1]) : null;
}

export interface TaxReportingMockServer {
  sendJson(res: ServerResponse, data: unknown): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
}

/**
 * The scholarship save, which keeps nothing, and the two readiness answers fixed per year: slow (2023) and refused
 * (2022). Returns false for anything else.
 */
export async function handleTaxReportingRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, server: TaxReportingMockServer): Promise<boolean> {
  const { pathname } = url;
  const marks = /^\/tax-years\/\d{4}\/earnings\/([^/]+)\/scholarships$/.exec(pathname);
  if (req.method === 'PUT' && marks) {
    if (marks[1] === bowlerId(SCHOLARSHIP_REFUSED)) {
      res.writeHead(409, { 'Content-Type': 'application/problem+json' });
      res.end(JSON.stringify({ status: 409, errors: [{ name: 'generalErrors', reason: MOCK_TAX_SCHOLARSHIP_REFUSAL }] }));
      return true;
    }
    res.writeHead(204);
    res.end();
    return true;
  }
  const slow = pathname === `/tax-years/${MOCK_TAX_SLOW_READINESS_YEAR}/readiness`;
  const refused = pathname === `/tax-years/${MOCK_TAX_READINESS_FAILS_YEAR}/readiness`;
  if (req.method !== 'GET' || (!slow && !refused)) return false;
  if (server.sendOverride(res, pathname)) return true;

  if (refused) {
    // A 4xx: the website retries a 5xx past the expect timeout.
    res.writeHead(400, { 'Content-Type': 'application/problem+json' });
    res.end(JSON.stringify({ status: 400, errors: [{ name: 'generalErrors', reason: 'Readiness could not be checked.' }] }));
    return true;
  }

  await new Promise<void>((resolve) => setTimeout(resolve, MOCK_TAX_SLOW_READINESS_MS));
  server.sendJson(res, readiness(MOCK_TAX_SLOW_READINESS_YEAR));
  return true;
}

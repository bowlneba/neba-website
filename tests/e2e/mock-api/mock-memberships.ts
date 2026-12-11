// Membership dashboard (#304). Fixed data: nothing here reads the clock, and no spec writes to it. "Today" is
// 15 June 2026. 2026 is the current year, with 47 bowlers not renewed (two pages of 25). 2025 is the earlier year: no
// 2024 memberships to compare or to renew. Any other year from 1900 to 2100: no data.

export const MOCK_MEMBERSHIP_CURRENT_YEAR = 2026;
export const MOCK_MEMBERSHIP_PRIOR_YEAR = 2025;
export const MOCK_MEMBERSHIP_NOT_RENEWED = 47;

// Members by yearly type code. The total is the sum of the types not excluded.
const TYPE_COUNTS: Record<number, Record<string, number>> = {
  2026: { NEW: 80, RENEWAL: 820, MILITARY: 20, HONORARY: 12, TIME_HONORED: 55, COURTESY: 0 },
  2025: { NEW: 95, RENEWAL: 840, MILITARY: 22, HONORARY: 12, TIME_HONORED: 51, COURTESY: 3 },
};

export const MOCK_MEMBERSHIP_TOTAL = 987;
export const MOCK_MEMBERSHIP_PRIOR_AT_SAME_DATE = 952;
export const MOCK_MEMBERSHIP_TOTAL_WITHOUT_RENEWAL = 167;
export const MOCK_MEMBERSHIP_PRIOR_YEAR_TOTAL = 1023;
export const MOCK_MEMBERSHIP_NEW_MEMBERS = 80;
export const MOCK_MEMBERSHIP_NEW_RETURNED = 51;

// The share of a year's members by the end of each month, November of the year before through December.
const GROWTH = [0.18, 0.3, 0.52, 0.66, 0.76, 0.83, 0.89, 1, 1, 1, 1, 1, 1, 1];
const PAST_GROWTH = [0.18, 0.3, 0.5, 0.63, 0.73, 0.8, 0.86, 0.91, 0.93, 0.95, 0.97, 0.98, 0.99, 1];
const MONTHS_STARTED_IN_CURRENT_YEAR = 8; // November through June

// CT, MA, RI, NH, ME, VT, Other; Unknown takes what is left, so the rows always add up to the total.
const STATE_SHARES: [state: string, share: number][] = [
  ['MA', 0.38], ['CT', 0.29], ['RI', 0.12], ['NH', 0.09], ['ME', 0.05], ['VT', 0.02], ['Other', 0.03],
];

// Made-up names: the help page's screenshots show them.
const LAST_NAMES = [
  'Lindqvist', 'Pelletier', 'Okafor', 'Brannigan', 'Santangelo', 'Whitcombe', 'Castellano', 'Ashworth',
  'Halvorsen', 'Mancuso', 'Doucette', 'Varga', 'Pemberton', 'Kowalczyk', 'Lafleur', 'Moretti',
];
const FIRST_NAMES = ['Avery', 'Jordan', 'Morgan'];

export const mockNonRenewalName = (index: number) =>
  `${LAST_NAMES[index % LAST_NAMES.length]}, ${FIRST_NAMES[Math.floor(index / LAST_NAMES.length)]}`;

// Most tournaments first, never under 3.
const NON_RENEWALS = Array.from({ length: MOCK_MEMBERSHIP_NOT_RENEWED }, (_, index) => ({
  bowlerId: `01JX00000000000000000${80000 + index}`,
  bowlerName: mockNonRenewalName(index),
  tournaments: 11 - Math.floor(index / 6),
}));

const monthEnd = (year: number, offset: number) =>
  new Date(Date.UTC(year - 1, 11 + offset, 0)).toISOString().slice(0, 10);

const totalOf = (year: number, excluded: string[]) =>
  Object.entries(TYPE_COUNTS[year] ?? {})
    .filter(([code]) => !excluded.includes(code))
    .reduce((sum, [, count]) => sum + count, 0);

function memberCounts(year: number, excluded: string[]) {
  const isCurrent = year === MOCK_MEMBERSHIP_CURRENT_YEAR;
  const total = totalOf(year, excluded);
  const priorFinal = totalOf(year - 1, excluded);
  const hasData = total > 0;
  const hasPrior = priorFinal > 0;

  let states: { state: string; count: number }[] = [];
  if (hasData) {
    const rows = STATE_SHARES.map(([state, share]) => ({ state, count: Math.floor(total * share) }));
    states = [...rows, { state: 'Unknown', count: total - rows.reduce((sum, row) => sum + row.count, 0) }];
  }

  return {
    asOf: isCurrent ? '2026-06-15' : `${year}-12-31`,
    total: hasData ? total : null,
    priorTotalAtSameDate: hasPrior
      ? Math.round((priorFinal * MOCK_MEMBERSHIP_PRIOR_AT_SAME_DATE) / totalOf(MOCK_MEMBERSHIP_PRIOR_YEAR, []))
      : null,
    months: GROWTH.map((share, offset) => {
      const started = !isCurrent || offset < MONTHS_STARTED_IN_CURRENT_YEAR;
      const growth = isCurrent ? share : PAST_GROWTH[offset];
      return {
        monthEnd: monthEnd(year, offset),
        count: hasData && started ? Math.round(total * growth) : null,
        priorCount: hasPrior ? Math.round(priorFinal * PAST_GROWTH[offset]) : null,
      };
    }),
    states,
  };
}

function nonRenewalsPage(year: number, params: URLSearchParams) {
  const page = Number(params.get('page') ?? 1);
  const pageSize = Number(params.get('pageSize') ?? 25);
  const all = year === MOCK_MEMBERSHIP_CURRENT_YEAR ? NON_RENEWALS : [];

  return {
    items: all.slice((page - 1) * pageSize, page * pageSize),
    totalItems: all.length,
    pageNumber: page,
    pageSize,
  };
}

function firstSeasonCounts(year: number) {
  if (year === MOCK_MEMBERSHIP_CURRENT_YEAR) {
    return { newMembers: MOCK_MEMBERSHIP_NEW_MEMBERS, bowledTwoOrMore: MOCK_MEMBERSHIP_NEW_RETURNED };
  }
  if (year === MOCK_MEMBERSHIP_PRIOR_YEAR) return { newMembers: 95, bowledTwoOrMore: 62 };
  return { newMembers: 0, bowledTwoOrMore: null };
}

export function resolveMembershipGetRoute(pathname: string, params: URLSearchParams): object | null {
  if (pathname === '/membership-years') {
    const items = [MOCK_MEMBERSHIP_CURRENT_YEAR, MOCK_MEMBERSHIP_PRIOR_YEAR].map((year) => ({
      year,
      isCurrent: year === MOCK_MEMBERSHIP_CURRENT_YEAR,
      hasSeasonStatistics: true,
    }));
    return { items, totalItems: items.length };
  }

  const match = /^\/membership-years\/(\d{4})\/(member-counts|non-renewals|first-season-counts)$/.exec(pathname);
  if (!match) return null;
  const year = Number(match[1]);
  if (year < 1900 || year > 2100) return null; // the API answers 400; the page never asks

  if (match[2] === 'member-counts') return memberCounts(year, params.getAll('excludeType'));
  if (match[2] === 'non-renewals') return nonRenewalsPage(year, params);
  return firstSeasonCounts(year);
}

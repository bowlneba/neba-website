// Prize list (#317). PortalPrizeList.spec.ts reads MOCK_PRIZE_LIST_TOURNAMENT_ID and never writes it. Saving and making
// write a tournament of the project's own; POST /__mock/prize-list/reset?id= puts it back.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

export const MOCK_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031700';
export const MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031701';
export const MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031702';

const savingId = (index: number) => `01JX000000000000000003171${index}`;
const failingId = (fails: 'load' | 'save' | 'make', index: number) =>
  `01JX00000000000000000317${{ load: 2, save: 3, make: 4 }[fails]}${index}`;
const WRITABLE_IDS = new Set(E2E_PROJECT_NAMES.flatMap((_, index) =>
  [savingId(index), failingId('save', index), failingId('make', index), failingId('load', index)]));

export const mockSavingPrizeListTournament = (projectName: string) => savingId(e2eProjectIndex(projectName));
export const mockFailingPrizeListTournament = (fails: 'load' | 'save' | 'make', projectName: string) =>
  failingId(fails, e2eProjectIndex(projectName));

const bowlerId = (n: number) => `01JX000000000000000003179${n}`;
const bowler = (n: number, name: string, total: number, minor = false) =>
  ({ bowlerId: bowlerId(n), name, mayTakeScholarship: minor, qualifyingTotal: total, isRemoved: false });

const BOWLERS = [
  bowler(1, 'Alex Kim', 1121), bowler(2, 'Dana Ruiz', 1187), bowler(3, 'Chris Vale', 1098, true),
  bowler(4, 'Sam Ortiz', 1164), bowler(5, 'Morgan Lee', 1076), bowler(6, 'Pat Quinn', 1042),
  bowler(7, 'Jo Bennett', 1042, true), bowler(8, 'Ray Holt', 1017),
];

const place = (n: number, position: number, money: number, points: number, isScholarship = false) => {
  const who = BOWLERS[n - 1];
  return { place: position, bowlerId: who.bowlerId, name: who.name, qualifyingTotal: who.qualifyingTotal, points,
    placeMoney: money, recordedMoney: money, championsEntry: position === 1, isScholarship };
};

const prize = (kind: string, n: number, extra: object = {}) =>
  ({ kind, bowlerId: bowlerId(n), isScholarship: false, ...extra });

interface SavedState { savedAtUtc?: string; highSideCutTotal?: number; sidePrizes: object[]; madeAtUtc?: string; outOfDate: boolean }
const saved = new Map<string, SavedState>();

function suggestionsFor(doubles: boolean) {
  if (doubles) return [prize('TitleEntryCash', 5, { amount: 100 })];

  return [
    prize('TitleEntryCash', 1, { amount: 100 }),
    prize('HighQualifier', 2, { amount: 75 }),
    prize('Ball', 5, { ballReason: 'FirstOut' }),
    prize('HighSideCut', 6),
    prize('HighSideCut', 7, { isScholarship: true }),
  ];
}

function listFor(id: string): object | null {
  const doubles = id === MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID;
  const closed = id === MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID;
  if (!doubles && !closed && id !== MOCK_PRIZE_LIST_TOURNAMENT_ID && !WRITABLE_IDS.has(id)) return null;

  const state = saved.get(id);
  const copy = state?.madeAtUtc
    ? { artifactId: '01JX0000000000000000031780', madeAtUtc: state.madeAtUtc, isOutOfDate: state.outOfDate }
    : undefined;

  return {
    isOpen: !closed,
    tournamentType: doubles ? 'Doubles' : 'Singles',
    teamSize: doubles ? 2 : 1,
    titleEligible: true,
    savedAtUtc: state?.savedAtUtc,
    highSideCutTotal: state?.highSideCutTotal,
    defaultTitleEntryCash: 100,
    sidePrizes: state?.sidePrizes ?? [],
    suggestions: closed ? [] : suggestionsFor(doubles),
    sideCutCandidates: doubles ? [] : [
      { bowlerId: bowlerId(6), total: 1042, sideCutName: 'Senior' },
      { bowlerId: bowlerId(7), total: 1042, sideCutName: 'Women' },
      { bowlerId: bowlerId(8), total: 1017, sideCutName: 'Super Senior' },
    ],
    bowlers: BOWLERS,
    unusedEntryHolders: [],
    placePrizes: doubles
      ? [place(1, 1, 600, 50), place(5, 1, 600, 50)]
      : [place(1, 1, 1300, 100), place(2, 2, 775, 95), place(3, 3, 450, 85, true), place(4, 4, 300, 80)],
    titleWinners: [
      { bowlerId: bowlerId(1), earlierTitleName: doubles ? undefined : 'Spring Open', earlierTitleEndDate: doubles ? undefined : '2026-04-11' },
      ...(doubles ? [{ bowlerId: bowlerId(5), earlierTitleName: 'Spring Open', earlierTitleEndDate: '2026-04-11' }] : []),
    ],
    publicCopy: copy,
    usbcCopy: copy,
  };
}

/** The tournament page's facts for a prize list tournament, or null. */
export function mockPrizeListTournament(id: string) {
  if (!listFor(id)) return null;
  const doubles = id === MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID;
  return {
    id, name: doubles ? 'Mock Prize Doubles' : 'Mock Prize Singles', startDate: '2026-10-17', endDate: '2026-10-18',
    status: id === MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID ? 'Scheduled' : 'Completed',
    tournamentType: doubles ? 'Doubles' : 'Singles', teamSize: doubles ? 2 : 1,
  };
}

interface PrizeListHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
}

const KINDS = ['', 'HighQualifier', 'HighSideCut', 'Ball', 'TitleEntryCash', 'UnusedEntry'];
const REASONS = ['', 'FirstOut', 'Raffle', 'Other'];

export async function handlePrizeListRequest(
  req: IncomingMessage, res: ServerResponse, requestUrl: URL, helpers: PrizeListHelpers,
): Promise<boolean> {
  if (req.method === 'POST' && requestUrl.pathname === '/__mock/prize-list/reset') {
    saved.delete(requestUrl.searchParams.get('id') ?? '');
    res.writeHead(200);
    res.end();
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/prize-list(\/saved-copies)?$/.exec(requestUrl.pathname);
  if (!match) return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, id, copies] = match;

  if (req.method === 'GET' && !copies) {
    const list = listFor(id);
    helpers.sendJson(res, list ?? { status: 404 }, list ? 200 : 404);
    return true;
  }

  if (req.method !== 'PUT') return false;

  if (copies) {
    const state = saved.get(id) ?? { sidePrizes: [], outOfDate: false };
    saved.set(id, { ...state, madeAtUtc: '2026-10-19T18:15:00Z', outOfDate: false });
    const made = { artifactId: '01JX0000000000000000031780', madeAtUtc: '2026-10-19T18:15:00Z', isOutOfDate: false };
    helpers.sendJson(res, { public: made, usbc: made });
    return true;
  }

  const body = await helpers.readBody(req);
  helpers.record(requestUrl.pathname, body);
  const input = JSON.parse(body).prizeList as {
    highSideCutTotal?: number;
    sidePrizes: { kind: number; ballReason?: number; bowlerId: string; amount?: number; isScholarship: boolean }[];
  };
  const winners = input.sidePrizes.filter((p) => p.kind === 2).length;
  saved.set(id, {
    savedAtUtc: '2026-10-19T18:14:00Z',
    highSideCutTotal: input.highSideCutTotal,
    sidePrizes: input.sidePrizes.map((p) => ({
      ...p,
      kind: KINDS[p.kind],
      ballReason: p.ballReason ? REASONS[p.ballReason] : undefined,
      amount: p.kind === 2 ? Math.ceil((input.highSideCutTotal ?? 0) / winners) : p.amount,
    })),
    madeAtUtc: saved.get(id)?.madeAtUtc,
    outOfDate: Boolean(saved.get(id)?.madeAtUtc),
  });
  res.writeHead(204);
  res.end();
  return true;
}

import type { IncomingMessage, ServerResponse } from 'node:http';
import { mockTaxEarnerName } from './mock-tax-reporting';

// Pay for work, for the 1099-NEC (#301). One data set per year, built on first use, changed by writes and restored by
// POST /__mock/tax-pay/reset?year=. Each spec owns its years, so the specs that run beside each other never meet:
//   2021 add, edit, remove, rate, guard (3 payees, final count, in progress)
//   2016 start from last year (empty). 2015, its last year: three payees, one of them has died
//   2019 warnings (count not final, one marked amount)
//   2010 nothing at all, and nothing the year before
//   2013 refusals: the entry count answers 400
// Any other year: no payees, a final count of 150 entries. Writes also answer 403 for a bearer token that lists
// permissions without Tax.EnterPay (the specs sign in with /__test/login, which sends none, so the website's own
// policy is the only gate there).
export const MOCK_PAY_YEAR = 2021;
export const MOCK_PAY_FOLLOW_UP_YEAR = 2016;
export const MOCK_PAY_WARNINGS_YEAR = 2019;
export const MOCK_PAY_EMPTY_YEAR = 2010;
export const MOCK_PAY_ERRORS_YEAR = 2013;
const STARTER_SOURCE_YEAR = MOCK_PAY_FOLLOW_UP_YEAR - 1;

const MAX_AMOUNT = 9_999_999.99;
const THRESHOLD = 2000;
const AT = '2027-01-09T19:14:00+00:00';
const NOW = '2027-01-10T15:00:00+00:00';
const STAFF = 'Dana Reyes';

const ulid = (tail: number) => `01JX00000000000000000${tail}`;
const bowlerId = (index: number) => ulid(50000 + index);
const tournamentId = (year: number, index: number) => ulid(80000 + (year - 2000) * 10 + index);
const nameOf = (index: number) => mockTaxEarnerName(index)!;

export const MOCK_PAY_FIRST = nameOf(0); // 4,800.00; first in name order
export const MOCK_PAY_SECOND = nameOf(1); // 3,150.00; its 1099-NEC is filed
export const MOCK_PAY_BELOW = nameOf(2); // 650.00, under the threshold
export const MOCK_PAY_DECEASED = nameOf(3); // paid last year, has since died
export const MOCK_PAY_UNFINISHED = 'Mock Fall Singles';
export const MOCK_PAY_NO_COUNT = 'Mock Baker Classic';
export const MOCK_PAY_FINAL_TOTAL = 150;

interface Tournament {
  tournamentId: string; name: string; endDate: string; type: string; entries: number | null; source: string;
  gap: string | null;
}

interface PayRow {
  bowlerId: string; bowlerName: string; amount: number; entryCountWhenSet: number; enteredByName: string;
  enteredAtUtc: string; version: number; canBeChosen: boolean; returnStatus: string | null; needsCorrection: boolean;
}

interface YearState {
  amounts: PayRow[];
  complete: { byName: string; atUtc: string } | null;
  tournaments: Tournament[];
}

function tournament(
  year: number, index: number, name: string, date: string, type: string, entries: number | null,
  extra: Partial<Tournament> = {}): Tournament {
  return {
    tournamentId: tournamentId(year, index), name, endDate: `${year}-${date}`, type, entries,
    source: type === 'Baker' ? 'softwareCheckIns' : 'squadScores', gap: null, ...extra,
  };
}

// 48 + 62 + 40 = 150
const finalTournaments = (year: number): Tournament[] => [
  tournament(year, 0, 'Mock Spring Singles', '03-13', 'Singles', 48),
  tournament(year, 1, 'Mock Summer Doubles', '06-12', 'Doubles', 62),
  tournament(year, 2, 'Mock Baker Open', '09-18', 'Baker', 40),
];

// 48 + 62 = 110; one tournament not finished, one Baker with no count.
const gapTournaments = (year: number): Tournament[] => [
  tournament(year, 0, 'Mock Spring Singles', '03-13', 'Singles', 48),
  tournament(year, 1, 'Mock Summer Doubles', '06-12', 'Doubles', 62),
  tournament(year, 2, MOCK_PAY_UNFINISHED, '10-02', 'Singles', 0, { gap: 'unfinished' }),
  tournament(year, 3, MOCK_PAY_NO_COUNT, '10-16', 'Baker', null, { gap: 'countMissing' }),
];

let versions = 100;

function row(index: number, amount: number, extra: Partial<PayRow> = {}): PayRow {
  return {
    bowlerId: bowlerId(index), bowlerName: nameOf(index), amount, entryCountWhenSet: MOCK_PAY_FINAL_TOTAL,
    enteredByName: STAFF, enteredAtUtc: AT, version: ++versions, canBeChosen: true, returnStatus: null,
    needsCorrection: false, ...extra,
  };
}

function seed(year: number): YearState {
  const state: YearState = { amounts: [], complete: null, tournaments: finalTournaments(year) };

  switch (year) {
    case MOCK_PAY_YEAR:
      state.amounts = [row(0, 4800), row(1, 3150, { returnStatus: 'filed' }), row(2, 650)];
      break;
    case STARTER_SOURCE_YEAR:
      state.amounts = [row(0, 4000), row(1, 3000), row(3, 2000, { canBeChosen: false })];
      state.complete = { byName: STAFF, atUtc: AT };
      break;
    case MOCK_PAY_WARNINGS_YEAR:
      state.tournaments = gapTournaments(year);
      state.amounts = [row(0, 2400, { entryCountWhenSet: 95 })]; // 95 was the count; now 110
      break;
    case MOCK_PAY_ERRORS_YEAR:
      state.amounts = [row(0, 1500)];
      break;
    default:
      break;
  }

  return state;
}

const years = new Map<number, YearState>();
const forbidden = new Set<number>();
const writes = new Map<number, number>();

function stateOf(year: number): YearState {
  let state = years.get(year);
  if (!state) {
    state = seed(year);
    years.set(year, state);
  }

  return state;
}

const total = (state: YearState) => state.tournaments.reduce((sum, t) => sum + (t.entries ?? 0), 0);
const isFinal = (state: YearState) => state.tournaments.every((t) => !t.gap);
// A starting-list bowler is not in the picker's results, but last year's list names them.
const knownName = (id: string) =>
  [...years.values()].flatMap((state) => state.amounts).find((a) => a.bowlerId === id)?.bowlerName;
const byName = (left: PayRow, right: PayRow) => left.bowlerName.localeCompare(right.bowlerName);

function payResponse(year: number): object {
  const state = stateOf(year);
  const current = total(state);
  const amounts = state.amounts.map((a) => ({ ...a, isCountChanged: a.entryCountWhenSet !== current })).sort(byName);

  return {
    year, threshold: THRESHOLD, isComplete: state.complete !== null, completedByName: state.complete?.byName ?? null,
    completedAtUtc: state.complete?.atUtc ?? null, hasMarkedAmounts: amounts.some((a) => a.isCountChanged), amounts,
  };
}

function countResponse(year: number): object {
  const state = stateOf(year);
  return { year, totalEntries: total(state), isFinal: isFinal(state), tournaments: state.tournaments };
}

export interface TaxPayMockDeps {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown, statusCode?: number): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
  bowlerName(id: string): string | undefined;
}

function sendEmpty(res: ServerResponse, status: number): true {
  res.writeHead(status);
  res.end();
  return true;
}

function sendProblem(res: ServerResponse, status: number, reason: string, name = 'generalErrors'): true {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, errors: [{ name, reason }] }));
  return true;
}

const conflict = (res: ServerResponse, reason: string) => sendProblem(res, 409, reason);

// A token that lists permissions without Tax.EnterPay. No token (the specs' sign-in) or no list: not decided here.
function lacksEnterPay(req: IncomingMessage): boolean {
  const payload = req.headers.authorization?.split('.')[1];
  if (!payload) return false;
  const claims = JSON.parse(Buffer.from(payload, 'base64url').toString()) as { permission?: string | string[] };
  if (!claims.permission) return false;
  return !([] as string[]).concat(claims.permission).includes('Tax.EnterPay');
}

function isAmount(amount: unknown): amount is number {
  return typeof amount === 'number' && amount > 0 && amount <= MAX_AMOUNT
    && Math.abs(amount * 100 - Math.round(amount * 100)) < 1e-6;
}

// The specs' own controls, not part of the API.
function handleControl(req: IncomingMessage, res: ServerResponse, url: URL): boolean {
  const year = Number(url.searchParams.get('year'));

  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/reset') {
    years.delete(year);
    forbidden.delete(year);
    writes.delete(year);
    return sendEmpty(res, 204);
  }

  // Another tab saved the row: the version moves on, so a save with the old one is stale.
  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/bump') {
    const found = stateOf(year).amounts.find((a) => a.bowlerName === url.searchParams.get('name'));
    if (found) found.version = ++versions;
    return sendEmpty(res, 204);
  }

  // Every write in this year answers a plain 403, as an API call from someone without Tax.EnterPay does.
  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/forbid') {
    forbidden.add(year);
    return sendEmpty(res, 204);
  }

  // How many write requests reached the mock for this year: the rate box and a starting list must send none.
  if (req.method === 'GET' && url.pathname === '/__mock/tax-pay/writes') {
    return sendJsonControl(res, { writes: writes.get(year) ?? 0 });
  }

  return false;
}

function sendJsonControl(res: ServerResponse, data: object): true {
  res.writeHead(200, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify(data));
  return true;
}

const PAY_ROUTE = /^\/tax-years\/(\d{4})\/pay(?:\/(entry-count|completion)|\/amounts\/([^/]+))?$/;

// Why a save cannot go ahead against the version the caller read, or null. No current version means no amount yet.
function versionRefusal(current: number | undefined, expected: number | null): string | null {
  const changed = 'The amount changed or was removed. Reload and try again.';
  if (current === undefined) return expected === null ? null : changed;
  if (expected === null) return 'This bowler already has an amount for the year. Reload and change it.';
  return current === expected ? null : changed;
}

async function putAmount(
  req: IncomingMessage, res: ServerResponse, year: number, id: string, pathname: string,
  deps: TaxPayMockDeps): Promise<true> {
  const body = await deps.readBody(req);
  const input = JSON.parse(body) as { pay?: { amount?: unknown; expectedVersion?: number | null } };
  const amount = input.pay?.amount;
  const expected = input.pay?.expectedVersion ?? null;
  if (!isAmount(amount)) {
    return sendProblem(res, 400, 'Amount must be above zero, in whole cents, and at most 9,999,999.99.', 'pay.amount');
  }

  deps.record(`PUT ${pathname}`, body);
  const state = stateOf(year);
  const existing = state.amounts.find((a) => a.bowlerId === id);

  const refusal = versionRefusal(existing?.version, expected);
  if (refusal) return conflict(res, refusal);

  const current = total(state);
  const valueChanged = existing?.amount !== amount;
  let saved = existing;

  if (existing) {
    Object.assign(existing, {
      amount, entryCountWhenSet: current, enteredByName: STAFF, enteredAtUtc: NOW, version: ++versions,
    });
  } else {
    saved = {
      bowlerId: id, bowlerName: deps.bowlerName(id) ?? knownName(id) ?? 'Added Bowler', amount, entryCountWhenSet: current,
      enteredByName: STAFF, enteredAtUtc: NOW, version: ++versions, canBeChosen: true, returnStatus: null,
      needsCorrection: false,
    };
    state.amounts.push(saved);
  }

  // An add or a changed value reopens a completed year. Saving the same value does not.
  const yearReopened = valueChanged && state.complete !== null;
  if (yearReopened) state.complete = null;

  deps.sendJson(res, {
    amount, entryCountWhenSet: current, enteredByName: STAFF, enteredAtUtc: NOW, version: saved!.version, yearReopened,
  });
  return true;
}

function deleteAmount(res: ServerResponse, year: number, id: string, url: URL, deps: TaxPayMockDeps): true {
  const version = Number(url.searchParams.get('version'));
  if (!url.searchParams.has('version')) return sendProblem(res, 400, 'Version is required.', 'version');

  deps.record(`DELETE ${url.pathname}`, JSON.stringify({ version }));
  const state = stateOf(year);
  const existing = state.amounts.find((a) => a.bowlerId === id);
  if (!existing) return sendEmpty(res, 204); // already gone
  if (existing.version !== version) return conflict(res, 'The amount changed or was removed. Reload and try again.');

  state.amounts = state.amounts.filter((a) => a !== existing);
  state.complete = null;
  return sendEmpty(res, 204);
}

async function putCompletion(
  req: IncomingMessage, res: ServerResponse, year: number, pathname: string, deps: TaxPayMockDeps): Promise<true> {
  const body = await deps.readBody(req);
  deps.record(`PUT ${pathname}`, body);
  const acknowledged = (JSON.parse(body) as { completion?: { acknowledgeWarnings?: boolean } })
    .completion?.acknowledgeWarnings === true;
  const state = stateOf(year);

  if (state.complete) {
    deps.sendJson(res, { completedByName: state.complete.byName, completedAtUtc: state.complete.atUtc });
    return true;
  }

  const current = total(state);
  const hasWarnings = !isFinal(state) || state.amounts.some((a) => a.entryCountWhenSet !== current);
  if (hasWarnings && !acknowledged) {
    return conflict(res, 'The count is not final or an amount is marked. Confirm to mark the year complete.');
  }

  state.complete = { byName: STAFF, atUtc: NOW };
  deps.sendJson(res, { completedByName: STAFF, completedAtUtc: NOW });
  return true;
}

// Every write is counted, then refused without the permission.
async function handleWrite(
  req: IncomingMessage, res: ServerResponse, year: number, id: string | undefined, url: URL,
  deps: TaxPayMockDeps): Promise<true> {
  writes.set(year, (writes.get(year) ?? 0) + 1);
  if (lacksEnterPay(req) || forbidden.has(year)) return sendEmpty(res, 403); // plain: no permission

  if (req.method === 'DELETE') return deleteAmount(res, year, id!, url, deps);
  if (id) return putAmount(req, res, year, id, url.pathname, deps);
  return putCompletion(req, res, year, url.pathname, deps);
}

export async function handleTaxPayRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, deps: TaxPayMockDeps): Promise<boolean> {
  const { pathname } = url;
  if (pathname.startsWith('/__mock/tax-pay/')) return handleControl(req, res, url);

  const match = PAY_ROUTE.exec(pathname);
  if (!match) return false;
  if (deps.sendOverride(res, pathname)) return true;

  const year = Number(match[1]);
  const part = match[2];
  const id = match[3];

  if (req.method === 'GET' && !part && !id) {
    deps.sendJson(res, payResponse(year));
    return true;
  }

  if (req.method === 'GET' && part === 'entry-count') {
    // A 4xx, never a 5xx: a 5xx is retried past the specs' timeout.
    if (year === MOCK_PAY_ERRORS_YEAR) return sendProblem(res, 400, 'The entry count could not be read.');
    deps.sendJson(res, countResponse(year));
    return true;
  }

  const isWrite = (req.method === 'PUT' && (part === 'completion' || id)) || (req.method === 'DELETE' && id);
  return isWrite ? handleWrite(req, res, year, id, url, deps) : sendEmpty(res, 404);
}

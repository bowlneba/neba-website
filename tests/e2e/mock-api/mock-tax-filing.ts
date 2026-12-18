import type { IncomingMessage, ServerResponse } from 'node:http';
import { mockTaxEarnerName } from './mock-tax-reporting';

// 1099 Filing (#298). One data set per year, changed by writes and restored by /__mock/tax-filing/reset?year=.
// 2025: review to filed. 2024: follow up, one out-of-date draft. 2018: refusals and a failed File. 2017: nobody.
// Counts are zero unless a spec sets them, so Home shows no filing line by default.
// 1099-NEC (#301). State is keyed by (form, year). Every control and route takes the form; MISC stays the default.
// 2015: NEC ready, two candidates and one accepted return that needs a correction. 2014: NEC with pay not marked
// complete. Any other year: NEC with nobody (2017 is the empty year for both forms).
export const MOCK_FILING_YEAR = 2025;
export const MOCK_FILING_FOLLOW_UP_YEAR = 2024;
export const MOCK_FILING_PROBLEM_YEAR = 2018;
export const MOCK_FILING_EMPTY_YEAR = 2017;
export const MOCK_FILING_NEC_YEAR = 2015;
export const MOCK_FILING_NEC_BLOCKED_YEAR = 2014;

type Form = 'misc' | 'nec';
const formOf = (value: string | null | undefined): Form => (value === 'nec' || value === '1099-nec' ? 'nec' : 'misc');
const keyOf = (form: Form, year: number) => `${form}:${year}`;

// NEC IRS deadline: Jan 31 of the next year, moved to the Monday when it falls on a weekend. Jan 31, 2016 is a
// Sunday and Jan 31, 2015 a Saturday. No other year's deadline is read by a spec.
const NEC_IRS_DEADLINE: Record<number, string> = { 2015: '2016-02-01', 2014: '2015-02-02' };

const AT = '2027-01-10T15:00:00+00:00';
const bowlerId = (index: number) => `01JX00000000000000000${50000 + index}`;
const bowlerName = (index: number) => mockTaxEarnerName(index)!;

export const MOCK_FILING_CLEAN = mockTaxEarnerName(0)!;
export const MOCK_FILING_NEEDS_REASON = mockTaxEarnerName(1)!;
export const MOCK_FILING_BLOCKED = mockTaxEarnerName(2)!;
export const MOCK_FILING_LEFT_OUT = mockTaxEarnerName(3)!;
export const MOCK_FILING_STALE = mockTaxEarnerName(4)!;
export const MOCK_FILING_FILED = mockTaxEarnerName(5)!;
export const MOCK_FILING_CHANGED = mockTaxEarnerName(6)!;

interface Candidate {
  bowlerId: string; bowlerName: string; tournamentPrizeMoney: number; seriesPayouts: number; totalAmount: number;
  pay: number;
  tinStatus: string; mailingCheck: string; delivery: string; needsReason: boolean; verifyFirst: boolean;
  blockReasons: string[];
}

interface Return {
  returnId: string; bowlerId: string; bowlerName: string; status: string; totalAmount: number; delivery: string;
  onlineAccessStatus: string | null; consentStatus: string | null; mailedCopyStatus: string | null;
  mailOrderedAtUtc: string | null; mailRequestedAtUtc: string | null; isOutOfDate: boolean; outOfDateReasons: string[];
  currentTotalAmount: number | null; currentTournamentPrizeMoney: number | null; currentSeriesPayouts: number | null;
  needsCorrection: boolean; canDiscard: boolean; canOrderMail: boolean; errorCode: string | null;
  errorField: string | null;
  pay: number; currentPay: number | null;
}

interface Filing {
  filingId: string; form: Form; year: number; kind: 'prepare' | 'file'; state: string; failureCode: string | null;
  returnIds: string[];
}

interface YearState {
  form: Form;
  ready: boolean;
  candidates: Candidate[];
  blocked: Candidate[];
  leftOut: object[];
  returns: Return[];
  latest: Filing | null;
}

let issued = 0;
const nextId = (kind: 'TR' | 'TF') => `01JX${kind}${String(++issued).padStart(20, '0')}`;

function candidate(index: number, extra: Partial<Candidate> = {}): Candidate {
  return {
    bowlerId: bowlerId(index), bowlerName: bowlerName(index), tournamentPrizeMoney: 2500, seriesPayouts: 0, pay: 0,
    totalAmount: 2500, tinStatus: 'verified', mailingCheck: 'verified', delivery: 'onlineAccess', needsReason: false,
    verifyFirst: false, blockReasons: [], ...extra,
  };
}

// All pay: prizes and payouts are 0 and the total is the pay.
const necCandidate = (index: number, amount = 2500) =>
  candidate(index, { tournamentPrizeMoney: 0, seriesPayouts: 0, pay: amount, totalAmount: amount });

const needsReason = { mailingCheck: 'unverified', needsReason: true, verifyFirst: true, delivery: 'postalOnly' };

function taxReturn(index: number, status: string, extra: Partial<Return> = {}): Return {
  return {
    returnId: nextId('TR'), bowlerId: bowlerId(index), bowlerName: bowlerName(index), status, totalAmount: 2500,
    delivery: 'onlineAccess', onlineAccessStatus: null, consentStatus: null, mailedCopyStatus: null,
    mailOrderedAtUtc: null, mailRequestedAtUtc: null, isOutOfDate: false, outOfDateReasons: [],
    currentTotalAmount: null, currentTournamentPrizeMoney: null, currentSeriesPayouts: null, needsCorrection: false,
    canDiscard: status === 'prepared', canOrderMail: false, errorCode: null, errorField: null, pay: 0, currentPay: null,
    ...extra,
  };
}

const necReturn = (index: number, status: string, amount = 2500, extra: Partial<Return> = {}) =>
  taxReturn(index, status, { totalAmount: amount, pay: amount, ...extra });

function seed(form: Form, year: number): YearState {
  const empty: YearState = { form, ready: true, candidates: [], blocked: [], leftOut: [], returns: [], latest: null };

  if (form === 'nec') {
    switch (year) {
      case MOCK_FILING_NEC_YEAR:
        return {
          ...empty,
          candidates: [necCandidate(0), necCandidate(1)],
          returns: [necReturn(6, 'accepted', 2500, { needsCorrection: true, currentTotalAmount: 2900, currentPay: 2900 })],
        };
      case MOCK_FILING_NEC_BLOCKED_YEAR:
        return { ...empty, ready: false, candidates: [necCandidate(0)] };
      default:
        return empty;
    }
  }

  switch (year) {
    case MOCK_FILING_YEAR:
      return {
        ...empty,
        candidates: [candidate(0), candidate(1, needsReason)],
        blocked: [candidate(2, { tinStatus: 'unverified', blockReasons: ['tinNotVerified'] })],
        leftOut: [{ bowlerId: bowlerId(3), bowlerName: bowlerName(3), totalAmount: 3800, leftOutReasons: ['deceased'] }],
      };
    case MOCK_FILING_FOLLOW_UP_YEAR:
      return {
        ...empty,
        returns: [
          taxReturn(4, 'prepared', {
            isOutOfDate: true, outOfDateReasons: ['amount'], currentTotalAmount: 2750,
            currentTournamentPrizeMoney: 2750, currentSeriesPayouts: 0,
          }),
          taxReturn(5, 'filed', { onlineAccessStatus: 'emailSent', consentStatus: 'notYetConsented', canOrderMail: true }),
          taxReturn(6, 'accepted', { needsCorrection: true, currentTotalAmount: 2900 }),
        ],
      };
    case MOCK_FILING_PROBLEM_YEAR:
      return {
        ...empty,
        candidates: [candidate(7, needsReason)],
        returns: [taxReturn(8, 'prepared'), taxReturn(9, 'prepared')],
      };
    default:
      return empty;
  }
}

const years = new Map<string, YearState>();
const filings = new Map<string, Filing>();
const counts = new Map<string, { rejectedCount: number; errorCount: number; changedCount: number }>();
const NO_COUNTS = { rejectedCount: 0, errorCount: 0, changedCount: 0 };

function stateOf(form: Form, year: number): YearState {
  let state = years.get(keyOf(form, year));
  if (!state) {
    state = seed(form, year);
    years.set(keyOf(form, year), state);
  }

  return state;
}

function review(form: Form, year: number): object {
  const { candidates, blocked, leftOut, returns, latest, ready } = stateOf(form, year);
  const irsDeadline = form === 'nec' ? (NEC_IRS_DEADLINE[year] ?? `${year + 1}-01-31`) : `${year + 1}-03-31`;
  return {
    taxYear: year, form: form === 'nec' ? '1099-nec' : '1099-misc', sendBy: `${year + 1}-01-31`, irsDeadline,
    automaticMailOn: `${year + 1}-01-25`, isReady: ready, isPrepareOpen: true, candidates, blocked, leftOut, returns,
    latestFiling: latest && {
      filingId: latest.filingId, kind: latest.kind, state: latest.state, failureCode: latest.failureCode,
    },
  };
}

function start(form: Form, year: number, kind: Filing['kind'], rows: Return[]): Filing {
  const filing: Filing = {
    filingId: nextId('TF'), form, year, kind, state: 'running', failureCode: null, returnIds: rows.map((r) => r.returnId),
  };
  filings.set(filing.filingId, filing);
  stateOf(form, year).latest = filing;
  return filing;
}

// The first poll finishes the work.
function finish(filing: Filing): object {
  const rows = stateOf(filing.form, filing.year).returns.filter((r) => filing.returnIds.includes(r.returnId));

  if (filing.state === 'running') {
    const noCredit = filing.kind === 'file' && filing.year === MOCK_FILING_PROBLEM_YEAR;
    filing.state = noCredit ? 'failed' : 'completed';
    filing.failureCode = noCredit ? 'noCredit' : null;

    for (const row of rows) {
      const filed = filing.kind === 'file' && !noCredit;
      Object.assign(row, filed
        ? { status: 'filed', canDiscard: false, canOrderMail: true, onlineAccessStatus: 'emailSent' }
        : { status: 'prepared', canDiscard: true });
    }
  }

  return {
    filingId: filing.filingId, kind: filing.kind, state: filing.state, failureCode: filing.failureCode,
    returnCount: filing.returnIds.length,
    returns: rows.map((r) => ({
      returnId: r.returnId, bowlerId: r.bowlerId, bowlerName: r.bowlerName, status: r.status,
      errorCode: r.errorCode, errorField: r.errorField,
    })),
  };
}

// A discarded draft's bowler can be prepared again, at the current amount.
function discard(state: YearState, row: Return): void {
  state.returns = state.returns.filter((r) => r !== row);
  const index = Number(row.bowlerId.slice(-3));
  const amount = (state.form === 'nec' ? row.currentPay : row.currentTotalAmount) ?? row.totalAmount;
  state.candidates.push(state.form === 'nec'
    ? necCandidate(index, amount)
    : candidate(index, { totalAmount: amount, tournamentPrizeMoney: amount }));
}

export interface TaxFilingMockDeps {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown, statusCode?: number): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
}

function sendEmpty(res: ServerResponse, status: number): true {
  res.writeHead(status);
  res.end();
  return true;
}

function sendProblem(res: ServerResponse, status: number, body: object): true {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, ...body }));
  return true;
}

const conflict = (res: ServerResponse, reason: string) =>
  sendProblem(res, 409, { errors: [{ name: 'generalErrors', reason }] });

function hasRecentCode(req: IncomingMessage): boolean {
  const payload = req.headers.authorization?.split('.')[1];
  return !!payload && 'two_factor_at' in JSON.parse(Buffer.from(payload, 'base64url').toString());
}

// The specs' own controls, not part of the API.
function handleControl(res: ServerResponse, url: URL): boolean {
  const year = Number(url.searchParams.get('year'));
  const form = formOf(url.searchParams.get('form'));

  if (url.pathname === '/__mock/tax-filing/reset') {
    years.delete(keyOf(form, year));
    counts.delete(keyOf(form, year));
    return sendEmpty(res, 204);
  }

  if (url.pathname === '/__mock/tax-filing/counts') {
    counts.set(keyOf(form, year), {
      rejectedCount: Number(url.searchParams.get('rejected') ?? 0),
      errorCount: Number(url.searchParams.get('errors') ?? 0),
      changedCount: Number(url.searchParams.get('changed') ?? 0),
    });
    return sendEmpty(res, 204);
  }

  return false;
}

const FORM_ROUTE = /^\/tax-years\/(\d{4})\/forms\/(1099-misc|1099-nec)\/(returns\/counts|returns|transmissions|drafts)$/;
const RETURN_ROUTE = /^\/tax-returns\/([^/]+?)(\/mailed-copy|\/correction)?$/;
const FILING_ROUTE = /^\/tax-filings\/([^/]+)$/;

async function prepareReturns(
  req: IncomingMessage, res: ServerResponse, form: Form, year: number, pathname: string,
  deps: TaxFilingMockDeps): Promise<boolean> {
  const state = stateOf(form, year);
  const body = await deps.readBody(req);
  if (form === 'misc' && year === MOCK_FILING_PROBLEM_YEAR) {
    return conflict(res, 'Another filing action is in progress.');
  }
  if (!state.ready) return conflict(res, 'Pay is not marked complete.');
  deps.record(`POST ${pathname}`, body);

  const rows = state.candidates.map((c) => {
    const index = Number(c.bowlerId.slice(-3));
    return form === 'nec'
      ? necReturn(index, 'preparing', c.pay, { delivery: c.delivery, canDiscard: false })
      : taxReturn(index, 'preparing', { totalAmount: c.totalAmount, delivery: c.delivery, canDiscard: false });
  });
  state.returns = [...state.returns.filter((r) => !rows.some((n) => n.bowlerId === r.bowlerId)), ...rows];
  state.candidates = [];
  const filing = start(form, year, 'prepare', rows);
  deps.sendJson(res, { filingId: filing.filingId, returnCount: rows.length });
  return true;
}

async function handleForm(
  req: IncomingMessage, res: ServerResponse, form: Form, year: number, action: string, pathname: string,
  deps: TaxFilingMockDeps): Promise<boolean> {
  const route = `${req.method} ${action}`;

  // 1. counts  2. review
  if (route === 'GET returns/counts') {
    deps.sendJson(res, counts.get(keyOf(form, year)) ?? NO_COUNTS);
    return true;
  }

  if (route === 'GET returns') {
    deps.sendJson(res, review(form, year));
    return true;
  }

  if (!hasRecentCode(req)) {
    return sendProblem(res, 403, {
      code: 'Security.RecentTwoFactorCodeRequired', detail: 'This action needs a recent two-factor code.',
    });
  }

  const state = stateOf(form, year);
  const prepared = state.returns.filter((r) => r.status === 'prepared');

  // 3. prepare
  if (route === 'POST returns') return prepareReturns(req, res, form, year, pathname, deps);

  // 4. file
  if (route === 'POST transmissions') {
    const body = await deps.readBody(req);
    const input = JSON.parse(body) as { transmission: { expectedCount: number } };
    if (input.transmission.expectedCount !== prepared.length) return conflict(res, 'The number of drafts has changed.');
    deps.record(`POST ${pathname}`, body);

    for (const row of prepared) Object.assign(row, { status: 'filing', canDiscard: false });
    deps.sendJson(res, { filingId: start(form, year, 'file', prepared).filingId });
    return true;
  }

  // 5. discard all
  if (route === 'DELETE drafts') {
    if (year === MOCK_FILING_PROBLEM_YEAR) return sendEmpty(res, 403); // a plain refusal: no permission
    for (const row of prepared) discard(state, row);
    return sendEmpty(res, 204);
  }

  return sendEmpty(res, 404);
}

// 6. discard one  7. mail a copy  8. mark corrected
function handleReturn(req: IncomingMessage, res: ServerResponse, id: string, action: string | undefined): true {
  if (!hasRecentCode(req)) {
    return sendProblem(res, 403, {
      code: 'Security.RecentTwoFactorCodeRequired', detail: 'This action needs a recent two-factor code.',
    });
  }

  const state = [...years.values()].find((y) => y.returns.some((r) => r.returnId === id));
  const row = state?.returns.find((r) => r.returnId === id);
  if (!state || !row) return sendEmpty(res, 404);

  if (req.method === 'DELETE' && !action) discard(state, row);
  else if (req.method === 'POST' && action === '/mailed-copy') {
    Object.assign(row, {
      canOrderMail: false, mailedCopyStatus: 'initiated', mailOrderedAtUtc: AT, mailRequestedAtUtc: AT,
    });
  } else if (req.method === 'PUT' && action === '/correction') {
    Object.assign(row, { needsCorrection: false, currentTotalAmount: null });
  } else return sendEmpty(res, 404);

  return sendEmpty(res, 204);
}

export async function handleTaxFilingRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, deps: TaxFilingMockDeps): Promise<boolean> {
  const { pathname } = url;
  if (req.method === 'POST' && handleControl(res, url)) return true;

  const form = FORM_ROUTE.exec(pathname);
  const one = RETURN_ROUTE.exec(pathname);
  const poll = FILING_ROUTE.exec(pathname);
  if (!form && !one && !poll) return false;
  if (deps.sendOverride(res, pathname)) return true;

  if (form) return handleForm(req, res, formOf(form[2]), Number(form[1]), form[3], pathname, deps);
  if (one) return handleReturn(req, res, one[1], one[2]);

  // 9. one filing
  const filing = filings.get(poll![1]);
  if (!filing) return sendEmpty(res, 404);
  deps.sendJson(res, finish(filing));
  return true;
}

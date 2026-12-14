import type { IncomingMessage, ServerResponse } from 'node:http';

import { perProjectBowlerId } from './mock-addresses';
import { E2E_PROJECT_NAMES } from './mock-projects';

// TIN matching (#298). Made-up data; no SSN anywhere. List bowlers are read-only; specs change only per-project records.
const ulid = (tail: number) => `01JX00000000000000000${tail}`;
const listId = (index: number) => ulid(50000 + index);

export const MOCK_TIN_CHECK_ID = ulid(80100);
export const MOCK_TIN_PENDING_ID = ulid(80200);
export const MOCK_TIN_VERIFY_ID = ulid(80300);
export const MOCK_TIN_RENAME_ID = ulid(80400);
export const MOCK_TIN_RETURN_ID = ulid(80500);
export const MOCK_TIN_REFUSED_ID = ulid(80600); // check answers 409
export const MOCK_TIN_UNLISTED_ID = ulid(80700);
export const MOCK_TIN_UNKNOWN_ID = ulid(89999);

interface Row { status: string; owner: string; triesLeft: number; differences: string[] }

const row = (status: string, owner = 'Software', triesLeft = 3, differences: string[] = []): Row =>
  ({ status, owner, triesLeft, differences });

const LIST_ROWS: Record<number, Row> = {
  0: row('verified', 'Website', 2),
  2: row('failed', 'Software', 1),
  4: row('pending', 'Software', 2),
  6: row('manuallyVerified', 'Website', 0, ['lastName']),
  7: row('verified', 'Website', 2, ['ssn']),
  8: row('unverified', 'Website'),
  10: row('failed', 'Software', 0),
};

export function mockTinRow(index: number, hasSsn: boolean) {
  const found = hasSsn ? LIST_ROWS[index] ?? row('unverified') : row('noSsn');
  return { tinStatus: found.status, differsFromSoftware: found.differences.length > 0 };
}

interface Profile {
  bowlerId: string; hasSoftwareRecord: boolean; firstName: string; middleName: string | null; lastName: string;
  suffix: string | null; nickname: string | null; status: string; owner: string; triesLeft: number; canTryAgainAtUtc: string | null;
  lastErrorCode: string | null; differences: string[];
  verification: { atUtc: string; byName: string; reason: string | null } | null;
  history: { action: string; reason: string; byName: string; atUtc: string }[];
  version: number;
}

const AT = '2026-12-09T15:00:00+00:00';
const profiles = new Map<string, Profile>();

function profile(bowlerId: string, firstName: string, lastName: string, from: Row): Profile {
  const verified = from.status === 'verified' || from.status === 'manuallyVerified';
  return {
    bowlerId, hasSoftwareRecord: true, firstName, middleName: null, lastName, suffix: null, nickname: null,
    status: from.status, owner: from.owner, triesLeft: from.triesLeft,
    canTryAgainAtUtc: from.triesLeft === 0 ? '2099-12-15T19:10:00+00:00' : null,
    lastErrorCode: null, differences: from.differences,
    verification: verified ? { atUtc: AT, byName: 'TaxBandits', reason: null } : null,
    history: [], version: 1,
  };
}

const RECORDS: [string, string, Row][] = [
  [MOCK_TIN_CHECK_ID, 'Checker', row('unverified')],
  [MOCK_TIN_PENDING_ID, 'Waiter', row('pending', 'Software', 2)],
  [MOCK_TIN_VERIFY_ID, 'Failer', row('failed', 'Software', 1)],
  [MOCK_TIN_RENAME_ID, 'Renamer', row('verified', 'Website', 2)],
  [MOCK_TIN_RETURN_ID, 'Returner', row('verified', 'Website', 2)],
  [MOCK_TIN_REFUSED_ID, 'Refused', row('unverified')],
];

function reset(project: string | null): void {
  for (const name of E2E_PROJECT_NAMES) {
    if (project && project !== name) continue;
    for (const [base, lastName, from] of RECORDS) {
      const id = perProjectBowlerId(base, name);
      profiles.set(id, profile(id, 'Terry', `${lastName} ${name}`, from));
    }
  }
}

reset(null);
profiles.set(MOCK_TIN_UNLISTED_ID, profile(MOCK_TIN_UNLISTED_ID, 'Uma', 'Unlisted', row('unverified')));

export interface TinMockDeps {
  listName: (index: number) => string | undefined;
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
}

function find(id: string, deps: TinMockDeps): Profile | undefined {
  const found = profiles.get(id);
  if (found) return found;
  const index = Number(id.slice(-3));
  const name = id === listId(index) ? deps.listName(index) : undefined;
  if (!name) return undefined;
  const [first, ...rest] = name.split(' ');
  return profile(id, first, rest.join(' '), LIST_ROWS[index] ?? row('unverified'));
}

function problem(res: ServerResponse, status: number, body: object): void {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, ...body }));
}

function hasRecentCode(req: IncomingMessage): boolean {
  const payload = req.headers.authorization?.split('.')[1];
  return !!payload && 'two_factor_at' in JSON.parse(Buffer.from(payload, 'base64url').toString());
}

export async function handleTinRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, deps: TinMockDeps): Promise<boolean> {
  const { pathname } = url;
  const method = req.method ?? 'GET';

  if (method === 'POST' && pathname === '/__mock/tin/reset') {
    reset(url.searchParams.get('project'));
    res.writeHead(204);
    res.end();
    return true;
  }

  if (method === 'POST' && pathname === '/__mock/tin/settle') {
    const found = profiles.get(url.searchParams.get('id') ?? '');
    if (found) Object.assign(found, { status: 'verified', owner: 'Website', version: found.version + 1,
      verification: { atUtc: AT, byName: 'TaxBandits', reason: null } });
    res.writeHead(204);
    res.end();
    return true;
  }

  const checkAll = /^\/tax-years\/\d{4}\/tin-checks$/.test(pathname);
  if (!checkAll && !pathname.startsWith('/tax-profiles/')) return false;
  if (deps.sendOverride(res, pathname)) return true;

  if (checkAll) {
    deps.record(`${method} ${pathname}`, '{}');
    deps.sendJson(res, { queuedCount: 4 }, 202); // changes nothing: the list is shared
    return true;
  }

  if (pathname === '/tax-profiles/differences') {
    const items = Object.entries(LIST_ROWS).filter(([, r]) => r.differences.length > 0).map(([index, r]) => ({
      bowlerId: listId(Number(index)), bowlerName: deps.listName(Number(index)), status: r.status, fields: r.differences,
    }));
    deps.sendJson(res, { items, totalItems: items.length });
    return true;
  }

  if (pathname === '/tax-profiles/counts') {
    deps.sendJson(res, { differsFromSoftwareCount: Object.values(LIST_ROWS).filter((r) => r.differences.length > 0).length });
    return true;
  }

  const [, , id, action] = pathname.split('/');
  const found = find(id, deps);
  if (!found) {
    res.writeHead(404);
    res.end();
    return true;
  }

  if (method === 'GET') {
    deps.sendJson(res, found);
    return true;
  }

  if (method === 'POST' && action === 'tin-checks') {
    if (id.startsWith(MOCK_TIN_REFUSED_ID.slice(0, -5)) && id.endsWith(MOCK_TIN_REFUSED_ID.slice(-3))) {
      problem(res, 409, { errors: [{ name: 'generalErrors', reason: 'TaxBandits could not be reached. Nothing was sent.' }] });
      return true;
    }
    Object.assign(found, { status: 'verified', owner: 'Website', triesLeft: found.triesLeft - 1,
      version: found.version + 1, verification: { atUtc: AT, byName: 'TaxBandits', reason: null } });
    deps.sendJson(res, { status: found.status, triesLeft: found.triesLeft, canTryAgainAtUtc: null });
    return true;
  }

  if (method === 'PUT') {
    const body = await deps.readBody(req);
    // As the API: verifying by hand always needs a code; other changes only to undo a verification.
    const verified = found.status === 'verified' || found.status === 'manuallyVerified';
    const names = JSON.parse(body) as { legalName?: { firstName: string; lastName: string } };
    const keepsName = action === 'legal-name'
      && names.legalName?.firstName === found.firstName && names.legalName?.lastName === found.lastName;
    if ((action === 'manual-verification' || (verified && !keepsName)) && !hasRecentCode(req)) {
      problem(res, 403, { code: 'Security.RecentTwoFactorCodeRequired', detail: 'This action needs a recent two-factor code.' });
      return true;
    }
    deps.record(`PUT ${pathname}`, body);
    const input = JSON.parse(body) as { verification?: { reason: string }; legalName?: {
      firstName: string; lastName: string; nickname: string | null; reason: string }; nameOwner?: { reason: string } };
    const add = (name: string, reason: string) =>
      found.history.unshift({ action: name, reason, byName: 'staff@bowlneba.com', atUtc: AT });

    if (action === 'manual-verification') {
      add('manuallyVerified', input.verification!.reason);
      Object.assign(found, { status: 'manuallyVerified', owner: 'Website',
        verification: { atUtc: AT, byName: 'staff@bowlneba.com', reason: input.verification!.reason } });
    } else if (action === 'legal-name') {
      const next = input.legalName!;
      const legalChanged = next.firstName !== found.firstName || next.lastName !== found.lastName;
      add(legalChanged ? 'legalNameChanged' : 'nicknameChanged', next.reason);
      found.nickname = next.nickname;
      if (legalChanged) {
        Object.assign(found, { firstName: next.firstName, lastName: next.lastName,
          owner: found.owner === 'Software' ? 'WebsiteName' : found.owner,
          status: 'unverified', triesLeft: 3, verification: null });
      }
    } else {
      add('returnedToSoftware', input.nameOwner!.reason);
      Object.assign(found, { status: 'unverified', owner: 'Software', differences: [], verification: null });
    }
    found.version += 1;
    res.writeHead(204);
    res.end();
    return true;
  }

  return false;
}

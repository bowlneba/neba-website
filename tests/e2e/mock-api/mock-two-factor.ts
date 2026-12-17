import type { IncomingMessage, ServerResponse } from 'node:http';

import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

// Two-factor sign-in (#87). State is kept per user, keyed by the token's "sub", and every project has its own users.
// A login's outcome is picked by the email, password and code sent, never by /__mock/fail: that is keyed by path alone,
// and every project signs in through the same path. Every key, code and token here is made up.

export type MockTwoFactorKind = 'on' | 'off' | 'tin' | 'file';

export const MOCK_TWO_FACTOR_PASSWORD = 'Passw0rd!Mock';
export const MOCK_TWO_FACTOR_APP_CODE = '123456';
export const MOCK_TWO_FACTOR_LOCKED_CODE = '000409';
export const MOCK_TWO_FACTOR_EXPIRED_CODE = '000401';
export const MOCK_TWO_FACTOR_THROTTLED_CODE = '000429';
export const MOCK_TWO_FACTOR_SHARED_KEY = 'JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP';
export const MOCK_TWO_FACTOR_RECOVERY_CODES = [
  'MOCK1-AAAAA', 'MOCK2-BBBBB', 'MOCK3-CCCCC', 'MOCK4-DDDDD', 'MOCK5-EEEEE',
  'MOCK6-FFFFF', 'MOCK7-GGGGG', 'MOCK8-HHHHH', 'MOCK9-JJJJJ', 'MOCKX-KKKKK',
];

export function mockTwoFactorEmail(kind: MockTwoFactorKind, projectName: string): string {
  return `two-factor-${kind}-${projectName}@bowlneba.com`;
}

export function mockTwoFactorUserId(kind: MockTwoFactorKind, projectName: string): string {
  return `01JX00000000000000000007${e2eProjectIndex(projectName)}${{ off: 0, on: 1, tin: 2, file: 3 }[kind]}`;
}

interface TwoFactorUser {
  userId: string;
  email: string;
  enabled: boolean;
  pendingKey: boolean;
  recoveryCodesRemaining: number;
  signInCodeCalls: number;
  // Set by hooks, per user, so projects running side by side don't fail or slow each other.
  refusals: Map<string, number>;
  statusDelayMs: number;
  permissions?: string[];
}

const users = new Map<string, TwoFactorUser>();

const KINDS = ['on', 'off', 'tin', 'file'] as const;

// Kinds with no entry have no permissions of their own.
const KIND_PERMISSIONS: Partial<Record<MockTwoFactorKind, string[]>> = {
  tin: ['Tax.ViewReadiness', 'Tax.VerifyTin'],
  file: ['Tax.ViewReadiness', 'Tax.File'],
};

function resetUser(kind: MockTwoFactorKind, projectName: string, userId: string | null): void {
  const id = mockTwoFactorUserId(kind, projectName);
  if (userId && userId !== id) return;

  users.set(id, {
    userId: id,
    email: mockTwoFactorEmail(kind, projectName),
    enabled: kind !== 'off',
    pendingKey: false,
    recoveryCodesRemaining: kind === 'off' ? 0 : 10,
    permissions: KIND_PERMISSIONS[kind],
    signInCodeCalls: 0,
    refusals: new Map(),
    statusDelayMs: 0,
  });
}

// An empty userId restores every user.
function resetUsers(userId: string | null): void {
  for (const projectName of E2E_PROJECT_NAMES) {
    for (const kind of KINDS) resetUser(kind, projectName, userId);
  }
}

resetUsers(null);

// Staff users in MOCK_USERS whose two-factor sign-in is on, until a reset.
const STAFF_WITH_TWO_FACTOR = new Set(['01JX0000000000000000000499', '01JX0000000000000000000498']);
const resetStaff = new Set<string>();

export function mockStaffTwoFactorEnabled(userId: string): boolean {
  return STAFF_WITH_TWO_FACTOR.has(userId) && !resetStaff.has(userId);
}

const PASSWORD_ONLY = ['pwd'];
const WITH_CODE = ['pwd', 'otp', 'mfa'];

// The website keeps its cookie's tokens unless a new pair expires later, so each pair must outlive the one before.
let issued = 0;

export interface MockTwoFactorDeps {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
  jwt: (claims: { sub?: string; amr?: string[]; exp?: number; two_factor_at?: number; permission?: string[] }) => string;
}

interface Exchange {
  req: IncomingMessage;
  res: ServerResponse;
  deps: MockTwoFactorDeps;
}

interface Proof {
  password?: string;
  code?: string;
  isRecoveryCode?: boolean;
}

function session(exchange: Exchange, user: TwoFactorUser, amr: string[], codeAcceptedAt?: number) {
  issued += 1;

  return {
    accessToken: exchange.deps.jwt({
      sub: user.userId,
      amr,
      exp: 4102444800 + issued,
      permission: user.permissions,
      ...(codeAcceptedAt === undefined ? {} : { two_factor_at: codeAcceptedAt }),
    }),
    refreshToken: `mock-refresh-token-${user.userId}-${issued}`,
    expiresAt: '2099-01-01T00:00:00+00:00',
    userId: user.userId,
    email: user.email,
  };
}

function sendProblem(exchange: Exchange, status: number, name: string, reason: string): void {
  exchange.res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  exchange.res.end(JSON.stringify({ status, errors: [{ name, reason }] }));
}

function sendEmpty(res: ServerResponse, status: number): void {
  res.writeHead(status);
  res.end();
}

function readClaims(req: IncomingMessage): { sub?: string; amr?: string[] } {
  const payload = req.headers.authorization?.split('.')[1];
  return payload ? JSON.parse(Buffer.from(payload, 'base64url').toString()) : {};
}

function bare(code: string): string {
  return code.replace(/[\s-]/g, '');
}

function isValidCode(proof: Proof): boolean {
  // Like the API, spaces and hyphens don't count.
  const code = bare(proof.code ?? '');

  return proof.isRecoveryCode
    ? MOCK_TWO_FACTOR_RECOVERY_CODES.some((candidate) => bare(candidate) === code.toUpperCase())
    : code === MOCK_TWO_FACTOR_APP_CODE;
}

const WRONG_CODE = 'That code is incorrect or has already been used.';

function refusedPassword(exchange: Exchange, password: string | undefined): boolean {
  if (password === MOCK_TWO_FACTOR_PASSWORD) return false;

  sendProblem(exchange, 422, 'password', 'Password is incorrect.');
  return true;
}

function refusedProof(exchange: Exchange, proof: Proof): boolean {
  if (refusedPassword(exchange, proof.password)) return true;
  if (isValidCode(proof)) return false;

  sendProblem(exchange, 422, 'code', WRONG_CODE);
  return true;
}

async function handleLogin(exchange: Exchange): Promise<void> {
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as { email: string; password: string };
  const user = [...users.values()].find((candidate) => candidate.email === body.email);

  if (!user || body.password !== MOCK_TWO_FACTOR_PASSWORD) {
    sendEmpty(exchange.res, 401);
    return;
  }

  exchange.deps.sendJson(
    exchange.res,
    user.enabled
      ? { userId: user.userId, twoFactorChallenge: `mock-challenge-${user.userId}` }
      : session(exchange, user, PASSWORD_ONLY),
  );
}

async function handleCodeSignIn(exchange: Exchange): Promise<void> {
  const { signIn: body } = JSON.parse(await exchange.deps.readBody(exchange.req)) as {
    signIn: Proof & { userId: string; challenge: string };
  };
  const user = users.get(body.userId);
  if (user) user.signInCodeCalls += 1;

  if (!user?.enabled || body.challenge !== `mock-challenge-${body.userId}` || body.code === MOCK_TWO_FACTOR_EXPIRED_CODE) {
    sendEmpty(exchange.res, 401);
  } else if (body.code === MOCK_TWO_FACTOR_LOCKED_CODE) {
    sendProblem(exchange, 409, 'generalErrors', 'Too many incorrect attempts. Try again in a few minutes.');
  } else if (body.code === MOCK_TWO_FACTOR_THROTTLED_CODE) {
    sendEmpty(exchange.res, 429);
  } else if (!isValidCode(body)) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    if (body.isRecoveryCode) user.recoveryCodesRemaining = Math.max(0, user.recoveryCodesRemaining - 1);
    exchange.deps.sendJson(exchange.res, session(exchange, user, WITH_CODE));
  }
}

async function handleStartSetup(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { setup } = JSON.parse(await exchange.deps.readBody(exchange.req)) as { setup: Proof };
  const { password } = setup;
  if (refusedPassword(exchange, password)) return;

  if (user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is already on.');
    return;
  }

  user.pendingKey = true;
  exchange.deps.sendJson(exchange.res, {
    sharedKey: MOCK_TWO_FACTOR_SHARED_KEY,
    authenticatorUri: `otpauth://totp/BowlNEBA:${encodeURIComponent(user.email)}?secret=${MOCK_TWO_FACTOR_SHARED_KEY}&issuer=BowlNEBA&digits=6`,
  });
}

async function handleConfirm(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { confirmation } = JSON.parse(await exchange.deps.readBody(exchange.req)) as { confirmation: Proof };
  const { code } = confirmation;

  if (user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is already on.');
  } else if (!user.pendingKey) {
    sendProblem(exchange, 409, 'generalErrors', 'Start turning two-factor sign-in on before entering a code.');
  } else if (!isValidCode({ code })) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    Object.assign(user, { enabled: true, pendingKey: false, recoveryCodesRemaining: MOCK_TWO_FACTOR_RECOVERY_CODES.length });
    exchange.deps.sendJson(exchange.res, { recoveryCodes: MOCK_TWO_FACTOR_RECOVERY_CODES, ...session(exchange, user, PASSWORD_ONLY) });
  }
}

async function handleReplaceCodes(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { proof } = JSON.parse(await exchange.deps.readBody(exchange.req)) as { proof: Proof };

  if (!user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is not on.');
    return;
  }

  if (refusedProof(exchange, proof)) return;

  user.recoveryCodesRemaining = MOCK_TWO_FACTOR_RECOVERY_CODES.length;
  exchange.deps.sendJson(exchange.res, {
    recoveryCodes: MOCK_TWO_FACTOR_RECOVERY_CODES,
    ...session(exchange, user, readClaims(exchange.req).amr ?? PASSWORD_ONLY),
  });
}

// A signed-in user proves their second factor now. Like the API, it needs two-factor on, counts wrong codes, and
// answers with a session whose code time is now.
async function handleVerifyCode(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as { verification?: Proof };
  const proof = body.verification ?? {};

  if (!user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is not on.');
  } else if (proof.code === MOCK_TWO_FACTOR_LOCKED_CODE) {
    sendProblem(exchange, 409, 'generalErrors', 'Too many incorrect attempts. Try again in a few minutes.');
  } else if (proof.code === MOCK_TWO_FACTOR_THROTTLED_CODE) {
    sendEmpty(exchange.res, 429);
  } else if (!isValidCode(proof)) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    exchange.deps.sendJson(exchange.res, session(exchange, user, WITH_CODE, Math.floor(Date.now() / 1000)));
  }
}

async function handleTurnOff(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { proof } = JSON.parse(await exchange.deps.readBody(exchange.req)) as { proof: Proof };

  // Already off: nothing changes and no tokens come back.
  if (!user.enabled) {
    sendEmpty(exchange.res, 204);
    return;
  }

  if (refusedProof(exchange, proof)) return;

  Object.assign(user, { enabled: false, pendingKey: false, recoveryCodesRemaining: 0 });
  exchange.deps.sendJson(exchange.res, session(exchange, user, PASSWORD_ONLY));
}

const OWN_ROUTES: Record<string, (exchange: Exchange, user: TwoFactorUser) => Promise<void> | void> = {
  'GET /security/me/two-factor': async (exchange, user) => {
    if (user.statusDelayMs > 0) await new Promise((resolve) => setTimeout(resolve, user.statusDelayMs));

    exchange.deps.sendJson(exchange.res, { isEnabled: user.enabled, recoveryCodesRemaining: user.recoveryCodesRemaining });
  },
  'POST /security/me/two-factor/authenticator-key': handleStartSetup,
  'PUT /security/me/two-factor': handleConfirm,
  'POST /security/me/two-factor/recovery-codes': handleReplaceCodes,
  'POST /security/me/two-factor/verifications': handleVerifyCode,
  'DELETE /security/me/two-factor': handleTurnOff,
};

const STAFF_RESET_PATH = /^\/security\/users\/([^/]+)\/two-factor$/;

function handleHook(exchange: Exchange, route: string, query: URLSearchParams): boolean {
  const userId = query.get('userId');

  // Refuses one of a user's own routes, such as "DELETE /security/me/two-factor", until the user is reset.
  if (route === 'POST /__mock/two-factor/refuse') {
    users.get(userId ?? '')?.refusals.set(query.get('route') ?? '', Number(query.get('status')));
    sendEmpty(exchange.res, 204);
    return true;
  }

  if (route === 'POST /__mock/two-factor/delay-status') {
    const user = users.get(userId ?? '');
    if (user) user.statusDelayMs = Number(query.get('ms'));
    sendEmpty(exchange.res, 204);
    return true;
  }

  if (route === 'POST /__mock/two-factor/reset') {
    resetUsers(userId);
    if (userId) resetStaff.delete(userId);
    else resetStaff.clear();
    sendEmpty(exchange.res, 204);
    return true;
  }

  if (route === 'GET /__mock/two-factor/sign-in-code-calls') {
    exchange.deps.sendJson(exchange.res, { count: users.get(userId ?? '')?.signInCodeCalls ?? 0 });
    return true;
  }

  return false;
}

export async function handleTwoFactorRequest(
  req: IncomingMessage,
  res: ServerResponse,
  requestUrl: URL,
  deps: MockTwoFactorDeps,
): Promise<boolean> {
  const exchange = { req, res, deps };
  const pathname = requestUrl.pathname;
  const route = `${req.method} ${pathname}`;

  if (handleHook(exchange, route, requestUrl.searchParams)) return true;

  if (route === 'POST /security/login') {
    await handleLogin(exchange);
    return true;
  }

  if (route === 'POST /security/login/two-factor') {
    await handleCodeSignIn(exchange);
    return true;
  }

  const staffReset = STAFF_RESET_PATH.exec(pathname);

  if (req.method === 'DELETE' && staffReset) {
    if (deps.sendOverride(res, pathname)) return true;

    deps.record(route, '{}');
    resetStaff.add(staffReset[1]);
    sendEmpty(res, 204);
    return true;
  }

  const handler = OWN_ROUTES[route];
  if (!handler) return false;

  const user = users.get(readClaims(req).sub ?? '');

  const refusal = user?.refusals.get(route);

  if (!user) sendEmpty(res, 401);
  else if (refusal) sendEmpty(res, refusal);
  else await handler(exchange, user);

  return true;
}

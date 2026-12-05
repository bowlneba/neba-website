import type { IncomingMessage, ServerResponse } from 'node:http';

import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

// Two-factor sign-in (#87). State is kept per user, keyed by the token's "sub", and every project has its own users.
// A login's outcome is picked by the email, password and code sent, never by /__mock/fail: that is keyed by path alone,
// and every project signs in through the same path. Every key, code and token here is made up.

export type MockTwoFactorKind = 'on' | 'off';

export const MOCK_TWO_FACTOR_PASSWORD = 'Passw0rd!Mock';
export const MOCK_TWO_FACTOR_APP_CODE = '123456';
export const MOCK_TWO_FACTOR_LOCKED_CODE = '000409';
export const MOCK_TWO_FACTOR_EXPIRED_CODE = '000401';
export const MOCK_TWO_FACTOR_THROTTLED_CODE = '000429';
export const MOCK_TWO_FACTOR_RECOVERY_CODES = [
  'MOCK1-AAAAA', 'MOCK2-BBBBB', 'MOCK3-CCCCC', 'MOCK4-DDDDD', 'MOCK5-EEEEE',
  'MOCK6-FFFFF', 'MOCK7-GGGGG', 'MOCK8-HHHHH', 'MOCK9-JJJJJ', 'MOCKX-KKKKK',
];

export function mockTwoFactorEmail(kind: MockTwoFactorKind, projectName: string): string {
  return `two-factor-${kind}-${projectName}@bowlneba.com`;
}

export function mockTwoFactorUserId(kind: MockTwoFactorKind, projectName: string): string {
  return `01JX00000000000000000007${e2eProjectIndex(projectName)}${kind === 'on' ? 1 : 0}`;
}

interface TwoFactorUser {
  userId: string;
  email: string;
  enabled: boolean;
  pendingKey: boolean;
  recoveryCodesRemaining: number;
  signInCodeCalls: number;
}

const users = new Map<string, TwoFactorUser>();

// An empty userId restores every user.
function resetUsers(userId: string | null): void {
  for (const projectName of E2E_PROJECT_NAMES) {
    for (const kind of ['on', 'off'] as const) {
      const id = mockTwoFactorUserId(kind, projectName);
      if (userId && userId !== id) continue;

      users.set(id, {
        userId: id,
        email: mockTwoFactorEmail(kind, projectName),
        enabled: kind === 'on',
        pendingKey: false,
        recoveryCodesRemaining: kind === 'on' ? 10 : 0,
        signInCodeCalls: 0,
      });
    }
  }
}

resetUsers(null);

const PASSWORD_ONLY = ['pwd'];
const WITH_CODE = ['pwd', 'otp', 'mfa'];

// The website keeps its cookie's tokens unless a new pair expires later, so each pair must outlive the one before.
let issued = 0;

export interface MockTwoFactorDeps {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  jwt: (claims: { sub?: string; amr?: string[]; exp?: number }) => string;
}

interface Exchange {
  req: IncomingMessage;
  res: ServerResponse;
  deps: MockTwoFactorDeps;
}

interface Proof {
  code?: string;
  isRecoveryCode?: boolean;
}

function session(exchange: Exchange, user: TwoFactorUser, amr: string[]) {
  issued += 1;

  return {
    accessToken: exchange.deps.jwt({ sub: user.userId, amr, exp: 4102444800 + issued }),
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
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof & { userId: string; challenge: string };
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

function handleHook(exchange: Exchange, route: string, userId: string | null): boolean {
  if (route === 'POST /__mock/two-factor/reset') {
    resetUsers(userId);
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

  if (handleHook(exchange, route, requestUrl.searchParams.get('userId'))) return true;

  if (route === 'POST /security/login') {
    await handleLogin(exchange);
    return true;
  }

  if (route === 'POST /security/login/two-factor') {
    await handleCodeSignIn(exchange);
    return true;
  }

  return false;
}

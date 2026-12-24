export type Ledger = {
  currency: string;
  bookedMinor: number;
  reservedMinor: number;
  availableMinor: number;
};

export type Transaction = {
  reference: string;
  amountMinor: number;
  status: "Suspense" | "Committed" | "Unwound";
};

export type FinalAction = "commit" | "unwind";

export class ApiError extends Error {
  readonly code: string | undefined;

  constructor(message: string, code?: string) {
    super(message);
    this.code = code;
  }
}

const unreachable = "The ledger could not be reached.";
const uncertain = `${unreachable} Repeating the same request is safe.`;

export async function loadLedger(): Promise<{ ledger: Ledger; transactions: Transaction[] }> {
  const [ledger, transactions] = await Promise.all([
    request<Ledger>("/api/ledger"),
    request<Transaction[]>("/api/suspenses"),
  ]);
  return { ledger, transactions };
}

export async function createSuspense(reference: string, amountMinor: number): Promise<{ isReplay: boolean }> {
  const { status } = await send<Transaction>("/api/suspenses", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ reference, amountMinor }),
  });
  return { isReplay: status === 200 };
}

export function finalizeSuspense(reference: string, action: FinalAction): Promise<Transaction> {
  return request(`/api/suspenses/${encodeURIComponent(reference)}/${action}`, { method: "POST" });
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  return (await send<T>(path, init)).body;
}

async function send<T>(path: string, init?: RequestInit): Promise<{ status: number; body: T }> {
  const failure = init?.method === "POST" ? uncertain : unreachable;
  let response: Response;

  try {
    response = await fetch(path, { ...init, cache: "no-store", signal: AbortSignal.timeout(20_000) });
  } catch {
    throw new ApiError(failure);
  }

  const body = await response.json().catch(() => null);

  if (!response.ok || body === null) {
    throw typeof body?.detail === "string" ? new ApiError(body.detail, body.code) : new ApiError(failure);
  }

  return { status: response.status, body: body as T };
}

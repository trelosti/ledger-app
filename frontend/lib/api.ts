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

const unreachable = "The ledger could not be reached.";
const uncertain = `${unreachable} Repeating the same request is safe.`;

export async function loadLedger(): Promise<{ ledger: Ledger; transactions: Transaction[] }> {
  const [ledger, transactions] = await Promise.all([
    request<Ledger>("/api/ledger"),
    request<Transaction[]>("/api/suspenses"),
  ]);
  return { ledger, transactions };
}

export function createSuspense(reference: string, amountMinor: number): Promise<Transaction> {
  return request("/api/suspenses", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ reference, amountMinor }),
  });
}

export function finalizeSuspense(reference: string, action: FinalAction): Promise<Transaction> {
  return request(`/api/suspenses/${encodeURIComponent(reference)}/${action}`, { method: "POST" });
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const failure = init?.method === "POST" ? uncertain : unreachable;
  let response: Response;

  try {
    response = await fetch(path, { ...init, cache: "no-store", signal: AbortSignal.timeout(20_000) });
  } catch {
    throw new Error(failure);
  }

  const body = await response.json().catch(() => null);

  if (!response.ok || body === null) {
    throw new Error(typeof body?.detail === "string" ? body.detail : failure);
  }

  return body as T;
}

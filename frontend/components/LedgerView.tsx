"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { createSuspense, finalizeSuspense, loadLedger, type FinalAction, type Ledger, type Transaction } from "../lib/api";
import { Balances } from "./Balances";
import { SuspenseForm } from "./SuspenseForm";
import { TransactionTable } from "./TransactionTable";

type Notice = { kind: "success" | "error"; text: string };

type Snapshot = { ledger: Ledger; transactions: Transaction[] };

const finalMessages: Record<FinalAction, string> = {
  commit: "Reserved funds were spent.",
  unwind: "Reserved funds were released.",
};

const messageOf = (error: unknown) => (error instanceof Error ? error.message : "Something went wrong.");

export function LedgerView() {
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [busy, setBusy] = useState(false);
  const latestLoad = useRef(0);

  const refresh = useCallback(async () => {
    const load = ++latestLoad.current;

    try {
      const loaded = await loadLedger();
      if (load === latestLoad.current) {
        setSnapshot(loaded);
        setLoadError(null);
      }
    } catch (error) {
      if (load === latestLoad.current) {
        setSnapshot(null);
        setLoadError(messageOf(error));
      }
    }
  }, []);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  async function run(operation: () => Promise<string>): Promise<void> {
    setBusy(true);
    setNotice(null);

    try {
      const text = await operation();
      setNotice({ kind: "success", text });
    } finally {
      await refresh();
      setBusy(false);
    }
  }

  async function create(reference: string, cents: number): Promise<string> {
    const { isReplay } = await createSuspense(reference, cents);
    return isReplay ? "This transaction already exists. Nothing was changed." : "Funds reserved.";
  }

  async function finalize(reference: string, action: FinalAction): Promise<string> {
    await finalizeSuspense(reference, action);
    return finalMessages[action];
  }

  const showError = (error: unknown) => setNotice({ kind: "error", text: messageOf(error) });

  return (
    <main>
      <h1>EUR Ledger</h1>
      <Balances ledger={snapshot?.ledger ?? null} />

      <section aria-labelledby="reserve-heading">
        <h2 id="reserve-heading">Reserve funds</h2>
        <SuspenseForm
          disabled={busy}
          onCreate={(reference, cents) => run(() => create(reference, cents))}
          onSubmit={() => setNotice(null)}
          onError={showError}
        />
        {notice?.kind === "error" && <p role="alert" className="error">{notice.text}</p>}
        <p role="status" className="success">{notice?.kind === "success" ? notice.text : ""}</p>
      </section>

      <section aria-labelledby="history-heading">
        <h2 id="history-heading">History</h2>
        {loadError && (
          <div role="alert" className="error">
            <span>{loadError} Current figures are not available.</span>
            <button type="button" onClick={() => void refresh()}>Try again</button>
          </div>
        )}
        {!snapshot && !loadError && <p className="empty">Loading…</p>}
        {snapshot && (
          <TransactionTable
            transactions={snapshot.transactions}
            disabled={busy}
            onFinalize={(reference, action) => void run(() => finalize(reference, action)).catch(showError)}
          />
        )}
      </section>
    </main>
  );
}

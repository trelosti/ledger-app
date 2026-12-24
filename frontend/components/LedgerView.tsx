"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { createSuspense, finalizeSuspense, loadLedger, type Ledger, type Transaction } from "../lib/api";
import { Balances } from "./Balances";
import { SuspenseForm } from "./SuspenseForm";
import { TransactionTable } from "./TransactionTable";

type Snapshot = { ledger: Ledger; transactions: Transaction[] };

const messageOf = (error: unknown) => (error instanceof Error ? error.message : "Something went wrong.");

export function LedgerView() {
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [operationError, setOperationError] = useState<string | null>(null);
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

  async function run(operation: () => Promise<Transaction>): Promise<boolean> {
    setBusy(true);
    setOperationError(null);

    try {
      await operation();
      return true;
    } catch (error) {
      setOperationError(messageOf(error));
      return false;
    } finally {
      await refresh();
      setBusy(false);
    }
  }

  return (
    <main>
      <h1>EUR Ledger</h1>
      <Balances ledger={snapshot?.ledger ?? null} />

      <section aria-labelledby="reserve-heading">
        <h2 id="reserve-heading">Reserve funds</h2>
        <SuspenseForm
          disabled={busy}
          onCreate={(reference, cents) => run(() => createSuspense(reference, cents))}
          onInvalid={setOperationError}
        />
        {operationError && <p role="alert" className="error">{operationError}</p>}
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
            onFinalize={(reference, action) => void run(() => finalizeSuspense(reference, action))}
          />
        )}
      </section>
    </main>
  );
}

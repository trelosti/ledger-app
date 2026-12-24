import type { Ledger } from "../lib/api";
import { formatEuros } from "../lib/money";

export function Balances({ ledger }: { ledger: Ledger | null }) {
  return (
    <dl className="balances">
      <Balance id="booked" label="Booked balance" cents={ledger?.bookedMinor} />
      <Balance id="reserved" label="Reserved balance" cents={ledger?.reservedMinor} />
      <Balance id="available" label="Available balance" cents={ledger?.availableMinor} />
    </dl>
  );
}

function Balance({ id, label, cents }: { id: string; label: string; cents: number | undefined }) {
  return (
    <div className={`balance ${id}`}>
      <dt id={`${id}-label`}>{label}</dt>
      <dd aria-labelledby={`${id}-label`}>{cents === undefined ? "–" : formatEuros(cents)}</dd>
    </div>
  );
}

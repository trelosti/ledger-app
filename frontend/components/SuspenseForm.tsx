import { type FormEvent, useState } from "react";
import { parseEuros } from "../lib/money";

type Props = {
  disabled: boolean;
  onCreate: (reference: string, cents: number) => Promise<boolean>;
  onInvalid: (message: string) => void;
};

export function SuspenseForm({ disabled, onCreate, onInvalid }: Props) {
  const [reference, setReference] = useState("");
  const [amount, setAmount] = useState("");

  async function submit(event: FormEvent) {
    event.preventDefault();
    const parsed = parseEuros(amount);

    if ("error" in parsed) {
      onInvalid(parsed.error);
      return;
    }

    if (await onCreate(reference, parsed.cents)) {
      setReference("");
      setAmount("");
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <div className="field">
        <label htmlFor="reference">Reference</label>
        <input
          id="reference"
          value={reference}
          onChange={(event) => setReference(event.target.value)}
          placeholder="TX-001"
          autoComplete="off"
          spellCheck={false}
        />
      </div>
      <div className="field">
        <label htmlFor="amount">Amount</label>
        <input
          id="amount"
          value={amount}
          onChange={(event) => setAmount(event.target.value)}
          placeholder="200.00"
          inputMode="decimal"
          autoComplete="off"
        />
      </div>
      <button type="submit" className="primary" disabled={disabled}>
        Create suspense
      </button>
    </form>
  );
}

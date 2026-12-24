import type { FinalAction, Transaction } from "../lib/api";
import { formatEuros } from "../lib/money";

type Props = {
  transactions: Transaction[];
  disabled: boolean;
  onFinalize: (reference: string, action: FinalAction) => void;
};

export function TransactionTable({ transactions, disabled, onFinalize }: Props) {
  if (transactions.length === 0) {
    return <p className="empty">Nothing recorded yet. Reserve funds with the form above.</p>;
  }

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th scope="col">Transaction</th>
            <th scope="col" className="numeric">Value</th>
            <th scope="col">Status</th>
            <th scope="col">Actions</th>
          </tr>
        </thead>
        <tbody>
          {transactions.map(({ reference, amountMinor, status }) => (
            <tr key={reference}>
              <th scope="row">{reference}</th>
              <td className="numeric">{formatEuros(amountMinor)}</td>
              <td>
                <span className={`status ${status.toLowerCase()}`}>{status}</span>
              </td>
              <td className="actions">
                {status === "Suspense" && (
                  <>
                    <button type="button" disabled={disabled} onClick={() => onFinalize(reference, "commit")}>
                      Commit
                    </button>
                    <button type="button" disabled={disabled} onClick={() => onFinalize(reference, "unwind")}>
                      Unwind
                    </button>
                  </>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

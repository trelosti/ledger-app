import { type FormEvent, type InputHTMLAttributes, type Ref, useRef, useState } from "react";
import { ApiError } from "../lib/api";
import { parseEuros } from "../lib/money";
import { referenceError } from "../lib/reference";

type FieldErrors = { reference?: string; amount?: string };

type Props = {
  disabled: boolean;
  onCreate: (reference: string, cents: number) => Promise<void>;
  onSubmit: () => void;
  onError: (error: unknown) => void;
};

const fieldByErrorCode: Record<string, keyof FieldErrors> = {
  reference_conflict: "reference",
  insufficient_funds: "amount",
};

export function SuspenseForm({ disabled, onCreate, onSubmit, onError }: Props) {
  const [reference, setReference] = useState("");
  const [amount, setAmount] = useState("");
  const [errors, setErrors] = useState<FieldErrors>({});
  const referenceInput = useRef<HTMLInputElement>(null);
  const amountInput = useRef<HTMLInputElement>(null);

  async function submit(event: FormEvent) {
    event.preventDefault();
    onSubmit();

    const invalidReference = referenceError(reference);
    const parsed = parseEuros(amount);

    if (invalidReference || "error" in parsed) {
      setErrors({
        reference: invalidReference ?? undefined,
        amount: "error" in parsed ? parsed.error : undefined,
      });
      (invalidReference ? referenceInput : amountInput).current?.focus();
      return;
    }

    setErrors({});

    try {
      await onCreate(reference, parsed.cents);
      setReference("");
      setAmount("");
    } catch (error) {
      const field = error instanceof ApiError && error.code ? fieldByErrorCode[error.code] : undefined;

      if (field) {
        setErrors({ [field]: (error as ApiError).message });
      } else {
        onError(error);
      }
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <Field
        id="reference"
        label="Reference"
        error={errors.reference}
        inputRef={referenceInput}
        value={reference}
        onChange={(event) => {
          setReference(event.target.value);
          setErrors((current) => ({ ...current, reference: undefined }));
        }}
        placeholder="TX-001"
        spellCheck={false}
      />
      <Field
        id="amount"
        label="Amount"
        error={errors.amount}
        inputRef={amountInput}
        value={amount}
        onChange={(event) => {
          setAmount(event.target.value);
          setErrors((current) => ({ ...current, amount: undefined }));
        }}
        placeholder="200.00"
        inputMode="decimal"
      />
      <button type="submit" className="primary" disabled={disabled}>
        Create suspense
      </button>
    </form>
  );
}

type FieldProps = InputHTMLAttributes<HTMLInputElement> & {
  id: string;
  label: string;
  error: string | undefined;
  inputRef: Ref<HTMLInputElement>;
};

function Field({ id, label, error, inputRef, ...input }: FieldProps) {
  const errorId = `${id}-error`;

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input
        {...input}
        id={id}
        ref={inputRef}
        autoComplete="off"
        aria-invalid={error !== undefined}
        aria-describedby={error ? errorId : undefined}
      />
      {error && (
        <p id={errorId} role="alert" className="field-error">
          {error}
        </p>
      )}
    </div>
  );
}

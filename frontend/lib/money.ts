export type ParsedAmount = { cents: number } | { error: string };

const amountPattern = /^(\d+)(?:[.,](\d{1,2}))?$/;
const euroFormat = new Intl.NumberFormat("en-IE", { style: "currency", currency: "EUR" });

export function parseEuros(input: string): ParsedAmount {
  const match = amountPattern.exec(input.trim());

  if (!match) {
    return { error: "Enter an amount in euros with up to two decimals, for example 200.50." };
  }

  const cents = Number(match[1] + (match[2] ?? "").padEnd(2, "0"));

  if (cents === 0) {
    return { error: "The amount must be greater than zero." };
  }

  if (!Number.isSafeInteger(cents)) {
    return { error: "The amount is too large." };
  }

  return { cents };
}

export function formatEuros(cents: number): string {
  return euroFormat.format(cents / 100);
}

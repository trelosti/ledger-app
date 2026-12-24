import assert from "node:assert/strict";
import { test } from "node:test";
import { formatEuros, parseEuros } from "./money.ts";

const valid: [string, number][] = [
  ["200", 20000],
  ["200.5", 20050],
  ["200.50", 20050],
  ["200,50", 20050],
  [" 0.01 ", 1],
  ["1.10", 110],
  ["4.35", 435],
  ["1000.00", 100000],
];

for (const [input, cents] of valid) {
  test(`"${input}" is ${cents} cents`, () => {
    assert.deepEqual(parseEuros(input), { cents });
  });
}

const invalid = ["", " ", "abc", "-1", "0", "0.00", "1.234", "1,000", "1.", ".5", "1e3", "€5", "1 000", "99999999999999999999"];

for (const input of invalid) {
  test(`"${input}" is rejected`, () => {
    assert.ok("error" in parseEuros(input));
  });
}

test("cents are displayed in euros", () => {
  assert.equal(formatEuros(100000), "€1,000.00");
  assert.equal(formatEuros(1), "€0.01");
  assert.equal(formatEuros(0), "€0.00");
});

import assert from "node:assert/strict";
import { test } from "node:test";
import { referenceError } from "./reference.ts";

for (const reference of ["TX-001", "a", "A.b_c~d-9", "x".repeat(100)]) {
  test(`"${reference}" is accepted`, () => {
    assert.equal(referenceError(reference), null);
  });
}

for (const reference of ["", "   "]) {
  test(`blank reference "${reference}" is required`, () => {
    assert.equal(referenceError(reference), "Enter a reference.");
  });
}

for (const reference of [" TX", "TX ", "TX 1", "TX/1", "TX%20", "ТХ", "€", ".", "..", "TX\n"]) {
  test(`${JSON.stringify(reference)} has unsupported characters`, () => {
    assert.match(referenceError(reference) ?? "", /^Use only/);
  });
}

test("a reference longer than 100 characters is rejected", () => {
  assert.equal(referenceError("x".repeat(101)), "Use at most 100 characters.");
});

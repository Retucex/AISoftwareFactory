import assert from "node:assert/strict";
import { test } from "node:test";
import { truncate } from "../src/text.js";

test("keeps short text", () => {
  assert.equal(truncate("Groceries", 20), "Groceries");
  assert.equal(truncate("exactly", 7), "exactly");
});

test("cuts at a word boundary", () => {
  assert.equal(truncate("Plan the spring garden beds", 16), "Plan the spring…");
  assert.ok(truncate("Plan the spring garden beds", 16).length <= 16);
});

test("cuts one long word hard", () => {
  assert.equal(truncate("Supercalifragilistic", 8), "Superca…");
});

test("rejects a width below one", () => {
  assert.throws(() => truncate("x", 0), RangeError);
});

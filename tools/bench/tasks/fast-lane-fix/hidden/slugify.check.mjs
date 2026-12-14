import assert from "node:assert/strict";
import { test } from "node:test";
import { slugify } from "../src/text.js";

test("keeps digits", () => {
  assert.equal(slugify("Top 10 tips"), "top-10-tips");
  assert.equal(slugify("2026 plan, v2"), "2026-plan-v2");
});

test("still joins words with single dashes", () => {
  assert.equal(slugify("Hello, World!"), "hello-world");
  assert.equal(slugify("  Many   spaces  "), "many-spaces");
});

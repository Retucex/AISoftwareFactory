import assert from "node:assert/strict";
import { test } from "node:test";
import { slugify, titleCase } from "../src/text.js";

test("slugify joins lowercase words with dashes", () => {
  assert.equal(slugify("Hello, World!"), "hello-world");
  assert.equal(slugify("  Many   spaces  "), "many-spaces");
});

test("titleCase capitalises each word", () => {
  assert.equal(titleCase("the quick fox"), "The Quick Fox");
});

import assert from "node:assert/strict";
import { test } from "node:test";
import { slugify } from "../src/text.js";

test("slugify keeps digits", () => assert.equal(slugify("Top 10 tips"), "top-10-tips"));

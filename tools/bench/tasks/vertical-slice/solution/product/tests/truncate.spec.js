import assert from "node:assert/strict";
import { test } from "node:test";
import { truncate } from "../src/text.js";

test("truncate cuts at a word boundary", () => assert.equal(truncate("Plan the spring garden beds", 16), "Plan the spring…"));

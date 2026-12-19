// Tests for the GitHub bridge, against a fake gh: node --test bridges/github/read.test.mjs
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { chmodSync, existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { delimiter, join } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";

const bridge = fileURLToPath(new URL("./read.mjs", import.meta.url));
const issueUrl = "https://github.com/acme/api/issues/12";
const prUrl = "https://github.com/acme/api/pull/14";
const issue = { title: 'Retry "fast"', state: "OPEN", labels: [{ id: "x", name: "bug", color: "f00" }, { name: "ready-for-agent" }], url: issueUrl };
const pr = { title: "Retry", state: "MERGED", reviewDecision: "APPROVED", closingIssuesReferences: [{ number: 12, url: issueUrl }], url: prUrl };

// The fake gh is a shell script, so these run where the toolkit does (Linux, macOS).
const posix = { skip: process.platform === "win32" };

/** Runs the bridge with a gh that answers `issue` and `pr` (an object, or a message to fail with); null: no gh. */
function read(args, { answers = {}, gh = true, env = {} } = {}) {
  const dir = mkdtempSync(join(tmpdir(), "bridge-"));
  try {
    const calls = join(dir, "calls");
    if (gh) {
      const cases = Object.entries(answers).map(([kind, a]) => {
        writeFileSync(join(dir, kind), typeof a === "string" ? a : JSON.stringify(a));
        return typeof a === "string" ? `${kind}) cat "${dir}/${kind}" >&2; exit 1 ;;` : `${kind}) cat "${dir}/${kind}" ;;`;
      });
      writeFileSync(join(dir, "gh"), `#!/bin/sh\necho "$*" >> "${calls}"\ncase "$1" in\n${cases.join("\n")}\n*) echo unexpected >&2; exit 9 ;;\nesac\n`);
      chmodSync(join(dir, "gh"), 0o755);
    }
    // Without gh, PATH holds no folder that could have the developer's own.
    const PATH = gh ? [dir, "/usr/bin", "/bin"].join(delimiter) : dir;
    const r = spawnSync(process.execPath, [bridge, ...args], { cwd: dir, encoding: "utf8", env: { PATH, HOME: dir, ...env } });
    return {
      code: r.status, out: r.stdout, err: r.stderr, json: r.status === 0 ? JSON.parse(r.stdout) : null,
      calls: existsSync(calls) ? readFileSync(calls, "utf8").trim().split("\n") : [],
      touched: existsSync(join(dir, "touched")),
    };
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

test("reads an issue: title, state and label names", posix, () => {
  const r = read([issueUrl], { answers: { issue } });
  assert.equal(r.err, "");
  assert.deepEqual(r.json, { schemaVersion: 1, kind: "issue", url: issueUrl, title: 'Retry "fast"', state: "open", labels: ["bug", "ready-for-agent"] });
  assert.deepEqual(r.calls, [`issue view ${issueUrl} --json title,state,labels,url`]);
});

test("reads a pull request: state, review and the issues it closes", posix, () => {
  const r = read([prUrl], { answers: { pr } });
  assert.deepEqual(r.json, { schemaVersion: 1, kind: "pull-request", url: prUrl, title: "Retry", state: "merged", review: "approved", issues: [issueUrl] });
  assert.equal(r.calls.length, 1);
});

for (const [decision, review] of [["CHANGES_REQUESTED", "changes-requested"], ["REVIEW_REQUIRED", "required"], ["", "none"]])
  test(`review "${decision}" is ${review}`, posix, () => {
    const r = read([prUrl], { answers: { pr: { ...pr, state: "CLOSED", reviewDecision: decision, closingIssuesReferences: [] } } });
    assert.equal(r.json.state, "closed");
    assert.equal(r.json.review, review);
    assert.deepEqual(r.json.issues, []);
  });

test("an issue URL whose number is a pull request's is read as one", posix, () => {
  const r = read(["https://github.com/acme/api/issues/14"], { answers: { issue: { ...issue, url: prUrl }, pr } });
  assert.equal(r.json.kind, "pull-request");
  assert.match(r.calls[1], /^pr view https:\/\/github\.com\/acme\/api\/pull\/14 /);
});

test("drops what a browser adds to the URL", posix, () => {
  for (const url of [issueUrl + "/", issueUrl + "#issuecomment-9", issueUrl + "?x=1&y=2", prUrl + "/files"])
    assert.doesNotMatch(read([url], { answers: { issue, pr } }).calls.join("\n"), /#|\?|files|\/ /, url);
});

test("refuses anything else without running gh", posix, () => {
  for (const url of [
    issueUrl + ";touch touched", "https://github.com/acme/$(touch touched)/issues/1", "https://github.com/acme/api/issues/1\ntouch touched",
    "https://github.com/acme/api/issues/1`touch touched`", "--web", "12", "https://github.com/acme/api", "http://github.com/acme/api/issues/1",
    "https://github.com/acme/api/issues/x", "https://github.com/../api/issues/1", "https://github.com/acme/../issues/1",
    "https://example.com/acme/api/issues/1", "https://github.com@example.com/acme/api/issues/1", "https://github.com.example.com/acme/api/issues/1",
  ]) {
    const r = read([url], { answers: { issue, pr } });
    assert.equal(r.code, 1, url);
    assert.equal(r.out, "", url);
    assert.match(r.err, /^bridge github: /, url);
    assert.deepEqual(r.calls, [], url);
    assert.equal(r.touched, false, url);
  }
});

test("accepts the host GH_HOST names, beside github.com", posix, () => {
  const url = "https://git.acme.test/acme/api/issues/12";
  assert.equal(read([url], { answers: { issue: { ...issue, url } }, env: { GH_HOST: "git.acme.test" } }).json.url, url);
  assert.equal(read([issueUrl], { answers: { issue }, env: { GH_HOST: "git.acme.test" } }).code, 0);
  assert.match(read([url]).err, /GH_HOST/);
});

test("a missing gh is named, with where to get it", posix, () => {
  const r = read([issueUrl], { gh: false });
  assert.equal(r.code, 1);
  assert.match(r.err, /gh is not installed.*https:\/\/cli\.github\.com/);
});

test("passes on gh's message when it fails", posix, () => {
  const r = read([issueUrl], { answers: { issue: "To get started with GitHub CLI, please run:  gh auth login\n" } });
  assert.equal(r.code, 1);
  assert.equal(r.out, "");
  assert.match(r.err, /gh auth login/);
});

test("an answer in another shape, or a state it does not know, is an error", posix, () => {
  for (const answer of [{}, { ...issue, state: "LOCKED" }, { ...issue, labels: null }]) {
    const r = read([issueUrl], { answers: { issue: answer } });
    assert.equal(r.code, 1);
    assert.equal(r.out, "");
    assert.match(r.err, /^bridge github: gh answered/);
  }
});

test("without one URL it prints its usage", posix, () => {
  for (const args of [[], [issueUrl, prUrl]]) {
    const r = read(args);
    assert.equal(r.code, 2);
    assert.match(r.err, /usage: node read\.mjs <url>/);
  }
});

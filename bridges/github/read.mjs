// The GitHub bridge: node read.mjs <url> prints an issue or pull request as JSON
// (the contract is ../README.md). It reads through gh, with the person's own login.
import { spawnSync } from "node:child_process";

class BridgeError extends Error {}

const STATES = { issue: { OPEN: "open", CLOSED: "closed" }, pr: { OPEN: "open", MERGED: "merged", CLOSED: "closed" } };
const REVIEWS = { APPROVED: "approved", CHANGES_REQUESTED: "changes-requested", REVIEW_REQUIRED: "required", "": "none" };

/** The kind and plain URL of an issue or pull request, rebuilt from its checked parts; what a browser adds is dropped. */
function parse(url) {
  const m = /^https:\/\/([A-Za-z0-9.-]+)\/([A-Za-z0-9][\w-]*)\/((?!\.\.?\/)[\w.-]+)\/(issues|pull)\/([0-9]+)(\/[\w/-]*)?(\?[^\s#]*)?(#\S*)?$/.exec(url);
  if (!m) throw new BridgeError(`not the URL of a GitHub issue or pull request: ${JSON.stringify(url)}`);
  const [, host, owner, repo, path, number] = m;
  // gh contacts whatever host a URL names, so only the ones the person uses pass.
  const own = process.env.GH_HOST;
  if (host.toLowerCase() !== "github.com" && host.toLowerCase() !== own?.toLowerCase())
    throw new BridgeError(`${host} is not github.com; for GitHub Enterprise, set GH_HOST=${host}`);
  return { kind: path === "pull" ? "pr" : "issue", url: `https://${host}/${owner}/${repo}/${path}/${number}` };
}

/** What `gh <kind> view <url>` answers, as an object. */
function gh(kind, url, fields) {
  const r = spawnSync("gh", [kind, "view", url, "--json", fields], { encoding: "utf8", stdio: ["ignore", "pipe", "pipe"], timeout: 60_000 });
  if (r.error?.code === "ENOENT") throw new BridgeError("gh is not installed: https://cli.github.com");
  if (r.error) throw new BridgeError(`gh failed: ${r.error.message}`);
  if (r.status !== 0) throw new BridgeError(r.stderr.trim() || `gh exited with ${r.status}`);
  try {
    return JSON.parse(r.stdout);
  } catch {
    throw new BridgeError("gh answered something that is not JSON");
  }
}

/** A value gh gave, in the contract's words. */
function word(map, value, what) {
  if (typeof value !== "string" || !Object.hasOwn(map, value)) throw new BridgeError(`gh answered a ${what} this bridge does not know: ${JSON.stringify(value)}`);
  return map[value];
}

function list(value, key, what) {
  if (!Array.isArray(value)) throw new BridgeError(`gh answered no list of ${what}`);
  return value.map((v) => v[key]);
}

function read(url) {
  const at = parse(url);
  if (at.kind === "issue") {
    const i = gh("issue", at.url, "title,state,labels,url");
    // Issues and pull requests share one number space, and gh answers for either.
    const pull = typeof i.url === "string" && i.url.includes("/pull/") ? parse(i.url) : null;
    if (!pull)
      return { schemaVersion: 1, kind: "issue", url: i.url, title: i.title, state: word(STATES.issue, i.state, "state"), labels: list(i.labels, "name", "labels") };
    at.url = pull.url;
  }
  const p = gh("pr", at.url, "title,state,reviewDecision,closingIssuesReferences,url");
  return {
    schemaVersion: 1, kind: "pull-request", url: p.url, title: p.title, state: word(STATES.pr, p.state, "state"),
    review: word(REVIEWS, p.reviewDecision, "review state"), issues: list(p.closingIssuesReferences, "url", "issues"),
  };
}

const args = process.argv.slice(2);
if (args.length !== 1) {
  console.error("bridge github: usage: node read.mjs <url>");
  process.exitCode = 2;
} else {
  try {
    console.log(JSON.stringify(read(args[0])));
  } catch (e) {
    if (!(e instanceof BridgeError)) throw e;
    console.error(`bridge github: ${e.message}`);
    process.exitCode = 1;
  }
}

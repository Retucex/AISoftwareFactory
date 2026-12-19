// A program run in a real terminal with nobody at the keyboard, for timing
// `factory view` (docs/benchmarks.md §5). `script` (util-linux) gives the
// terminal; Screen keeps what a person would see, from the cursor moves and
// text the program writes. Linux only: macOS's script takes other options.
import { spawn } from "node:child_process";

const wide = (cp) => (cp >= 0x1100 && cp <= 0x115f) || (cp >= 0x2e80 && cp <= 0xa4cf) || (cp >= 0xac00 && cp <= 0xd7a3)
  || (cp >= 0xf900 && cp <= 0xfaff) || (cp >= 0xfe30 && cp <= 0xfe6f) || (cp >= 0xff00 && cp <= 0xff60) || (cp >= 0x1f300 && cp <= 0x1faff);

/** A terminal's text: takes output with write(), gives lines with text(). Colours are dropped. */
export class Screen {
  constructor(cols, rows) {
    Object.assign(this, { cols, rows, x: 0, y: 0, rest: "" });
    this.cells = Array.from({ length: rows }, () => Array(cols).fill(" "));
  }

  write(chunk) {
    const s = this.rest + chunk;
    this.rest = "";
    for (let i = 0; i < s.length;) {
      const c = s[i];
      if (c === "\x1b") {
        const seq = /^\x1b(?:\[([<-?]?)([\d;:]*)[ -/]*([@-~])|\][^\x07\x1b]*(?:\x07|\x1b\\)|P[^\x1b]*\x1b\\|[ -/]+[0-~]|[0-OQ-Z\\^_=>a-z])/.exec(s.slice(i));
        if (!seq) {
          // The rest of a sequence comes with the next chunk.
          if (s.length - i < 4096) { this.rest = s.slice(i); return; }
          i++;
          continue;
        }
        if (seq[3] && !seq[1]) this.control(seq[3], seq[2].split(";").map((n) => parseInt(n, 10)));
        i += seq[0].length;
      } else if (c < " ") {
        if (c === "\r") this.x = 0;
        else if (c === "\n") this.y = Math.min(this.rows - 1, this.y + 1);
        else if (c === "\b") this.x = Math.max(0, this.x - 1);
        i++;
      } else {
        const ch = String.fromCodePoint(s.codePointAt(i));
        if (this.x < this.cols) {
          this.cells[this.y][this.x++] = ch;
          if (wide(ch.codePointAt(0)) && this.x < this.cols) this.cells[this.y][this.x++] = "";
        }
        i += ch.length;
      }
    }
  }

  control(final, n) {
    const at = (i, d = 1) => (n[i] > 0 ? n[i] : d);
    const clampX = (v) => Math.max(0, Math.min(this.cols - 1, v)), clampY = (v) => Math.max(0, Math.min(this.rows - 1, v));
    if (final === "H" || final === "f") { this.y = clampY(at(0) - 1); this.x = clampX(at(1) - 1); }
    else if (final === "A") this.y = clampY(this.y - at(0));
    else if (final === "B") this.y = clampY(this.y + at(0));
    else if (final === "C") this.x = clampX(this.x + at(0));
    else if (final === "D") this.x = clampX(this.x - at(0));
    else if (final === "G") this.x = clampX(at(0) - 1);
    else if (final === "d") this.y = clampY(at(0) - 1);
    else if (final === "J" && n[0] >= 2) this.cells.forEach((r) => r.fill(" "));
    else if (final === "K") this.cells[this.y].fill(" ", n[0] >= 1 ? 0 : this.x, n[0] === 1 ? this.x + 1 : this.cols);
  }

  text() { return this.cells.map((r) => r.join("").trimEnd()).join("\n"); }
}

/** Starts `file args` in a cols x rows terminal. */
export function open(file, args, { cwd, env, cols = 160, rows = 45 }) {
  const quote = (s) => `'${s.replaceAll("'", "'\\''")}'`;
  const command = `stty cols ${cols} rows ${rows}; exec ${[file, ...args].map(quote).join(" ")}`;
  const child = spawn("script", ["-qfec", command, "/dev/null"], { cwd, env: { ...env, TERM: "xterm-256color", SHELL: "/bin/sh" } });
  const screen = new Screen(cols, rows);
  const started = performance.now();
  let check = () => {}, exited = false, failed = null;
  child.stdout.setEncoding("utf8");
  child.stdout.on("data", (d) => { screen.write(d); check(); });
  child.stdin.on("error", () => {});
  child.on("error", (e) => { failed = e; exited = true; check(); });
  const closed = new Promise((done) => child.on("close", () => { exited = true; check(); done(); }));

  /** Milliseconds from `from` until the screen passes `seen`, or an error with the last screen. */
  const until = (what, seen, from = performance.now(), timeout = 30_000) => new Promise((done, fail) => {
    const end = (f, v) => { clearTimeout(timer); check = () => {}; f(v); };
    const lost = (why) => end(fail, new Error(`${what}: ${why}; the screen was:\n${failed?.message ?? screen.text()}`));
    const timer = setTimeout(() => lost(`not shown in ${timeout} ms`), timeout);
    check = () => {
      if (seen(screen.text())) end(done, performance.now() - from);
      else if (exited) lost("the program ended");
    };
    check();
  });
  return {
    screen, started, until,
    press: (keys) => { child.stdin.write(keys); return performance.now(); },
    close: async () => {
      const timer = setTimeout(() => child.kill("SIGKILL"), 3000);
      child.kill("SIGTERM");
      await closed;
      clearTimeout(timer);
    },
  };
}

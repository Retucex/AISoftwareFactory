---
type: question
title: "groma: one file the cpp scanner cannot parse empties the scan"
description: "Draft issue for groma: skip a C++ file that does not parse, and let the scan report the failure."
status: open
stage: operate
priority: low
tags: [upstream]
repos: []
tasks: [TASK-112]
resource:
answer:
---

## Question

A draft issue for https://github.com/MrLesk/groma.md, not sent. Once it is, put its URL in `resource` and on TASK-112.

**Title:** scanner-cpp: one file that does not parse drops every other file, and `groma scan` exits 0

**Body:**

groma 0.8.0, `@groma/scanner-cpp` 0.1.1, Linux.

**Steps.** Two files. `math.cpp`:

```cpp
int add(int a, int b) { return a + b; }
```

and `x.h`, an enum built from an X-macro, which is valid C++:

```cpp
#define FIELDS(X) X(a) X(b)
enum Id {
#define X(n) ID_##n,
  FIELDS(X)
#undef X
  ID_COUNT
};
```

```console
$ groma init --directory groma demo
$ groma plugin add @groma/scanner-cpp@0.1.1
$ groma scan
ok
created 0, refreshed 0, matched 0
cpp: cpp: x.h:3:1: unsupported or invalid C++ syntax near "#define X(n) ID_##n, ...". Source macros are not expanded. (saved scanner data kept)
$ echo $?
0
```

`math.cpp` is missing from the map too. An array initialiser built the same way fails the same way; X-macros used for struct members parse fine.

**What would help.**

1. Skip the file that does not parse, report it, and keep the rest of the scan.
2. A non-zero exit when a scanner fails, or a `--strict` option that gives one, so a script can tell.

**What I do today.** I add each such file to the scanner's `exclude` in `config.json`, one scan at a time, since each scan names only the first.

## Context

Found on a real repo in TASK-105 ([hands-on checks](../research/tool-hands-on-checks.md)) and reproduced with these two files on 2026-12-19. `factory register` passes the scanner error on and names the `exclude` setting.

## Answer

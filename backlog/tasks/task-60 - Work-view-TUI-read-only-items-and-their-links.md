---
id: TASK-60
title: 'Work view TUI, read-only: items and their links'
status: In Progress
assignee: []
created_date: '2026-12-14T20:25:04Z'
updated_date: '2026-12-14T22:33:25Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies:
  - TASK-56
  - TASK-57
references:
  - knowledge/research/unified-work-view.md
priority: high
ordinal: 68000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
First cut of the decision-11 TUI on Terminal.Gui, a front end over factory links --json. Lists tasks, decisions, changes and specs; a detail pane shows the selected item's links, and following a link selects that item. No updates yet.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Lists tasks (filterable by status and label), decisions, changes and specs of the current workspace
- [x] #2 Detail pane shows the selected item's neighbours from factory links; Enter on one jumps to it
- [x] #3 Reads only through factory links and the tools' JSON commands
- [ ] #4 Owner has used it on this toolkit's board and on personal-factory; findings filed as tasks
- [x] #5 docs/user-guide.md updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From the TASK-57 spike (research §6): pin Terminal.Gui [2.6.0] in Factory.Cli.csproj; the TUI is a ported command in the factory binary (e.g. factory view), its code in its own folder. TextView is obsolete in 2.6.0 (an error under TreatWarningsAsErrors): use Label or other views. Exclude Onigwrap's native assets to keep one file. Without a real terminal size (under script) it hangs on the alternate screen: refuse to start when stdout is not a terminal. Put global keys on app.Keyboard.KeyDown; a focused ListView takes keys first. Use WorkGraph in-process (tools/factory/Factory.Cli/Work/) rather than spawning factory links.

Built 2026-12-14: `factory view` (Commands/ViewCommand.cs), Terminal.Gui code in Factory.Cli/Tui/ (ViewApp.cs draws; ViewModel.cs holds filter, selection, jumps and back, unit-tested in ViewModelTests.cs). Reads through WorkLoader/WorkGraph in-process, the join behind factory links. Terminal.Gui pinned [2.6.0], Onigwrap native assets excluded; AOT publish clean, binary 10.4 MB (was 3.9). Refuses without a sized interactive terminal. Docs lists docs too (key 5). Checked in tmux on this board: filter, kinds, follow, back, reload, quit. Left for the owner: AC #4, use it here and on personal-factory and file findings. Not done: wrapping long rows (lists truncate), horizontal scroll, only linux-x64 built.

2026-12-14, owner feedback: a status filter seemed broken (Esc cleared the filter but kept focus there, so the next / was typed into it); Esc now clears and returns, and plain words also match status. Added the item's full text, rendered with Terminal.Gui's own Markdown view (Markdig, no syntax highlighter, so Onigwrap stays excluded): Work/ItemContent.cs builds it from backlog task/decision view --json, openspec show, or the knowledge file; '<' outside code is escaped so placeholders like <id> survive. Tab, Shift+Tab and the text pane's scroll keys are handled in ViewApp (Tab did not move between panes, and Markdown binds no scroll keys). Binary 11.7 MB.

2026-12-14, owner feedback round 2: held-down arrow lagged (each row read its text synchronously), so the text now loads 120 ms after the selection rests, off the UI thread (ViewApp.ShowText; ViewModel content cache is concurrent, with a generation guard against reloads). Arrow keys at a list's ends no longer move focus to the filter (swallowed; filter has TabStop NoStop). Added quoted phrases in the filter, quick status (s/S) and label (l/L) filters, c to clear, sort (o: board, id, status, title, priority, updated; O reverses), and per-kind filter/sort state. WorkTask carries priority and updatedAt; WorkLoader reads the board's status order only for the view (statuses: true).

2026-12-14, owner feedback round 3: task rows show a priority column; colours follow Rosé Pine (Tui/Palette.cs maps the model's palette-free Tone roles; rows and links draw through SpanListSource, the kind bar, heading and key hints through SpanView, which word-wraps); c also resets the sort (a jump that must clear hiding filters keeps the sort).
<!-- SECTION:NOTES:END -->

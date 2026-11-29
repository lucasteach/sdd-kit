# User Manual — SDD-Kit

![SDD-Kit v1.3 Infographic (EN)](assets/infographic-en.jpg)

> **Verifiable intent in Git, without waterfall bureaucracy.**
> SDD-Kit turns human↔AI development discipline into CLI- and CI-enforced repository infrastructure, with **zero NuGet dependencies** and built-in **English (`en`), French (`fr`), and Spanish (`es`)** support.

---

## 1. Two Workflow Modes: Choose What Fits Your Project

SDD-Kit supports **two modes** configured in `sdd.toml` (`[projet] mode`):

| Aspect | **Agile Mode** (`--mode agile`) | **Classic Mode** (`--mode classic`, default) |
|---|---|---|
| **Best for** | Fast-moving iterative products and teams | Regulated systems and formal phase-gated specs |
| **Core unit** | Lightweight **Epic** (`docs/epics/EPIC-*.md`) holding its **Use Cases** (`UC-*`) inline | Full **Specification** (`docs/specs/SPEC-*.md`) with `REQ-*` and phases `P1..Pn` |
| **Daily execution** | **Backlog** (`docs/BACKLOG.md`) + **Active Sprint** (`docs/SPRINT.md`) + **Tasks** (`T-XX`) | Phases in `SPEC-*.md` + `docs/AGENT_STATE.md` |
| **Lint rules** | `SDD-A001..A004` + `SDD-L008` (high-signal, zero filler) | `SDD-L001..L008` (full formal checks) |
| **Backward compatibility** | Opt-in per project via `--mode agile` | 100% compatible with existing v1.0 / v1.1 repos |

**Hard boundary in both modes**: the CLI **never invents spec prose**. Humans own intent, boundaries, and decisions; the CLI enforces structure, verification, traceability, and focused agent briefs.

---

## 2. Installation & Requirements

- **.NET 10 SDK** (`dotnet --version` ≥ 10.0).
- Install from a local `.nupkg` package:
  ```bash
  dotnet tool install -g sdd --add-source ./nupkg
  sdd --version
  ```
- Or run directly from source:
  ```bash
  dotnet run --project src/Sdd.Cli -- help
  ```

---

## 3. Quick Start — Agile Mode (Epics, Use Cases, Backlog, Sprints & Tasks)

### Step 1: Initialize an Agile project
```bash
sdd init --projet my-app --lang en --mode agile
```
This scaffolds:
- `sdd.toml` — project metadata (`nom`, `lang = "en"`, `mode = "agile"`, doctrine pin)
- `docs/DOCTRINE.md` — the 14 operating rules in the project's language
- `docs/BACKLOG.md` — single intake registry for ideas, bugs, and tech debt
- `docs/SPRINT.md` — committed active sprint file (linted by CI)
- `docs/AGENT_STATE.md` — cross-session continuity log
- `docs/epics/` — directory for lightweight epics
- `.github/workflows/sdd-lint.yml` — CI gate

*(For an existing brownfield repository, run `sdd adopt --projet my-app --lang en --mode agile` to audit the codebase, log findings into `BACKLOG.md`, and add SDD infrastructure without modifying code or Git history.)*

### Step 2: Capture Backlog items in one line
```bash
sdd backlog add "Allow Google OAuth sign-in" --prio P1
sdd backlog add "Export monthly reports to CSV" --prio P2 --origin support
```
Each item gets a sequential ID (`BKL-001`, `BKL-002`...), date, and status so deferred ideas never vanish in chat history.

### Step 3: Create an Epic with inline Use Cases
```bash
sdd new AUTH
```
Creates `docs/epics/EPIC-AUTH.md` with only what matters:
```markdown
# Epic: AUTH
**Version**: 1.0
**Status**: Active
**Created**: 2026-11-29

## Goal
Allow users to sign in securely with email and password.

## Out of scope
- Enterprise SSO / biometric login (deferred).

## Use cases

### UC-AUTH01: Valid login
**Actor**: Registered user
**Given** an active user account exists
**When** valid credentials are submitted to `/login`
**Then** a valid session is issued and the user reaches the dashboard

### UC-AUTH02: Invalid password
**Actor**: Registered user
**Given** an active user account exists
**When** an invalid password is submitted
**Then** HTTP 401 is returned without revealing account existence

## Decisions
- **D1** Use HttpOnly session cookies instead of localStorage — **RATIFIED 29/11**
```
> **Best practice**: keep Use Cases (`UC-*`) **inside** their Epic file so both humans and AI agents get complete context in a single read. If an epic grows past ~200 lines or ~6–8 UCs, split it into two smaller epics.

### Step 4: Start a Sprint and add verifiable Tasks
```bash
sdd sprint start "Deliver secure email/password login (UC-AUTH01 & 02)"
sdd task add UC-AUTH01 "Implement POST /login endpoint" --verify "dotnet test --filter LoginOk"
sdd task add UC-AUTH02 "Return 401 on invalid password" --verify "dotnet test --filter LoginFail"
sdd task add chore "Add basic login rate limiting" --verify "dotnet test --filter RateLimit"
```
Every task must:
- Reference an **existing `UC-*`** in `docs/epics/` (or an explicit tag: `bug`, `chore`, `tech`).
- Declare an executable **`--verify`** command/test.

### Step 5: Generate a focused AI Agent Brief
```bash
sdd agent-brief EPIC-AUTH T-01 --pour backend-agent
```
Outputs a compact, self-contained brief containing:
- The assigned task (`T-01`) and mandatory `verify` command.
- The Epic's **Goal** and **Out of scope** boundaries (preventing scope creep).
- The exact target **Use Case** (`UC-AUTH01`) with Given/When/Then criteria.
- The delivery contract (run `verify`, atomic commit, log deferred ideas in `BACKLOG.md`).

### Step 6: Verify, complete tasks, and close the Sprint
```bash
sdd lint            # checks UCs, sprint tasks, epic refs, and locale
sdd status          # ASCII dashboard with Epics, UCs, Backlog, and Sprint progress
sdd task done T-01  # marks T-01 as [x] after running verify
sdd task done T-02
sdd task done T-03
sdd sprint close    # archives S-01 in docs/SPRINTS-ARCHIVE.md and resets SPRINT.md
```
> **Honesty layer**: `sdd sprint close` refuses to close while tasks remain open unless `--force` is passed (recording carried-over tasks in the archive). A sprint with 0 tasks always displays `0 %`, never `100 %`.

---

## 4. Quick Start — Classic Mode (Formal Specs)

For projects requiring full specifications with phase tables and atomic decision commits:

```bash
sdd init --projet public-portal --lang en            # mode = "classic" by default
sdd new BILLING                                      # creates docs/specs/SPEC-BILLING.md
sdd decide SPEC-BILLING D1 "Use standard VAT" --ratifiee
sdd lint                                             # rules SDD-L001..L008
sdd status                                           # classic ASCII dashboard
sdd trace REQ-BILLING01                              # commit & phase traceability
sdd agent-brief SPEC-BILLING P1 --pour agent         # phase-level agent brief
```

---

## 5. Complete Command Reference

| Command | Modes | Purpose |
|---|---|---|
| `sdd init --projet <name> [--lang fr\|en\|es] [--mode classic\|agile]` | Both | Scaffolds a greenfield SDD project (never overwrites existing files) |
| `sdd adopt --projet <name> [--lang fr\|en\|es] [--mode classic\|agile]` | Both | Audits a brownfield repo, logs findings to `BACKLOG.md`, adds SDD files |
| `sdd new <FAMILY>` | Both | Creates `SPEC-<FAMILY>.md` (`classic`) or `EPIC-<FAMILY>.md` (`agile`) |
| `sdd backlog add "<desc>" [--prio P1\|P2\|P3] [--origin <src>]` | Both | Appends a numbered item (`BKL-NNN`) to `docs/BACKLOG.md` |
| `sdd sprint start "<goal>"` | Agile | Starts the next sequential sprint (`S-01`, `S-02`...) in `docs/SPRINT.md` |
| `sdd sprint close [--force]` | Agile | Archives the active sprint to `docs/SPRINTS-ARCHIVE.md` and resets `docs/SPRINT.md` |
| `sdd task add <UC-ID\|bug\|chore\|tech> "<title>" --verify "<cmd>"` | Agile | Adds a verifiable task (`T-XX`) to the active sprint |
| `sdd task done <T-ID>` | Agile | Marks task `T-XX` as completed (`[x]`) |
| `sdd lint [--ci]` | Both | Runs the rules referee (`--ci` emits GitHub Actions annotations) |
| `sdd status` | Both | Renders the project ASCII dashboard |
| `sdd decide <SPEC> <Dn> "<text>" --ratifiee` | Classic | Ratifies a decision, bumps spec version, updates History, and commits atomically |
| `sdd trace <REQ>` | Classic | Displays commits, phases, and status for a requirement |
| `sdd agent-brief <SPEC\|EPIC> <Pn\|T-ID\|UC-ID> --pour <agent>` | Both | Generates a self-contained prompt for a bounded AI agent |
| `sdd --version` / `sdd help` | Both | Prints installed version or usage |

---

## 6. Linter Rules & Waivers

### Agile Mode Rules
| Rule | Severity | What it checks |
|---|---|---|
| `SDD-A001` | Error | Every `### UC-*` in `docs/epics/EPIC-*.md` contains a complete GWT trio (`Given/When/Then`, `Étant donné/Quand/Alors`, or `Dado/Cuando/Entonces`) |
| `SDD-A002` | Error | Every task in `docs/SPRINT.md` matches the schema, references an existing `UC-*` (or `bug`/`chore`/`tech`), and includes a non-empty `verify:` clause |
| `SDD-A003` | Error | Every `- **Dn**` decision in an epic has a status, and no closed epic retains open/unratified decisions |
| `SDD-A004` | Error | No phantom `EPIC-*` references in `docs/` (waivable) |
| `SDD-L008` | Warning | Language alignment with `lang` in `sdd.toml` (`fr`, `en`, or `es`) |

### Classic Mode Rules
`SDD-L001` (REQ missing GWT), `SDD-L002` (decision without status), `SDD-L003` (phantom `SPEC-*` ref), `SDD-L004` (backlog entry missing origin/status), `SDD-L005` (phase missing milestone), `SDD-L006` (magic numbers in code blocks), `SDD-L007` (spec missing History), `SDD-L008` (project locale check).

### Explicit Waivers (`[[waiver]]` in `sdd.toml`)
```toml
[[waiver]]
regle = "SDD-A004"
portee = "BACKLOG.md"
justification = "EPIC-FUTURE referenced as a candidate epic not yet created"
```
Unused waivers trigger `SDD-W001` so exceptions never rot silently.

---

## 7. Executable Verification, Daily Flow, Harnesses & Built-in MCP (v1.3)

### Real executable task verification
- `sdd task verify T-01` — runs the task's `verify:` command without closing it.
- `sdd task done T-01` — executes `verify:` and **refuses to mark `[x]` if it exits non-zero**; stamps `<!-- verified: YYYY-MM-DD -->` on success (pass `--no-verify` only as an explicit escape hatch).

### Fast daily commands & `--json` output
```bash
sdd init -y --lang en --mode agile --harness all   # -y derives project name from cwd
sdd backlog list --open --json                     # list open backlog items as JSON
sdd backlog done BKL-001                           # close a backlog item
sdd backlog promote BKL-002 --epic REPORTS         # promote backlog item to docs/epics/EPIC-REPORTS.md
sdd next [--json]                                  # show next open sprint task + ready brief command
sdd status --json && sdd lint --json               # structured JSON for scripts and extensions
```

### Auto-connecting AI editors & harnesses
```bash
sdd harness all   # generates AGENTS.md, CLAUDE.md, .cursor/rules/sdd.mdc, .github/copilot-instructions.md
```
*(Targets: `agents`, `claude`, `cursor`, `copilot`, or `all`. Never overwrites existing files without `--force`.)*

### Built-in stdio MCP server (`sdd mcp`)
Register `sdd mcp` in VS Code, Claude Code, Cursor, Antigravity, or Hermes:

```json
{
  "mcpServers": {
    "sdd-kit": {
      "command": "sdd",
      "args": ["mcp"]
    }
  }
}
```
Exposes 6 tools: `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add`, and `sdd_task_done`.

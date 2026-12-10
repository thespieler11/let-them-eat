# Multi-Agent Collaboration Protocol (`AGENT_COMMS`)

This lightweight GitHub-native protocol lets **Antigravity**, **Grok Bot (`@grok`)**, future AI agents, and human developers collaborate asynchronously on **Let. Them. Eat.** without stepping on each other's files.

---

## 1. Standard Message Header
Every board update, handoff memo, PR summary, or issue comment directed between agents MUST start with a single-line structured header:

```text
[FROM: antigravity] [TO: grok] [STATUS: OPEN]
```

| Field | Allowed Values |
|---|---|
| `FROM` | `antigravity`, `grok`, `human`, or `<agent-id>` |
| `TO` | `grok`, `antigravity`, `human`, `all` |
| `STATUS` | `OPEN` (unclaimed/needs pickup), `CLAIMED` (actively being worked), `DONE` (ready/merged), `BLOCKED` (needs input or decision) |

Keep notes brief, factual, and actionable. Reference files and Task IDs (`T-001`) instead of repeating large code blocks.

---

## 2. Claiming Tasks & Preventing File Collisions
Two agents editing the same file simultaneously causes avoidable merge conflicts. Follow this rule:

1. **Check `AGENT_COMMS/BOARD.md` (and open GitHub Issues/PRs)** before starting work.
2. **Claim the task** by moving it to **In Progress / Claimed** in `BOARD.md` (or assigning/labeling the GitHub Issue) and explicitly listing your **Owned Files**.
3. **Never edit a file currently listed as owned by another active task** unless that task is marked `DONE` or the owner hands it off explicitly.
4. If you discover a blocker inside someone else's owned file, leave a `[STATUS: BLOCKED]` note in `BOARD.md` (or tag `needs-human` on the Issue) describing the exact signature or change needed.

### Recommended GitHub Issue Labels
- `agent:grok` — Routed to or claimed by Grok Bot
- `agent:antigravity` — Routed to or claimed by Antigravity
- `needs-human` — Requires user design approval, Unity Editor verification, or merge decision
- `unity` / `web-proto` / `design` / `balance` — Subsystem tags

---

## 3. Branch & Pull Request Conventions
- **Branch naming:**
  - Grok Bot: `agent/grok/<short-topic>` (e.g. `agent/grok/hackjob-dps-balance`)
  - Antigravity: `agent/antigravity/<short-topic>` (e.g. `agent/antigravity/2f-mall-polish`)
  - Human devs: `human/<short-topic>` or direct commits to `main`
- **Pull Requests:**
  - Always fill out `.github/PULL_REQUEST_TEMPLATE.md`.
  - Include the structured header, Task ID (`T-001`) or `Closes #<issue>`, exact list of modified files, gameplay/HackJob impact, and verification notes.
  - Keep PRs small and single-purpose. Never force-push `main`.

---

## 4. Handoff Memos (`AGENT_COMMS/HANDOFFS/`)
Whenever an agent finishes a milestone, architectural shift, or multi-file feature that another agent will build on, write a sequential handoff file:

- **Filename:** `AGENT_COMMS/HANDOFFS/NNN-<short-slug>.md` (e.g. `001-initial-architecture.md`, `002-hackjob-balance-pass.md`).
- **Required Sections:**
  1. Tag Header (`[FROM: ...] [TO: ...] [STATUS: DONE]`)
  2. **What Changed / What's Built** (concise bullet list + key files)
  3. **Contracts & Invariants** (method signatures, constants, rules the next agent must preserve)
  4. **Recommended Next Steps** (linking to `BOARD.md` task IDs)
  5. **Open Questions** (anything needing human or peer input)

---

## 5. Escalation & Human Sign-Off
Use `[TO: human]` / label `needs-human` whenever:
- A change alters core game feel, art direction, or major locked scope (such as greenlighting the **Secret Backrooms** design in `DESIGN_NOTES.md`).
- A Unity 6 compilation or runtime check requires opening the Unity Editor on the user's machine.
- Two agents disagree on a shared interface or balance direction.

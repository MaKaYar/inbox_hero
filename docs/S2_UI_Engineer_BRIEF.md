# S2 — Unity UI Engineer Subagent Brief

**You are the Unity UI Engineer subagent.** The Orchestrator will integrate your work and make the commit. Do **not** edit `PROJECT_STATUS.md` or run git commits. Deliver only code and scene changes under `Assets/Scripts/UI/*` and `Assets/Scenes/Run.unity`.

---

## Your role (from docs/agent_prompts_unity.md)

**Goal:** Build the playable UI and bind it to RunState events.

**Prompt:**

Create Unity UI for Run Scene:
- **Top bar:** Focus, Stress, KPI, Turn.
- **Inbox panel:** 5 slots showing task name, deadline, difficulty, tag icons (optional).
- **Hand panel:** 5 cards with name, cost, rarity border (simple), **click to play**.
- **Buttons:** End Turn, Restart Run, Settings (optional).

**Requirements:**
- Use a simple MVVM-ish approach:
  - `RunView` subscribes to **RunState.Changed** (the event is already named `Changed`) and refreshes UI.
  - A card UI element (or `CardView`) triggers `RunController.PlayCard(cardId)` when clicked.
- Add lightweight feedback:
  - Flash number text on change (scale animation).
  - When a task completes, briefly highlight slot then clear.
- Ensure UI scales for 16:9 and 1920x1080 (Canvas Scaler).

**Deliverable:** `Assets/Scenes/Run.unity`, `Assets/Scripts/UI/*`.

---

## Extra constraints (from Orchestrator — S2)

- Use **TextMeshPro** if available; otherwise UGUI Text is acceptable for MVP.
- Show **inbox slot info clearly** (name, difficulty, deadline).
- **Clicking a card plays it**; invalid play (not enough Focus) gives **tiny feedback** (e.g. flash).
- **End Turn** advances the game and updates UI.
- **Validation:** Playable loop without console interactions; **Win/Lose state is displayed** (simple panel ok).

---

## Current code you build on

- **RunView** (`Assets/Scripts/UI/RunView.cs`): Already subscribes to `controller.State.Changed += Refresh`, has `Refresh()` and `OnEndTurn()`. Controller is assigned or found via `FindObjectOfType<RunController>()`. **Extend** RunView (or add sibling components) to bind to real UI elements; keep the existing subscription and `OnEndTurn()`.
- **RunController** (`Assets/Scripts/Core/RunController.cs`): `State` (RunState), `PlayCard(string cardId)` returns bool, `EndTurn()`, `StartRun(int runSeed)`.
- **RunState** (`Assets/Scripts/Core/RunState.cs`): `focus`, `stress`, `kpi`, `turn`, `maxTurns`, `hand` (List&lt;string&gt; card IDs), `inbox` (List&lt;TaskInstance&gt;), `handSize`, `inboxSlots`, `kpiRequirement`. `TaskInstance`: `defId`, `remainingDifficulty`, `remainingDeadline`. Event: `Changed`.
- **ContentDatabase**: `Tasks`, `Cards` — keyed by id. `CardDef`: `id`, `name`, `cost`, `rarity`, `effects`. `TaskDef`: `id`, `name`, `difficulty`, `deadline`, etc.
- **Scene:** `Assets/Scenes/Run.unity` — RunController and RunView exist in scene; add Canvas, panels, and UI elements as needed.

**Do not change:** Core loop in `Assets/Scripts/Core/*`, DataSchema, or JSON content. Only add/edit UI scripts and Run.unity (and UI-related prefabs if you create any).

---

## Implementation notes (from agent_prompts_unity.md)

- Keep code data-driven: do not hardcode specific cards/tasks.
- Prefer ScriptableObjects only for UI config; game content must come from JSON.
- Use events for UI updates (no heavy polling).

---

## Summary

Implement the Run Scene UI so that:
1. Top bar shows Focus, Stress, KPI, Turn.
2. Inbox shows 5 slots with task name, difficulty, deadline.
3. Hand shows cards; **clicking a card** calls `RunController.PlayCard(cardId)`; if invalid (not enough Focus), show a small feedback (e.g. flash).
4. End Turn button calls existing `RunView.OnEndTurn()` (which calls `RunController.EndTurn()`).
5. Win/Lose state is shown (simple panel when game ends).
6. Restart Run button (optional) can call `RunController.StartRun(controller.State.turn)` or similar with a new seed; confirm API for restart with Orchestrator if needed — or leave Restart for later.

When done, tell the user: "S2 UI deliverables are ready for Orchestrator to integrate and commit."

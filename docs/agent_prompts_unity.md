# Cursor Agent Prompts — Unity (Inbox Hero)

Paste these prompts into Cursor Agents. Each agent works in a narrow scope.
Assume docs live in `/docs` and JSON will be copied into `Assets/StreamingAssets/`.

---

## Agent 1 — Unity Game Architect (core loop + data)
**Goal:** Implement core rules, data loading, deterministic RNG, and turn loop.

**Prompt:**
You are implementing a Unity (2022 LTS+) 2D UI-first card roguelite.
Use `/docs/DataSchema.md` as the contract. Content lives in JSON files:
`tasks.json`, `cards.json`, `perks.json`, `bosses.json`.

Implement:
1) Data models (C#) for TaskDef, CardDef, PerkDef, BossDef, EffectDef.
2) A ContentLoader that loads JSON from `Application.streamingAssetsPath`.
3) Core runtime state:
   - RunState: turn, focus, stress, kpi, hand, deck, discard, inbox (5 slots), statuses, rngSeed.
   - TaskInstance (runtime): defId, remainingDifficulty, remainingDeadline.
4) Turn loop controller (RunController):
   - StartRun(seed)
   - StartTurn(): set focus, apply start_turn hooks, spawn tasks, apply automation status.
   - PlayCard(cardId): validate focus, apply effects in order.
   - EndTurn(): decrement deadlines, apply misses, apply end_turn hooks, boss triggers, draw to hand size.
5) Effect system:
   - ApplyEffect(EffectDef) with ops defined in DataSchema.md, including boss ops: spawn_forced, kpi_requirement.
   - Target selection helpers for TaskTarget.
6) Error handling: unknown op -> warning; invalid target -> skip.
7) Deterministic RNG wrapper (System.Random) so simulations reproduce.

Add unit tests using Unity Test Framework for:
- resolve_task reduces difficulty and completes
- overflow adds stress
- deadlines decrement and miss penalties apply
- automation chance is deterministic with seed
- spawn_forced respects inbox overflow rules

Deliverable: `Assets/Scripts/Core/*` + `Assets/Tests/*`.

---

## Agent 2 — Unity UI Engineer (Run Scene UI)
**Goal:** Build the playable UI and bind it to RunState events.

**Prompt:**
Create Unity UI for Run Scene:
- Top bar: Focus, Stress, KPI, Turn.
- Inbox panel with 5 slots showing: task name, deadline, difficulty, tag icons (optional).
- Hand panel showing 5 cards with name, cost, rarity border (simple), click to play.
- Buttons: End Turn, Restart Run, Settings (optional).

Requirements:
- Use a simple MVVM-ish approach:
  - `RunView` subscribes to `RunStateChanged` event and refreshes UI.
  - `CardView` triggers `RunController.PlayCard(cardId)`.
- Add lightweight feedback:
  - Flash number text on change (scale animation).
  - When a task completes, briefly highlight slot then clear.
- Ensure UI scales for 16:9 and 1920x1080 (Canvas Scaler).

Deliverable: `Assets/Scenes/Run.unity`, `Assets/Scripts/UI/*`.

---

## Agent 3 — Balance/Content Agent (JSON tuning)
**Goal:** Tune JSON so MVP win rate is ~35–55% for a basic strategy player.

**Prompt:**
Using the current JSON in `/docs`, propose balance adjustments:
- Adjust spawn_weight, kpi_reward, stress_on_miss, card costs if needed.
- Keep the same IDs. Do not add new ops.
- Provide a short balance memo describing expected outcomes.

Deliverable: PR updating `/docs/*.json` + memo in `/docs/balance_notes.md`.

---

## Agent 4 — QA/Simulation Agent (bot + 1000 runs)
**Goal:** Build a fast simulator and detect softlocks, spikes, and degenerate strategies.

**Prompt:**
Add a simulation mode (no UI) that can run 1000 runs quickly:
- Implement a simple bot:
  - Always play the cheapest cards first
  - Prefer cards that target lowest_deadline
  - End turn when focus < minCost
- Report:
  - win rate
  - average stress end
  - average KPI end
  - overflow count distribution
- Detect softlocks:
  - no playable cards + inbox full + stress inevitable
- Add tests for any discovered bugs.

Deliverable: `Assets/Scripts/Sim/*` + `Assets/Tests/Sim/*`.

---

## Agent 5 — Steam/Build Agent (Unity packaging)
**Goal:** Prepare for Steam build and basic achievements scaffolding (optional).

**Prompt:**
Prepare Windows builds:
- Add build script or documented steps (Editor menu item) to build Win64.
- Add `PlayerSettings` guidance (fullscreen, resolution, icon placeholders).
- Add basic local save system for settings.
Optionally scaffold Steamworks.NET integration behind a compile flag:
- Initialize Steam if present, otherwise fallback.

Deliverable: `README_BUILD.md` + scripts in `Assets/Editor/*`.

---

## Implementation notes (for all agents)
- Keep code data-driven: do not hardcode specific cards/tasks.
- Prefer ScriptableObjects only for UI config; game content must come from JSON.
- Use events for UI updates (no heavy polling).

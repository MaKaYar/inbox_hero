# Data Schema — Inbox Hero: Office Roguelite (v1)

## Purpose
Defines all data-driven game content formats. Adding content must NOT require code changes.

## General Rules
- All `id` fields are unique strings in `snake_case`
- All numbers are integers unless noted
- Unknown fields are ignored safely
- Effects execute in listed order
- Effects without valid targets are skipped silently

## Enums

### Rarity
- common
- uncommon
- rare

### CardType
- resolve
- control
- meta

### TaskTarget
- random
- lowest_deadline
- highest_deadline
- highest_difficulty
- all

### When (timing hooks)
- apply
- start_turn
- end_turn
- resolve_task
- discard_task
- boss_turn
- boss_defeated

---

## tasks.json
```json
{ "tasks": [ Task ] }
```
Task fields:
- id: string (unique)
- name: string
- tags: string[]
- difficulty: int (1–5)
- deadline: int (1–5)
- kpi_reward: int
- stress_on_miss: int
- spawn_weight: int

---

## cards.json
```json
{ "cards": [ Card ] }
```
Card fields:
- id: string (unique)
- name: string
- rarity: Rarity
- cost: int
- type: CardType
- effects: Effect[]

---

## perks.json
```json
{ "perks": [ Perk ] }
```
Perk fields:
- id: string (unique)
- name: string
- rarity: Rarity
- effects: Effect[]

---

## bosses.json
```json
{ "bosses": [ Boss ] }
```
Boss fields:
- id: string (unique)
- name: string
- turn: int
- duration: int
- effects: Effect[]

---

## Effect format
```json
{ "op": "string", "...": "parameters" }
```

### Supported ops (MVP)

#### Task manipulation
- `resolve_task`
  ```json
  { "op":"resolve_task", "target":"lowest_deadline", "power":3 }
  ```
  Reduces target task difficulty by `power`. If difficulty <= 0 → completes task.

- `discard_task`
  ```json
  { "op":"discard_task", "target":"random" }
  ```
  Removes a task with no rewards.

- `discard_all_tasks`
  ```json
  { "op":"discard_all_tasks", "target":"all" }
  ```
  Clears inbox tasks (no rewards).

#### Resource changes
- `gain_kpi` / `gain_focus` / `gain_stress` / `reduce_stress`
  ```json
  { "op":"gain_kpi", "value":5 }
  ```

#### Status operations
- `add_status`
  ```json
  { "op":"add_status", "status":"automation", "duration":2, "value":0.1 }
  ```
  `value` is optional and status-specific (e.g., automation probability).

- `remove_status`
  ```json
  { "op":"remove_status", "status":"context_switch" }
  ```

#### Spawn & run modifiers (boss/perk oriented)
- `spawn_modifier`
  ```json
  { "op":"spawn_modifier", "tag":"dev", "value":1.5 }
  ```
  Multiplies spawn weights for tasks containing `tag`.

- `spawn_forced`
  ```json
  { "op":"spawn_forced", "task_id":"task_investor_ping", "count":1 }
  ```
  Forces specific tasks to spawn immediately (respecting inbox overflow rules).

- `kpi_requirement`
  ```json
  { "op":"kpi_requirement", "value":100 }
  ```
  Sets / overrides the KPI win threshold for the run (or for the current turn evaluation).

#### Timed ticks / modifiers
- `stress_tick`
  ```json
  { "op":"stress_tick", "value":3, "when":"end_turn" }
  ```
  Adds stress at a timing hook.

- `focus_mod`
  ```json
  { "op":"focus_mod", "value":1, "when":"start_turn" }
  ```
  Adds/subtracts focus at a timing hook.

- `automation_mod`
  ```json
  { "op":"automation_mod", "value":0.1, "when":"apply" }
  ```
  Increases base automation probability (implementation: add to current automation value).

---

## Status logic (code-side)
- burnout: -1 Focus at end of turn
- context_switch: first card costs +1 Focus
- automation: chance to auto-resolve a spawned task (uses `value`)
- overtime: +2 Focus start, +3 Stress end
- deadline_pressure: spawned tasks tend to have shorter deadlines

---

## Error handling
- Unknown op → warn + skip
- Invalid target → skip effect
- Clamp negative resources to 0
- Stress ≥ 100 → game over

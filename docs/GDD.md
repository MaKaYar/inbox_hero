# Inbox Hero: Office Roguelite — Mini GDD (v1)

**Platform:** Steam (Windows first)  
**Genre:** UI-first card roguelite / time management  
**Session length:** 5–12 minutes (MVP: 10 turns)  
**Tone:** corporate comedy, “inbox chaos”, light satire

---

## 1) High concept
You are the “Chaos Operator” inside a corporate system. Every turn, new tasks flood your Inbox. You play action cards to resolve tasks, manage Stress, and hit KPI before the run ends.

**Win condition:** survive until Turn 10 and finish with **KPI ≥ 100** and **Stress < 100**.  
**Lose condition:** **Stress ≥ 100** (burnout) or overflow spirals.

---

## 2) Core loop (Turn-based)
Each turn:

1. **Spawn phase**
   - Spawn tasks into Inbox up to 5 slots.
   - Default spawn count: 2–3 tasks/turn (tunable).
   - Overflow (no free slot): task is discarded and player gets **+5 Stress** instantly.

2. **Player phase**
   - Draw up to 5 cards in hand (MVP: simple draw system).
   - Player plays cards by paying **Focus**.
   - Cards apply ordered effects (resolve tasks, reduce stress, add statuses, etc.).

3. **Resolve phase**
   - Tasks whose `difficulty` is reduced to 0 or below are **completed**:
     - Gain `kpi_reward`
     - Remove task from Inbox
   - For tasks whose `deadline` reaches 0 and are not completed:
     - Gain `stress_on_miss`
     - Remove task (MVP), or optionally keep it with refreshed deadline (post-MVP).

4. **Status phase**
   - Apply status effects (burnout, overtime, context switch, automation, deadline pressure).
   - Decrease status durations; remove expired statuses.

5. **Advance**
   - Turn++
   - Boss check (turn 4/7/10 in MVP)
   - End when Turn > 10 (or Time reaches 0)

---

## 3) Resources
- **Focus** (0–10): action points.  
  - Start of each turn: set to 10, then apply modifiers (e.g., overtime +2).
- **Stress** (0–100): pressure meter.  
  - Stress ≥ 100 = game over.
- **KPI** (0+): score/progress toward victory.  
- **Turn / Time**: remaining turns until evaluation.

**Clamping rules**
- Focus cannot drop below 0.
- Stress cannot drop below 0.
- Stress can exceed 100 internally, but check loss immediately when reaching 100.

---

## 4) Tasks (Inbox items)
Inbox has 5 slots. Each **Task** has:
- `difficulty` (1–5): how much “work power” required to complete.
- `deadline` (1–5): turns remaining until penalty.
- `stress_on_miss`: applied when deadline hits 0 and task is not completed.
- `kpi_reward`: gained when completed.
- `tags`: influence spawn (boss modifiers) and future synergies.
- `spawn_weight`: base spawn probability.

**Deadline behavior (MVP)**
- Each end of turn: `deadline -= 1` for all tasks in Inbox.
- If a task deadline becomes 0 and it is not completed that same turn:
  - apply miss penalty
  - remove task from Inbox

---

## 5) Cards
**Hand size:** 5  
**Card cost:** paid from Focus  
**Card types:** resolve / control / meta  
**Rarity:** common / uncommon / rare

Cards consist of ordered **effects** (data-driven).  
Effects are executed sequentially; invalid target = skip that effect.

---

## 6) Status effects (MVP set)
Statuses are applied via card/boss/perk effects and are tracked with duration (turns).

- **burnout**: end of turn → Focus -1 (for next turn start calc).
- **context_switch**: first card each turn costs +1 Focus.
- **automation**: when spawning tasks → chance to auto-resolve a spawned task.
  - Automation uses `value` as probability (e.g., 0.10 = 10%).
- **overtime**: start of turn → Focus +2; end of turn → Stress +3.
- **deadline_pressure**: spawned tasks more likely to have deadline=1 (implementation: when spawning, reduce deadlines by 1 min 1).

---

## 7) Bosses (MVP)
Boss events trigger on fixed turns and modify rules temporarily.

- Turn 4: **Friday Release** (duration 2)
  - Adds `deadline_pressure`
  - Increases spawn rate of `dev` tasks
- Turn 7: **Surprise Audit** (duration 2)
  - Increases spawn rate of `legal` tasks
  - Adds flat stress tick at end of turn
- Turn 10: **Investor Demo in 1 Hour** (duration 1)
  - Forces an investor task spawn
  - Reinforces KPI requirement (KPI ≥ 100)

---

## 8) Balance targets (initial)
- Typical run: player wins ~35–55% after learning basics.
- Average tasks spawned: 2–3/turn
- Average task reward: 9–15 KPI
- Average miss penalty: 6–12 Stress
- Overflow penalty: +5 Stress per overflow

---

## 9) UI screens (MVP)
1. Main Menu (Start / Settings / Quit)
2. Run Scene
   - Resource bar: Focus, Stress, KPI, Turn
   - Inbox: 5 slots with deadline + difficulty indicators
   - Hand: 5 cards
   - Buttons: End Turn, (optional) Discard
3. Rewards/Upgrades (post-run or mid-run in later versions)
4. Game Over / Victory

---

## 10) Data-driven content
All tasks/cards/perks/bosses are JSON in `/docs` and loaded at runtime.

**Files**
- `/docs/tasks.json`
- `/docs/cards.json`
- `/docs/perks.json`
- `/docs/bosses.json`
- `/docs/DataSchema.md`

---

## 11) Definition of Done (MVP build)
- Full playable loop: start → 10 turns → win/lose screen
- No crashes in 50 consecutive runs
- Save basic settings locally
- All content loads from JSON
- Build runs smoothly at 60 FPS on mid-range PC

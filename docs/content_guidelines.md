# Content Guidelines (Inbox Hero)

Use these rules to add tasks/cards/perks/bosses without breaking balance or creating softlocks.

---

## 1) Design pillars
- **UI-first:** everything should be readable at a glance.
- **Short runs:** 10 turns for MVP; decisions must matter each turn.
- **Comedy through systems:** humor in names + outcomes, not in long text blocks.
- **No dead ends:** the player must always have *some* meaningful action.

---

## 2) Tasks (additions & balance)
### Recommended ranges
- `difficulty`: 1–5 (avoid >5 in MVP)
- `deadline`: 1–5
- `kpi_reward`: 6–20
- `stress_on_miss`: 2–15
- `spawn_weight`: 1–12

### Balance heuristics
- If `deadline` is 1, then either:
  - difficulty <= 3, or
  - reward is high (>= 15), but penalty also high (>= 10).
- “Rare good” tasks (like praise) can have low penalty and low weight (1–3).

### Anti-softlock rules
- Never create a task that *requires* a specific card type to be solvable.
- Avoid tasks whose penalty is so big that 2 misses = instant loss unless they are very rare.

---

## 3) Cards
### Card cost and power (rough)
- cost 0: small utility (KPI 3–5 or stress -1..-3)
- cost 1: standard (resolve power 2–3 or stress -4..-7)
- cost 2: strong (resolve power 3–5 or big control)
- cost 3: rare/huge impact (automation, mass clear, big KPI)

### Avoid “auto-win” combos
- If a card removes all tasks, add meaningful drawback (stress +, lost KPI, high cost).
- Automation above 25% should be rare and/or short duration.

### Targeting guidance
- `lowest_deadline` is the “save me now” button — keep it common.
- `highest_difficulty` is a “problem solver” — keep it uncommon/rare.

---

## 4) Perks
- Common perks: small consistent improvements (stress -1 end_turn, +1 focus start_turn)
- Uncommon: system shapers (permanent small automation, synergy on discard)
- Rare: rule breakers (remove deadline_pressure, boost automation)

Keep perk effects readable and not too many per perk (1–2 effects is enough for MVP).

---

## 5) Bosses
Bosses should:
- Change a rule temporarily (2 turns max in MVP).
- Push a specific tag (dev/legal/etc) so the player adapts.
- Not introduce entirely new mechanics for MVP.

**Good boss effect mix:**
- 1 status + 1 spawn modifier OR a timed stress tick.

---

## 6) Naming & tone
- Short, punchy names: “Broken Build”, “Friday Release”, “Auto-Reply (Polite)”
- Avoid heavy jokes about real-world harm. Keep it light workplace satire.

---

## 7) Testing your content
Before merging new content:
- Run 100+ simulated runs with a dumb bot
- Ensure no crash on missing targets
- Verify average win rate stays 35–55% after minor tuning

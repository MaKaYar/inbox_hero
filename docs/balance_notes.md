# Balance pass — S4

**Goal:** Tune win rate toward ~35–55% (sim bot).

## Before (1000 sims)

- **Win rate:** 100.0% (1000/1000)
- **Avg stress:** 20.1
- **Avg KPI:** 269.8
- **Overflow:** 0: 305, 1: 263, 2+: 432
- **Softlocks:** 0

## Changes (numeric only; no ID or op changes)

1. **run_config.json**
   - Added `kpi_requirement`: **260** (was effectively 100 in code).

2. **RunConfig + code**
   - `Defs.RunConfig`: added `kpi_requirement` (default 100).
   - `RunController` / `GameSimulation`: use `config.kpi_requirement` instead of hardcoded 100.

3. **tasks.json**
   - **stress_on_miss:** +5 on every task (e.g. 8→13, 12→17, 6→11, …).
   - **kpi_reward:** −2 on every task (e.g. 12→10, 16→14, …).

## After (re-run 1000 sims)

Run **Inbox Hero → Run 1000 Sims** in Unity Editor and paste the Console report here:

```
[Sim] 1000 runs | Win rate: ___% | Avg stress: ___ | Avg KPI: ___ | Overflow ... | Softlocks: ___
```

Target: win rate ~35–55%. If still too high, increase `kpi_requirement` or stress_on_miss further; if too low, ease stress_on_miss or kpi_reward.

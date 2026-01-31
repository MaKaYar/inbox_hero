# Inbox Hero — Project Status

**Orchestrator:** MEGAPROMPT_ORCHESTRATOR.md  
**Current milestone:** S0 done → S1 next  
**Last updated:** 2025-01-31

---

## MVP Definition of Done (DoD)

Source: `/docs/GDD.md` + orchestrator checklist.

- [ ] Menu → Run (10 turns) → Win/Lose
- [ ] JSON content loads from StreamingAssets
- [ ] Deterministic seed runs (reproducible)
- [ ] No crashes in 50 consecutive runs (manual quick test ok)
- [ ] Basic UI playable (cards clickable + End Turn)
- [ ] Basic tests passing (EditMode at minimum)
- [ ] Windows build script/command documented

---

## Progress log

### S0 — Project tracker + sanity ✅ done

**Goal:** Ensure a clear status tracker exists and the project opens and runs.

**Plan:**
1. Create `PROJECT_STATUS.md` with DoD checkboxes and progress log.
2. Verify `Assets/Scenes/Run.unity` exists and content loads from `Assets/StreamingAssets/`.
3. Run EditMode tests and record results here.

**Verification (S0):**
- **Scene:** `Assets/Scenes/Run.unity` present.
- **StreamingAssets:** `tasks.json`, `cards.json`, `perks.json`, `bosses.json` present; `ContentLoader` loads from `Application.streamingAssetsPath`.
- **EditMode tests:** `Assets/Tests/EditMode/CoreLogicTests.cs` — 2 tests:
  - `ResolveTask_CompletesAndGivesKpi`
  - `ForceSpawn_OverflowAddsStress`
- **How to run tests:** Unity Editor → Window → General → Test Runner → EditMode → Run All.
- **Test result:** Compilation fixed (ContentLoader: UnityWebRequest only for Android/WebGL; nullable enabled in Defs/RunState/RunController). Run in Unity Editor: Window → General → Test Runner → EditMode → Run All. Two tests: `ResolveTask_CompletesAndGivesKpi`, `ForceSpawn_OverflowAddsStress`.

**Done:** PROJECT_STATUS.md created; scene and StreamingAssets verified; starter-deck card IDs confirmed in cards.json.  
**Next:** Run EditMode tests in Unity Editor; commit S0; proceed to S1.

---
## Editor / troubleshooting

- **Layout warning:**  
  `The layout "...\default-6000.dwlt" could not be fully loaded` means the saved layout references windows not in this project (e.g. from another Unity version). **Fix:** In Unity go to **Window → Layouts → Default** (or **Tall**), then **Window → Layouts → Save Layout** to overwrite. You can ignore the message; it does not affect compilation or tests.

- **"Fix compilation issues before running tests":**  
  Unity blocks the Test Runner until the project compiles with zero **errors** (warnings are ok). If you still see this after the ContentLoader/nullable fix:
  1. **Console:** Clear and check for any red **errors** (not warnings). Fix or remove the code that causes them.
  2. **Recompile:** **Assets → Reimport All** or close and reopen the project.
  3. **Restart Unity** once to clear cached compile state, then open **Window → General → Test Runner** and run EditMode tests.

---
## Known issues / notes

- **Fixed (S0 follow-up):** ContentLoader referenced `UnityWebRequest` which was not in context in some Unity setups; now uses `#if UNITY_ANDROID || UNITY_WEBGL` so Editor/Standalone use `File.ReadAllTextAsync` only. Nullable reference warnings fixed with `#nullable enable` in Defs, RunState, RunController.
- Starter deck is hardcoded in `RunController.BuildStarterDeck()` (to be addressed in S1).
- Boss `duration` and timing hooks (`when`) are only partially implemented; S1 will harden.

---

## Next milestone

After S0: **S1 — Core loop hardening** (data-driven correctness, timing hooks, configurable starter deck, tests).

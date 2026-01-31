using System;
using System.Collections.Generic;
using UnityEngine;

namespace InboxHero.Core
{
    public static class EffectSystem
    {
        public static void ApplyEffects(RunState state, ContentDatabase db, DeterministicRng rng, List<EffectDef> effects)
        {
            foreach (var e in effects)
                ApplyEffect(state, db, rng, e);
        }

        public static void ApplyEffect(RunState state, ContentDatabase db, DeterministicRng rng, EffectDef e)
        {
            try
            {
                switch (e.op)
                {
                    case "resolve_task":
                        ResolveTask(state, db, rng, e);
                        break;
                    case "discard_task":
                        DiscardTask(state, rng, e);
                        break;
                    case "discard_all_tasks":
                        state.inbox.Clear();
                        break;
                    case "gain_kpi":
                        state.kpi += e.value ?? 0;
                        break;
                    case "gain_focus":
                        state.focus += e.value ?? 0;
                        break;
                    case "gain_stress":
                        state.stress += e.value ?? 0;
                        break;
                    case "reduce_stress":
                        state.stress -= e.value ?? 0;
                        if (state.stress < 0) state.stress = 0;
                        break;
                    case "add_status":
                        state.AddOrRefreshStatus(e.status ?? "", e.duration ?? 0, e.value_f ?? (e.value ?? 0));
                        break;
                    case "remove_status":
                        if (!string.IsNullOrEmpty(e.status)) state.RemoveStatus(e.status);
                        break;
                    case "spawn_modifier":
                        // implemented in RunController spawn logic (keep as no-op here)
                        break;
                    case "stress_tick":
                        // implemented via timing hooks; keep no-op here
                        break;
                    case "focus_mod":
                        // implemented via timing hooks; keep no-op here
                        break;
                    case "automation_mod":
                        // implemented via timing hooks; keep no-op here
                        break;
                    case "spawn_forced":
                        RunController.ForceSpawnTask(state, db, e.taskId ?? "", e.count ?? 1);
                        break;
                    case "kpi_requirement":
                        state.kpiRequirement = e.value ?? state.kpiRequirement;
                        break;
                    default:
                        Debug.LogWarning($"Unknown effect op: {e.op}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Effect error ({e.op}): {ex.Message}");
            }
        }

        private static void ResolveTask(RunState state, ContentDatabase db, DeterministicRng rng, EffectDef e)
        {
            var idx = RunController.SelectTaskIndex(state, e.target ?? "random", rng);
            if (idx < 0) return;

            var task = state.inbox[idx];
            task.remainingDifficulty -= e.power ?? 0;

            if (task.remainingDifficulty <= 0)
            {
                if (db.Tasks.TryGetValue(task.defId, out var def))
                    state.kpi += def.kpi_reward;

                state.inbox.RemoveAt(idx);
            }
        }

        private static void DiscardTask(RunState state, DeterministicRng rng, EffectDef e)
        {
            var idx = RunController.SelectTaskIndex(state, e.target ?? "random", rng);
            if (idx < 0) return;
            state.inbox.RemoveAt(idx);
        }
    }
}

using System.Threading.Tasks;
using UnityEngine;
using InboxHero.Core;

namespace InboxHero.Sim
{
    public class SimRunner : MonoBehaviour
    {
        [ContextMenu("Run 100 sims (console)")]
        public async void Run100()
        {
            var db = await ContentLoader.LoadAllFromStreamingAssetsAsync();

            int wins = 0;
            for (int i = 0; i < 100; i++)
            {
                var rng = new DeterministicRng(1000 + i);
                var state = new RunState();
                // minimal starter deck
                state.deck.AddRange(new[] {"card_template_reply","card_template_reply","card_quick_fix","card_quick_fix","card_breathing","card_breathing","card_small_win","card_coffee"});

                // simple run loop without UI
                state.turn = 1;
                for (int t = 1; t <= state.maxTurns; t++)
                {
                    state.focus = 10;
                    // spawn 2 tasks
                    for (int s = 0; s < 2; s++)
                    {
                        // pick any task weighted
                        var tasks = new System.Collections.Generic.List<TaskDef>(db.Tasks.Values);
                        var weights = new System.Collections.Generic.List<int>();
                        foreach (var td in tasks) weights.Add(td.spawn_weight);
                        var picked = rng.PickWeighted(tasks, weights);
                        if (state.inbox.Count >= state.inboxSlots) { state.stress += 5; continue; }
                        state.inbox.Add(new TaskInstance(picked.id, picked.difficulty, picked.deadline));
                    }

                    // play a naive card if possible: template_reply
                    // (real bot implemented by QA agent)
                    // end turn: deadline tick
                    for (int idx = state.inbox.Count - 1; idx >= 0; idx--)
                    {
                        var inst = state.inbox[idx];
                        inst.remainingDeadline -= 1;
                        if (inst.remainingDeadline <= 0)
                        {
                            state.stress += db.Tasks[inst.defId].stress_on_miss;
                            state.inbox.RemoveAt(idx);
                        }
                    }

                    if (state.stress >= 100) break;
                    state.turn++;
                }

                if (state.kpi >= state.kpiRequirement && state.stress < 100) wins++;
            }

            Debug.Log($"Sim wins: {wins}/100");
        }
    }
}

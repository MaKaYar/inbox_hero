#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace InboxHero.Core
{
    public class RunController : MonoBehaviour
    {
        [Header("Debug")]
        public int seed = 12345;

        private ContentDatabase? _db;
        private DeterministicRng? _rng;

        public RunState State { get; private set; } = new RunState();

        public async void Start()
        {
            _db = await ContentLoader.LoadAllFromStreamingAssetsAsync();
            _rng = new DeterministicRng(seed);

            BuildStarterDeck();
            StartRun(seed);
        }

        private void BuildStarterDeck()
        {
            // Minimal starter deck; full version should be data-driven later.
            State.deck.Clear();
            State.deck.AddRange(new[] {
                "card_template_reply","card_template_reply",
                "card_quick_fix","card_quick_fix",
                "card_breathing","card_breathing",
                "card_small_win","card_coffee"
            });
        }

        public void StartRun(int runSeed)
        {
            if (_db == null) throw new Exception("Content DB not loaded");
            _rng = new DeterministicRng(runSeed);

            State.turn = 1;
            State.stress = 0;
            State.kpi = 0;
            State.kpiRequirement = 100;

            State.hand.Clear();
            State.discard.Clear();
            State.inbox.Clear();
            State.statuses.Clear();

            Shuffle(State.deck, _rng);
            DrawToHand();

            StartTurn();
        }

        public void StartTurn()
        {
            if (_db == null || _rng == null) return;

            State.focus = 10;

            // overtime: +2 focus start
            if (State.GetStatus("overtime") != null) State.focus += 2;

            // spawn 2–3 tasks by default
            int spawnCount = _rng.Next(2, 4);
            for (int i = 0; i < spawnCount; i++)
                SpawnRandomTask();

            // automation: chance to auto-resolve spawned tasks is handled by SpawnRandomTask()

            State.NotifyChanged();
            Debug.Log($"Turn {State.turn} start | KPI={State.kpi} Stress={State.stress} Focus={State.focus} Inbox={State.inbox.Count}");
        }

        public bool PlayCard(string cardId)
        {
            if (_db == null || _rng == null) return false;
            if (!State.hand.Contains(cardId)) return false;
            if (!_db.Cards.TryGetValue(cardId, out var card)) return false;

            int cost = card.cost;
            // context switch: first card costs +1 (simple: if focus == starting focus?)
            // Real implementation should track per-turn first-play flag.
            if (_firstCardThisTurn && State.GetStatus("context_switch") != null) cost += 1;

            if (State.focus < cost) return false;

            State.focus -= cost;
            _firstCardThisTurn = false;

            EffectSystem.ApplyEffects(State, _db, _rng, card.effects);

            // Move played card to discard
            State.hand.Remove(cardId);
            State.discard.Add(cardId);

            State.NotifyChanged();
            return true;
        }

        private bool _firstCardThisTurn = true;

        public void EndTurn()
        {
            if (_db == null || _rng == null) return;

            // deadlines tick and misses
            for (int i = State.inbox.Count - 1; i >= 0; i--)
            {
                var t = State.inbox[i];
                t.remainingDeadline -= 1;
                if (t.remainingDeadline <= 0)
                {
                    if (_db.Tasks.TryGetValue(t.defId, out var def))
                        State.stress += def.stress_on_miss;
                    State.inbox.RemoveAt(i);
                }
            }

            // overtime end: +3 stress
            if (State.GetStatus("overtime") != null) State.stress += 3;

            // burnout: makes next turn harder (simple: keep status, apply in StartTurn?)
            // Here we just decrement durations; actual focus penalty could be implemented in StartTurn via a mod.
            TickStatuses();

            if (State.stress >= 100)
            {
                Debug.Log("GAME OVER: Stress >= 100");
                return;
            }

            if (State.turn >= State.maxTurns)
            {
                bool win = State.kpi >= State.kpiRequirement && State.stress < 100;
                Debug.Log(win ? "VICTORY" : "DEFEAT");
                return;
            }

            State.turn += 1;
            _firstCardThisTurn = true;

            DrawToHand();
            ApplyBossesForTurn();

            StartTurn();
        }

        private void ApplyBossesForTurn()
        {
            if (_db == null || _rng == null) return;
            foreach (var boss in _db.Bosses.Values)
            {
                if (boss.turn == State.turn)
                {
                    Debug.Log($"BOSS: {boss.name}");
                    EffectSystem.ApplyEffects(State, _db, _rng, boss.effects);
                }
            }
        }

        private void TickStatuses()
        {
            for (int i = State.statuses.Count - 1; i >= 0; i--)
            {
                State.statuses[i].remainingTurns -= 1;
                if (State.statuses[i].remainingTurns <= 0)
                    State.statuses.RemoveAt(i);
            }
        }

        private void DrawToHand()
        {
            if (_db == null || _rng == null) return;

            while (State.hand.Count < State.handSize)
            {
                if (State.deck.Count == 0)
                {
                    // reshuffle discard into deck
                    if (State.discard.Count == 0) break;
                    State.deck.AddRange(State.discard);
                    State.discard.Clear();
                    Shuffle(State.deck, _rng);
                }

                var top = State.deck[0];
                State.deck.RemoveAt(0);
                State.hand.Add(top);
            }
        }

        private void SpawnRandomTask()
        {
            if (_db == null || _rng == null) return;

            // Build weighted list from all tasks (boss modifiers can be implemented later)
            var taskList = _db.Tasks.Values.ToList();
            var weights = taskList.Select(t => Math.Max(0, t.spawn_weight)).ToList();

            var chosen = _rng.PickWeighted(taskList, weights);

            if (State.inbox.Count >= State.inboxSlots)
            {
                State.stress += 5; // overflow penalty
                return;
            }

            // Create instance
            var inst = new TaskInstance(chosen.id, chosen.difficulty, chosen.deadline);

            // automation status: chance to auto-resolve immediately
            var auto = State.GetStatus("automation");
            if (auto != null)
            {
                float p = auto.value;
                if (_rng.NextDouble() < p)
                {
                    State.kpi += chosen.kpi_reward;
                    return;
                }
            }

            State.inbox.Add(inst);
        }

        public static void ForceSpawnTask(RunState state, ContentDatabase db, string taskId, int count)
        {
            if (!db.Tasks.TryGetValue(taskId, out var def)) return;
            for (int i = 0; i < Math.Max(0, count); i++)
            {
                if (state.inbox.Count >= state.inboxSlots)
                {
                    state.stress += 5;
                    continue;
                }
                state.inbox.Add(new TaskInstance(def.id, def.difficulty, def.deadline));
            }
        }

        public static int SelectTaskIndex(RunState state, string target, DeterministicRng rng)
        {
            if (state.inbox.Count == 0) return -1;

            return target switch
            {
                "random" => rng.Next(0, state.inbox.Count),
                "lowest_deadline" => IndexOfMin(state.inbox, t => t.remainingDeadline),
                "highest_deadline" => IndexOfMax(state.inbox, t => t.remainingDeadline),
                "highest_difficulty" => IndexOfMax(state.inbox, t => t.remainingDifficulty),
                _ => rng.Next(0, state.inbox.Count),
            };
        }

        private static int IndexOfMin(List<TaskInstance> list, Func<TaskInstance, int> selector)
        {
            int bestIdx = 0;
            int bestVal = selector(list[0]);
            for (int i = 1; i < list.Count; i++)
            {
                int v = selector(list[i]);
                if (v < bestVal) { bestVal = v; bestIdx = i; }
            }
            return bestIdx;
        }

        private static int IndexOfMax(List<TaskInstance> list, Func<TaskInstance, int> selector)
        {
            int bestIdx = 0;
            int bestVal = selector(list[0]);
            for (int i = 1; i < list.Count; i++)
            {
                int v = selector(list[i]);
                if (v > bestVal) { bestVal = v; bestIdx = i; }
            }
            return bestIdx;
        }

        private static void Shuffle<T>(List<T> list, DeterministicRng rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

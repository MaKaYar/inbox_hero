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
        private RunConfig? _runConfig;

        public RunState State { get; private set; } = new RunState();

        /// <summary>Content database (null until loaded). Used by UI for names/rarity.</summary>
        public ContentDatabase? DB => _db;

        public async void Start()
        {
            _db = await ContentLoader.LoadAllFromStreamingAssetsAsync();
            _runConfig = await ContentLoader.LoadRunConfigAsync();
            _rng = new DeterministicRng(seed);

            BuildStarterDeck();
            StartRun(seed);
        }

        private void BuildStarterDeck()
        {
            State.deck.Clear();
            if (_runConfig != null && _runConfig.starter_deck.Count > 0)
                State.deck.AddRange(_runConfig.starter_deck);
            else
                State.deck.AddRange(new[] {
                    "card_template_reply", "card_template_reply",
                    "card_quick_fix", "card_quick_fix",
                    "card_breathing", "card_breathing",
                    "card_small_win", "card_coffee"
                });
        }

        public void StartRun(int runSeed)
        {
            if (_db == null) throw new Exception("Content DB not loaded");
            _rng = new DeterministicRng(runSeed);

            State.turn = 1;
            State.stress = 0;
            State.kpi = 0;
            State.kpiRequirement = _runConfig?.kpi_requirement ?? 100;
            State.maxTurns = _runConfig?.max_turns ?? 10;
            State.handSize = _runConfig?.hand_size ?? 5;
            State.inboxSlots = _runConfig?.inbox_slots ?? 5;

            State.hand.Clear();
            State.discard.Clear();
            State.inbox.Clear();
            State.statuses.Clear();
            State.timedEffects.Clear();
            State.spawnModifiers.Clear();

            Shuffle(State.deck, _rng);
            DrawToHand();

            StartTurn();
        }

        public void StartTurn()
        {
            if (_db == null || _rng == null) return;

            State.focus = 10;

            // Timed effects with when=start_turn (e.g. focus_mod)
            RunTimedEffects("start_turn");

            // Status-based: overtime +2 focus, burnout -1 focus
            if (State.GetStatus("overtime") != null) State.focus += 2;
            if (State.GetStatus("burnout") != null) State.focus -= 1;
            if (State.focus < 0) State.focus = 0;

            // Spawn 2–3 tasks (weights respect spawnModifiers)
            int spawnCount = _rng.Next(2, 4);
            for (int i = 0; i < spawnCount; i++)
                SpawnRandomTask();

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

            // Timed effects with when=end_turn (e.g. stress_tick), then decrement duration
            RunTimedEffects("end_turn");
            TickTimedEffectsAndModifiers();

            // Deadlines tick and misses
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

            // Overtime end: +3 stress
            if (State.GetStatus("overtime") != null) State.stress += 3;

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
                if (boss.turn != State.turn) continue;
                Debug.Log($"BOSS: {boss.name} (duration {boss.duration})");
                foreach (var e in boss.effects)
                {
                    var when = e.when ?? "apply";
                    if (when == "start_turn" || when == "end_turn")
                    {
                        State.timedEffects.Add(new TimedEffectEntry(e, boss.duration, when));
                        continue;
                    }
                    if (e.op == "spawn_modifier")
                    {
                        var tag = e.tag ?? "";
                        if (!string.IsNullOrEmpty(tag))
                            State.spawnModifiers.Add(new SpawnModifierEntry(tag, e.value_f ?? (e.value ?? 1), boss.duration));
                        continue;
                    }
                    EffectSystem.ApplyEffect(State, _db, _rng, e);
                }
            }
        }

        private void RunTimedEffects(string when)
        {
            if (_db == null || _rng == null) return;
            for (int i = State.timedEffects.Count - 1; i >= 0; i--)
            {
                var te = State.timedEffects[i];
                if (te.when != when || te.remainingTurns <= 0) continue;
                EffectSystem.ApplyEffect(State, _db, _rng, te.effect);
            }
        }

        private void TickTimedEffectsAndModifiers()
        {
            for (int i = State.timedEffects.Count - 1; i >= 0; i--)
            {
                State.timedEffects[i].remainingTurns -= 1;
                if (State.timedEffects[i].remainingTurns <= 0)
                    State.timedEffects.RemoveAt(i);
            }
            for (int i = State.spawnModifiers.Count - 1; i >= 0; i--)
            {
                State.spawnModifiers[i].remainingTurns -= 1;
                if (State.spawnModifiers[i].remainingTurns <= 0)
                    State.spawnModifiers.RemoveAt(i);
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

            var taskList = _db.Tasks.Values.ToList();
            var weights = taskList.Select(t =>
            {
                int baseW = Math.Max(0, t.spawn_weight);
                float mult = State.GetSpawnWeightMultiplier(t.tags);
                return (int)Math.Max(0, Math.Round(baseW * mult));
            }).ToList();
            if (weights.All(w => w <= 0)) weights = taskList.Select(_ => 1).ToList();

            var chosen = _rng.PickWeighted(taskList, weights);

            if (State.inbox.Count >= State.inboxSlots)
            {
                State.stress += 5; // overflow penalty
                return;
            }

            int deadline = chosen.deadline;
            if (State.GetStatus("deadline_pressure") != null)
                deadline = Math.Max(1, deadline - 1);
            var inst = new TaskInstance(chosen.id, chosen.difficulty, deadline);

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

        /// <summary>Restart the run with the same seed. No-op if content not loaded.</summary>
        public void RestartRun()
        {
            if (_db != null) StartRun(seed);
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

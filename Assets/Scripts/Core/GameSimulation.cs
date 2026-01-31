#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace InboxHero.Core
{
    /// <summary>Result of one simulated run (no UI). Used by SimRunner for metrics.</summary>
    public struct SimResult
    {
        public bool Win;
        public int FinalStress;
        public int FinalKpi;
        public int OverflowCount;
        public bool SoftlockDetected;
        public int TurnsPlayed;
    }

    /// <summary>Runs one full game with the same logic as RunController, for headless simulation.</summary>
    public static class GameSimulation
    {
        public static SimResult RunOne(ContentDatabase db, RunConfig config, int seed)
        {
            var state = new RunState();
            var rng = new DeterministicRng(seed);
            int overflowCount = 0;
            bool softlockDetected = false;

            state.turn = 1;
            state.stress = 0;
            state.kpi = 0;
            state.kpiRequirement = config.kpi_requirement;
            state.maxTurns = config.max_turns;
            state.handSize = config.hand_size;
            state.inboxSlots = config.inbox_slots;
            state.deck.Clear();
            state.deck.AddRange(config.starter_deck.Count > 0 ? config.starter_deck : DefaultStarterDeck());
            state.hand.Clear();
            state.discard.Clear();
            state.inbox.Clear();
            state.statuses.Clear();
            state.timedEffects.Clear();
            state.spawnModifiers.Clear();

            Shuffle(state.deck, rng);
            DrawToHand(state, db, rng);
            StartTurn(state, db, rng, _ => overflowCount++);

            while (true)
            {
                if (state.stress >= 100) break;
                if (state.turn >= state.maxTurns) break;

                bool firstCardThisTurn = true;
                bool playedAny = true;
                while (playedAny)
                {
                    playedAny = TryPlayCheapestCard(state, db, rng, ref firstCardThisTurn);
                    if (playedAny) continue;

                    if (state.inbox.Count >= state.inboxSlots && GetMinCardCost(state, db) > state.focus)
                        softlockDetected = true;
                    break;
                }

                if (state.stress >= 100) break;

                EndTurn(state, db, rng, _ => overflowCount++);
                if (state.stress >= 100) break;
                if (state.turn >= state.maxTurns) break;
            }

            bool win = state.kpi >= state.kpiRequirement && state.stress < 100;
            return new SimResult
            {
                Win = win,
                FinalStress = state.stress,
                FinalKpi = state.kpi,
                OverflowCount = overflowCount,
                SoftlockDetected = softlockDetected,
                TurnsPlayed = state.turn
            };
        }

        private static List<string> DefaultStarterDeck()
        {
            return new List<string> {
                "card_template_reply", "card_template_reply",
                "card_quick_fix", "card_quick_fix",
                "card_breathing", "card_breathing",
                "card_small_win", "card_coffee"
            };
        }

        private static int GetMinCardCost(RunState state, ContentDatabase db)
        {
            int min = int.MaxValue;
            foreach (var cardId in state.hand)
            {
                if (!db.Cards.TryGetValue(cardId, out var card)) continue;
                int cost = card.cost;
                if (state.GetStatus("context_switch") != null) cost += 1;
                if (cost < min) min = cost;
            }
            return min == int.MaxValue ? 0 : min;
        }

        private static bool TryPlayCheapestCard(RunState state, ContentDatabase db, DeterministicRng rng, ref bool firstCardThisTurn)
        {
            int minCost = int.MaxValue;
            string? bestCard = null;
            string? bestTarget = null;

            foreach (var cardId in state.hand)
            {
                if (!db.Cards.TryGetValue(cardId, out var card)) continue;
                int cost = card.cost;
                if (firstCardThisTurn && state.GetStatus("context_switch") != null) cost += 1;
                if (state.focus < cost) continue;
                if (cost > minCost) continue;

                string target = "lowest_deadline";
                foreach (var e in card.effects)
                {
                    if (e.op == "resolve_task" || e.op == "discard_task")
                    {
                        target = e.target ?? "lowest_deadline";
                        break;
                    }
                }

                if (cost < minCost || (cost == minCost && (bestCard == null || string.CompareOrdinal(cardId, bestCard!) < 0)))
                {
                    minCost = cost;
                    bestCard = cardId;
                    bestTarget = target;
                }
            }

            if (bestCard == null) return false;

            state.focus -= minCost;
            firstCardThisTurn = false;
            EffectSystem.ApplyEffects(state, db, rng, db.Cards[bestCard].effects);
            state.hand.Remove(bestCard);
            state.discard.Add(bestCard);
            return true;
        }

        private static void StartTurn(RunState state, ContentDatabase db, DeterministicRng rng, Action<int> onOverflow)
        {
            state.focus = 10;
            RunTimedEffects(state, db, rng, "start_turn");
            if (state.GetStatus("overtime") != null) state.focus += 2;
            if (state.GetStatus("burnout") != null) state.focus -= 1;
            if (state.focus < 0) state.focus = 0;

            int spawnCount = rng.Next(2, 4);
            for (int i = 0; i < spawnCount; i++)
                SpawnRandomTask(state, db, rng, onOverflow);
        }

        private static void SpawnRandomTask(RunState state, ContentDatabase db, DeterministicRng rng, Action<int> onOverflow)
        {
            var taskList = db.Tasks.Values.ToList();
            var weights = taskList.Select(t =>
            {
                int baseW = Math.Max(0, t.spawn_weight);
                float mult = state.GetSpawnWeightMultiplier(t.tags);
                return (int)Math.Max(0, Math.Round(baseW * mult));
            }).ToList();
            if (weights.All(w => w <= 0)) weights = taskList.Select(_ => 1).ToList();
            var chosen = rng.PickWeighted(taskList, weights);

            if (state.inbox.Count >= state.inboxSlots)
            {
                state.stress += 5;
                onOverflow(1);
                return;
            }

            int deadline = chosen.deadline;
            if (state.GetStatus("deadline_pressure") != null) deadline = Math.Max(1, deadline - 1);
            var inst = new TaskInstance(chosen.id, chosen.difficulty, deadline);

            var auto = state.GetStatus("automation");
            if (auto != null && rng.NextDouble() < auto.value)
            {
                state.kpi += chosen.kpi_reward;
                return;
            }
            state.inbox.Add(inst);
        }

        private static void EndTurn(RunState state, ContentDatabase db, DeterministicRng rng, Action<int> onOverflow)
        {
            RunTimedEffects(state, db, rng, "end_turn");
            TickTimedEffectsAndModifiers(state);

            for (int i = state.inbox.Count - 1; i >= 0; i--)
            {
                var t = state.inbox[i];
                t.remainingDeadline -= 1;
                if (t.remainingDeadline <= 0)
                {
                    if (db.Tasks.TryGetValue(t.defId, out var def)) state.stress += def.stress_on_miss;
                    state.inbox.RemoveAt(i);
                }
            }
            if (state.GetStatus("overtime") != null) state.stress += 3;
            TickStatuses(state);

            if (state.stress >= 100 || state.turn >= state.maxTurns) return;

            state.turn++;
            DrawToHand(state, db, rng);
            ApplyBossesForTurn(state, db, rng);
            StartTurn(state, db, rng, onOverflow);
        }

        private static void RunTimedEffects(RunState state, ContentDatabase db, DeterministicRng rng, string when)
        {
            foreach (var te in state.timedEffects)
            {
                if (te.when != when || te.remainingTurns <= 0) continue;
                EffectSystem.ApplyEffect(state, db, rng, te.effect);
            }
        }

        private static void TickTimedEffectsAndModifiers(RunState state)
        {
            for (int i = state.timedEffects.Count - 1; i >= 0; i--)
            {
                state.timedEffects[i].remainingTurns -= 1;
                if (state.timedEffects[i].remainingTurns <= 0) state.timedEffects.RemoveAt(i);
            }
            for (int i = state.spawnModifiers.Count - 1; i >= 0; i--)
            {
                state.spawnModifiers[i].remainingTurns -= 1;
                if (state.spawnModifiers[i].remainingTurns <= 0) state.spawnModifiers.RemoveAt(i);
            }
        }

        private static void TickStatuses(RunState state)
        {
            for (int i = state.statuses.Count - 1; i >= 0; i--)
            {
                state.statuses[i].remainingTurns -= 1;
                if (state.statuses[i].remainingTurns <= 0) state.statuses.RemoveAt(i);
            }
        }

        private static void DrawToHand(RunState state, ContentDatabase db, DeterministicRng rng)
        {
            while (state.hand.Count < state.handSize)
            {
                if (state.deck.Count == 0)
                {
                    if (state.discard.Count == 0) break;
                    state.deck.AddRange(state.discard);
                    state.discard.Clear();
                    Shuffle(state.deck, rng);
                }
                var top = state.deck[0];
                state.deck.RemoveAt(0);
                state.hand.Add(top);
            }
        }

        private static void ApplyBossesForTurn(RunState state, ContentDatabase db, DeterministicRng rng)
        {
            foreach (var boss in db.Bosses.Values)
            {
                if (boss.turn != state.turn) continue;
                foreach (var e in boss.effects)
                {
                    var when = e.when ?? "apply";
                    if (when == "start_turn" || when == "end_turn")
                    {
                        state.timedEffects.Add(new TimedEffectEntry(e, boss.duration, when));
                        continue;
                    }
                    if (e.op == "spawn_modifier")
                    {
                        var tag = e.tag ?? "";
                        if (!string.IsNullOrEmpty(tag))
                            state.spawnModifiers.Add(new SpawnModifierEntry(tag, e.value_f ?? (e.value ?? 1), boss.duration));
                        continue;
                    }
                    EffectSystem.ApplyEffect(state, db, rng, e);
                }
            }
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

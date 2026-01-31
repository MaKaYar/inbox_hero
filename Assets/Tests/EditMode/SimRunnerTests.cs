using NUnit.Framework;
using InboxHero.Core;

namespace InboxHero.Tests
{
    public class SimRunnerTests
    {
        [Test]
        public void GameSimulation_RunOne_WithMinimalContent_CompletesWithValidResult()
        {
            var db = CreateMinimalDb();
            var config = new RunConfig
            {
                starter_deck = new System.Collections.Generic.List<string> { "c1", "c1", "c2", "c2", "c0" },
                max_turns = 5,
                hand_size = 5,
                inbox_slots = 3
            };

            var result = GameSimulation.RunOne(db, config, 42);

            Assert.GreaterOrEqual(result.FinalStress, 0);
            Assert.LessOrEqual(result.FinalStress, 100);
            Assert.GreaterOrEqual(result.FinalKpi, 0);
            Assert.GreaterOrEqual(result.TurnsPlayed, 1);
            Assert.LessOrEqual(result.TurnsPlayed, config.max_turns + 1);
            Assert.GreaterOrEqual(result.OverflowCount, 0);
        }

        private static ContentDatabase CreateMinimalDb()
        {
            var db = new ContentDatabase();
            db.Tasks["t1"] = new TaskDef { id = "t1", name = "T1", difficulty = 2, deadline = 3, kpi_reward = 10, stress_on_miss = 5, spawn_weight = 10 };
            db.Cards["c0"] = new CardDef { id = "c0", name = "Free", cost = 0, effects = new System.Collections.Generic.List<EffectDef> { new EffectDef { op = "gain_kpi", value = 2 } } };
            db.Cards["c1"] = new CardDef { id = "c1", name = "Resolve", cost = 1, effects = new System.Collections.Generic.List<EffectDef> { new EffectDef { op = "resolve_task", target = "lowest_deadline", power = 2 }, new EffectDef { op = "gain_kpi", value = 1 } } };
            db.Cards["c2"] = new CardDef { id = "c2", name = "Stress", cost = 1, effects = new System.Collections.Generic.List<EffectDef> { new EffectDef { op = "reduce_stress", value = 3 } } };
            return db;
        }
    }
}

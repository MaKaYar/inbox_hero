using NUnit.Framework;
using InboxHero.Core;

public class CoreLogicTests
{
    [Test]
    public void ResolveTask_CompletesAndGivesKpi()
    {
        var db = new ContentDatabase();
        db.Tasks["t1"] = new TaskDef { id="t1", name="T1", difficulty=2, deadline=2, kpi_reward=10, stress_on_miss=5, spawn_weight=1 };

        var state = new RunState();
        state.inbox.Add(new TaskInstance("t1", 2, 2));

        var rng = new DeterministicRng(1);
        var effect = new EffectDef { op="resolve_task", target="random", power=2 };

        EffectSystem.ApplyEffect(state, db, rng, effect);

        Assert.AreEqual(0, state.inbox.Count);
        Assert.AreEqual(10, state.kpi);
    }

    [Test]
    public void ForceSpawn_OverflowAddsStress()
    {
        var db = new ContentDatabase();
        db.Tasks["t1"] = new TaskDef { id="t1", name="T1", difficulty=1, deadline=1, kpi_reward=1, stress_on_miss=1, spawn_weight=1 };

        var state = new RunState();
        state.inboxSlots = 1;
        state.inbox.Add(new TaskInstance("t1", 1, 1));

        RunController.ForceSpawnTask(state, db, "t1", 1);

        Assert.AreEqual(1, state.inbox.Count);
        Assert.AreEqual(5, state.stress);
    }
}

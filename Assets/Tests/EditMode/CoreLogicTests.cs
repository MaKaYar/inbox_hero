using System.Collections.Generic;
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

    [Test]
    public void KpiRequirement_SetsThreshold()
    {
        var state = new RunState();
        state.kpiRequirement = 50;
        var db = new ContentDatabase();
        var rng = new DeterministicRng(0);
        EffectSystem.ApplyEffect(state, db, rng, new EffectDef { op = "kpi_requirement", value = 100 });
        Assert.AreEqual(100, state.kpiRequirement);
    }

    [Test]
    public void StressTick_AddsStress()
    {
        var state = new RunState();
        state.stress = 10;
        var db = new ContentDatabase();
        var rng = new DeterministicRng(0);
        EffectSystem.ApplyEffect(state, db, rng, new EffectDef { op = "stress_tick", value = 3 });
        Assert.AreEqual(13, state.stress);
    }

    [Test]
    public void FocusMod_AddsFocus()
    {
        var state = new RunState();
        state.focus = 10;
        var db = new ContentDatabase();
        var rng = new DeterministicRng(0);
        EffectSystem.ApplyEffect(state, db, rng, new EffectDef { op = "focus_mod", value = 2 });
        Assert.AreEqual(12, state.focus);
    }

    [Test]
    public void SpawnWeightMultiplier_RespectsTags()
    {
        var state = new RunState();
        state.spawnModifiers.Add(new SpawnModifierEntry("dev", 2f, 2));
        Assert.AreEqual(2f, state.GetSpawnWeightMultiplier(new List<string> { "dev" }));
        Assert.AreEqual(1f, state.GetSpawnWeightMultiplier(new List<string> { "legal" }));
    }
}

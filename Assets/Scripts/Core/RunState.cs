#nullable enable
using System;
using System.Collections.Generic;

namespace InboxHero.Core
{
    [Serializable]
    public class StatusInstance
    {
        public string id;
        public int remainingTurns;
        public float value;

        public StatusInstance(string id, int remainingTurns, float value = 0f)
        {
            this.id = id;
            this.remainingTurns = remainingTurns;
            this.value = value;
        }
    }

    [Serializable]
    public class TaskInstance
    {
        public string defId;
        public int remainingDifficulty;
        public int remainingDeadline;

        public TaskInstance(string defId, int difficulty, int deadline)
        {
            this.defId = defId;
            remainingDifficulty = difficulty;
            remainingDeadline = deadline;
        }
    }

    /// <summary>Effect that fires at a timing hook for a number of turns (boss duration).</summary>
    public class TimedEffectEntry
    {
        public EffectDef effect;
        public int remainingTurns;
        public string when;

        public TimedEffectEntry(EffectDef effect, int remainingTurns, string when)
        {
            this.effect = effect;
            this.remainingTurns = remainingTurns;
            this.when = when ?? "apply";
        }
    }

    /// <summary>Spawn weight multiplier for a tag (from boss/perk), lasts N turns.</summary>
    public class SpawnModifierEntry
    {
        public string tag;
        public float multiplier;
        public int remainingTurns;

        public SpawnModifierEntry(string tag, float multiplier, int remainingTurns)
        {
            this.tag = tag;
            this.multiplier = multiplier;
            this.remainingTurns = remainingTurns;
        }
    }

    public class RunState
    {
        public int turn;
        public int maxTurns = 10;

        public int focus;
        public int stress;
        public int kpi;

        public int handSize = 5;
        public int inboxSlots = 5;

        public readonly List<string> deck = new();
        public readonly List<string> hand = new();
        public readonly List<string> discard = new();

        public readonly List<TaskInstance> inbox = new();
        public readonly List<StatusInstance> statuses = new();

        /// <summary>Effects with when=start_turn/end_turn that fire each turn for boss duration.</summary>
        public readonly List<TimedEffectEntry> timedEffects = new();

        /// <summary>Tag-based spawn weight multipliers (from bosses), ticked down each turn.</summary>
        public readonly List<SpawnModifierEntry> spawnModifiers = new();

        public int kpiRequirement = 100;

        /// <summary>Get effective spawn weight multiplier for a task with the given tags.</summary>
        public float GetSpawnWeightMultiplier(List<string> tags)
        {
            float product = 1f;
            foreach (var mod in spawnModifiers)
            {
                if (mod.remainingTurns <= 0) continue;
                if (tags != null && tags.Contains(mod.tag))
                    product *= mod.multiplier;
            }
            return product;
        }

        public event Action? Changed;

        public void NotifyChanged() => Changed?.Invoke();

        public StatusInstance? GetStatus(string id) => statuses.Find(s => s.id == id);

        public void AddOrRefreshStatus(string id, int duration, float value = 0f)
        {
            var s = GetStatus(id);
            if (s == null)
                statuses.Add(new StatusInstance(id, duration, value));
            else
            {
                s.remainingTurns = Math.Max(s.remainingTurns, duration);
                if (Math.Abs(value) > 0.0001f) s.value = value;
            }
        }

        public void RemoveStatus(string id) => statuses.RemoveAll(s => s.id == id);
    }
}

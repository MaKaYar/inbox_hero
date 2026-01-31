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

        public int kpiRequirement = 100;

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

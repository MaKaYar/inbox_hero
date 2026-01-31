#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace InboxHero.Core
{
    [Serializable]
    public class TasksFile { public List<TaskDef> tasks = new(); }

    [Serializable]
    public class CardsFile { public List<CardDef> cards = new(); }

    [Serializable]
    public class PerksFile { public List<PerkDef> perks = new(); }

    [Serializable]
    public class BossesFile { public List<BossDef> bosses = new(); }

    [Serializable]
    public class RunConfig
    {
        public List<string> starter_deck = new();
        public int max_turns = 10;
        public int hand_size = 5;
        public int inbox_slots = 5;
        public int kpi_requirement = 100;
    }

    [Serializable]
    public class TaskDef
    {
        public string id = "";
        public string name = "";
        public List<string> tags = new();
        public int difficulty;
        public int deadline;
        public int kpi_reward;
        public int stress_on_miss;
        public int spawn_weight;
    }

    [Serializable]
    public class CardDef
    {
        public string id = "";
        public string name = "";
        public string rarity = "common";
        public int cost;
        public string type = "resolve";
        public List<EffectDef> effects = new();
    }

    [Serializable]
    public class PerkDef
    {
        public string id = "";
        public string name = "";
        public string rarity = "common";
        public List<EffectDef> effects = new();
    }

    [Serializable]
    public class BossDef
    {
        public string id = "";
        public string name = "";
        public int turn;
        public int duration;
        public List<EffectDef> effects = new();
    }

    [Serializable]
    public class EffectDef
    {
        public string op = "";
        public string? target;
        public int? power;
        public int? value;
        public string? status;
        public int? duration;
        public float? value_f;
        public string? tag;
        public string? when;

        // boss-only params
        [JsonProperty("task_id")]
        public string? taskId;
        public int? count;
    }
}

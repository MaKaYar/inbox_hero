using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
#if UNITY_ANDROID || UNITY_WEBGL
using UnityEngine.Networking;
#endif

namespace InboxHero.Core
{
    public class ContentDatabase
    {
        public readonly System.Collections.Generic.Dictionary<string, TaskDef> Tasks = new();
        public readonly System.Collections.Generic.Dictionary<string, CardDef> Cards = new();
        public readonly System.Collections.Generic.Dictionary<string, PerkDef> Perks = new();
        public readonly System.Collections.Generic.Dictionary<string, BossDef> Bosses = new();
    }

    public static class ContentLoader
    {
        public static async Task<ContentDatabase> LoadAllFromStreamingAssetsAsync()
        {
            var db = new ContentDatabase();
            var basePath = Application.streamingAssetsPath;

            var tasksText = await ReadTextAsync(Path.Combine(basePath, "tasks.json"));
            var cardsText = await ReadTextAsync(Path.Combine(basePath, "cards.json"));
            var perksText = await ReadTextAsync(Path.Combine(basePath, "perks.json"));
            var bossesText = await ReadTextAsync(Path.Combine(basePath, "bosses.json"));

            var tasks = JsonConvert.DeserializeObject<TasksFile>(tasksText) ?? throw new Exception("Failed to parse tasks.json");
            var cards = JsonConvert.DeserializeObject<CardsFile>(cardsText) ?? throw new Exception("Failed to parse cards.json");
            var perks = JsonConvert.DeserializeObject<PerksFile>(perksText) ?? throw new Exception("Failed to parse perks.json");
            var bosses = JsonConvert.DeserializeObject<BossesFile>(bossesText) ?? throw new Exception("Failed to parse bosses.json");

            foreach (var t in tasks.tasks) db.Tasks[t.id] = t;
            foreach (var c in cards.cards) db.Cards[c.id] = c;
            foreach (var p in perks.perks) db.Perks[p.id] = p;
            foreach (var b in bosses.bosses) db.Bosses[b.id] = b;

            return db;
        }

        private static async Task<string> ReadTextAsync(string path)
        {
#if UNITY_ANDROID || UNITY_WEBGL
            // Android/WebGL: StreamingAssets path is a URL; use UnityWebRequest.
            using var req = UnityWebRequest.Get(path);
            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result != UnityWebRequest.Result.Success)
                throw new Exception($"Failed to load file: {path} => {req.error}");

            return req.downloadHandler.text;
#else
            // Editor and Standalone: path is a file path; read directly.
            return await File.ReadAllTextAsync(path);
#endif
        }
    }
}

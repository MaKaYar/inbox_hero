using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using InboxHero.Core;

namespace InboxHero.Sim
{
    /// <summary>Runs headless simulations for QA: 1000 runs, metrics, softlock detection.</summary>
    public class SimRunner : MonoBehaviour
    {
        [ContextMenu("Run 1000 sims (console)")]
        public async void Run1000ContextMenu()
        {
            await RunSimsAsync(1000, writeToLog: false);
        }

        /// <summary>Run N simulations and report metrics. Call from Editor menu or ContextMenu.</summary>
        public static async Task RunSimsAsync(int count, bool writeToLog = false)
        {
            var db = await ContentLoader.LoadAllFromStreamingAssetsAsync();
            var config = await ContentLoader.LoadRunConfigAsync();

            Debug.Log($"[Sim] Loaded config: kpi_requirement={config.kpi_requirement}, max_turns={config.max_turns}");

            // Sanity check: first run with this config
            var firstResult = GameSimulation.RunOne(db, config, 10000);
            Debug.Log($"[Sim] First run (seed=10000): finalKpi={firstResult.FinalKpi}, finalStress={firstResult.FinalStress}, win={firstResult.Win} (need KPI>={config.kpi_requirement})");

            int wins = 0;
            int softlocks = 0;
            var stressEnd = new List<int>();
            var kpiEnd = new List<int>();
            var overflowCounts = new List<int>();

            for (int i = 0; i < count; i++)
            {
                var result = GameSimulation.RunOne(db, config, 10000 + i);
                if (result.Win) wins++;
                if (result.SoftlockDetected) softlocks++;
                stressEnd.Add(result.FinalStress);
                kpiEnd.Add(result.FinalKpi);
                overflowCounts.Add(result.OverflowCount);
            }

            double winRate = (double)wins / count * 100;
            double avgStress = stressEnd.Average();
            double avgKpi = kpiEnd.Average();
            int overflowZero = overflowCounts.Count(c => c == 0);
            int overflowOne = overflowCounts.Count(c => c == 1);
            int overflowMany = overflowCounts.Count(c => c >= 2);

            var report = $"[Sim] {count} runs | Win rate: {winRate:F1}% ({wins}/{count}) | " +
                         $"Avg stress: {avgStress:F1} | Avg KPI: {avgKpi:F1} | " +
                         $"Overflow 0: {overflowZero}, 1: {overflowOne}, 2+: {overflowMany} | " +
                         $"Softlocks: {softlocks}";

            Debug.Log(report);

            if (writeToLog)
            {
                var logDir = Path.Combine(Application.dataPath, "..", "Logs");
                try
                {
                    Directory.CreateDirectory(logDir);
                    var path = Path.Combine(logDir, $"sim_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt");
                    await File.WriteAllTextAsync(path, report + "\n");
                    Debug.Log($"[Sim] Log written to {path}");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Sim] Could not write log: {e.Message}");
                }
            }
        }
    }
}

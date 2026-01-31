#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using InboxHero.Sim;

public static class RunSimsMenu
{
    [MenuItem("Inbox Hero/Run 1000 Sims")]
    public static void Run1000Sims()
    {
        _ = InboxHero.Sim.SimRunner.RunSimsAsync(1000, writeToLog: true);
    }
}
#endif

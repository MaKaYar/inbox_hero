using UnityEngine;
using InboxHero.Core;

namespace InboxHero.UI
{
    // Minimal placeholder view. Full UI should be built by the UI agent.
    public class RunView : MonoBehaviour
    {
        [SerializeField] private RunController controller;

        private void Awake()
        {
            if (controller == null) controller = FindObjectOfType<RunController>();
            if (controller != null)
                controller.State.Changed += Refresh;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.State.Changed -= Refresh;
        }

        public void Refresh()
        {
            if (controller == null) return;
            // TODO: bind to TextMeshPro/UGUI elements.
            Debug.Log($"[UI] Focus={controller.State.focus} Stress={controller.State.stress} KPI={controller.State.kpi} Hand={controller.State.hand.Count} Inbox={controller.State.inbox.Count}");
        }

        // UI buttons can call these:
        public void OnEndTurn() { if (controller != null) controller.EndTurn(); }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using InboxHero.Core;

namespace InboxHero.UI
{
    /// <summary>Playable run screen: top bar, inbox slots, hand (click to play), End Turn, Win/Lose panel.</summary>
    public class RunView : MonoBehaviour
    {
        [SerializeField] private RunController controller;

        private Canvas _canvas;
        private GameObject _gameOverPanel;
        private Text _gameOverText;
        private Text _focusText;
        private Text _stressText;
        private Text _kpiText;
        private Text _turnText;
        private Text[] _inboxSlots;
        private Button[] _handButtons;
        private Text[] _handLabels;
        private Button _endTurnButton;
        private Button _restartButton;
        private bool _flashInvalid;

        private void Awake()
        {
            if (controller == null) controller = FindObjectOfType<RunController>();
        }

        private void Start()
        {
            if (controller == null) return;
            controller.State.Changed += Refresh;
            BuildUI();
            Refresh();
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.State.Changed -= Refresh;
        }

        private void BuildUI()
        {
            var root = new GameObject("RunUI");
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            root.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Font? font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Top bar: Focus, Stress, KPI, Turn
            var topBar = CreatePanel(root.transform, "TopBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(960, -40), new Vector2(800, 60));
            _focusText = CreateText(topBar.transform, "Focus", font, "Focus: 0", 24, new Vector2(0.1f, 0.5f), new Vector2(150, 30));
            _stressText = CreateText(topBar.transform, "Stress", font, "Stress: 0", 24, new Vector2(0.35f, 0.5f), new Vector2(150, 30));
            _kpiText = CreateText(topBar.transform, "KPI", font, "KPI: 0/100", 24, new Vector2(0.6f, 0.5f), new Vector2(200, 30));
            _turnText = CreateText(topBar.transform, "Turn", font, "Turn: 1/10", 24, new Vector2(0.9f, 0.5f), new Vector2(120, 30));

            // Inbox panel (5 slots)
            var inboxPanel = CreatePanel(root.transform, "Inbox", new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(900, 140));
            CreateText(inboxPanel.transform, "InboxTitle", font, "Inbox", 20, new Vector2(0.5f, 1f), new Vector2(100, 30));
            _inboxSlots = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                var slot = CreatePanel(inboxPanel.transform, $"Slot{i}", new Vector2(0.2f * (i + 0.5f), 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 80));
                _inboxSlots[i] = CreateText(slot.transform, "Label", font, "-", 16, new Vector2(0.5f, 0.5f), new Vector2(150, 70));
            }

            // Hand (5 card buttons)
            var handPanel = CreatePanel(root.transform, "Hand", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1000, 180));
            CreateText(handPanel.transform, "HandTitle", font, "Hand (click to play)", 20, new Vector2(0.5f, 1f), new Vector2(200, 28));
            _handButtons = new Button[5];
            _handLabels = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                var idx = i;
                var cardPanel = CreatePanel(handPanel.transform, $"Card{i}", new Vector2(0.2f * (i + 0.5f), 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 100));
                var btn = cardPanel.AddComponent<Button>();
                var colors = btn.colors;
                colors.normalColor = new Color(0.9f, 0.9f, 0.95f);
                colors.highlightedColor = new Color(1f, 1f, 1f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.9f);
                btn.colors = colors;
                _handButtons[i] = btn;
                _handLabels[i] = CreateText(cardPanel.transform, "Label", font, "-", 14, new Vector2(0.5f, 0.5f), new Vector2(150, 90));
                btn.onClick.AddListener(() => OnPlayCard(idx));
            }

            // Buttons: End Turn, Restart
            var buttonPanel = CreatePanel(root.transform, "Buttons", new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 50));
            _endTurnButton = CreateButton(buttonPanel.transform, "EndTurn", font, "End Turn", new Vector2(0.3f, 0.5f), new Vector2(140, 40), () => controller.EndTurn());
            _restartButton = CreateButton(buttonPanel.transform, "Restart", font, "Restart Run", new Vector2(0.7f, 0.5f), new Vector2(140, 40), () => { if (controller != null) controller.RestartRun(); });

            // Game over overlay
            _gameOverPanel = CreatePanel(root.transform, "GameOver", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 300));
            var img = _gameOverPanel.GetComponent<Image>();
            if (img != null) img.color = new Color(0, 0, 0, 0.85f);
            _gameOverText = CreateText(_gameOverPanel.transform, "Result", font, "You Win!", 42, new Vector2(0.5f, 0.5f), new Vector2(500, 80));
            _gameOverPanel.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.2f, 0.2f, 0.25f, 0.95f);
            return go;
        }

        private static Text CreateText(Transform parent, string name, Font? font, string content, int fontSize, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var text = go.AddComponent<Text>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.text = content;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, Font? font, string label, Vector2 anchor, Vector2 size, System.Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.3f, 0.5f, 0.8f);
            var btn = go.AddComponent<Button>();
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            if (font != null) text.font = font;
            text.fontSize = 18;
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private void OnPlayCard(int handIndex)
        {
            if (controller == null || IsGameOver()) return;
            var state = controller.State;
            if (handIndex < 0 || handIndex >= state.hand.Count) return;
            var cardId = state.hand[handIndex];
            bool played = controller.PlayCard(cardId);
            if (!played)
            {
                StartCoroutine(FlashInvalidCard(handIndex));
            }
        }

        private IEnumerator FlashInvalidCard(int handIndex)
        {
            _flashInvalid = true;
            if (handIndex >= 0 && handIndex < _handButtons.Length && _handButtons[handIndex] != null)
            {
                var img = _handButtons[handIndex].GetComponent<Image>();
                if (img != null)
                {
                    var orig = img.color;
                    img.color = new Color(1f, 0.4f, 0.4f);
                    yield return new WaitForSeconds(0.2f);
                    if (img != null) img.color = orig;
                }
            }
            _flashInvalid = false;
        }

        private bool IsGameOver()
        {
            if (controller == null) return false;
            var s = controller.State;
            if (s.stress >= 100) return true;
            if (s.turn >= s.maxTurns) return true;
            return false;
        }

        private bool IsVictory()
        {
            if (controller == null) return false;
            var s = controller.State;
            return s.turn >= s.maxTurns && s.kpi >= s.kpiRequirement && s.stress < 100;
        }

        public void Refresh()
        {
            if (controller == null) return;
            var s = controller.State;
            var db = controller.DB;

            if (_focusText != null) _focusText.text = $"Focus: {s.focus}";
            if (_stressText != null) _stressText.text = $"Stress: {s.stress}";
            if (_kpiText != null) _kpiText.text = $"KPI: {s.kpi}/{s.kpiRequirement}";
            if (_turnText != null) _turnText.text = $"Turn: {s.turn}/{s.maxTurns}";

            for (int i = 0; i < 5; i++)
            {
                if (_inboxSlots == null || i >= _inboxSlots.Length) break;
                string label = "-";
                if (i < s.inbox.Count)
                {
                    var t = s.inbox[i];
                    string name = t.defId;
                    if (db != null && db.Tasks.TryGetValue(t.defId, out var def)) name = def.name;
                    label = $"{name}\nD:{t.remainingDifficulty} T:{t.remainingDeadline}";
                }
                _inboxSlots[i].text = label;
            }

            for (int i = 0; i < 5; i++)
            {
                if (_handLabels == null || _handButtons == null || i >= _handLabels.Length) break;
                bool hasCard = i < s.hand.Count;
                if (_handButtons[i] != null) _handButtons[i].gameObject.SetActive(hasCard);
                if (!hasCard)
                {
                    _handLabels[i].text = "-";
                    continue;
                }
                var cardId = s.hand[i];
                string name = cardId;
                int cost = 0;
                if (db != null && db.Cards.TryGetValue(cardId, out var card))
                {
                    name = card.name;
                    cost = card.cost;
                }
                _handLabels[i].text = $"{name}\n({cost})";
                _handLabels[i].color = s.focus >= cost ? Color.white : new Color(1f, 0.6f, 0.6f);
            }

            bool gameOver = IsGameOver();
            if (_gameOverPanel != null) _gameOverPanel.SetActive(gameOver);
            if (gameOver && _gameOverText != null)
                _gameOverText.text = IsVictory() ? "You Win!" : "Game Over";
            if (_endTurnButton != null) _endTurnButton.interactable = !gameOver;
        }

        public void OnEndTurn()
        {
            if (controller != null && !IsGameOver()) controller.EndTurn();
        }
    }
}

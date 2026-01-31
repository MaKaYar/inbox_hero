#nullable enable
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using InboxHero.Core;

namespace InboxHero.UI
{
    /// <summary>Playable run screen: top bar, inbox slots, hand (click to play), End Turn, Win/Lose panel.</summary>
    public class RunView : MonoBehaviour
    {
        [SerializeField] private RunController? controller;

        private Canvas? _canvas;
        private GameObject? _gameOverPanel;
        private Text? _gameOverText;
        private Text? _focusText;
        private Text? _stressText;
        private Text? _kpiText;
        private Text? _turnText;
        private Text[]? _inboxSlots;
        private Button[]? _handButtons;
        private Text[]? _handLabels;
        private Button? _endTurnButton;
        private Button? _restartButton;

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
            // UI clicks require an EventSystem; create one if missing (e.g. Run scene has no UI objects at edit time)
            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystemGo = new GameObject("EventSystem");
                eventSystemGo.AddComponent<EventSystem>();
                eventSystemGo.AddComponent<StandaloneInputModule>();
            }

            var root = new GameObject("RunUI");
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            root.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Font? font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Point anchors (anchorMin == anchorMax) so panels don't stretch or overlap
            // Top bar: center at top
            var topBar = CreatePanel(root.transform, "TopBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -35), new Vector2(800, 55));
            _focusText = CreateText(topBar.transform, "Focus", font, "Focus: 0", 22, new Vector2(0.1f, 0.5f), new Vector2(140, 28));
            _stressText = CreateText(topBar.transform, "Stress", font, "Stress: 0", 22, new Vector2(0.35f, 0.5f), new Vector2(140, 28));
            _kpiText = CreateText(topBar.transform, "KPI", font, "KPI: 0/100", 22, new Vector2(0.6f, 0.5f), new Vector2(180, 28));
            _turnText = CreateText(topBar.transform, "Turn", font, "Turn: 1/10", 22, new Vector2(0.9f, 0.5f), new Vector2(100, 28));

            // Inbox: separate panel centered below top bar
            var inboxPanel = CreatePanel(root.transform, "Inbox", new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(880, 120));
            CreateText(inboxPanel.transform, "InboxTitle", font, "Inbox", 18, new Vector2(0.5f, 1f), new Vector2(80, 24));
            _inboxSlots = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                var slot = CreatePanel(inboxPanel.transform, $"Slot{i}", new Vector2(0.2f * (i + 0.5f), 0.5f), new Vector2(0.2f * (i + 0.5f), 0.5f), Vector2.zero, new Vector2(168, 68));
                _inboxSlots[i] = CreateText(slot.transform, "Label", font, "-", 12, new Vector2(0.5f, 0.5f), new Vector2(162, 62));
                _inboxSlots[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                _inboxSlots[i].verticalOverflow = VerticalWrapMode.Overflow;
            }

            // Hand: card panel below inbox, above buttons
            var handPanel = CreatePanel(root.transform, "Hand", new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(960, 150));
            CreateText(handPanel.transform, "HandTitle", font, "Hand (click to play)", 18, new Vector2(0.5f, 1f), new Vector2(200, 24));
            _handButtons = new Button[5];
            _handLabels = new Text[5];
            var cardButtonColor = new Color(0.25f, 0.45f, 0.75f); // same blue as End Turn so cards look like buttons
            for (int i = 0; i < 5; i++)
            {
                var idx = i;
                var cardPanel = CreatePanel(handPanel.transform, $"Card{i}", new Vector2(0.2f * (i + 0.5f), 0.5f), new Vector2(0.2f * (i + 0.5f), 0.5f), Vector2.zero, new Vector2(172, 100));
                var cardImage = cardPanel.GetComponent<Image>();
                if (cardImage != null) cardImage.color = cardButtonColor;
                var btn = cardPanel.AddComponent<Button>();
                btn.targetGraphic = cardImage;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.95f, 0.95f, 1f);
                colors.pressedColor = new Color(0.85f, 0.85f, 0.95f);
                btn.colors = colors;
                _handButtons[i] = btn;
                _handLabels[i] = CreateText(cardPanel.transform, "Label", font, "-", 14, new Vector2(0.5f, 0.5f), new Vector2(150, 90));
                _handLabels[i].raycastTarget = false;
                btn.onClick.AddListener(() => OnPlayCard(idx));
            }

            // Buttons: separate panel at bottom of screen
            var buttonPanel = CreatePanel(root.transform, "Buttons", new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f), Vector2.zero, new Vector2(380, 48));
            _endTurnButton = CreateButton(buttonPanel.transform, "EndTurn", font, "End Turn", new Vector2(0.3f, 0.5f), new Vector2(140, 40), () => { if (controller != null) controller.EndTurn(); });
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
            if (_handButtons != null && handIndex >= 0 && handIndex < _handButtons.Length && _handButtons[handIndex] != null)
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
                    label = $"{name}\nDiff: {t.remainingDifficulty}  Due: {t.remainingDeadline}";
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

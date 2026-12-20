using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MazenFootball
{
    /// <summary>
    /// Arabic RTL HUD + start/pause menus, built in code so the scene stays empty.
    /// Production: replace legacy Text with TextMeshPro + Arabic shaping/font.
    /// </summary>
    public class MatchHUD : MonoBehaviour
    {
        public event Action<string, TeamInfo, TeamInfo> OnStartMatch;
        public event Action OnPauseToggle;
        public event Action OnRestart;

        private Text _scoreText;
        private Text _clockText;
        private Text _messageText;
        private GameObject _startPanel;
        private GameObject _pausePanel;
        private Text _modeLabel;
        private Text _homeLabel;
        private Text _awayLabel;
        private Image _homeSwatch;
        private Image _awaySwatch;

        private string _mode = "governorate";
        private List<TeamInfo> _teams;
        private int _homeIndex;
        private int _awayIndex = 1;
        private float _messageTimer;

        public void Build(Canvas canvas)
        {
            BuildTopBar(canvas.transform);
            BuildStartPanel(canvas.transform);
            BuildPausePanel(canvas.transform);
            RefreshSelection();
        }

        public void SetScore(TeamInfo home, TeamInfo away, int homeGoals, int awayGoals)
        {
            if (_scoreText != null)
                _scoreText.text = home.name + "  " + homeGoals + " - " + awayGoals + "  " + away.name;
        }

        public void SetClock(string text)
        {
            if (_clockText != null) _clockText.text = text;
        }

        public void ShowMessage(string text, float seconds = 2.2f)
        {
            if (_messageText == null) return;
            _messageText.text = text;
            _messageText.gameObject.SetActive(true);
            _messageTimer = seconds;
        }

        public void ShowStartPanel(bool show)
        {
            if (_startPanel != null) _startPanel.SetActive(show);
        }

        public void ShowPausePanel(bool show)
        {
            if (_pausePanel != null) _pausePanel.SetActive(show);
        }

        private void Update()
        {
            if (_messageTimer > 0f)
            {
                _messageTimer -= Time.deltaTime;
                if (_messageTimer <= 0f && _messageText != null) _messageText.gameObject.SetActive(false);
            }
        }

        private void BuildTopBar(Transform parent)
        {
            GameObject bar = Panel(parent, "TopBar", new Vector2(0.5f, 1f), new Vector2(0f, -42f),
                new Vector2(760f, 74f), new Color(0.03f, 0.08f, 0.16f, 0.82f));
            _scoreText = Label(bar.transform, "Mazen football", 34, Vector2.zero, new Vector2(560f, 60f));
            _clockText = Label(bar.transform, "00:00", 30, new Vector2(320f, 0f), new Vector2(130f, 60f));
            _clockText.color = new Color(1f, 0.85f, 0.25f);

            GameObject pause = Button(parent, "إيقاف", new Vector2(1f, 1f), new Vector2(-70f, -42f),
                new Vector2(110f, 64f), new Color(0.1f, 0.14f, 0.22f, 0.9f));
            pause.GetComponent<Button>().onClick.AddListener(() => OnPauseToggle?.Invoke());

            _messageText = Label(parent, "", 54, new Vector2(0f, 150f), new Vector2(1100f, 110f));
            RectTransform rect = _messageText.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            _messageText.gameObject.SetActive(false);
        }

        private void BuildStartPanel(Transform parent)
        {
            _startPanel = Panel(parent, "StartPanel", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(900f, 640f), new Color(0.02f, 0.07f, 0.14f, 0.94f));
            Transform p = _startPanel.transform;

            Text title = Label(p, "Mazen football", 72, new Vector2(0f, 235f), new Vector2(820f, 100f));
            title.fontStyle = FontStyle.Bold;
            Label(p, "دوري المحافظات و الاحياء", 42, new Vector2(0f, 165f), new Vector2(820f, 70f));

            GameObject modeButton = Button(p, "", new Vector2(0.5f, 0.5f), new Vector2(0f, 80f),
                new Vector2(520f, 76f), new Color(0.08f, 0.35f, 0.65f, 1f));
            _modeLabel = modeButton.GetComponentInChildren<Text>();
            modeButton.GetComponent<Button>().onClick.AddListener(ToggleMode);

            _homeSwatch = Swatch(p, new Vector2(300f, -20f));
            _awaySwatch = Swatch(p, new Vector2(-300f, -20f));
            _homeLabel = Label(p, "", 40, new Vector2(180f, -20f), new Vector2(330f, 70f));
            _awayLabel = Label(p, "", 40, new Vector2(-180f, -20f), new Vector2(330f, 70f));
            Label(p, "ضد", 36, new Vector2(0f, -20f), new Vector2(110f, 70f));

            AddCycleButton(p, new Vector2(330f, -95f), () => CycleTeam(true, 1));
            AddCycleButton(p, new Vector2(80f, -95f), () => CycleTeam(true, -1));
            AddCycleButton(p, new Vector2(-80f, -95f), () => CycleTeam(false, 1));
            AddCycleButton(p, new Vector2(-330f, -95f), () => CycleTeam(false, -1));

            GameObject start = Button(p, "العب الآن", new Vector2(0.5f, 0.5f), new Vector2(0f, -215f),
                new Vector2(460f, 96f), new Color(0.08f, 0.72f, 0.32f, 1f));
            start.GetComponentInChildren<Text>().fontSize = 44;
            start.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_teams == null || _teams.Count < 2) return;
                OnStartMatch?.Invoke(_mode, _teams[_homeIndex], _teams[_awayIndex]);
            });
        }

        private void BuildPausePanel(Transform parent)
        {
            _pausePanel = Panel(parent, "PausePanel", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(560f, 430f), new Color(0.02f, 0.07f, 0.14f, 0.95f));
            Transform p = _pausePanel.transform;
            Label(p, "إيقاف مؤقت", 48, new Vector2(0f, 140f), new Vector2(480f, 80f));
            GameObject resume = Button(p, "استئناف", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f),
                new Vector2(400f, 84f), new Color(0.08f, 0.72f, 0.32f, 1f));
            resume.GetComponent<Button>().onClick.AddListener(() => OnPauseToggle?.Invoke());
            GameObject restart = Button(p, "إعادة المباراة", new Vector2(0.5f, 0.5f), new Vector2(0f, -85f),
                new Vector2(400f, 84f), new Color(0.75f, 0.35f, 0.08f, 1f));
            restart.GetComponent<Button>().onClick.AddListener(() => OnRestart?.Invoke());
            _pausePanel.SetActive(false);
        }

        private void ToggleMode()
        {
            _mode = _mode == "governorate" ? "district" : "governorate";
            _homeIndex = 0;
            _awayIndex = 1;
            RefreshSelection();
        }

        private void CycleTeam(bool home, int delta)
        {
            if (_teams == null || _teams.Count == 0) return;
            if (home) _homeIndex = (_homeIndex + delta + _teams.Count) % _teams.Count;
            else _awayIndex = (_awayIndex + delta + _teams.Count) % _teams.Count;
            if (_homeIndex == _awayIndex)
                _awayIndex = (_awayIndex + 1) % _teams.Count;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            _teams = TeamDatabase.ByType(_mode);
            if (_teams.Count < 2) return;
            _homeIndex = Mathf.Clamp(_homeIndex, 0, _teams.Count - 1);
            _awayIndex = Mathf.Clamp(_awayIndex, 0, _teams.Count - 1);
            if (_modeLabel != null)
                _modeLabel.text = _mode == "governorate" ? "الوضع: دوري المحافظات (27 فريق)" : "الوضع: الأحياء والمراكز (56 فريق)";
            if (_homeLabel != null) _homeLabel.text = _teams[_homeIndex].name;
            if (_awayLabel != null) _awayLabel.text = _teams[_awayIndex].name;
            if (_homeSwatch != null) _homeSwatch.color = _teams[_homeIndex].Primary;
            if (_awaySwatch != null) _awaySwatch.color = _teams[_awayIndex].Primary;
        }

        private void AddCycleButton(Transform parent, Vector2 position, Action action)
        {
            GameObject button = Button(parent, "التالي", new Vector2(0.5f, 0.5f), position,
                new Vector2(180f, 62f), new Color(0.14f, 0.2f, 0.32f, 1f));
            button.GetComponent<Button>().onClick.AddListener(() => action());
        }

        private static Image Swatch(Transform parent, Vector2 position)
        {
            var go = new GameObject("Swatch");
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(54f, 54f);
            return image;
        }

        private static GameObject Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go;
        }

        private static Text Label(Transform parent, string text, int fontSize, Vector2 position, Vector2 size)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            Text label = go.AddComponent<Text>();
            label.text = text;
            label.font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return label;
        }

        private static GameObject Button(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject("Button");
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Label(go.transform, text, 34, Vector2.zero, size);
            return go;
        }
    }
}

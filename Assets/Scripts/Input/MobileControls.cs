using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazenFootball
{
    /// <summary>
    /// Large PLS-style touch controls: virtual joystick bottom-left, four large
    /// action buttons bottom-right whose labels swap between attack/defence.
    /// Keyboard fallback for editor testing:
    /// WASD/arrows move, J pass/switch, K through/press, L or Space shoot/tackle
    /// (hold to charge), Shift sprint.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        public Vector2 MoveAxis { get; private set; }
        public bool SprintHeld { get; private set; }

        public event Action OnPass;
        public event Action OnThrough;
        public event Action OnShootPressed;
        public event Action OnShootReleased;

        private RectTransform _joystickBase;
        private RectTransform _joystickKnob;
        private int _joystickTouchId = -1;
        private Vector2 _joystickOrigin;
        private Text _shootLabel;
        private Text _throughLabel;
        private Text _passLabel;
        private Canvas _canvas;

        public void Build(Canvas canvas)
        {
            _canvas = canvas;
            BuildJoystick();
            _shootLabel = BuildButton("ShootButton", new Vector2(-105f, 190f), 118f, new Color(0.85f, 0.16f, 0.2f, 0.92f), "تسديد",
                () => OnShootPressed?.Invoke(), () => OnShootReleased?.Invoke());
            _throughLabel = BuildButton("ThroughButton", new Vector2(-225f, 150f), 104f, new Color(0.95f, 0.65f, 0.08f, 0.92f), "بينية",
                () => OnThrough?.Invoke(), null);
            _passLabel = BuildButton("PassButton", new Vector2(-150f, 62f), 112f, new Color(0.1f, 0.55f, 0.95f, 0.92f), "تمرير",
                () => OnPass?.Invoke(), null);
            BuildButton("SprintButton", new Vector2(-270f, 55f), 96f, new Color(0.12f, 0.75f, 0.35f, 0.92f), "سرعة",
                () => SprintHeld = true, () => SprintHeld = false);
        }

        public void SetDefenseMode(bool defense)
        {
            if (_shootLabel != null) _shootLabel.text = defense ? "قطع" : "تسديد";
            if (_throughLabel != null) _throughLabel.text = defense ? "ضغط" : "بينية";
            if (_passLabel != null) _passLabel.text = defense ? "تبديل" : "تمرير";
        }

        public void SetVisible(bool visible)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(visible);
        }

        private void Update()
        {
            Vector2 keyboard = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keyboard.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keyboard.x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keyboard.y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keyboard.y += 1f;

            if (keyboard.sqrMagnitude > 0.01f) MoveAxis = keyboard.normalized;
            else if (_joystickTouchId < 0 && !Input.GetMouseButton(0)) MoveAxis = Vector2.zero;

            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) SprintHeld = true;
            else if (!Input.GetMouseButton(0) && Input.touchCount == 0) SprintHeld = false;

            if (Input.GetKeyDown(KeyCode.J)) OnPass?.Invoke();
            if (Input.GetKeyDown(KeyCode.K)) OnThrough?.Invoke();
            if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Space)) OnShootPressed?.Invoke();
            if (Input.GetKeyUp(KeyCode.L) || Input.GetKeyUp(KeyCode.Space)) OnShootReleased?.Invoke();

            UpdateJoystick();
        }

        private void BuildJoystick()
        {
            _joystickBase = CreateCircle(_canvas.transform, "JoystickBase", new Vector2(150f, 150f), 190f,
                new Color(1f, 1f, 1f, 0.16f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            _joystickKnob = CreateCircle(_joystickBase, "JoystickKnob", Vector2.zero, 92f,
                new Color(1f, 1f, 1f, 0.45f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        }

        private void UpdateJoystick()
        {
            if (_joystickBase == null) return;
            Vector2 screenPos;
            bool active = false;

            if (Input.touchCount > 0)
            {
                foreach (Touch touch in Input.touches)
                {
                    if (_joystickTouchId < 0 && touch.phase == TouchPhase.Began && touch.position.x < Screen.width * 0.45f)
                    {
                        _joystickTouchId = touch.fingerId;
                        _joystickOrigin = touch.position;
                    }
                    if (touch.fingerId == _joystickTouchId)
                    {
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            _joystickTouchId = -1;
                            MoveAxis = Vector2.zero;
                            _joystickKnob.anchoredPosition = Vector2.zero;
                        }
                        else
                        {
                            screenPos = touch.position;
                            active = true;
                            ApplyJoystick(screenPos);
                        }
                    }
                }
            }
            else if (Input.GetMouseButton(0) && Input.mousePosition.x < Screen.width * 0.45f)
            {
                if (Input.GetMouseButtonDown(0)) _joystickOrigin = Input.mousePosition;
                ApplyJoystick(Input.mousePosition);
                active = true;
            }
            else if (_joystickTouchId < 0)
            {
                _joystickKnob.anchoredPosition = Vector2.zero;
            }
            if (!active && _joystickTouchId < 0 && !Input.GetMouseButton(0))
                _joystickKnob.anchoredPosition = Vector2.zero;
        }

        private void ApplyJoystick(Vector2 screenPos)
        {
            Vector2 delta = screenPos - _joystickOrigin;
            float radius = 85f * _canvas.scaleFactor;
            if (delta.magnitude > radius) delta = delta.normalized * radius;
            MoveAxis = delta / radius;
            _joystickKnob.anchoredPosition = delta / _canvas.scaleFactor;
            _joystickBase.anchoredPosition = new Vector2(150f, 150f);
        }

        private Text BuildButton(string name, Vector2 anchoredPosition, float size, Color color, string label,
            Action onDown, Action onUp)
        {
            RectTransform rect = CreateCircle(_canvas.transform, name, anchoredPosition, size, color,
                new Vector2(1f, 0f), new Vector2(1f, 0f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var hold = rect.gameObject.AddComponent<HoldButton>();
            hold.onDown = onDown;
            hold.onUp = onUp;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(rect, false);
            Text text = labelGo.AddComponent<Text>();
            text.text = label;
            text.font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
            text.fontSize = 30;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            RectTransform textRect = labelGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return text;
        }

        private static RectTransform CreateCircle(Transform parent, string name, Vector2 anchoredPosition, float size,
            Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.sprite = CircleSprite();
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(size, size);
            return rect;
        }

        private static Sprite _circleSprite;
        private static Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f, dy = y - size / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                texture.SetPixel(x, y, d <= size / 2f - 2f ? Color.white : Color.clear);
            }
            texture.Apply();
            _circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }
    }

    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onDown;
        public Action onUp;
        private bool _down;

        public void OnPointerDown(PointerEventData eventData)
        {
            _down = true;
            onDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_down) return;
            _down = false;
            onUp?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData) { OnPointerUp(eventData); }
    }
}

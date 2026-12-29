using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SansadSurfers.Core;
using SansadSurfers.Player;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SansadSurfers.UI
{
    public sealed class OpeningControlsGuide : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int SansadIsTouchDevice();
#endif
        private readonly CanvasGroup[] _rows = new CanvasGroup[4];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] _keyLabels = new TextMeshProUGUI[4];
        private readonly RectTransform[] _rowRects = new RectTransform[4];
        private readonly bool[] _dismissed = new bool[4];
        private readonly float[] _alpha = new float[4];
        private GameObject _root;
        private RunnerInput _input;
        private float _remaining;
        public int VisibleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < 4; i++) if (_rows[i] != null && _rows[i].alpha > 0.01f) count++;
                return count;
            }
        }

        public void Initialize(Transform parent, TMP_FontAsset font, RunnerInput input)
        {
            if (_root != null || parent == null) return;
            _input = input;
            if (_input != null) _input.ActionEntered += Dismiss;
            _root = new GameObject("Opening controls", typeof(RectTransform));
            var root = (RectTransform)_root.transform;
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 0f);
            root.anchoredPosition = new Vector2(28f, 110f);
            root.sizeDelta = new Vector2(340f, 220f);
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Control " + i, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                var r = (RectTransform)go.transform;
                r.SetParent(root, false);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0f);
                r.anchoredPosition = new Vector2(0f, (3 - i) * 54f);
                r.sizeDelta = new Vector2(340f, 46f);
                _rowRects[i] = r;
                var bg = go.GetComponent<Image>();
                bg.color = new Color(0.08f, 0.15f, 0.23f, 0.88f);
                bg.raycastTarget = false;
                _rows[i] = go.GetComponent<CanvasGroup>();
                _rows[i].blocksRaycasts = false;
                _rows[i].interactable = false;
                var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                var tr = (RectTransform)text.transform;
                tr.SetParent(r, false);
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = new Vector2(160f, 0f);
                tr.offsetMax = new Vector2(-8f, 0f);
                _labels[i] = text.GetComponent<TextMeshProUGUI>();
                if (font != null) _labels[i].font = font;
                _labels[i].fontSize = 22f;
                _labels[i].fontStyle = FontStyles.Bold;
                _labels[i].color = new Color(1f, 0.88f, 0.58f);
                _labels[i].alignment = TextAlignmentOptions.MidlineLeft;
                _labels[i].raycastTarget = false;
                var key = new GameObject("Keycap", typeof(RectTransform), typeof(Image));
                var kr = (RectTransform)key.transform;
                kr.SetParent(r, false);
                kr.anchorMin = kr.anchorMax = kr.pivot = new Vector2(0f, 0.5f);
                kr.anchoredPosition = new Vector2(5f, 0f);
                kr.sizeDelta = new Vector2(146f, 36f);
                var keyImage = key.GetComponent<Image>();
                keyImage.color = new Color(0.96f, 0.68f, 0.26f, 1f);
                keyImage.raycastTarget = false;
                var keyText = new GameObject("Key label", typeof(RectTransform), typeof(TextMeshProUGUI));
                var ktr = (RectTransform)keyText.transform;
                ktr.SetParent(kr, false);
                ktr.anchorMin = Vector2.zero;
                ktr.anchorMax = Vector2.one;
                ktr.offsetMin = ktr.offsetMax = Vector2.zero;
                _keyLabels[i] = keyText.GetComponent<TextMeshProUGUI>();
                if (font != null) _keyLabels[i].font = font;
                _keyLabels[i].fontStyle = FontStyles.Bold;
                _keyLabels[i].fontSize = 19f;
                _keyLabels[i].color = new Color(0.12f, 0.12f, 0.16f);
                _keyLabels[i].alignment = TextAlignmentOptions.Center;
                _keyLabels[i].raycastTarget = false;
            }
            _root.SetActive(false);
        }

        public static bool IsTouchDevice()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return SansadIsTouchDevice() != 0;
#else
            return Application.isMobilePlatform;
#endif
        }

        public void Show(bool touch)
        {
            if (_root == null) return;
            string[] keys = touch
                ? new[] { "Swipe L / R", "Swipe up", "Swipe down", "Double-tap / Auto" }
                : new[] { "A/D or ←/→", "W / ↑", "S / ↓", "Space" };
            string[] labels = { "Switch lane", "Jump", "Slide", "Auto-rickshaw" };
            for (int i = 0; i < 4; i++)
            {
                _keyLabels[i].text = keys[i];
                _keyLabels[i].fontSize = touch ? 18f : 19f;
                _labels[i].text = labels[i];
                _labels[i].fontSize = touch ? 27f : 22f;
                _rowRects[i].sizeDelta = new Vector2(touch ? 440f : 380f, 46f);
                _dismissed[i] = false;
                _alpha[i] = _rows[i].alpha = 1f;
            }
            _remaining = 7f;
            _root.SetActive(true);
            GameManager.ReportWebEvent(4, touch ? 2 : 1);
        }

        public void Dismiss(BufferedAction action)
        {
            int index = action == BufferedAction.Left || action == BufferedAction.Right ? 0 :
                action == BufferedAction.Jump ? 1 : action == BufferedAction.Roll ? 2 : 3;
            _dismissed[index] = true;
            GameManager.ReportWebEvent(9, index);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            _remaining -= Time.unscaledDeltaTime;
            bool any = false;
            for (int i = 0; i < 4; i++)
            {
                if (_remaining <= 0f) _dismissed[i] = true;
                if (_dismissed[i]) _alpha[i] = Mathf.MoveTowards(_alpha[i], 0f, Time.unscaledDeltaTime * 3f);
                _rows[i].alpha = _alpha[i];
                any |= _alpha[i] > 0f;
            }
            if (!any)
            {
                Hide();
                GameManager.ReportWebEvent(4, 0);
            }
        }

        private void OnDestroy()
        {
            if (_input != null) _input.ActionEntered -= Dismiss;
            if (_root != null) Destroy(_root);
        }
    }
}

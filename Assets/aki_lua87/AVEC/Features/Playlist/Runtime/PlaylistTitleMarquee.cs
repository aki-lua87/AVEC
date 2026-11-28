using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist
{
    // Keep the component identity so existing prefab/scene references survive.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlaylistTitleMarquee : UdonSharpBehaviour
    {
        public Text label;
        public RectTransform viewport;
        public float speed = 28f;
        public float pause = 1.5f;
        public bool singleLine;
        public bool scrollOverflow;
        // Retain the original sidebar name when its edit-time preview is shortened.
        [HideInInspector] public string fullTitle;
        private string sourceText;
        private string renderedText;
        private string lastText;
        private float lastWidth = -1f;
        private FontStyle lastStyle;
        private float scrollTime;
        private float overflowWidth;
        private int lastFontSize;
        void OnEnable() { lastText = null; lastWidth = -1f; }
        void Update()
        {
            if (label == null || viewport == null) return;
            if (scrollOverflow)
            {
                ScrollTitle();
                return;
            }
            if (lastText == label.text && Mathf.Abs(lastWidth - viewport.rect.width) < .5f && (!singleLine || lastStyle == label.fontStyle)) return;
            lastText = label.text; lastWidth = viewport.rect.width; lastStyle = label.fontStyle;
            if (singleLine)
            {
                if (!string.IsNullOrEmpty(fullTitle)) sourceText = fullTitle;
                else if (label.text != renderedText) sourceText = label.text;
                label.resizeTextForBestFit = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.text = sourceText;
                if (sourceText != null && label.preferredWidth > lastWidth)
                {
                    int low = 0; int high = sourceText.Length;
                    while (low < high)
                    {
                        int mid = (low + high + 1) / 2;
                        label.text = sourceText.Substring(0, mid) + "…";
                        if (label.preferredWidth <= lastWidth) low = mid; else high = mid - 1;
                    }
                    if (low > 0 && sourceText[low - 1] >= '\uD800' && sourceText[low - 1] <= '\uDBFF') low--;
                    label.text = sourceText.Substring(0, low) + "…";
                }
                renderedText = label.text; lastText = renderedText;
                return;
            }
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(9, Mathf.Max(1, label.fontSize));
            label.resizeTextMaxSize = Mathf.Max(1, label.fontSize);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }
        private void ScrollTitle()
        {
            if (lastText != label.text || Mathf.Abs(lastWidth - viewport.rect.width) >= .5f || lastStyle != label.fontStyle || lastFontSize != label.fontSize)
            {
                lastText = label.text;
                lastWidth = viewport.rect.width;
                lastStyle = label.fontStyle;
                lastFontSize = label.fontSize;
                label.resizeTextForBestFit = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                overflowWidth = Mathf.Max(0f, label.preferredWidth - lastWidth);
                // Glyph advances include small end bearings which can extend beyond the visible ink.
                if (overflowWidth <= Mathf.Max(4f, label.fontSize * .5f)) overflowWidth = 0f;
                scrollTime = 0f;
                label.rectTransform.anchoredPosition = Vector2.zero;
            }
            if (overflowWidth <= 0f) return;
            float rate = Mathf.Max(1f, speed);
            float hold = Mathf.Max(0f, pause);
            float duration = overflowWidth / rate;
            scrollTime = Mathf.Repeat(scrollTime + Time.deltaTime, hold * 2f + duration);
            float distance = Mathf.Clamp((scrollTime - hold) * rate, 0f, overflowWidth);
            label.rectTransform.anchoredPosition = new Vector2(-distance, 0f);
        }
    }
}

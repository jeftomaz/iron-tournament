using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IronTournament.Presentation
{
    public static class GameTypography
    {
        private const string PreferenceKey = "iron.ui.large-text";
        private static Font readable, logo;
        private static GameObject focusedObject;
        private static Outline focusedOutline;

        public static Font Readable => readable ??= Resources.Load<Font>("StoryFonts/AlegreyaSans-Medium") ?? Resources.Load<Font>("StoryFonts/Inter-Regular");
        public static Font Logo => logo ??= Resources.Load<Font>("StoryFonts/Deutsch");
        public static bool Large => PlayerPrefs.GetInt(PreferenceKey, 0) == 1;
        public static string SizeControlLabel => Large ? "Texto grande · ligado" : "Texto grande · desligado";
        public static int Size(int normal) => Large ? Mathf.RoundToInt(normal * 1.2f) : normal;
        public static int Body(bool portrait) => portrait ? 18 : 21;
        public static int Action(bool portrait) => portrait ? 17 : 19;

        public static void Toggle()
        {
            PlayerPrefs.SetInt(PreferenceKey, Large ? 0 : 1);
            PlayerPrefs.Save();
        }

        public static void Apply(Text text, int normal)
        {
            if (text == null) return;
            text.font = Readable;
            text.fontSize = Size(normal);
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
        }

        public static void UseVisibleFocus(Button button)
        {
            var colors = button.colors;
            colors.highlightedColor = new Color32(235, 225, 201, 255);
            colors.selectedColor = new Color32(255, 194, 87, 255);
            colors.pressedColor = new Color32(210, 171, 106, 255);
            button.colors = colors;
            if (button.targetGraphic == null || button.targetGraphic.TryGetComponent<Outline>(out _)) return;
            var outline = button.targetGraphic.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(255, 213, 144, 255);
            outline.effectDistance = new Vector2(2, 2);
            outline.useGraphicAlpha = false;
            outline.enabled = false;
        }

        public static void NavigateWithTab(Transform root)
        {
            var events = EventSystem.current;
            if (root == null || events == null) return;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                var buttons = System.Array.FindAll(root.GetComponentsInChildren<Button>(), button => button.interactable);
                if (buttons.Length == 0) return;
                var current = System.Array.FindIndex(buttons, button => button.gameObject == events.currentSelectedGameObject);
                var reverse = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                var next = current < 0 ? (reverse ? buttons.Length - 1 : 0)
                    : (current + (reverse ? -1 : 1) + buttons.Length) % buttons.Length;
                events.SetSelectedGameObject(buttons[next].gameObject);
            }
            var selected = events.currentSelectedGameObject;
            if (focusedObject == selected) return;
            if (focusedOutline != null) focusedOutline.enabled = false;
            focusedObject = selected;
            focusedOutline = selected == null ? null : selected.GetComponent<Button>()?.targetGraphic?.GetComponent<Outline>();
            if (focusedOutline != null) focusedOutline.enabled = true;
            if (selected != null) RevealSelection(selected.GetComponent<RectTransform>());
        }

        private static void RevealSelection(RectTransform selected)
        {
            if (selected == null) return;
            var scroll = selected.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            Canvas.ForceUpdateCanvases();
            var viewport = scroll.viewport.rect;
            var button = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, selected);
            var shift = button.min.y < viewport.yMin ? viewport.yMin - button.min.y
                : button.max.y > viewport.yMax ? viewport.yMax - button.max.y : 0;
            var range = scroll.content.rect.height - viewport.height;
            if (range > 0 && shift != 0)
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - shift / range);
        }
    }
}

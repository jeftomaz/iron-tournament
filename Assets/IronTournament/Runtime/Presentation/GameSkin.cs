using IronTournament.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Presentation
{
    public static class GameSkin
    {
        public enum Finish { Journal, Steel, Bronze, Arcane, Selected }

        public static readonly Color32 Ink = new Color32(16, 15, 21, 255);
        public static readonly Color32 Parchment = new Color32(243, 233, 210, 255);
        public static readonly Color32 Brass = new Color32(224, 182, 112, 255);
        public static readonly Color32 Muted = new Color32(197, 180, 161, 255);
        private static Sprite journal, steel, bronze, arcane, selected, backdrop;

        public static Finish ForAbility(AbilityId ability) => ability switch
        {
            AbilityId.BasicAttack => Finish.Bronze,
            AbilityId.Guard => Finish.Steel,
            _ => Finish.Arcane
        };

        public static void Plate(Image image, Finish finish, float scale = 1)
        {
            switch (finish)
            {
                case Finish.Journal:
                    if (journal == null) journal = Engrave(new Color32(28, 24, 31, 255), new Color32(145, 104, 62, 255), false);
                    image.sprite = journal;
                    break;
                case Finish.Steel:
                    if (steel == null) steel = Engrave(new Color32(38, 39, 49, 255), new Color32(112, 116, 132, 255), true);
                    image.sprite = steel;
                    break;
                case Finish.Bronze:
                    if (bronze == null) bronze = Engrave(new Color32(72, 45, 28, 255), new Color32(211, 156, 81, 255), true);
                    image.sprite = bronze;
                    break;
                case Finish.Arcane:
                    if (arcane == null) arcane = Engrave(new Color32(48, 28, 53, 255), new Color32(160, 112, 168, 255), true);
                    image.sprite = arcane;
                    break;
                default:
                    if (selected == null) selected = Engrave(new Color32(67, 48, 35, 255), Brass, true, stamped: true);
                    image.sprite = selected;
                    break;
            }
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = scale;
            image.color = Color.white;
        }

        public static void Control(Button button, Finish finish, float scale = 1)
        {
            if (button.image == null)
            {
                var face = new GameObject("ButtonPlate", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                face.SetParent(button.transform, false);
                face.SetAsFirstSibling();
                face.anchorMin = Vector2.zero;
                face.anchorMax = Vector2.one;
                face.offsetMin = face.offsetMax = Vector2.zero;
                var image = face.GetComponent<Image>();
                button.targetGraphic = image;
            }
            var labelOnButton = button.GetComponent<Text>() != null;
            Plate(button.image, finish, labelOnButton ? 3.4f : scale);
            button.image.fillCenter = !labelOnButton;
            GameTypography.UseVisibleFocus(button);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(255, 237, 205, 255);
            colors.selectedColor = new Color32(255, 235, 193, 255);
            colors.pressedColor = new Color32(193, 166, 137, 255);
            colors.disabledColor = new Color32(144, 142, 149, 255);
            colors.colorMultiplier = 1;
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>();
            if (label != null)
                label.color = finish == Finish.Bronze || finish == Finish.Selected ? Brass : Parchment;
        }

        public static void Backdrop(Image image)
        {
            if (backdrop == null) backdrop = CreateSprite(96, 160, 0, (x, y) =>
            {
                var grain = (x * 13 + y * 29 + x * y * 7) % 19 < 5 ? 2f : 0f;
                var light = 11 * Mathf.Clamp01(1 - Mathf.Abs(x - 46) / 48f) *
                    Mathf.Clamp01(1 - Mathf.Abs(y - 112) / 108f);
                var thread = (x + y * 2) % 16 == 0 ? 2f : 0f;
                return new Color32((byte)(17 + light + grain + thread), (byte)(15 + light * .7f + grain),
                    (byte)(20 + light + grain), 255);
            }, FilterMode.Bilinear);
            image.sprite = backdrop;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
        }

        public static void Rule(Transform parent, float left, float right, float fromTop, bool centered = false)
        {
            var line = Strip(parent, "Engraving", left, right, fromTop, 1, new Color32(140, 101, 65, 255));
            var stamp = Strip(line, "Seal", centered ? .5f : 0, centered ? .5f : 0, 0, 6, Brass);
            stamp.sizeDelta = new Vector2(6, 6);
            stamp.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static RectTransform Strip(Transform parent, string name, float left, float right,
            float fromTop, float height, Color color)
        {
            var line = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            line.SetParent(parent, false);
            line.anchorMin = new Vector2(left, 1);
            line.anchorMax = new Vector2(right, 1);
            line.offsetMin = new Vector2(0, -fromTop - height);
            line.offsetMax = new Vector2(0, -fromTop);
            var image = line.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return line;
        }

        private static Sprite Engrave(Color32 face, Color32 rim, bool rivets, bool stamped = false)
        {
            const int size = 36;
            return CreateSprite(size, size, 15, (x, y) =>
            {
                var dx = Mathf.Min(x, size - 1 - x);
                var dy = Mathf.Min(y, size - 1 - y);
                var edge = Mathf.Min(dx, dy);
                var diagonal = dx + dy;
                if (diagonal < 5) return Color.clear;
                if (edge == 0 || diagonal == 5) return Ink;
                if (edge == 1 || diagonal == 6) return Color.Lerp(rim, Ink, y < 6 ? .48f : .1f);
                if (edge == 2 || diagonal == 7) return Ink;
                if (edge == 4 || diagonal == 10) return Color.Lerp(rim, face, .55f);
                if (stamped && y >= size - 7 && dx > 7 && (y == size - 7 || y == size - 6))
                    return Color.Lerp(rim, face, .3f);
                if (rivets && dx == 7 && dy == 7) return rim;
                if (dx >= 6 && dx <= 8 && dy >= 6 && dy <= 8 && rivets) return Color.Lerp(face, Ink, .75f);
                if (edge < 9) return Color.Lerp(face, y >= size - 9 ? rim : Ink, .11f);
                return face;
            }, FilterMode.Point);
        }

        private static Sprite CreateSprite(int width, int height, int border, System.Func<int, int, Color> pixel,
            FilterMode filter)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var colors = new Color32[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    colors[y * width + x] = pixel(x, y);
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}

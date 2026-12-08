using System;
using System.Collections;
using System.Collections.Generic;
using IronTournament.Content;
using IronTournament.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Presentation
{
    public enum StoryButtonStyle { Primary, Secondary, Inventory }

    public sealed class StoryView : MonoBehaviour
    {
        private enum ReadingMode { Default, Exploration, Dialogue, Question, Battle }
        private enum SurfaceKind { Scene, Battle, Chapter, Letter, Inventory }
        private const float ChoiceInset = .008f;
        private const float ButtonLabelWidth = .93f;

        private static readonly Vector2[] MazeJunctions =
        {
            new Vector2(1f, 5.4f), new Vector2(2.2f, 7f), new Vector2(5.9f, 6.8f),
            new Vector2(7.7f, 5f), new Vector2(6.6f, 3.3f), new Vector2(3.1f, 3f),
            new Vector2(5f, 1.6f), new Vector2(2f, 1.3f), new Vector2(6.5f, .7f),
            new Vector2(5.7f, 5.1f), new Vector2(4.8f, 3.8f), new Vector2(4f, 4.7f),
            new Vector2(3.1f, 6f)
        };
        private static readonly float[] TowerRows = { .158f, .330f, .515f, .712f, .905f };
        private static readonly Color Ink = GameSkin.Ink;
        private static readonly Color Paper = GameSkin.Parchment;
        private static readonly Color Gold = GameSkin.Brass;
        private static readonly Color DamageRed = new Color32(255, 95, 79, 255);
        private static readonly Color HitTint = new Color32(255, 55, 41, 255);
        [Serializable]
        private sealed class EffectCatalog { public EffectClip[] clips; }

        [Serializable]
        private sealed class EffectClip
        {
            public string name;
            public int width, height, pivotX, pivotY;
            public float[] frameSeconds;
            [NonSerialized] public Texture2D texture;
        }

        private readonly Dictionary<string, EffectClip> effects = new Dictionary<string, EffectClip>();
        private Canvas canvas;
        private CanvasScaler scaler;
        private Font font;
        private Font bodyFont;
        private Font titleFont;
        private Sprite eyeIcon;
        private bool homeLayout;
        private ReadingMode readingMode;
        private StoryAudio sounds;
        private RectTransform surface, scene, sceneBounds, information, actions, contextBar;
        private (SurfaceKind Kind, Sprite Art, string Title, StoryPage? Page) currentSurface;
        private Image transitionImage;
        private Color? revealColor;
        private RectTransform contextTextArea;
        private Vector2 sidebar;
        private float sceneTop, contextTop, contextHeight, choiceHeight;
        private readonly Image[][] towerPaintings = new Image[StoryRun.TowerFloorCount][];
        private Text contextLabel, battleStatus;
        private Text body;
        private Coroutine typing;
        private string fullText, remainingText;
        private Vector2 size;
        public event Action Resized;
        public bool IsTyping => typing != null;
        private Vector2 ViewSize => canvas != null ? ((RectTransform)canvas.transform).rect.size : Vector2.zero;
        public bool Portrait => ViewSize.y > ViewSize.x;
        public int InventoryPageSize => Portrait ? (GameTypography.Large ? 3 : 4) : (GameTypography.Large ? 6 : 7);
        public RectTransform SceneArea => scene;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public Action OpenDevelopment { private get; set; }

        private void AddDevelopmentShortcut()
        {
            if (OpenDevelopment == null) return;
            var screen = ViewSize;
            if (Portrait)
            {
                var shortcut = Button(surface, "Configurar teste", .59f, 1 - 101 / screen.y, .375f,
                    44 / screen.y, OpenDevelopment, style: StoryButtonStyle.Secondary);
                shortcut.GetComponentInChildren<Text>().fontSize = GameTypography.Size(14);
            }
            else
                Button(surface, "Configurar teste", .50f, 1 - 55 / screen.y, .15f,
                    44 / screen.y, OpenDevelopment, style: StoryButtonStyle.Secondary);
        }
#endif

        public void Initialize()
        {
            sounds = StoryAudio.For(this);
            var catalog = Resources.Load<TextAsset>("StoryVfx/catalog");
            if (catalog != null)
            {
                foreach (var clip in JsonUtility.FromJson<EffectCatalog>(catalog.text).clips)
                {
                    clip.texture = Resources.Load<Texture2D>("StoryVfx/" + clip.name);
                    if (clip.texture != null) effects.Add(clip.name, clip);
                }
            }
            eyeIcon = CreateEyeIcon();
            bodyFont = GameTypography.Readable;
            font = Resources.Load<Font>("StoryFonts/Saltblackcombat-Regular") ?? bodyFont;
            titleFont = GameTypography.Logo ?? bodyFont;
            if (bodyFont.fontNames.Length > 0 && font.fontNames.Length > 0)
                font.fontNames = new[] { font.fontNames[0], bodyFont.fontNames[0] };
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            canvas.pixelPerfect = true;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            SetScale();
            Canvas.ForceUpdateCanvases();
            size = ViewSize;
        }

        private static Sprite CreateEyeIcon()
        {
            var rows = new[] { "0000011111100000", "0001100000011000", "0010000110000100",
                "0100001111000010", "1000001111000001", "0100000110000010", "0010000000000100",
                "0001100000011000", "0000011111100000" };
            var texture = new Texture2D(16, rows.Length, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "InvestigationEye" };
            var pixels = new Color32[16 * rows.Length];
            for (var y = 0; y < rows.Length; y++)
                for (var x = 0; x < 16; x++) pixels[(rows.Length - y - 1) * 16 + x] = rows[y][x] == '1' ? new Color32(243, 233, 200, 255) : new Color32(0, 0, 0, 0);
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 16, rows.Length), new Vector2(.5f, .5f));
        }

        private void OnDestroy()
        {
            if (eyeIcon == null) return;
            Destroy(eyeIcon.texture); Destroy(eyeIcon);
        }

        private void SetScale() => scaler.referenceResolution = Screen.height > Screen.width ? new Vector2(360, 640) : new Vector2(1280, 720);
        private void LateUpdate()
        {
            GameTypography.NavigateWithTab(surface);
            var current = ViewSize;
            if (current == size || current.x <= 0 || current.y <= 0 || scaler == null) return;
            size = current; SetScale(); Resized?.Invoke();
        }

        public void Draw(Sprite background, string title, string subtitle, string summary = "", bool showChapter = true,
            int chapter = 1, string notice = null, bool showContext = true, Action openInventory = null,
            bool home = false, bool combat = false, StoryPage? page = null)
        {
            Canvas.ForceUpdateCanvases();
            var outgoingArt = ReplaceSurface(combat ? SurfaceKind.Battle : SurfaceKind.Scene, background, title, page);
            homeLayout = home;
            readingMode = ReadingMode.Default;
            Backdrop();
            var screen = ViewSize;
            var margin = 20 / screen.x;
            var width = Mathf.Min(GameTypography.Large ? 464 : 420, screen.x * .47f) / screen.x;
            sidebar = Portrait ? new Vector2(0, 1) : new Vector2(1 - margin - width, width);
            var sceneX = Portrait ? 0 : margin;
            var sceneWidth = Portrait ? 1 : sidebar.x - sceneX - 24 / screen.x;
            if (home && !Portrait)
            {
                sidebar = new Vector2(.055f, .39f);
                sceneX = .46f;
                sceneWidth = .51f;
            }
            var header = Portrait ? (GameTypography.Large ? 108 : 94) : (GameTypography.Large ? 96 : 84);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Portrait && OpenDevelopment != null) header = Mathf.Max(header, 106);
#endif
            sceneTop = home ? (Portrait ? .74f : .94f) : 1 - header / screen.y;
            contextTop = 1 - (string.IsNullOrEmpty(summary) ? 68 : GameTypography.Large ? 144 : 128) / screen.y;
            contextHeight = GameTypography.Large ? 118 : 100;
            var sceneFloor = home && !Portrait ? .07f : .04f;
            sceneBounds = Rect("SceneBounds", surface, sceneX, sceneFloor, sceneWidth, sceneTop - sceneFloor);
            var stage = Rect("Stage", sceneBounds, 0, 0, 1, 1);
            var aspect = stage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1;
            var mount = Rect("SceneMount", stage, 0, 0, 1, 1);
            mount.offsetMin = -Vector2.one * 7;
            mount.offsetMax = Vector2.one * 7;
            Frame(mount, .8f);
            scene = Rect("Scene", stage, 0, 0, 1, 1);
            var image = scene.gameObject.AddComponent<Image>();
            image.sprite = background; image.preserveAspect = true;
            if (background != null) background.texture.filterMode = FilterMode.Point;
            image.color = background == null ? Ink : Color.white;
            image.raycastTarget = false;
            if (outgoingArt != null) FadeTransition(stage, Color.white, .20f, outgoingArt);

            var chapterName = chapter == 8 ? "Capítulo V · Aquilo Que Traz a Noite" : chapter == 7 ? "Capítulo III B · As Profundezas Sombrias" :
                chapter == 6 ? "Capítulo V · Aquele Que Traz a Noite" : chapter == 5 ? "Capítulo IV · O Caminho para Revelação" :
                chapter == 4 ? "Capítulo III A · O Templo da Morte" : chapter == 3 ? "Capítulo III B · As Catacumbas do Desespero" :
                chapter == 2 ? "Capítulo II · A Entrada do Abismo" : "Capítulo I · O Caminho para o Fim do Mundo";
            if (Portrait) chapterName = chapterName.Split('·')[0].TrimEnd();
            var headerX = Portrait ? .035f : sceneX;
            var headerWidth = Portrait ? (openInventory != null || !showContext ? .54f : .93f) : sceneWidth;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Portrait && OpenDevelopment != null) headerWidth = Mathf.Min(headerWidth, .47f);
#endif
            if (home)
            {
                var x = Portrait ? .07f : sidebar.x;
                var w = Portrait ? .86f : sidebar.y;
                var mark = Label(surface, "IRON TOURNAMENT", x, Portrait ? .835f : .48f, w,
                    Portrait ? .135f : .31f, Portrait ? 33 : 72, Paper, titleFont);
                mark.fontSize = Portrait ? 33 : 72;
                mark.alignment = Portrait ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                GameSkin.Rule(surface, x, x + w, screen.y * (Portrait ? .17f : .526f), Portrait);
                var slogan = Label(surface, title, x, Portrait ? .758f : .40f, w, .066f,
                    Portrait ? 19 : 25, Gold, font);
                slogan.alignment = Portrait ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            }
            else
            {
                var heading = Label(surface, notice ?? (showChapter ? chapterName : "IRON TOURNAMENT"),
                    headerX, 1 - 37 / screen.y, headerWidth, 32 / screen.y, Portrait ? 17 : 16, Gold,
                    notice == null && !showChapter ? titleFont : bodyFont);
                heading.alignment = TextAnchor.MiddleLeft;
                var sceneTitle = Label(surface, title, headerX, sceneTop + 3 / screen.y, headerWidth,
                    1 - 38 / screen.y - sceneTop, Portrait ? 24 : 28, Paper, title == "Iron Tournament" ? titleFont : font);
                sceneTitle.alignment = TextAnchor.MiddleLeft;
                sceneTitle.verticalOverflow = VerticalWrapMode.Overflow;
                GameSkin.Rule(surface, headerX, headerX + headerWidth, header - 3);
            }

            information = Rect("Information", surface, sidebar.x, 0, sidebar.y, 1);
            Frame(Rect("ActionFrame", information, 0, 0, 1, 1), 1.3f);
            actions = Rect("Actions", information, .04f, 1, .92f, 0);
            actions.pivot = new Vector2(.5f, 1);
            EnableScrolling(information, actions);
            contextBar = showContext ? Rect("ContextBar", surface, sidebar.x, 0, sidebar.y, 1) : null;
            ReflowChoices(GameTypography.Large ? 48 : 44);
            if (showContext)
            {
                Frame(contextBar, .85f);
                contextLabel = ReadingText(contextBar, subtitle, .04f, .10f, .92f, .80f, GameTypography.Body(Portrait));
                contextTextArea = (RectTransform)contextLabel.transform.parent;
            }
            if (!Portrait && !string.IsNullOrEmpty(summary))
            {
                var statusHeight = GameTypography.Large ? 75 : 65;
                var status = Rect("PartyStatus", surface, sidebar.x, contextTop + .008f, sidebar.y, statusHeight / screen.y);
                Frame(status, 1.2f);
                var stats = Label(status, summary, .045f, .06f, .91f, .88f, GameTypography.Body(false), Paper);
                stats.alignment = TextAnchor.MiddleLeft;
            }
            if (openInventory != null)
                Button(surface, "Inventário", Portrait ? .59f : sidebar.x, 1 - 53 / screen.y,
                    Portrait ? .375f : sidebar.y, 44 / screen.y, openInventory, style: StoryButtonStyle.Inventory);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            AddDevelopmentShortcut();
#endif
        }

        private Sprite ReplaceSurface(SurfaceKind kind, Sprite art = null, string title = null, StoryPage? page = null)
        {
            var next = (kind, art, title, page);
            var changed = surface != null && currentSurface != next;
            var chapter = kind == SurfaceKind.Chapter || currentSurface.Kind == SurfaceKind.Chapter;
            var outgoingArt = changed && !revealColor.HasValue && currentSurface.Kind == SurfaceKind.Scene &&
                kind == SurfaceKind.Scene && art != null && currentSurface.Art != art ? currentSurface.Art : null;
            currentSurface = next;

            ResetText();
            if (transitionImage != null)
            {
                transitionImage.gameObject.SetActive(false);
                Destroy(transitionImage.gameObject);
                transitionImage = null;
            }
            if (surface != null)
            {
                surface.gameObject.SetActive(false);
                Destroy(surface.gameObject);
            }
            surface = Rect(kind == SurfaceKind.Inventory ? "InventorySurface" : "StorySurface", transform, 0, 0, 1, 1);
            if (revealColor.HasValue || changed && outgoingArt == null)
            {
                var dramatic = chapter || revealColor.HasValue;
                FadeTransition(transform, revealColor ?? new Color(0, 0, 0, dramatic ? 1f : .78f), dramatic ? .34f : .22f);
            }
            revealColor = null;
            return outgoingArt;
        }

        public void RevealAfterBlackout() => revealColor = Color.black;
        public void RevealAfterFlash() => revealColor = Color.white;

        public IEnumerator Whiteout()
        {
            const float duration = .45f;
            transitionImage = Rect("StoryTransition", transform, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            var image = transitionImage;
            image.raycastTarget = true;
            var start = Time.unscaledTime;
            while (image != null && Time.unscaledTime < start + duration)
            {
                image.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (Time.unscaledTime - start) / duration));
                yield return null;
            }
            if (image != null) image.color = Color.white;
            revealColor = Color.white;
        }

        private void FadeTransition(Transform parent, Color color, float duration, Sprite sprite = null)
        {
            transitionImage = Rect("StoryTransition", parent, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            transitionImage.sprite = sprite;
            transitionImage.preserveAspect = true;
            transitionImage.color = color;
            transitionImage.raycastTarget = false;
            StartCoroutine(FadeTransitionImage(transitionImage, duration, color.a));
        }

        private static IEnumerator FadeTransitionImage(Image image, float duration, float opacity)
        {
            var start = Time.unscaledTime;
            while (image != null && image.gameObject.activeInHierarchy)
            {
                var progress = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                if (progress >= 1)
                {
                    Destroy(image.gameObject);
                    yield break;
                }
                var color = image.color;
                color.a = Mathf.SmoothStep(opacity, 0, progress);
                image.color = color;
                yield return null;
            }
        }

        public void AddTextSizeControl(Action redraw)
        {
            var height = ViewSize.y;
            Button(surface, GameTypography.SizeControlLabel, Portrait ? .06f : sidebar.x, Portrait ? (10 + HomeUtilitySpace) / height : .13f,
                Portrait ? .88f : sidebar.y, 48 / height, () => { GameTypography.Toggle(); redraw(); },
                style: StoryButtonStyle.Secondary);
        }

        private float HomeUtilitySpace =>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            48;
#else
            0;
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void AddHomeDevelopment(Action open)
        {
            var height = ViewSize.y;
            Button(surface, "Desenvolvimento", Portrait ? .06f : sidebar.x, Portrait ? 7 / height : .045f,
                Portrait ? .88f : sidebar.y, 44 / height, open, style: StoryButtonStyle.Secondary);
        }
#endif

        public void ClassPlates()
        {
            Frame(Rect("WarriorPlate", scene, .025f, .01f, .46f, .96f), .9f, GameSkin.Finish.Steel);
            Frame(Rect("MagePlate", scene, .515f, .01f, .46f, .96f), .9f, GameSkin.Finish.Arcane);
        }

        private void ReflowChoices(float height)
        {
            choiceHeight = height;
            var screen = ViewSize;
            var bottom = homeLayout ? (Portrait ? (66 + HomeUtilitySpace) / screen.y : .22f) : Portrait ? 0f : 14 / screen.y;
            var maxHeight = Portrait ? screen.y * .40f : screen.y * .45f;
            if (Portrait && readingMode != ReadingMode.Default)
            {
                var battle = readingMode == ReadingMode.Battle;
                var sceneTarget = battle ? 300 : readingMode == ReadingMode.Question ? 150 : 240;
                var minimumScene = Mathf.Min(screen.x, sceneTarget, screen.y * (battle ? .47f : .375f));
                var room = (sceneTop - bottom) * screen.y - minimumScene - contextHeight - 14;
                maxHeight = Mathf.Min(maxHeight, Mathf.Max(54, room));
            }
            var choiceTop = bottom + (Mathf.Min(height, maxHeight) + 12) / screen.y;
            if (!Portrait && (readingMode is ReadingMode.Dialogue or ReadingMode.Question or ReadingMode.Battle))
            {
                var shift = Mathf.Max(0, contextTop - (contextHeight + 12) / screen.y - choiceTop);
                bottom += shift;
                choiceTop += shift;
            }
            information.anchorMin = new Vector2(sidebar.x, bottom);
            information.anchorMax = new Vector2(sidebar.x + sidebar.y, choiceTop);
            actions.offsetMin = new Vector2(0, -height - 6);
            actions.offsetMax = new Vector2(0, -6);
            var sceneBottom = choiceTop + (homeLayout ? 8 / screen.y : 0);
            if (contextBar != null)
            {
                var contextBottom = choiceTop + (Portrait ? 2 : 12) / screen.y;
                if (!Portrait && readingMode != ReadingMode.Default)
                    contextBottom = Mathf.Max(contextBottom, contextTop - contextHeight / screen.y);
                var top = Portrait ? contextBottom + contextHeight / screen.y : contextTop;
                contextBar.anchorMin = new Vector2(sidebar.x, contextBottom);
                contextBar.anchorMax = new Vector2(sidebar.x + sidebar.y, top);
                sceneBottom = top;
            }
            if (Portrait)
            {
                var inset = readingMode == ReadingMode.Battle ? 8 : 0;
                sceneBounds.anchorMin = new Vector2(inset / screen.x, Mathf.Min(sceneBottom + inset / screen.y, sceneTop - .04f));
                sceneBounds.anchorMax = new Vector2(1 - inset / screen.x, sceneTop - inset / screen.y);
            }
        }

        public int Letter(Sprite image, string message)
        {
            ReplaceSurface(SurfaceKind.Letter, image);
            contextBar = information = null;
            Panel(surface, 0, 0, 1, 1, Color.black);
            var bounds = Rect("LetterBounds", surface, 0, Portrait ? .18f : .04f, 1, Portrait ? .72f : .92f);
            scene = Rect("Letter", bounds, 0, 0, 1, 1);
            var aspect = scene.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1;
            var art = scene.gameObject.AddComponent<Image>(); art.sprite = image; art.preserveAspect = true;
            art.raycastTarget = false;
            body = Label(scene, message, .17f, .14f, .66f, .72f, GameTypography.Body(Portrait), Ink, bodyFont);
            Canvas.ForceUpdateCanvases();
            var lines = Mathf.Max(1, Mathf.FloorToInt(body.rectTransform.rect.height / (body.fontSize * 1.28f)));
            var end = PageLength(message, lines);
            typing = StartCoroutine(Type(message.Substring(0, end).TrimEnd()));
            CinematicActions(.025f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            AddDevelopmentShortcut();
#endif
            return end;
        }

        public void ChapterCard(string title)
        {
            ReplaceSurface(SurfaceKind.Chapter, title: title);
            contextBar = information = null;
            scene = surface;
            var background = scene.gameObject.AddComponent<Image>();
            background.color = Color.black;
            background.raycastTarget = false;
            if (!string.IsNullOrEmpty(title))
            {
                var heading = Label(surface, title, .08f, .42f, .84f, .16f, Portrait ? 26 : 44, Paper, font);
                heading.alignment = TextAnchor.MiddleCenter;
                heading.verticalOverflow = VerticalWrapMode.Overflow;
            }
            CinematicActions(.06f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            AddDevelopmentShortcut();
#endif
        }

        private void CinematicActions(float bottom)
        {
            var width = (Portrait ? 230f : 270f) / ViewSize.x;
            actions = Rect("Actions", surface, (1 - width) / 2, bottom, width, 54 / ViewSize.y);
        }

        public ScrollRect Credits(IReadOnlyList<StoryCredit> credits, Action close, bool roll)
        {
            ChapterCard(null);
            var inset = Portrait ? .045f : .24f;
            var heading = Label(surface, "Créditos", .06f, .86f, .88f, .12f, Portrait ? 28 : 40, Gold, font);
            heading.alignment = TextAnchor.MiddleCenter;
            var viewport = Rect("CreditsViewport", surface, inset, .16f, 1 - 2 * inset, .68f);
            var list = Rect("CreditsList", viewport, .02f, 1, .92f, 0);
            list.pivot = new Vector2(.5f, 1);
            var layout = CreditLayout(list, 16);
            layout.padding = new RectOffset(0, 0, 6, 12);
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var bodySize = GameTypography.Body(Portrait);
            foreach (var credit in credits)
            {
                var row = Rect(credit.role, list, 0, 0, 1, 0);
                CreditLayout(row, 3);
                Label(row, credit.role, 0, 0, 1, 0, bodySize + 4, Gold).alignment = TextAnchor.UpperCenter;
                Label(row, credit.description, 0, 0, 1, 0, bodySize - 2, Paper).alignment = TextAnchor.UpperCenter;
                if (credit.links == null || credit.links.Length == 0)
                {
                    Label(row, credit.attribution, 0, 0, 1, 0, bodySize, Paper).alignment = TextAnchor.UpperCenter;
                    continue;
                }
                foreach (var link in credit.links)
                {
                    if (!Uri.TryCreate(link.url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
                        !string.IsNullOrEmpty(url.UserInfo)) continue;
                    var button = Button(row, link.label, 0, 0, 1, 0,
                        () => Application.OpenURL(url.AbsoluteUri), style: StoryButtonStyle.Secondary);
                    var linkHeight = Portrait ? 70 : 52;
                    button.gameObject.AddComponent<LayoutElement>().preferredHeight = GameTypography.Size(linkHeight);
                }
            }
            var scroll = EnableScrolling(viewport, list);
            Choice("Menu principal", close, style: StoryButtonStyle.Secondary);
            if (roll) StartCoroutine(RollCredits(scroll));
            return scroll;
        }

        private static IEnumerator RollCredits(ScrollRect scroll)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            while (scroll != null && scroll.isActiveAndEnabled && scroll.verticalNormalizedPosition > 0)
            {
                if (Input.GetMouseButton(0) || Input.touchCount > 0 || Input.mouseScrollDelta.y != 0 || Input.GetKeyDown(KeyCode.Tab)) yield break;
                var distance = scroll.content.rect.height - scroll.viewport.rect.height;
                if (distance <= 0) yield break;
                scroll.verticalNormalizedPosition = Mathf.Max(0, scroll.verticalNormalizedPosition - 38f * Time.unscaledDeltaTime / distance);
                yield return null;
            }
        }

        private static VerticalLayoutGroup CreditLayout(RectTransform parent, float spacing)
        {
            var group = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public void Inventory(string stats, int category, IReadOnlyList<string> entries, int selected,
            int page, int pages, string detail, Action<int> selectCategory,
            Action<int> selectEntry, Action<int> changePage, Action close, string title = "INVENTÁRIO",
            IReadOnlyList<string> tabLabels = null, string primaryLabel = null, Action primary = null)
        {
            ReplaceSurface(SurfaceKind.Inventory, title: title);
            contextBar = information = null;
            scene = null;
            Backdrop();
            GameSkin.Rule(surface, .04f, .96f, ViewSize.y * .072f);
            var header = Label(surface, title, .04f, .925f, .92f, .065f, Portrait ? 25 : 34, Gold, font);
            header.alignment = TextAnchor.MiddleLeft;
            header.verticalOverflow = VerticalWrapMode.Overflow;
            if (tabLabels != null)
            {
                header.resizeTextForBestFit = true;
                header.resizeTextMinSize = 15; header.resizeTextMaxSize = Portrait ? 25 : 32;
            }
            var status = Label(surface, stats, .04f, .827f, .92f, .085f, GameTypography.Body(Portrait), Paper);
            status.alignment = TextAnchor.MiddleLeft;
            var tabs = tabLabels ?? new[] { "Itens", "Equipamentos", "Documentos" };
            var tabX = .025f;
            for (var i = 0; i < tabs.Count; i++)
            {
                var index = i;
                var tabWidth = Portrait && tabLabels == null ? (i == 0 ? .16f : i == 1 ? .416f : .374f) : .95f / tabs.Count;
                var tab = Button(surface, tabs[i], tabX, .752f, tabWidth - .010f, .073f,
                    () => selectCategory(index), style: StoryButtonStyle.Secondary);
                if (Portrait)
                {
                    var label = tab.GetComponentInChildren<Text>().rectTransform;
                    label.anchorMin = new Vector2(.01f, .03f);
                    label.anchorMax = new Vector2(.99f, .97f);
                }
                if (i == category) GameSkin.Control(tab, GameSkin.Finish.Selected);
                tabX += tabWidth;
            }
            var listX = .04f; var listY = Portrait ? .435f : .19f;
            var listW = Portrait ? .92f : .43f; var listH = Portrait ? .306f : .54f;
            var rows = InventoryPageSize;
            Frame(Rect("InventoryList", surface, listX, listY, listW, listH), .9f);
            for (var i = 0; i < entries.Count; i++)
            {
                var index = i;
                var item = Button(surface, entries[i], listX + .02f * listW, listY + listH * (1 - (i + 1f) / rows) + .005f,
                    listW * .96f, listH / rows - .005f, () => selectEntry(index), style: StoryButtonStyle.Secondary);
                if (i == selected) GameSkin.Control(item, GameSkin.Finish.Selected);
            }
            if (entries.Count == 0) Label(surface, "Nenhum item nesta categoria.", listX + .025f, listY + listH * .42f, listW - .05f, .07f, Portrait ? 14 : 19, Paper, bodyFont);
            if (pages > 1)
            {
                var y = Portrait ? .36f : .11f;
                if (page > 0) Button(surface, "Anterior", listX, y, listW * .32f, .069f, () => changePage(page - 1), style: StoryButtonStyle.Secondary);
                var indicator = Label(surface, $"{page + 1} / {pages}", listX + listW * .34f, y, listW * .32f, .05f, Portrait ? 14 : 18, Gold, bodyFont);
                indicator.alignment = TextAnchor.MiddleCenter;
                if (page + 1 < pages) Button(surface, "Próxima", listX + listW * .68f, y, listW * .32f, .069f, () => changePage(page + 1), style: StoryButtonStyle.Secondary);
            }
            var detailX = Portrait ? .04f : .51f; var detailY = Portrait ? .15f : .19f;
            var detailW = Portrait ? .92f : .45f; var detailH = Portrait ? (pages > 1 ? .20f : .275f) : .54f;
            Frame(Rect("ItemDetails", surface, detailX, detailY, detailW, detailH), .9f);
            ReadingText(surface, detail, detailX + .025f, detailY + .025f, detailW - .05f, detailH - .05f,
                GameTypography.Body(Portrait));
            if (primary != null) Button(surface, primaryLabel, Portrait ? .51f : .52f, .035f, Portrait ? .45f : .21f, .08f, primary);
            Button(surface, "Voltar", Portrait ? (primary == null ? .28f : .04f) : .75f, .035f,
                Portrait ? .44f : .21f, .08f, close, style: StoryButtonStyle.Secondary);
        }

        public void Text(string speaker, string message, bool animate = false, bool cinematic = false, float? heightOverride = null, Sprite closeUp = null)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (cinematic)
            {
                body = Label(scene, message, .09f, .27f, .82f, .46f, Portrait ? 19 : 25, Paper, bodyFont);
                body.name = "CinematicNarration";
                body.alignment = TextAnchor.MiddleCenter;
                if (animate) typing = StartCoroutine(Type(message));
                return;
            }
            if (contextBar != null)
            {
                ContextDialogue(speaker, message, closeUp, animate);
                return;
            }
            var height = heightOverride ?? .28f;
            var box = Rect("Description", scene, .04f, .98f - height, .92f, height);
            Frame(box, 1);
            var heading = Label(box, speaker, .06f, .74f, .88f, .23f, Portrait ? 17 : 20, Gold);
            heading.alignment = TextAnchor.MiddleLeft;
            if (animate)
            {
                body = Label(box, message, .06f, .08f, .88f, .63f, GameTypography.Body(Portrait), Paper);
                ShowDialoguePage(message);
            }
            else ReadingText(box, message, .06f, .08f, .88f, .63f, GameTypography.Body(Portrait));
        }

        public void Question(string speaker, string message) => ContextDialogue(speaker, message, null, false, ReadingMode.Question);

        private void ContextDialogue(string speaker, string message, Sprite closeUp, bool animate, ReadingMode mode = ReadingMode.Dialogue)
        {
            SetReadingMode(mode, Portrait ? (GameTypography.Large ? 122 : 106) : 194,
                GameSkin.Finish.Steel);
            contextTextArea.gameObject.SetActive(false);
            var box = Rect("PortraitDialogue", contextBar, 0, 0, 1, 1);
            var x = .04f;
            if (closeUp != null)
            {
                var w = Portrait ? .17f : .20f;
                x += w;
                var frame = Rect("PortraitFrame", box, .025f, 1, w - .02f, 0);
                frame.offsetMin = new Vector2(0, Portrait ? -74 : -103);
                frame.offsetMax = new Vector2(0, -12);
                Frame(frame, 1.6f);
                var portrait = Rect("Portrait", frame, .035f, .035f, .93f, .93f).gameObject.AddComponent<Image>();
                portrait.sprite = closeUp; portrait.preserveAspect = true; portrait.raycastTarget = false;
                closeUp.texture.filterMode = FilterMode.Point;
            }
            var headerBottom = Portrait ? .68f : .76f;
            var heading = Label(box, speaker, x, headerBottom, .95f - x, .97f - headerBottom, Portrait ? 18 : 22, Gold, font);
            heading.alignment = TextAnchor.MiddleLeft;
            heading.verticalOverflow = VerticalWrapMode.Overflow;
            if (Portrait && !animate)
                GameSkin.Rule(box, x, .94f, 38);
            else
            {
                var divider = Rect("DialogueDivider", box, x, headerBottom - .02f, .94f - x, 0);
                GameSkin.Rule(divider, 0, 1, 0);
            }
            if (animate)
            {
                body = Label(box, message, x, .08f, .95f - x, headerBottom - .12f, GameTypography.Body(Portrait), Paper);
                ShowDialoguePage(message);
            }
            else
            {
                var description = ReadingText(box, message, x, .08f, .95f - x, headerBottom - .12f, GameTypography.Body(Portrait));
                if (Portrait)
                {
                    var area = (RectTransform)description.transform.parent;
                    area.anchorMin = new Vector2(x, 0);
                    area.anchorMax = new Vector2(.95f, 1);
                    area.offsetMin = new Vector2(0, 10);
                    area.offsetMax = new Vector2(0, -42);
                    heading.rectTransform.anchorMin = new Vector2(x, 1);
                    heading.rectTransform.anchorMax = new Vector2(.95f, 1);
                    heading.rectTransform.offsetMin = new Vector2(0, -37);
                    heading.rectTransform.offsetMax = new Vector2(0, -7);
                    Canvas.ForceUpdateCanvases();
                    var maxHeight = GameTypography.Large ? 155 : 136;
                    contextHeight = Mathf.Max(contextHeight, Mathf.Min(maxHeight, Mathf.Ceil(description.preferredHeight) + 52));
                    ReflowChoices(choiceHeight);
                }
            }
        }

        private void ShowDialoguePage(string message)
        {
            Canvas.ForceUpdateCanvases();
            body.name = "DialoguePage";
            var end = PageLength(message, 2);
            remainingText = end > 0 && end < message.Length ? message.Substring(end).TrimStart() : null;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            typing = StartCoroutine(Type(remainingText == null ? message : message.Substring(0, end).TrimEnd()));
        }

        private int PageLength(string message, int maxLines)
        {
            var settings = body.GetGenerationSettings(body.rectTransform.rect.size);
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            var layout = new TextGenerator();
            layout.Populate(message, settings);
            return layout.lineCount > maxLines ? Mathf.Clamp(layout.lines[maxLines].startCharIdx, 1, message.Length) : message.Length;
        }

        public bool AdvanceText()
        {
            if (CompleteText()) return true;
            if (string.IsNullOrEmpty(remainingText)) return false;
            ShowDialoguePage(remainingText);
            return true;
        }

        private void ResetText()
        {
            CompleteText();
            remainingText = null;
        }

        private IEnumerator Type(string text)
        {
            fullText = text; body.text = "";
            for (var i = 1; i <= text.Length; i++)
            { body.text = text.Substring(0, i); yield return new WaitForSecondsRealtime(.015f); }
            typing = null;
        }

        public bool CompleteText()
        {
            if (typing == null) return false;
            StopCoroutine(typing); typing = null;
            if (body != null) body.text = fullText;
            return true;
        }

        public float StackedChoiceHeight(IEnumerable<string> captions)
        {
            Canvas.ForceUpdateCanvases();
            var settings = new TextGenerationSettings
            {
                font = bodyFont,
                fontSize = GameTypography.Size(GameTypography.Action(Portrait)),
                scaleFactor = 1,
                lineSpacing = 1,
                horizontalOverflow = HorizontalWrapMode.Wrap,
                verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = new Vector2(actions.rect.width * (1 - 2 * ChoiceInset) * ButtonLabelWidth, 0)
            };
            var generator = new TextGenerator();
            var height = GameTypography.Large ? 48f : 44f;
            foreach (var caption in captions)
                height = Mathf.Max(height, Mathf.Ceil(generator.GetPreferredHeight(caption, settings)) + 10);
            return height;
        }

        public Button Choice(string caption, Action action, int index = 0, int count = 1,
            StoryButtonStyle style = StoryButtonStyle.Primary, bool stacked = false, float? rowHeight = null)
        {
            if (information == null)
            {
                if (count == 1) return Button(actions, caption, .10f, .08f, .80f, .84f, action, style: style);
                var halfWidth = Mathf.Min(.46f, 235f / ViewSize.x);
                actions.anchorMin = new Vector2(.5f - halfWidth, actions.anchorMin.y);
                actions.anchorMax = new Vector2(.5f + halfWidth, actions.anchorMax.y);
                return Button(actions, caption, (index + .06f) / count, .08f, .88f / count, .84f, action, style: style);
            }

            var columns = !stacked && count > 1 ? 2 : 1;
            var rows = (count + columns - 1) / columns;
            var preferred = rowHeight ?? (GameTypography.Large ? 48 : 44);
            var height = rows * preferred + (rows - 1) * 6;
            ReflowChoices(height);
            var gap = 6 / height;
            var step = (1 + gap) / rows;
            return Button(actions, caption, index % columns / (float)columns + ChoiceInset,
                1 - (index / columns + 1) * step + gap, 1f / columns - 2 * ChoiceInset, step - gap, action, style: style);
        }

        public Button Button(Transform parent, string caption, float x, float y, float w, float h, Action action, Color? accent = null, StoryButtonStyle style = StoryButtonStyle.Primary, string sound = "UiClick")
        {
            var rect = Rect(caption, parent, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var finish = style == StoryButtonStyle.Secondary ? GameSkin.Finish.Steel :
                style == StoryButtonStyle.Inventory ? GameSkin.Finish.Arcane : GameSkin.Finish.Bronze;
            var label = Label(rect, caption, (1 - ButtonLabelWidth) / 2, .03f, ButtonLabelWidth, .94f, GameTypography.Action(Portrait), Paper);
            GameSkin.Control(button, finish, parent == scene ? 1.5f : 1.25f);
            if (accent.HasValue) label.color = accent.Value;
            label.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(() =>
            {
                if (!button.isActiveAndEnabled || !button.interactable) return;
                PlaySound(sound);
                action();
            });
            return button;
        }

        public void PlaySound(string name) => sounds.Play(name);
        public void PlayAbilitySound(CombatantId actor, AbilityId ability) => sounds.PlayAbility(actor, ability);
        public void SetAmbience(string name) => sounds.SetAmbience(name);
        public void PlayCrystalNote(int note) => sounds.PlayCrystalNote(note);
        public void ShakeScene() => StartCoroutine(ShakeTower(scene, null));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public Button MapHotspot(string caption, Vector2 anchor, Action action, bool visited = false, bool reward = false, string label = "")
        {
            var rect = Rect(caption, scene, anchor.x, anchor.y, 0, 0);
            rect.sizeDelta = Vector2.one * 44;
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            var diamond = Rect("Losango", rect, .5f, .5f, 0, 0);
            diamond.sizeDelta = Vector2.one * (string.IsNullOrEmpty(label) && !visited ? 12 : 17);
            diamond.localRotation = Quaternion.Euler(0, 0, 45);
            var marker = diamond.gameObject.AddComponent<Image>();
            marker.color = reward ? new Color32(137, 213, 233, 255) : visited ? new Color32(177, 174, 180, 255) : Gold;
            marker.raycastTarget = false;
            AddOutline(marker, new Vector2(2, -2));
            button.targetGraphic = marker;
            var legend = Label(rect, visited ? "✓" : label, 0, 0, 1, 1, 12, Ink);
            legend.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(() =>
            {
                if (!button.isActiveAndEnabled || !button.interactable) return;
                PlaySound("Inspect");
                action();
            });
            return button;
        }

#endif

        public void Hotspot(string caption, float x, float y, Action action, bool visited = false, bool reward = false, bool danger = false, string display = null, bool investigation = true)
        {
            var width = investigation ? .11f : display == null ? .16f : .11f;
            var button = Button(scene, investigation ? "" : display ?? caption, x, y, width, investigation ? .08f : .06f, action, Gold,
                investigation || visited ? StoryButtonStyle.Secondary : StoryButtonStyle.Primary, investigation ? "Inspect" : "UiClick");
            button.name = caption;
            if (Portrait)
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(x + .055f, y + .04f);
                rect.sizeDelta = new Vector2(44, 44);
                rect.anchoredPosition = Vector2.zero;
            }
            if (investigation)
            {
                if (visited) GameSkin.Control(button, GameSkin.Finish.Journal, 1.5f);
                var icon = Rect("InvestigationEye", button.transform, .16f, .16f, .68f, .68f).gameObject.AddComponent<Image>();
                icon.sprite = eyeIcon; icon.preserveAspect = true; icon.raycastTarget = false;
                if (visited) Label(button.transform, "✓", .70f, .48f, .28f, .48f, Portrait ? 10 : 14, Paper);
                if (reward || danger) Label(button.transform, danger ? "!" : "+", .08f, .49f, .25f, .48f, Portrait ? 11 : 14, Paper);
            }
            if (reward || danger)
                button.image.color = danger ? new Color32(155, 55, 48, 255) : new Color32(50, 110, 155, 255);
        }

        public Button RewardChoice(string caption, string description, Action action, int index, int count)
        {
            var button = Choice(caption, action, index, count, stacked: true, rowHeight: GameTypography.Large ? 68 : 58);
            var title = button.GetComponentInChildren<Text>();
            title.rectTransform.anchorMin = new Vector2(.04f, .51f);
            title.rectTransform.anchorMax = new Vector2(.96f, .97f);
            var detail = Label(button.transform, description, .04f, .05f, .92f, .46f, Portrait ? 14 : 15, Paper);
            detail.alignment = TextAnchor.MiddleCenter;
            var divider = Rect("ChoiceDivider", button.transform, .12f, .50f, .76f, 0);
            GameSkin.Rule(divider, 0, 1, 0, true);
            return button;
        }

        public Button ActionChoice(AbilityId ability, string caption, string effect, bool consumesTurn, Action action, int index, int count)
        {
            var button = Choice(caption, action, index, count, rowHeight: GameTypography.Large ? 64 : 56);
            GameSkin.Control(button, GameSkin.ForAbility(ability), 1.25f);
            if (count > 1 && count % 2 != 0 && index == count - 1)
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin += Vector2.right * .25f;
                rect.anchorMax += Vector2.right * .25f;
            }
            var title = button.GetComponentInChildren<Text>();
            title.rectTransform.anchorMin = new Vector2(.04f, .53f);
            title.rectTransform.anchorMax = new Vector2(.96f, .96f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = GameTypography.Size(13);
            title.resizeTextMaxSize = title.fontSize;
            var detail = Label(button.transform, effect, .04f, .27f, .92f, .28f, 13, Paper);
            detail.alignment = TextAnchor.MiddleCenter;
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = GameTypography.Size(11);
            detail.resizeTextMaxSize = detail.fontSize;
            var cost = Label(button.transform, consumesTurn ? "1 turno" : "Sem gastar turno",
                .04f, .04f, .92f, .26f, 12, Gold);
            cost.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        public void MazeMap(MazeLocation current, IReadOnlyList<(MazeLocation From, MazeLocation To)> passages)
        {
            var map = Rect("MazeMap", scene.parent, .06f, .07f, .88f, .86f);
            Frame(map, .8f);
            Panel(map, .012f, .012f, .976f, .976f, Ink);
            Canvas.ForceUpdateCanvases();

            var visited = new HashSet<MazeLocation> { current };
            foreach (var (from, to) in passages) { visited.Add(from); visited.Add(to); }
            var min = MazeJunctions[(int)current];
            var max = min;
            foreach (var junction in visited)
            {
                min = Vector2.Min(min, MazeJunctions[(int)junction]);
                max = Vector2.Max(max, MazeJunctions[(int)junction]);
            }
            var center = (min + max) / 2;
            var span = max - min;
            var scale = Mathf.Min(map.rect.width * .8f / Mathf.Max(span.x, 4), map.rect.height * .8f / Mathf.Max(span.y, 4));
            Vector2 Position(MazeLocation junction) => (MazeJunctions[(int)junction] - center) * scale;

            foreach (var (from, to) in passages)
            {
                var start = Position(from);
                var end = Position(to);
                MapStroke(map, "Passage", start, end, Paper);
                var direction = (end - start).normalized;
                var tip = Vector2.Lerp(start, end, .66f);
                var basePoint = tip - direction * 6;
                var wing = new Vector2(-direction.y, direction.x) * 4;
                MapStroke(map, "Direction", basePoint + wing, tip, Gold);
                MapStroke(map, "Direction", basePoint - wing, tip, Gold);
            }
            foreach (var junction in visited)
            {
                var active = junction == current;
                MapMark(map, active ? "CurrentLocation" : "VisitedLocation", Position(junction),
                    Vector2.one * (active ? 15 : 9), active ? Gold : Paper, 45);
                if (active) MapMark(map, "LocationCenter", Position(junction), Vector2.one * 5, Ink, 45);
            }
        }

        private static void MapStroke(RectTransform map, string name, Vector2 start, Vector2 end, Color color)
        {
            var delta = end - start;
            MapMark(map, name, (start + end) / 2, new Vector2(delta.magnitude, 2), color,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private static void MapMark(RectTransform map, string name, Vector2 position, Vector2 size, Color color, float rotation)
        {
            var mark = Rect(name, map, .5f, .5f, 0, 0);
            mark.anchoredPosition = position;
            mark.sizeDelta = size;
            mark.localEulerAngles = new Vector3(0, 0, rotation);
            var image = mark.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        public void ArenaAtmosphere(StoryArenaAtmosphere.Style style)
        {
            var layer = Rect("ArenaAtmosphere", scene, 0, 0, 1, 1);
            layer.gameObject.AddComponent<StoryArenaAtmosphere>().SetStyle(style);
        }

        public void SceneOverlay(Sprite sprite, string name)
        {
            var overlay = Rect(name, scene, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            overlay.sprite = sprite;
            overlay.preserveAspect = true;
            overlay.raycastTarget = false;
            sprite.texture.filterMode = FilterMode.Point;
        }

        public void ReplaceSceneArt(Sprite sprite)
        {
            sprite.texture.filterMode = FilterMode.Point;
            scene.GetComponent<Image>().sprite = sprite;
            currentSurface.Art = sprite;
        }

        public Image Actor(Sprite sprite, float x, float y, float height)
        {
            if (sprite == null) throw new ArgumentNullException(nameof(sprite));
            sprite.texture.filterMode = FilterMode.Point;
            var width = height * sprite.rect.width / sprite.rect.height;
            var rect = Rect("Actor", scene, x - width / 2, y, width, height);
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite;
            image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        public RawImage SpriteSection(Sprite sprite, Rect source, Rect placement)
        {
            var texture = sprite.texture;
            texture.filterMode = FilterMode.Point;
            var bounds = sprite.rect;
            var image = Rect("SpriteSection", scene, placement.x, placement.y, placement.width, placement.height)
                .gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.uvRect = new Rect(
                (bounds.x + source.x * bounds.width) / texture.width,
                (bounds.y + source.y * bounds.height) / texture.height,
                source.width * bounds.width / texture.width,
                source.height * bounds.height / texture.height);
            image.raycastTarget = false;
            return image;
        }

        public IEnumerator OpenDoubleDoor(Sprite wall, Sprite interior, Rect doorway, float duration = .65f)
        {
            var opening = SpriteSection(interior, new Rect(.25f, .30f, .50f, .55f), doorway);
            opening.color = new Color(.65f, .55f, .48f);
            var halfWidth = doorway.width / 2;
            var left = new Rect(doorway.x, doorway.y, halfWidth, doorway.height);
            var right = new Rect(doorway.center.x, doorway.y, halfWidth, doorway.height);
            var leftLeaf = SpriteSection(wall, left, left).rectTransform;
            var rightLeaf = SpriteSection(wall, right, right).rectTransform;
            for (var elapsed = 0f; ; elapsed += Time.unscaledDeltaTime)
            {
                var progress = duration <= 0 ? .90f : Mathf.SmoothStep(0, .90f, Mathf.Clamp01(elapsed / duration));
                leftLeaf.anchorMax = new Vector2(doorway.center.x - halfWidth * progress, doorway.yMax);
                rightLeaf.anchorMin = new Vector2(doorway.center.x + halfWidth * progress, doorway.yMin);
                if (elapsed >= duration) break;
                yield return null;
            }
        }

        public void TowerFloor(int number, IReadOnlyList<(Sprite art, bool reverse)> paintings, Action<int> turn)
        {
            var center = TowerRows[number - 1];
            var row = Rect($"TowerRow{number}", scene, .197f, center - .078f, .606f, .156f);
            row.gameObject.AddComponent<RectMask2D>();
            var images = towerPaintings[number - 1] = new Image[paintings.Count];
            for (var i = 0; i < paintings.Count; i++)
            {
                var (art, reverse) = paintings[i];
                var painting = images[i] = Rect("TowerPainting", row, 0, 0, 1, 1).gameObject.AddComponent<Image>();
                painting.sprite = art;
                painting.preserveAspect = true;
                painting.raycastTarget = false;
                art.texture.filterMode = FilterMode.Point;
                // Turn the diagonal across its vertical axis while keeping its frame upright.
                if (reverse) painting.rectTransform.localScale = new Vector3(-1, 1, 1);
                PositionTowerPainting(painting.rectTransform, i, paintings.Count);
            }
            if (turn == null) return;
            Button(scene, $"‹ {number}", .055f, center - .070f, .136f, .140f,
                () => turn(-1), accent: Gold, style: StoryButtonStyle.Secondary, sound: null).name = $"Andar {number} · Esquerda";
            Button(scene, $"{number} ›", .809f, center - .070f, .136f, .140f,
                () => turn(1), accent: Gold, style: StoryButtonStyle.Secondary, sound: null).name = $"Andar {number} · Direita";
        }

        public IEnumerator RotateTower(IReadOnlyList<int> shifts)
        {
            var moving = new List<(RectTransform painting, int start, int shift, int count)>();
            for (var i = 0; i < shifts.Count; i++)
            {
                var shift = shifts[i];
                if (shift == 0) continue;
                var row = towerPaintings[i];
                for (var j = 0; j < row.Length; j++)
                    moving.Add((row[j].rectTransform, j, shift, row.Length));
                var wrapped = row[shift > 0 ? row.Length - 1 : 0];
                var entering = Instantiate(wrapped, wrapped.transform.parent);
                entering.name = "TowerPaintingWrap";
                var start = shift > 0 ? -1 : row.Length;
                PositionTowerPainting(entering.rectTransform, start, row.Length);
                moving.Add((entering.rectTransform, start, shift, row.Length));
            }

            const float duration = .42f;
            for (var elapsed = 0f; ; elapsed += Time.unscaledDeltaTime)
            {
                var progress = Mathf.SmoothStep(0, 1, elapsed / duration);
                foreach (var (painting, start, shift, count) in moving)
                    PositionTowerPainting(painting, start + progress * shift, count);
                if (elapsed >= duration) yield break;
                yield return null;
            }
        }

        private static void PositionTowerPainting(RectTransform painting, float slot, int count)
        {
            painting.anchorMin = new Vector2((slot + .06f) / count, 0);
            painting.anchorMax = new Vector2((slot + .94f) / count, 1);
        }

        public void TowerPortal()
        {
            var portal = Rect("TowerPortal", scene, .23f, .085f, .54f, .885f);
            PortalShape(portal, 0, new Color32(143, 85, 174, 115));
            PortalShape(portal, .035f, new Color32(202, 115, 235, 120));
            PortalShape(portal, .064f, new Color32(34, 16, 57, 150));
            Effect("violet-glow", .50f, .525f, .72f, loop: true, heightScale: 1.15f);
        }

        private void PortalShape(RectTransform portal, float inset, Color color)
        {
            var shape = Rect("PortalLayer", portal, inset, inset, 1 - 2 * inset, 1 - 2 * inset);
            Panel(shape, .24f, 0, .52f, .07f, color);
            Panel(shape, .12f, .07f, .76f, .08f, color);
            Panel(shape, 0, .15f, 1, .70f, color);
            Panel(shape, .12f, .85f, .76f, .08f, color);
            Panel(shape, .24f, .93f, .52f, .07f, color);
        }

        public void TowerRumble()
        {
            Effect("shockwave", .50f, .525f, .95f);
            StartCoroutine(ShakeTower(scene, (RectTransform)scene.Find("TowerPortal")));
        }

        private static IEnumerator ShakeTower(RectTransform tower, RectTransform portal)
        {
            var origin = tower.anchoredPosition;
            for (var i = 0; i < 8; i++)
            {
                if (tower == null || !tower.gameObject.activeInHierarchy) yield break;
                tower.anchoredPosition = origin + Vector2.right * ((i % 2 == 0 ? 1 : -1) * (8 - i));
                if (portal != null) portal.localScale = new Vector3(.18f + .82f * i / 7, .45f + .55f * i / 7, 1);
                yield return new WaitForSecondsRealtime(.045f);
            }
            if (tower != null) tower.anchoredPosition = origin;
        }

        public void SetActorPose(Image actor, Sprite sprite)
        {
            if (actor == null || sprite == null) throw new ArgumentNullException();
            var rect = actor.rectTransform;
            var height = (rect.anchorMax.y - rect.anchorMin.y) * sprite.rect.height / actor.sprite.rect.height;
            var width = height * sprite.rect.width / sprite.rect.height;
            var center = (rect.anchorMin.x + rect.anchorMax.x) / 2;
            rect.anchorMin = new Vector2(center - width / 2, rect.anchorMin.y);
            rect.anchorMax = new Vector2(center + width / 2, rect.anchorMin.y + height);
            sprite.texture.filterMode = FilterMode.Point;
            actor.sprite = sprite;
        }

        public void ShowGain(string title, string detail)
        {
            var card = Rect("GainCard", scene, .5f, .975f, 0, 0);
            card.pivot = new Vector2(.5f, 1);
            card.sizeDelta = new Vector2(Mathf.Min(ViewSize.x - 28, Portrait ? 320 : 374), 1);
            Frame(card, 1.1f, GameSkin.Finish.Steel);
            var heading = Label(card, title, .045f, 1, .91f, 0, Portrait ? 17 : 19, Gold);
            var body = Label(card, detail, .045f, 1, .91f, 0, Portrait ? 16 : 18, Paper);
            heading.verticalOverflow = body.verticalOverflow = VerticalWrapMode.Overflow;
            Canvas.ForceUpdateCanvases();
            var titleHeight = Mathf.Ceil(heading.preferredHeight);
            var detailHeight = Mathf.Ceil(body.preferredHeight);
            heading.rectTransform.offsetMin = new Vector2(0, -8 - titleHeight);
            heading.rectTransform.offsetMax = new Vector2(0, -8);
            body.rectTransform.offsetMin = new Vector2(0, -11 - titleHeight - detailHeight);
            body.rectTransform.offsetMax = new Vector2(0, -11 - titleHeight);
            card.sizeDelta = new Vector2(card.sizeDelta.x, titleHeight + detailHeight + 20);
            Destroy(card.gameObject, 5);
        }

        public void Annotation(string message, float x, float y) => Label(scene, message, x, y, .9f-x, .1f, Portrait ? 12 : 20, Gold);
        public void SetContext(string message) => contextLabel.text = message;

        public void SetExplorationObjective(string message)
        {
            SetReadingMode(ReadingMode.Exploration, GameTypography.Large ? 82 : 70, GameSkin.Finish.Journal);
            SetContext(message);
        }

        private void SetReadingMode(ReadingMode mode, float height, GameSkin.Finish finish)
        {
            readingMode = mode;
            contextHeight = height;
            information.Find("ActionFrame").gameObject.SetActive(false);
            GameSkin.Plate(contextBar.GetComponent<Image>(), finish, 1.35f);
            ReflowChoices(choiceHeight);
        }

        public void BeginBattleHud()
        {
            scene.gameObject.AddComponent<RectMask2D>();
            if (!Portrait) contextTop -= 80 / ViewSize.y;
            SetReadingMode(ReadingMode.Battle, Portrait ? (GameTypography.Large ? 85 : 74) : 104, GameSkin.Finish.Steel);
            contextTextArea.gameObject.SetActive(false);
            battleStatus = Label(contextBar, "", .04f, .69f, .92f, .29f, Portrait ? 15 : 19, Gold);
            battleStatus.name = "TurnStatus";
            battleStatus.alignment = TextAnchor.MiddleCenter;
            var versus = Label(contextBar, "Vs.", .45f, .08f, .10f, .60f, Portrait ? 14 : 18, Gold);
            versus.alignment = TextAnchor.MiddleCenter;
        }

        public void SetBattleStatus(string text) => battleStatus.text = text.Replace("\n", " · ");

        public Text Health(bool hero, string name, int current, int maximum)
        {
            var box = Rect("Health_" + name, contextBar, hero ? .03f : .55f, .08f, .42f, .60f);
            Frame(box, 1.65f, hero ? GameSkin.Finish.Steel : GameSkin.Finish.Arcane);
            var title = Label(box, name, .04f, .43f, .92f, .55f, Portrait ? 14 : 17, Paper);
            title.name = "CombatantName";
            title.alignment = TextAnchor.MiddleCenter;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            const float trackX = .05f;
            const float trackY = .08f;
            const float trackHeight = .36f;
            var track = Rect("HealthTrack", box, trackX, trackY, 1 - 2 * trackX, trackHeight);
            var border = track.gameObject.AddComponent<Image>();
            border.color = Gold; border.raycastTarget = false;
            var interior = Rect("HealthInterior", track, 0, 0, 1, 1);
            interior.offsetMin = Vector2.one; interior.offsetMax = -Vector2.one;
            var background = interior.gameObject.AddComponent<Image>();
            background.color = Ink; background.raycastTarget = false;
            var fill = Rect("HealthFill", interior, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            var label = Label(track, "", .015f, 0, .97f, 1, Portrait ? 14 : 16, Color.white, bodyFont);
            label.name = "HealthValue";
            label.alignment = TextAnchor.MiddleCenter;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            AddOutline(label, new Vector2(1, -1));
            SetHealth(label, current, maximum);
            return label;
        }

        public void SetHealth(Text label, int current, int maximum)
        {
            label.text = $"HP {current}/{maximum}";
            var ratio = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
            var fill = (RectTransform)label.transform.parent.Find("HealthInterior/HealthFill");
            fill.anchorMax = new Vector2(ratio, 1);
            fill.GetComponent<Image>().color = ratio <= .25f ? new Color32(166, 58, 48, 255) : new Color32(84, 135, 62, 255);
        }

        public IEnumerator Hit(Image actor, Sprite hurt, Sprite recovery, int lostHealth, bool critical,
            (Image actor, Sprite hurt)[] companions = null)
        {
            var previousColor = actor.color;
            SetActorPose(actor, hurt);
            actor.color = HitTint;
            var resting = companions == null ? null : new (Image actor, Sprite sprite, Color color)[companions.Length];
            if (companions != null)
                for (var i = 0; i < companions.Length; i++)
                {
                    var (part, pose) = companions[i];
                    resting[i] = (part, part.sprite, part.color);
                    SetActorPose(part, pose);
                    part.color = HitTint;
                }
            var head = actor.rectTransform;
            var x = Mathf.Clamp((head.anchorMin.x + head.anchorMax.x) / 2 - .22f, .02f, .54f);
            var y = Mathf.Min(1 - .16f, head.anchorMax.y + .018f);
            var label = Label(scene, (critical ? "Crítico! " : "") + $"−{lostHealth} HP", x, y, .44f, .09f, Portrait ? 17 : 24, DamageRed, bodyFont);
            label.name = "DamageFeedback";
            label.alignment = TextAnchor.MiddleCenter;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            AddOutline(label, new Vector2(1.5f, -1.5f));
            var origin = head.anchoredPosition;
            var elapsed = 0f;
            var recovering = false;
            const float duration = .42f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                label.rectTransform.anchoredPosition = origin + Vector2.up * (12f * Mathf.Clamp01(elapsed / duration));
                if (elapsed >= .22f && !recovering)
                {
                    recovering = true;
                    actor.color = previousColor;
                    SetActorPose(actor, recovery);
                    if (resting != null)
                        foreach (var (part, sprite, color) in resting)
                        {
                            SetActorPose(part, sprite);
                            part.color = color;
                        }
                }
            }
            label.gameObject.SetActive(false);
            Destroy(label.gameObject);
        }

        public void Effect(string name, float x, float y, float width, bool loop = false, float delay = 0, float heightScale = 1, Color? tint = null)
        {
            if (!effects.TryGetValue(name, out var clip)) return;
            var height = width * clip.height / clip.width * heightScale;
            var rect = Rect(name, scene, x - width * clip.pivotX / clip.width,
                y - height * (1 - (float)clip.pivotY / clip.height), width, height);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = clip.texture;
            image.color = tint ?? Color.white;
            image.raycastTarget = false;
            StartCoroutine(AnimateEffect(image, clip, loop, delay));
        }

        public void Effect(string name, Image target, float width)
        {
            var rect = target.rectTransform;
            Effect(name, (rect.anchorMin.x + rect.anchorMax.x) / 2,
                Mathf.Lerp(rect.anchorMin.y, rect.anchorMax.y, .35f), width);
        }

        private static IEnumerator AnimateEffect(RawImage image, EffectClip clip, bool loop, float delay)
        {
            image.enabled = false;
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            if (image == null || !image.gameObject.activeInHierarchy) yield break;
            var frameWidth = (float)clip.width / clip.texture.width;
            var frameHeight = (float)clip.height / clip.texture.height;
            image.enabled = true;
            do
            {
                for (var i = 0; i < clip.frameSeconds.Length; i++)
                {
                    if (image == null || !image.gameObject.activeInHierarchy) yield break;
                    image.uvRect = new Rect(i % 8 * frameWidth, 1 - (i / 8 + 1) * frameHeight, frameWidth, frameHeight);
                    yield return new WaitForSecondsRealtime(clip.frameSeconds[i]);
                }
            } while (loop);
            if (image != null) Destroy(image.gameObject);
        }

        public IEnumerator Lunge(Image actor, Image target)
        {
            if (actor == null || target == null) return null;
            var rect = actor.rectTransform;
            var destination = target.rectTransform;
            var delta = (destination.anchorMin + destination.anchorMax - rect.anchorMin - rect.anchorMax) / 2f;
            var reach = Vector2.Scale(delta * .7f, scene.rect.size);
            return Lunge(actor, reach, .32f);
        }

        public IEnumerator Lunge(Image actor, Vector2 offset, float duration)
        {
            if (actor == null) yield break;
            var rect = actor.rectTransform;
            var origin = rect.anchoredPosition;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (rect == null || !rect.gameObject.activeInHierarchy) yield break;
                var travel = 1 - Mathf.Abs(2 * elapsed / duration - 1);
                rect.anchoredPosition = origin + offset * Mathf.SmoothStep(0, 1, travel);
                yield return null;
            }
            if (rect != null && rect.gameObject.activeInHierarchy) rect.anchoredPosition = origin;
        }

        public Coroutine MoveActor(Graphic actor, Vector2 offset, float duration, bool falling = false, bool hideAtEnd = false,
            Action onArrival = null, float endScale = 1f) =>
            StartCoroutine(AnimateActor(actor.rectTransform, offset, duration, falling, hideAtEnd, onArrival, endScale));

        private static IEnumerator AnimateActor(RectTransform actor, Vector2 offset, float duration, bool falling, bool hideAtEnd,
            Action onArrival, float endScale)
        {
            var initialMin = actor.anchorMin;
            var initialMax = actor.anchorMax;
            var feet = new Vector2((initialMin.x + initialMax.x) / 2, initialMin.y);
            var start = Time.unscaledTime;
            while (actor != null && actor.gameObject.activeInHierarchy)
            {
                var progress = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                var travel = falling ? progress * progress : Mathf.SmoothStep(0, 1, progress);
                var position = feet + offset * travel;
                var scale = Mathf.Lerp(1, endScale, travel);
                actor.anchorMin = position + (initialMin - feet) * scale;
                actor.anchorMax = position + (initialMax - feet) * scale;
                if (progress >= 1)
                {
                    if (hideAtEnd) actor.gameObject.SetActive(false);
                    onArrival?.Invoke();
                    yield break;
                }
                yield return null;
            }
        }

        public void StatueGlow(float x, float y)
        {
            var glow = Rect("StatueGlow", scene, x - .007f, y - .007f, .014f, .014f).gameObject.AddComponent<Image>();
            glow.color = new Color32(255, 185, 86, 220); glow.raycastTarget = false;
            StartCoroutine(PulseGlow(glow));
        }

        private IEnumerator PulseGlow(Image glow)
        {
            while (glow != null && glow.gameObject.activeInHierarchy)
            {
                var color = glow.color;
                color.a = .45f + .4f * (1 + Mathf.Sin(Time.unscaledTime * 4)) / 2;
                glow.color = color;
                yield return null;
            }
        }

        public Text SceneTitle(string message, float y = .38f)
        {
            var title = Label(scene, message, .08f, y, .84f, .25f, Portrait ? 26 : 44, Gold);
            title.font = titleFont; title.alignment = TextAnchor.MiddleCenter;
            return title;
        }

        public Image FinaleOverlay(Color color, bool fullScreen = false)
        {
            var image = Rect("FinaleOverlay", fullScreen ? surface : scene, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(Transform parent, string message, float x, float y, float w, float h, int size, Color color, Font selectedFont = null)
        {
            var rect = Rect("Text", parent, x, y, w, h);
            var text = rect.gameObject.AddComponent<Text>(); text.font = selectedFont ?? bodyFont; text.text = message;
            text.fontSize = GameTypography.Size(size); text.color = color; text.supportRichText = false; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Text ReadingText(RectTransform parent, string message, float x, float y, float w, float h, int size)
        {
            var viewport = Rect("ReadingArea", parent, x, y, w, h);
            var text = Label(viewport, message, 0, 1, .94f, 0, size, Paper);
            text.alignment = TextAnchor.UpperLeft;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.pivot = new Vector2(.5f, 1);
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            EnableScrolling(viewport, text.rectTransform);
            return text;
        }

        private ScrollRect EnableScrolling(RectTransform viewport, RectTransform content)
        {
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            scroll.content = content;
            var track = Rect("ScrollTrack", viewport, .97f, 0, .03f, 1);
            track.gameObject.AddComponent<Image>().color = new Color32(75, 66, 64, 255);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            var trackArea = Rect("ScrollHandleArea", track, .15f, 0, .70f, 1);
            var handle = Rect("ScrollHandle", trackArea, 0, 0, 1, 1);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Gold;
            scrollbar.handleRect = handle; scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        private static void AddOutline(Graphic text, Vector2 distance)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = distance;
        }

        private static void Frame(RectTransform rect, float scale, GameSkin.Finish finish = GameSkin.Finish.Journal)
        {
            var image = rect.gameObject.AddComponent<Image>();
            GameSkin.Plate(image, finish, scale);
            image.raycastTarget = false;
        }

        private void Backdrop()
        {
            var background = Rect("Backdrop", surface, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            GameSkin.Backdrop(background);
        }

        private static void Panel(Transform parent, float x, float y, float w, float h, Color color)
        {
            var image = Rect("Panel", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(x, y); rect.anchorMax = new Vector2(x + w, y + h);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}

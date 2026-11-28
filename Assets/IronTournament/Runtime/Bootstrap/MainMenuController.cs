using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IronTournament.Presentation;

namespace IronTournament.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private enum Topic
        {
            None,
            Rules,
            Objective,
            Challenges
        }

        [SerializeField] private Button startButton;
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button objectiveButton;
        [SerializeField] private Button challengesButton;
        [SerializeField] private Text briefingHeading;
        [SerializeField] private Text briefingText;
        [SerializeField] private string gameplayScene = "Battle";

        private bool isLoading;
        private RectTransform canvas;
        private Vector2 lastSize;
        private Button textSizeButton;
        private Topic currentTopic;

        private void Awake()
        {
            briefingHeading ??= briefingText != null
                ? briefingText.transform.parent.Find("BriefingHeading")?.GetComponent<Text>()
                : null;

            if (startButton != null && rulesButton != null && objectiveButton != null && challengesButton != null &&
                briefingHeading != null && briefingText != null)
            {
                canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
                textSizeButton = Instantiate(rulesButton, rulesButton.transform.parent);
                textSizeButton.name = "TextSize";
                textSizeButton.onClick = new Button.ButtonClickedEvent();
                textSizeButton.onClick.AddListener(() => { GameTypography.Toggle(); Layout(); });
                GameSkin.Backdrop(canvas.Find("Background").GetComponent<Image>());
                var briefing = canvas.Find("BriefingPanel");
                GameSkin.Plate(briefing.GetComponent<Image>(), GameSkin.Finish.Journal, .9f);
                GameSkin.Rule(briefing, .08f, .92f, 66, true);
                Layout();
                ShowBriefing(Topic.None, "PRONTO PARA A ARENA",
                    "Consulte regras, objetivo e desafios. Depois, inicie a campanha contra o Goblin.");
                return;
            }

            Debug.LogError($"Main menu controls unavailable: start={startButton != null}, rules={rulesButton != null}, " +
                $"objective={objectiveButton != null}, challenges={challengesButton != null}, " +
                $"heading={briefingHeading != null}, briefing={briefingText != null}.", this);
            enabled = false;
        }

        private void LateUpdate()
        {
            GameTypography.NavigateWithTab(canvas);
            if (canvas != null && canvas.rect.size != lastSize) Layout();
        }

        private void Layout()
        {
            var portrait = Screen.height > Screen.width;
            canvas.GetComponent<CanvasScaler>().referenceResolution = portrait ? new Vector2(360, 640) : new Vector2(1280, 720);
            lastSize = canvas.rect.size;
            var x = portrait ? .045f : .20f;
            var w = 1 - 2 * x;
            var title = canvas.Find("Title").GetComponent<Text>();
            title.font = GameTypography.Logo ?? GameTypography.Readable;
            title.fontSize = GameTypography.Size(portrait ? 28 : 42);
            title.color = GameSkin.Parchment;
            Place(title.transform, x, .84f, w, .12f);
            var subtitle = canvas.Find("Subtitle").GetComponent<Text>();
            GameTypography.Apply(subtitle, portrait ? 17 : 20);
            subtitle.color = GameSkin.Brass;
            Place(subtitle.transform, x, .765f, w, .07f);
            Place(canvas.Find("BriefingPanel"), x, .27f, w, .37f);
            GameTypography.Apply(briefingHeading, portrait ? 18 : 22);
            briefingHeading.color = GameSkin.Brass;
            Place(briefingHeading.transform, x + .04f, .545f, w - .08f, .078f);
            GameTypography.Apply(briefingText, GameTypography.Body(portrait));
            briefingText.color = GameSkin.Parchment;
            Place(briefingText.transform, x + .045f, .29f, w - .09f, .235f);
            var topics = new[] { rulesButton, objectiveButton, challengesButton };
            for (var i = 0; i < topics.Length; i++)
            {
                var text = topics[i].GetComponent<Text>();
                GameTypography.Apply(text, GameTypography.Action(portrait));
                GameSkin.Control(topics[i], (int)currentTopic == i + 1 ? GameSkin.Finish.Selected : GameSkin.Finish.Steel, 1.22f);
                Place(topics[i].transform, x + i * (w / 3), .657f, w / 3 - .006f, .09f);
            }
            GameTypography.Apply(startButton.GetComponentInChildren<Text>(), GameTypography.Action(portrait));
            GameSkin.Control(startButton, GameSkin.Finish.Bronze, 1.12f);
            Place(startButton.transform, x, .145f, w, .092f);
            var textSize = textSizeButton.GetComponent<Text>();
            GameTypography.Apply(textSize, GameTypography.Action(portrait));
            GameSkin.Control(textSizeButton, GameSkin.Finish.Steel, 1.22f);
            textSize.text = GameTypography.SizeControlLabel;
            Place(textSizeButton.transform, x, .045f, w, .080f);
        }

        private static void Place(Transform target, float x, float y, float width, float height)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + width, y + height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void OnEnable()
        {
            if (startButton != null) startButton.onClick.AddListener(StartCampaign);
            if (rulesButton != null) rulesButton.onClick.AddListener(ShowRules);
            if (objectiveButton != null) objectiveButton.onClick.AddListener(ShowObjective);
            if (challengesButton != null) challengesButton.onClick.AddListener(ShowChallenges);
        }

        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartCampaign);
            if (rulesButton != null) rulesButton.onClick.RemoveListener(ShowRules);
            if (objectiveButton != null) objectiveButton.onClick.RemoveListener(ShowObjective);
            if (challengesButton != null) challengesButton.onClick.RemoveListener(ShowChallenges);
        }

        private void ShowRules()
        {
            ShowBriefing(Topic.Rules, "REGRAS DA ARENA",
                "Em cada turno, escolha Atacar ou Defender. O inimigo responde após sua ação. Ao vencer, escolha um saque.");
        }

        private void ShowObjective()
        {
            ShowBriefing(Topic.Objective, "OBJETIVO DA CAMPANHA",
                "Derrote Goblin, Esqueleto, Cavaleiro, Lobisomem, Vampiro, Necromante e, por fim, o Rei Demônio.");
        }

        private void ShowChallenges()
        {
            ShowBriefing(Topic.Challenges, "DESAFIOS",
                "Os atributos inimigos variam por encontro. Vampiro, Necromante e Rei Demônio entram em fúria quando estão feridos.");
        }

        private void ShowBriefing(Topic topic, string heading, string message)
        {
            briefingHeading.supportRichText = briefingText.supportRichText = false;
            briefingHeading.text = heading;
            briefingText.text = message;
            currentTopic = topic;
            GameSkin.Control(rulesButton, topic == Topic.Rules ? GameSkin.Finish.Selected : GameSkin.Finish.Steel, 1.22f);
            GameSkin.Control(objectiveButton, topic == Topic.Objective ? GameSkin.Finish.Selected : GameSkin.Finish.Steel, 1.22f);
            GameSkin.Control(challengesButton, topic == Topic.Challenges ? GameSkin.Finish.Selected : GameSkin.Finish.Steel, 1.22f);
        }

        public void StartCampaign()
        {
            if (isLoading) return;
            if (string.IsNullOrWhiteSpace(gameplayScene) || !Application.CanStreamedLevelBeLoaded(gameplayScene))
            {
                Debug.LogError("Main menu gameplay scene is not available in the build.", this);
                return;
            }

            isLoading = true;
            startButton.interactable = false;
            SceneManager.LoadScene(gameplayScene, LoadSceneMode.Single);
        }
    }
}

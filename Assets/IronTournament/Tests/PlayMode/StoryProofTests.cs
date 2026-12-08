#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using IronTournament.Bootstrap;
using IronTournament.Content;
using IronTournament.Core;
using IronTournament.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace IronTournament.Presentation.Tests
{
    public sealed class StoryProofTests
    {
        [Serializable] private sealed class SavedEnvelope { public int revision; public string payload; public string checksum; }
        private const string Prefix="iron.story.tests";
        private StoryProofController controller;
        private StoryView view;
        private RectTransform DialogueBox => view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "PortraitDialogue");

        private void AssertDialogueDoesNotCoverButtons()
        {
            Canvas.ForceUpdateCanvases();
            var boxCorners = new Vector3[4]; DialogueBox.GetWorldCorners(boxCorners);
            foreach (var button in view.GetComponentsInChildren<Button>())
            {
                var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.That(corners[0].x < boxCorners[2].x && corners[2].x > boxCorners[0].x &&
                    corners[0].y < boxCorners[2].y && corners[2].y > boxCorners[0].y, Is.False);
            }
        }

        private void AssertButtonsDoNotOverlap()
        {
            Canvas.ForceUpdateCanvases();
            var buttons = view.GetComponentsInChildren<Button>();
            for (var i = 0; i < buttons.Length; i++)
            for (var j = i + 1; j < buttons.Length; j++)
            {
                var first = new Vector3[4]; var second = new Vector3[4];
                ((RectTransform)buttons[i].transform).GetWorldCorners(first);
                ((RectTransform)buttons[j].transform).GetWorldCorners(second);
                Assert.That(first[0].x < second[2].x && first[2].x > second[0].x &&
                    first[0].y < second[2].y && first[2].y > second[0].y, Is.False,
                    buttons[i].name + " / " + buttons[j].name);
            }
        }

        private IEnumerator Load()
        {
            PlayerPrefs.DeleteKey(Prefix+".a"); PlayerPrefs.DeleteKey(Prefix+".b");
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> configure = (loaded, mode) =>
            {
                if (loaded.path != "Assets/Scenes/StoryProof.unity") return;
                controller = loaded.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<StoryProofController>()).Single();
                controller.SavePrefix = Prefix;
            };
            SceneManager.sceneLoaded += configure;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/StoryProof.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            SceneManager.sceneLoaded -= configure;
            Assert.That(controller, Is.Not.Null);
            view=UnityEngine.Object.FindAnyObjectByType<StoryView>();
        }
        private void Click(string caption)
        {
            while (view.AdvanceText()) { }
            var button = view.GetComponentsInChildren<Button>().SingleOrDefault(x => x.name == caption);
            Assert.That(button, Is.Not.Null, caption);
            Assert.That(button.interactable,Is.True); button.onClick.Invoke();
        }

        private string GainText()
        {
            var card = view.SceneArea.Find("GainCard");
            Assert.That(card, Is.Not.Null);
            Assert.That(card.GetComponentsInChildren<Graphic>().Any(graphic => graphic.raycastTarget), Is.False);
            return string.Join("\n", card.GetComponentsInChildren<Text>().Select(label => label.text));
        }

        [UnityTest]
        public IEnumerator StoryHomeLoadsTheMainThemeInALoopedAudioSource()
        {
            yield return Load();
            var clip = Resources.Load<AudioClip>("StoryAudio/MainTheme");
            Assert.That(clip, Is.Not.Null);
            var deadline = Time.realtimeSinceStartup + 5f;
            AudioSource music;
            do
            {
                music = view.GetComponents<AudioSource>().SingleOrDefault(source => source.clip == clip);
                if (music != null) break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.That(music, Is.Not.Null);
            Assert.That(music.loop, Is.True);
        }

        [UnityTest]
        public IEnumerator DevelopmentScenariosBuildValidCheckpointsForEveryScene()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(type, true);
            var sceneList = ((StoryPage Page, string Label)[])type.GetField("Scenes", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            Assert.That(sceneList.Select(scene => scene.Page), Is.EquivalentTo(Enum.GetValues(typeof(StoryPage))));
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var items = (bool[])type.GetField("Items", instance).GetValue(settings);
            var rewards = (int[])type.GetField("Rewards", instance).GetValue(settings);
            foreach (var hero in new[] { CombatantId.Warrior, CombatantId.Mage })
            foreach (var (page, _) in sceneList)
            foreach (var configured in new[] { false, true })
            {
                Array.Fill(items, configured);
                Array.Fill(rewards, configured ? 1 : 0);
                type.GetField("InjuredChild", instance).SetValue(settings, configured);
                type.GetField("Health", instance).SetValue(settings, configured ? 25 : 100);
                type.GetField("Hero", instance).SetValue(settings, hero);
                type.GetField("Page", instance).SetValue(settings, page);
                type.GetField("PrisonRoute", instance).SetValue(settings, !configured);
                var count = (int)type.GetProperty("Variants", instance).GetValue(settings);
                for (var variant = 0; variant < count; variant++)
                {
                    type.GetField("Variant", instance).SetValue(settings, variant);
                    try
                    {
                        var run = (StoryRun)type.GetMethod("Build", instance).Invoke(settings, new object[] { content });
                        Assert.That(run.page, Is.EqualTo(page));
                        run.Validate();
                        Assert.That(typeof(StoryProofController).GetMethod("ValidSave", instance).Invoke(controller, new object[] { run }), Is.True);
                        if (!configured && (variant == 0 || page == StoryPage.FinaleBattle))
                        {
                            var controllerType = typeof(StoryProofController);
                            controllerType.GetField("run", instance).SetValue(controller, run);
                            controllerType.GetField("battle", instance).SetValue(controller, null);
                            controllerType.GetField("atHome", instance).SetValue(controller, false);
                            controllerType.GetField("developmentRun", instance).SetValue(controller, true);
                            controller.Render();
                            Assert.That(controller.Run.page, Is.EqualTo(page), $"{hero} · {page}");
                            Assert.That(view.GetComponentsInChildren<Button>(), Is.Not.Empty, $"{hero} · {page}");
                            if (controller.ActiveBattle is { State: { IsOver: false } })
                            {
                                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.Contain("_combat_"), $"{hero} · {page}");
                                var actors = view.SceneArea.Cast<Transform>().Where(child => child.name == "Actor").Cast<RectTransform>().ToArray();
                                Assert.That(actors[1].anchorMin.y, Is.GreaterThan(actors[0].anchorMin.y + .15f), $"{hero} · {page}");
                                var opponents = controller.ActiveBattle.State.Opponents;
                                for (var index = 0; index < opponents.Count; index++)
                                {
                                    var actor = actors[index + 1];
                                    var id = opponents[index].Id;
                                    Assert.That(actor.anchorMin.x, Is.GreaterThanOrEqualTo(0), $"{hero} · {id}");
                                    Assert.That(actor.anchorMax.x, Is.LessThanOrEqualTo(1), $"{hero} · {id}");
                                    Assert.That(actor.anchorMax.y, Is.LessThanOrEqualTo(1), $"{hero} · {id}");
                                    if (id == CombatantId.TreasureGuardian)
                                    {
                                        Assert.That((actor.anchorMax.y - actor.anchorMin.y) / .34f, Is.EqualTo(1.4f).Within(.01f));
                                        var image = actor.GetComponent<Image>();
                                        var idle = image.sprite;
                                        view.SetActorPose(image, content.Art(id).attack[1]);
                                        Assert.That(actor.anchorMax.x, Is.LessThanOrEqualTo(1));
                                        Assert.That(actor.anchorMax.y + 4f / view.SceneArea.rect.height, Is.LessThanOrEqualTo(1));
                                        view.SetActorPose(image, idle);
                                    }
                                }
                            }
                        }
                    }
                    catch (TargetInvocationException error)
                    {
                        Assert.Fail($"{hero} · {page} · variante {variant} · itens {configured}: {error.InnerException}");
                    }
                    if (!configured && page == StoryPage.DevourerAfter)
                        yield return new WaitForSecondsRealtime(1.2f);
                    else if (!configured && (variant == 0 || page == StoryPage.FinaleBattle)) yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator SecondCampaignDevelopmentCheckpointsCoverBothRoutes()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(type, true);
            var areas = ((string Label, (StoryPage Page, ShadowDepthsStage Shadow, string Label)[] Scenes)[])
                type.GetField("SecondAreas", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var items = (bool[])type.GetField("Items", instance).GetValue(settings);
            type.GetField("SecondCampaign", instance).SetValue(settings, true);
            foreach (var hero in new[] { CombatantId.Warrior, CombatantId.Mage })
            foreach (var history in new[] { 0, 1, 2 })
            foreach (var (page, shadow, label) in areas.SelectMany(area => area.Scenes))
            {
                Array.Fill(items, history == 1);
                type.GetField("Hero", instance).SetValue(settings, hero);
                type.GetField("VillageHistory", instance).SetValue(settings, history);
                type.GetField("Page", instance).SetValue(settings, page);
                type.GetField("ShadowStage", instance).SetValue(settings, shadow);
                var count = (int)type.GetProperty("Variants", instance).GetValue(settings);
                for (var variant = 0; variant < count; variant++)
                {
                    type.GetField("Variant", instance).SetValue(settings, variant);
                    try
                    {
                        var run = (StoryRun)type.GetMethod("Build", instance).Invoke(settings, new object[] { content });
                        Assert.That(run.secondCampaign, Is.True);
                        Assert.That(run.page, Is.EqualTo(page), label);
                        Assert.That(run.shadowDepths, Is.EqualTo(shadow), label);
                        run.Validate();
                        Assert.That(typeof(StoryProofController).GetMethod("ValidSave", instance).Invoke(controller, new object[] { run }), Is.True, label);
                    }
                    catch (TargetInvocationException error)
                    {
                        Assert.Fail($"{hero} · {label} · histórico {history} · variante {variant}: {error.InnerException}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator DevelopmentSwitchesCampaignsAndLaunchesKrakenAndPrimordialVampire()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 251);
            var original = new[] { PlayerPrefs.GetString(Prefix + ".a"), PlayerPrefs.GetString(Prefix + ".b") };
            typeof(StoryProofController).GetMethod("Home", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);

            void SelectRow(string label)
            {
                while (view.GetComponentsInChildren<Button>().All(button => button.name != label))
                    Click("Próxima");
                Click(label);
            }

            Click("Desenvolvimento");
            Click("Campanha 1 · Trocar campanha");
            SelectRow("Profundezas Sombrias e Kraken");
            SelectRow("Caverna dos cristais");
            Click("Iniciar teste");
            Assert.That(controller.Run.shadowDepths, Is.EqualTo(ShadowDepthsStage.Cavern));
            Click("Cristal 5"); Click("Recolher Sino de bronze");
            Assert.That(controller.Run.shadowDepths, Is.EqualTo(ShadowDepthsStage.Collapse));

            Click("Configurar teste");
            SelectRow("Combate · Kraken de Cristal");
            Click("Iniciar teste");
            Assert.That(controller.Run.HasShadowCrystal(4), Is.True);
            Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.CrystalKraken));

            Click("Configurar teste");
            Click("Cenas");
            Click("Todas as áreas");
            SelectRow("Biblioteca Viva e Vampiro Primordial");
            SelectRow("Combate · Vampiro Primordial");
            Click("Iniciar teste");
            Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.PrimordialVampire));
            Assert.That(PlayerPrefs.GetString(Prefix + ".a"), Is.EqualTo(original[0]));
            Assert.That(PlayerPrefs.GetString(Prefix + ".b"), Is.EqualTo(original[1]));
        }

        [UnityTest]
        public IEnumerator StoryTransitionsKeepNavigationResponsiveAndClearOnRedraw()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 19);
            yield return AdvanceTo(StoryPage.Arrival);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            Image Transition() => view.GetComponentsInChildren<Image>().SingleOrDefault(image => image.name == "StoryTransition");

            Click("Entrar na vila");
            var arrival = Transition();
            Assert.That(arrival.sprite, Is.EqualTo(content.distantVillage));
            Assert.That(arrival.raycastTarget, Is.False);
            Click("Casa 1");
            Assert.That(arrival.gameObject.activeSelf, Is.False);
            Assert.That(Transition().sprite, Is.EqualTo(content.village));
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.House));
            controller.Render();
            Assert.That(Transition(), Is.Null);

            Click("Inventário");
            Assert.That(Transition().sprite, Is.Null);
            Assert.That(Transition().color.a, Is.Positive);
            Click("Voltar");
            var previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                var deadline = Time.realtimeSinceStartup + 2;
                while (Transition() != null && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(Transition(), Is.Null);
            }
            finally { Time.timeScale = previousScale; }
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.House));
        }

        [UnityTest]
        public IEnumerator TowerShowsThePaintingsAndResumesAtTheOpenPortal()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var settingsType = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(settingsType, true);
            settingsType.GetField("Page", instance).SetValue(settings, StoryPage.TreasureFinished);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var start = (StoryRun)settingsType.GetMethod("Build", instance).Invoke(settings, new object[] { content });
            var store = new StorySaveStore(Prefix);
            Assert.That(store.Save(start), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            Click("Entrar na torre");
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.towerArch));
            Click("Olhar para cima");
            var run = controller.Run;
            Assert.That(run.page, Is.EqualTo(StoryPage.TowerPuzzle));
            Assert.That(store.TryLoad(out var saved), Is.True);
            Assert.That(saved.towerLayout, Is.EqualTo(run.towerLayout));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.towerWall));
            Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Count(image => image.name == "TowerPainting" && image.sprite != null), Is.EqualTo(15));
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>().Length, Is.EqualTo(10));
            AssertButtonsDoNotOverlap();
            var diagonals = view.SceneArea.GetComponentsInChildren<Image>().Where(image => image.sprite == content.towerDiagonal).ToArray();
            Assert.That(diagonals.Length, Is.EqualTo(4));
            Assert.That(diagonals.Count(image => image.transform.localScale.x < 0), Is.EqualTo(2));
            Assert.That(view.GetComponents<AudioSource>().Any(source => source.loop && source.clip != null &&
                source.clip.name == "DungeonAmbience"), Is.False);

            var initial = run.towerLayout;
            run.TurnTowerFloor(2, 1);
            controller.Render();
            Click("Reiniciar puzzle");
            Assert.That(run.towerLayout, Is.EqualTo(initial));
            Assert.That(store.TryLoad(out saved), Is.True);
            Assert.That(saved.towerLayout, Is.EqualTo(initial));

            // The first floor's right turn sets rotations [1, 0, 0, 2, 0].
            run.towerLayout = 1 + 2 * 27;
            Assert.That(store.Save(run), Is.True);
            Click("Menu");
            Click("Continuar");
            var tower = view.SceneArea;
            Click("Andar 1 · Esquerda");
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.TowerPortal));
            Assert.That(view.SceneArea, Is.SameAs(tower));
            Assert.That(tower.GetComponentsInChildren<Button>().All(button => !button.interactable), Is.True);
            yield return null;
            Assert.That(tower.Find("TowerRow1/TowerPaintingWrap"), Is.Not.Null);
            Assert.That(tower.Find("TowerRow2/TowerPaintingWrap"), Is.Null);
            Assert.That(tower.Find("TowerRow3/TowerPaintingWrap"), Is.Null);
            Assert.That(tower.Find("TowerRow4/TowerPaintingWrap"), Is.Not.Null);
            Assert.That(tower.Find("TowerRow5/TowerPaintingWrap"), Is.Null);
            var deadline = Time.realtimeSinceStartup + 3;
            while (view.SceneArea == tower && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(view.SceneArea, Is.Not.SameAs(tower));
            Assert.That(view.SceneArea.Find("violet-glow"), Is.Not.Null);
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>(), Is.Empty);
            var solvedPaintings = new[]
            {
                new[] { content.towerStar, content.towerHorizontal, content.towerStar },
                new[] { content.towerDiagonal, content.towerLion, content.towerDiagonal },
                new[] { content.towerVertical, content.towerLamb, content.towerVertical },
                new[] { content.towerDiagonal, content.towerEagle, content.towerDiagonal },
                new[] { content.towerStar, content.towerHorizontal, content.towerStar }
            };
            for (var floor = 0; floor < solvedPaintings.Length; floor++)
            {
                var row = view.SceneArea.Find($"TowerRow{floor + 1}").GetComponentsInChildren<Image>();
                Assert.That(row.Select(image => image.sprite), Is.EqualTo(solvedPaintings[floor]));
                Assert.That(row.Select(image => image.transform.localScale.x < 0),
                    Is.EqualTo(new[] { floor == 1, false, floor == 3 }));
            }
            Click("Menu");
            Click("Continuar");
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.TowerPortal));
            Assert.That(view.SceneArea.Find("violet-glow"), Is.Not.Null);
            Click("Continuar");
            var fade = view.GetComponentsInChildren<Image>().Single(image => image.name == "FinaleOverlay");
            var surface = fade.transform.parent;
            var hand = view.SceneArea.GetComponentsInChildren<Image>().Single(image => image.sprite == content.towerPortalHand);
            var initialHandHeight = hand.rectTransform.anchorMax.y;
            Assert.That(fade.color.a, Is.Zero);
            Assert.That(surface.parent, Is.EqualTo(view.transform));
            Assert.That(fade.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(fade.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(fade.transform.GetSiblingIndex(), Is.EqualTo(surface.childCount - 1));
            Assert.That(surface.GetComponentsInChildren<Button>().All(button => !button.interactable), Is.True);
            deadline = Time.realtimeSinceStartup + 4;
            while (fade.color.a < 1 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(fade.color, Is.EqualTo(Color.black));
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.TowerPortal));
            var blackoutHandHeight = hand.rectTransform.anchorMax.y;
            Assert.That(blackoutHandHeight, Is.GreaterThan(initialHandHeight));
            yield return null;
            Assert.That(hand.rectTransform.anchorMax.y, Is.GreaterThan(blackoutHandHeight));
            while (controller.Run.page == StoryPage.TowerPortal && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.PassageIntro));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.passageFrontal));
            Assert.That(view.transform.Find("StoryTransition").GetComponent<Image>().color.a, Is.GreaterThan(.9f));
            Assert.That(store.TryLoad(out saved), Is.True);
            Assert.That(saved.page, Is.EqualTo(StoryPage.PassageIntro));
        }

        [UnityTest]
        public IEnumerator DeathDenIntroducesEachOpponentBeforeItsArena()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var settingsType = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(settingsType, true);
            settingsType.GetField("Page", instance).SetValue(settings, StoryPage.FinaleIntro);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var store = new StorySaveStore(Prefix);
            var dialogues = new[] { "denIntro", "afterLion", "afterLamb", "afterEagle", "afterKing" };
            var encounters = new[]
            {
                (CombatantId.LionStatue, content.Art(CombatantId.LionStatue), content.deathDenWhole, content.statuesCombat),
                (CombatantId.LambStatue, content.Art(CombatantId.LambStatue), content.deathDenWhole, content.statuesCombat),
                (CombatantId.EagleStatue, content.Art(CombatantId.EagleStatue), content.deathDenWhole, content.statuesCombat),
                (CombatantId.DemonKing, content.Art(CombatantId.DemonKing), content.deathDenWhole, content.kingCombat),
                (CombatantId.DemonKingFinal, content.Art(CombatantId.DemonKing, CombatantArtVariant.FinalPhase), content.deathDenCracked, content.kingFinalCombat)
            };
            for (var variant = 0; variant < encounters.Length; variant++)
            {
                var (opponent, art, room, arena) = encounters[variant];
                settingsType.GetField("Variant", instance).SetValue(settings, variant);
                var saved = (StoryRun)settingsType.GetMethod("Build", instance).Invoke(settings, new object[] { content });
                Assert.That(store.Save(saved), Is.True);
                typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
                Click("Continuar");
                Assert.That(controller.Run.page, Is.EqualTo(StoryPage.FinaleIntro));
                Assert.That(controller.ActiveBattle, Is.Null);
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(room));
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == art.combat[1]), Is.False);
                if (opponent == CombatantId.DemonKingFinal)
                    Assert.That(DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>().sprite, Is.EqualTo(content.kingCloseUp));

                var reveal = content.Dialogue(dialogues[variant]).Length - 1;
                while (controller.Run.dialogue < reveal)
                {
                    while (view.AdvanceText()) { }
                    Click("Continuar");
                    yield return null;
                }
                Assert.That(controller.Run.page, Is.EqualTo(StoryPage.FinaleIntro));
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Select(image => image.sprite), Does.Contain(art.combat[1]));
                if (opponent == CombatantId.DemonKingFinal)
                {
                    Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.deathDenDimension));
                    Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Count(image => image.sprite == content.deathDenSoul), Is.EqualTo(3));
                }

                yield return AdvanceTo(StoryPage.FinaleBattle);
                Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(opponent));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(arena));
            }
        }

        [UnityTest]
        public IEnumerator DeathDenLootPotionSurvivesReloadAndUsesTheCombatTurnFromInventory()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(type, true);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var pool = ContentMapper.BuildEncounter(content.goblin).DropPool;
            var seed = Enumerable.Range(1, 100).First(candidate =>
                StoryFinale.Rewards(StoryRun.Create(CombatantId.Warrior, candidate), pool, 2).Any(item => item.Id == ItemId.HealingPotion));
            type.GetField("Page", instance).SetValue(settings, StoryPage.FinaleReward);
            type.GetField("Seed", instance).SetValue(settings, seed);
            var saved = (StoryRun)type.GetMethod("Build", instance).Invoke(settings, new object[] { content });
            saved.finaleHealth = 25;
            var initialPotions = StoryEncounter.LootHealingCount(saved, ItemId.HealingPotion);
            Assert.That(new StorySaveStore(Prefix).Save(saved), Is.True);
            var home = typeof(StoryProofController).GetMethod("Home", instance);
            home.Invoke(controller, null);
            Click("Continuar");

            Click(pool.Single(item => item.Id == ItemId.HealingPotion).DisplayName);
            Assert.That(controller.Run.finaleHealth, Is.EqualTo(25));
            home.Invoke(controller, null);
            Click("Continuar");
            Assert.That(StoryEncounter.LootHealingCount(controller.Run, ItemId.HealingPotion), Is.EqualTo(initialPotions + 1));
            yield return AdvanceTo(StoryPage.FinaleBattle);

            Click("Inventário");
            Click($"Poção de Cura · x{initialPotions + 1}");
            Click("Usar");
            var battle = controller.ActiveBattle;
            Assert.That(battle.State.Round, Is.EqualTo(2));
            Assert.That(StoryEncounter.LootHealingCount(controller.Run, ItemId.HealingPotion, battle.State.Hero),
                Is.EqualTo(initialPotions));
        }

        [UnityTest]
        public IEnumerator FinaleResumesTheFlaskChoiceAndClosesAtTheMainMenu()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var settingsType = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(settingsType, true);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var store = new StorySaveStore(Prefix);
            void Open(StoryPage page)
            {
                settingsType.GetField("Page", instance).SetValue(settings, page);
                var run = (StoryRun)settingsType.GetMethod("Build", instance).Invoke(settings, new object[] { content });
                Assert.That(store.Save(run), Is.True);
                typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
                Click("Continuar");
            }

            Open(StoryPage.FinaleBattle);
            var formation = view.SceneArea.Cast<Transform>().Where(child => child.name == "Actor").Cast<RectTransform>().ToArray();
            Assert.That(formation, Has.Length.EqualTo(4));
            float CenterX(RectTransform actor) => (actor.anchorMin.x + actor.anchorMax.x) / 2;
            Assert.That(CenterX(formation[1]), Is.LessThan(CenterX(formation[0])));
            Assert.That(CenterX(formation[2]), Is.GreaterThan(CenterX(formation[0])));
            Assert.That(formation[3].anchorMin.y, Is.LessThan(formation[0].anchorMin.y));

            Open(StoryPage.PassageVictory);
            Click("Continuar");
            var returnDeadline = Time.realtimeSinceStartup + 3;
            while (controller.Run.page == StoryPage.PassageVictory && Time.realtimeSinceStartup < returnDeadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.TowerReturn));
            var statues = new[] { content.towerLionStatue, content.towerLambStatue, content.towerEagleStatue };
            foreach (var speaker in statues)
            {
                Assert.That(AssetDatabase.GetAssetPath(speaker), Does.Contain("/Objects/items/").And.EndWith("_statue.png"));
                var actors = view.SceneArea.GetComponentsInChildren<Image>();
                Assert.That(actors.Select(image => image.sprite), Is.SupersetOf(statues));
                var speakerActor = actors.Single(image => image.sprite == speaker).rectTransform;
                var glow = (RectTransform)view.SceneArea.Find("violet-glow");
                Assert.That(glow, Is.Not.Null);
                var glowCenter = (glow.anchorMin.x + glow.anchorMax.x) / 2;
                Assert.That(glowCenter, Is.InRange(speakerActor.anchorMin.x, speakerActor.anchorMax.x));
                Click("Continuar");
            }
            Assert.That(view.SceneArea.Find("violet-glow"), Is.Null);
            for (var i = 3; i < content.Dialogue("towerReturn").Length; i++) Click("Continuar");
            Assert.That(view.SceneArea.Find("violet-glow"), Is.Null);
            var portalDeadline = Time.realtimeSinceStartup + 3;
            while (controller.Run.page == StoryPage.TowerReturn && Time.realtimeSinceStartup < portalDeadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.DeathDenChapter));

            Open(StoryPage.DeathDenAnteroom);
            Click("Frasco 1");
            Assert.That(controller.Run.finaleFlask, Is.EqualTo(1));
            Assert.That(GainText(), Does.StartWith("Frasco de cura\nHP"));
            Click("Menu");
            Click("Continuar");
            Assert.That(controller.Run.finaleFlask, Is.EqualTo(1));
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>().Any(button => button.name.StartsWith("Frasco")), Is.False);
            Assert.That(view.SceneArea.Find("GainCard"), Is.Null);
            Click("Atravessar a porta");
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.DeathDenCorridor));

            settingsType.GetField("Variant", instance).SetValue(settings, 2);
            settingsType.GetField("Hero", instance).SetValue(settings, CombatantId.Mage);
            Open(StoryPage.FinaleBattle);
            var statue = controller.ActiveBattle.State.Opponent;
            typeof(CombatantState).GetMethod("TakeDamage", instance).Invoke(statue, new object[] { statue.CurrentHealth - 1 });
            controller.SubmitBattle(AbilityId.BasicAttack);
            var rewardDeadline = Time.realtimeSinceStartup + 5;
            while (controller.Run.page == StoryPage.FinaleBattle && Time.realtimeSinceStartup < rewardDeadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.FinaleReward));
            Assert.That(GainText(), Is.EqualTo("Experiência de batalha\nATQ +10 · DEF +5"));
            var reward = view.GetComponentsInChildren<Button>().First(button => button.name != "Inventário");
            var itemName = reward.name;
            reward.onClick.Invoke();
            Assert.That(GainText(), Does.StartWith(itemName).And.Not.Contain("Experiência"));
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.FinaleIntro));
            var nextIntro = view.GetComponentsInChildren<Image>().Single(image => image.name == "StoryTransition");
            Assert.That(nextIntro.sprite, Is.Null);

            settingsType.GetField("Health", instance).SetValue(settings, 1);
            settingsType.GetField("Hero", instance).SetValue(settings, CombatantId.Warrior);
            Open(StoryPage.FinaleBattle);
            controller.SubmitBattle(AbilityId.BasicAttack);
            var deadline = Time.realtimeSinceStartup + 5;
            while (!view.GetComponentsInChildren<Button>().Any(button => button.name == "Repetir batalha") &&
                Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.FinaleBattle));
            Assert.That(controller.Run.FirstCampaignCompleted, Is.False);
            Assert.That(store.TryLoad(out var retry), Is.True);
            Assert.That(retry.page, Is.EqualTo(StoryPage.FinaleBattle));
            Click("Repetir batalha");
            Assert.That(controller.ActiveBattle.State.Hero.CurrentHealth, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SecondCampaignResumesFromFirstVictoryAndReachesBothAuthoredRoutes()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(type, true);
            type.GetField("Page", instance).SetValue(settings, StoryPage.FinaleCard);
            type.GetField("Variant", instance).SetValue(settings, 1);
            type.GetField("PrisonRoute", instance).SetValue(settings, false);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var completed = (StoryRun)type.GetMethod("Build", instance).Invoke(settings, new object[] { content });
            completed.vampireKilled = false;
            completed.gravesVisited = 63;
            Assert.That(completed.finaleWon, Is.True);
            Assert.That(completed.vampireDefeated, Is.True);
            Assert.That(completed.Fate, Is.EqualTo(ChildFate.Saved));
            var store = new StorySaveStore(Prefix);
            Assert.That(store.Save(completed), Is.True);

            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            var finaleDeadline = Time.realtimeSinceStartup + 6;
            while (!view.GetComponentsInChildren<Button>().Any(button => button.name == "Menu principal") &&
                Time.realtimeSinceStartup < finaleDeadline) yield return null;
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Continuar"), Is.True);
            Click("Menu principal");
            Assert.That(store.TryLoad(out var closed), Is.True);
            Assert.That(closed.finaleClosed, Is.True);
            Assert.That(new StorySaveStore(Prefix + ".completed").TryLoad(out var history), Is.True);
            Assert.That(history.hero, Is.EqualTo(CombatantId.Warrior));
            Assert.That(store.Save(completed), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            finaleDeadline = Time.realtimeSinceStartup + 6;
            while (!view.GetComponentsInChildren<Button>().Any(button => button.name == "Menu principal") &&
                Time.realtimeSinceStartup < finaleDeadline) yield return null;
            Click("Continuar");
            completed.finaleClosed = true;
            Assert.That(controller.Run.hero, Is.EqualTo(CombatantId.Mage));
            Assert.That(controller.Run.secondCampaign, Is.True);
            Assert.That(controller.Run.previousGraveyardExplored, Is.True);
            yield return AdvanceTo(StoryPage.Village);
            Click("Vampiro");
            while (controller.Run.villageMeeting != VillageMeeting.None) Click("Continuar");
            Click("Casa " + (Array.IndexOf(controller.Run.houses, 3) + 1));
            Click("Caldeirão");
            Assert.That(GainText(), Is.EqualTo("Porção de comida\nSopa de legumes."));
            Click("Charles");
            while (controller.Run.villageMeeting != VillageMeeting.Reunion || controller.Run.dialogue < 5) Click("Continuar");
            Assert.That(content.villageEmbrace, Is.Not.Null);
            Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == content.villageEmbrace), Is.True);
            while (controller.Run.villageMeeting != VillageMeeting.None) Click("Continuar");
            Assert.That(controller.Run.crystal, Is.True);
            Assert.That(controller.Run.villageReunited, Is.True);
            Assert.That(store.TryLoad(out var saved), Is.True);
            Assert.That(saved.villageReunited, Is.True);
            Assert.That(saved.GraveOpponent, Is.EqualTo(CombatantId.BoneAmalgamation));
            Assert.That(saved.legionAllies, Is.EqualTo(LegionAlly.Vampire));
            Assert.That(saved.LegionAmuletActive, Is.False);

            IEnumerator Defeat(CombatantId id, Sprite arena, StoryPage next)
            {
                var opponent = controller.ActiveBattle.State.Opponent;
                Assert.That(opponent.Id, Is.EqualTo(id));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(arena));
                Assert.That(arena, Is.Not.Null);
                var heroRect = ((Image)typeof(StoryProofController).GetField("heroImage", instance).GetValue(controller)).rectTransform;
                var foeRect = ((Image)typeof(StoryProofController).GetField("opponentImage", instance).GetValue(controller)).rectTransform;
                var heroHeight = heroRect.anchorMax.y - heroRect.anchorMin.y;
                var foeHeight = foeRect.anchorMax.y - foeRect.anchorMin.y;
                Assert.That(foeRect.anchorMin.y, Is.GreaterThan(heroRect.anchorMin.y));
                Assert.That(foeRect.anchorMin.x, Is.GreaterThanOrEqualTo(0));
                Assert.That(foeRect.anchorMax.x, Is.LessThanOrEqualTo(1));
                Assert.That(foeRect.anchorMax.y, Is.LessThanOrEqualTo(1));
                if (id is CombatantId.Goblin or CombatantId.LesserSpecter)
                    Assert.That(foeHeight, Is.LessThan(heroHeight * .8f));
                if (id == CombatantId.StoneColossus)
                    Assert.That(foeHeight, Is.GreaterThan(heroHeight * 1.7f));
                typeof(CombatantState).GetMethod("TakeDamage", instance).Invoke(opponent, new object[] { opponent.CurrentHealth - 1 });
                controller.SubmitBattle(AbilityId.BasicAttack);
                var deadline = Time.realtimeSinceStartup + 5f;
                while (controller.Run.page != next && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(controller.Run.page, Is.EqualTo(next));
            }

            void TakeLoot() => Click(view.GetComponentsInChildren<Button>().First(button =>
                button.transform.Find("ChoiceDivider") != null).name);

            Click("Investigar o som");
            yield return AdvanceTo(StoryPage.Battle);
            yield return Defeat(CombatantId.Goblin, content.secondGoblinArena, StoryPage.Reward);
            TakeLoot();
            yield return AdvanceTo(StoryPage.Graveyard);
            Click("Túmulo 1");
            yield return AdvanceTo(StoryPage.SkeletonBattle);
            yield return Defeat(CombatantId.BoneAmalgamation, content.boneAmalgamationArena, StoryPage.SkeletonReward);
            Assert.That(controller.Run.LegionFragmentSources, Is.EqualTo(new[] { CombatantId.BoneAmalgamation }));
            Assert.That(controller.Run.LegionAmuletActive, Is.False);
            TakeLoot();
            Click("Voltar aos túmulos");
            Click("Seguir viagem");
            Click("Seguir para a ponte");
            yield return AdvanceTo(StoryPage.Bridge);
            var beforeBridge = JsonUtility.ToJson(controller.Run);

            var run = controller.Run;
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new BoundaryRandom(false));
            Assert.That(run.CollectBridgeItem(), Is.True);
            run.LeaveCage();
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.Flint), new BoundaryRandom(false));
            Assert.That(run.CollectBridgeItem(), Is.True);
            run.LeaveCage();
            controller.Render();
            Click("Entrar no castelo");
            yield return AdvanceTo(StoryPage.KnightBattle);
            yield return Defeat(CombatantId.SpectralArmor, content.spectralArmorArena, StoryPage.KnightReward);
            while (run.dialogue < content.Dialogue("secondArmorAfter").Length) Click("Continuar");
            Click("Libertar o espírito do Cavaleiro");
            Assert.That((run.AvailableLegionAllies & LegionAlly.KnightSpirit) != 0, Is.True);
            Assert.That(store.TryLoad(out var freedSpirit), Is.True);
            Assert.That(freedSpirit.knightSpiritFreed, Is.True);
            TakeLoot();
            while (!run.anteroomTalked) Click("Continuar");
            Click("Usar Chave Rubra");
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.anteroomOpenedDoor));
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Continuar"), Is.False);
            yield return WaitForPortal(StoryPage.CarnalHall);
            while (!run.hallIntroSeen) Click("Continuar");
            run.EnterCauldron(4, new BoundaryRandom(false));
            Assert.That(run.CollectCauldronItem(), Is.True);
            run.LeaveCauldron();
            run.EnterCauldron(0, new BoundaryRandom(true));
            controller.Render();
            yield return AdvanceTo(StoryPage.WerewolfBattle);
            yield return Defeat(CombatantId.LupineBeast, content.lupineBeastArena, StoryPage.WerewolfReward);
            while (run.dialogue < content.Dialogue("secondLupineAfter").Length) Click("Continuar");
            TakeLoot();
            var afterLupine = JsonUtility.ToJson(run);
            Click("Deixar o salão");
            while (!run.anteroomTalked) Click("Continuar");
            Click("Usar Chave Púrpura");
            yield return WaitForPortal(StoryPage.LibraryEntrance);
            yield return AdvanceTo(StoryPage.Library);
            Click("Estante " + (Array.IndexOf(run.libraryShelves, 6) + 1));
            yield return AdvanceTo(StoryPage.VampireBattle);
            yield return Defeat(CombatantId.PrimordialVampire, content.primordialVampireArena, StoryPage.VampireAfter);
            while (view.GetComponentsInChildren<Button>().Any(button => button.name == "Continuar")) Click("Continuar");
            TakeLoot();
            Click("Inventário"); Click("Documentos"); Click("Bestiário"); Click("Ler"); view.CompleteText();
            var bestiary = "";
            while (view.GetComponentsInChildren<Button>().Any(button => button.name == "Continuar"))
            {
                view.CompleteText();
                bestiary += string.Join("\n", view.GetComponentsInChildren<Text>().Select(label => label.text));
                Click("Continuar");
            }
            Assert.That(bestiary, Does.Contain("VAMPIRO PRIMORDIAL").And.Contain("KRAKEN DE CRISTAL"));
            Click("Voltar");
            Assert.That(run.SalvationFragments, Is.EqualTo(4));
            Assert.That(run.LegionAmuletActive, Is.True);
            Assert.That(run.LegionFragmentSources, Is.EquivalentTo(new[]
            {
                CombatantId.BoneAmalgamation, CombatantId.SpectralArmor, CombatantId.LupineBeast, CombatantId.PrimordialVampire
            }));
            Assert.That(run.legionAllies, Is.EqualTo(LegionAlly.Vampire));
            Click("Sair da biblioteca");
            yield return AdvanceTo(StoryPage.AnteroomAfterLibrary);
            while (run.dialogue < content.Dialogue("secondAnteroomAfterLibrary").Length) Click("Continuar");
            Click("Recolher Chave Ébano");
            Click("Usar Chave Ébano");
            view.CompleteText();
            Assert.That(view.GetComponentsInChildren<Text>().Any(label => label.text.Contains("Fragmentos: 4")), Is.True);
            Click("Atravessar com a Ébano");
            yield return WaitForPortal(StoryPage.FinaleIntro);
            yield return AdvanceTo(StoryPage.FinaleBattle);
            Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.DemonKing));
            Assert.That(store.TryLoad(out var afterDoor), Is.True);
            Assert.That(afterDoor.finaleDirect, Is.True);
            Assert.That(afterDoor.ebonyKey, Is.False);
            Assert.That(afterDoor.SalvationFragments, Is.EqualTo(4));

            afterDoor.page = StoryPage.FinaleCard;
            Assert.That(store.Save(afterDoor), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            var creditsDeadline = Time.realtimeSinceStartup + 7;
            ScrollRect creditsScroll = null;
            while (creditsScroll == null && Time.realtimeSinceStartup < creditsDeadline)
            {
                creditsScroll = view.GetComponentsInChildren<ScrollRect>().SingleOrDefault(scroll => scroll.name == "CreditsViewport");
                yield return null;
            }
            Assert.That(creditsScroll, Is.Not.Null);
            Canvas.ForceUpdateCanvases();
            Assert.That(creditsScroll.content.rect.height, Is.GreaterThan(creditsScroll.viewport.rect.height));
            var creditText = string.Join("\n", creditsScroll.GetComponentsInChildren<Text>().Select(label => label.text));
            Assert.That(creditText, Does.Contain("Game Director").And.Contain("Jeferson Tomaz").And.Contain("Thiago Nicola"));
            Assert.That(creditsScroll.vertical, Is.True);
            Assert.That(creditsScroll.GetComponentsInChildren<Button>().Count(), Is.EqualTo(4));
            creditsScroll.verticalNormalizedPosition = 0;
            yield return null;
            Assert.That(creditsScroll.verticalNormalizedPosition, Is.EqualTo(0).Within(.01f));
            Click("Menu principal");
            Assert.That(store.TryLoad(out var afterCredits), Is.True);
            Assert.That(afterCredits.finaleClosed, Is.True);

            Assert.That(store.Save(JsonUtility.FromJson<StoryRun>(beforeBridge)), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            run = controller.Run;
            run.EnterCage(0, new BoundaryRandom(true));
            run.LeaveCage();
            run.EnterCage(1, new BoundaryRandom(true));
            controller.Render();
            yield return AdvanceTo(StoryPage.GreaterSpecterBattle);
            yield return Defeat(CombatantId.StoneColossus, content.stoneColossusArena, StoryPage.GreaterSpecterAfter);
            while (run.shadowDepths != ShadowDepthsStage.Cavern) Click("Continuar");
            Assert.That(run.SalvationFragments, Is.EqualTo(2));
            Assert.That(run.LegionAmuletActive, Is.True);
            Assert.That(run.legionAllies, Is.EqualTo(LegionAlly.Vampire | LegionAlly.LakeLady));
            Click("Cristal 3");
            Click("Recolher Chave Alva");
            Click("Cristal 5");
            Click("Recolher Sino de bronze");
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.Collapse));
            Assert.That(store.TryLoad(out var afterCollapse), Is.True);
            Assert.That(afterCollapse.HasShadowCrystal(2), Is.True);
            Assert.That(afterCollapse.HasShadowCrystal(4), Is.True);
            while (run.shadowDepths != ShadowDepthsStage.Melody) Click("Continuar");

            void AddNotes(params string[] names)
            {
                foreach (var name in names) Click(name);
                Click("Adicionar");
            }
            AddNotes("Ré");
            for (var i = 1; i < 6; i++) AddNotes("Lá");
            Click("Reproduzir");
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.Melody));
            AddNotes("Dó", "Lá"); AddNotes("Si"); AddNotes("Lá");
            AddNotes("Dó"); AddNotes("Si"); AddNotes("Lá");
            Click("Reproduzir");
            var melodyDeadline = Time.realtimeSinceStartup + 12;
            while (run.shadowDepths == ShadowDepthsStage.Melody && Time.realtimeSinceStartup < melodyDeadline) yield return null;
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.KrakenIntro));
            Assert.That(controller.ActiveBattle, Is.Null);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.crystalWater));
            Assert.That(store.TryLoad(out var beforeKraken), Is.True);
            Assert.That(beforeKraken.shadowDepths, Is.EqualTo(ShadowDepthsStage.KrakenIntro));
            var krakenHead = content.Art(CombatantId.CrystalKraken);
            Image KrakenPart(string part) => view.SceneArea.Find("Kraken" + part).GetComponent<Image>();
            Assert.That(KrakenPart("Head").sprite, Is.EqualTo(krakenHead.down[1]));
            yield return new WaitForSecondsRealtime(.60f);
            Assert.That(KrakenPart("Head").sprite, Is.EqualTo(krakenHead.combat[1]));
            Assert.That(KrakenPart("Left").sprite, Is.EqualTo(content.krakenTentacles.combat[0]));
            Assert.That(KrakenPart("Right").sprite, Is.EqualTo(content.krakenTentacles.combat[1]));
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            run = controller.Run;
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.KrakenIntro));
            Assert.That(controller.ActiveBattle, Is.Null);
            while (run.shadowDepths == ShadowDepthsStage.KrakenIntro) Click("Continuar");
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.KrakenBattle));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.crystalWater));
            Assert.That(KrakenPart("Head").sprite, Is.EqualTo(krakenHead.combat[1]));
            Assert.That(store.TryLoad(out var inBattle), Is.True);
            Assert.That(inBattle.shadowDepths, Is.EqualTo(ShadowDepthsStage.KrakenBattle));
            Assert.That(inBattle.ExperiencePoints, Is.Zero);
            Assert.That(inBattle.SalvationFragments, Is.EqualTo(2));

            var krakenBattle = controller.ActiveBattle;
            var kraken = krakenBattle.State.Opponent;
            void SetKrakenHealth(int health) => typeof(CombatantState).GetMethod("TakeDamage", instance)
                .Invoke(kraken, new object[] { kraken.CurrentHealth - health });
            SetKrakenHealth(80);
            Click("Tocar sino");
            var flashDeadline = Time.realtimeSinceStartup + 3;
            while (!view.GetComponentsInChildren<Text>().Any(label => label.text.StartsWith("Ofuscado · Rodada", StringComparison.Ordinal)) &&
                Time.realtimeSinceStartup < flashDeadline) yield return null;
            Assert.That(kraken.CurrentHealth, Is.EqualTo(80));
            Assert.That(krakenBattle.State.Round, Is.EqualTo(2));
            Assert.That(krakenBattle.State.HeroBlinded, Is.True);
            Assert.That(view.GetComponentsInChildren<Text>().Count(label => label.text == "▦ ▦ ▦"), Is.GreaterThan(1));
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Tocar sino"), Is.False);

            SetKrakenHealth(Battle.KrakenHealthFloor);
            controller.SubmitBattle(AbilityId.BasicAttack);
            var regenerationDeadline = Time.realtimeSinceStartup + 3;
            while (view.GetComponentsInChildren<Text>().All(label => !label.text.StartsWith("Sua vez · Rodada 3", StringComparison.Ordinal)) &&
                Time.realtimeSinceStartup < regenerationDeadline) yield return null;
            Assert.That(kraken.CurrentHealth, Is.EqualTo(42));
            Assert.That(run.ExperiencePoints, Is.Zero);

            SetKrakenHealth(Battle.KrakenHealthFloor);
            controller.Render();
            Assert.That(KrakenPart("Head").sprite, Is.EqualTo(content.krakenWeakened[0]));
            Click("Tocar sino");
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(KrakenPart("Head").sprite, Is.EqualTo(krakenHead.down[1]));
            Assert.That(KrakenPart("Left").sprite, Is.EqualTo(content.krakenTentacles.down[0]));
            Assert.That(KrakenPart("Right").sprite, Is.EqualTo(content.krakenTentacles.down[1]));
            var retreatDeadline = Time.realtimeSinceStartup + 2;
            while (run.shadowDepths == ShadowDepthsStage.KrakenBattle && Time.realtimeSinceStartup < retreatDeadline) yield return null;
            Assert.That(run.shadowDepths, Is.EqualTo(ShadowDepthsStage.Bridge));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.crystalBridge));
            Assert.That(run.ExperiencePoints, Is.EqualTo(2));
            Assert.That(run.SalvationFragments, Is.EqualTo(3));
            Assert.That(GainText(), Does.Contain("+2 XP · +1 fragmento do Amuleto da Legião"));
            Assert.Throws<ArgumentException>(() => StoryEncounter.RecordKrakenVictory(run, krakenBattle));
            Click("Menu principal");
            Click("Continuar");
            Assert.That(controller.Run.secondCampaignBoundary, Is.EqualTo(SecondCampaignStop.CrystalBridge));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.crystalBridge));
            Assert.That(controller.Run.ExperiencePoints, Is.EqualTo(2));
            Assert.That(controller.Run.SalvationFragments, Is.EqualTo(3));
            Click("Inventário");
            Assert.That(view.GetComponentsInChildren<Text>().Any(label => label.text.Contains("XP: 2")), Is.True);
            Assert.That(controller.Run.LegionFragmentSources, Is.EquivalentTo(new[]
            {
                CombatantId.BoneAmalgamation, CombatantId.StoneColossus, CombatantId.CrystalKraken
            }));
            var legacyLegion = JsonUtility.FromJson<StoryRun>(JsonUtility.ToJson(controller.Run));
            legacyLegion.legionAllies = LegionAlly.Werewolf;
            Assert.Throws<ArgumentException>(legacyLegion.Validate);
            legacyLegion.MigrateLegacyLegionAllies();
            Assert.DoesNotThrow(legacyLegion.Validate);
            Assert.That(legacyLegion.legionAllies, Is.EqualTo(LegionAlly.Vampire | LegionAlly.LakeLady));
            Assert.That(legacyLegion.SalvationFragments, Is.EqualTo(3));
            Click("Itens"); Click("Amuleto da Legião · 3 fragmentos");
            Click("Aliados da Legião");
            Assert.That(view.GetComponentsInChildren<Text>().Any(label => label.text.Contains("HP 85 · ATQ 16 · DEF 10")), Is.True);
            Click("Voltar");

            var withoutReunion = JsonUtility.FromJson<StoryRun>(afterLupine);
            withoutReunion.villageReunited = false;
            withoutReunion.legionAllies = LegionAlly.None;
            withoutReunion.crystal = false;
            Assert.That(store.Save(withoutReunion), Is.True);
            Click("Menu principal");
            Click("Continuar");
            run = controller.Run;
            Click("Queimar o corpo");
            Click("Continuar");
            Click("Deixar o salão");
            while (!run.anteroomTalked) Click("Continuar");
            Click("Usar Chave Púrpura");
            yield return WaitForPortal(StoryPage.LibraryEntrance);
            yield return AdvanceTo(StoryPage.Library);
            var beforeShelf = JsonUtility.ToJson(run);
            Click("Estante " + (Array.IndexOf(run.libraryShelves, 6) + 1));
            var legacyShelf = JsonUtility.FromJson<StoryRun>(JsonUtility.ToJson(run));
            legacyShelf.FinishSecondCampaignExcerpt(SecondCampaignStop.PrimordialShelf);
            Assert.That(store.Save(legacyShelf), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            yield return AdvanceTo(StoryPage.VampireBattle);
            Assert.That(controller.ActiveBattle.State.Ally, Is.Null);
            Assert.That(store.TryLoad(out var afterShelf), Is.True);
            Assert.That(afterShelf.page, Is.EqualTo(StoryPage.VampireBattle));
            Assert.That(afterShelf.secondCampaignBoundary, Is.EqualTo(SecondCampaignStop.None));

            var withLupine = JsonUtility.FromJson<StoryRun>(beforeShelf);
            withLupine.werewolfBurned = false;
            Assert.That(store.Save(withLupine), Is.True);
            typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
            Click("Continuar");
            run = controller.Run;
            Click("Estante " + (Array.IndexOf(run.libraryShelves, 6) + 1));
            yield return AdvanceTo(StoryPage.VampireBattle);
            Assert.That(controller.ActiveBattle.State.Ally.Id, Is.EqualTo(CombatantId.LupineBeast));
            yield return Defeat(CombatantId.PrimordialVampire, content.primordialVampireArena, StoryPage.VampireAfter);
            Assert.That(store.TryLoad(out var afterWerewolfAlliance), Is.True);
            Assert.That(afterWerewolfAlliance.legionAllies, Is.EqualTo(LegionAlly.Werewolf));
            Assert.That(afterWerewolfAlliance.LegionFragmentSources.Contains(CombatantId.LupineBeast), Is.False);

            completed.lastCallDeclined = true;
            completed.visited |= 7;
            completed.foodGiven = completed.crystal = false;
            completed.vampireKilled = true;
            Assert.That(store.Save(completed), Is.True);
            controller.Begin(CombatantId.Mage, 31);
            yield return AdvanceTo(StoryPage.Village);
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Vampiro"), Is.False);
            Click("Casa " + (Array.IndexOf(controller.Run.houses, 3) + 1));
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Charles"), Is.False);
            Assert.That(controller.Run.CollectFood(), Is.True);
            Click("Voltar à vila");
            Click("Seguir para a floresta");
            yield return AdvanceTo(StoryPage.Battle);
            yield return Defeat(CombatantId.LesserSpecter, content.lesserSpecterArena, StoryPage.AfterBattle);
            run = controller.Run;
            while (run.dialogue < content.Dialogue("secondSpecterAfter").Length) Click("Continuar");
            Click("Entregar a sopa");
            Assert.That(run.crystal, Is.False);
            Assert.That(store.TryLoad(out var afterSoup), Is.True);
            Assert.That(afterSoup.foodGiven, Is.True);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.swamp));
            while (run.dialogue < 2) Click("Continuar");
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.coffin));
            yield return AdvanceTo(StoryPage.Reward);
            Assert.That(run.crystal, Is.True);
        }

        private sealed class BoundaryRandom : IRandomSource
        {
            private readonly bool minimum;
            public BoundaryRandom(bool minimum) => this.minimum = minimum;
            public int Next(int minimumInclusive, int maximumExclusive) => minimum ? minimumInclusive : maximumExclusive - 1;
        }

        [UnityTest]
        public IEnumerator IsometricDevelopmentPreviewExploresAllHousesAndKeepsChangesInMemory()
        {
            yield return Load();
            Click("Desenvolvimento");
            Click("Vila Maldita isométrica");
            var approachMap = view.SceneArea.GetComponent<IsometricVillageScene>();
            Assert.That(approachMap, Is.Not.Null);
            var approach = GameObject.Find("Vila isométrica · Mundo").transform;
            var approachTerrain = approach.GetComponentInChildren<Tilemap>();
            Assert.That(approachTerrain.HasTile(new Vector3Int(-8, -8, 0)), Is.True);
            Assert.That(approach.Find("Montanha e vila ao longe"), Is.Null);
            Assert.That(approach.Find("Pilar de pedra da entrada"), Is.Not.Null);
            var approachingHero = approach.Find("Protagonista");
            Assert.That((Vector2)approachingHero.localPosition,
                Is.EqualTo(IsometricVillageScene.PointAt(new Vector2Int(-3, -3), 0)));
            var trail = IsometricVillageScene.PointAt(new Vector2Int(-1, -1), 0);
            ClickGround(approachMap, trail);
            var deadline = Time.realtimeSinceStartup + 3;
            while ((Vector2)approachingHero.localPosition != trail && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That((Vector2)approachingHero.localPosition, Is.EqualTo(trail));

            Click("Entrar na vila");
            var map = view.SceneArea.GetComponent<IsometricVillageScene>();
            var world = GameObject.Find("Vila isométrica · Mundo").transform;
            Assert.That(world.Find("Pilar de pedra da entrada"), Is.Not.Null);
            var closeSpan = map.ScreenAnchor(Vector2.right * 100).x - map.ScreenAnchor(Vector2.zero).x;
            Assert.That(view.GetComponentsInChildren<Button>().Single(button => button.name == "Zoom da vila")
                .GetComponentInChildren<Text>().text, Is.EqualTo("Ver área"));
            Click("Zoom da vila");
            var overviewSpan = map.ScreenAnchor(Vector2.right * 100).x - map.ScreenAnchor(Vector2.zero).x;
            Assert.That(closeSpan / overviewSpan, Is.GreaterThan(1.7f));
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>(), Has.Length.EqualTo(5));
            for (var house = 1; house <= 5; house++)
                Assert.That(world.Find($"Casa {house}").GetComponent<SpriteRenderer>().sprite.texture.name, Is.EqualTo("VilaMalditaPreview"));

            var terrain = world.GetComponentInChildren<Tilemap>();
            Assert.That(terrain, Is.Not.Null);
            Assert.That(terrain.layoutGrid.cellLayout, Is.EqualTo(GridLayout.CellLayout.Isometric));
            var edge = new Vector3Int(0, 1, 0);
            var edgePoint = IsometricVillageScene.PointAt(new Vector2Int(edge.x, edge.y), 0);
            Assert.That(Vector2.Distance(terrain.GetCellCenterLocal(edge), edgePoint), Is.LessThan(.01f));
            var stone = terrain.GetTile(edge);
            Assert.That(stone.GetType().Name, Is.EqualTo("IsometricRuleTile"));
            Assert.That(terrain.GetSprite(edge).name, Is.EqualTo("PedraBordaEsquerda"));
            var left = edge + Vector3Int.left;
            var up = edge + Vector3Int.up;
            var leftTile = terrain.GetTile(left);
            var upTile = terrain.GetTile(up);
            terrain.SetTile(left, stone);
            terrain.SetTile(up, stone);
            Assert.That(terrain.GetSprite(edge).name, Is.EqualTo("Pedra").Or.EqualTo("PedraGasta"));
            terrain.SetTile(left, leftTile);
            terrain.SetTile(up, upTile);
            Assert.That(terrain.GetSprite(edge).name, Is.EqualTo("PedraBordaEsquerda"));

            var hero = world.Find("Protagonista").GetComponent<SpriteRenderer>();
            var idle = hero.sprite;
            Click("Zoom da vila");
            var floor = IsometricVillageScene.PointAt(new Vector2Int(3, 2), 0);
            var anchor = map.ScreenAnchor(floor);
            ClickGround(map, floor);
            deadline = Time.realtimeSinceStartup + 3;
            var animated = false;
            while ((Vector2)hero.transform.localPosition != floor && Time.realtimeSinceStartup < deadline)
            {
                animated |= hero.sprite != idle;
                yield return null;
            }
            Assert.That(animated, Is.True);
            Assert.That((Vector2)hero.transform.localPosition, Is.EqualTo(floor));
            Assert.That(Vector2.Distance(map.ScreenAnchor(floor), anchor), Is.GreaterThan(.08f));
            Click("Zoom da vila");

            var details = new[] { "Armário quebrado", "Lareira em brasa", "Rastro até o quarto", "Bancada da cozinha", "Mobília amontoada" };
            for (var house = 0; house < details.Length; house++)
            {
                Click($"Casa {house + 1}");
                var interior = GameObject.Find("Vila isométrica · Mundo").transform;
                Assert.That(interior.Find(details[house]), Is.Not.Null);
                if (house is 0 or 1 or 3)
                {
                    var item = house == 3 ? "Caldeirão" : "Alçapão";
                    Click(item);
                    Assert.That(view.SceneArea.GetComponentsInChildren<Button>().Any(button => button.name == item), Is.False);
                }
                if (house >= 2)
                {
                    Click("Quarto");
                    Assert.That(GameObject.Find("Vila isométrica · Mundo").transform.Find("Cama"), Is.Not.Null);
                    Click("Voltar à sala");
                }
                Click("Voltar à vila");
            }
            Click("Casa 1");
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>().Any(button => button.name == "Alçapão"), Is.False);
            Assert.That(GameObject.Find("Vila isométrica · Mundo").transform.Find("Carta selada"), Is.Not.Null);
            Click("Voltar à vila");
            Click("Voltar");
            Click("Voltar");
            Assert.That(controller.Run, Is.Null);
            Assert.That(PlayerPrefs.HasKey(Prefix + ".a") || PlayerPrefs.HasKey(Prefix + ".b"), Is.False);

            void ClickGround(IsometricVillageScene targetMap, Vector2 point)
            {
                var scene = view.SceneArea;
                var anchor = targetMap.ScreenAnchor(point);
                var target = scene.TransformPoint(scene.rect.min + Vector2.Scale(scene.rect.size, anchor));
                targetMap.OnPointerClick(new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, target),
                    button = PointerEventData.InputButton.Left
                });
            }
        }

        [UnityTest]
        public IEnumerator InterfacePreviewKeepsTheMobileSceneVisibleAndOpensAllThreeMoments()
        {
            yield return Load();
            var rect = view.GetComponent<RectTransform>();
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 360);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 640);
            var wasLarge = GameTypography.Large;
            if (!wasLarge) GameTypography.Toggle();
            try
            {
                Click("Desenvolvimento");
                Click("Prévia de interface");
                Click("Exploração · Vila Maldita");
                Click("Iniciar teste");
                Assert.That(controller.Run.page, Is.EqualTo(StoryPage.Village));
                Assert.That(view.Portrait, Is.True);
                Assert.That(view.SceneArea.GetComponent<IsometricVillageScene>(), Is.Null);
                var entrances = view.SceneArea.GetComponentsInChildren<Button>();
                Assert.That(entrances, Has.Length.EqualTo(5));
                Canvas.ForceUpdateCanvases();
                Assert.That(view.SceneArea.rect.width, Is.EqualTo(view.SceneArea.rect.height).Within(1));
                Assert.That(entrances.All(entrance => ((RectTransform)entrance.transform).rect.width >= 44), Is.True);

                Click("Configurar teste");
                Click("Diálogo · Máscara");
                Click("Iniciar teste");
                Assert.That(controller.Run.page, Is.EqualTo(StoryPage.GuardianQuestions));
                Canvas.ForceUpdateCanvases();
                Assert.That(view.SceneArea.rect.width, Is.EqualTo(view.SceneArea.rect.height).Within(1));
                Assert.That(view.SceneArea.rect.height, Is.GreaterThanOrEqualTo(149));
                var choices = view.GetComponentsInChildren<ScrollRect>().Single(scroll => scroll.name == "Information");
                Assert.That(choices.content.rect.height, Is.LessThanOrEqualTo(choices.viewport.rect.height));

                Click("Configurar teste");
                Click("Combate · Goblin");
                Click("Iniciar teste");
                Assert.That(controller.Run.page, Is.EqualTo(StoryPage.Battle));
                var labels = view.GetComponentsInChildren<Text>();
                Assert.That(labels.Single(label => label.name == "TurnStatus").text, Does.StartWith("Sua vez"));
                Assert.That(labels.Select(label => label.text), Does.Contain("1 turno"));
            }
            finally
            {
                if (!wasLarge) GameTypography.Toggle();
            }
        }

        [UnityTest]
        public IEnumerator CombatPreviewUsesBothArenasAndKeepsTheProjectionLargerThanTheHero()
        {
            yield return Load();
            Click("Desenvolvimento");
            Click("Validação de combate");
            Click("Ruínas dos Esquecidos · Mago");
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.GreaterSpecterBattle));
            Assert.That(controller.Run.hero, Is.EqualTo(CombatantId.Mage));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("fallen_ruins_combat_greater_spectre_background"));
            Assert.That(controller.ActiveBattle.AvailableActions, Does.Contain(AbilityId.IceBlast));
            var mage = view.SceneArea.Find("Actor").GetComponent<RectTransform>();
            var mageScale = mage.anchorMax.y - mage.anchorMin.y;

            Click("Configurar teste");
            Click("Dimensão Passagem · Guerreiro");
            Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.MortalProjection));
            Assert.That(controller.Run.hero, Is.EqualTo(CombatantId.Warrior));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("passage_dimension_combat_mortal_projection_background"));
            Assert.That(controller.ActiveBattle.AvailableActions, Does.Contain(AbilityId.ForbiddenGuillotine));
            Assert.That(controller.ActiveBattle.AvailableActions, Does.Contain(AbilityId.SecretRiposte));
            var actors = view.SceneArea.Cast<Transform>().Where(child => child.name == "Actor").Cast<RectTransform>().ToArray();
            Assert.That(actors, Has.Length.EqualTo(4));
            var warriorScale = actors[0].anchorMax.y - actors[0].anchorMin.y;
            Assert.That(warriorScale, Is.LessThan(mageScale));
            Assert.That(actors[1].anchorMax.y - actors[1].anchorMin.y, Is.GreaterThan(warriorScale * 1.5f));
            Assert.That(actors[1].anchorMin.y, Is.GreaterThan(actors[0].anchorMax.y));

            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var skull = actors[1].GetComponent<Image>();
            var right = actors[2].GetComponent<Image>();
            var left = actors[3].GetComponent<Image>();
            var skullIdle = skull.sprite;
            var rightOrigin = right.rectTransform.anchoredPosition;
            var leftOrigin = left.rectTransform.anchoredPosition;
            controller.SubmitBattle(AbilityId.ForbiddenGuillotine);
            var deadline = Time.realtimeSinceStartup + 4;
            while (skull.color == Color.white && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(skull.color, Is.Not.EqualTo(Color.white));
            Assert.That(right.sprite, Is.EqualTo(content.projectionRightHurt));
            Assert.That(left.sprite, Is.EqualTo(content.projectionLeftHurt));
            Assert.That(right.color, Is.EqualTo(skull.color));
            Assert.That(left.color, Is.EqualTo(skull.color));
            Assert.That(view.SceneArea.GetComponentsInChildren<Text>().Count(label => label.name == "DamageFeedback"), Is.EqualTo(1));

            while (right.rectTransform.anchoredPosition == rightOrigin && left.rectTransform.anchoredPosition == leftOrigin &&
                Time.realtimeSinceStartup < deadline) yield return null;
            var rightAttacks = right.sprite == content.projectionRightAttack;
            var leftAttacks = left.sprite == content.projectionLeftAttack;
            Assert.That(rightAttacks ^ leftAttacks, Is.True);
            Assert.That(skull.sprite, Is.EqualTo(skullIdle));
            Assert.That(right.color, Is.EqualTo(Color.white));
            Assert.That(left.color, Is.EqualTo(Color.white));
            Assert.That(right.rectTransform.anchoredPosition != rightOrigin, Is.EqualTo(rightAttacks));
            Assert.That(left.rectTransform.anchoredPosition != leftOrigin, Is.EqualTo(leftAttacks));

            var previousArena = view.SceneArea;
            while (view.SceneArea == previousArena && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(view.SceneArea, Is.Not.SameAs(previousArena));
            var hands = view.SceneArea.GetComponentsInChildren<Image>().Select(image => image.sprite);
            Assert.That(hands, Does.Contain(content.projectionRightHand));
            Assert.That(hands, Does.Contain(content.projectionLeftHand));
        }

        [UnityTest]
        public IEnumerator DevelopmentLaunchPreservesTheNormalSaveAndCanReconfigureABattle()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 251);
            var original = new[] { PlayerPrefs.GetString(Prefix + ".a"), PlayerPrefs.GetString(Prefix + ".b") };
            typeof(StoryProofController).GetMethod("Home", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);
            Click("Desenvolvimento");

            void FindRow(string label)
            {
                while (!view.GetComponentsInChildren<Button>().Any(button => button.name == label))
                    Click("Próxima");
                Click(label);
            }

            FindRow("Relíquias e Máscara");
            FindRow("Combate · Guardião");
            Click("Itens");
            FindRow("Pergaminho Misterioso · combate · Não");
            FindRow("Chifre da Irmandade · combate · Não");
            Click("Estado");
            Click("Protagonista · Guerreiro");
            Click("HP inicial de teste · 100%"); Click("HP inicial de teste · 50%");
            Click("Iniciar teste");
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.GuardianBattle));
            var hero = controller.ActiveBattle.State.Hero;
            Assert.That(hero.Id, Is.EqualTo(CombatantId.Mage));
            Assert.That(hero.CurrentHealth, Is.EqualTo(hero.HealthAtPercent(25)));
            Assert.That(controller.ActiveBattle.AvailableActions, Does.Contain(AbilityId.UseHopeScroll));
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Usar pergaminho"), Is.True);
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Armar chifre"), Is.True);
            Click("Usar pergaminho");
            Assert.That(hero.HopeScrolls, Is.Zero);
            yield return new WaitForSecondsRealtime(2f);
            Click("Configurar teste"); Click("Voltar");
            Assert.That(PlayerPrefs.GetString(Prefix + ".a"), Is.EqualTo(original[0]));
            Assert.That(PlayerPrefs.GetString(Prefix + ".b"), Is.EqualTo(original[1]));
            Click("Continuar");
            Assert.That(controller.Run.hero, Is.EqualTo(CombatantId.Warrior));
            Assert.That(controller.Run.seed, Is.EqualTo(251));
        }
        private string ReadDialogueBlock()
        {
            var page = DialogueBox.Find("DialoguePage").GetComponent<Text>();
            var blocks = new List<string>();
            do
            {
                view.CompleteText();
                blocks.Add(page.text);
            } while (view.AdvanceText());
            return string.Join(" ", blocks);
        }

        private void ContinueFirstCry()
        {
            if (controller.Run.pendingCry && controller.Run.ExploredCount == 1 &&
                view.GetComponentsInChildren<Button>().Any(x => x.name == "Continuar")) Click("Continuar");
        }
        private IEnumerator WaitForPortal(StoryPage destination)
        {
            var deadline = Time.realtimeSinceStartup + 5f;
            while (controller.Run.page != destination && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(destination));
        }

        private IEnumerator AdvanceTo(StoryPage page)
        {
            for(var i=0;i<100 && controller.Run.page!=page;i++)
            {
                while (view.AdvanceText()) { }
                var next=view.GetComponentsInChildren<Button>().FirstOrDefault(x=>x.name=="Continuar" || x.name=="Entrar na vila" || x.name=="Avançar");
                Assert.That(next,Is.Not.Null,"No next button at "+controller.Run.page);
                next.onClick.Invoke(); yield return null;
            }
            Assert.That(controller.Run.page,Is.EqualTo(page));
        }

        [UnityTest]
        public IEnumerator AvailableCloseUpsFollowSpeakerAndEquipment()
        {
            yield return Load(); controller.Begin(CombatantId.Mage, 12);
            var run = controller.Run;
            string PortraitName() => DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>().sprite.name;
            run.page = StoryPage.Rescue; run.dialogue = 4; controller.Render();
            Assert.That(PortraitName(), Does.StartWith("goblin_close_up"));
            run.dialogue = 2; run.equipment = true; controller.Render();
            Assert.That(PortraitName(), Does.StartWith("mage_flame_cloak_close_up"));
            run.page = StoryPage.LakeOfTears; run.dialogue = 3; controller.Render();
            Assert.That(PortraitName(), Does.StartWith("lady_of_the_lake_close_up"));
            run.page = StoryPage.Courtyard; run.courtyardTalked = true; run.dialogue = 0; controller.Render();
            Assert.That(PortraitName(), Does.StartWith("knight_close_up"));
            run.page = StoryPage.WerewolfEmergence; run.dialogue = 1; controller.Render();
            Assert.That(DialogueBox.Find("DialoguePage"), Is.Not.Null);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            Assert.That(content.skeletonCloseUp.name, Does.StartWith("skeleton_close_up"));
        }

        [UnityTest]
        public IEnumerator DialogueReservesSpaceWithoutMovingSceneOrCoveringButtons()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run; run.page = StoryPage.Rescue; run.dialogue = 0; controller.Render();
            Canvas.ForceUpdateCanvases();
            var scene = (RectTransform)view.SceneArea.parent;
            var menu = view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "Information");
            var sceneMin = scene.anchorMin; var sceneMax = scene.anchorMax;
            var menuMin = menu.anchorMin; var menuMax = menu.anchorMax;
            var box = DialogueBox;
            Assert.That(box.Find("PortraitFrame"), Is.Null);
            run.dialogue = 1; controller.Render(); Canvas.ForceUpdateCanvases();
            scene = (RectTransform)view.SceneArea.parent;
            menu = view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "Information");
            box = DialogueBox;
            Assert.That(scene.anchorMin, Is.EqualTo(sceneMin)); Assert.That(scene.anchorMax, Is.EqualTo(sceneMax));
            Assert.That(menu.anchorMin, Is.EqualTo(menuMin)); Assert.That(menu.anchorMax, Is.EqualTo(menuMax));
            var boxCorners = new Vector3[4]; var sceneCorners = new Vector3[4]; var menuCorners = new Vector3[4];
            box.GetWorldCorners(boxCorners); scene.GetWorldCorners(sceneCorners); menu.GetWorldCorners(menuCorners);
            Assert.That(boxCorners[0].x < sceneCorners[2].x && boxCorners[2].x > sceneCorners[0].x &&
                boxCorners[0].y < sceneCorners[2].y && boxCorners[2].y > sceneCorners[0].y, Is.False);
            if (view.Portrait) Assert.That(boxCorners[0].y, Is.GreaterThanOrEqualTo(menuCorners[1].y));
            else Assert.That(boxCorners[0].y, Is.GreaterThanOrEqualTo(menuCorners[1].y));
            Assert.That(view.SceneArea.rect.width, Is.EqualTo(view.SceneArea.rect.height).Within(1));
            if (view.Portrait) Assert.That(box.rect.height, Is.GreaterThanOrEqualTo(100));
            else Assert.That(box.rect.width, Is.EqualTo(GameTypography.Large ? 464 : 420).Within(1));
            AssertDialogueDoesNotCoverButtons();
            Assert.That(box.Find("PortraitFrame"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator TextSizeControlEnlargesReadableButtonsAndPreservesTheirTouchArea()
        {
            var original = GameTypography.Large;
            if (original) GameTypography.Toggle();
            try
            {
                yield return Load();
                Button StartButton() => view.GetComponentsInChildren<Button>().Single(button => button.name == "Escolher protagonista");
                var originalSize = StartButton().GetComponentInChildren<Text>().fontSize;
                Click("Texto grande · desligado");
                Canvas.ForceUpdateCanvases();
                var enlarged = StartButton();
                var label = enlarged.GetComponentInChildren<Text>();
                Assert.That(label.font, Is.SameAs(GameTypography.Readable));
                Assert.That(label.fontSize, Is.GreaterThan(originalSize));
                Assert.That(label.resizeTextForBestFit, Is.False);
                Assert.That(((RectTransform)enlarged.transform).rect.height, Is.GreaterThanOrEqualTo(44));
                AssertButtonsDoNotOverlap();
            }
            finally
            {
                if (GameTypography.Large != original) GameTypography.Toggle();
            }
        }

        [UnityTest]
        public IEnumerator LibraryDisplaysSevenInvestigableShelvesAndTheSeparateStand()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run; run.page = StoryPage.Library; run.libraryShelves = new[] { 0, 1, 2, 3, 4, 5, 6 };
            controller.Render();
            for (var i = 1; i <= 7; i++)
                Assert.That(view.GetComponentsInChildren<Button>().Count(x => x.name == "Estante " + i), Is.EqualTo(1));
            var stand = AssetDatabase.LoadAllAssetsAtPath("Assets/IronTournament/Art/Objects/items/live_library_book_stand.png").OfType<Sprite>().OrderByDescending(x => x.rect.width * x.rect.height).First();
            Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(x => x.sprite == stand), Is.True);
        }

        [UnityTest]
        public IEnumerator RelicChamberTransitionsReuseTheDoorAndTheGuardiansTreasure()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var settingsType = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(settingsType, true);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var store = new StorySaveStore(Prefix);
            void ResumeAtEnd(StoryPage page, string dialogue)
            {
                settingsType.GetField("Page", instance).SetValue(settings, page);
                var run = (StoryRun)settingsType.GetMethod("Build", instance).Invoke(settings, new object[] { content });
                run.dialogue = content.Dialogue(dialogue).Length;
                Assert.That(store.Save(run), Is.True);
                typeof(StoryProofController).GetMethod("Home", instance).Invoke(controller, null);
                Click("Continuar");
            }

            ResumeAtEnd(StoryPage.ReunificationEntrance, "reunification");
            yield return null;
            Assert.That(view.SceneArea.GetComponentsInChildren<RawImage>().Count(image => image.texture == content.reunionChamber.texture), Is.EqualTo(2));
            var deadline = Time.realtimeSinceStartup + 4;
            while (controller.Run.page == StoryPage.ReunificationEntrance && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.TreasureEntrance));

            ResumeAtEnd(StoryPage.GuardianJudgment, "guardianJust");
            yield return null;
            var pile = content.Art(CombatantId.TreasureGuardian).down[1];
            Assert.That(view.SceneArea.GetComponentsInChildren<RawImage>().Count(image => image.texture == pile.texture), Is.EqualTo(4));
            deadline = Time.realtimeSinceStartup + 4;
            while (controller.Run.page == StoryPage.GuardianJudgment && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.GuardianBattle));
        }

        [UnityTest]
        public IEnumerator SecondCampaignSacrificeResumesInTheLightAndHealsBeforeTheRematch()
        {
            yield return Load();
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var settingsType = typeof(StoryProofController).Assembly.GetType("IronTournament.Bootstrap.StoryDevelopmentScenario");
            var settings = Activator.CreateInstance(settingsType, true);
            settingsType.GetField("Page", instance).SetValue(settings, StoryPage.PassageThreat);
            settingsType.GetField("SecondCampaign", instance).SetValue(settings, true);
            settingsType.GetField("PrisonRoute", instance).SetValue(settings, false);
            settingsType.GetField("Guardian", instance).SetValue(settings, GuardianDisposition.Pragmatic);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var run = (StoryRun)settingsType.GetMethod("Build", instance).Invoke(settings, new object[] { content });
            run.necromancerFirstDefeated = true;
            run.dialogue = content.Dialogue("secondNecromancerCaptive").Length;
            var store = new StorySaveStore(Prefix);
            Assert.That(store.Save(run), Is.True);
            var home = typeof(StoryProofController).GetMethod("Home", instance);
            home.Invoke(controller, null);
            Click("Continuar");
            var capture = view.SceneArea.GetComponentsInChildren<Image>().Select(image => image.sprite);
            Assert.That(capture, Does.Contain(content.capturedVampire));
            Assert.That(capture, Does.Contain(content.necromancerCaptureEnergy));
            Click("Sacrificar-se");
            Assert.That(controller.Run.finaleHealth, Is.EqualTo(1));
            Click("Continuar");
            var deadline = Time.realtimeSinceStartup + 9f;
            while (controller.Run.dialogue == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.dialogue, Is.EqualTo(1));

            home.Invoke(controller, null);
            Click("Continuar");
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.sacrificeLightBeam));
            while (controller.Run.dialogue < 5) Click("Continuar");
            Click("Continuar");
            deadline = Time.realtimeSinceStartup + 4f;
            while (controller.Run.dialogue == 5 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.Run.dialogue, Is.EqualTo(6));
            yield return AdvanceTo(StoryPage.FinaleBattle);
            Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.Necromancer));
            Assert.That(controller.ActiveBattle.State.Hero.CurrentHealth,
                Is.EqualTo(controller.ActiveBattle.State.Hero.Stats.MaximumHealth));
        }

        [UnityTest]
        public IEnumerator GuardianQuestionPresentsAllThreeChoices()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run; run.page = StoryPage.GuardianQuestions;
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var rect = view.GetComponent<RectTransform>();
            var wasLarge = GameTypography.Large;
            string[] Choices() => view.GetComponentsInChildren<Button>()
                .Where(x => x.name != "Inventário").Select(x => x.GetComponentInChildren<Text>().text).ToArray();
            try
            {
                foreach (var (width, height) in new[] { (360, 640), (1280, 720) })
                foreach (var large in new[] { false, true })
                {
                    if (GameTypography.Large != large) GameTypography.Toggle();
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                    int[] previous = null;
                    for (var i = 0; i < content.Script.guardianQuestions.Length; i++)
                    {
                        run.guardianAnswers = new int[i];
                        controller.Render();
                        Canvas.ForceUpdateCanvases();
                        var answers = content.Script.guardianQuestions[i].answers;
                        var choices = Choices();
                        Assert.That(choices, Is.EquivalentTo(answers));
                        var information = view.GetComponentsInChildren<ScrollRect>().Single(scroll => scroll.name == "Information");
                        Assert.That(information.viewport.rect.height, Is.GreaterThanOrEqualTo(information.content.rect.height));
                        foreach (var label in information.GetComponentsInChildren<Button>().Select(x => x.GetComponentInChildren<Text>()))
                            Assert.That(label.rectTransform.rect.height, Is.GreaterThanOrEqualTo(label.preferredHeight), label.text);
                        var positions = answers.Select(answer => Array.IndexOf(choices, answer)).ToArray();
                        if (previous != null)
                            for (var option = 0; option < positions.Length; option++)
                                Assert.That(positions[option], Is.Not.EqualTo(previous[option]));
                        Click("Inventário"); Click("Voltar");
                        Assert.That(Choices(), Is.EqualTo(choices));
                        previous = positions;
                    }
                }
            }
            finally
            {
                if (GameTypography.Large != wasLarge) GameTypography.Toggle();
            }
        }

        [UnityTest]
        public IEnumerator PrisonCellKeepsTheFindBehindTheGateAndTheHeroInFront()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run;
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            run.page = StoryPage.SoulsCell;
            run.activeCell = 2;
            foreach (var gate in new[] { content.prisonScenes[2], content.openCellGate })
            {
                controller.Render();
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.prisonScenes[5]));
                var layers = view.SceneArea.GetComponentsInChildren<Image>().Skip(1).Select(image => image.sprite);
                Assert.That(layers, Is.EqualTo(new[] { content.ripostePage, gate, content.warriorPoses[1] }));
                Assert.That(view.SceneArea.GetChild(0).GetComponent<RectTransform>().anchorMax.y, Is.GreaterThan(.35f));
                run.prisonOpened |= 1 << run.activeCell;
            }
        }

        [UnityTest]
        public IEnumerator PrisonScalesItsActorsToTheCellAndTheBridge()
        {
            yield return Load();
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var devourer = content.Art(CombatantId.HumanDevourer);
            Image[] Actors() => view.SceneArea.GetComponentsInChildren<Image>().Where(image => image.name == "Actor").ToArray();
            float Height(Image actor) => actor.rectTransform.anchorMax.y - actor.rectTransform.anchorMin.y;

            foreach (var hero in new[] { CombatantId.Warrior, CombatantId.Mage })
            {
                controller.Begin(hero, 12);
                var run = controller.Run;
                run.page = StoryPage.PrisonerIntro;
                run.dialogue = 0;
                controller.Render();
                var sitting = Actors()[0];
                Assert.That(sitting.sprite, Is.EqualTo(content.prisonScenes[8]));
                var sittingHeight = Height(sitting);

                run.dialogue = 6;
                controller.Render();
                var standing = Actors()[0];
                var cellHero = Actors()[1];
                var cellHeroHeight = Height(cellHero);
                Assert.That(standing.sprite, Is.EqualTo(content.prisonScenes[9]));
                Assert.That(Height(standing), Is.GreaterThan(sittingHeight).And.GreaterThanOrEqualTo(.42f));
                Assert.That(cellHeroHeight, Is.GreaterThan(.42f));
                Assert.That(standing.transform.GetSiblingIndex(), Is.LessThan(view.SceneArea.Find("Grades").GetSiblingIndex()));

                run.dialogue = 13;
                controller.Render();
                var attack = Actors().Single(actor => actor.sprite == devourer.attack[1]);
                var closeDevourerHeight = Height(attack);
                Assert.That(closeDevourerHeight, Is.GreaterThan(cellHeroHeight));
                run.dialogue++;
                controller.Render();
                Assert.That(Actors().Select(actor => actor.sprite),
                    Is.EqualTo(new[] { devourer.combat[1], content.Art(hero).idle[1] }));

                run.page = StoryPage.SoulsPrison;
                controller.Render();
                var overviewHero = Actors().Single();
                Assert.That(Height(overviewHero), Is.LessThan(cellHeroHeight / 3));
                Assert.That(overviewHero.rectTransform.anchorMin.y, Is.InRange(.23f, .31f));

                run.page = StoryPage.DevourerIntro;
                run.dialogue = 0;
                controller.Render();
                var bridgeActors = Actors();
                Assert.That(bridgeActors.Select(actor => actor.sprite),
                    Is.EqualTo(new[] { devourer.combat[1], content.Art(hero).idle[3] }));
                Assert.That(Height(bridgeActors[0]), Is.LessThan(closeDevourerHeight / 2).And.GreaterThan(Height(bridgeActors[1])));
                Assert.That(bridgeActors[0].rectTransform.anchorMin.y, Is.GreaterThan(bridgeActors[1].rectTransform.anchorMin.y));
                Assert.That(bridgeActors.All(actor => actor.preserveAspect), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator DevourerBreaksTheGateBeforeFallingAndKeepsHisFirstCampaignPortrait()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 12);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var run = controller.Run;
            run.page = StoryPage.DevourerAfter;
            run.dialogue = 0;
            controller.Render();
            var background = view.SceneArea.GetComponent<Image>();
            Assert.That(background.sprite, Is.EqualTo(content.prisonScenes[1]));
            Assert.That(view.GetComponentsInChildren<Button>().All(button => !button.interactable), Is.True);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(background.sprite, Is.EqualTo(content.prisonScenes[10]));
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.interactable), Is.True);

            controller.Render();
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.prisonScenes[10]));
            run.dialogue = 2;
            controller.Render();
            Image[] Actors() => view.SceneArea.GetComponentsInChildren<Image>().Where(image => image.name == "Actor").ToArray();
            var charging = Actors()[0];
            var dodging = Actors()[1];
            var start = dodging.rectTransform.anchorMin;
            Assert.That(charging.sprite, Is.EqualTo(content.Art(CombatantId.HumanDevourer).attack[1]));
            yield return new WaitForSecondsRealtime(1.95f);
            Assert.That(Actors(), Is.EqualTo(new[] { dodging }));
            Assert.That(dodging.rectTransform.anchorMin.x, Is.LessThan(start.x));
            controller.Render();
            Assert.That(Actors().Length, Is.EqualTo(1));

            run.dialogue = 3;
            controller.Render();
            Assert.That(DialogueBox.GetComponentsInChildren<Image>().Select(image => image.sprite), Does.Contain(content.devourerCloseUp));
        }

        [UnityTest]
        public IEnumerator EquippedHeroesKeepTheirSpriteOnStaticVillageAndForestArt()
        {
            yield return Load();
            foreach (var hero in new[] { CombatantId.Warrior, CombatantId.Mage })
            {
                controller.Begin(hero, 12);
                var run = controller.Run;
                run.page = StoryPage.Village;
                run.equipment = true;
                run.mirrorShield = hero == CombatantId.Warrior;
                controller.Render();
                var path = hero == CombatantId.Warrior ? "Warrior/Sword_Shield/Idle/rotations/north.png" : "Mage/Flame_Cloak/Idle/rotations/north.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/IronTournament/Art/Characters/" + path);
                Assert.That(view.SceneArea.GetComponent<IsometricVillageScene>(), Is.Null);
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(i => i.sprite == sprite), Is.True, path);
                run.page = StoryPage.Approach;
                controller.Render();
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(i => i.sprite == sprite), Is.True, path);
            }
        }

        [UnityTest]
        public IEnumerator CrystalRevealsLettersAndTheFixedDangerousGrave()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run; run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.page = StoryPage.Graveyard; run.skeletonTrigger = 3;
            var ordinary = Enumerable.Range(0, 6).Where(i => run.graves[i] >= (int)GraveContent.Rosary && run.graves[i] != (int)GraveContent.Empty).Take(2).ToArray();
            run.gravesVisited = (1 << ordinary[0]) | (1 << ordinary[1]);
            controller.Render();
            var neutral = Enumerable.Range(0, 6).Select(i =>
                view.GetComponentsInChildren<Button>().Single(x => x.name == "Túmulo " + (i + 1)).image.color).ToArray();
            run.crystal = true;
            run.skeletonGraveNumber = Array.FindIndex(run.graves, x => x == (int)GraveContent.Empty) + 1;
            controller.Render();
            for (var i = 0; i < 6; i++)
            {
                var button = view.GetComponentsInChildren<Button>().Single(x => x.name == "Túmulo " + (i + 1));
                var visited = (run.gravesVisited & (1 << i)) != 0;
                var letter = run.graves[i] == (int)GraveContent.LucyLetter || run.graves[i] == (int)GraveContent.SamuelLetter;
                var danger = !visited && i + 1 == run.skeletonGraveNumber;
                Assert.That(button.GetComponentsInChildren<Image>().Any(x => x.name == "InvestigationEye" && x.sprite != null), Is.True);
                Assert.That(button.GetComponentsInChildren<Text>().Any(x => x.text.Contains("Examinar")), Is.False);
                if (danger) Assert.That(button.image.color.r, Is.GreaterThan(button.image.color.b));
                else if (!visited && letter) Assert.That(button.image.color.b, Is.GreaterThan(button.image.color.r));
                else Assert.That(button.image.color, Is.EqualTo(neutral[i]));
            }
            run.skeletonAppeared = true; run.activeGrave = run.skeletonGraveNumber - 1; controller.Render();
            var dangerButton = view.GetComponentsInChildren<Button>().Single(x => x.name == "Túmulo " + run.skeletonGraveNumber);
            Assert.That(dangerButton.image.color, Is.EqualTo(neutral[run.skeletonGraveNumber - 1]));
            var letterSlot = Array.FindIndex(run.graves, x => x == (int)GraveContent.LucyLetter);
            var letterButton = view.GetComponentsInChildren<Button>().Single(x => x.name == "Túmulo " + (letterSlot + 1));
            Assert.That(letterButton.image.color.b, Is.GreaterThan(letterButton.image.color.r));
            run.gravesVisited |= 1 << letterSlot; controller.Render();
            letterButton = view.GetComponentsInChildren<Button>().Single(x => x.name == "Túmulo " + (letterSlot + 1));
            Assert.That(letterButton.image.color, Is.EqualTo(neutral[ordinary[0]]));
        }

        [UnityTest]
        public IEnumerator LayoutOrientationFollowsTheGameCanvas()
        {
            yield return Load();
            var rect = view.GetComponent<RectTransform>();
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 360);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 640);
            Assert.That(view.Portrait, Is.True);
            view.Draw(null, "Teste", "");
            Assert.That(view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "ContextBar").anchorMin.x, Is.Zero);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1280);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 720);
            Assert.That(view.Portrait, Is.False);
            view.Draw(null, "Teste", "");
            Assert.That(view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "ContextBar").anchorMin.x, Is.GreaterThan(.55f));
        }

        [UnityTest]
        public IEnumerator WarriorAttributesShowTheRequestedDescription()
        {
            yield return Load();
            Click("Escolher protagonista");
            view.GetComponentsInChildren<Button>().First(x => x.name == "Ver atributos").onClick.Invoke();
            var text = view.GetComponentsInChildren<Text>().Select(x => x.text).ToArray();
            Assert.That(text, Does.Contain("HP 150 · ATQ 28 · DEF 20\nUm combatente experiênte, calejado pelos longos anos de batalhas. Resistente, porém suceptível à defesas fortes."));
        }

        [UnityTest]
        public IEnumerator MageAttributesShowTheRequestedDescription()
        {
            yield return Load();
            Click("Escolher protagonista");
            view.GetComponentsInChildren<Button>().Last(x => x.name == "Ver atributos").onClick.Invoke();
            var text = view.GetComponentsInChildren<Text>().Select(x => x.text).ToArray();
            Assert.That(text, Does.Contain("HP 120 · ATQ 30 · DEF 5\nJovem e pronto para testar seus conhecimentos arcanos. Poderoso, porém vulnerável."));
        }

        [UnityTest]
        public IEnumerator ProtagonistSelectionReservesTheBandForConfirmation()
        {
            yield return Load();
            bool HasBand() => view.GetComponentsInChildren<RectTransform>().Any(x => x.name == "ContextBar");
            Assert.That(HasBand(), Is.False);
            Click("Escolher protagonista");
            Assert.That(HasBand(), Is.False);
            Click("Guerreiro");
            Assert.That(HasBand(), Is.True);
            Assert.That(view.GetComponentsInChildren<Text>().Any(x => x.text.StartsWith("Confirmar este protagonista?")), Is.True);
        }

        [UnityTest]
        public IEnumerator StatueSpeechShowsItsBackgroundAndPaginatesAtTwoLines()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 12);
            var run = controller.Run;
            run.page = StoryPage.AnteroomAfterLibrary;
            run.dialogue = 8;
            controller.Render();
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("ephemeral_anteroom_statue"));
            var page = DialogueBox.GetComponentsInChildren<Text>().Single(x => x.name == "DialoguePage");
            var next = view.GetComponentsInChildren<Button>().Single(x => x.name == "Continuar");
            next.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            Assert.That(page.cachedTextGenerator.lineCount, Is.InRange(1, 2));
            var first = page.text;
            next.onClick.Invoke();
            Assert.That(page.text.Length, Is.LessThanOrEqualTo(1));
            Assert.That(run.dialogue, Is.EqualTo(8));
            next.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            Assert.That(page.cachedTextGenerator.lineCount, Is.InRange(1, 2));
            Assert.That(page.text, Is.Not.EqualTo(first));
        }

        [UnityTest]
        public IEnumerator OpeningNarrationAppearsDirectlyOnBlack()
        {
            yield return Load();
            var openingText = view.GetComponentsInChildren<Text>().Select(x => x.text).ToArray();
            Assert.That(openingText, Does.Contain("Até que o último caia"));
            Assert.That(openingText, Does.Not.Contain("CAPÍTULO I\nA VILA"));
            Assert.That(openingText, Does.Not.Contain("Uma jornada. Duas classes. Suas escolhas."));
            Assert.That(openingText, Does.Not.Contain("A JORNADA"));
            Assert.That(openingText, Does.Not.Contain("Escolha seu protagonista e descubra o que restou da vila."));
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("opening_title_image"));
            Assert.That(UnityEngine.Object.FindAnyObjectByType<AudioListener>(), Is.Not.Null);
            var button = view.GetComponentsInChildren<Button>().Single(x => x.name == "Escolher protagonista");
            Assert.That(button.image.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(button.image.sprite.border.x, Is.GreaterThan(0));
            button.onClick.Invoke();
            Assert.That(view.GetComponent<AudioSource>(), Is.Not.Null);
            foreach (var sound in new[] { "UiClick", "Inspect", "Blade", "Arcane", "Shield", "StoneTurn", "Portal",
                "ChildTheme", "DammedVillage", "BoneForest", "TheLake", "CavesOfDispair", "TheVerticalPrison",
                "TheOtherSide", "Rebirth", "TheDemonKing", "MainThemeLullaby" })
                Assert.That(Resources.Load<AudioClip>("StoryAudio/" + sound), Is.Not.Null, sound);
            controller.Begin(CombatantId.Warrior, 12);
            Assert.That(view.SceneArea.Find("CinematicNarration"), Is.Not.Null);
            Assert.That(view.SceneArea.GetComponent<Image>().color, Is.EqualTo(Color.black));
            Assert.That(view.GetComponentsInChildren<RectTransform>().Any(x => x.name == "ContextBar"), Is.False);
            yield return AdvanceTo(StoryPage.Arrival);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("village_distant_view"));
            yield return AdvanceTo(StoryPage.Village);
            Assert.That(view.SceneArea.GetComponent<Image>().color, Is.EqualTo(Color.white));
        }

        [UnityTest]
        public IEnumerator SoundtrackFadesAndKeepsTwoSilentSecondsWhenTheRequestedTrackChanges()
        {
            yield return Load();
            view.SetAmbience("DammedVillage");
            var music = view.GetComponents<AudioSource>().Single();
            Assert.That(music.loop, Is.True);
            var deadline = Time.realtimeSinceStartup + 4f;
            while (music.clip == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(music.clip?.name, Is.EqualTo("DammedVillage"));
            var fadeInStart = Time.realtimeSinceStartupAsDouble;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(music.volume, Is.InRange(.07f, .16f));
            deadline = Time.realtimeSinceStartup + 2.5f;
            while (music.volume < .22f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(music.volume, Is.EqualTo(.22f));
            Assert.That(Time.realtimeSinceStartupAsDouble - fadeInStart, Is.GreaterThanOrEqualTo(2.85));

            var fadeOutStart = Time.realtimeSinceStartupAsDouble;
            view.SetAmbience("BoneForest");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(music.clip?.name, Is.EqualTo("DammedVillage"));
            Assert.That(music.volume, Is.InRange(.07f, .16f));
            deadline = Time.realtimeSinceStartup + 2.5f;
            while (music.clip != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(music.clip, Is.Null);
            var silentSince = Time.realtimeSinceStartupAsDouble;
            Assert.That(silentSince - fadeOutStart, Is.GreaterThanOrEqualTo(2.85));
            view.SetAmbience(null);
            yield return null;
            view.SetAmbience("TheDemonKing");
            deadline = Time.realtimeSinceStartup + 3f;
            while (music.clip == null && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(music.volume, Is.Zero);
                yield return null;
            }
            Assert.That(Time.realtimeSinceStartupAsDouble - silentSince, Is.GreaterThanOrEqualTo(1.95));
            Assert.That(music.clip?.name, Is.EqualTo("TheDemonKing"));
            Assert.That(music.volume, Is.LessThan(.22f));
        }

        [UnityTest]
        public IEnumerator StoryPresentsNarrationDialogueHealthAndChoiceHierarchy()
        {
            yield return Load(); controller.Begin(CombatantId.Mage,12); yield return AdvanceTo(StoryPage.Village);
            Click("Casa 1");
            Assert.That(DialogueBox.GetComponentsInChildren<Text>().Any(t => t.text == "Investigar"), Is.True);
            Assert.That(view.SceneArea.GetComponentsInChildren<Text>().Any(t => t.text == "Investigar"), Is.False);
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text.Contains("campanha")), Is.False);
            var choices = view.GetComponentsInChildren<Button>();
            Assert.That(choices.Single(x => x.name == "Inventário").image.sprite,
                Is.Not.EqualTo(choices.Single(x => x.name == "Voltar à vila").image.sprite));
            Click("Voltar à vila");
            var portrait = DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>();
            Assert.That(portrait.sprite.name, Is.EqualTo("forest_cold_close_up"));
            ContinueFirstCry();
            portrait = DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>();
            Assert.That(portrait.sprite.name, Does.StartWith("mage_standard_close_up"));
            AssertDialogueDoesNotCoverButtons();
            Click("Investigar agora"); yield return AdvanceTo(StoryPage.Rescue);
            Assert.That(DialogueBox.Find("PortraitFrame"), Is.Null);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("swamp_clearing"));
            var actors = view.SceneArea.GetComponentsInChildren<Image>().Where(x => x.name == "Actor").ToArray();
            Assert.That(actors[2].sprite, Is.EqualTo(AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/IronTournament/Art/Characters/Village_Child/scared/rotations/west.png")));
            var goblin = (RectTransform)actors[1].transform;
            var child = (RectTransform)actors[2].transform;
            var goblinBody = (goblin.anchorMax.y - goblin.anchorMin.y) * 30f / actors[1].sprite.rect.height;
            Assert.That((child.anchorMax.y - child.anchorMin.y) / goblinBody, Is.EqualTo(1f).Within(.001f));
            Click("Continuar"); yield return null;
            portrait = DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>();
            Assert.That(portrait.sprite.name, Is.EqualTo("village_child_close_up"));
            Click("Continuar"); yield return null;
            portrait = DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>();
            Assert.That(portrait.sprite.name, Does.StartWith("mage_standard_close_up"));
            var dialogueBand = (RectTransform)DialogueBox.parent;
            var bandMin = dialogueBand.anchorMin;
            var bandMax = dialogueBand.anchorMax;
            yield return AdvanceTo(StoryPage.Battle);
            RectTransform ContextBar() => view.GetComponentsInChildren<RectTransform>().Single(x => x.name == "ContextBar");
            RectTransform GoblinBar() => (RectTransform)ContextBar().Find("Health_Goblin/HealthTrack/HealthInterior/HealthFill");
            Assert.That(ContextBar().anchorMin.x, Is.EqualTo(bandMin.x));
            Assert.That(ContextBar().anchorMax.x, Is.EqualTo(bandMax.x));
            Assert.That(ContextBar().Find("Health_Mago"), Is.Not.Null);
            Assert.That(GoblinBar().anchorMax.x, Is.EqualTo(1f));

            actors = view.SceneArea.GetComponentsInChildren<Image>().Where(x => x.name == "Actor").ToArray();
            var heroBefore = controller.ActiveBattle.State.Hero.CurrentHealth;
            var goblinBefore = controller.ActiveBattle.State.Opponent.CurrentHealth;
            controller.SubmitBattle(AbilityId.BasicAttack);
            var opponent = controller.ActiveBattle.State.Opponent;
            var heroLoss = heroBefore - controller.ActiveBattle.State.Hero.CurrentHealth;
            var goblinLoss = goblinBefore - opponent.CurrentHealth;
            Assert.That(heroLoss, Is.Positive);
            Assert.That(goblinLoss, Is.Positive);
            var heroHit = false;
            var goblinHit = false;
            var deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline && actors[0] != null)
            {
                var feedback = view.SceneArea.Find("DamageFeedback");
                if (feedback != null)
                {
                    var message = feedback.GetComponent<Text>().text;
                    if (actors[0].color != Color.white)
                    {
                        Assert.That(message, Does.EndWith($"−{heroLoss} HP"));
                        heroHit = true;
                    }
                    if (actors[1].color != Color.white)
                    {
                        Assert.That(message, Does.EndWith($"−{goblinLoss} HP"));
                        goblinHit = true;
                    }
                }
                yield return null;
            }
            Assert.That(heroHit && goblinHit, Is.True);
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.Battle));
            Assert.That(view.SceneArea.Find("DamageFeedback"), Is.Null);
            var goblinBar = GoblinBar();
            var label = ContextBar().Find("Health_Goblin/HealthTrack/HealthValue").GetComponent<Text>();
            Assert.That(label.text, Does.Contain(opponent.CurrentHealth.ToString()));
            Assert.That(goblinBar.anchorMax.x, Is.EqualTo((float)opponent.CurrentHealth / opponent.Stats.MaximumHealth).Within(.001f));
            view.SetHealth(label, 0, 100);
            Assert.That(goblinBar.anchorMax.x, Is.EqualTo(0f));
            view.SetHealth(label, 50, 100);
            Assert.That(goblinBar.anchorMax.x, Is.EqualTo(.5f));
            Assert.That(label.text, Is.EqualTo("HP 50/100"));

            var remaining = opponent.CurrentHealth;
            controller.SubmitBattle(AbilityId.BasicAttack);
            deadline = Time.realtimeSinceStartup + 2f;
            while (view.SceneArea.Find("DamageFeedback") == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            var lethalHit = view.SceneArea.Find("DamageFeedback");
            Assert.That(lethalHit, Is.Not.Null);
            Assert.That(lethalHit.GetComponent<Text>().text, Does.EndWith($"−{remaining} HP"));
            Assert.That(GoblinBar().anchorMax.x, Is.Zero);
            while (controller.Run.page == StoryPage.Battle && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(controller.Run.page, Is.EqualTo(StoryPage.AfterBattle));
        }

        [UnityTest]
        public IEnumerator WarriorKeepsHisDefensivePoseThroughTheOpponentAttack()
        {
            yield return Load();
            controller.Begin(CombatantId.Warrior, 12);
            controller.Run.page = StoryPage.Battle;
            controller.Render();
            var battle = controller.ActiveBattle;
            var hp = battle.State.Hero.CurrentHealth;
            Click("Inventário");
            Assert.That(view.GetComponentsInChildren<Text>().Any(x => x.text.Contains($"HP: {hp} ·")), Is.True);
            Click("Voltar");
            Assert.That(controller.ActiveBattle, Is.SameAs(battle));
            var actors = view.SceneArea.GetComponentsInChildren<Image>().Where(x => x.name == "Actor").ToArray();
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var defense = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/IronTournament/Art/Characters/Warrior/Standard/Static/Defending/rotations/north-east.png");
            Assert.That(defense, Is.Not.Null);
            controller.SubmitBattle(AbilityId.Guard);
            Assert.That(actors[0].sprite, Is.EqualTo(defense));
            var goblinAttack = content.Art(CombatantId.Goblin).attack[1];
            var deadline = Time.realtimeSinceStartup + 2;
            while (actors[1] != null && actors[1].sprite != goblinAttack && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(actors[1], Is.Not.Null);
            Assert.That(actors[1].sprite, Is.EqualTo(goblinAttack));
            Assert.That(actors[0].sprite, Is.EqualTo(defense));
            while (actors[0] != null && Time.realtimeSinceStartup < deadline) yield return null;
            var hero = view.SceneArea.GetComponentsInChildren<Image>().First(x => x.name == "Actor");
            Assert.That(hero.sprite, Is.EqualTo(content.Art(CombatantId.Warrior).combat[0]));
        }

        [UnityTest]
        public IEnumerator MissionLetterUnlocksTheHiddenEquipmentInTheHouse()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 42);
            yield return AdvanceTo(StoryPage.Village);
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>(true).Count(x => x.name.StartsWith("Casa ")), Is.EqualTo(5));
            Assert.That(view.GetComponentsInChildren<Button>().Any(x => x.name == "Carta da Missão"), Is.False);
            Click("Inventário"); Click("Documentos"); Click("Carta da Missão"); Click("Ler");
            Assert.That(view.SceneArea.name, Is.EqualTo("Letter"));
            while (!controller.Run.missionLetterRead) Click("Continuar");
            Assert.That(view.GetComponentsInChildren<Button>().Any(x => x.name == "Carta da Missão"), Is.False);
            controller.Run.missionLetterRead = false;
            Click("Casa " + (Array.IndexOf(controller.Run.houses, 0) + 1));
            Assert.That(view.GetComponentsInChildren<Button>().Any(x => x.name == "Buraco no chão"), Is.False);
            Click("Inventário"); Click("Documentos"); Click("Carta da Missão"); Click("Ler");
            Assert.That(view.SceneArea.name, Is.EqualTo("Letter"));
            while (!controller.Run.missionLetterRead) Click("Continuar");
            Assert.That(view.GetComponentsInChildren<Button>().Any(x => x.name == "Buraco no chão"), Is.True);
        }

        [UnityTest]
        public IEnumerator InventoryShowsCategoriesDetailsAndPages()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 42);
            yield return AdvanceTo(StoryPage.Village);
            var run = controller.Run;
            run.food = run.crystal = run.redKey = run.blueKey = run.purpleKey = true;
            run.goldKey = run.greenKey = run.ebonyKey = run.whiteKey = run.equipment = run.bestiary = true;
            Click("Inventário");
            AssertButtonsDoNotOverlap();
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Guerreiro") && t.text.Contains("HP:") && t.text.Contains("ATQ:") && t.text.Contains("DEF:")), Is.True);
            Assert.That(view.GetComponentsInChildren<Button>().Any(b => b.name == "Próxima"), Is.True);
            Click("Próxima");
            AssertButtonsDoNotOverlap();
            Assert.That(view.GetComponentsInChildren<Button>().Any(b => b.name == "Anterior"), Is.True);
            Click("Equipamentos"); Click("Espada do Caos · Equipado");
            AssertButtonsDoNotOverlap();
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Equipamento encontrado na vila")), Is.True);
            Click("Documentos");
            AssertButtonsDoNotOverlap();
            Assert.That(view.GetComponentsInChildren<Button>().Any(b => b.name == "Ler"), Is.True);
            Click("Bestiário"); Click("Ler"); view.CompleteText();
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Nenhuma criatura registrada.")), Is.True);
            while (view.GetComponentsInChildren<Button>().Any(b => b.name == "Continuar")) Click("Continuar");
            Click("Voltar");
            Assert.That(view.SceneArea.GetComponentsInChildren<Button>().Any(b => b.name.StartsWith("Casa ")), Is.True);
        }

        [UnityTest]
        public IEnumerator MazeSkipsUnbranchedTunnelsAndReportsTheirCombinedDamage()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 19);
            var run = controller.Run;
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            var hero = ContentMapper.BuildCombatant(content.warrior);
            var goblin = ContentMapper.BuildEncounter(content.goblin);
            var skeleton = ContentMapper.BuildEncounter(content.skeleton);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = StoryEncounter.Rewards(run, goblin)[0].Id; run.victoryHealth = 70;
            var player = new CombatantState(hero, hero.BaseStats);
            StoryEncounter.ApplyReward(run, goblin, player);
            run.rewardAttack = player.Stats.Attack; run.rewardDefense = player.Stats.Defense;
            run.skeletonTrigger = 4; run.gravesVisited = 7; run.activeGrave = 3;
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 40;
            run.page = StoryPage.SkeletonReward;
            StoryEncounter.ChooseSkeletonReward(run, skeleton, StoryEncounter.SkeletonRewards(run, skeleton)[0].Id, player);
            run.page = StoryPage.SkeletonFinished;
            run.EnterBridge(); run.bridgeFell = true; run.page = StoryPage.BridgeFall;
            run.ReachLake(); run.ReachWanderersStairs(); run.MeetGreaterSpecter();
            run.specterDefeated = true; run.specterHealth = 35; run.page = StoryPage.CatacombsEntrance;
            run.BeginCrackExploration();
            while (run.page == StoryPage.CatacombsCracks)
            {
                var next = Enumerable.Range(0, 6).First(i => (run.cracksVisited & (1 << run.cracks[i])) == 0);
                run.EnterCrack(next, new SeededRandomSource(1));
                if (run.page == StoryPage.CatacombsCrack) run.LeaveCrack();
            }
            run.EnterMindMaze(); controller.Render(); Click("Caminho 1");
            while (run.page == StoryPage.MindMazeAcid) Click("Continuar");
            Assert.That(run.mazeLocation, Is.EqualTo(MazeLocation.B));
            Assert.That(run.mazeHealth, Is.EqualTo(25));
            Assert.That(view.GetComponentsInChildren<Button>().Single(x => x.name == "Caminho 1").GetComponentInChildren<Text>().text, Is.EqualTo("1"));
            Click("Mapa");
            var map = view.SceneArea.parent.Find("MazeMap");
            Assert.That(map.Find("CurrentLocation"), Is.Not.Null);
            Assert.That(map.GetComponentsInChildren<Image>().Count(x => x.name == "Passage"), Is.EqualTo(1));
            Click("Voltar ao labirinto");
            Assert.That(run.mazeHealth, Is.EqualTo(25));
            Assert.That(DialogueBox.GetComponentsInChildren<Text>().Any(x => x.text.Contains("Ácido: -10 HP")), Is.True);
            Click("Caminho 2");
            Assert.That(run.mazeLocation, Is.EqualTo(MazeLocation.G));
            Assert.That(run.mazeHealth, Is.EqualTo(15));
            var restored = JsonUtility.FromJson<StoryRun>(JsonUtility.ToJson(run));
            restored.Validate(); Assert.That(restored.ExploredMazePassages(), Is.EqualTo(run.ExploredMazePassages()));
            Click("Mapa");
            map = view.SceneArea.parent.Find("MazeMap");
            Assert.That(map.GetComponentsInChildren<Image>().Count(x => x.name == "Passage"), Is.EqualTo(3));
            Assert.That(map.GetComponentsInChildren<Image>().Count(x => x.name == "VisitedLocation"), Is.EqualTo(3));
            Click("Inventário"); Click("Voltar");
            Assert.That(view.SceneArea.parent.Find("MazeMap"), Is.Not.Null);
            Click("Voltar ao labirinto");
            Assert.That(DialogueBox.GetComponentsInChildren<Text>().Any(x => x.text.Contains("Ácido: -10 HP")), Is.True);
            Click("Caminho 1");
            Assert.That(run.page, Is.EqualTo(StoryPage.MindMazeGameOver));
            Assert.That(run.mazeHealth, Is.Zero);
            run.page = StoryPage.MindMaze; run.mazeHealth = 15;
            run.cracksVisited |= 1 << (int)CrackContent.HealingPotion;
            run.crackItemsCollected |= 1 << (int)CrackContent.HealingPotion;
            run.healingPotion = true; controller.Render();
            Click("Inventário"); Click("Poção das Catacumbas · x1"); Click("Usar");
            Assert.That(run.mazeHealth, Is.EqualTo(55)); Assert.That(run.healingPotion, Is.False);
            Click("Voltar"); Assert.That(run.page, Is.EqualTo(StoryPage.MindMaze));
        }

        [UnityTest]
        public IEnumerator SpecialFindsDependOnClassAndVisitedHousesChangePlate()
        {
            foreach (var hero in new[] { CombatantId.Warrior, CombatantId.Mage })
            foreach (var house in new[] { 0, 1 })
            {
                yield return Load(); controller.Begin(hero, 42); yield return AdvanceTo(StoryPage.Village);
                var slot = Array.IndexOf(controller.Run.houses, house);
                var houseName = "Casa " + (slot + 1);
                var before = view.SceneArea.GetComponentsInChildren<Button>(true).Single(x => x.name == houseName).image.sprite;
                Click(houseName);
                var points = view.SceneArea.GetComponentsInChildren<Button>().Select(x => (RectTransform)x.transform).ToArray();
                foreach (var a in points) foreach (var b in points)
                {
                    if (a == b) continue;
                    Assert.That(a.anchorMin.x < b.anchorMax.x && a.anchorMax.x > b.anchorMin.x &&
                                a.anchorMin.y < b.anchorMax.y && a.anchorMax.y > b.anchorMin.y, Is.False);
                }
                controller.Run.missionLetterRead = true; controller.Render();
                Click("Buraco no chão"); view.CompleteText();
                var first = house == 0 ? "Você encontra uma espada antiga." : "Você encontra um manto antigo.";
                Assert.That(ReadDialogueBlock(), Is.EqualTo(first));
                Click("Continuar"); view.CompleteText();
                var compatible = (hero == CombatantId.Warrior) == (house == 0);
                var second = house == 0 ? (compatible ? "Ela é pesada, mas você consegue a levantar." : "Ela é pesada demais para você levantar.")
                    : (compatible ? "Ele está estranhamente quente, mas você o consegue pegar." : "Ele queima sua mão e você não consegue pegar ele.");
                Assert.That(ReadDialogueBlock(), Is.EqualTo(second));
                Assert.That(controller.Run.equipment, Is.EqualTo(compatible));
                Click("Continuar");
                if (compatible)
                {
                    view.CompleteText();
                    Assert.That(view.SceneArea.GetComponentsInChildren<Text>().Any(t => t.text.Contains("A Ordem e a Irmandade cairão")), Is.True);
                    Click("Continuar");
                }
                else Assert.That(view.GetComponentsInChildren<Button>().Any(x => x.name == "Buraco no chão"), Is.True);
                Click("Voltar à vila"); ContinueFirstCry(); Click("Continuar explorando");
                var visited = view.SceneArea.GetComponentsInChildren<Button>(true).Single(x => x.name == houseName);
                Assert.That(visited.image.sprite, Is.Not.SameAs(before));
                Assert.That(visited.GetComponentsInChildren<Text>(true).Any(text => text.text == "✓"), Is.True);
                Click(houseName); Assert.That(controller.Run.ExploredCount, Is.EqualTo(1));
            }
        }

        [UnityTest]
        public IEnumerator ChildKeepsCrystalWhenFoodIsUnavailableOrKept()
        {
            foreach (var hasFood in new[] { false, true })
            {
                yield return Load(); controller.Begin(CombatantId.Warrior, 417);
                var run = controller.Run; run.visited = 1; run.food = run.foodCollected = hasFood;
                run.page = StoryPage.Farewell; run.dialogue = 3; controller.Render();
                if (hasFood) { Assert.That(run.page, Is.EqualTo(StoryPage.Food)); Click("Guardar"); }
                Assert.That(run.page, Is.EqualTo(StoryPage.Farewell));
                Click("Continuar");
                Assert.That(run.page, Is.EqualTo(StoryPage.Exit));
                Assert.That(run.crystal, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator FoodCheckpointResumesCrystalDialogue()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 417);
            var run = controller.Run; run.visited = 1; run.foodCollected = run.foodGiven = true;
            run.page = StoryPage.Food; controller.Render();
            Assert.That(run.page, Is.EqualTo(StoryPage.Farewell));
            Assert.That(run.dialogue, Is.EqualTo(3));
            yield return AdvanceTo(StoryPage.Exit);
            Assert.That(run.crystal, Is.True);
        }

        [UnityTest]
        public IEnumerator FirstEncounterCanBeCompletedWithBothClasses()
        {
            foreach(var hero in new[] {CombatantId.Warrior,CombatantId.Mage})
            {
                yield return Load(); controller.Begin(hero,417);
                yield return AdvanceTo(StoryPage.Village);
                var run=controller.Run;
                var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
                var foodSlot=Array.IndexOf(run.houses,3);
                Click("Casa "+(foodSlot+1)); Click("Caldeirão");
                Assert.That(GainText(), Is.EqualTo("Porção de comida\nSopa de legumes."));
                Click("Inventário"); Click("Porção de comida · x1");
                Assert.That(view.GetComponentsInChildren<Text>().Any(label => label.text == "Porção de comida\nSopa de legumes."), Is.True);
                Click("Voltar");
                while(view.GetComponentsInChildren<Button>().Any(x=>x.name=="Continuar")) { Click("Continuar"); yield return null; }
                Click("Voltar à vila"); Assert.That(run.pendingCry,Is.True);
                ContinueFirstCry(); Click("Investigar agora"); yield return AdvanceTo(StoryPage.Battle);
                Assert.That(controller.ActiveBattle.State.Hero.Id,Is.EqualTo(hero));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("forest_combat_goblin_background"));
                for(var turn=0;turn<12 && run.page==StoryPage.Battle;turn++)
                { controller.SubmitBattle(AbilityId.BasicAttack); yield return new WaitForSecondsRealtime(1.8f); }
                Assert.That(run.page,Is.EqualTo(StoryPage.AfterBattle));
                yield return AdvanceTo(StoryPage.Reward);
                var rewards=view.GetComponentsInChildren<Button>().Where(x=>x.name!="Inventário").ToArray();
                Assert.That(rewards.Length,Is.EqualTo(2));
                foreach (var reward in rewards)
                    Assert.That(reward.GetComponentsInChildren<Text>().Length, Is.EqualTo(2), "Cada item deve exibir sua descrição.");
                rewards[0].onClick.Invoke();
                Assert.That(GainText(), Does.StartWith(rewards[0].name).And.Contain("Experiência: ATQ +2 · DEF +1"));
                yield return AdvanceTo(StoryPage.Food);
                Click("Entregar");
                yield return AdvanceTo(StoryPage.Finished);
                Assert.That(run.foodGiven,Is.True); Assert.That(run.food,Is.False);
                Assert.That(run.crystal,Is.True); Assert.That(run.reward,Is.Not.EqualTo(ItemId.None));
                var store=new StorySaveStore(Prefix); Assert.That(store.TryLoad(out var restored),Is.True);
                Assert.That(restored.page,Is.EqualTo(StoryPage.Finished)); Assert.That(restored.foodGiven,Is.True);
                Click("Continuar");
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("forest_cold_closed"));
                for (var i = 0; i < 3; i++) { Click("Continuar"); yield return null; }
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("forest_cold_clearing_distant"));
                yield return AdvanceTo(StoryPage.Graveyard);
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("forest_cold_clearing_graveyard"));
                while (!run.skeletonAppeared)
                {
                    var slot = Enumerable.Range(0, 6).First(i => (run.gravesVisited & (1 << i)) == 0);
                    Click("Túmulo " + (slot + 1));
                    if (run.page == StoryPage.Grave)
                    {
                        Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("coffin_opened_straight_view"));
                        Click("Voltar aos túmulos");
                    }
                    yield return null;
                }
                Assert.That(run.activeGrave + 1, Is.EqualTo(run.skeletonGraveNumber));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("forest_cold_skeleton_hand"));
                Assert.That(store.TryLoad(out restored), Is.True); Assert.That(restored.graves, Is.EqualTo(run.graves));
                Click("Enfrentar"); Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.Skeleton));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("forest_combat_skeleton_background"));
                Assert.That(controller.ActiveBattle.State.Hero.CurrentHealth, Is.EqualTo(run.victoryHealth));
                for (var turn = 0; turn < 12 && run.page == StoryPage.SkeletonBattle; turn++)
                { controller.SubmitBattle(AbilityId.BasicAttack); yield return new WaitForSecondsRealtime(1.8f); }
                Assert.That(run.page, Is.EqualTo(StoryPage.SkeletonLetter));
                yield return AdvanceTo(StoryPage.SkeletonReward);
                view.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                Assert.That(run.page, Is.EqualTo(StoryPage.Castle)); Click("Voltar aos túmulos");
                for (var slot = 0; slot < 6; slot++)
                {
                    if ((run.gravesVisited & (1 << slot)) != 0) continue;
                    Click("Túmulo " + (slot + 1)); Assert.That(run.page, Is.EqualTo(StoryPage.Grave));
                    Click("Voltar aos túmulos");
                }
                Assert.That(run.GravesExplored, Is.EqualTo(6)); Click("Seguir viagem");
                Assert.That(store.TryLoad(out restored), Is.True); Assert.That(restored.page, Is.EqualTo(StoryPage.SkeletonFinished));
                Click("Seguir para a ponte");
                while (run.page != StoryPage.Bridge) Click("Continuar");
                Assert.That(run.page, Is.EqualTo(StoryPage.Bridge));
                Click("Inventário"); Click("Voltar");
                Assert.That(view.GetComponentsInChildren<Button>().Count(x => x.name.StartsWith("Gaiola ")), Is.EqualTo(7));
                var redSlot = Array.IndexOf(run.cages, (int)CageContent.RedKey);
                Click("Gaiola " + (redSlot + 1)); Assert.That(run.page, Is.EqualTo(StoryPage.BridgeCage));
                Click("Inventário"); Click("Voltar");
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.cageInterior));
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == content.redKeyArt), Is.True);
                Click("Recolher objeto");
                Assert.That(GainText(), Does.StartWith("Chave Rubra"));
                Click("Continuar"); Assert.That(run.redKey, Is.True);
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.cageInterior));
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == content.redKeyArt), Is.False);
                Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Recolher objeto"), Is.False);
                Click("Voltar à ponte"); Click("Entrar no castelo");
                Assert.That(run.page, Is.EqualTo(StoryPage.Courtyard));
                for (var i = 0; i < content.Dialogue("courtyardIntro").Length; i++) { Click("Continuar"); yield return null; }
                Assert.That(run.courtyardTalked, Is.True);
                Assert.That(content.knightPose, Is.Not.Null);
                Assert.That(content.Art(CombatantId.Knight).idle.All(sprite => sprite != null), Is.True);
                Assert.That(content.Art(CombatantId.Knight).combat.All(sprite => sprite != null), Is.True);
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == content.knightPose), Is.True);
                for (var i = 0; i < content.Dialogue("knightIntro").Length; i++) { Click("Continuar"); yield return null; }
                Assert.That(run.page, Is.EqualTo(StoryPage.KnightBattle));
                Assert.That(controller.ActiveBattle.State.Opponent.Id, Is.EqualTo(CombatantId.Knight));
                run.knightDefeated = true; run.knightHealth = run.skeletonHealth;
                run.knightScrolls = run.skeletonScrolls; run.knightHorns = run.skeletonHorns;
                run.knightGuardianArmed = run.skeletonGuardianArmed; run.page = StoryPage.KnightReward;
                controller.Render(); view.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                Assert.That(run.page, Is.EqualTo(StoryPage.Anteroom));
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("ephemeral_anteroom_entrance"));
                Click("Continuar");
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("ephemeral_anteroom_statue"));
                for (var i = 0; i < 12 && !run.anteroomTalked; i++)
                {
                    Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.anteroomStatue));
                    Click("Continuar");
                    yield return null;
                }
                Click("Usar Chave Rubra");
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("ephemeral_anteroom_opened_door"));
                var redPortal = view.SceneArea.Find("anteroom-portal").GetComponent<RawImage>();
                Assert.That(redPortal.texture, Is.Not.Null);
                Assert.That(redPortal.color.r, Is.GreaterThan(redPortal.color.b));
                Click("Continuar");
                foreach (var shot in new[] { content.hall, content.hallCreatures, content.hallCreatures, content.hallCreatures,
                    content.hallCeiling, content.cauldrons })
                {
                    Assert.That(shot, Is.Not.Null);
                    Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(shot));
                    Click("Continuar");
                    yield return null;
                }
                Assert.That(view.GetComponentsInChildren<Button>().Count(x => x.name.StartsWith("Caldeirão ")), Is.EqualTo(5));
                Click("Caldeirão 2"); Click("Recolher"); Click("Voltar ao salão");
                Assert.That(run.woodenStake, Is.True);

                run.werewolfAppeared = run.werewolfDefeated = true; run.werewolfHealth = run.knightHealth;
                run.werewolfScrolls = run.knightScrolls; run.werewolfHorns = run.knightHorns;
                run.werewolfGuardianArmed = run.knightGuardianArmed; run.page = StoryPage.WerewolfReward;
                controller.Render(); view.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                Click("Deixar o salão");
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.hallExit));
                for (var i = 0; i < 10 && !run.anteroomTalked; i++) { Click("Continuar"); yield return null; }
                Click("Usar Chave Rubra"); Click("Continuar"); Assert.That(run.woodenStake, Is.True);
                Click("Caldeirão 5"); Click("Recolher"); Click("Voltar ao salão");
                Assert.That(run.purpleKey, Is.True); Assert.That(run.redKey, Is.False);
                Click("Deixar o salão");
                for (var i = 0; i < 10 && !run.anteroomTalked; i++) { Click("Continuar"); yield return null; }
                Click("Usar Chave Púrpura");
                var purplePortal = view.SceneArea.Find("anteroom-portal").GetComponent<RawImage>();
                Assert.That(purplePortal.color.b, Is.GreaterThan(purplePortal.color.r));
                Click("Continuar"); view.CompleteText();
                Assert.That(run.page, Is.EqualTo(StoryPage.LibraryEntrance));
                Assert.That(view.GetComponentsInChildren<Text>().Any(x => x.text.Contains("longo corredor")), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator HouseAndBedroomHaveDistinctObservations()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior,12); yield return AdvanceTo(StoryPage.Village);
            var slot = Array.IndexOf(controller.Run.houses, 2);
            var houseButton = view.SceneArea.GetComponentsInChildren<Button>(true).Single(x => x.name == "Casa " + (slot + 1));
            Assert.That(houseButton.transform.Find("InvestigationEye"), Is.Not.Null);
            Click("Casa " + (slot + 1)); Click("Observar"); view.CompleteText();
            Assert.That(ReadDialogueBlock(), Is.EqualTo("Um rastro de sangue cruza a sala até o quarto."));
            Click("Continuar");
            Click("Quarto"); Click("Observar"); view.CompleteText();
            Assert.That(ReadDialogueBlock(), Is.EqualTo("Há um corpo sobre a cama. Uma espada prende outro à parede."));
        }

        [UnityTest]
        public IEnumerator ThirdCryAndIgnoredCryReachDifferentPostBattleScenes()
        {
            foreach(var ignore in new[] {false,true})
            {
                yield return Load(); controller.Begin(CombatantId.Warrior,12);
                yield return AdvanceTo(StoryPage.Village);
                for(var i=0;i<3;i++)
                {
                    Click("Casa "+(i+1)); Click("Voltar à vila");
                    Assert.That(controller.Run.ExploredCount,Is.EqualTo(i+1));
                    ContinueFirstCry();
                    if (i == 2) Assert.That(DialogueBox.GetComponentsInChildren<Text>().Any(t => t.text == "Terceiro grito"), Is.True);
                    if(i<2 || ignore) Click("Continuar explorando");
                }
                Click(ignore ? "Seguir para a floresta" : "Investigar agora");
                yield return AdvanceTo(StoryPage.Rescue);
                var childPath = "Assets/IronTournament/Art/Characters/Village_Child/" +
                    (ignore ? "dead" : "hurted") + "/rotations/south.png";
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(i =>
                    i.sprite == AssetDatabase.LoadAssetAtPath<Sprite>(childPath)), Is.True);
                var actors = view.SceneArea.GetComponentsInChildren<Image>().Where(i => i.name == "Actor").ToArray();
                var goblinHeight = actors[1].rectTransform.anchorMax.y - actors[1].rectTransform.anchorMin.y;
                var childHeight = actors[2].rectTransform.anchorMax.y - actors[2].rectTransform.anchorMin.y;
                Assert.That(childHeight / actors[2].sprite.rect.height,
                    Is.EqualTo(goblinHeight / actors[1].sprite.rect.height).Within(.001f));
                yield return AdvanceTo(StoryPage.Battle);
                Assert.That(controller.Run.Fate,Is.EqualTo(ignore?ChildFate.Dead:ChildFate.Dying));
                for(var turn=0;turn<10 && controller.Run.page==StoryPage.Battle;turn++)
                { controller.SubmitBattle(AbilityId.BasicAttack); yield return new WaitForSecondsRealtime(1.8f); }
                yield return AdvanceTo(StoryPage.Burial);
                Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Is.EqualTo("swamp_clearing"));
                var grave = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/IronTournament/Content/Story/forest_child_grave-trimmed.asset");
                Assert.That(view.SceneArea.GetComponentsInChildren<Image>().Any(i => i.sprite == grave), Is.True);
                Click("Continuar");
                Assert.That(controller.Run.page,Is.EqualTo(StoryPage.Reward));
                view.GetComponentsInChildren<Button>()[0].onClick.Invoke();
                yield return AdvanceTo(StoryPage.Finished);
                Assert.That(controller.Run.crystal,Is.False);
            }
        }

        [UnityTest]
        public IEnumerator StandardCampaignUsesStaticArrivalStreetHousesAndBedrooms()
        {
            yield return Load();
            controller.Begin(CombatantId.Mage, 12);
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            yield return AdvanceTo(StoryPage.Arrival);
            CheckStatic(content.distantVillage);
            Click("Entrar na vila");
            CheckStatic(content.village);
            Assert.That(view.GetComponentsInChildren<Button>().Any(button => button.name == "Zoom da vila"), Is.False);
            Canvas.ForceUpdateCanvases();
            Assert.That(view.SceneArea.rect.width, Is.EqualTo(view.SceneArea.rect.height).Within(1));
            for (var slot = 0; slot < 5; slot++)
            {
                var house = controller.Run.houses[slot];
                Click($"Casa {slot + 1}");
                CheckStatic(content.houses[house]);
                if (house >= 2)
                {
                    Click("Quarto");
                    CheckStatic(content.bedrooms[house - 2]);
                    Click("Voltar à sala");
                }
                Click("Voltar à vila");
                CheckStatic(content.village);
                if (controller.Run.pendingCry) { ContinueFirstCry(); Click("Continuar explorando"); }
            }
            Assert.That(controller.Run.ExploredCount, Is.EqualTo(5));
            Click("Casa 1");
            Click("Voltar à vila");
            Assert.That(controller.Run.ExploredCount, Is.EqualTo(5));

            void CheckStatic(Sprite image)
            {
                Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(image));
                Assert.That(view.SceneArea.GetComponent<IsometricVillageScene>(), Is.Null);
                Assert.That(GameObject.Find("Vila isométrica · Mundo"), Is.Null);
            }
        }

        [Test]
        public void CheckpointJournalRecoversPreviousValidSave()
        {
            var prefix=Prefix+".journal";
            PlayerPrefs.DeleteKey(prefix+".a"); PlayerPrefs.DeleteKey(prefix+".b");
            var store=new StorySaveStore(prefix); var run=StoryRun.Create(CombatantId.Mage,7);
            Assert.That(store.Save(run),Is.True); run.page=StoryPage.Village; Assert.That(store.Save(run),Is.True);
            PlayerPrefs.SetString(prefix+".b","corrupted");
            Assert.That(store.TryLoad(out var restored),Is.True); Assert.That(restored.page,Is.EqualTo(StoryPage.Intro));
            PlayerPrefs.DeleteKey(prefix+".a"); PlayerPrefs.DeleteKey(prefix+".b");
        }
        [Test]
        public void BridgeCheckpointRestoresLayoutAndCollectedItem()
        {
            var prefix = Prefix + ".bridge";
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
            var run = StoryRun.Create(CombatantId.Warrior, 19);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = ItemId.HealingPotion; run.victoryHealth = 70; run.rewardAttack = 30;
            run.skeletonTrigger = 4; run.gravesVisited = 7; run.activeGrave = 3;
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 40;
            run.skeletonReward = ItemId.AttackGem; run.page = StoryPage.SkeletonFinished;
            run.EnterBridge(); run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new SeededRandomSource(1));
            Assert.That(run.CollectBridgeItem(), Is.True);
            var store = new StorySaveStore(prefix);
            Assert.That(store.Save(run), Is.True); Assert.That(store.TryLoad(out var restored), Is.True);
            Assert.That(restored.cages, Is.EqualTo(run.cages));
            Assert.That(restored.activeCage, Is.EqualTo((int)CageContent.RedKey));
            Assert.That(restored.redKey, Is.True); restored.Validate();
            restored.LeaveCage(); restored.LeaveBridge(); restored.page = StoryPage.Anteroom; restored.knightDefeated = true;
            restored.ReturnToColdForest();
            Assert.That(store.Save(restored), Is.True); Assert.That(store.TryLoad(out var rewound), Is.True);
            Assert.That(rewound.page, Is.EqualTo(StoryPage.ColdForest));
            Assert.That(rewound.cages, Is.EqualTo(run.cages)); Assert.That(rewound.redKey, Is.False);
            Assert.That(rewound.reward, Is.EqualTo(run.reward));
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
        }

        [UnityTest]
        public IEnumerator FallPresentsLakeAndStairsAndPersistsTheRoute()
        {
            yield return Load(); controller.Begin(CombatantId.Warrior, 19);
            var run = controller.Run;
            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = StoryEncounter.Rewards(run, ContentMapper.BuildEncounter(AssetDatabase.LoadAssetAtPath<EncounterDefinition>("Assets/IronTournament/Content/GoblinEncounter.asset")))[0].Id;
            run.victoryHealth = 70; run.rewardAttack = 30;
            run.skeletonTrigger = 4; run.gravesVisited = 7; run.activeGrave = 3;
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 40;
            run.skeletonReward = StoryEncounter.SkeletonRewards(run, ContentMapper.BuildEncounter(AssetDatabase.LoadAssetAtPath<EncounterDefinition>("Assets/IronTournament/Content/SkeletonEncounter.asset")))[0].Id;
            run.page = StoryPage.SkeletonFinished;
            run.EnterBridge(); run.bridgeFell = true; run.page = StoryPage.BridgeFall;
            controller.Render();
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>("Assets/IronTournament/Content/Story/StoryProof.asset");
            bool Shows(Sprite sprite) => sprite != null && view.SceneArea.GetComponentsInChildren<Image>().Any(image => image.sprite == sprite);
            Assert.That(Shows(content.primordialBat), Is.True);
            var falling = content.Art(CombatantId.Warrior).falling;
            var bat = view.SceneArea.GetComponentsInChildren<Image>().Single(image => image.sprite == content.primordialBat).rectTransform;
            var hero = view.SceneArea.GetComponentsInChildren<Image>().Single(image => image.sprite == falling[1]).rectTransform;
            var batStart = bat.anchorMin;
            var heroStart = hero.anchorMin;
            var deadline = Time.realtimeSinceStartup + 2;
            Assert.That(hero.anchorMin, Is.EqualTo(heroStart));
            while (hero.anchorMin == heroStart && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(hero.anchorMin.y, Is.LessThan(heroStart.y));
            Assert.That(bat.anchorMin.x, Is.EqualTo(batStart.x - .25f).Within(.001f));

            Click("Continuar");
            var fallingIntoLake = view.SceneArea.GetComponentsInChildren<Image>().Single(image => image.sprite == falling[0]);
            Assert.That(view.SceneArea.Find("water-splash"), Is.Null);
            deadline = Time.realtimeSinceStartup + 2;
            while (view.SceneArea.Find("water-splash") == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(view.SceneArea.Find("water-splash").GetComponent<RawImage>().enabled, Is.True);
            Assert.That(fallingIntoLake.gameObject.activeSelf, Is.False);
            yield return AdvanceTo(StoryPage.LakeOfTears);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("fallen_ruins_lake_lady"));
            Assert.That(Shows(content.Art(CombatantId.Warrior).down[2]), Is.True);
            Click("Continuar");
            Assert.That(Shows(content.lakeLady), Is.True);
            yield return AdvanceTo(StoryPage.WanderersStairs);
            Assert.That(view.SceneArea.GetComponent<Image>().sprite.name, Does.StartWith("fallen_ruins_pth_bones"));
            var store = new StorySaveStore(Prefix);
            Assert.That(store.TryLoad(out var restored), Is.True);
            Assert.That(restored.page, Is.EqualTo(StoryPage.WanderersStairs));
            Assert.That(restored.bridgeFell, Is.True);
            run.dialogue = 4;
            controller.Render();
            Assert.That(Shows(content.wanderingGhost) && Shows(content.wanderingGhostFacingHero), Is.True);
            Assert.That(DialogueBox.Find("PortraitFrame/Portrait").GetComponent<Image>().sprite, Is.EqualTo(content.mediumSpecterCloseUp));
            run.dialogue = content.Dialogue("wanderersStairs").Length - 2;
            controller.Render();
            Assert.That(Shows(content.specterShock), Is.True);
            Assert.That(view.SceneArea.Find("shockwave").GetComponent<RawImage>().texture, Is.Not.Null);
            Click("Continuar");
            Assert.That(view.SceneArea.GetComponent<Image>().sprite, Is.EqualTo(content.ruinsClearing));
            Assert.That(Shows(content.Art(CombatantId.Warrior).down[2]), Is.True);
        }

        [Test]
        public void CatacombsCheckpointRestoresCrackLayoutAndCollectedPotion()
        {
            var prefix = Prefix + ".cracks";
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
            var run = StoryRun.Create(CombatantId.Warrior, 19);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = ItemId.HealingPotion; run.victoryHealth = 70; run.rewardAttack = 30;
            run.skeletonTrigger = 4; run.gravesVisited = 7; run.activeGrave = 3;
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 40;
            run.skeletonReward = ItemId.AttackGem; run.page = StoryPage.SkeletonFinished;
            run.EnterBridge(); run.bridgeFell = true; run.page = StoryPage.BridgeFall;
            run.ReachLake(); run.ReachWanderersStairs(); run.MeetGreaterSpecter();
            run.specterDefeated = true; run.specterHealth = 40; run.page = StoryPage.CatacombsEntrance;
            run.BeginCrackExploration();
            var slot = Array.IndexOf(run.cracks, (int)CrackContent.HealingPotion);
            run.EnterCrack(slot, new SeededRandomSource(1)); Assert.That(run.CollectCrackItem(), Is.True);
            var store = new StorySaveStore(prefix);
            Assert.That(store.Save(run), Is.True); Assert.That(store.TryLoad(out var restored), Is.True);
            Assert.That(restored.cracks, Is.EqualTo(run.cracks));
            Assert.That(restored.activeCrack, Is.EqualTo((int)CrackContent.HealingPotion));
            Assert.That(restored.healingPotion, Is.True);
            Assert.That(restored.CollectCrackItem(), Is.False);
            restored.LeaveCrack();
            while (restored.page == StoryPage.CatacombsCracks)
            {
                var next = Enumerable.Range(0, 6).First(i => (restored.cracksVisited & (1 << restored.cracks[i])) == 0);
                restored.EnterCrack(next, new SeededRandomSource(1));
                if (restored.page == StoryPage.CatacombsCrack) restored.LeaveCrack();
            }
            restored.EnterMindMaze(); restored.EnterFirstMazeTunnel(); restored.ContinueMindMaze();
            Assert.That(store.Save(restored), Is.True); Assert.That(store.TryLoad(out restored), Is.True);
            Assert.That(restored.page, Is.EqualTo(StoryPage.MindMaze));
            Assert.That(restored.mazeLocation, Is.EqualTo(MazeLocation.A));
            Assert.That(restored.mazeHealth, Is.EqualTo(35));
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
        }
        [TestCase(false)]
        [TestCase(true)]
        public void LegacyCrystalCheckpointGainsAStableGrave(bool appeared)
        {
            var prefix = Prefix + ".legacy";
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
            var run = StoryRun.Create(CombatantId.Warrior, 27);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.visited = 1; run.crystal = true; run.reward = ItemId.HealingPotion;
            run.victoryHealth = 70; run.rewardAttack = 30; run.rewardDefense = 23;
            if (appeared)
            {
                run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1;
                run.activeGrave = run.skeletonTrigger - 1; run.skeletonAppeared = true; run.page = StoryPage.SkeletonEmergence;
            }
            else { run.gravesVisited = 1 << Array.IndexOf(run.graves, (int)GraveContent.Empty); run.page = StoryPage.Graveyard; }
            run.Validate();
            var payload = JsonUtility.ToJson(run).Replace(",\"skeletonGraveNumber\":0", "")
                .Replace(",\"activeCage\":-1", "").Replace(",\"activeCrack\":-1", "").Replace(",\"activeCell\":-1", "");
            Assert.That(payload, Does.Not.Contain("skeletonGraveNumber"));
            Assert.That(payload, Does.Not.Contain("activeCage"));
            Assert.That(payload, Does.Not.Contain("activeCrack"));
            Assert.That(payload, Does.Not.Contain("activeCell"));
            string checksum;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                checksum = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            PlayerPrefs.SetString(prefix + ".a", JsonUtility.ToJson(new SavedEnvelope { revision = 1, payload = payload, checksum = checksum }));
            var store = new StorySaveStore(prefix);
            Assert.That(store.TryLoad(out var restored), Is.True);
            Assert.That(restored.activeCrack, Is.EqualTo(-1));
            Assert.That(restored.activeCell, Is.EqualTo(-1));
            if (appeared)
            {
                Assert.That(restored.skeletonGraveNumber, Is.EqualTo(run.activeGrave + 1));
                Assert.That(restored.graves[run.activeGrave], Is.EqualTo((int)GraveContent.Skeleton));
            }
            else
            {
                Assert.That(restored.skeletonGraveNumber, Is.EqualTo(Array.IndexOf(run.graves, (int)GraveContent.Empty) + 1));
                Assert.That(restored.TriggersSkeleton(restored.skeletonGraveNumber - 1), Is.True);
            }
            var grave = restored.skeletonGraveNumber;
            Assert.That(store.Save(restored), Is.True); Assert.That(store.TryLoad(out restored), Is.True);
            Assert.That(restored.skeletonGraveNumber, Is.EqualTo(grave));
            PlayerPrefs.DeleteKey(prefix + ".a"); PlayerPrefs.DeleteKey(prefix + ".b");
        }

        [Test]
        public void CheckpointJournalRejectsContentThatDoesNotMatchItsOffer()
        {
            var prefix=Prefix+".content";
            PlayerPrefs.DeleteKey(prefix+".a"); PlayerPrefs.DeleteKey(prefix+".b");
            var checkedStore=new StorySaveStore(prefix, candidate => candidate.reward == ItemId.None);
            var run=StoryRun.Create(CombatantId.Warrior,8); Assert.That(checkedStore.Save(run),Is.True);
            run.reward=ItemId.AttackGem; Assert.That(new StorySaveStore(prefix).Save(run),Is.True);
            Assert.That(checkedStore.TryLoad(out var restored),Is.True); Assert.That(restored.reward,Is.EqualTo(ItemId.None));
            PlayerPrefs.DeleteKey(prefix+".a"); PlayerPrefs.DeleteKey(prefix+".b");
        }
        [TearDown] public void Cleanup()
        {
            foreach (var suffix in new[] { ".a", ".b", ".completed.a", ".completed.b" })
                PlayerPrefs.DeleteKey(Prefix + suffix);
        }
    }
}
#endif

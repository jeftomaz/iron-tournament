using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IronTournament.Content;
using IronTournament.Core;
using IronTournament.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Bootstrap
{
    public sealed partial class StoryProofController
    {
        private const string PassageTitle = "Dimensão Passagem";
        private const string DenTitle = "Recanto da Morte";
        private const int RebirthReveal = 5;
        private readonly Dictionary<CombatantId, Image> finaleEnemies = new();
        private CombatantId finaleTarget;
        private IBattle shownKingConfrontation;
        private int kingConfrontationLine, kingLegionLine;
        private Image projectionLeftHand, projectionRightHand;

        internal static CombatantState FinaleEntryHero(StoryRun run, StoryContent content)
        {
            var hero = ContentMapper.BuildCombatant(run.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true);
            var goblin = StoryEncounterFor(content, content.goblin, run.FirstOpponent);
            var skeleton = StoryEncounterFor(content, content.skeleton, run.GraveOpponent);
            var knight = StoryEncounterFor(content, content.knight, run.CourtyardOpponent);
            var werewolf = StoryEncounterFor(content, content.werewolf, run.HallOpponent);
            return run.guardianDefeated ? StoryEncounter.RestoreGuardianVictory(run, hero, goblin, skeleton, knight, werewolf)
                : run.secondCampaign && run.secondPrison == SecondPrisonStage.Departed
                ? StoryEncounter.RestoreSecondPrisonHero(run, hero, goblin, skeleton, knight, werewolf)
                : run.bridgeFell ? StoryEncounter.RestoreDevourerVictory(run, hero, goblin, skeleton)
                : StoryEncounter.RestoreVampireVictory(run, hero, goblin, skeleton, knight, werewolf);
        }

        private CombatantState RestoreFinaleHero(StoryRun saved) =>
            StoryFinale.RestoreHero(saved, FinaleEntryHero(saved, content), Encounter.DropPool);

        private void EnterFinale(bool shortcut) => StoryFinale.Enter(run, FinaleEntryHero(run, content), shortcut);

        private IEnumerator TowerHand()
        {
            const float approachDuration = 1.8f;
            busy = true;
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
            var hand = view.Actor(content.towerPortalHand, .5f, .31f, .24f);
            var rect = hand.rectTransform;
            var fromMin = rect.anchorMin;
            var fromMax = rect.anchorMax;
            var fade = view.FinaleOverlay(Color.clear, fullScreen: true);
            for (var elapsed = 0f; elapsed < approachDuration; elapsed += Time.unscaledDeltaTime)
            {
                var progress = Mathf.SmoothStep(0, 1, elapsed / approachDuration);
                rect.anchorMin = Vector2.Lerp(fromMin, new Vector2(-1.2f, -.55f), progress);
                rect.anchorMax = Vector2.Lerp(fromMax, new Vector2(2.2f, 2.5f), progress);
                fade.color = new Color(0, 0, 0, Mathf.InverseLerp(.58f, .80f, progress));
                yield return null;
            }
            fade.color = Color.black;
            yield return new WaitForSecondsRealtime(.2f);
            EnterFinale(false);
            busy = false;
            Save();
            view.RevealAfterBlackout();
            Render();
        }

        private Sprite FinaleArena(int stage) => stage switch
        {
            <= 1 => content.passageArena,
            5 => content.deathDenCracked,
            6 => content.deathDenDimension,
            _ => content.deathDenWhole
        };

        private void RenderFinale()
        {
            switch (run.page)
            {
                case StoryPage.PassageIntro:
                    var surrounded = run.secondCampaign && run.dialogue == content.Dialogue("secondPassageIntro").Length - 1;
                    Dialogue(run.secondCampaign ? "secondPassageIntro" : "passageIntro",
                        surrounded ? content.passageSkeletonsCombat : content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageThreat:
                    if (run.secondCampaign) RenderNecromancer();
                    else Dialogue("passageThreat", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageVictory:
                    if (run.secondCampaign) RenderNecromancerVictory();
                    else Dialogue("passageVictory", content.passageFrontal, PassageTitle,
                        () => StartCoroutine(FinaleFlash(Color.white, StoryPage.TowerReturn)));
                    break;
                case StoryPage.TowerReturn:
                    Dialogue(run.secondCampaign ? "secondTowerReturn" : "towerReturn", content.towerArch, "Torre da Perdição",
                        () => StartCoroutine(CrossTowerPortal()));
                    break;
                case StoryPage.DeathDenChapter:
                    view.ChapterCard(run.secondCampaign ? "CAPÍTULO V\nAquilo Que Traz a Noite" : "CAPÍTULO V\nAquele Que Traz a Noite");
                    view.Choice("Continuar", () => Go(StoryPage.DeathDenAnteroom));
                    break;
                case StoryPage.DeathDenAnteroom:
                    DrawDeathDenAnteroom();
                    break;
                case StoryPage.DeathDenCorridor:
                    Draw(content.deathDenCorridor, DenTitle);
                    view.Actor(HeroPoses[1], .49f, .14f, .23f);
                    view.SetContext("Montes de velas iluminam o tapete vermelho. O teto e os cantos da câmara desaparecem na escuridão.");
                    view.Choice("Avançar", () => Go(StoryPage.FinaleIntro));
                    break;
                case StoryPage.FinaleIntro:
                    var intro = run.finaleDirect && run.finaleStage == 5 ? "directKingIntro" : run.secondCampaign
                        ? new[] { "secondDenIntro", "secondAfterLion", "secondAfterLamb", "secondAfterEagle", "secondAfterKing" }[run.finaleStage - 2]
                        : new[] { "denIntro", "afterLion", "afterLamb", "afterEagle", "afterKing" }[run.finaleStage - 2];
                    var stage = run.finaleStage;
                    var room = stage != 6 ? content.deathDenWhole :
                        AtFinaleReveal(intro) ? content.deathDenDimension : content.deathDenCracked;
                    Dialogue(intro, room, DenTitle,
                        () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.FinaleBattle:
                    if (battle == null)
                    {
                        finaleTarget = StoryFinale.Opponent(run);
                        battle = StoryFinale.StartBattle(run, RestoreFinaleHero(run), SkeletonEncounter.Opponent);
                    }
                    RenderFinaleBattle();
                    break;
                case StoryPage.FinaleReward:
                    DrawFinaleReward();
                    break;
                case StoryPage.FinaleDialogue:
                    if (run.secondCampaign && run.finaleWon)
                    {
                        RenderCrownEnding();
                        break;
                    }
                    Dialogue(run.finaleWon ? "heroWins" : run.secondCampaign ? "secondKingWins" : "kingWins",
                        run.secondCampaign ? content.deathDenDimension : FinaleArena(run.finaleStage), DenTitle,
                        () => StartCoroutine(FinaleFlash(run.finaleWon ? Color.white : new Color(.7f, .035f, .06f), StoryPage.FinaleCard)));
                    break;
                case StoryPage.FinaleCard:
                    view.ChapterCard(null);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (developmentRun)
                    {
                        view.SceneTitle(run.secondCampaign && !run.finaleWon ? "O Mal Triunfa" : "O Fim?");
                        if (run.secondCampaign && content.Script.credits is { Length: > 0 }) view.Choice("Créditos", ShowCredits);
                        else view.Choice("Menu principal", Home);
                        break;
                    }
#endif
                    StartCoroutine(ShowFinaleCard());
                    break;
            }
        }

        private void RenderFinaleBattle()
        {
            if (!battle.State.KingConfrontation)
            {
                BattleScreen();
                return;
            }
            if (shownKingConfrontation != battle)
            {
                shownKingConfrontation = battle;
                kingConfrontationLine = 0;
                kingLegionLine = 0;
            }
            var lines = content.Dialogue("secondKingConfrontation");
            var legion = battle.State.Legion;
            var legionLines = content.Dialogue("secondKingLegion");
            var confronting = kingConfrontationLine < lines.Length;
            var alone = kingConfrontationLine == lines.Length && legion.Count == 0 && !battle.AvailableActions.Contains(AbilityId.CallLegion);
            var summoned = legion.Count > 0 && kingLegionLine < legionLines.Length;
            if (!confronting && !alone && !summoned)
            {
                if (kingConfrontationLine == lines.Length) kingConfrontationLine++;
                BattleScreen();
                return;
            }
            Draw(content.deathDenDimension, DenTitle);
            DrawDeathDenRupture();
            view.Actor(confronting ? Pose(HeroArt?.hurt, 0, HeroPoses[1]) : HeroPoses[1], .30f, .34f, .18f);
            DrawFinaleOpponent(CombatantId.DemonKingFinal, .64f, .50f);
            if (summoned)
                for (var i = 0; i < legion.Count; i++) DrawFinaleAlly(legion[i].Id, i, allyDefeated: legion[i].IsDefeated, cinematic: true);
            var line = confronting ? lines[kingConfrontationLine] : alone ? content.Dialogue("secondKingAlone")[0] : legionLines[kingLegionLine];
            view.Text(line.speaker == "Protagonista" ? Hero.DisplayName : line.speaker,
                line.text.Replace("[classe do protagonista]", Hero.DisplayName));
            view.Choice("Continuar", () =>
            {
                if (confronting || alone) kingConfrontationLine++;
                else kingLegionLine++;
                RenderFinaleBattle();
            });
        }

        private void RenderCrownEnding()
        {
            var arena = content.deathDenDimension;
            void DrawChoice()
            {
                Draw(arena, DenTitle);
                DrawSecondCrownActors(run.crownEnding == CrownEnding.None ? "secondKingDefeated" : "secondCrownRevelation");
            }
            void Advance(CrownEnding next)
            {
                run.AdvanceCrownEnding(next);
                Save();
                Render();
            }
            switch (run.crownEnding)
            {
                case CrownEnding.None:
                    Dialogue("secondKingDefeated", arena, DenTitle, () =>
                    {
                        DrawChoice();
                        view.Choice("Executar o Rei Demônio", () => StartCoroutine(AttemptKingExecution(() => Advance(CrownEnding.Revelation))));
                    });
                    break;
                case CrownEnding.Revelation:
                    Dialogue("secondCrownRevelation", arena, DenTitle, () =>
                    {
                        DrawChoice();
                        view.Choice("Executar o Rei Demônio", () => Advance(CrownEnding.ExecuteKing), 0, 2);
                        view.Choice("Tomar a coroa para si", () => Advance(CrownEnding.TakeCrown), 1, 2);
                    });
                    break;
                case CrownEnding.ExecuteKing:
                case CrownEnding.TakeCrown:
                    var execute = run.crownEnding == CrownEnding.ExecuteKing;
                    Dialogue("secondCrownChoice", arena, DenTitle, () =>
                    {
                        DrawChoice();
                        view.Choice(execute ? "Executar o Rei Demônio" : "Tomar a coroa",
                            () => Advance(execute ? CrownEnding.KingExecuted : CrownEnding.CrownTaken));
                    });
                    break;
                default:
                    if (run.crownEnding == CrownEnding.KingExecuted && run.dialogue == 5 && run.finaleSurvivors == LegionAlly.None)
                    {
                        run.dialogue++;
                        Save();
                    }
                    Dialogue(run.crownEnding == CrownEnding.KingExecuted ? "secondCrownKingExecuted" : "secondCrownTaken",
                        arena, DenTitle, () => StartCoroutine(FinaleFlash(Color.white, StoryPage.FinaleCard)));
                    break;
            }
        }

        private IEnumerator AttemptKingExecution(Action reveal)
        {
            DrawLockedScene(content.deathDenDimension, DenTitle);
            DrawDeathDenRupture();
            view.Actor(EnemyArt(CombatantId.DemonKingFinal).down[1], .67f, .45f, .20f);
            var hero = view.Actor(Pose(HeroArt?.attack, 0, HeroPoses[1]), .30f, .34f, .20f);
            view.PlayAbilitySound(run.hero, AbilityId.BasicAttack);
            yield return view.MoveActor(hero, new Vector2(.24f, .07f), .35f);
            view.FinaleOverlay(Color.white, fullScreen: true);
            yield return new WaitForSecondsRealtime(.22f);
            view.RevealAfterFlash();
            busy = false;
            reveal();
        }

        private void RenderNecromancer()
        {
            if (!run.necromancerFirstDefeated)
            {
                Dialogue("secondNecromancerIntro", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                return;
            }
            if (run.necromancerSacrifice != NecromancerSacrifice.None)
            {
                if (run.necromancerSacrifice == NecromancerSacrifice.Captive)
                    Dialogue("secondSacrificeCaptive", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                else
                {
                    var rebirth = run.dialogue is > 0 and <= RebirthReveal;
                    Dialogue("secondSacrificeHero", rebirth ? content.sacrificeLightBeam : content.passageFrontal, PassageTitle,
                        () => Go(StoryPage.FinaleBattle), advance: AdvanceSacrificeHero);
                }
                return;
            }
            Dialogue("secondNecromancerCaptive", content.passageFrontal, PassageTitle, () =>
            {
                Draw(content.passageFrontal, PassageTitle);
                DrawNecromancerActors("secondNecromancerCaptive");
                view.Text("Necromante", "Sua vida em troca da vida de quem capturei. Faça sua escolha.");
                view.Choice("Sacrificar-se", () => ChooseSacrifice(NecromancerSacrifice.Hero), 0, 2);
                view.Choice("Deixar o Necromante agir", () => ChooseSacrifice(NecromancerSacrifice.Captive), 1, 2);
            });
        }

        private void ChooseSacrifice(NecromancerSacrifice choice)
        {
            StoryFinale.ChooseSacrifice(run, RestoreFinaleHero(run), choice);
            Save();
            Render();
        }

        private Sprite CaptivePose(bool fallen = false, bool freed = false) => run.NecromancerCaptive switch
        {
            LegionAlly.LakeLady when freed => content.lakeLady,
            LegionAlly.LakeLady => content.capturedLady,
            LegionAlly.Vampire when freed => EnemyArt(CombatantId.Vampire).idle[0],
            LegionAlly.Vampire => fallen ? EnemyArt(CombatantId.Vampire).down[1] : content.capturedVampire,
            LegionAlly.TreasureGuardian => content.guardianMask,
            _ when freed => EnemyArt(CombatantId.LesserSpecter).idle[0],
            _ => fallen ? EnemyArt(CombatantId.LesserSpecter).down[1] : content.capturedSpecter
        };

        private void DrawNecromancerActors(string id)
        {
            var line = run.dialogue;
            var art = EnemyArt(CombatantId.Necromancer);
            if (id == "secondSacrificeHero" && line is > 0 and <= RebirthReveal)
            {
                view.Actor(Pose(HeroArt?.down, 2, HeroPoses[1]), .44f, .17f, .16f);
                if (line == RebirthReveal) DrawCaptive(.56f, .27f, .20f, freed: true);
                return;
            }
            view.Actor(HeroPoses[3], .29f, .14f, .21f);
            if (id == "secondNecromancerIntro")
            {
                if (line < 3) return;
                var necromancer = view.Actor(art.combat[1], .67f, .30f, .26f);
                view.MoveActor(necromancer, new Vector2(0, .05f), .42f);
                view.ShakeScene();
                view.PlaySound("Arcane");
                return;
            }

            var victory = run.page == StoryPage.PassageVictory;
            var capture = id == "secondNecromancerCaptive" && line >= 2;
            var strike = id == "secondSacrificeCaptive" && line == 1;
            var captive = capture || id is "secondSacrificeHero" or "secondSacrificeCaptive";
            var fallen = id == "secondSacrificeCaptive" && line >= 2;
            var returns = id == "secondSacrificeHero" && line > RebirthReveal;
            view.Actor(victory ? art.down[1] : capture || strike ? content.necromancerSoulDrain : returns ? art.combat[1] : art.hurt[1],
                .69f, victory ? .26f : .34f, victory ? .16f : .25f);
            if (!captive || returns) return;
            if (capture || strike)
                view.Actor(content.necromancerCaptureEnergy, .54f, .38f, .24f);
            var hostage = DrawCaptive(fallen ? .55f : .52f, fallen ? .24f : .42f, fallen ? .095f : .16f, fallen);
            if (strike)
                view.MoveActor(hostage, new Vector2(.03f, -.18f), .48f, falling: true, endScale: .60f,
                    onArrival: () => view.SetActorPose(hostage, CaptivePose(fallen: true)));
        }

        private Image DrawCaptive(float x, float y, float height, bool fallen = false, bool freed = false)
        {
            var actor = view.Actor(CaptivePose(fallen, freed), x, y, run.NecromancerCaptive == LegionAlly.TreasureGuardian ? height * .45f : height);
            if (fallen && run.NecromancerCaptive == LegionAlly.LakeLady)
                actor.rectTransform.localRotation = Quaternion.Euler(0, 0, -72);
            return actor;
        }

        private void AdvanceSacrificeHero()
        {
            if (run.dialogue is 0 or RebirthReveal) StartCoroutine(PlaySacrificeHero(run.dialogue == RebirthReveal));
            else AdvanceDialogue();
        }

        private IEnumerator PlaySacrificeHero(bool revive)
        {
            var hero = RestoreFinaleHero(run);
            var maximum = hero.Stats.MaximumHealth;
            var pose = Pose(HeroArt?.down, 2, HeroPoses[1]);
            DrawLockedScene(revive ? content.sacrificeLightBeam : content.passageFrontal, PassageTitle, combat: true);
            var protagonist = view.Actor(pose, revive ? .44f : .29f, revive ? .17f : .14f, .16f);
            if (revive) DrawCaptive(.56f, .27f, .20f, freed: true);
            else
            {
                view.Actor(content.necromancerProjection, .69f, .34f, .25f);
                var energy = view.Actor(content.necromancerCaptureEnergy, .57f, .34f, .14f);
                view.MoveActor(energy, new Vector2(-.28f, -.22f), .42f, hideAtEnd: true, endScale: 1.65f);
                view.ShakeScene();
            }
            view.BeginBattleHud();
            var health = view.Health(true, Hero.DisplayName, 1, maximum);
            view.PlaySound(revive ? "Heal" : "Arcane");
            if (revive)
            {
                const float duration = 1.2f;
                for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
                {
                    view.SetHealth(health, Mathf.RoundToInt(Mathf.Lerp(1, maximum, elapsed / duration)), maximum);
                    yield return null;
                }
                view.SetHealth(health, maximum, maximum);
                view.SetActorPose(protagonist, HeroPoses[1]);
                yield return view.Whiteout();
                StoryFinale.ReviveSacrifice(run, hero);
            }
            else
            {
                var fade = view.FinaleOverlay(Color.clear, fullScreen: true);
                const float attackDuration = .42f;
                const float fadeDuration = .55f;
                for (var elapsed = 0f; elapsed < attackDuration + fadeDuration; elapsed += Time.unscaledDeltaTime)
                {
                    fade.color = Color.Lerp(Color.clear, Color.black, (elapsed - attackDuration) / fadeDuration);
                    yield return null;
                }
                fade.color = Color.black;
                yield return new WaitForSecondsRealtime(5);
                view.RevealAfterBlackout();
            }
            busy = false;
            AdvanceDialogue();
        }

        private void RenderNecromancerVictory()
        {
            var savedCaptive = run.necromancerSacrifice == NecromancerSacrifice.Hero;
            Dialogue(savedCaptive ? "secondNecromancerVictoryRescued" : "secondNecromancerVictory", content.passageFrontal, PassageTitle, () =>
            {
                Draw(content.passageFrontal, PassageTitle);
                DrawNecromancerActors("secondNecromancerVictory");
                DrawPassageExit(savedCaptive, showGem: false);
                view.Choice("Atravessar o portal", () => StartCoroutine(CrossPassagePortal()));
            });
        }

        private void DrawPassageExit(bool savedCaptive, bool showGem)
        {
            view.Effect("anteroom-portal", .70f, .52f, .18f, loop: true, heightScale: 1.44f,
                tint: new Color(.87f, .91f, 1f));
            if (savedCaptive) DrawCaptive(.52f, .30f, .19f, freed: true);
            if (showGem) DrawSceneItem(content.unionGemArt, "Gema da União", .40f, .24f, .075f);
        }

        private IEnumerator CrossPassagePortal()
        {
            DrawLockedScene(content.passageFrontal, PassageTitle);
            DrawPassageExit(run.necromancerSacrifice == NecromancerSacrifice.Hero, showGem: false);
            view.Actor(EnemyArt(CombatantId.Necromancer).down[1], .69f, .26f, .16f);
            var hero = view.Actor(HeroPoses[1], .29f, .14f, .21f);
            yield return view.MoveActor(hero, new Vector2(.41f, .25f), .75f, hideAtEnd: true, endScale: .55f);
            yield return FinaleFlash(Color.white, StoryPage.TowerReturn);
        }

        private IEnumerator FinaleFlash(Color color, StoryPage next)
        {
            busy = true;
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
            var flash = view.FinaleOverlay(color, fullScreen: true);
            for (var elapsed = 0f; elapsed < .55f; elapsed += Time.unscaledDeltaTime)
            {
                flash.color = Color.Lerp(color, Color.black, elapsed / .55f);
                yield return null;
            }
            view.RevealAfterBlackout();
            busy = false;
            Go(next);
        }

        private IEnumerator CrossTowerPortal()
        {
            DrawLockedScene(content.towerArch, "Torre da Perdição");
            var hero = DrawTowerReturn(null);
            view.SetContext("Os olhos das estátuas se apagam. Você atravessa o portal.");
            yield return view.MoveActor(hero, new Vector2(.01f, .14f), .75f, hideAtEnd: true, endScale: .55f);
            yield return FinaleFlash(Color.black, StoryPage.DeathDenChapter);
        }

        private IEnumerator ShowFinaleCard()
        {
            busy = true;
            yield return new WaitForSecondsRealtime(2);
            var title = view.SceneTitle(run.secondCampaign && !run.finaleWon ? "O Mal Triunfa" : "O Fim");
            if (!run.secondCampaign || run.finaleWon)
            {
                yield return new WaitForSecondsRealtime(1);
                title.text = "O Fim?";
            }
            if (run.secondCampaign && content.Script.credits is { Length: > 0 })
            {
                yield return new WaitForSecondsRealtime(1.5f);
                busy = false;
                ShowCredits();
                yield break;
            }
            busy = false;
            if (run.FirstCampaignCompleted)
                view.Choice("Continuar", () => FinishCampaign(continueCampaign: true), 0, 2);
            view.Choice("Menu principal", () => FinishCampaign(continueCampaign: false),
                run.FirstCampaignCompleted ? 1 : 0, run.FirstCampaignCompleted ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void ShowCredits()
        {
            view.SetAmbience("MainThemeLullaby");
            ScrollRect scroll = null;
            void DrawCredits()
            {
                var firstDraw = scroll == null;
                var position = firstDraw ? 1 : scroll.verticalNormalizedPosition;
                scroll = view.Credits(content.Script.credits, CloseCredits, firstDraw);
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = position;
            }
            resizeScreen = DrawCredits;
            DrawCredits();
        }

        private void CloseCredits()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun) { Home(); return; }
#endif
            FinishCampaign(continueCampaign: false);
        }

        private void FinishCampaign(bool continueCampaign)
        {
            run.finaleClosed = true;
            if (run.FirstCampaignCompleted && !completedCampaign.Save(run))
            {
                run.finaleClosed = false;
                Message("Salvamento", completedCampaign.LastError, Render);
                return;
            }

            var next = continueCampaign
                ? StoryRun.CreateFromCompletion(OtherProtagonist(run.hero), Environment.TickCount, run)
                : run;
            if (!saves.Save(next))
            {
                run.finaleClosed = false;
                Message("Salvamento", saves.LastError, Render);
                return;
            }
            if (continueCampaign) BeginRun(next);
            else Home();
        }

        private void DrawDeathDenAnteroom()
        {
            Draw(content.deathDenAnteroom, DenTitle);
            view.Actor(HeroPoses[3], .38f, .15f, .19f);
            for (var i = 1; i <= 2; i++)
            {
                var flask = i;
                var x = i == 1 ? .37f : .84f;
                var y = i == 1 ? .51f : .36f;
                var statue = view.Actor(content.hoodedStatue, x, y, .24f);
                if (i == 1) statue.rectTransform.localScale = new Vector3(-1, 1, 1);
                if (run.finaleFlask != 0) continue;
                var flaskX = x + (i == 1 ? .035f : -.035f);
                view.Actor(content.finalFlask, flaskX, y + .115f, .045f);
                view.Hotspot($"Frasco {i}", run.secondCampaign ? flaskX - .055f : x, y + (run.secondCampaign ? -.01f : -.07f), () =>
                {
                    var player = RestoreFinaleHero(run);
                    var before = player.CurrentHealth;
                    StoryFinale.Drink(run, player, flask);
                    view.PlaySound("Heal");
                    Save();
                    Render();
                    view.ShowGain("Frasco de cura", HealingDetail(player.CurrentHealth - before));
                }, display: "Beber", investigation: false);
            }
            view.SetContext(run.finaleFlask == 0 ? "Duas estátuas oferecem frascos de cura." :
                "Você se sente melhor. O outro frasco desapareceu.");
            view.Choice("Atravessar a porta", () => Go(StoryPage.DeathDenCorridor), 0, 2);
            view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
        }

        private void DrawFinaleReward()
        {
            Draw(FinaleArena(run.finaleStage), DenTitle);
            var opponent = StoryFinale.Opponent(run);
            DrawDeathDenCircle();
            view.Actor(HeroPoses[3], .30f, .25f, .18f);
            view.Actor(EnemyArt(opponent).down[1], .50f, .52f, opponent == CombatantId.DemonKing ? .23f : .15f);
            view.SetContext("Escolha um saque.");
            var rewards = StoryFinale.Rewards(run, Encounter.DropPool, run.finaleStage);
            for (var i = 0; i < rewards.Count; i++)
            {
                var reward = rewards[i];
                view.RewardChoice(reward.DisplayName, DescribeItem(reward), () =>
                {
                    var player = RestoreFinaleHero(run);
                    StoryFinale.TakeReward(run, player, Encounter.DropPool, reward.Id);
                    Save();
                    Render();
                    ShowReward(reward);
                }, i, rewards.Count);
            }
        }

        private bool AtFinaleReveal(string id) => run.dialogue == content.Dialogue(id).Length - 1;

        private void DrawDeathDenCircle() =>
            view.Effect("violet-glow", .50f, .55f, .70f, loop: true, heightScale: .50f, tint: new Color(1f, .18f, .11f, .68f));

        private void DrawDeathDenRupture()
        {
            view.Actor(content.deathDenMark, .40f, .32f, .07f);
            view.Actor(content.deathDenMark, .68f, .41f, .065f);
            view.Actor(content.deathDenMark, .55f, .63f, .05f);
            foreach (var (x, y, height) in new[] { (.19f, .68f, .05f), (.79f, .72f, .045f), (.68f, .80f, .04f) })
            {
                var soul = view.Actor(content.deathDenSoul, x, y, height);
                view.MoveActor(soul, new Vector2(.06f, .10f), 4f);
            }
        }

        private void DrawDeathDenArrival()
        {
            view.ShakeScene();
            view.Actor(content.deathDenFire, .21f, .47f, .07f);
            view.Actor(content.deathDenFire, .77f, .46f, .08f);
            view.Actor(content.deathDenFire, .65f, .67f, .055f);
            foreach (var (x, y, height) in new[] { (.32f, .44f, .04f), (.70f, .50f, .05f), (.44f, .65f, .035f) })
            {
                var rock = view.Actor(content.deathDenRock, x, y, height);
                view.MoveActor(rock, new Vector2(0, .12f), .55f, hideAtEnd: true);
            }
        }

        private void DrawFinaleDialogue(string id, string speaker)
        {
            if (id is "secondNecromancerIntro" or "secondNecromancerCaptive" or "secondSacrificeHero" or "secondSacrificeCaptive"
                or "secondNecromancerVictory" or "secondNecromancerVictoryRescued")
            {
                DrawNecromancerActors(id);
                if (run.page == StoryPage.PassageVictory && run.dialogue >= (id == "secondNecromancerVictoryRescued" ? 2 : 1))
                    DrawPassageExit(id == "secondNecromancerVictoryRescued", showGem: true);
                return;
            }
            if (id is "towerReturn" or "secondTowerReturn")
            {
                DrawTowerReturn(speaker);
                return;
            }
            if (id == "secondPassageIntro")
            {
                if (run.dialogue == content.Dialogue(id).Length - 1)
                {
                    view.Actor(Pose(HeroArt?.combat, 0, HeroPoses[3]), .48f, .35f, .24f);
                    foreach (var skeleton in new[] { CombatantId.PassageSkeletonFront, CombatantId.PassageSkeletonDiagonal, CombatantId.PassageSkeletonSide })
                    {
                        var (x, y, height) = PassageSkeletonPlacement(skeleton);
                        var actor = view.Actor(PassageSkeletonPose(skeleton), x, y - .06f, height);
                        view.MoveActor(actor, new Vector2(0, .06f), .63f);
                    }
                }
                else
                {
                    var wakes = run.dialogue == 0;
                    view.Actor(wakes ? Pose(HeroArt?.down, 2, HeroPoses[1]) : HeroPoses[1], .32f, .17f, wakes ? .12f : .18f);
                }
                return;
            }
            if (id is "passageIntro" or "passageThreat" or "passageVictory")
            {
                view.Actor(HeroPoses[1], .32f, .12f, .17f);
                if (run.dialogue != 0 || id != "passageIntro")
                {
                    var art = EnemyArt(CombatantId.MortalProjection);
                    var approaches = id == "passageThreat" && speaker == "Narrador";
                    view.Actor(id == "passageVictory" ? art.hurt[1] : art.idle[0], .65f, .40f, approaches ? .39f : .32f);
                    view.Effect("violet-glow", .65f, .58f, .12f, loop: true, tint: new Color(.43f, .95f, .24f, .7f));
                    if (approaches)
                    {
                        view.Actor(content.projectionRightHand, .44f, .36f, .27f);
                        view.Actor(content.projectionLeftHand, .84f, .29f, .23f);
                    }
                }
                return;
            }
            var captured = id is "kingWins" or "secondKingWins";
            if (id == "secondKingDefeated" || id.StartsWith("secondCrown", StringComparison.Ordinal))
            {
                DrawSecondCrownActors(id);
                return;
            }
            var player = captured ? Pose(HeroArt?.down, 0, HeroPoses[1]) : HeroPoses[run.secondCampaign ? 1 : 3];
            if (run.page == StoryPage.FinaleIntro)
            {
                var opponent = StoryFinale.Opponent(run);
                var revealed = AtFinaleReveal(id);
                var transformed = opponent == CombatantId.DemonKingFinal && revealed;
                if (transformed)
                {
                    DrawDeathDenRupture();
                    view.ShakeScene();
                }
                else DrawDeathDenCircle();
                var injured = run.secondCampaign && opponent == CombatantId.DemonKingFinal;
                if (injured) player = Pose(transformed ? HeroArt?.hurt : HeroArt?.down, 0, player);
                view.Actor(player, .30f, transformed ? .34f : .25f, injured && !transformed ? .115f : .18f);
                if (opponent == CombatantId.DemonKing && (revealed || id == "directKingIntro" && run.secondCampaign))
                    DrawDeathDenArrival();
                if (!revealed)
                {
                    if (opponent == CombatantId.DemonKingFinal)
                        view.Actor(EnemyArt(CombatantId.DemonKing).hurt[1], .50f, .52f, .31f);
                    return;
                }
                DrawFinaleOpponent(opponent, .50f, .53f);
                return;
            }
            if (captured && run.finaleStage == 6)
            {
                DrawDeathDenRupture();
                view.Actor(player, .30f, .34f, .11f);
                view.Actor(EnemyArt(CombatantId.DemonKingFinal).idle[0], .50f, .53f, .38f);
                return;
            }
            view.Actor(player, .30f, .25f, .18f);
            if (captured || id == "heroWins")
            {
                var king = run.finaleStage == 6 ? CombatantId.DemonKingFinal : CombatantId.DemonKing;
                var art = EnemyArt(king);
                view.Actor(captured ? art.idle[0] : art.hurt[1], .67f, .41f, .28f);
            }
        }

        private void DrawSecondCrownActors(string id)
        {
            DrawDeathDenRupture();
            var beat = run.dialogue;
            var executes = id == "secondCrownKingExecuted";
            var takes = id == "secondCrownTaken";
            var fallen = id == "secondKingDefeated";
            var king = EnemyArt(CombatantId.DemonKingFinal);
            var mage = run.hero == CombatantId.Mage;
            var hero = HeroPoses[1];
            if (takes && beat == 2) hero = Pose(HeroArt?.hurt, 0, hero);
            if (takes && beat >= 3)
                hero = beat == 5 ? mage ? content.mageCrownActivation : content.warriorCrownActivation :
                    mage ? content.demonMageFinal : content.demonWarriorFinal;
            if (!takes || beat < 7)
                view.Actor(hero, .30f, .34f, takes && beat >= 3 ? .25f : .18f);

            if (!executes || beat == 0)
            {
                var kingSprite = takes && beat > 0 ? content.fallenKing : fallen ? king.down[1] : king.hurt[1];
                var image = view.Actor(kingSprite, .67f, .45f, takes && beat > 0 ? .20f : fallen ? .20f : .32f);
                if ((executes || takes) && beat == 0)
                {
                    for (var i = 0; i < 3; i++)
                        view.Effect("shockwave", .67f, .55f, .16f + .10f * i, delay: .12f * i, tint: new Color(1f, .91f, .65f));
                    view.MoveActor(image, new Vector2(0, .06f), .6f, hideAtEnd: true);
                }
            }
            if (executes || takes && beat <= 2)
            {
                var x = takes && beat > 0 ? .34f : .67f;
                var y = takes && beat > 0 ? .54f : .70f;
                view.Effect("violet-glow", x, y, .13f, loop: true, tint: new Color(1f, .72f, .32f));
                // The crown is the glowing upper edge of the existing mage activation pose.
                view.SpriteSection(content.mageCrownActivation, new Rect(9f / 36, 39f / 48, 17f / 36, 8f / 48),
                    new Rect(x - .038f, y - .018f, .076f, .036f));
            }
            if (id == "secondCrownRevelation" && beat == 0 || takes && beat is (3 or 5 or 7))
                view.Effect("shockwave", takes ? .30f : .67f, takes ? .46f : .55f, .48f);

            var position = 0;
            foreach (LegionAlly ally in Enum.GetValues(typeof(LegionAlly)))
            {
                if ((run.finaleSurvivors & ally) == 0) continue;
                if (executes && beat >= 6) break;
                var image = DrawFinaleAlly(StoryFinale.AllyCombatant(run, ally), position++, cinematic: true);
                var rect = image.rectTransform;
                var feet = new Vector2((rect.anchorMin.x + rect.anchorMax.x) / 2, rect.anchorMin.y);
                if (executes && beat == 5)
                {
                    view.Effect("shockwave", feet.x, feet.y + .08f, .18f);
                    view.MoveActor(image, new Vector2(0, .04f), .55f, hideAtEnd: true);
                }
                else if (takes && beat == 7)
                    view.MoveActor(image, (new Vector2(.31f, .34f) - feet) * .68f, .65f);
            }
        }

        private void DrawFinaleOpponent(CombatantId opponent, float x, float y)
        {
            var height = opponent switch
            {
                CombatantId.DemonKing => .33f,
                CombatantId.DemonKingFinal => .38f,
                _ => .24f
            };
            view.Actor(EnemyArt(opponent).combat[1], x, y, height);
        }

        private Image DrawTowerReturn(string speaker)
        {
            view.Effect("anteroom-portal", .50f, .419f, .16f, loop: true, heightScale: 1.52f);
            var hero = view.Actor(HeroPoses[1], .49f, .22f, .18f);
            foreach (var (statue, name, x, y, height, glowX) in new[]
            {
                (content.towerLionStatue, "Leão", .20f, .25f, .34f, .17f),
                (content.towerLambStatue, "Cordeiro", .73f, .29f, .24f, .68f),
                (content.towerEagleStatue, "Águia", .88f, .16f, .29f, .86f)
            })
            {
                view.Actor(statue, x, y, height);
                if (name == speaker) view.Effect("violet-glow", glowX, y + height * .78f, .055f, loop: true);
            }
            return hero;
        }

        private CombatantArt EnemyArt(CombatantId id) => id switch
        {
            CombatantId.PassageSkeletonFront or CombatantId.PassageSkeletonSide or CombatantId.PassageSkeletonDiagonal => content.Art(CombatantId.Skeleton),
            CombatantId.DemonKingFinal => content.Art(CombatantId.DemonKing, CombatantArtVariant.FinalPhase),
            _ => content.Art(id)
        };

        private void DrawFinaleAlly(CombatantState ally)
        {
            var position = battle.State.Legion.ToList().FindIndex(member => member.Id == ally.Id);
            finaleEnemies[ally.Id] = DrawFinaleAlly(ally.Id, position, ally.IsDefeated);
        }

        private Image DrawFinaleAlly(CombatantId id, int position, bool allyDefeated = false, bool cinematic = false)
        {
            var art = EnemyArt(id);
            var fallback = id switch
            {
                CombatantId.LakeLady => content.lakeLady,
                CombatantId.Knight => content.knightPose,
                CombatantId.TreasureGuardian => content.treasureGuardian.Portrait,
                CombatantId.Warrior => content.warrior.Portrait,
                _ => content.mage.Portrait
            };
            var row = position / 3;
            var column = position % 3;
            var x = cinematic ? .46f + .12f * column - .05f * row : .42f + .15f * column;
            var y = cinematic ? .30f - .09f * row : .21f - .08f * row;
            var height = id switch { CombatantId.TreasureGuardian => .23f, CombatantId.LakeLady => .15f, _ => .17f };
            return view.Actor(Pose(allyDefeated ? art?.down : art?.combat, 0, fallback), x, y, allyDefeated ? .11f : height);
        }

        private Image OpponentImage(CombatantId id) => run.page == StoryPage.FinaleBattle ? finaleEnemies[id] : opponentImage;

        private (float x, float y, float height) PassageSkeletonPlacement(CombatantId id) => id switch
        {
            CombatantId.PassageSkeletonFront => (.25f, .62f, .19f),
            CombatantId.PassageSkeletonDiagonal => (.76f, .59f, .16f),
            _ => (.64f, .18f, .25f)
        };

        private Sprite PassageSkeletonPose(CombatantId id) => id switch
        {
            CombatantId.PassageSkeletonFront => content.passageSkeletonFront,
            CombatantId.PassageSkeletonSide => content.passageSkeletonSide,
            _ => EnemyArt(id).combat[1]
        };

        private void DrawFinaleBattle(BattleState state)
        {
            var stage = run.finaleStage;
            var projection = stage == 1 && !run.secondCampaign;
            DrawBattleArena(StoryFinale.Opponent(run), stage < 2 ? PassageTitle : DenTitle);
            finaleEnemies.Clear();
            var opponents = state.Opponents;
            var target = opponents.FirstOrDefault(enemy => !enemy.IsDefeated && enemy.Id == finaleTarget)
                ?? opponents.FirstOrDefault(enemy => !enemy.IsDefeated) ?? state.Opponent;
            finaleTarget = target.Id;
            var (heroX, heroY, heroHeight) = stage switch
            {
                0 => (.48f, .35f, .24f),
                1 => (.28f, .15f, .24f),
                5 => (.28f, .23f, .20f),
                6 => (.30f, .22f, .20f),
                _ => (.29f, .25f, .22f)
            };
            heroImage = view.Actor(Pose(HeroArt?.combat, 0, HeroPoses[3]), heroX, heroY, heroHeight);
            for (var i = 0; i < opponents.Count; i++)
            {
                var enemy = opponents[i];
                var art = EnemyArt(enemy.Id);
                var sprite = enemy.IsDefeated ? art.down[1] : stage == 0 ? PassageSkeletonPose(enemy.Id) : art.combat[1];
                var (x, y, height) = stage == 0 ? PassageSkeletonPlacement(enemy.Id) : enemy.Id switch
                {
                    CombatantId.MortalProjection => (.68f, .51f, .44f),
                    CombatantId.DemonKing => (.72f, .51f, .32f),
                    CombatantId.DemonKingFinal => (.68f, .48f, .38f),
                    _ => (.72f, .54f, .22f)
                };
                finaleEnemies.Add(enemy.Id, view.Actor(sprite, x, y, height));
                if (!enemy.IsDefeated && opponents.Count > 1)
                    view.Hotspot(enemy.Configuration.DisplayName, x, y - .04f, () =>
                    {
                        finaleTarget = enemy.Id;
                        BattleScreen();
                    }, display: (enemy.Id == finaleTarget ? "› " : "") + (i + 1), investigation: false);
            }
            foreach (var ally in state.Legion) DrawFinaleAlly(ally);
            if (projection)
            {
                projectionRightHand = view.Actor(content.projectionRightHand, .40f, .44f, .47f);
                projectionRightHand.rectTransform.localRotation = Quaternion.Euler(0, 0, -22);
                projectionLeftHand = view.Actor(content.projectionLeftHand, .87f, .26f, .30f);
            }
            if (target.Id == CombatantId.DemonKing)
            {
                view.Actor(content.deathDenFire, .16f, .4f, .095f);
                view.Actor(content.deathDenFire, .84f, .45f, .10f);
                if (state.Round == 1)
                {
                    view.Effect("shockwave", .65f, .42f, .46f);
                    foreach (var (x, y, height, angle) in new[]
                    {
                        (.42f, .34f, .05f, -24f), (.54f, .54f, .04f, 14f), (.82f, .35f, .07f, 32f)
                    })
                    {
                        var rock = view.Actor(content.deathDenRock, x, y, height);
                        rock.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                        view.MoveActor(rock, new Vector2(0, .12f), .55f, hideAtEnd: true);
                    }
                }
            }
            if (target.Id == CombatantId.DemonKingFinal)
            {
                view.Actor(content.deathDenMark, .47f, .24f, .12f);
                view.Actor(content.deathDenMark, .78f, .36f, .12f);
                var soul = view.Actor(content.deathDenSoul, .14f, .68f, .08f);
                view.MoveActor(soul, new Vector2(.09f, .14f), 2.8f);
            }

            opponentImage = OpponentImage(target.Id);
            view.BeginBattleHud();
            heroHealth = view.Health(true, Hero.DisplayName, state.Hero.CurrentHealth, state.Hero.Stats.MaximumHealth);
            opponentHealth = view.Health(false, target.Configuration.DisplayName, target.CurrentHealth, target.Stats.MaximumHealth);
        }

        private void CompleteFinaleBattle()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun && battle is Battle developmentBattle) developmentBattle.ClearDevelopmentConsumables();
#endif
            var victory = battle.State.Phase == BattlePhase.Victory;
            var before = battle.State.Hero.Stats;
            StoryFinale.RecordBattle(run, battle);
            battle = null;
            Save();
            if (run.page == StoryPage.FinaleBattle)
            {
                Draw(FinaleArena(run.finaleStage), run.finaleStage < 2 ? PassageTitle : DenTitle);
                view.SetContext("O estado anterior à batalha foi preservado.");
                view.Choice("Repetir batalha", Render, 0, 2);
                view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
            }
            else if (run.page == StoryPage.FinaleDialogue)
                StartCoroutine(FinaleFlash(run.finaleWon ? Color.white : new Color(.7f, .035f, .06f), StoryPage.FinaleDialogue));
            else
            {
                Render();
                if (run.secondCampaign && run.page == StoryPage.PassageVictory && run.unionGem)
                    view.ShowGain("Gema da União", "Ativa o chamado do Amuleto da Legião com dois fragmentos.");
                else if (victory)
                {
                    var after = RestoreFinaleHero(run).Stats;
                    ShowExperience(new ExperienceGain(after.Attack - before.Attack, after.Defense - before.Defense),
                        run.secondCampaign && run.page == StoryPage.PassageThreat && run.necromancerFirstDefeated ? 2 : 0);
                }
            }
        }
    }
}

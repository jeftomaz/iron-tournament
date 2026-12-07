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
        private readonly Dictionary<CombatantId, Image> finaleEnemies = new();
        private CombatantId finaleTarget;
        private IBattle shownKingConfrontation;
        private int kingConfrontationLine;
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
                    Dialogue(run.secondCampaign ? "secondPassageIntro" : "passageIntro", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageThreat:
                    if (run.secondCampaign) RenderNecromancer();
                    else Dialogue("passageThreat", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageVictory:
                    Dialogue(run.secondCampaign ? "secondNecromancerVictory" : "passageVictory", content.passageFrontal, PassageTitle,
                        () => StartCoroutine(FinaleFlash(Color.white, StoryPage.TowerReturn)));
                    break;
                case StoryPage.TowerReturn:
                    Dialogue(run.secondCampaign ? "secondTowerReturn" : "towerReturn", content.towerArch, "Torre da Perdição",
                        () =>
                        {
                            if (run.secondCampaign) Go(StoryPage.DeathDenChapter);
                            else StartCoroutine(CrossTowerPortal());
                        });
                    break;
                case StoryPage.DeathDenChapter:
                    view.ChapterCard("CAPÍTULO V\nAquele Que Traz a Noite");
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
                        !run.secondCampaign && AtFinaleReveal(intro) ? content.deathDenDimension : content.deathDenCracked;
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
                    Dialogue(run.finaleWon ? "heroWins" : run.secondCampaign ? "secondKingWins" : "kingWins", FinaleArena(run.finaleStage), DenTitle,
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
            }
            var lines = content.Dialogue("secondKingConfrontation");
            if (kingConfrontationLine >= lines.Length)
            {
                BattleScreen();
                return;
            }
            Draw(FinaleArena(run.finaleStage), DenTitle);
            DrawFinaleDialogue("heroWins", "");
            var line = lines[kingConfrontationLine];
            view.Text(line.speaker, line.text.Replace("[classe do protagonista]", Hero.DisplayName));
            view.Choice("Continuar", () => { kingConfrontationLine++; RenderFinaleBattle(); });
        }

        private void RenderCrownEnding()
        {
            var arena = FinaleArena(run.finaleStage);
            void DrawChoice()
            {
                Draw(arena, DenTitle);
                DrawFinaleDialogue("heroWins", "");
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
                        view.Choice("Executar o Rei Demônio", () => Advance(CrownEnding.Revelation));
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
                    Dialogue(run.crownEnding == CrownEnding.KingExecuted ? "secondCrownKingExecuted" : "secondCrownTaken",
                        arena, DenTitle, () => StartCoroutine(FinaleFlash(Color.white, StoryPage.FinaleCard)));
                    break;
            }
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
                Dialogue(run.necromancerSacrifice == NecromancerSacrifice.Hero ? "secondSacrificeHero" : "secondSacrificeCaptive",
                    content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                return;
            }
            Dialogue("secondNecromancerCaptive", content.passageFrontal, PassageTitle, () =>
            {
                Draw(content.passageFrontal, PassageTitle);
                DrawNecromancerActors(captive: true);
                view.SetContext("Sua vida em troca da vida de quem capturei. Faça sua escolha.");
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

        private void DrawNecromancerActors(bool captive)
        {
            view.Actor(HeroPoses[1], .31f, .13f, .20f);
            view.Actor(Pose(EnemyArt(CombatantId.Necromancer)?.idle, 1, null), .69f, .34f, .24f);
            if (!captive) return;
            var hostage = run.NecromancerCaptive switch
            {
                LegionAlly.LakeLady => content.capturedLady,
                LegionAlly.Vampire => content.capturedVampire,
                _ => run.previousChildSaved ? content.guardianMask : content.capturedSpecter
            };
            if (hostage != null) view.Actor(hostage, .56f, .28f, .18f);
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
            busy = true;
            Draw(content.towerArch, "Torre da Perdição");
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
                view.Actor(content.finalFlask, x + (i == 1 ? .035f : -.035f), y + .115f, .045f);
                view.Hotspot($"Frasco {i}", x, y - .07f, () =>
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
            if (!run.secondCampaign)
            {
                var opponent = StoryFinale.Opponent(run);
                DrawDeathDenCircle();
                view.Actor(HeroPoses[3], .30f, .25f, .18f);
                view.Actor(EnemyArt(opponent).down[1], .50f, .52f, opponent == CombatantId.DemonKing ? .23f : .15f);
            }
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
            if (id is "secondNecromancerIntro" or "secondNecromancerCaptive" or "secondSacrificeHero" or "secondSacrificeCaptive" or "secondNecromancerVictory")
            {
                DrawNecromancerActors(id is "secondNecromancerCaptive" or "secondSacrificeHero" or "secondSacrificeCaptive");
                return;
            }
            if (id is "towerReturn" or "secondTowerReturn")
            {
                DrawTowerReturn(speaker);
                return;
            }
            if (id is "passageIntro" or "passageThreat" or "passageVictory" or "secondPassageIntro")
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
            var crownTransformation = id == "secondCrownTaken" && run.dialogue >= 2;
            var player = crownTransformation ? run.hero == CombatantId.Mage ? content.demonMageFinal : content.demonWarriorFinal
                : captured ? Pose(HeroArt?.down, 0, HeroPoses[1]) : HeroPoses[run.secondCampaign ? 1 : 3];
            if (!run.secondCampaign && run.page == StoryPage.FinaleIntro)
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
                view.Actor(player, .30f, transformed ? .34f : .25f, .18f);
                if (!revealed)
                {
                    if (opponent == CombatantId.DemonKingFinal)
                        view.Actor(EnemyArt(CombatantId.DemonKing).hurt[1], .50f, .52f, .31f);
                    return;
                }
                if (opponent == CombatantId.DemonKing) DrawDeathDenArrival();
                DrawFinaleOpponent(opponent, .50f, .53f);
                return;
            }
            if (!run.secondCampaign && captured && run.finaleStage == 6)
            {
                DrawDeathDenRupture();
                view.Actor(player, .30f, .34f, .11f);
                view.Actor(EnemyArt(CombatantId.DemonKingFinal).idle[0], .50f, .53f, .38f);
                return;
            }
            view.Actor(player, .30f, .25f, .18f);
            if (run.page == StoryPage.FinaleIntro)
                DrawFinaleOpponent(StoryFinale.Opponent(run), .66f, .42f);
            else if (captured || id == "heroWins" || id.StartsWith("secondCrown", StringComparison.Ordinal) || id == "secondKingDefeated")
            {
                var king = run.finaleStage == 6 ? CombatantId.DemonKingFinal : CombatantId.DemonKing;
                var art = EnemyArt(king);
                if (id != "secondCrownKingExecuted")
                    view.Actor(id == "secondCrownTaken" ? content.fallenKing : captured ? art.idle[0] : art.hurt[1], .67f, .41f, .28f);
                else view.Effect("violet-glow", .67f, .56f, .17f, loop: true);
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
            var art = EnemyArt(ally.Id);
            var fallback = ally.Id switch
            {
                CombatantId.LakeLady => content.lakeLady,
                CombatantId.Knight => content.knightPose,
                CombatantId.TreasureGuardian => content.treasureGuardian.Portrait,
                CombatantId.Warrior => content.warrior.Portrait,
                _ => content.mage.Portrait
            };
            finaleEnemies[ally.Id] = view.Actor(Pose(ally.IsDefeated ? art?.down : art?.combat, 0, fallback),
                .42f + .14f * (position % 3), .16f - .09f * (position / 3), ally.IsDefeated ? .12f : .18f);
        }

        private Image OpponentImage(CombatantId id) => run.page == StoryPage.FinaleBattle ? finaleEnemies[id] : opponentImage;

        private void DrawFinaleBattle(BattleState state)
        {
            var stage = run.finaleStage;
            var projection = stage == 1 && !run.secondCampaign;
            var surround = stage == 0 && !run.secondCampaign;
            DrawBattleArena(StoryFinale.Opponent(run), stage < 2 ? PassageTitle : DenTitle);
            finaleEnemies.Clear();
            var opponents = state.Opponents;
            var target = opponents.FirstOrDefault(enemy => !enemy.IsDefeated && enemy.Id == finaleTarget)
                ?? opponents.FirstOrDefault(enemy => !enemy.IsDefeated) ?? state.Opponent;
            finaleTarget = target.Id;
            var (heroX, heroY, heroHeight) = stage switch
            {
                0 when surround => (.48f, .35f, .24f),
                0 => (.29f, .22f, .28f),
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
                var sprite = enemy.IsDefeated ? art.down[1] : enemy.Id switch
                {
                    CombatantId.PassageSkeletonFront => content.passageSkeletonFront,
                    CombatantId.PassageSkeletonSide => content.passageSkeletonSide,
                    _ => art.combat[1]
                };
                var (x, y) = enemy.Id switch
                {
                    CombatantId.PassageSkeletonFront => surround ? (.25f, .62f) : (.60f, .48f),
                    CombatantId.PassageSkeletonDiagonal => surround ? (.76f, .59f) : (.72f, .61f),
                    CombatantId.PassageSkeletonSide => surround ? (.64f, .18f) : (.83f, .51f),
                    CombatantId.MortalProjection => (.68f, .51f),
                    CombatantId.DemonKing => (.72f, .51f),
                    CombatantId.DemonKingFinal => (.68f, .48f),
                    _ => (.72f, .54f)
                };
                var height = enemy.Id switch
                {
                    CombatantId.PassageSkeletonFront => .19f,
                    CombatantId.PassageSkeletonDiagonal => .16f,
                    CombatantId.PassageSkeletonSide => surround ? .25f : .18f,
                    CombatantId.MortalProjection => .44f,
                    CombatantId.DemonKing => .32f,
                    CombatantId.DemonKingFinal => .38f,
                    _ => .22f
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
                    ShowExperience(new ExperienceGain(after.Attack - before.Attack, after.Defense - before.Defense));
                }
            }
        }
    }
}

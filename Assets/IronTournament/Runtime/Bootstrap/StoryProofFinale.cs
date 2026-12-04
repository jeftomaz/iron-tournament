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
        private Image projectionLeftHand, projectionRightHand;

        internal static CombatantState FinaleEntryHero(StoryRun run, StoryContent content)
        {
            var hero = ContentMapper.BuildCombatant(run.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true);
            var goblin = ContentMapper.BuildEncounter(content.goblin, story: true);
            var skeleton = ContentMapper.BuildEncounter(content.skeleton, story: true);
            var knight = ContentMapper.BuildEncounter(content.knight, story: true);
            var werewolf = ContentMapper.BuildEncounter(content.werewolf, story: true);
            return run.guardianDefeated ? StoryEncounter.RestoreGuardianVictory(run, hero, goblin, skeleton, knight, werewolf)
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
                    Dialogue("passageIntro", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageThreat:
                    Dialogue("passageThreat", content.passageFrontal, PassageTitle, () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.PassageVictory:
                    Dialogue("passageVictory", content.passageFrontal, PassageTitle,
                        () => StartCoroutine(FinaleFlash(Color.white, StoryPage.TowerReturn)));
                    break;
                case StoryPage.TowerReturn:
                    Dialogue("towerReturn", content.towerArch, "Torre da Perdição", () => Go(StoryPage.DeathDenChapter));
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
                    view.Actor(HeroPoses[1], .37f, .13f, .23f);
                    view.SetContext("Um tapete vermelho leva até um círculo iluminado por velas.");
                    view.Choice("Avançar", () => Go(StoryPage.FinaleIntro));
                    break;
                case StoryPage.FinaleIntro:
                    var intro = new[] { "denIntro", "afterLion", "afterLamb", "afterEagle", "afterKing" }[run.finaleStage - 2];
                    Dialogue(intro, FinaleArena(run.finaleStage == 6 ? 5 : 2), DenTitle,
                        () => Go(StoryPage.FinaleBattle));
                    break;
                case StoryPage.FinaleBattle:
                    if (battle == null)
                    {
                        finaleTarget = StoryFinale.Opponent(run);
                        battle = StoryFinale.StartBattle(run, RestoreFinaleHero(run), SkeletonEncounter.Opponent);
                    }
                    BattleScreen();
                    break;
                case StoryPage.FinaleReward:
                    DrawFinaleReward();
                    break;
                case StoryPage.FinaleDialogue:
                    Dialogue(run.finaleWon ? "heroWins" : "kingWins", FinaleArena(run.finaleStage), DenTitle,
                        () => StartCoroutine(FinaleFlash(run.finaleWon ? Color.white : new Color(.7f, .035f, .06f), StoryPage.FinaleCard)));
                    break;
                case StoryPage.FinaleCard:
                    view.ChapterCard(null);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (developmentRun)
                    {
                        view.SceneTitle("O Fim?");
                        view.Choice("Menu principal", Home);
                        break;
                    }
#endif
                    StartCoroutine(ShowFinaleCard());
                    break;
            }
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

        private IEnumerator ShowFinaleCard()
        {
            busy = true;
            yield return new WaitForSecondsRealtime(2);
            var title = view.SceneTitle("O Fim");
            yield return new WaitForSecondsRealtime(1);
            title.text = "O Fim?";
            busy = false;
            if (run.finaleWon)
                view.Choice("Continuar", () => FinishFirstCampaign(continueCampaign: true), 0, 2);
            view.Choice("Menu principal", () => FinishFirstCampaign(continueCampaign: false),
                run.finaleWon ? 1 : 0, run.finaleWon ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void FinishFirstCampaign(bool continueCampaign)
        {
            run.finaleClosed = true;
            if (run.finaleWon && !completedCampaign.Save(run))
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
            for (var i = 1; i <= 2; i++)
            {
                var flask = i;
                var x = i == 1 ? .32f : .83f;
                var y = i == 1 ? .34f : .25f;
                var statue = view.Actor(content.hoodedStatue, x, y, .24f);
                if (i == 2) statue.rectTransform.localScale = new Vector3(-1, 1, 1);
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
            view.SetContext("Escolha um saque.");
            var rewards = StoryFinale.Rewards(run, Encounter.DropPool, run.finaleStage);
            for (var i = 0; i < rewards.Count; i++)
            {
                var reward = rewards[i];
                var detail = reward.Id == ItemId.HealingPotion ? "Recupera 50% do HP máximo" : DescribeItem(reward);
                view.RewardChoice(reward.DisplayName, detail, () =>
                {
                    var player = RestoreFinaleHero(run);
                    var before = player.CurrentHealth;
                    StoryFinale.TakeReward(run, player, Encounter.DropPool, reward.Id);
                    Save();
                    Render();
                    ShowReward(reward, player.CurrentHealth - before);
                }, i, rewards.Count);
            }
        }

        private void DrawFinaleDialogue(string id, string speaker)
        {
            if (id == "towerReturn")
            {
                view.Effect("anteroom-portal", .50f, .419f, .16f, loop: true, heightScale: 1.52f);
                view.Actor(HeroPoses[1], .49f, .22f, .18f);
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
                return;
            }
            if (id is "passageIntro" or "passageThreat" or "passageVictory")
            {
                view.Actor(HeroPoses[1], .32f, .12f, .17f);
                if (run.dialogue != 0 || id != "passageIntro")
                {
                    var art = EnemyArt(CombatantId.MortalProjection);
                    view.Actor(id == "passageVictory" ? art.hurt[1] : art.idle[0], .65f, .40f, .32f);
                    view.Effect("violet-glow", .65f, .58f, .12f, loop: true, tint: new Color(.43f, .95f, .24f, .7f));
                }
                return;
            }
            var player = id == "kingWins" ? Pose(HeroArt?.down, 0, HeroPoses[1]) : HeroPoses[1];
            view.Actor(player, .30f, .25f, .18f);
            if (run.page == StoryPage.FinaleIntro)
            {
                var opponent = StoryFinale.Opponent(run);
                var height = opponent switch
                {
                    CombatantId.DemonKing => .33f,
                    CombatantId.DemonKingFinal => .38f,
                    _ => .24f
                };
                view.Actor(EnemyArt(opponent).combat[1], .66f, .42f, height);
            }
            else if (id is "heroWins" or "kingWins")
            {
                var king = run.finaleStage == 6 ? CombatantId.DemonKingFinal : CombatantId.DemonKing;
                var art = EnemyArt(king);
                view.Actor(id == "kingWins" ? art.idle[0] : art.hurt[1], .67f, .41f, .28f);
            }
        }

        private CombatantArt EnemyArt(CombatantId id) => id switch
        {
            CombatantId.PassageSkeletonFront or CombatantId.PassageSkeletonSide or CombatantId.PassageSkeletonDiagonal => content.Art(CombatantId.Skeleton),
            CombatantId.DemonKingFinal => content.Art(CombatantId.DemonKing, CombatantArtVariant.FinalPhase),
            _ => content.Art(id)
        };

        private Image OpponentImage(CombatantId id) => run.page == StoryPage.FinaleBattle ? finaleEnemies[id] : opponentImage;

        private void DrawFinaleBattle(BattleState state)
        {
            var stage = run.finaleStage;
            var projection = stage == 1;
            Draw(BattleBackground(StoryFinale.Opponent(run)), stage < 2 ? PassageTitle : DenTitle, combat: true);
            finaleEnemies.Clear();
            var opponents = state.Opponents;
            var target = opponents.FirstOrDefault(enemy => !enemy.IsDefeated && enemy.Id == finaleTarget)
                ?? opponents.FirstOrDefault(enemy => !enemy.IsDefeated) ?? state.Opponent;
            finaleTarget = target.Id;
            var (heroX, heroY, heroHeight) = stage switch
            {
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
                    CombatantId.PassageSkeletonFront => (.60f, .48f),
                    CombatantId.PassageSkeletonDiagonal => (.72f, .61f),
                    CombatantId.PassageSkeletonSide => (.83f, .51f),
                    CombatantId.MortalProjection => (.68f, .51f),
                    CombatantId.DemonKing => (.72f, .51f),
                    CombatantId.DemonKingFinal => (.68f, .48f),
                    _ => (.72f, .54f)
                };
                var height = enemy.Id switch
                {
                    CombatantId.PassageSkeletonFront => .19f,
                    CombatantId.PassageSkeletonDiagonal => .16f,
                    CombatantId.PassageSkeletonSide => .18f,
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
            if (projection)
            {
                projectionRightHand = view.Actor(content.projectionRightHand, .29f, .44f, .47f);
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
                Draw(FinaleArena(run.finaleStage), PassageTitle);
                view.SetContext("O estado anterior à batalha foi preservado.");
                view.Choice("Repetir batalha", Render, 0, 2);
                view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
            }
            else if (run.page == StoryPage.FinaleDialogue)
                StartCoroutine(FinaleFlash(run.finaleWon ? Color.white : new Color(.7f, .035f, .06f), StoryPage.FinaleDialogue));
            else
            {
                Render();
                if (victory)
                {
                    var after = RestoreFinaleHero(run).Stats;
                    ShowExperience(new ExperienceGain(after.Attack - before.Attack, after.Defense - before.Defense));
                }
            }
        }
    }
}

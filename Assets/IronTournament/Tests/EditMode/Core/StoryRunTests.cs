using System;
using System.Linq;
using NUnit.Framework;

namespace IronTournament.Core.Tests
{
    public sealed class StoryRunTests
    {
        [Test]
        public void SecondCampaignUsesSpecterAndCrystalAfterOfferingSoup()
        {
            var first = StoryRun.Create(CombatantId.Warrior, 17);
            first.finaleClosed = true;
            Assert.That(StoryRun.CreateFromCompletion(CombatantId.Mage, 20, first).secondCampaign, Is.False);
            first.finaleWon = true;
            first.lastCallDeclined = true;
            var next = StoryRun.CreateFromCompletion(CombatantId.Mage, 20, first);
            Assert.That(next.FirstOpponent, Is.EqualTo(CombatantId.LesserSpecter));
            Assert.That(next.previousVampireSpared, Is.False);
            next.page = StoryPage.Village;
            next.EnterHouse(System.Array.IndexOf(next.houses, 3));
            Assert.That(next.CollectFood(), Is.True);
            Assert.That(next.LeaveHouse(), Is.False);
            next.page = StoryPage.AfterBattle;
            next.victoryHealth = 55;
            Assert.That(next.OfferSoupToSpecter(), Is.True);
            Assert.That(next.OfferSoupToSpecter(), Is.False);
            Assert.That(next.food, Is.False);
            Assert.That(next.crystal, Is.False);
            Assert.DoesNotThrow(next.Validate);
            Assert.That(next.CollectSpecterCrystal(), Is.True);
            Assert.That(next.CollectSpecterCrystal(), Is.False);
            Assert.That(next.crystal, Is.True);
            Assert.DoesNotThrow(next.Validate);
        }


        private static StoryRun New(CombatantId hero = CombatantId.Warrior)
        { var run = StoryRun.Create(hero, 417); run.page = StoryPage.Village; return run; }
        private static void Visit(StoryRun run, int slot)
        { run.EnterHouse(slot); run.LeaveHouse(); }

        private static StoryRun BridgeReady(CombatantId hero = CombatantId.Warrior, int seed = 417)
        {
            var run = StoryRun.Create(hero, seed); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = ItemId.HealingPotion; run.victoryHealth = 70; run.rewardAttack = 30;
            run.skeletonTrigger = 4; run.gravesVisited = 7; run.activeGrave = 3;
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 40;
            run.skeletonReward = ItemId.AttackGem; run.page = StoryPage.SkeletonFinished;
            run.EnterBridge(); return run;
        }

        private static StoryRun HallReady()
        {
            var run = BridgeReady();
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new ScriptedRandomSource());
            run.CollectBridgeItem(); run.LeaveCage(); run.LeaveBridge();
            run.knightDefeated = true; run.knightHealth = 40; run.knightAttack = 30; run.knightReward = ItemId.AttackGem;
            run.page = StoryPage.Anteroom; run.EnterCarnalHall();
            return run;
        }

        private static StoryRun CracksReady(int seed = 417, CombatantId hero = CombatantId.Warrior)
        {
            var run = BridgeReady(hero, seed);
            run.EnterCage(0, new ScriptedRandomSource()); run.LeaveCage();
            run.EnterCage(1, new ScriptedRandomSource(0));
            run.ReachLake(); run.ReachWanderersStairs(); run.MeetGreaterSpecter();
            run.specterDefeated = true; run.specterHealth = 40; run.page = StoryPage.CatacombsEntrance;
            run.BeginCrackExploration(); return run;
        }

        private static StoryRun MazeReady(int health)
        {
            var run = CracksReady(); run.specterHealth = health;
            run.EnterCrack(0, new ScriptedRandomSource()); run.LeaveCrack();
            run.EnterCrack(1, new ScriptedRandomSource()); run.LeaveCrack();
            run.EnterCrack(2, new ScriptedRandomSource(0));
            run.EnterMindMaze(); return run;
        }

        private static StoryRun PrisonReady(CombatantId hero)
        {
            var run = CracksReady(hero: hero); run.specterHealth = 100;
            foreach (var item in new[] { CrackContent.WhiteKey, CrackContent.IndigoKey })
            {
                var slot = Array.IndexOf(run.cracks, (int)item);
                run.EnterCrack(slot, new ScriptedRandomSource()); run.CollectCrackItem(); run.LeaveCrack();
            }
            var next = Array.FindIndex(run.cracks, x => x != (int)CrackContent.WhiteKey && x != (int)CrackContent.IndigoKey);
            run.EnterCrack(next, new ScriptedRandomSource(0)); run.EnterMindMaze(); run.EnterFirstMazeTunnel(); run.ContinueMindMaze();
            foreach (var destination in new[] { MazeLocation.B, MazeLocation.J, MazeLocation.L, MazeLocation.M, MazeLocation.Exit }) run.TraverseMaze(destination);
            run.EnterSoulsPrison(); return run;
        }

        private static StoryRun GuardianReady(bool specialItem = false)
        {
            var run = PrisonReady(CombatantId.Warrior); run.equipment = specialItem;
            run.prisonerEncountered = run.venomDecisionMade = run.devourerDefeated = true;
            run.prisonVisited |= 1 << 4; run.prisonOpened |= 1 << 4;
            run.LeaveSoulsPrison(); run.EnterTreasureRoom(); run.BeginGuardianQuestions();
            return run;
        }

        private static StoryRun TowerEntranceReady()
        {
            var run = GuardianReady();
            for (var i = 0; i < run.GuardianQuestionCount; i++) run.AnswerGuardian(GuardianDisposition.Pragmatic);
            run.AcceptGuardianPassage();
            run.LeaveTreasureRoom();
            run.EnterTower();
            return run;
        }

        private static StoryRun LibraryReady()
        {
            var run = HallReady();
            run.EnterCauldron(4, new ScriptedRandomSource()); run.CollectCauldronItem(); run.LeaveCauldron();
            run.werewolfAppeared = run.werewolfDefeated = true; run.werewolfHealth = 39; run.werewolfAttack = 35;
            run.werewolfReward = ItemId.AttackGem; run.LeaveCarnalHall(); run.EnterLibrary(); run.ExploreLibrary();
            return run;
        }

        [Test]
        public void VampireAppearsAfterSixDistinctShelvesAndUsesCurrentHealth()
        {
            var run = LibraryReady();
            for (var content = 0; content < 6; content++)
            {
                var slot = Array.IndexOf(run.libraryShelves, content);
                run.EnterLibraryShelf(slot); run.LeaveLibraryShelf();
                if (content == 0) { run.EnterLibraryShelf(slot); run.LeaveLibraryShelf(); }
                if (content < 5) Assert.That(run.page, Is.EqualTo(StoryPage.Library));
            }
            Assert.That(run.LibraryShelvesExplored, Is.EqualTo(6));
            Assert.That(run.page, Is.EqualTo(StoryPage.VampireIntro));
            Assert.That(run.vampireHealth, Is.EqualTo(38)); run.Validate();
        }

        [Test]
        public void CollectingBestiaryImmediatelyWakesVampireWithoutThornDamage()
        {
            var run = LibraryReady();
            run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, 6));
            Assert.That(run.CollectLibraryItem(), Is.True);
            Assert.That(run.bestiary, Is.True); Assert.That(run.page, Is.EqualTo(StoryPage.VampireIntro));
            Assert.That(run.vampireHealth, Is.EqualTo(38)); Assert.That(run.LibraryShelvesExplored, Is.EqualTo(1)); run.Validate();
        }

        [Test]
        public void LibraryKeysAndPathToTheGuardianSurviveCheckpoints()
        {
            var run = HallReady();
            run.EnterCauldron(4, new ScriptedRandomSource()); run.CollectCauldronItem(); run.LeaveCauldron();
            run.werewolfAppeared = run.werewolfDefeated = true; run.werewolfHealth = 35; run.werewolfAttack = 35;
            run.werewolfReward = ItemId.AttackGem; run.LeaveCarnalHall(); run.EnterLibrary(); run.Validate();
            var layout = (int[])run.libraryShelves.Clone(); run.ExploreLibrary();
            run.EnterLibraryShelf(Array.IndexOf(layout, 1)); Assert.That(run.CollectLibraryItem(), Is.True); run.LeaveLibraryShelf();
            run.EnterLibraryShelf(Array.IndexOf(layout, 5)); Assert.That(run.CollectLibraryItem(), Is.True); run.LeaveLibraryShelf();
            run.EnterLibraryTable(); Assert.That(run.CollectGreenKey(), Is.True); Assert.That(run.purpleKey, Is.False); run.LeaveLibraryTable();
            run.BeginVampire(34); run.Validate();
            run.vampireDefeated = true; run.page = StoryPage.VampireAfter; run.FinishVampireDialogue(); run.ResolveVampire(false);
            run.ReturnFromLibrary(); run.OpenTreasureWithGoldKey(); run.EnterTreasureRoom(); run.BeginGuardianQuestions();
            for (var i = 0; i < run.GuardianQuestionCount; i++) run.AnswerGuardian(GuardianDisposition.Pragmatic);
            run.AcceptGuardianPassage(); run.Validate();
            Assert.That(run.goldKey || run.greenKey, Is.False); Assert.That(run.secretRiposte, Is.True);
            Assert.That(run.libraryShelves, Is.EqualTo(layout)); Assert.That(run.page, Is.EqualTo(StoryPage.TreasureExplore));
            run.LeaveTreasureRoom();
            run.EnterTower();
            run.Validate();
        }

        [Test]
        public void GreenKeyOpensTheTowerAndConsumesBothLibraryKeys()
        {
            var run = LibraryReady();
            run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, 1));
            run.CollectLibraryItem();
            run.LeaveLibraryShelf();
            run.EnterLibraryTable();
            run.CollectGreenKey();
            run.LeaveLibraryTable();
            run.BeginVampire(34);
            run.vampireDefeated = true;
            run.page = StoryPage.VampireAfter;
            run.FinishVampireDialogue();
            run.ResolveVampire(false);
            run.ReturnFromLibrary();
            run.EnterTower();
            Assert.That(run.page, Is.EqualTo(StoryPage.TowerEntrance));
            Assert.That(run.goldKey || run.greenKey || run.guardianResolved, Is.False);
            run.Validate();
            Assert.Throws<InvalidOperationException>(() => run.OpenTreasureWithGoldKey());
        }

        [TestCase(0, new[] { 1, 0, 0, 2, 0 })]
        [TestCase(1, new[] { 0, 1, 0, 0, 2 })]
        [TestCase(2, new[] { 0, 0, 1, 0, 1 })]
        [TestCase(3, new[] { 0, 0, 2, 1, 0 })]
        [TestCase(4, new[] { 2, 0, 0, 0, 1 })]
        public void TurningAFloorAppliesItsRowAndTheReverseOpensThePortal(int floor, int[] rotations)
        {
            var run = TowerEntranceReady();
            run.BeginTowerPuzzle();
            var place = 1;
            run.towerLayout = 0;
            foreach (var rotation in rotations)
            {
                run.towerLayout += rotation * place;
                place *= StoryRun.TowerPaintingCount;
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => run.TurnTowerFloor(floor, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => run.TurnTowerFloor(5, 1));
            run.TurnTowerFloor(floor, 1);
            for (var i = 0; i < rotations.Length; i++) Assert.That(run.TowerRotation(i), Is.EqualTo(rotations[i] * 2 % 3));
            run.TurnTowerFloor(floor, -1);
            run.TurnTowerFloor(floor, -1);
            Assert.That(run.page, Is.EqualTo(StoryPage.TowerPortal));
            run.Validate();
            Assert.Throws<InvalidOperationException>(() => run.TurnTowerFloor(floor, 1));
        }

        [Test]
        public void TowerStartsFiveMovesAwayAndResetRestoresTheInitialLayout()
        {
            var run = TowerEntranceReady();
            run.BeginTowerPuzzle();
            var initial = run.towerLayout;
            run.TurnTowerFloor(0, 1);
            Assert.That(run.towerLayout, Is.Not.EqualTo(initial));
            run.ResetTowerPuzzle();
            Assert.That(run.towerLayout, Is.EqualTo(initial));
            var seen = new System.Collections.Generic.HashSet<int> { initial };
            var frontier = new[] { initial };
            for (var distance = 1; distance <= 5; distance++)
            {
                var next = new System.Collections.Generic.List<int>();
                foreach (var layout in frontier)
                for (var floor = 0; floor < StoryRun.TowerFloorCount; floor++)
                foreach (var direction in new[] { -1, 1 })
                {
                    run.page = StoryPage.TowerPuzzle;
                    run.towerLayout = layout;
                    run.TurnTowerFloor(floor, direction);
                    if (seen.Add(run.towerLayout)) next.Add(run.towerLayout);
                }
                Assert.That(seen.Contains(0), Is.EqualTo(distance == 5));
                frontier = next.Where(layout => layout != 0).ToArray();
            }
            Assert.That(seen.Count, Is.EqualTo(243));

            run.page = StoryPage.TowerPuzzle;
            run.towerLayout = initial;
            run.Validate();
            run.towerLayout = 1;
            run.Validate();
            run.towerLayout = 243;
            Assert.Throws<ArgumentException>(run.Validate);
            run.towerLayout = 0;
            Assert.Throws<ArgumentException>(run.Validate);
        }

        [Test]
        public void TowerShuffleVariesWithTheRunSeed()
        {
            var run = TowerEntranceReady();
            var layouts = new System.Collections.Generic.HashSet<int>();
            for (var seed = 0; seed < 16; seed++)
            {
                run.seed = seed;
                run.page = StoryPage.TowerEntrance;
                run.towerLayout = 0;
                run.BeginTowerPuzzle();
                run.Validate();
                layouts.Add(run.towerLayout);
            }
            Assert.That(layouts.Count, Is.GreaterThan(1));
        }

        [Test]
        public void PassageSkeletonsAttackInOrderAndReversionRestoresAllTargets()
        {
            var run = TowerEntranceReady();
            run.page = StoryPage.TowerPortal;
            var heroConfig = TestContent.Hero(CombatantId.Warrior, new CombatantStats(120, 80, 23),
                AbilityId.BasicAttack, AbilityId.RevertTurn);
            var hero = new CombatantState(heroConfig, heroConfig.BaseStats);
            StoryFinale.Enter(run, hero, false);
            run.page = StoryPage.FinaleBattle;
            var skeleton = TestContent.Enemy(CombatantId.Skeleton, 50, 20, 20);
            var battle = (Battle)StoryFinale.StartBattle(run, hero, skeleton);

            var result = battle.Submit(AbilityId.BasicAttack, CombatantId.PassageSkeletonDiagonal);
            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.Events.OfType<AbilityUsedEvent>().Select(action => action.Actor), Is.EqualTo(new[]
            {
                CombatantId.Warrior, CombatantId.PassageSkeletonFront, CombatantId.PassageSkeletonSide
            }));
            Assert.That(battle.State.Opponents[1].IsDefeated, Is.True);
            Assert.That(battle.Submit(AbilityId.BasicAttack, CombatantId.PassageSkeletonDiagonal).IsAccepted, Is.False);

            Assert.That(battle.Submit(AbilityId.RevertTurn).IsAccepted, Is.True);
            Assert.That(battle.State.Opponents.Select(enemy => enemy.CurrentHealth), Is.EqualTo(new[] { 50, 50, 50 }));
            Assert.That(hero.CurrentHealth, Is.EqualTo(120));
        }

        [Test]
        public void FinaleFlasksAreExclusiveAndTheirEffectsAreDeterministic()
        {
            var heroConfig = TestContent.Warrior();
            var healed = new int[2];
            for (var flask = 1; flask <= 2; flask++)
            {
                var run = TowerEntranceReady();
                run.page = StoryPage.TowerPortal;
                var hero = new CombatantState(heroConfig, heroConfig.BaseStats);
                StoryFinale.Enter(run, hero, false);
                run.page = StoryPage.DeathDenAnteroom;
                run.finaleStage = 2;
                run.finaleHealth = 1;
                StoryFinale.RestoreHero(run, hero, Array.Empty<ItemConfiguration>());
                StoryFinale.Drink(run, hero, flask);
                Assert.That(run.finaleFlask, Is.EqualTo(flask));
                Assert.Throws<InvalidOperationException>(() => StoryFinale.Drink(run, hero, 3 - flask));
                healed[flask - 1] = run.finaleHealth;
            }
            Assert.That(healed, Is.EquivalentTo(new[] { 61, 120 }));
        }

        [Test]
        public void FinaleKeepsRewardsAndRecordsCaptureAtTheSecondFormSeal()
        {
            var run = TowerEntranceReady();
            run.page = StoryPage.TowerPortal;
            var heroConfig = TestContent.Hero(CombatantId.Warrior, new CombatantStats(120, 1000, 200), AbilityId.BasicAttack);
            CombatantState Hero() => new(heroConfig, heroConfig.BaseStats);
            var skeleton = TestContent.Enemy(CombatantId.Skeleton, 50, 20, 20);
            var pool = new[]
            {
                TestContent.Item(ItemId.HealingPotion, 1), TestContent.Item(ItemId.LifeElixir, 1)
            };
            StoryFinale.Enter(run, Hero(), false);
            for (var stage = 0; stage <= 6; stage++)
            {
                run.page = StoryPage.FinaleBattle;
                var battle = StoryFinale.StartBattle(run, StoryFinale.RestoreHero(run, Hero(), pool), skeleton);
                foreach (var opponent in battle.State.Opponents)
                    Assert.That(((Battle)battle).Submit(AbilityId.BasicAttack, opponent.Id).IsAccepted, Is.True);
                StoryFinale.RecordBattle(run, battle);
                run.Validate();
                if (stage is >= 2 and <= 5)
                {
                    Assert.That(run.page, Is.EqualTo(StoryPage.FinaleReward));
                    var hero = StoryFinale.RestoreHero(run, Hero(), pool);
                    var experienceWins = Math.Min(stage, 4);
                    Assert.That(hero.Stats.Defense, Is.EqualTo(200 + 5 * experienceWins));
                    var reward = StoryFinale.Rewards(run, pool, run.finaleStage)[0].Id;
                    StoryFinale.TakeReward(run, hero, pool, reward);
                    Assert.That(run.finaleRewards[stage - 2], Is.EqualTo(reward));
                    Assert.That(run.page, Is.EqualTo(StoryPage.FinaleIntro));
                }
            }
            Assert.That(run.finaleWon, Is.False);
            Assert.That(run.finaleCaptured, Is.True);
            Assert.That(run.page, Is.EqualTo(StoryPage.FinaleDialogue));
            Assert.That(run.FirstCampaignCompleted, Is.True);
        }

        [TestCase(false, CrownEnding.TakeCrown, CrownEnding.CrownTaken)]
        [TestCase(true, CrownEnding.ExecuteKing, CrownEnding.KingExecuted)]
        public void SecondCampaignPrisonAndNecromancerLeadToBreakingTheSeal(bool just, CrownEnding choice, CrownEnding ending)
        {
            var run = BridgeReady();
            run.secondCampaign = run.previousChildSaved = true;
            run.completionOrigin = 1;
            run.EnterCage(0, new ScriptedRandomSource());
            run.LeaveCage();
            run.EnterCage(1, new ScriptedRandomSource(0, 0));
            run.ReachLake();
            run.ReachWanderersStairs();
            run.MeetGreaterSpecter();
            run.specterDefeated = true;
            run.specterHealth = 70;
            run.legionAllies = LegionAlly.LakeLady;
            run.page = StoryPage.GreaterSpecterAfter;
            run.shadowDepths = ShadowDepthsStage.Bridge;
            run.shadowCrystalsCollected = (1 << 2) | (1 << 4) | (1 << 5);
            run.FinishSecondCampaignExcerpt(SecondCampaignStop.CrystalBridge);
            run.EnterSecondPrison();
            run.ReachSecondPrisonCells();
            run.OpenSecondIndigoCell(3);
            Assert.That(run.LearnSecondPrisonSkill(3), Is.True);
            Assert.Throws<InvalidOperationException>(() => run.OpenSecondIndigoCell(4));
            run.OpenSecondPrisonCell();

            var config = TestContent.Hero(CombatantId.Warrior, new CombatantStats(500, 1000, 200), AbilityId.BasicAttack);
            CombatantState Hero() => new(config, config.BaseStats);
            var devourer = TestContent.Enemy(CombatantId.HumanDevourer, 180, 36, 42);
            var battle = StoryEncounter.CreateSecondDevourer(run, Hero(), devourer, TestContent.Mage());
            Assert.That(battle.State.Ally.CurrentHealth, Is.EqualTo(battle.State.Ally.HealthAtPercent(25)));
            battle.Submit(AbilityId.BasicAttack);
            StoryEncounter.RecordSecondDevourerVictory(run, battle);
            StoryEncounter.RecruitPreviousHero(run, battle.State.Hero);
            Assert.That(run.secondPrisonScrolls, Is.EqualTo(1));
            run.DepartSecondPrison();
            run.EnterTreasureRoom();
            run.BeginGuardianQuestions();
            for (var i = 0; i < run.GuardianQuestionCount; i++)
                run.AnswerGuardian(just ? GuardianDisposition.Just : GuardianDisposition.Pragmatic);
            if (just)
            {
                run.BeginGuardianBattle();
                var guard = TestContent.Enemy(CombatantId.TreasureGuardian, 100, 20, 20);
                var duel = new Battle(new BattleState(Hero(), new CombatantState(guard, guard.BaseStats)), new SeededRandomSource(19));
                duel.Submit(AbilityId.BasicAttack);
                StoryEncounter.RecordGuardianVictory(run, duel);
                run.FinishGuardianDialogue();
                Assert.That(run.LegionFragmentSources.Contains(CombatantId.TreasureGuardian), Is.True);
            }
            else run.AcceptGuardianPassage();
            run.LeaveTreasureRoom();
            run.EnterTower();
            run.page = StoryPage.TowerPortal;
            var finaleHero = Hero();
            StoryFinale.Enter(run, finaleHero, false);

            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 1), TestContent.Item(ItemId.LifeElixir, 1) };
            var skeleton = TestContent.Enemy(CombatantId.Skeleton, 50, 20, 20);
            CombatantState Restore()
            {
                var hero = Hero();
                return StoryFinale.RestoreHero(run, hero, pool);
            }
            void WinBattle()
            {
                run.page = StoryPage.FinaleBattle;
                var current = StoryFinale.StartBattle(run, Restore(), skeleton);
                foreach (var enemy in current.State.Opponents)
                    Assert.That(((Battle)current).Submit(AbilityId.BasicAttack, enemy.Id).IsAccepted, Is.True);
                StoryFinale.RecordBattle(run, current);
                run.Validate();
            }
            WinBattle();
            WinBattle();
            Assert.That(run.unionGem, Is.False);
            Assert.That(run.ExperiencePoints, Is.EqualTo(just ? 6 : 4));
            Assert.That(run.NecromancerCaptive, Is.EqualTo(LegionAlly.LakeLady));
            if (just)
            {
                var health = Restore().CurrentHealth;
                StoryFinale.ChooseSacrifice(run, Restore(), NecromancerSacrifice.Captive);
                Assert.That(Restore().CurrentHealth, Is.EqualTo(health));
                Assert.That(run.AvailableLegionAllies.HasFlag(LegionAlly.LakeLady), Is.False);
            }
            else
            {
                StoryFinale.ChooseSacrifice(run, Restore(), NecromancerSacrifice.Hero);
                Assert.That(Restore().CurrentHealth, Is.EqualTo(1));
                StoryFinale.ReviveSacrifice(run, Restore());
                Assert.That(Restore().CurrentHealth, Is.EqualTo(Restore().Stats.MaximumHealth));
                Assert.That(run.AvailableLegionAllies.HasFlag(LegionAlly.LakeLady), Is.True);
            }
            WinBattle();
            Assert.That(run.unionGem, Is.True);
            Assert.That(run.ExperiencePoints, Is.EqualTo(just ? 6 : 4));

            for (var stage = 2; stage <= 5; stage++)
            {
                WinBattle();
                StoryFinale.TakeReward(run, Restore(), pool, StoryFinale.Rewards(run, pool, stage)[0].Id);
            }
            run.page = StoryPage.FinaleBattle;
            run.finaleHealth = 149;
            var king = StoryFinale.StartBattle(run, Restore(), skeleton);
            Assert.That(king.Submit(AbilityId.BasicAttack).IsAccepted, Is.True);
            Assert.That(king.State.Opponent.CurrentHealth, Is.EqualTo(126));
            Assert.That(king.Submit(AbilityId.CallLegion).IsAccepted, Is.True);
            Assert.That(king.State.Opponent.CurrentHealth, Is.EqualTo(king.State.Opponent.Stats.MaximumHealth));
            var allies = just ? new[] { CombatantId.Mage, CombatantId.TreasureGuardian }
                : new[] { CombatantId.LakeLady, CombatantId.Mage };
            Assert.That(king.State.Legion.Select(ally => ally.Id), Is.EquivalentTo(allies));
            Assert.That(king.Submit(AbilityId.CallLegion).IsAccepted, Is.False);
            king.Submit(AbilityId.BasicAttack);
            StoryFinale.RecordBattle(run, king);
            Assert.That(run.finaleWon, Is.True);
            Assert.That(run.finaleSurvivors, Is.EqualTo(LegionAlly.PreviousHero | (just ? LegionAlly.TreasureGuardian : LegionAlly.LakeLady)));
            run.AdvanceCrownEnding(CrownEnding.Revelation);
            run.AdvanceCrownEnding(choice);
            run.AdvanceCrownEnding(ending);
            run.page = StoryPage.FinaleCard;
            run.Validate();
        }

        [Test]
        public void SecondCampaignEbonySkipsTheGemAndCannotOpenTheKingsSeal()
        {
            var run = LibraryReady();
            run.secondCampaign = run.previousChildSaved = true;
            run.completionOrigin = 1;
            run.libraryVisited |= 1 << 6;
            run.BeginVampire(run.werewolfHealth);
            run.vampireDefeated = true;
            run.page = StoryPage.LibraryExit;
            run.ReturnFromLibrary();
            run.ebonyKey = true;

            var config = TestContent.Hero(run.hero, new CombatantStats(120, 1000, 0), AbilityId.BasicAttack);
            CombatantState Hero() => new(config, config.BaseStats);
            var pool = new[] { TestContent.Item(ItemId.AttackGem, 1), TestContent.Item(ItemId.DefenseRune, 1) };
            var skeleton = TestContent.Enemy(CombatantId.Skeleton, 50, 20, 20);
            StoryFinale.Enter(run, Hero(), shortcut: true);
            Assert.That(StoryFinale.Opponent(run), Is.EqualTo(CombatantId.DemonKing));
            run.page = StoryPage.FinaleBattle;
            var firstForm = StoryFinale.StartBattle(run, Hero(), skeleton);
            firstForm.Submit(AbilityId.BasicAttack);
            StoryFinale.RecordBattle(run, firstForm);
            StoryFinale.TakeReward(run, StoryFinale.RestoreHero(run, Hero(), pool), pool,
                StoryFinale.Rewards(run, pool, run.finaleStage)[0].Id);

            run.page = StoryPage.FinaleBattle;
            var lastForm = StoryFinale.StartBattle(run, StoryFinale.RestoreHero(run, Hero(), pool), skeleton);
            for (var round = 0; round < 20 && !lastForm.State.IsOver; round++)
            {
                Assert.That(lastForm.AvailableActions.Contains(AbilityId.CallLegion), Is.False);
                Assert.That(lastForm.Submit(AbilityId.BasicAttack).IsAccepted, Is.True);
                Assert.That(lastForm.State.Opponent.CurrentHealth, Is.GreaterThanOrEqualTo(126));
            }
            Assert.That(lastForm.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            StoryFinale.RecordBattle(run, lastForm);
            Assert.That(run.unionGem, Is.False);
            Assert.That(run.finaleWon, Is.False);
            Assert.That(run.page, Is.EqualTo(StoryPage.FinaleDialogue));
            run.Validate();
        }

        [TestCase(5, 270, 35, 55, AbilityId.DemonicSpear, AbilityId.MalignantMirror)]
        [TestCase(6, 420, 50, 60, AbilityId.BasicAttack, AbilityId.DeathReflection)]
        public void DemonKingUsesTheStatsAndAbilitiesOfHisCurrentForm(int stage, int health, int attack, int defense,
            AbilityId first, AbilityId second)
        {
            var run = TowerEntranceReady();
            run.page = StoryPage.TowerPortal;
            var heroConfig = TestContent.Hero(CombatantId.Warrior, new CombatantStats(500, stage == 5 ? 74 : 121, 20), AbilityId.BasicAttack);
            var hero = new CombatantState(heroConfig, heroConfig.BaseStats);
            StoryFinale.Enter(run, hero, false);
            run.page = StoryPage.FinaleBattle;
            run.finaleStage = stage;
            for (var i = 0; i < stage - 2; i++) run.finaleRewards[i] = ItemId.HealingPotion;
            var battle = StoryFinale.StartBattle(run, hero, TestContent.Enemy(CombatantId.Skeleton, 50, 20, 20));
            Assert.That(battle.State.Opponent.Stats, Is.EqualTo(new CombatantStats(health, attack, defense)));

            AbilityUsedEvent OpponentAction(ActionResult result) =>
                result.Events.OfType<AbilityUsedEvent>().Single(action => action.Actor != CombatantId.Warrior);
            var firstTurn = battle.Submit(AbilityId.BasicAttack);
            var secondTurn = battle.Submit(AbilityId.BasicAttack);
            Assert.That(OpponentAction(firstTurn).Ability, Is.EqualTo(first));
            Assert.That(OpponentAction(secondTurn).Ability, Is.EqualTo(second));
            if (stage == 5)
            {
                var damage = battle.Submit(AbilityId.BasicAttack).Events.OfType<DamageDealtEvent>().ToArray();
                var dealt = damage.Single(hit => hit.Target == CombatantId.DemonKing).Amount;
                var reflected = damage.Single(hit => hit.Kind == DamageKind.Reflection).Amount;
                Assert.That(reflected, Is.InRange(dealt * 50 / 100, dealt * 75 / 100));
            }
            else
                Assert.That(secondTurn.Events.OfType<DamageDealtEvent>().Single(damage => damage.Target == CombatantId.Warrior).Amount,
                    Is.EqualTo(19));
        }

        [TestCase(1, 10)]
        [TestCase(2, 20)]
        [TestCase(3, 30)]
        [TestCase(4, 60)]
        public void WerewolfChanceAppliesWhenOpeningANewCauldron(int previouslyExplored, int chance)
        {
            foreach (var appears in new[] { false, true })
            {
                var run = HallReady();
                for (var i = 0; i < previouslyExplored; i++)
                { run.EnterCauldron(i, new ScriptedRandomSource(99)); run.LeaveCauldron(); }
                run.EnterCauldron(previouslyExplored, new ScriptedRandomSource(appears ? chance - 1 : chance));
                Assert.That(run.page, Is.EqualTo(appears ? StoryPage.WerewolfEmergence : StoryPage.Cauldron));
                run.Validate();
            }
        }

        [Test]
        public void WerewolfAppearsAfterAllCauldronsAndRevisitsKeepHallState()
        {
            var run = HallReady();
            run.EnterCauldron(1, new ScriptedRandomSource());
            Assert.That(run.CollectCauldronItem(), Is.True); run.LeaveCauldron();
            run.EnterCauldron(1, new ScriptedRandomSource()); run.LeaveCauldron();
            Assert.That(run.CauldronsExplored, Is.EqualTo(1));
            foreach (var slot in new[] { 0, 2, 3, 4 })
            { run.EnterCauldron(slot, new ScriptedRandomSource(99)); run.LeaveCauldron(); }
            Assert.That(run.page, Is.EqualTo(StoryPage.WerewolfEmergence));
            Assert.That(run.werewolfAppeared, Is.True); run.Validate();
            run.werewolfDefeated = true; run.werewolfHealth = 40; run.werewolfAttack = 30;
            run.werewolfReward = ItemId.AttackGem; run.page = StoryPage.CarnalHall;
            run.LeaveCarnalHall(); run.EnterCarnalHall();
            Assert.That(run.CauldronsExplored, Is.EqualTo(5)); Assert.That(run.woodenStake, Is.True);
            run.EnterCauldron(4, new ScriptedRandomSource());
            Assert.That(run.CollectCauldronItem(), Is.True); Assert.That(run.redKey, Is.False);
            Assert.That(run.purpleKey, Is.True); run.LeaveCauldron(); run.LeaveCarnalHall();
            Assert.Throws<InvalidOperationException>(() => run.EnterCarnalHall());
            run.ReturnToColdForest();
            Assert.That(run.CauldronsExplored, Is.Zero); Assert.That(run.purpleKey || run.woodenStake || run.werewolfAppeared, Is.False);
        }

        [Test]
        public void BridgeCagesAreAStablePermutation()
        {
            for (var seed = 0; seed < 40; seed++)
            {
                var a = BridgeReady(CombatantId.Warrior, seed);
                var b = BridgeReady(CombatantId.Mage, seed);
                Assert.That(a.cages.OrderBy(x => x), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 6, 7 }));
                Assert.That(a.cages, Is.EqualTo(b.cages)); a.Validate();
            }
        }

        [TestCase(0, StoryPage.BridgeFall)]
        [TestCase(1, StoryPage.Courtyard)]
        public void SpectralArmorChoosesTheRouteWhenItInterruptsTheBridge(int direction, StoryPage destination)
        {
            var run = BridgeReady();
            run.secondCampaign = run.previousChildSaved = true;
            run.completionOrigin = 1;
            run.EnterCage(0, new ScriptedRandomSource());
            run.LeaveCage();
            run.EnterCage(1, new ScriptedRandomSource(4, direction));

            Assert.That(run.page, Is.EqualTo(destination));
            Assert.That(run.CagesExplored, Is.EqualTo(1));
            Assert.That(run.bridgeFell, Is.EqualTo(direction == 0));
            Assert.That(run.bridgeThrewIntoCourtyard, Is.EqualTo(direction == 1));
            run.Validate();

            if (direction == 0) run.ReachLake();
            else run.LandInCourtyard();
            Assert.That(run.bridgeThrewIntoCourtyard, Is.False);
            run.Validate();
        }

        [TestCase(2, 5)]
        [TestCase(3, 15)]
        [TestCase(4, 25)]
        [TestCase(5, 35)]
        [TestCase(6, 50)]
        [TestCase(7, 60)]
        public void BridgeFallUsesTheChanceForEachNewCage(int cageNumber, int chance)
        {
            foreach (var fall in new[] { false, true })
            {
                var run = BridgeReady();
                for (var slot = 0; slot < cageNumber - 1; slot++)
                { run.EnterCage(slot, new ScriptedRandomSource(99)); run.LeaveCage(); }
                run.EnterCage(cageNumber - 1, new ScriptedRandomSource(fall ? chance - 1 : chance));
                Assert.That(run.page, Is.EqualTo(fall ? StoryPage.BridgeFall : StoryPage.BridgeCage));
                Assert.That(run.CagesExplored, Is.EqualTo(fall ? cageNumber - 1 : cageNumber));
                run.Validate();
            }
        }

        [Test]
        public void FallingLeadsToTheLakeAndStairsWithoutLosingBridgeItems()
        {
            var run = BridgeReady();
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new ScriptedRandomSource());
            Assert.That(run.CollectBridgeItem(), Is.True); run.LeaveCage();
            var next = Array.FindIndex(run.cages, x => x != (int)CageContent.RedKey);
            run.EnterCage(next, new ScriptedRandomSource(0));
            Assert.That(run.page, Is.EqualTo(StoryPage.BridgeFall));
            run.ReachLake(); run.Validate();
            Assert.That(run.page, Is.EqualTo(StoryPage.LakeOfTears));
            run.ReachWanderersStairs(); run.Validate();
            Assert.That(run.page, Is.EqualTo(StoryPage.WanderersStairs));
            Assert.That(run.redKey, Is.True);
            Assert.Throws<InvalidOperationException>(() => run.ReachLake());
        }

        [Test]
        public void GreaterSpecterVictoryRestoresResourcesAndExperienceOnce()
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = BridgeReady();
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = hero.BaseStats.Defense;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            run.EnterCage(0, new ScriptedRandomSource()); run.LeaveCage(); run.EnterCage(1, new ScriptedRandomSource(0));
            run.ReachLake(); run.ReachWanderersStairs(); run.MeetGreaterSpecter();
            run.page = StoryPage.GreaterSpecterBattle;
            var specter = TestContent.WeakEnemy(CombatantId.GreaterSpecter);
            var battle = StoryEncounter.CreateGreaterSpecter(run, hero, goblin, skeleton, specter);
            battle.Submit(AbilityId.BasicAttack);
            StoryEncounter.RecordGreaterSpecterVictory(run, battle);
            var restored = StoryEncounter.RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
            Assert.That(restored.CurrentHealth, Is.EqualTo(40));
            Assert.That(restored.Stats.Attack, Is.EqualTo(37));
            Assert.That(restored.Stats.Defense, Is.EqualTo(26));
            Assert.Throws<ArgumentException>(() => StoryEncounter.RecordGreaterSpecterVictory(run, battle));
            run.EnterCatacombs(); run.Validate();
        }

        [TestCase(CombatantId.Werewolf, 23)]
        [TestCase(CombatantId.HumanDevourer, 25)]
        public void StoryFuryBoostsOneHitBelowThirtyPercentAndCanBeReverted(CombatantId enemyId, int furiousDamage)
        {
            var hero = TestContent.Hero(CombatantId.Mage, new CombatantStats(1000, 1, 0), AbilityId.BasicAttack, AbilityId.RevertTurn);
            var enemy = TestContent.Enemy(enemyId, 10, 20, 0);
            var player = new CombatantState(hero, hero.BaseStats);
            var opponent = new CombatantState(enemy, enemy.BaseStats);
            var battle = new Battle(new BattleState(player, opponent),
                new ScriptedRandomSource(20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20), story: true);
            for (var i = 0; i < 7; i++) battle.Submit(AbilityId.BasicAttack);
            Assert.That(player.CurrentHealth, Is.EqualTo(860), "No fury at exactly 30%.");
            var furious = battle.Submit(AbilityId.BasicAttack);
            Assert.That(furious.Events.OfType<AbilityUsedEvent>().Any(x => x.Ability == AbilityId.Fury), Is.True);
            Assert.That(player.CurrentHealth, Is.EqualTo(860 - furiousDamage));
            battle.Submit(AbilityId.RevertTurn);
            Assert.That(player.CurrentHealth, Is.EqualTo(860));
            battle.Submit(AbilityId.BasicAttack);
            Assert.That(player.CurrentHealth, Is.EqualTo(860 - furiousDamage));
            var next = battle.Submit(AbilityId.BasicAttack);
            Assert.That(next.Events.OfType<AbilityUsedEvent>().Any(x => x.Ability == AbilityId.Fury), Is.False);
            Assert.That(player.CurrentHealth, Is.EqualTo(840 - furiousDamage));
        }

        [TestCase(2, 20)]
        [TestCase(3, 30)]
        [TestCase(4, 50)]
        public void CatacombsCollapseUsesChanceForEachNewCrack(int previouslyExplored, int chance)
        {
            foreach (var collapse in new[] { false, true })
            {
                var run = CracksReady();
                for (var i = 0; i < previouslyExplored; i++)
                { run.EnterCrack(i, new ScriptedRandomSource(99)); run.LeaveCrack(); }
                run.EnterCrack(previouslyExplored, new ScriptedRandomSource(collapse ? chance - 1 : chance));
                Assert.That(run.page, Is.EqualTo(collapse ? StoryPage.CatacombsCollapse : StoryPage.CatacombsCrack));
                Assert.That(run.CracksExplored, Is.EqualTo(collapse ? previouslyExplored : previouslyExplored + 1));
                run.Validate();
            }
        }

        [Test]
        public void CatacombsKeepLayoutAndItemsAndCollapseAfterTheFifthCrack()
        {
            var run = CracksReady(); var sameSeed = CracksReady();
            Assert.That(run.cracks, Is.EqualTo(sameSeed.cracks));
            Assert.That(run.cracks.OrderBy(x => x), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5 }));
            var indigo = Array.IndexOf(run.cracks, (int)CrackContent.IndigoKey);
            run.EnterCrack(indigo, new ScriptedRandomSource());
            Assert.That(run.CollectCrackItem(), Is.True);
            Assert.That(run.CollectCrackItem(), Is.False); run.LeaveCrack();
            run.EnterCrack(indigo, new ScriptedRandomSource()); run.LeaveCrack();
            Assert.That(run.CracksExplored, Is.EqualTo(1));
            foreach (var slot in Enumerable.Range(0, 6).Where(x => x != indigo).Take(4))
            { run.EnterCrack(slot, new ScriptedRandomSource(99)); run.LeaveCrack(); }
            Assert.That(run.page, Is.EqualTo(StoryPage.CatacombsCollapse));
            Assert.That(run.indigoKey, Is.True); run.EnterMindMaze(); run.Validate();
        }

        [Test]
        public void CatacombsPotionHealsOnceAndIsNotRecreatedOnRevisit()
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = CracksReady();
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            var slot = Array.IndexOf(run.cracks, (int)CrackContent.HealingPotion);
            run.EnterCrack(slot, new ScriptedRandomSource());
            Assert.That(run.CollectCrackItem(), Is.True); run.LeaveCrack();
            Assert.That(StoryEncounter.UseCatacombsPotion(run, hero, goblin, skeleton), Is.True);
            Assert.That(run.specterHealth, Is.EqualTo(80));
            Assert.That(StoryEncounter.UseCatacombsPotion(run, hero, goblin, skeleton), Is.False);
            run.EnterCrack(slot, new ScriptedRandomSource());
            Assert.That(run.CollectCrackItem(), Is.False); run.Validate();
        }

        [Test]
        public void MazeFollowsTheMapAndChargesAcidForReturningFromTheDeadEnd()
        {
            var run = MazeReady(100);
            run.EnterFirstMazeTunnel(); Assert.That(run.mazeHealth, Is.EqualTo(95));
            run.ContinueMindMaze();
            Assert.Throws<InvalidOperationException>(() => run.TraverseMaze(MazeLocation.M));
            Assert.That(run.mazeHealth, Is.EqualTo(95));
            foreach (var destination in new[] { MazeLocation.B, MazeLocation.J, MazeLocation.K }) run.TraverseMaze(destination);
            Assert.That(run.mazeHealth, Is.EqualTo(80));
            Assert.That(run.MazeExits(), Is.EqualTo(new[] { MazeLocation.J }));
            run.TraverseMaze(MazeLocation.J); Assert.That(run.mazeHealth, Is.EqualTo(75));
            Assert.That(run.mazeTrail, Is.EqualTo(new[] { MazeLocation.A, MazeLocation.B, MazeLocation.J, MazeLocation.K, MazeLocation.J }));
            foreach (var destination in new[] { MazeLocation.L, MazeLocation.M, MazeLocation.Exit }) run.TraverseMaze(destination);
            Assert.That(run.page, Is.EqualTo(StoryPage.SoulsPrisonEntrance));
            Assert.That(run.mazeTrail, Is.EqualTo(new[] { MazeLocation.J, MazeLocation.K, MazeLocation.J, MazeLocation.L, MazeLocation.M }));
            Assert.That(run.ExploredMazePassages(), Is.EquivalentTo(new[]
            {
                (MazeLocation.A, MazeLocation.B), (MazeLocation.B, MazeLocation.J),
                (MazeLocation.J, MazeLocation.K), (MazeLocation.K, MazeLocation.J),
                (MazeLocation.J, MazeLocation.L), (MazeLocation.L, MazeLocation.M)
            }));
            Assert.That(run.mazeHealth, Is.EqualTo(60)); run.Validate();
        }

        [Test]
        public void MazeTrailAcceptsLegacySavesAndRejectsInvalidRoutes()
        {
            var run = MazeReady(100);
            run.EnterFirstMazeTunnel(); run.ContinueMindMaze(); run.TraverseMaze(MazeLocation.B);
            run.mazePassages = 0;
            Assert.That(run.ExploredMazePassages(), Is.EqualTo(new[] { (MazeLocation.A, MazeLocation.B) }));
            run.TraverseMaze(MazeLocation.J);
            Assert.That(run.ExploredMazePassages(), Is.EquivalentTo(new[] { (MazeLocation.A, MazeLocation.B), (MazeLocation.B, MazeLocation.J) }));
            run.mazeTrail = null; run.Validate();
            run.mazePassages |= 1L << 60;
            Assert.Throws<ArgumentException>(() => run.Validate());
            run.mazePassages &= ~(1L << 60);
            run.mazeTrail = new[] { MazeLocation.A, MazeLocation.J };
            Assert.Throws<ArgumentException>(() => run.Validate());
            run.mazeTrail = new[] { (MazeLocation)999, MazeLocation.J };
            Assert.Throws<ArgumentException>(() => run.Validate());
        }

        [Test]
        public void MazeAcidAtZeroHealthIsGameOver()
        {
            var run = MazeReady(5);
            run.EnterFirstMazeTunnel();
            Assert.That(run.page, Is.EqualTo(StoryPage.MindMazeGameOver));
            Assert.That(run.mazeHealth, Is.Zero); run.Validate();
            Assert.Throws<InvalidOperationException>(() => run.ContinueMindMaze());
        }

        [Test]
        public void MazePotionHealsCurrentHealthWithoutChangingTheBattleCheckpoint()
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = CracksReady();
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            var potion = Array.IndexOf(run.cracks, (int)CrackContent.HealingPotion);
            run.EnterCrack(potion, new ScriptedRandomSource()); run.CollectCrackItem(); run.LeaveCrack();
            var next = Enumerable.Range(0, 6).First(x => x != potion);
            run.EnterCrack(next, new ScriptedRandomSource()); run.LeaveCrack();
            next = Enumerable.Range(0, 6).First(x => x != potion && x != next);
            run.EnterCrack(next, new ScriptedRandomSource(0)); run.EnterMindMaze(); run.EnterFirstMazeTunnel();
            Assert.That(run.mazeHealth, Is.EqualTo(35));
            Assert.That(StoryEncounter.UseCatacombsPotion(run, hero, goblin, skeleton), Is.True);
            Assert.That(run.mazeHealth, Is.EqualTo(75));
            Assert.That(run.specterHealth, Is.EqualTo(40));
            Assert.That(run.healingPotion, Is.False); run.Validate();
        }

        [TestCase(2)]
        [TestCase(4)]
        public void SerpentPoisonTicksThreeTimesWithoutStacking(int stunnedRound)
        {
            var hero = TestContent.Hero(CombatantId.Mage, new CombatantStats(150, 30, 5),
                AbilityId.BasicAttack, AbilityId.RevertTurn);
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = PrisonReady(CombatantId.Mage);
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardAttack = 30; run.rewardDefense = 5;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 6;
            run.EnterPrisonCell(3); run.OpenPrisonCell(); run.CollectPrisonSkill(); run.LeavePrisonCell();
            var player = StoryEncounter.RestoreMazeHero(run, hero, goblin, skeleton);
            var enemy = TestContent.Enemy(CombatantId.Serpentarium, 1000, 2, 0);
            var battle = new Battle(new BattleState(player, new CombatantState(enemy, enemy.BaseStats)),
                new ScriptedRandomSource(2, 2, 2, 2), story: true);
            for (var round = 1; round <= stunnedRound; round++)
            {
                var action = round == stunnedRound ? AbilityId.ArcaneLightning : AbilityId.BasicAttack;
                var health = player.CurrentHealth;
                var result = battle.Submit(action);
                var poison = result.Events.OfType<DamageDealtEvent>().Where(x => x.Kind == DamageKind.Poison)
                    .Select(x => x.Amount);
                Assert.That(poison, Is.EqualTo(round <= 3 ? new[] { 7 } : new int[0]));
                if (round != stunnedRound) continue;
                Assert.That(battle.Submit(AbilityId.RevertTurn).IsAccepted, Is.True);
                Assert.That(player.CurrentHealth, Is.EqualTo(health));
                var replay = battle.Submit(action);
                Assert.That(replay.Events.OfType<DamageDealtEvent>().Where(x => x.Kind == DamageKind.Poison)
                    .Select(x => x.Amount), Is.EqualTo(poison));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VampireDrainsLifeEveryThirdRoundInStoryOnly(bool story)
        {
            var hero = TestContent.Hero(CombatantId.Mage, new CombatantStats(150, 10, 0), AbilityId.BasicAttack);
            var enemy = TestContent.Enemy(CombatantId.Vampire, 200, 10, 0);
            var battle = new Battle(new BattleState(new CombatantState(hero, hero.BaseStats),
                new CombatantState(enemy, enemy.BaseStats)), new ScriptedRandomSource(10, 10, 10, 10, 10, 10), story: story);
            for (var round = 1; round <= 6; round++)
            {
                var result = battle.Submit(AbilityId.BasicAttack);
                var drains = story && round % 3 == 0;
                Assert.That(result.Events.OfType<AbilityUsedEvent>().Single(x => x.Actor == CombatantId.Vampire).Ability,
                    Is.EqualTo(drains ? AbilityId.LifeDrain : AbilityId.BasicAttack));
                Assert.That(result.Events.OfType<DamageDealtEvent>().Single(x => x.Source == CombatantId.Vampire).Amount,
                    Is.EqualTo(drains ? 5 : 10));
                Assert.That(result.Events.OfType<HealthRestoredEvent>().Select(x => x.Amount),
                    Is.EqualTo(drains ? new[] { 20 } : new int[0]));
            }
        }

        [Test]
        public void SerpentVictoryPreservesMazeHealthAndAllowsVenomCollectionOnce()
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = CracksReady();
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            var flask = Array.IndexOf(run.cracks, (int)CrackContent.EmptyFlask);
            run.EnterCrack(flask, new ScriptedRandomSource()); run.CollectCrackItem(); run.LeaveCrack();
            var second = Enumerable.Range(0, 6).First(x => x != flask);
            run.EnterCrack(second, new ScriptedRandomSource()); run.LeaveCrack();
            var third = Enumerable.Range(0, 6).First(x => x != flask && x != second);
            run.EnterCrack(third, new ScriptedRandomSource(0)); run.EnterMindMaze(); run.EnterFirstMazeTunnel(); run.ContinueMindMaze();
            foreach (var destination in new[] { MazeLocation.B, MazeLocation.J, MazeLocation.L, MazeLocation.M, MazeLocation.Serpentarium })
                run.TraverseMaze(destination);
            run.page = StoryPage.SerpentariumBattle;
            var battle = StoryEncounter.CreateSerpentarium(run, hero, goblin, skeleton, TestContent.WeakEnemy(CombatantId.Serpentarium));
            battle.Submit(AbilityId.BasicAttack); StoryEncounter.RecordSerpentVictory(run, battle);
            var restored = StoryEncounter.RestoreSerpentVictory(run, hero, goblin, skeleton);
            Assert.That(restored.CurrentHealth, Is.EqualTo(10));
            Assert.That(restored.Stats.Attack, Is.EqualTo(41));
            Assert.That(restored.Stats.Defense, Is.EqualTo(29));
            Assert.That(run.CollectSerpentVenom(), Is.True);
            Assert.That(run.emptyFlask, Is.False); Assert.That(run.poisonFlask, Is.True);
            Assert.That(run.CollectSerpentVenom(), Is.False);
            run.LeaveSerpentarium(); run.Validate();
        }

        [TestCase(CombatantId.Warrior, 2)]
        [TestCase(CombatantId.Mage, 3)]
        public void PrisonKeysOpenOnlyOneIndigoCellAndSkillMatchesClass(CombatantId hero, int cell)
        {
            var run = PrisonReady(hero);
            run.EnterPrisonCell(0); Assert.That(run.OpenPrisonCell(), Is.True);
            Assert.That(run.whiteKey, Is.False); run.LeavePrisonCell();
            run.EnterPrisonCell(cell); Assert.That(run.OpenPrisonCell(), Is.True);
            Assert.That(run.indigoKey, Is.False);
            Assert.That(run.CollectPrisonSkill(), Is.True);
            Assert.That(run.CollectPrisonSkill(), Is.False); run.LeavePrisonCell();
            run.EnterPrisonCell(cell == 2 ? 3 : 2);
            Assert.That(run.OpenPrisonCell(), Is.False); run.LeavePrisonCell();
            run.EnterPrisonCell(4);
            Assert.That(run.page, Is.EqualTo(StoryPage.PrisonerIntro));
            run.MeetDevourer(); run.Validate();
        }

        [Test]
        public void ArcaneLightningPenetratesDefenseSkipsEnemyTurnAndCoolsDown()
        {
            var hero = TestContent.Mage();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = PrisonReady(CombatantId.Mage);
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardAttack = 30; run.rewardDefense = 5;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 6;
            run.EnterPrisonCell(3); run.OpenPrisonCell(); run.CollectPrisonSkill(); run.LeavePrisonCell();
            var player = StoryEncounter.RestoreMazeHero(run, hero, goblin, skeleton);
            var enemy = TestContent.Enemy(CombatantId.Serpentarium, 1000, 10, 10);
            var battle = new Battle(new BattleState(player, new CombatantState(enemy, enemy.BaseStats)), new ScriptedRandomSource(10, 10, 10));
            Assert.That(battle.AvailableActions.Contains(AbilityId.ArcaneLightning), Is.True);
            battle.Submit(AbilityId.ArcaneLightning);
            Assert.That(battle.State.Opponent.CurrentHealth, Is.EqualTo(964));
            Assert.That(player.CurrentHealth, Is.EqualTo(run.mazeHealth));
            for (var i = 0; i < 3; i++)
            {
                Assert.That(battle.AvailableActions.Contains(AbilityId.ArcaneLightning), Is.False);
                battle.Submit(AbilityId.BasicAttack);
            }
            Assert.That(battle.AvailableActions.Contains(AbilityId.ArcaneLightning), Is.True);
        }

        [Test]
        public void SecretRiposteDodgesAndReturnsTheRolledAttackIgnoringDefense()
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = PrisonReady(CombatantId.Warrior);
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            run.EnterPrisonCell(2); run.OpenPrisonCell(); run.CollectPrisonSkill(); run.LeavePrisonCell();
            var player = StoryEncounter.RestoreMazeHero(run, hero, goblin, skeleton);
            var enemy = TestContent.Enemy(CombatantId.HumanDevourer, 1000, 10, 1000);
            var battle = new Battle(new BattleState(player, new CombatantState(enemy, enemy.BaseStats)), new ScriptedRandomSource(10, 10, 10, 10, 10));
            var result = battle.Submit(AbilityId.SecretRiposte);
            Assert.That(player.CurrentHealth, Is.EqualTo(run.mazeHealth));
            Assert.That(battle.State.Opponent.CurrentHealth, Is.EqualTo(990));
            Assert.That(result.Events.OfType<RiposteTriggeredEvent>().Count(), Is.EqualTo(1));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(battle.AvailableActions.Contains(AbilityId.SecretRiposte), Is.False);
                battle.Submit(AbilityId.Guard);
            }
            Assert.That(battle.AvailableActions.Contains(AbilityId.SecretRiposte), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DevourerVenomChoiceAndVictoryPreserveTheRoute(bool throwVenom)
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = PrisonReady(CombatantId.Warrior);
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            run.serpentDefeated = true; run.poisonFlask = true;
            run.cracksVisited |= 1 << (int)CrackContent.EmptyFlask;
            run.crackItemsCollected |= 1 << (int)CrackContent.EmptyFlask;
            run.EnterPrisonCell(4); run.MeetDevourer(); run.ConsiderVenom(); run.ChooseVenom(throwVenom);
            Assert.That(run.poisonFlask, Is.EqualTo(!throwVenom));
            run.page = StoryPage.DevourerBattle;
            var battle = StoryEncounter.CreateDevourer(run, hero, goblin, skeleton, TestContent.WeakEnemy(CombatantId.HumanDevourer));
            battle.Submit(AbilityId.BasicAttack); StoryEncounter.RecordDevourerVictory(run, battle);
            var restored = StoryEncounter.RestoreDevourerVictory(run, hero, goblin, skeleton);
            Assert.That(restored.CurrentHealth, Is.EqualTo(run.mazeHealth));
            Assert.That(restored.Stats.Attack, Is.EqualTo(45));
            Assert.That(restored.Stats.Defense, Is.EqualTo(32));
            run.ReturnToPrisonAfterDevourer(); run.EnterPrisonCell(4);
            Assert.That((run.prisonOpened & (1 << 4)) != 0, Is.True);
            run.LeavePrisonCell(); run.LeaveSoulsPrison(); run.Validate();
        }

        [Test]
        public void GuardianUsesLastDecisionToBreakTies()
        {
            var run = GuardianReady();
            foreach (var answer in new[] { GuardianDisposition.Disciplined, GuardianDisposition.Disciplined, GuardianDisposition.Disciplined,
                GuardianDisposition.Pragmatic, GuardianDisposition.Pragmatic, GuardianDisposition.Pragmatic, GuardianDisposition.Just })
                run.AnswerGuardian(answer);
            Assert.That(run.page, Is.EqualTo(StoryPage.GuardianJudgment));
            Assert.That(run.GuardianPath(), Is.EqualTo(GuardianDisposition.Just)); run.Validate();
            Assert.Throws<InvalidOperationException>(() => run.AnswerGuardian(GuardianDisposition.Just));
        }

        [Test]
        public void GuardianAsksAnExtraQuestionOnlyWhenTheHeroHasSpecialEquipment()
        {
            var run = GuardianReady(true);
            Assert.That(run.GuardianQuestionCount, Is.EqualTo(8));
            for (var i = 0; i < 7; i++) run.AnswerGuardian(GuardianDisposition.Pragmatic);
            Assert.That(run.page, Is.EqualTo(StoryPage.GuardianQuestions));
            run.AnswerGuardian(GuardianDisposition.Disciplined);
            Assert.That(run.GuardianPath(), Is.EqualTo(GuardianDisposition.Pragmatic)); run.Validate();
            Assert.That(run.GuardianAttackBonus(), Is.Zero);
        }

        [TestCase(0, 0, 7, 0, 6)]
        [TestCase(2, 1, 4, 0, 6)]
        [TestCase(4, 1, 2, 8, 0)]
        public void GuardianAppliesDispositionBonusesAndGrantsExperienceAfterBattle(
            int disciplined, int pragmatic, int just, int guardianBonus, int heroBonus)
        {
            var hero = TestContent.Warrior();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = GuardianReady();
            run.reward = run.skeletonReward = ItemId.HealingPotion; run.rewardDefense = 23;
            run.skeletonExperience = true; run.skeletonAttack = 33; run.skeletonDefense = 24;
            for (var i = 0; i < disciplined; i++) run.AnswerGuardian(GuardianDisposition.Disciplined);
            for (var i = 0; i < pragmatic; i++) run.AnswerGuardian(GuardianDisposition.Pragmatic);
            for (var i = 0; i < just; i++) run.AnswerGuardian(GuardianDisposition.Just);
            Assert.That(run.GuardianAttackBonus(), Is.EqualTo(guardianBonus));
            Assert.That(run.GuardianHeroBonus(), Is.EqualTo(heroBonus));
            run.BeginGuardianBattle();
            var guardian = TestContent.WeakEnemy(CombatantId.TreasureGuardian);
            var battle = StoryEncounter.CreateTreasureGuardian(run, hero, goblin, skeleton, guardian);
            var heroBefore = battle.State.Hero.Stats;
            var random = new SeededRandomSource(run.seed ^ 0x13b528ab);
            random.Next(-15, 16); var attackVariation = random.Next(-15, 16);
            Assert.That(battle.State.Opponent.Stats.Attack, Is.EqualTo(((guardian.BaseStats.Attack + guardianBonus) * (100 + attackVariation) + 50) / 100));
            battle.Submit(AbilityId.BasicAttack); StoryEncounter.RecordGuardianVictory(run, battle);
            var restored = StoryEncounter.RestoreGuardianVictory(run, hero, goblin, skeleton);
            Assert.That(restored.Stats.Attack, Is.EqualTo(heroBefore.Attack + 7 + heroBonus));
            Assert.That(restored.Stats.Defense, Is.EqualTo(heroBefore.Defense + 4));
            run.FinishGuardianDialogue(); Assert.That(run.CollectLegendary(), Is.False);
            run.LeaveTreasureRoom(); Assert.That(run.page, Is.EqualTo(StoryPage.TreasureFinished)); run.Validate();
        }

        [Test]
        public void GuardianReducesStrikeDamageAfterDefense()
        {
            var hero = TestContent.Hero(CombatantId.Mage, new CombatantStats(120, 30, 20), AbilityId.BasicAttack);
            var guardian = TestContent.Enemy(CombatantId.TreasureGuardian, 270, 100, 30);
            var battle = new Battle(new BattleState(new CombatantState(hero, hero.BaseStats),
                new CombatantState(guardian, guardian.BaseStats)), new ScriptedRandomSource(100), story: true);

            var result = battle.Submit(AbilityId.BasicAttack);
            var strike = result.Events.OfType<DamageDealtEvent>().Single(damage => damage.Target == CombatantId.Mage);
            Assert.That(strike.Amount, Is.EqualTo(37));
        }

        [Test]
        public void PragmaticGuardianAllowsPassageWithoutBattleOrExperience()
        {
            var run = GuardianReady(true);
            for (var i = 0; i < 8; i++) run.AnswerGuardian(GuardianDisposition.Pragmatic);
            Assert.That(run.GuardianAttackBonus(), Is.Zero);
            Assert.Throws<InvalidOperationException>(() => run.BeginGuardianBattle());
            run.AcceptGuardianPassage();
            Assert.That(run.guardianResolved, Is.True);
            Assert.That(run.guardianDefeated, Is.False);
            Assert.That(run.page, Is.EqualTo(StoryPage.TreasureExplore)); run.Validate();
        }

        [TestCase(CombatantId.Warrior, CageContent.MirrorShield)]
        [TestCase(CombatantId.Mage, CageContent.LetterAndAmulet)]
        public void BridgeItemsAreCollectedOnceAndRestrictedByClass(CombatantId hero, CageContent equipment)
        {
            var run = BridgeReady(hero);
            run.EnterCage(Array.IndexOf(run.cages, (int)equipment), new ScriptedRandomSource());
            if (equipment == CageContent.MirrorShield) { Assert.That(run.CollectBridgeItem(), Is.False); Assert.That(run.ScareBridgeCrow(), Is.True); }
            Assert.That(run.CollectBridgeItem(), Is.True);
            Assert.That(run.CollectBridgeItem(), Is.False);
            run.LeaveCage();
            var other = hero == CombatantId.Warrior ? CageContent.LetterAndAmulet : CageContent.MirrorShield;
            run.EnterCage(Array.IndexOf(run.cages, (int)other), new ScriptedRandomSource(99));
            Assert.That(run.CollectBridgeItem(), Is.False); run.Validate();
        }

        [Test]
        public void RevisitingACageDoesNotRollOrCountAgainAndBridgeCanBeSkipped()
        {
            var run = BridgeReady();
            run.EnterCage(0, new ScriptedRandomSource()); run.LeaveCage();
            run.EnterCage(0, new ScriptedRandomSource());
            Assert.That(run.CagesExplored, Is.EqualTo(1)); run.LeaveCage(); run.LeaveBridge(); run.Validate();
            var skipped = BridgeReady(); skipped.LeaveBridge();
            Assert.That(skipped.page, Is.EqualTo(StoryPage.Courtyard));
            Assert.That(skipped.CagesExplored, Is.Zero); skipped.Validate();
        }

        [Test]
        public void BridgeKeysAndFlintAreCollectedOnce()
        {
            var run = BridgeReady();
            foreach (var item in new[] { CageContent.RedKey, CageContent.Flint })
            {
                run.EnterCage(Array.IndexOf(run.cages, (int)item), new ScriptedRandomSource(99));
                Assert.That(run.CollectBridgeItem(), Is.True);
                Assert.That(run.CollectBridgeItem(), Is.False);
                run.LeaveCage(); run.Validate();
            }
            Assert.That(run.redKey && run.flint, Is.True);
        }

        [Test]
        public void BridgeCheckpointRejectsInvalidLayoutsAndItems()
        {
            var run = BridgeReady(); run.cages[0] = run.cages[1];
            Assert.Throws<ArgumentException>(() => run.Validate());
            run = BridgeReady(); run.redKey = true;
            Assert.Throws<ArgumentException>(() => run.Validate());
            run = BridgeReady(CombatantId.Mage); run.mirrorShield = true;
            run.cagesVisited = 1 << (int)CageContent.MirrorShield;
            Assert.Throws<ArgumentException>(() => run.Validate());
        }

        [TestCase(CombatantId.Warrior, CageContent.MirrorShield)]
        [TestCase(CombatantId.Mage, CageContent.LetterAndAmulet)]
        public void PortalRestoresGoblinProgressAndKeepsTheCageLayout(CombatantId hero, CageContent equipment)
        {
            var run = BridgeReady(hero); var layout = (int[])run.cages.Clone();
            run.lootHealingEarned = 1; run.goblinHealingAtGraveEntry = true;
            Assert.That(StoryEncounter.LootHealingCount(run, ItemId.HealingPotion), Is.Zero);
            var defense = hero == CombatantId.Warrior ? 24 : 6;
            run.equipment = true; run.goblinExperience = true; run.rewardAttack = 32; run.rewardDefense = defense;
            run.visited = 1; run.crystal = true; run.food = run.foodCollected = true;
            run.EnterCage(Array.IndexOf(run.cages, (int)equipment), new ScriptedRandomSource());
            if (equipment == CageContent.MirrorShield) { Assert.That(run.CollectBridgeItem(), Is.False); Assert.That(run.ScareBridgeCrow(), Is.True); }
            Assert.That(run.CollectBridgeItem(), Is.True); run.LeaveCage();
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new ScriptedRandomSource(99));
            Assert.That(run.CollectBridgeItem(), Is.True); run.LeaveCage(); run.LeaveBridge();
            Assert.Throws<InvalidOperationException>(() => run.ReturnToColdForest());
            run.page = StoryPage.Anteroom;
            Assert.Throws<ArgumentException>(() => run.ReturnToColdForest());
            run.knightDefeated = true; run.dialogue = 5; run.castleSeen = true; run.skeletonExperience = true;

            run.ReturnToColdForest();

            Assert.That(run.page, Is.EqualTo(StoryPage.ColdForest)); Assert.That(run.dialogue, Is.Zero);
            Assert.That(run.reward, Is.EqualTo(ItemId.HealingPotion)); Assert.That(run.goblinExperience, Is.True);
            Assert.That(StoryEncounter.LootHealingCount(run, ItemId.HealingPotion), Is.EqualTo(1));
            Assert.That(run.victoryHealth, Is.EqualTo(70)); Assert.That(run.rewardAttack, Is.EqualTo(32));
            Assert.That(run.rewardDefense, Is.EqualTo(defense)); Assert.That(run.equipment, Is.True);
            Assert.That(run.crystal && run.food && run.foodCollected, Is.True);
            Assert.That(run.graves, Is.Null); Assert.That(run.skeletonAppeared, Is.False);
            Assert.That(run.skeletonDefeated, Is.False); Assert.That(run.skeletonReward, Is.EqualTo(ItemId.None));
            Assert.That(run.skeletonExperience, Is.False); Assert.That(run.castleSeen, Is.False);
            Assert.That(run.knightDefeated, Is.False);
            Assert.That(run.cages, Is.EqualTo(layout)); Assert.That(run.CagesExplored, Is.Zero);
            Assert.That(run.redKey || run.blueKey || run.flint || run.mirrorShield || run.amethystAmulet, Is.False);
            run.Validate();

            run.PrepareGraveyard(); run.page = StoryPage.Graveyard;
            run.EnterGrave(run.skeletonGraveNumber - 1);
            var player = hero == CombatantId.Warrior ? TestContent.Warrior() : TestContent.Mage();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var battle = StoryEncounter.CreateSkeleton(run, player, goblin, skeleton);
            Assert.That(battle.State.Hero.CurrentHealth, Is.EqualTo(70));
            Assert.That(battle.State.Hero.Stats.Attack, Is.EqualTo(32));
            Assert.That(battle.State.Hero.Stats.Defense, Is.EqualTo(defense));
        }

        [Test]
        public void HouseContentsAreAPermutationStableForTheSeed()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var a = StoryRun.Create(CombatantId.Warrior, seed);
                var b = StoryRun.Create(CombatantId.Mage, seed);
                Assert.That(a.houses.OrderBy(x=>x), Is.EqualTo(new[] {0,1,2,3,4}));
                Assert.That(a.houses, Is.EqualTo(b.houses));
            }
        }
        [Test]
        public void RoomsAndRevisitsDoNotConsumeAnotherRescueOpportunity()
        {
            var run = New(); run.EnterHouse(0); run.room = true; run.room = false;
            Assert.That(run.ExploredCount, Is.Zero);
            Assert.That(run.LeaveHouse(), Is.True); run.ContinueExploration();
            Visit(run,0); Assert.That(run.ExploredCount, Is.EqualTo(1)); Assert.That(run.pendingCry, Is.False);
        }
        [TestCase(1,ChildFate.Saved)]
        [TestCase(2,ChildFate.Saved)]
        [TestCase(3,ChildFate.Dying)]
        public void InvestigatingEachCrySelectsTheExpectedFate(int visits, ChildFate expected)
        {
            var run=New();
            for(var i=0;i<visits;i++) { Visit(run,i); if(i<visits-1) run.ContinueExploration(); }
            run.BeginRescue(); Assert.That(run.Fate,Is.EqualTo(expected)); run.Validate();
        }
        [Test]
        public void DecliningTheThirdCryIsPermanentAndThereAreNoFurtherCries()
        {
            var run=New();
            for(var i=0;i<3;i++) { Visit(run,i); run.ContinueExploration(); }
            Assert.That(run.Fate,Is.EqualTo(ChildFate.Dead));
            run.EnterHouse(3); Assert.That(run.LeaveHouse(),Is.False);
            run.BeginRescue(); Assert.That(run.Fate,Is.EqualTo(ChildFate.Dead));
        }
        [TestCase(CombatantId.Warrior,0)]
        [TestCase(CombatantId.Mage,1)]
        public void EquipmentIsUniqueAndClassRestricted(CombatantId hero,int house)
        {
            var run=New(hero); run.EnterHouse(Array.IndexOf(run.houses, house));
            Assert.That(run.CollectEquipment(), Is.False); run.missionLetterRead = true;
            Assert.That(run.CollectEquipment(), Is.True); Assert.That(run.CollectEquipment(), Is.False);
        }
        [TestCase(CombatantId.Warrior, 0)]
        [TestCase(CombatantId.Mage, 1)]
        public void EquipmentRejectsTheOtherClass(CombatantId hero, int house)
        {
            var run=New(hero); run.missionLetterRead = true; run.EnterHouse(Array.IndexOf(run.houses,1-house));
            Assert.That(run.CollectEquipment(),Is.False); run.LeaveHouse(); run.ContinueExploration();
            run.EnterHouse(Array.IndexOf(run.houses,house));
            Assert.That(run.CollectEquipment(),Is.True); Assert.That(run.CollectEquipment(),Is.False);
        }
        [Test]
        public void FoodIsCollectedOnceAndCannotBeGivenToADeadChild()
        {
            var run=New(); run.EnterHouse(Array.IndexOf(run.houses,3));
            Assert.That(run.CollectFood(),Is.True); Assert.That(run.CollectFood(),Is.False);
            run.LeaveHouse(); run.BeginRescue(); run.page=StoryPage.AfterBattle;
            Assert.That(run.GiveFood(),Is.True); Assert.That(run.GiveFood(),Is.False); run.Validate();
            run=New(); run.food=run.foodCollected=true; run.visited=7; run.lastCallDeclined=true; run.page=StoryPage.AfterBattle;
            Assert.That(run.GiveFood(),Is.False); Assert.That(run.food,Is.True);
        }
        [Test]
        public void SecondCampaignRequiresAnotherCompletedHeroAndFreezesOrigin()
        {
            Assert.That(StoryRun.Create(CombatantId.Warrior,1,CombatantId.Warrior).secondCampaign,Is.False);
            var run=StoryRun.Create(CombatantId.Mage,1,CombatantId.Warrior,true,8);
            Assert.That(run.secondCampaign,Is.True); Assert.That(run.Fate,Is.EqualTo(ChildFate.Absent));
            Assert.That(run.completionOrigin,Is.EqualTo(8)); run.crystal=true;
            Assert.Throws<ArgumentException>(()=>run.Validate());
        }
        [Test]
        public void RetryPreservesOpponentEquipmentAndRewardOffer()
        {
            var run=New(CombatantId.Mage); run.equipment=true;
            var encounter=new EncounterConfiguration(TestContent.Goblin(),15,new[] {
                TestContent.Item(ItemId.FlameCloak,2),TestContent.Item(ItemId.AttackGem,3),TestContent.Item(ItemId.DefenseRune,3),TestContent.Item(ItemId.HopeScroll,2) });
            var battle=StoryEncounter.Create(run,TestContent.Mage(),encounter);
            var before=battle.State.Opponent.Stats;
            var result=battle.Submit(AbilityId.BasicAttack);
            Assert.That(result.Events.OfType<DamageDealtEvent>().Where(x=>x.Kind==DamageKind.Burn).All(x=>x.Amount==1),Is.True);
            Assert.That(result.Events.OfType<DamageDealtEvent>().Count(x=>x.Kind==DamageKind.Burn),Is.EqualTo(2));
            var retry=StoryEncounter.Create(run,TestContent.Mage(),encounter);
            Assert.That(retry.State.Opponent.Stats.MaximumHealth,Is.EqualTo(before.MaximumHealth));
            Assert.That(retry.State.Hero.CurrentHealth,Is.EqualTo(110));
            Assert.That(StoryEncounter.Rewards(run,encounter).Select(x=>x.Id),Is.EqualTo(StoryEncounter.Rewards(run,encounter).Select(x=>x.Id)));
            Assert.That(StoryEncounter.Rewards(run,encounter).Any(x=>x.Id==ItemId.FlameCloak || x.Id==ItemId.HopeScroll),Is.False);
            run.page=StoryPage.Reward; var selected=StoryEncounter.Rewards(run,encounter)[0].Id;
            StoryEncounter.ChooseReward(run,encounter,selected);
            Assert.Throws<InvalidOperationException>(()=>StoryEncounter.ChooseReward(run,encounter,selected));
        }
        [Test]
        public void InvalidCheckpointIsRejected()
        {
            var run=New(); run.houses[0]=run.houses[1]; Assert.Throws<ArgumentException>(()=>run.Validate());
            run=New(); run.visited=1024; Assert.Throws<ArgumentException>(()=>run.Validate());
            run=New(); run.page=StoryPage.House; run.activeHouse=0; run.room=true;
            Assert.Throws<ArgumentException>(()=>run.Validate());
        }

        [Test]
        public void GraveLayoutAndSurpriseAreStableAndLettersStayAdjacent()
        {
            var triggers = new System.Collections.Generic.HashSet<int>();
            for (var seed = 0; seed < 150; seed++)
            {
                var run = StoryRun.Create(CombatantId.Warrior, seed); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
                run.reward = ItemId.HealingPotion; run.victoryHealth = 70; run.rewardAttack = 30; run.rewardDefense = 23;
                var copy = StoryRun.Create(CombatantId.Mage, seed); copy.page = StoryPage.ColdForest; copy.PrepareGraveyard();
                Assert.That(run.graves, Is.EqualTo(copy.graves)); Assert.That(run.skeletonTrigger, Is.EqualTo(copy.skeletonTrigger));
                Assert.That(run.graves.OrderBy(x => x), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5 }));
                var lucy = Array.IndexOf(run.graves, 0); var samuel = Array.IndexOf(run.graves, 1);
                Assert.That(Math.Abs(lucy - samuel) == 3 || (lucy / 3 == samuel / 3 && Math.Abs(lucy - samuel) == 1), Is.True);
                triggers.Add(run.skeletonTrigger); run.page = StoryPage.Graveyard;
                for (var slot = 0; slot < 6 && !run.skeletonAppeared; slot++)
                {
                    run.EnterGrave(slot);
                    if (!run.skeletonAppeared) run.page = StoryPage.Graveyard;
                }
                Assert.That(run.GravesExplored, Is.EqualTo(run.skeletonTrigger - 1));
                Assert.That(run.page, Is.EqualTo(StoryPage.SkeletonEmergence)); run.Validate();
                var interrupted = run.activeGrave; run.skeletonDefeated = true; run.skeletonHealth = 40; run.page = StoryPage.Graveyard;
                run.EnterGrave(interrupted); Assert.That(run.page, Is.EqualTo(StoryPage.Grave));
                Assert.That(run.GravesExplored, Is.EqualTo(run.skeletonTrigger)); run.Validate();
            }
            Assert.That(triggers.OrderBy(x => x), Is.EqualTo(new[] { 4, 5, 6 }));
        }

        [Test]
        public void CrystalFixesOneGraveFromTheBeginningRegardlessOfOpeningOrder()
        {
            var positions = new System.Collections.Generic.HashSet<int>();
            for (var seed = 0; seed < 150; seed++)
            {
                var first = StoryRun.Create(CombatantId.Warrior, seed); first.crystal = true;
                first.page = StoryPage.ColdForest; first.PrepareGraveyard();
                first.reward = ItemId.HealingPotion; first.victoryHealth = 70; first.rewardAttack = 30;
                var last = StoryRun.Create(CombatantId.Warrior, seed); last.crystal = true;
                last.page = StoryPage.ColdForest; last.PrepareGraveyard();
                last.reward = ItemId.HealingPotion; last.victoryHealth = 70; last.rewardAttack = 30;
                Assert.That(first.skeletonGraveNumber, Is.InRange(1, 6));
                Assert.That(last.skeletonGraveNumber, Is.EqualTo(first.skeletonGraveNumber));
                Assert.That(first.graves[first.skeletonGraveNumber - 1], Is.EqualTo((int)GraveContent.Empty));
                positions.Add(first.skeletonGraveNumber);
                var target = first.skeletonGraveNumber - 1; first.page = StoryPage.Graveyard;
                first.EnterGrave(target); Assert.That(first.skeletonAppeared, Is.True);
                Assert.That(first.GravesExplored, Is.Zero); first.Validate();
                last.page = StoryPage.Graveyard;
                for (var slot = 0; slot < 6; slot++)
                {
                    if (slot == target) continue;
                    Assert.That(last.TriggersSkeleton(slot), Is.False);
                    last.EnterGrave(slot); Assert.That(last.skeletonAppeared, Is.False);
                    last.page = StoryPage.Graveyard; last.Validate();
                }
                Assert.That(last.TriggersSkeleton(target), Is.True);
                last.EnterGrave(target); Assert.That(last.skeletonAppeared, Is.True);
                Assert.That(last.GravesExplored, Is.EqualTo(5)); last.Validate();
            }
            Assert.That(positions.OrderBy(x => x), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
        }

        [Test]
        public void WithoutCrystalTheSkeletonReplacesOnlyTheTriggeredGraveContent()
        {
            var run = StoryRun.Create(CombatantId.Warrior, 45);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard(); run.skeletonTrigger = 4;
            run.reward = ItemId.HealingPotion; run.victoryHealth = 70; run.rewardAttack = 30;
            var original = (int[])run.graves.Clone();
            var letter = Array.IndexOf(run.graves, (int)GraveContent.LucyLetter);
            var first = Enumerable.Range(0, 6).Where(i => i != letter).Take(3).ToArray();
            run.page = StoryPage.Graveyard;
            foreach (var slot in first) { run.EnterGrave(slot); run.page = StoryPage.Graveyard; }
            run.EnterGrave(letter);
            Assert.That(run.skeletonAppeared, Is.True);
            Assert.That(run.skeletonGraveNumber, Is.EqualTo(letter + 1));
            Assert.That(run.graves[letter], Is.EqualTo((int)GraveContent.Skeleton));
            for (var i = 0; i < 6; i++) if (i != letter) Assert.That(run.graves[i], Is.EqualTo(original[i]));
            run.Validate();
            run.skeletonDefeated = true; run.skeletonHealth = 40; run.page = StoryPage.Graveyard;
            run.EnterGrave(letter); Assert.That(run.graves[letter], Is.EqualTo((int)GraveContent.Skeleton)); run.Validate();
        }

        [TestCase(GraveContent.LucyLetter)]
        [TestCase(GraveContent.SamuelLetter)]
        [TestCase(GraveContent.Doll)]
        [TestCase(GraveContent.Cat)]
        public void SecondCampaignSurpriseLetsThePlayerRevisitTheInterruptedGrave(GraveContent contents)
        {
            var run = StoryRun.Create(CombatantId.Mage, 45, CombatantId.Warrior);
            run.page = StoryPage.ColdForest;
            run.PrepareGraveyard();
            run.reward = ItemId.HealingPotion;
            run.victoryHealth = 70;
            run.rewardAttack = 30;
            var original = (int[])run.graves.Clone();
            var target = Array.IndexOf(run.graves, (int)contents);
            foreach (var slot in Enumerable.Range(0, 6).Where(i => i != target).Take(run.skeletonTrigger - 1))
            {
                run.page = StoryPage.Graveyard;
                run.EnterGrave(slot);
            }
            run.page = StoryPage.Graveyard;
            run.EnterGrave(target);
            Assert.That(run.page, Is.EqualTo(StoryPage.SkeletonEmergence));
            Assert.That(run.skeletonGraveNumber, Is.EqualTo(target + 1));
            Assert.That(run.graves, Is.EqualTo(original));
            run.Validate();
            run.graves[target] = (int)GraveContent.Skeleton;
            run.Validate();
            run.MigrateLegacyGrave();
            Assert.That(run.graves, Is.EqualTo(original));

            run.skeletonDefeated = true;
            run.skeletonHealth = 40;
            run.page = StoryPage.Graveyard;
            run.EnterGrave(target);
            Assert.That(run.page, Is.EqualTo(StoryPage.Grave));
            Assert.That(run.graves[target], Is.EqualTo((int)contents));
            if (contents is GraveContent.Doll or GraveContent.Cat)
                Assert.That(run.CollectMelodyKeepsake(), Is.True);
            run.Validate();
        }

        [TestCase(CombatantId.Warrior, false)]
        [TestCase(CombatantId.Mage, false)]
        [TestCase(CombatantId.Warrior, true)]
        [TestCase(CombatantId.Mage, true)]
        public void SkeletonRetryPreservesGoblinRewardHealthAndEquipment(CombatantId id, bool experience)
        {
            var hero = id == CombatantId.Warrior ? TestContent.Warrior() : TestContent.Mage();
            var pool = new[] { TestContent.Item(ItemId.AttackGem, 3, new ItemModifier(ItemModifierKind.Attack, 10)), TestContent.Item(ItemId.HealingPotion, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = StoryRun.Create(id, 417); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.page = StoryPage.SkeletonEmergence; run.skeletonAppeared = true; run.equipment = true;
            run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1; run.activeGrave = run.skeletonTrigger - 1;
            run.reward = ItemId.AttackGem; run.goblinExperience = experience; run.victoryHealth = 70;
            run.rewardAttack = 40 + (experience ? 2 : 0); run.rewardDefense = hero.BaseStats.Defense + (experience ? 1 : 0);
            var first = StoryEncounter.CreateSkeleton(run, hero, goblin, skeleton);
            var retry = StoryEncounter.CreateSkeleton(run, hero, goblin, skeleton);
            Assert.That(first.State.Hero.CurrentHealth, Is.EqualTo(70)); Assert.That(first.State.Hero.Stats.Attack, Is.EqualTo(run.rewardAttack));
            Assert.That(first.State.Hero.Stats.Defense, Is.EqualTo(run.rewardDefense));
            Assert.That(retry.State.Opponent.Stats.MaximumHealth, Is.EqualTo(first.State.Opponent.Stats.MaximumHealth));
            if (id == CombatantId.Mage) Assert.That(first.State.Hero.FlameCloakDamage, Is.EqualTo(3));
            else Assert.That(first.State.Hero.CriticalChancePercent, Is.EqualTo(10));
            run.skeletonDefeated = true; run.skeletonHealth = 40; run.page = StoryPage.SkeletonReward;
            var restored = StoryEncounter.RestoreSkeletonHero(run, hero, goblin, true);
            Assert.That(restored.CurrentHealth, Is.EqualTo(40));
            var offer = StoryEncounter.SkeletonRewards(run, skeleton);
            Assert.That(offer.Select(x => x.Id).Distinct().Count(), Is.EqualTo(2));
            StoryEncounter.ChooseSkeletonReward(run, skeleton, offer[0].Id, restored);
            Assert.That(run.page, Is.EqualTo(StoryPage.Castle));
            Assert.That(run.skeletonExperience, Is.True);
            Assert.That(run.skeletonDefense, Is.EqualTo(run.rewardDefense + 1));
            Assert.Throws<InvalidOperationException>(() => StoryEncounter.ChooseSkeletonReward(run, skeleton, offer[1].Id, restored));
        }

        [TestCase(CombatantId.Warrior, false, false)]
        [TestCase(CombatantId.Warrior, false, true)]
        [TestCase(CombatantId.Warrior, true, false)]
        [TestCase(CombatantId.Warrior, true, true)]
        [TestCase(CombatantId.Mage, false, false)]
        [TestCase(CombatantId.Mage, false, true)]
        [TestCase(CombatantId.Mage, true, false)]
        [TestCase(CombatantId.Mage, true, true)]
        public void SkeletonLoadsKnownAttributeVersionsAndRejectsAlteredRewards(CombatantId id, bool legacy, bool experience)
        {
            var current = id == CombatantId.Warrior ? new CombatantStats(150, 25, 20) : new CombatantStats(120, 30, 5);
            var previous = id == CombatantId.Warrior ? TestContent.Warrior().BaseStats : TestContent.Mage().BaseStats;
            var saved = legacy ? previous : current;
            var hero = TestContent.Hero(id, current, AbilityId.BasicAttack);
            var pool = new[] { TestContent.Item(ItemId.AttackGem, 3, new ItemModifier(ItemModifierKind.Attack, 10)), TestContent.Item(ItemId.HealingPotion, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var run = StoryRun.Create(id, 417); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.skeletonAppeared = true; run.page = StoryPage.SkeletonEmergence;
            run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1; run.activeGrave = run.skeletonTrigger - 1;
            run.reward = ItemId.AttackGem; run.goblinExperience = experience; run.victoryHealth = 70;
            run.rewardAttack = saved.Attack + 10 + (experience ? 2 : 0);
            run.rewardDefense = saved.Defense + (experience ? 1 : 0);

            var restored = StoryEncounter.RestoreSkeletonHero(run, hero, goblin, false);
            Assert.That(restored.CurrentHealth, Is.EqualTo(70));
            Assert.That(restored.Stats.Attack, Is.EqualTo(run.rewardAttack));
            Assert.That(restored.Stats.Defense, Is.EqualTo(run.rewardDefense));
            run.rewardAttack++;
            Assert.Throws<ArgumentException>(() => StoryEncounter.RestoreSkeletonHero(run, hero, goblin, false));
        }

        [TestCase(CombatantId.Warrior, ItemId.HopeScroll)]
        [TestCase(CombatantId.Mage, ItemId.BrotherhoodHorn)]
        public void StoryEnemyOffersExcludeReservedItems(CombatantId hero, ItemId reserved)
        {
            var run = StoryRun.Create(hero, 19);
            var healing = TestContent.Item(ItemId.HealingPotion, 3);
            var pool = new[] { TestContent.Item(reserved, 100), healing };
            foreach (var id in new[] { CombatantId.Goblin, CombatantId.Skeleton, CombatantId.Knight, CombatantId.Werewolf })
            {
                var encounter = new EncounterConfiguration(TestContent.Enemy(id, 55, 20, 10), 15, pool);
                var offer = id == CombatantId.Goblin ? StoryEncounter.Rewards(run, encounter) :
                    id == CombatantId.Skeleton ? StoryEncounter.SkeletonRewards(run, encounter) : StoryEncounter.LaterRewards(run, encounter);
                Assert.That(offer.Select(item => item.Id), Is.EqualTo(new[] { healing.Id }));
            }
        }

        [TestCase(ItemId.HealingPotion, AbilityId.UseHealingPotion, 55)]
        [TestCase(ItemId.LifeElixir, AbilityId.UseLifeElixir, 90)]
        public void HealingLootSpendsARoundAndReversingRestoresTheItem(ItemId item, AbilityId action, int healing)
        {
            var hero = TestContent.Mage();
            var pool = new[] { TestContent.Item(item, 1) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.WeakEnemy(CombatantId.Skeleton), 15, pool);
            var run = StoryRun.Create(hero.Id, 417);
            run.page = StoryPage.Reward; run.victoryHealth = 20;
            var player = StoryEncounter.RestoreVictoryHero(run, hero);
            StoryEncounter.ChooseReward(run, goblin, item);
            StoryEncounter.ApplyGoblinExperience(run, player);
            StoryEncounter.ApplyReward(run, goblin, player);
            run.rewardAttack = player.Stats.Attack; run.rewardDefense = player.Stats.Defense;
            Assert.That(player.CurrentHealth, Is.EqualTo(20));
            Assert.That(StoryEncounter.LootHealingCount(run, item), Is.EqualTo(1));

            run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1; run.activeGrave = run.skeletonTrigger - 1;
            run.skeletonAppeared = true; run.page = StoryPage.SkeletonBattle;
            var battle = StoryEncounter.CreateSkeleton(run, hero, goblin, skeleton);
            var result = battle.Submit(action);
            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.Events.OfType<HealthRestoredEvent>().Single().Amount, Is.EqualTo(healing));
            Assert.That(result.Events.OfType<AbilityUsedEvent>().Any(used => used.Actor == CombatantId.Skeleton), Is.True);
            Assert.That(battle.State.Round, Is.EqualTo(2));
            Assert.That(StoryEncounter.LootHealingCount(run, item, battle.State.Hero), Is.Zero);
            Assert.That(StoryEncounter.LootHealingCount(run, item), Is.EqualTo(1));

            Assert.That(battle.Submit(AbilityId.RevertTurn).IsAccepted, Is.True);
            Assert.That(battle.State.Hero.CurrentHealth, Is.EqualTo(20));
            Assert.That(battle.AvailableActions, Does.Contain(action));
            Assert.That(battle.Submit(action).IsAccepted, Is.True);
            Assert.That(battle.Submit(AbilityId.BasicAttack).IsAccepted, Is.True);
            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.Victory));
            run.skeletonDefeated = true; run.skeletonHealth = battle.State.Hero.CurrentHealth; run.page = StoryPage.SkeletonReward;
            StoryEncounter.RecordBattleLootHealing(run, battle);
            Assert.That(StoryEncounter.LootHealingCount(run, item), Is.Zero);
            Assert.DoesNotThrow(run.Validate);
        }

        [Test]
        public void SkeletonCheckpointRestoresAnArmedGuardian()
        {
            var hero = TestContent.Mage();
            var pool = new[] { TestContent.Item(ItemId.BrotherhoodHorn, 2), TestContent.Item(ItemId.HealingPotion, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var run = StoryRun.Create(CombatantId.Mage, 11); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.skeletonAppeared = run.skeletonDefeated = true; run.skeletonHealth = 45; run.skeletonGuardianArmed = true;
            run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1; run.activeGrave = run.skeletonTrigger - 1;
            run.reward = ItemId.BrotherhoodHorn; run.rewardAttack = 30; run.rewardDefense = 5; run.victoryHealth = 70;
            run.page = StoryPage.SkeletonReward;
            var restored = StoryEncounter.RestoreSkeletonHero(run, hero, goblin, true);
            Assert.That(restored.IsGuardianArmed, Is.True); Assert.That(restored.GuardianHorns, Is.Zero);
            Assert.That(restored.CurrentHealth, Is.EqualTo(45));
        }

        [TestCase(30, 23)]
        [TestCase(25, 20)]
        [TestCase(28, 20)]
        public void SkeletonRestoresCompatibleWarriorAttributesWithoutReapplyingHealing(int attack, int defense)
        {
            var hero = TestContent.Hero(CombatantId.Warrior, new CombatantStats(150, 28, 20), AbilityId.BasicAttack);
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var run = StoryRun.Create(CombatantId.Warrior, 19); run.page = StoryPage.ColdForest; run.PrepareGraveyard();
            run.reward = ItemId.HealingPotion; run.rewardAttack = attack; run.rewardDefense = defense; run.victoryHealth = 70;
            run.gravesVisited = (1 << (run.skeletonTrigger - 1)) - 1; run.activeGrave = run.skeletonTrigger - 1;
            run.skeletonAppeared = true; run.page = StoryPage.SkeletonEmergence;
            var restored = StoryEncounter.CreateSkeleton(run, hero, goblin, skeleton).State.Hero;
            Assert.That(restored.CurrentHealth, Is.EqualTo(70));
            Assert.That(restored.Stats.Attack, Is.EqualTo(attack));
            Assert.That(restored.Stats.Defense, Is.EqualTo(defense));
        }

        [TestCase(CombatantId.Warrior, CageContent.MirrorShield)]
        [TestCase(CombatantId.Mage, CageContent.LetterAndAmulet)]
        public void KnightRestoresRewardsResourcesAndBridgeEquipment(CombatantId id, CageContent equipment)
        {
            var hero = id == CombatantId.Warrior ? TestContent.Warrior() : TestContent.Mage();
            var consumable = id == CombatantId.Warrior ? ItemId.HopeScroll : ItemId.BrotherhoodHorn;
            var pool = new[] { TestContent.Item(consumable, 2), TestContent.Item(ItemId.HealingPotion, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var knight = new EncounterConfiguration(TestContent.Enemy(CombatantId.Knight, 100, 25, 10), 15, pool);
            var run = BridgeReady(id); run.reward = consumable; run.rewardDefense = hero.BaseStats.Defense;
            run.skeletonReward = consumable; run.skeletonExperience = true; run.skeletonAttack = 33;
            run.skeletonDefense = hero.BaseStats.Defense + 1; run.skeletonHealth = 40; run.equipment = true;
            if (id == CombatantId.Warrior) run.skeletonScrolls = 1;
            else { run.skeletonHorns = 0; run.skeletonGuardianArmed = true; }
            run.EnterCage(Array.IndexOf(run.cages, (int)equipment), new ScriptedRandomSource());
            if (equipment == CageContent.MirrorShield) run.ScareBridgeCrow();
            run.CollectBridgeItem(); run.LeaveCage(); run.LeaveBridge();

            var battle = StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight);
            var retry = StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight);
            Assert.That(battle.State.Hero.CurrentHealth, Is.EqualTo(40));
            Assert.That(battle.State.Hero.Stats.Attack, Is.EqualTo(33));
            Assert.That(battle.State.Hero.Stats.Defense, Is.EqualTo(run.skeletonDefense + (id == CombatantId.Warrior ? 10 : 0)));
            Assert.That(battle.State.Opponent.Stats.MaximumHealth, Is.EqualTo(retry.State.Opponent.Stats.MaximumHealth));
            if (id == CombatantId.Warrior)
            { Assert.That(battle.State.Hero.HasMirrorShield, Is.True); Assert.That(battle.State.Hero.HopeScrolls, Is.EqualTo(1)); }
            else
            { Assert.That(battle.State.Hero.HasAmethystAmulet, Is.True); Assert.That(battle.State.Hero.IsGuardianArmed, Is.True); }
            run.skeletonAttack++;
            Assert.Throws<ArgumentException>(() => StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight));
        }

        [TestCase(CombatantId.Warrior, CageContent.ForbiddenGuillotine, AbilityId.ForbiddenGuillotine, 50)]
        [TestCase(CombatantId.Mage, CageContent.IceBlast, AbilityId.IceBlast, 80)]
        public void BridgeAbilityUsesCurrentAttackAndRestoresWithKnight(CombatantId id, CageContent cage, AbilityId ability, int penetration)
        {
            var hero = id == CombatantId.Warrior ? TestContent.Warrior() : TestContent.Mage();
            var consumable = id == CombatantId.Warrior ? ItemId.HopeScroll : ItemId.BrotherhoodHorn;
            var pool = new[] { TestContent.Item(consumable, 2), TestContent.Item(ItemId.HealingPotion, 3) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var knight = new EncounterConfiguration(TestContent.Enemy(CombatantId.Knight, 100, 25, 10), 15, pool);
            var run = BridgeReady(id); run.reward = consumable; run.rewardDefense = hero.BaseStats.Defense;
            run.skeletonReward = consumable; run.skeletonExperience = true; run.skeletonAttack = 33;
            run.skeletonDefense = hero.BaseStats.Defense + 1; run.skeletonHealth = 70;
            if (id == CombatantId.Warrior) run.skeletonScrolls = 1;
            else run.skeletonHorns = 1;
            run.EnterCage(Array.IndexOf(run.cages, (int)cage), new ScriptedRandomSource());
            Assert.That(run.CollectBridgeItem(), Is.True); run.LeaveCage(); run.LeaveBridge();

            var battle = StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight);
            Assert.That(battle.AvailableActions.Contains(ability), Is.True);
            var targetDefense = battle.State.Opponent.Defense;
            var hit = battle.Submit(ability).Events.OfType<DamageDealtEvent>().First(x => x.Source == id && x.Kind == DamageKind.Attack);
            var damage = 33 * 10000 / (10000 + targetDefense * (100 - penetration));
            Assert.That(hit.Amount, Is.EqualTo(hit.IsCritical ? damage * 2 : damage));
            Assert.That(battle.AvailableActions.Contains(ability), Is.False);
            if (id == CombatantId.Mage)
            {
                var incoming = 70 - battle.State.Hero.CurrentHealth;
                Assert.That(incoming, Is.LessThanOrEqualTo(battle.State.Opponent.Stats.Attack * 120 / 100 * 60 / 100));
                battle.Submit(AbilityId.RevertTurn);
                Assert.That(battle.AvailableActions.Contains(ability), Is.True);
                Assert.That(battle.State.Hero.CurrentHealth, Is.EqualTo(70));
            }
            else
            {
                battle.Submit(AbilityId.Guard);
                Assert.That(battle.AvailableActions.Contains(ability), Is.True);
            }
        }

        [Test]
        public void LegacyCagesMigrateWithoutLosingTheOldKey()
        {
            var run = BridgeReady();
            run.cages = new[] { 5, 3, 2, 1, 0, 4 }; run.cagesVisited = 1 << (int)CageContent.BlueKey; run.blueKey = true;
            run.MigrateLegacyCages(); run.Validate();
            Assert.That(run.cages, Is.EqualTo(new[] { 6, 3, 2, 1, 0, 4, 7 }));
            Assert.That(run.blueKey, Is.True); Assert.That(run.CagesExplored, Is.Zero);
        }

        [TestCase(CombatantId.Warrior)]
        [TestCase(CombatantId.Mage)]
        public void LaterVictoriesAndRewardsRestoreTheSameHeroAfterReload(CombatantId id)
        {
            var hero = id == CombatantId.Warrior ? TestContent.Warrior() : TestContent.Mage();
            var pool = new[] { TestContent.Item(ItemId.HealingPotion, 3), TestContent.Item(ItemId.AttackGem, 3, new ItemModifier(ItemModifierKind.Attack, 10)) };
            var goblin = new EncounterConfiguration(TestContent.Goblin(), 15, pool);
            var skeleton = new EncounterConfiguration(TestContent.Enemy(CombatantId.Skeleton, 62, 20, 5), 15, pool);
            var knight = new EncounterConfiguration(TestContent.WeakEnemy(CombatantId.Knight), 15, pool);
            var werewolf = new EncounterConfiguration(TestContent.WeakEnemy(CombatantId.Werewolf), 15, pool);
            var run = BridgeReady(id); run.rewardDefense = hero.BaseStats.Defense;
            run.skeletonExperience = true; run.skeletonAttack = 43; run.skeletonDefense = hero.BaseStats.Defense + 1;
            run.EnterCage(Array.IndexOf(run.cages, (int)CageContent.RedKey), new ScriptedRandomSource());
            run.CollectBridgeItem(); run.LeaveCage(); run.LeaveBridge();

            var knightBattle = StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight);
            run.page = StoryPage.KnightBattle; knightBattle.Submit(AbilityId.BasicAttack);
            StoryEncounter.RecordLaterVictory(run, knightBattle);
            var knightHero = StoryEncounter.RestoreKnightVictory(run, hero, goblin, skeleton, knight);
            StoryEncounter.ChooseLaterReward(run, knight, ItemId.AttackGem, knightHero);
            var knightSaved = StoryEncounter.RestoreKnightVictory(run, hero, goblin, skeleton, knight);
            Assert.That(knightSaved.Stats.Attack, Is.EqualTo(56)); Assert.That(knightSaved.CurrentHealth, Is.EqualTo(40));

            run.EnterCarnalHall(); run.EnterCauldron(0, new ScriptedRandomSource()); run.LeaveCauldron();
            run.EnterCauldron(1, new ScriptedRandomSource(0));
            run.page = StoryPage.WerewolfBattle;
            var wolfBattle = StoryEncounter.CreateWerewolf(run, hero, goblin, skeleton, knight, werewolf);
            wolfBattle.Submit(AbilityId.BasicAttack); StoryEncounter.RecordLaterVictory(run, wolfBattle);
            var wolfHero = StoryEncounter.RestoreWerewolfVictory(run, hero, goblin, skeleton, knight, werewolf);
            StoryEncounter.ChooseLaterReward(run, werewolf, ItemId.HealingPotion, wolfHero);
            var restored = StoryEncounter.RestoreWerewolfVictory(run, hero, goblin, skeleton, knight, werewolf);
            Assert.That(restored.CurrentHealth, Is.EqualTo(40)); Assert.That(restored.Stats.Attack, Is.EqualTo(60));
            Assert.That(StoryEncounter.LootHealingCount(run, ItemId.HealingPotion), Is.EqualTo(1));
            var healing = StoryEncounter.UseLootHealing(run, restored, ItemId.HealingPotion);
            Assert.That(healing, Is.EqualTo(hero.BaseStats.MaximumHealth / 2));
            Assert.That(StoryEncounter.LootHealingCount(run, ItemId.HealingPotion), Is.Zero);
            Assert.That(StoryEncounter.RestoreWerewolfVictory(run, hero, goblin, skeleton, knight, werewolf).CurrentHealth,
                Is.EqualTo(40 + healing));
            Assert.That(restored.Stats.Defense, Is.EqualTo(run.werewolfDefense)); run.Validate();
            run.EnterCauldron(4, new ScriptedRandomSource()); run.CollectCauldronItem(); run.LeaveCauldron();
            run.LeaveCarnalHall(); run.EnterLibrary(); run.ExploreLibrary();
            run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, 1)); run.CollectLibraryItem(); run.LeaveLibraryShelf();
            run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, id == CombatantId.Warrior ? 5 : 4)); run.CollectLibraryItem(); run.LeaveLibraryShelf();
            run.BeginVampire(75); run.page = StoryPage.VampireBattle;
            var vampire = StoryEncounter.CreateVampire(run, hero, goblin, skeleton, knight, werewolf, TestContent.WeakEnemy(CombatantId.Vampire));
            Assert.That(vampire.State.Hero.CurrentHealth, Is.EqualTo(75));
            Assert.That(id == CombatantId.Warrior ? vampire.State.Hero.HasSecretRiposte : vampire.State.Hero.HasArcaneLightning, Is.True);
            vampire.Submit(AbilityId.BasicAttack); StoryEncounter.RecordVampireVictory(run, vampire);
            var vampireHero = StoryEncounter.RestoreVampireVictory(run, hero, goblin, skeleton, knight, werewolf);
            Assert.That(vampireHero.Stats.Attack, Is.EqualTo(restored.Stats.Attack + 4));
            run.FinishVampireDialogue(); run.ResolveVampire(false); run.ReturnFromLibrary(); run.OpenTreasureWithGoldKey();
            run.EnterTreasureRoom(); run.BeginGuardianQuestions();
            for (var i = 0; i < run.GuardianQuestionCount; i++) run.AnswerGuardian(GuardianDisposition.Just);
            run.BeginGuardianBattle();
            var guardian = StoryEncounter.CreateTreasureGuardian(run, hero, goblin, skeleton, TestContent.WeakEnemy(CombatantId.TreasureGuardian), knight, werewolf);
            guardian.Submit(AbilityId.BasicAttack); StoryEncounter.RecordGuardianVictory(run, guardian);
            var after = StoryEncounter.RestoreGuardianVictory(run, hero, goblin, skeleton, knight, werewolf);
            Assert.That(after.Stats.Attack, Is.EqualTo(vampireHero.Stats.Attack + 7 + 6));
            Assert.That(after.CurrentHealth, Is.EqualTo(guardian.State.Hero.CurrentHealth)); run.Validate();
        }
    }
}

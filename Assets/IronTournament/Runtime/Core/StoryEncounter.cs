using System;
using System.Collections.Generic;

namespace IronTournament.Core
{
    public static class StoryEncounter
    {
        public static (string Name, CombatantStats Stats, int FirstHitHeal) LegionAllyProfile(LegionAlly ally) => ally switch
        {
            LegionAlly.Vampire => ("Vampiro fortalecido", new CombatantStats(110, 26, 20), 12),
            LegionAlly.Werewolf => ("Lobisomem", new CombatantStats(95, 20, 10), 0),
            LegionAlly.LakeLady => ("Dama do Lago", new CombatantStats(85, 16, 10), 0),
            _ => throw new ArgumentOutOfRangeException(nameof(ally))
        };

        public static IBattle Create(StoryRun run, CombatantConfiguration hero, EncounterConfiguration encounter)
        {
            run.Validate();
            if (hero.Id != run.hero || encounter.Opponent.Id != run.FirstOpponent) throw new ArgumentException("Story encounter mismatch.");
            var random = new SeededRandomSource(run.seed);
            var opponent = EncounterSetup.CreateOpponent(encounter.Opponent, encounter.EnemyStatVariancePercent, false, random);
            var player = new CombatantState(hero, hero.BaseStats);
            if (run.equipment) player.EquipStoryEquipment(0);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static IReadOnlyList<ItemConfiguration> Rewards(StoryRun run, EncounterConfiguration encounter)
        {
            var pool = ItemRules.Eligible(encounter.DropPool, run.hero);
            pool.RemoveAll(item => item.Id == ItemId.FlameCloak);
            return RollRewards(pool, run.seed ^ 0x5f3759df, run.reward);
        }

        public static void ChooseReward(StoryRun run, EncounterConfiguration encounter, ItemId id)
        {
            if (run.page != StoryPage.Reward || run.reward != ItemId.None) throw new InvalidOperationException("Reward unavailable.");
            foreach (var item in Rewards(run, encounter))
                if (item.Id == id) { run.reward = id; run.page = StoryPage.Farewell; run.dialogue = 0; return; }
            throw new ArgumentException("Reward is not in the offer.");
        }

        public static void ApplyReward(StoryRun run, EncounterConfiguration encounter, CombatantState hero)
        {
            foreach (var item in Rewards(run, encounter))
                if (item.Id == run.reward) { ItemRules.Apply(item, hero); return; }
            throw new ArgumentException("Invalid selected reward.");
        }

        public static void ApplyGoblinExperience(StoryRun run, CombatantState hero)
        {
            if (run.reward == ItemId.None || run.goblinExperience || hero.Id != run.hero)
                throw new InvalidOperationException("Experience unavailable.");
            BattleExperience.Apply(hero, run.FirstOpponent);
            run.goblinExperience = true;
        }

        public static CombatantState RestoreVictoryHero(StoryRun run, CombatantConfiguration hero)
        {
            if (run.victoryHealth <= 0 || run.victoryHealth > hero.BaseStats.MaximumHealth)
                throw new ArgumentException("Invalid victory checkpoint health.");
            var state = new CombatantState(hero, hero.BaseStats);
            state.TakeDamage(hero.BaseStats.MaximumHealth - run.victoryHealth);
            if (run.equipment) state.EquipStoryEquipment(0);
            return state;
        }

        public static IBattle CreateSkeleton(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (hero.Id != run.hero || goblin.Opponent.Id != run.FirstOpponent ||
                skeleton.Opponent.Id != run.GraveOpponent || !run.skeletonAppeared || run.skeletonDefeated)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreSkeletonHero(run, hero, goblin, false);
            var random = new SeededRandomSource(run.seed ^ 0x1f6d932b);
            var opponent = EncounterSetup.CreateOpponent(skeleton.Opponent, skeleton.EnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static CombatantState RestoreSkeletonHero(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, bool afterBattle)
        {
            run.Validate();
            if (hero == null || hero.Id != run.hero || goblin == null || goblin.Opponent.Id != run.FirstOpponent ||
                !run.skeletonAppeared || (afterBattle != run.skeletonDefeated))
                throw new ArgumentException("Invalid skeleton checkpoint.");
            var health = afterBattle ? run.skeletonHealth : run.victoryHealth;
            var state = RestoreRewardHero(run, hero, goblin, health);
            if (run.equipment) state.EquipStoryEquipment(1);
            if (health <= 0 || health > state.Stats.MaximumHealth) throw new ArgumentException("Invalid checkpoint health.");
            state.TakeDamage(state.CurrentHealth - health);
            if (afterBattle)
            {
                if (run.skeletonScrolls > state.HopeScrolls || run.skeletonHorns > state.GuardianHorns ||
                    (run.skeletonGuardianArmed && state.GuardianHorns == 0))
                    throw new ArgumentException("Invalid item checkpoint.");
                if (state.HopeScrolls > run.skeletonScrolls) state.ConsumeHopeScroll();
                if (state.GuardianHorns > run.skeletonHorns)
                { state.ArmGuardian(); if (!run.skeletonGuardianArmed) state.DisarmGuardian(); }
            }
            return state;
        }

        private static CombatantState RestoreRewardHero(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, int health)
        {
            var legacy = hero.Id == CombatantId.Warrior
                ? new CombatantStats(120, 30, 23) : new CombatantStats(110, 30, 5);
            var previous = hero.Id == CombatantId.Warrior ? new CombatantStats(150, 25, 20) : legacy;
            foreach (var stats in new[] { hero.BaseStats, previous, legacy })
            {
                var state = new CombatantState(hero, stats);
                if (run.goblinExperience) BattleExperience.Apply(state, run.FirstOpponent);
                ApplyReward(run, goblin, state);
                if (state.Stats.Attack == run.rewardAttack && state.Stats.Defense == run.rewardDefense &&
                    health <= state.Stats.MaximumHealth) return state;
            }
            throw new ArgumentException("Invalid reward checkpoint.");
        }

        public static IReadOnlyList<ItemConfiguration> SkeletonRewards(StoryRun run, EncounterConfiguration encounter)
        {
            if (encounter.Opponent.Id != run.GraveOpponent) throw new ArgumentException("Invalid encounter.");
            var pool = ItemRules.Eligible(encounter.DropPool, run.hero);
            pool.RemoveAll(item => item.Id == ItemId.FlameCloak);
            return RollRewards(pool, run.seed ^ 0x55b47119, run.skeletonReward);
        }

        public static void ChooseSkeletonReward(StoryRun run, EncounterConfiguration encounter, ItemId id, CombatantState hero)
        {
            if (run.page != StoryPage.SkeletonReward || !run.skeletonDefeated || run.skeletonReward != ItemId.None || hero.Id != run.hero)
                throw new InvalidOperationException("Reward unavailable.");
            foreach (var item in SkeletonRewards(run, encounter))
                if (item.Id == id)
                {
                    run.skeletonReward = id;
                    BattleExperience.Apply(hero, run.GraveOpponent);
                    run.skeletonExperience = true;
                    ItemRules.Apply(item, hero); run.skeletonHealth = hero.CurrentHealth;
                    run.skeletonScrolls = hero.HopeScrolls; run.skeletonHorns = hero.GuardianHorns;
                    run.skeletonGuardianArmed = hero.IsGuardianArmed; run.skeletonAttack = hero.Stats.Attack;
                    run.skeletonDefense = hero.Stats.Defense; run.page = StoryPage.Castle; return;
                }
            throw new ArgumentException("Reward is not in the offer.");
        }

        public static IBattle CreateKnight(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, EncounterConfiguration knight)
        {
            run.Validate();
            if ((run.page != StoryPage.Courtyard && run.page != StoryPage.KnightBattle) || run.knightDefeated ||
                knight == null || knight.Opponent.Id != run.CourtyardOpponent)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreKnightEntry(run, hero, goblin, skeleton);
            var random = new SeededRandomSource(run.seed ^ 0x39f6214b);
            var opponent = EncounterSetup.CreateOpponent(knight.Opponent, knight.EnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static IBattle CreateGreaterSpecter(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, CombatantConfiguration specter)
        {
            run.Validate();
            if (run.page != StoryPage.GreaterSpecterBattle || run.specterDefeated || specter == null ||
                specter.Id != run.RuinsOpponent || specter.Side != CombatantSide.Enemy)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreKnightEntry(run, hero, goblin, skeleton);
            var random = new SeededRandomSource(run.seed ^ 0x638a2915);
            var opponent = EncounterSetup.CreateOpponent(specter, EncounterConfiguration.RequiredEnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static void RecordGreaterSpecterVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.GreaterSpecterBattle || run.specterDefeated || battle == null ||
                battle.State.Phase != BattlePhase.Victory || battle.State.Hero.Id != run.hero || battle.State.Opponent.Id != run.RuinsOpponent)
                throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            run.specterDefeated = true; run.specterHealth = player.CurrentHealth;
            if (run.secondCampaign) run.legionAllies |= LegionAlly.LakeLady;
            run.specterScrolls = player.HopeScrolls; run.specterHorns = player.GuardianHorns;
            run.specterGuardianArmed = player.IsGuardianArmed;
            run.page = StoryPage.GreaterSpecterAfter; run.dialogue = 0; run.Validate();
        }

        public static CombatantState RestoreGreaterSpecterVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (!run.specterDefeated) throw new ArgumentException("Invalid specter checkpoint.");
            var player = RestoreKnightEntry(run, hero, goblin, skeleton);
            BattleExperience.Apply(player, run.RuinsOpponent);
            RestoreResources(player, run.specterHealth, run.specterScrolls, run.specterHorns, run.specterGuardianArmed);
            return player;
        }

        public static IBattle CreateCrystalKraken(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, CombatantConfiguration kraken)
        {
            if (run.shadowDepths != ShadowDepthsStage.KrakenBattle || kraken?.Id != CombatantId.CrystalKraken ||
                kraken.Side != CombatantSide.Enemy)
                throw new ArgumentException("Invalid Kraken encounter.");
            var player = RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
            var random = new SeededRandomSource(run.seed ^ 0x2fe94153);
            var opponent = new CombatantState(kraken, kraken.BaseStats);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static void RecordKrakenVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.shadowDepths != ShadowDepthsStage.KrakenBattle || battle?.State.Phase != BattlePhase.Victory ||
                battle.State.Opponent.Id != CombatantId.CrystalKraken || battle.State.Hero.Id != run.hero)
                throw new ArgumentException("Kraken victory is unavailable.");
            var player = battle.State.Hero;
            run.specterHealth = player.CurrentHealth;
            run.specterScrolls = player.HopeScrolls;
            run.specterHorns = player.GuardianHorns;
            run.specterGuardianArmed = player.IsGuardianArmed;
            run.AdvanceShadowDepths(ShadowDepthsStage.Bridge);
            run.FinishSecondCampaignExcerpt(SecondCampaignStop.CrystalBridge);
            run.Validate();
        }

        public static bool UseCatacombsPotion(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (run.HasShadowCrystal(1) && !run.shadowPotionUsed)
            {
                if (run.shadowDepths == ShadowDepthsStage.KrakenBattle) return false;
                var shadowPlayer = RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
                if (shadowPlayer.Heal(ItemRules.HealingPotionAmount) == 0) return false;
                run.specterHealth = shadowPlayer.CurrentHealth;
                run.shadowPotionUsed = true;
                return true;
            }
            if (!run.healingPotion || (run.page != StoryPage.CatacombsCracks && run.page != StoryPage.CatacombsCrack &&
                run.page != StoryPage.CatacombsCollapse && run.page != StoryPage.MindMazeEntrance &&
                run.page != StoryPage.MindMazeAcid && run.page != StoryPage.MindMaze &&
                run.page != StoryPage.SerpentariumAfter && run.page != StoryPage.SoulsPrisonEntrance &&
                run.page != StoryPage.SoulsPrison && run.page != StoryPage.SoulsCell && run.page != StoryPage.TreasureExplore)) return false;
            var player = run.guardianDefeated ? RestoreGuardianVictory(run, hero, goblin, skeleton) : run.devourerDefeated ? RestoreDevourerVictory(run, hero, goblin, skeleton) : run.serpentDefeated ? RestoreSerpentVictory(run, hero, goblin, skeleton) :
                RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
            if (run.mazeStarted && !run.serpentDefeated && !run.devourerDefeated)
            {
                if (run.mazeHealth > player.Stats.MaximumHealth) throw new ArgumentException("Invalid maze health.");
                player.Heal(int.MaxValue); player.TakeDamage(player.CurrentHealth - run.mazeHealth);
            }
            if (player.CurrentHealth == player.Stats.MaximumHealth) return false;
            player.Heal(ItemRules.HealingPotionAmount);
            if (run.mazeStarted) run.mazeHealth = player.CurrentHealth; else run.specterHealth = player.CurrentHealth;
            run.healingPotion = false;
            run.Validate(); return true;
        }

        public static CombatantState RestoreMazeHero(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (!run.mazeStarted || run.mazeHealth <= 0 || run.serpentDefeated) throw new ArgumentException("Invalid maze checkpoint.");
            var player = RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
            RestoreResources(player, run.mazeHealth, run.specterScrolls, run.specterHorns, run.specterGuardianArmed);
            return player;
        }

        public static IBattle CreateSerpentarium(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, CombatantConfiguration serpent)
        {
            run.Validate();
            if (run.page != StoryPage.SerpentariumBattle || run.serpentDefeated || serpent == null ||
                serpent.Id != CombatantId.Serpentarium || serpent.Side != CombatantSide.Enemy)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreMazeHero(run, hero, goblin, skeleton);
            var random = new SeededRandomSource(run.seed ^ 0x5294c218);
            var opponent = EncounterSetup.CreateOpponent(serpent, EncounterConfiguration.RequiredEnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true, storyPoisonDamage: 5);
        }

        public static void RecordSerpentVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.SerpentariumBattle || run.serpentDefeated || battle == null ||
                battle.State.Phase != BattlePhase.Victory || battle.State.Hero.Id != run.hero || battle.State.Opponent.Id != CombatantId.Serpentarium)
                throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            run.serpentDefeated = true; run.mazeHealth = player.CurrentHealth;
            run.serpentScrolls = player.HopeScrolls; run.serpentHorns = player.GuardianHorns;
            run.serpentGuardianArmed = player.IsGuardianArmed;
            run.page = StoryPage.SerpentariumAfter; run.dialogue = 0; run.Validate();
        }

        public static CombatantState RestoreSerpentVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (!run.serpentDefeated) throw new ArgumentException("Invalid serpent checkpoint.");
            var player = RestoreGreaterSpecterVictory(run, hero, goblin, skeleton);
            BattleExperience.Apply(player, CombatantId.Serpentarium);
            RestoreResources(player, run.mazeHealth, run.serpentScrolls, run.serpentHorns, run.serpentGuardianArmed);
            return player;
        }

        public static IBattle CreateDevourer(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, CombatantConfiguration devourer)
        {
            run.Validate();
            if (run.page != StoryPage.DevourerBattle || run.devourerDefeated || devourer == null ||
                devourer.Id != CombatantId.HumanDevourer || devourer.Side != CombatantSide.Enemy)
                throw new ArgumentException("Story encounter mismatch.");
            var player = run.serpentDefeated ? RestoreSerpentVictory(run, hero, goblin, skeleton) : RestoreMazeHero(run, hero, goblin, skeleton);
            var random = new SeededRandomSource(run.seed ^ 0x536d4411);
            var opponent = EncounterSetup.CreateOpponent(devourer, EncounterConfiguration.RequiredEnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static void RecordDevourerVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.DevourerBattle || run.devourerDefeated || battle == null || battle.State.Phase != BattlePhase.Victory ||
                battle.State.Hero.Id != run.hero || battle.State.Opponent.Id != CombatantId.HumanDevourer)
                throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            run.devourerDefeated = true; run.mazeHealth = player.CurrentHealth;
            run.devourerScrolls = player.HopeScrolls; run.devourerHorns = player.GuardianHorns;
            run.devourerGuardianArmed = player.IsGuardianArmed;
            run.page = StoryPage.DevourerAfter; run.dialogue = 0; run.Validate();
        }

        public static CombatantState RestoreDevourerVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.Validate();
            if (!run.devourerDefeated) throw new ArgumentException("Invalid devourer checkpoint.");
            var player = run.serpentDefeated ? RestoreSerpentVictory(run, hero, goblin, skeleton) : RestoreMazeHero(run, hero, goblin, skeleton);
            BattleExperience.Apply(player, CombatantId.HumanDevourer);
            RestoreResources(player, run.mazeHealth, run.devourerScrolls, run.devourerHorns, run.devourerGuardianArmed);
            return player;
        }

        public static IBattle CreateVampire(StoryRun run, CombatantConfiguration hero, EncounterConfiguration goblin,
            EncounterConfiguration skeleton, EncounterConfiguration knight, EncounterConfiguration werewolf, CombatantConfiguration vampire, CombatantConfiguration ally = null)
        {
            run.Validate();
            if (run.page != StoryPage.VampireBattle || !run.vampireAppeared || run.vampireDefeated || vampire == null || vampire.Id != run.LibraryOpponent ||
                run.secondCampaign && run.werewolfBurned)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreWerewolfVictory(run, hero, goblin, skeleton, knight, werewolf);
            player.TakeDamage(player.CurrentHealth - run.vampireHealth);
            var random = new SeededRandomSource(run.seed ^ 0x36953bd1);
            var opponent = EncounterSetup.CreateOpponent(vampire, EncounterConfiguration.RequiredEnemyStatVariancePercent, false, random);
            return new Battle(WithAlly(player, opponent, ally, run.secondCampaign && !run.villageReunited), random, story: true);
        }

        public static void RecordVampireVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.VampireBattle || run.vampireDefeated || battle == null || battle.State.Phase != BattlePhase.Victory ||
                battle.State.Hero.Id != run.hero || battle.State.Opponent.Id != run.LibraryOpponent) throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            run.vampireDefeated = true; run.vampireHealth = player.CurrentHealth; run.vampireScrolls = player.HopeScrolls;
            if (run.secondCampaign && !run.werewolfBurned && battle.State.Ally?.Id == CombatantId.LupineBeast)
                run.legionAllies |= LegionAlly.Werewolf;
            run.vampireHorns = player.GuardianHorns; run.vampireGuardianArmed = player.IsGuardianArmed;
            run.page = StoryPage.VampireAfter; run.dialogue = 0; run.Validate();
        }

        public static IReadOnlyList<ItemConfiguration> PrimordialRewards(StoryRun run, EncounterConfiguration first)
        {
            var pool = ItemRules.Eligible(first.DropPool, run.hero);
            pool.RemoveAll(item => item.Id == ItemId.FlameCloak);
            return RollRewards(pool, run.seed ^ 0x273a72d1, run.primordialReward);
        }

        public static void ChoosePrimordialReward(StoryRun run, EncounterConfiguration first, ItemId id)
        {
            run.Validate();
            if (run.page != StoryPage.VampireAfter || !run.secondCampaign || !run.villageReunited || run.primordialReward != ItemId.None)
                throw new InvalidOperationException("Reward unavailable.");
            foreach (var item in PrimordialRewards(run, first))
                if (item.Id == id) { run.primordialReward = id; return; }
            throw new ArgumentException("Reward is not in the offer.");
        }

        public static CombatantState RestoreVampireVictory(StoryRun run, CombatantConfiguration hero, EncounterConfiguration goblin,
            EncounterConfiguration skeleton, EncounterConfiguration knight, EncounterConfiguration werewolf)
        {
            run.Validate(); if (!run.vampireDefeated) throw new ArgumentException("Invalid vampire checkpoint.");
            var player = RestoreWerewolfVictory(run, hero, goblin, skeleton, knight, werewolf);
            BattleExperience.Apply(player, run.LibraryOpponent);
            RestoreResources(player, run.vampireHealth, run.vampireScrolls, run.vampireHorns, run.vampireGuardianArmed);
            if (run.primordialReward != ItemId.None)
            {
                foreach (var item in PrimordialRewards(run, goblin))
                    if (item.Id == run.primordialReward) { ItemRules.Apply(item, player); return player; }
                throw new ArgumentException("Invalid primordial reward.");
            }
            return player;
        }

        public static IBattle CreateTreasureGuardian(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, CombatantConfiguration guardian,
            EncounterConfiguration knight = null, EncounterConfiguration werewolf = null)
        {
            run.Validate();
            if (run.page != StoryPage.GuardianBattle || run.guardianResolved || guardian == null ||
                guardian.Id != CombatantId.TreasureGuardian || guardian.Side != CombatantSide.Enemy)
                throw new ArgumentException("Story encounter mismatch.");
            var player = run.bridgeFell ? RestoreDevourerVictory(run, hero, goblin, skeleton) : RestoreVampireVictory(run, hero, goblin, skeleton, knight, werewolf);
            var stats = guardian.BaseStats;
            var modified = new CombatantConfiguration(guardian.Id, guardian.Side, guardian.DisplayName,
                new CombatantStats(stats.MaximumHealth, (int)Math.Min(int.MaxValue, (long)stats.Attack + run.GuardianAttackBonus()), stats.Defense),
                new List<AbilityConfiguration>(guardian.Abilities));
            var random = new SeededRandomSource(run.seed ^ 0x13b528ab);
            var opponent = EncounterSetup.CreateOpponent(modified, EncounterConfiguration.RequiredEnemyStatVariancePercent, false, random);
            return new Battle(new BattleState(player, opponent), random, story: true);
        }

        public static void RecordGuardianVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.GuardianBattle || run.guardianResolved || battle == null || battle.State.Phase != BattlePhase.Victory ||
                battle.State.Hero.Id != run.hero || battle.State.Opponent.Id != CombatantId.TreasureGuardian)
                throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            run.guardianResolved = run.guardianDefeated = true;
            if (run.bridgeFell) run.mazeHealth = player.CurrentHealth; else run.guardianHealth = player.CurrentHealth;
            run.guardianScrolls = player.HopeScrolls; run.guardianHorns = player.GuardianHorns;
            run.guardianGuardianArmed = player.IsGuardianArmed;
            run.page = StoryPage.GuardianAfter; run.dialogue = 0; run.Validate();
        }

        public static CombatantState RestoreGuardianVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, EncounterConfiguration knight = null, EncounterConfiguration werewolf = null)
        {
            run.Validate();
            if (!run.guardianDefeated) throw new ArgumentException("Invalid guardian checkpoint.");
            var player = run.bridgeFell ? RestoreDevourerVictory(run, hero, goblin, skeleton) : RestoreVampireVictory(run, hero, goblin, skeleton, knight, werewolf);
            if (run.GuardianPath() == GuardianDisposition.Just)
            {
                BattleExperience.Apply(player, CombatantId.TreasureGuardian);
                var bonus = run.GuardianHeroBonus();
                if (bonus > 0) player.ApplyModifier(new ItemModifier(ItemModifierKind.Attack, bonus));
            }
            RestoreResources(player, run.bridgeFell ? run.mazeHealth : run.guardianHealth, run.guardianScrolls, run.guardianHorns, run.guardianGuardianArmed);
            return player;
        }

        private static CombatantState RestoreKnightEntry(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            if (hero == null || hero.Id != run.hero ||
                goblin == null || goblin.Opponent.Id != run.FirstOpponent ||
                skeleton == null || skeleton.Opponent.Id != run.GraveOpponent ||
                run.skeletonReward == ItemId.None)
                throw new ArgumentException("Story encounter mismatch.");

            var player = RestoreRewardHero(run, hero, goblin, 0);
            if (run.equipment) player.EquipStoryEquipment(2);
            if (run.skeletonExperience) BattleExperience.Apply(player, run.GraveOpponent);
            var found = false;
            foreach (var item in SkeletonRewards(run, skeleton))
                if (item.Id == run.skeletonReward) { ItemRules.Apply(item, player); found = true; break; }
            if (!found || player.Stats.Attack != run.skeletonAttack || player.Stats.Defense != run.skeletonDefense ||
                run.skeletonHealth <= 0 || run.skeletonHealth > player.Stats.MaximumHealth ||
                run.skeletonScrolls > player.HopeScrolls ||
                run.skeletonHorns + (run.skeletonGuardianArmed ? 1 : 0) > player.GuardianHorns)
                throw new ArgumentException("Invalid skeleton reward checkpoint.");
            player.TakeDamage(player.CurrentHealth - run.skeletonHealth);
            while (player.HopeScrolls > run.skeletonScrolls) player.ConsumeHopeScroll();
            while (player.GuardianHorns > run.skeletonHorns) { player.ArmGuardian(); player.DisarmGuardian(); }
            if (run.skeletonGuardianArmed) { player.AddGuardianHorn(); player.ArmGuardian(); }
            if (run.mirrorShield) player.EquipMirrorShield();
            if (run.amethystAmulet) player.EquipAmethystAmulet();
            player.LearnStoryAbility(run.iceBlast, run.forbiddenGuillotine, run.arcaneLightning, run.secretRiposte);
            player.PrepareForEncounter();
            return player;
        }

        public static IReadOnlyList<ItemConfiguration> LaterRewards(StoryRun run, EncounterConfiguration encounter)
        {
            if (encounter == null || (encounter.Opponent.Id != run.CourtyardOpponent && encounter.Opponent.Id != run.HallOpponent))
                throw new ArgumentException("Invalid encounter.");
            var pool = ItemRules.Eligible(encounter.DropPool, run.hero);
            pool.RemoveAll(item => item.Id == ItemId.FlameCloak || item.Id == ItemId.MirrorShield || item.Id == ItemId.AmethystAmulet);
            var salt = encounter.Opponent.Id == run.CourtyardOpponent ? 0x137c28bd : 0x4a7132c9;
            return RollRewards(pool, run.seed ^ salt, encounter.Opponent.Id == run.CourtyardOpponent ? run.knightReward : run.werewolfReward);
        }

        private static IReadOnlyList<ItemConfiguration> RollRewards(List<ItemConfiguration> pool, int seed, ItemId recorded)
        {
            // Keep reading rewards already selected under the original, seed-dependent drop table.
            if (recorded != ItemId.None)
            {
                var original = DropTable.Roll(pool, 2, new SeededRandomSource(seed));
                if (original.Exists(item => item.Id == recorded)) return original.FindAll(item => item.Id == recorded);
            }

            pool.RemoveAll(item => !item.IsEnemyDrop);
            return DropTable.Roll(pool, 2, new SeededRandomSource(seed));
        }

        public static void RecordLaterVictory(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (battle == null || battle.State.Phase != BattlePhase.Victory || battle.State.Hero.Id != run.hero)
                throw new ArgumentException("Victory is unavailable.");
            var player = battle.State.Hero;
            if (run.page == StoryPage.KnightBattle && battle.State.Opponent.Id == run.CourtyardOpponent && !run.knightDefeated)
            {
                run.knightDefeated = true; run.knightHealth = player.CurrentHealth; run.knightScrolls = player.HopeScrolls;
                run.knightHorns = player.GuardianHorns; run.knightGuardianArmed = player.IsGuardianArmed;
                run.page = StoryPage.KnightReward;
            }
            else if (run.page == StoryPage.WerewolfBattle && battle.State.Opponent.Id == run.HallOpponent && !run.werewolfDefeated)
            {
                run.werewolfDefeated = true; run.werewolfHealth = player.CurrentHealth; run.werewolfScrolls = player.HopeScrolls;
                run.werewolfHorns = player.GuardianHorns; run.werewolfGuardianArmed = player.IsGuardianArmed;
                run.page = StoryPage.WerewolfReward;
            }
            else throw new InvalidOperationException("Victory does not match the story.");
            run.Validate();
        }

        internal static void RestoreResources(CombatantState player, int health, int scrolls, int horns, bool armed)
        {
            var availableHorns = player.GuardianHorns + (player.IsGuardianArmed ? 1 : 0);
            if (health <= 0 || health > player.Stats.MaximumHealth || scrolls > player.HopeScrolls || horns + (armed ? 1 : 0) > availableHorns)
                throw new ArgumentException("Invalid encounter checkpoint.");
            player.Heal(int.MaxValue); player.TakeDamage(player.CurrentHealth - health);
            while (player.HopeScrolls > scrolls) player.ConsumeHopeScroll();
            if (player.IsGuardianArmed) { player.DisarmGuardian(); player.AddGuardianHorn(); }
            while (player.GuardianHorns > horns + (armed ? 1 : 0)) { player.ArmGuardian(); player.DisarmGuardian(); }
            if (armed) player.ArmGuardian();
            player.PrepareForEncounter();
        }

        private static ItemConfiguration SelectedLaterReward(StoryRun run, EncounterConfiguration encounter, ItemId id)
        {
            foreach (var item in LaterRewards(run, encounter)) if (item.Id == id) return item;
            throw new ArgumentException("Reward is not in the offer.");
        }

        public static CombatantState RestoreKnightVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, EncounterConfiguration knight)
        {
            run.Validate();
            if (!run.knightDefeated || knight == null || knight.Opponent.Id != run.CourtyardOpponent)
                throw new ArgumentException("Invalid knight checkpoint.");
            var player = RestoreKnightEntry(run, hero, goblin, skeleton);
            if (run.knightReward != ItemId.None)
            {
                BattleExperience.Apply(player, run.CourtyardOpponent);
                ItemRules.Apply(SelectedLaterReward(run, knight, run.knightReward), player);
                if (player.Stats.Attack != run.knightAttack || player.Stats.Defense != run.knightDefense)
                    throw new ArgumentException("Invalid knight attributes.");
            }
            RestoreResources(player, run.knightHealth, run.knightScrolls, run.knightHorns, run.knightGuardianArmed);
            return player;
        }

        public static IBattle CreateWerewolf(StoryRun run, CombatantConfiguration hero, EncounterConfiguration goblin,
            EncounterConfiguration skeleton, EncounterConfiguration knight, EncounterConfiguration werewolf, CombatantConfiguration ally = null)
        {
            run.Validate();
            if (run.page != StoryPage.WerewolfBattle || !run.werewolfAppeared || run.werewolfDefeated ||
                run.knightReward == ItemId.None || werewolf == null || werewolf.Opponent.Id != run.HallOpponent)
                throw new ArgumentException("Story encounter mismatch.");
            var player = RestoreKnightVictory(run, hero, goblin, skeleton, knight);
            var random = new SeededRandomSource(run.seed ^ 0x4c2e7791);
            var opponent = EncounterSetup.CreateOpponent(werewolf.Opponent, werewolf.EnemyStatVariancePercent, false, random);
            return new Battle(WithAlly(player, opponent, ally, false), random, story: true);
        }

        private static BattleState WithAlly(CombatantState player, CombatantState opponent, CombatantConfiguration ally, bool present) =>
            ally == null ? new BattleState(player, opponent) :
                new BattleState(player, opponent, new CombatantState(ally, ally.BaseStats), present);

        public static CombatantState RestoreWerewolfVictory(StoryRun run, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton, EncounterConfiguration knight, EncounterConfiguration werewolf)
        {
            run.Validate();
            if (!run.werewolfDefeated || run.knightReward == ItemId.None || werewolf == null || werewolf.Opponent.Id != run.HallOpponent)
                throw new ArgumentException("Invalid werewolf checkpoint.");
            var player = RestoreKnightVictory(run, hero, goblin, skeleton, knight);
            if (run.werewolfReward != ItemId.None)
            {
                BattleExperience.Apply(player, run.HallOpponent);
                ItemRules.Apply(SelectedLaterReward(run, werewolf, run.werewolfReward), player);
                if (player.Stats.Attack != run.werewolfAttack || player.Stats.Defense != run.werewolfDefense)
                    throw new ArgumentException("Invalid werewolf attributes.");
            }
            RestoreResources(player, run.werewolfHealth, run.werewolfScrolls, run.werewolfHorns, run.werewolfGuardianArmed);
            return player;
        }

        public static void ChooseLaterReward(StoryRun run, EncounterConfiguration encounter, ItemId id, CombatantState player)
        {
            run.Validate();
            if (player == null || player.Id != run.hero || encounter == null) throw new ArgumentException("Invalid reward checkpoint.");
            var knight = run.page == StoryPage.KnightReward && encounter.Opponent.Id == run.CourtyardOpponent && run.knightReward == ItemId.None;
            var werewolf = run.page == StoryPage.WerewolfReward && encounter.Opponent.Id == run.HallOpponent && run.werewolfReward == ItemId.None;
            if (!knight && !werewolf) throw new InvalidOperationException("Reward unavailable.");
            if (player.CurrentHealth != (knight ? run.knightHealth : run.werewolfHealth) ||
                player.HopeScrolls != (knight ? run.knightScrolls : run.werewolfScrolls) ||
                player.GuardianHorns != (knight ? run.knightHorns : run.werewolfHorns) ||
                player.IsGuardianArmed != (knight ? run.knightGuardianArmed : run.werewolfGuardianArmed) ||
                player.Stats.Attack != (knight ? run.skeletonAttack : run.knightAttack) ||
                player.Stats.Defense != (knight ? run.skeletonDefense + (run.mirrorShield ? 10 : 0) : run.knightDefense) ||
                player.HasMirrorShield != run.mirrorShield || player.HasAmethystAmulet != run.amethystAmulet)
                throw new ArgumentException("Invalid reward checkpoint.");
            var item = SelectedLaterReward(run, encounter, id);
            BattleExperience.Apply(player, encounter.Opponent.Id); ItemRules.Apply(item, player);
            if (knight)
            {
                run.knightReward = id; run.knightHealth = player.CurrentHealth; run.knightScrolls = player.HopeScrolls;
                run.knightHorns = player.GuardianHorns; run.knightGuardianArmed = player.IsGuardianArmed;
                run.knightAttack = player.Stats.Attack; run.knightDefense = player.Stats.Defense; run.page = StoryPage.Anteroom;
            }
            else
            {
                run.werewolfReward = id; run.werewolfHealth = player.CurrentHealth; run.werewolfScrolls = player.HopeScrolls;
                run.werewolfHorns = player.GuardianHorns; run.werewolfGuardianArmed = player.IsGuardianArmed;
                run.werewolfAttack = player.Stats.Attack; run.werewolfDefense = player.Stats.Defense; run.page = StoryPage.CarnalHall;
            }
            run.Validate();
        }
    }
}

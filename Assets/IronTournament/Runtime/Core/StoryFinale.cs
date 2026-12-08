using System;
using System.Collections.Generic;

namespace IronTournament.Core
{
    public static class StoryFinale
    {
        private const int Projection = 1;
        private const int Lion = 2;
        private const int FirstKing = 5;
        private const int LastKing = 6;
        private static readonly CombatantId[] Stages = {
            CombatantId.PassageSkeletonFront, CombatantId.MortalProjection, CombatantId.LionStatue,
            CombatantId.LambStatue, CombatantId.EagleStatue, CombatantId.DemonKing, CombatantId.DemonKingFinal
        };

        public static CombatantId Opponent(StoryRun run) => run.secondCampaign && run.finaleStage == Projection
            ? CombatantId.Necromancer : Stages[run.finaleStage];

        public static void Enter(StoryRun run, CombatantState hero, bool shortcut)
        {
            run.Validate();
            if (hero.Id != run.hero || hero.IsDefeated ||
                (shortcut ? run.page != StoryPage.AnteroomAfterLibrary || !run.ebonyKey : run.page != StoryPage.TowerPortal))
                throw new InvalidOperationException("The finale is unavailable.");
            run.finaleShortcut = run.finaleDirect = shortcut;
            run.goldKey = run.greenKey = run.ebonyKey = false;
            run.finaleStage = shortcut ? FirstKing : 0;
            run.finaleRewards = new ItemId[4];
            RecordResources(run, hero);
            Move(run, shortcut ? StoryPage.FinaleIntro : StoryPage.PassageIntro);
        }

        public static IBattle StartBattle(StoryRun run, CombatantState hero, CombatantConfiguration skeleton)
        {
            run.Validate();
            if (run.page != StoryPage.FinaleBattle || hero.Id != run.hero || hero.IsDefeated)
                throw new InvalidOperationException("The battle is unavailable.");
            var opponent = Opponent(run);
            var stats = opponent switch
            {
                CombatantId.MortalProjection or CombatantId.Necromancer => new CombatantStats(205, 38, 42),
                CombatantId.DemonKing => new CombatantStats(270, 35, 55),
                CombatantId.DemonKingFinal => new CombatantStats(420, 50, 60),
                CombatantId.LionStatue => new CombatantStats(125, 30, 35),
                CombatantId.LambStatue or CombatantId.EagleStatue => new CombatantStats(115, 30, 35),
                _ => skeleton.BaseStats
            };
            CombatantState Enemy(CombatantId id, string name) => new(
                new CombatantConfiguration(id, CombatantSide.Enemy, name, stats, new List<AbilityConfiguration>(skeleton.Abilities)), stats);
            var opponents = run.finaleStage == 0
                ? new[] { Enemy(opponent, "Esqueleto 1"), Enemy(CombatantId.PassageSkeletonDiagonal, "Esqueleto 2"), Enemy(CombatantId.PassageSkeletonSide, "Esqueleto 3") }
                : new[] { Enemy(opponent, Name(opponent)) };
            return StoryEncounter.CreateStoryBattle(run, new BattleState(hero, opponents),
                new SeededRandomSource(run.seed ^ (0x6a2d1b73 + run.finaleStage + (run.necromancerSacrifice != NecromancerSacrifice.None && run.finaleStage == Projection ? 61 : 0))),
                legendary: run.legendaryCollected,
                kingSeal: opponent == CombatantId.DemonKingFinal,
                captureAtKingSeal: opponent == CombatantId.DemonKingFinal && !run.secondCampaign,
                legionReserve: opponent == CombatantId.DemonKingFinal && run.secondCampaign && run.unionGem && run.LegionAmuletActive
                    ? LegionRoster(run, skeleton.Abilities) : null);
        }

        private static CombatantState[] LegionRoster(StoryRun run, IReadOnlyList<AbilityConfiguration> abilities)
        {
            var allies = new List<CombatantState>();
            foreach (LegionAlly ally in Enum.GetValues(typeof(LegionAlly)))
            {
                if (ally == LegionAlly.None || (run.AvailableLegionAllies & ally) == 0) continue;
                var profile = StoryEncounter.LegionAllyProfile(ally);
                var id = AllyCombatant(run, ally);
                var config = new CombatantConfiguration(id, CombatantSide.Enemy, profile.Name, profile.Stats,
                    new List<AbilityConfiguration>(abilities));
                allies.Add(new CombatantState(config, profile.Stats));
            }
            return allies.ToArray();
        }

        public static CombatantId AllyCombatant(StoryRun run, LegionAlly ally) => ally switch
        {
            LegionAlly.Vampire => CombatantId.Vampire,
            LegionAlly.Werewolf => CombatantId.Werewolf,
            LegionAlly.LakeLady => CombatantId.LakeLady,
            LegionAlly.PreviousHero => run.hero == CombatantId.Mage ? CombatantId.Warrior : CombatantId.Mage,
            LegionAlly.KnightSpirit => CombatantId.Knight,
            LegionAlly.TreasureGuardian => CombatantId.TreasureGuardian,
            _ => throw new ArgumentOutOfRangeException(nameof(ally))
        };

        private static string Name(CombatantId id) => id switch
        {
            CombatantId.MortalProjection => "Projeção Mortal",
            CombatantId.Necromancer => "Necromante",
            CombatantId.LionStatue => "Estátua do Leão",
            CombatantId.LambStatue => "Estátua do Cordeiro",
            CombatantId.EagleStatue => "Estátua da Águia",
            _ => "Rei Demônio"
        };

        public static void RecordBattle(StoryRun run, IBattle battle)
        {
            run.Validate();
            if (run.page != StoryPage.FinaleBattle || !battle.State.IsOver || battle.State.Hero.Id != run.hero ||
                battle.State.Opponents[0].Id != Opponent(run))
                throw new InvalidOperationException("Invalid finale result.");
            if (battle.State.Phase == BattlePhase.Defeat)
            {
                if (run.finaleStage == LastKing)
                {
                    StoryEncounter.RecordBattleLootHealing(run, battle);
                    run.finaleCaptured = !run.secondCampaign;
                    Move(run, StoryPage.FinaleDialogue);
                }
                return;
            }

            StoryEncounter.RecordBattleLootHealing(run, battle);
            RecordResources(run, battle.State.Hero);
            switch (run.finaleStage)
            {
                case 0:
                    run.finaleStage++;
                    Move(run, StoryPage.PassageThreat);
                    break;
                case Projection when run.secondCampaign && !run.necromancerFirstDefeated:
                    run.necromancerFirstDefeated = true;
                    Move(run, StoryPage.PassageThreat);
                    break;
                case Projection:
                    run.unionGem = run.secondCampaign;
                    run.finaleStage++;
                    Move(run, StoryPage.PassageVictory);
                    break;
                case LastKing:
                    if (!run.secondCampaign) throw new InvalidOperationException("The king's seal is still active.");
                    foreach (LegionAlly ally in Enum.GetValues(typeof(LegionAlly)))
                    {
                        if ((run.AvailableLegionAllies & ally) == 0) continue;
                        foreach (var combatant in battle.State.Legion)
                            if (!combatant.IsDefeated && combatant.Id == AllyCombatant(run, ally)) run.finaleSurvivors |= ally;
                    }
                    run.finaleWon = true;
                    Move(run, StoryPage.FinaleDialogue);
                    break;
                default:
                    Move(run, StoryPage.FinaleReward);
                    break;
            }
        }

        public static void ChooseSacrifice(StoryRun run, CombatantState hero, NecromancerSacrifice choice)
        {
            run.Validate();
            if (!run.secondCampaign || run.page != StoryPage.PassageThreat || !run.necromancerFirstDefeated ||
                run.necromancerSacrifice != NecromancerSacrifice.None || choice is not (NecromancerSacrifice.Captive or NecromancerSacrifice.Hero) ||
                hero.Id != run.hero || hero.IsDefeated)
                throw new InvalidOperationException("The sacrifice choice is unavailable.");
            if (choice == NecromancerSacrifice.Hero)
                hero.TakeDamage(hero.CurrentHealth - 1);
            run.necromancerSacrifice = choice;
            RecordResources(run, hero);
            run.dialogue = 0;
        }

        public static void ReviveSacrifice(StoryRun run, CombatantState hero)
        {
            run.Validate();
            if (run.page != StoryPage.PassageThreat || run.necromancerSacrifice != NecromancerSacrifice.Hero ||
                hero.Id != run.hero || hero.IsDefeated)
                throw new InvalidOperationException("The sacrifice revival is unavailable.");
            hero.Heal(int.MaxValue);
            RecordResources(run, hero);
        }

        public static IReadOnlyList<ItemConfiguration> Rewards(StoryRun run, IReadOnlyList<ItemConfiguration> pool, int stage)
        {
            if (stage < Lion || stage > FirstKing) throw new ArgumentOutOfRangeException(nameof(stage));
            var loot = new List<ItemConfiguration>(pool);
            loot.RemoveAll(item => item.Id is not (ItemId.HealingPotion or ItemId.LifeElixir or ItemId.AttackGem
                or ItemId.PowerCrystal or ItemId.DefenseRune or ItemId.DivineDefense));
            return DropTable.Roll(loot, 2, new SeededRandomSource(run.seed ^ (0x3b21e17a + stage)));
        }

        public static CombatantState RestoreHero(StoryRun run, CombatantState hero, IReadOnlyList<ItemConfiguration> pool)
        {
            run.Validate();
            if (run.secondCampaign && run.necromancerFirstDefeated)
                BattleExperience.Apply(hero, CombatantId.Necromancer);
            else if (!run.finaleShortcut && run.finaleStage >= Lion)
                GrantExperience(hero, 10, 5);
            for (var stage = Lion; stage <= Math.Min(run.finaleStage, FirstKing); stage++)
            {
                var reward = run.finaleRewards[stage - Lion];
                if (stage < FirstKing && (reward != ItemId.None || stage == run.finaleStage && run.page == StoryPage.FinaleReward))
                    GrantExperience(hero, 10, 5);
                if (reward != ItemId.None)
                    StoryEncounter.ApplyFinaleReward(run, FindReward(run, pool, stage, reward), hero, stage);
            }
            StoryEncounter.RestoreResources(hero, run.finaleHealth, run.finaleScrolls, run.finaleHorns, run.finaleGuardianArmed);
            return hero;
        }

        public static void Drink(StoryRun run, CombatantState hero, int flask)
        {
            run.Validate();
            if (run.page != StoryPage.DeathDenAnteroom || run.finaleFlask != 0 || flask < 1 || flask > 2 || hero.Id != run.hero)
                throw new InvalidOperationException("The flask is unavailable.");
            var fullFlask = new SeededRandomSource(run.seed ^ 0x153f021d).Next(1, 3);
            hero.Heal(hero.HealthAtPercent(flask == fullFlask ? 100 : 50));
            run.finaleFlask = flask;
            RecordResources(run, hero);
        }

        public static void TakeReward(StoryRun run, CombatantState hero, IReadOnlyList<ItemConfiguration> pool, ItemId id)
        {
            run.Validate();
            if (run.page != StoryPage.FinaleReward || hero.Id != run.hero)
                throw new InvalidOperationException("The reward is unavailable.");
            var stage = run.finaleStage;
            var reward = FindReward(run, pool, stage, id);
            run.finaleRewards[stage - Lion] = id;
            StoryEncounter.ChooseFinaleLoot(run, hero, reward, stage);
            run.finaleStage++;
            RecordResources(run, hero);
            Move(run, StoryPage.FinaleIntro);
        }

        private static ItemConfiguration FindReward(StoryRun run, IReadOnlyList<ItemConfiguration> pool, int stage, ItemId id)
        {
            foreach (var item in Rewards(run, pool, stage))
                if (item.Id == id) return item;
            throw new ArgumentException("Reward is not in the offer.");
        }

        private static void GrantExperience(CombatantState hero, int attack, int defense)
        {
            hero.ApplyModifier(new ItemModifier(ItemModifierKind.Attack, attack));
            hero.ApplyModifier(new ItemModifier(ItemModifierKind.Defense, defense));
        }

        private static void RecordResources(StoryRun run, CombatantState hero)
        {
            run.finaleHealth = hero.CurrentHealth;
            run.finaleScrolls = hero.HopeScrolls;
            run.finaleHorns = hero.GuardianHorns;
            run.finaleGuardianArmed = hero.IsGuardianArmed;
        }

        private static void Move(StoryRun run, StoryPage page)
        {
            run.page = page;
            run.dialogue = 0;
        }

        internal static void ValidateCheckpoint(StoryRun run, bool active)
        {
            var rewards = run.finaleRewards;
            var allies = (int)run.AvailableLegionAllies;
            if (run.secondCampaign && run.finaleWon && (!run.unionGem || !run.LegionAmuletActive || (allies & (allies - 1)) == 0) ||
                run.finaleSurvivors != LegionAlly.None && (!run.secondCampaign || !run.finaleWon || (run.finaleSurvivors & ~run.AvailableLegionAllies) != 0) ||
                !Enum.IsDefined(typeof(CrownEnding), run.crownEnding) ||
                run.crownEnding != CrownEnding.None && (!run.secondCampaign || !run.finaleWon ||
                    run.page is not (StoryPage.FinaleDialogue or StoryPage.FinaleCard)) ||
                run.secondCampaign && run.finaleWon && run.page == StoryPage.FinaleCard &&
                    run.crownEnding is not (CrownEnding.KingExecuted or CrownEnding.CrownTaken))
                throw new ArgumentException("Invalid crown checkpoint.");
            if (!Enum.IsDefined(typeof(NecromancerSacrifice), run.necromancerSacrifice) ||
                (run.necromancerFirstDefeated || run.unionGem || run.necromancerSacrifice != NecromancerSacrifice.None) &&
                    (!active || !run.secondCampaign || run.finaleShortcut || run.finaleStage < Projection) ||
                run.unionGem != (active && run.secondCampaign && !run.finaleShortcut && run.finaleStage >= Lion) ||
                run.unionGem && run.necromancerSacrifice == NecromancerSacrifice.None ||
                run.necromancerSacrifice != NecromancerSacrifice.None && !run.necromancerFirstDefeated ||
                run.necromancerFirstDefeated && run.necromancerSacrifice == NecromancerSacrifice.None && run.page != StoryPage.PassageThreat)
                throw new ArgumentException("Invalid Necromancer checkpoint.");
            if (!active)
            {
                if (run.finaleStage != 0 || run.finaleHealth != 0 || run.finaleScrolls != 0 || run.finaleHorns != 0 ||
                    run.finaleGuardianArmed || run.finaleFlask != 0 || run.finaleShortcut || run.finaleDirect || run.finaleWon || run.finaleCaptured || run.finaleClosed || rewards?.Length > 0)
                    throw new ArgumentException("Unexpected finale checkpoint.");
                return;
            }
            var end = run.page is StoryPage.FinaleDialogue or StoryPage.FinaleCard;
            var stageValid = run.page switch
            {
                StoryPage.PassageIntro => run.finaleStage == 0,
                StoryPage.PassageThreat => run.finaleStage == Projection,
                StoryPage.PassageVictory or StoryPage.TowerReturn or StoryPage.DeathDenChapter
                    or StoryPage.DeathDenAnteroom or StoryPage.DeathDenCorridor => run.finaleStage == Lion,
                StoryPage.FinaleBattle => run.finaleStage >= 0 && run.finaleStage <= LastKing,
                StoryPage.FinaleReward => run.finaleStage >= Lion && run.finaleStage <= FirstKing,
                _ => run.finaleStage >= Lion && run.finaleStage <= LastKing
            };
            var firstReward = run.FirstFinaleRewardStage;
            if (!stageValid || run.finaleDirect && (!run.finaleShortcut || run.finaleStage < FirstKing || run.finaleFlask != 0) ||
                run.finaleCaptured && (run.secondCampaign || !end || run.finaleStage != LastKing || run.finaleWon) || run.finaleClosed && run.page != StoryPage.FinaleCard || run.finaleHealth <= 0 || run.finaleScrolls < 0 || run.finaleScrolls > 2 ||
                run.finaleHorns < 0 || run.finaleHorns > 2 || run.finaleFlask < 0 || run.finaleFlask > 2 ||
                run.finaleFlask != 0 && run.page < StoryPage.DeathDenAnteroom ||
                run.finaleShortcut && (run.bridgeFell || run.guardianResolved || run.page < StoryPage.DeathDenChapter || run.finaleStage < Lion) ||
                run.finaleWon && (!end || run.finaleStage != LastKing) || rewards == null || rewards.Length != 4 || run.ebonyKey)
                throw new ArgumentException("Invalid finale checkpoint.");
            for (var i = 0; i < rewards.Length; i++)
                if (!Enum.IsDefined(typeof(ItemId), rewards[i]) || (rewards[i] != ItemId.None) != (i + Lion >= firstReward && i + Lion < run.finaleStage))
                    throw new ArgumentException("Invalid finale rewards.");
        }
    }
}

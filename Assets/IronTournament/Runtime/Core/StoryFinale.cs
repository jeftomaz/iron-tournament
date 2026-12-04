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

        public static CombatantId Opponent(StoryRun run) => Stages[run.finaleStage];

        public static void Enter(StoryRun run, CombatantState hero, bool shortcut)
        {
            run.Validate();
            if (hero.Id != run.hero || hero.IsDefeated ||
                (shortcut ? run.page != StoryPage.AnteroomAfterLibrary || !run.ebonyKey : run.page != StoryPage.TowerPortal))
                throw new InvalidOperationException("The finale is unavailable.");
            run.finaleShortcut = shortcut;
            run.goldKey = run.greenKey = run.ebonyKey = false;
            run.finaleStage = shortcut ? Lion : 0;
            run.finaleRewards = new ItemId[4];
            RecordResources(run, hero);
            Move(run, shortcut ? StoryPage.DeathDenChapter : StoryPage.PassageIntro);
        }

        public static IBattle StartBattle(StoryRun run, CombatantState hero, CombatantConfiguration skeleton)
        {
            run.Validate();
            if (run.page != StoryPage.FinaleBattle || hero.Id != run.hero || hero.IsDefeated)
                throw new InvalidOperationException("The battle is unavailable.");
            var opponent = Opponent(run);
            var stats = opponent switch
            {
                CombatantId.MortalProjection => new CombatantStats(205, 38, 42),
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
            return new Battle(new BattleState(hero, opponents), new SeededRandomSource(run.seed ^ (0x6a2d1b73 + run.finaleStage)),
                story: true, legendary: run.legendaryCollected);
        }

        private static string Name(CombatantId id) => id switch
        {
            CombatantId.MortalProjection => "Projeção Mortal",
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
                if (run.finaleStage >= Lion)
                    Move(run, StoryPage.FinaleDialogue);
                return;
            }

            RecordResources(run, battle.State.Hero);
            switch (run.finaleStage)
            {
                case 0:
                    run.finaleStage++;
                    Move(run, StoryPage.PassageThreat);
                    break;
                case Projection:
                    run.finaleStage++;
                    Move(run, StoryPage.PassageVictory);
                    break;
                case LastKing:
                    run.finaleWon = true;
                    Move(run, StoryPage.FinaleDialogue);
                    break;
                default:
                    Move(run, StoryPage.FinaleReward);
                    break;
            }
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
            if (!run.finaleShortcut && run.finaleStage >= Lion)
                GrantExperience(hero, 10, 5);
            for (var stage = Lion; stage <= Math.Min(run.finaleStage, FirstKing); stage++)
            {
                var reward = run.finaleRewards[stage - Lion];
                if (stage < FirstKing && (reward != ItemId.None || stage == run.finaleStage && run.page == StoryPage.FinaleReward))
                    GrantExperience(hero, 10, 5);
                if (reward != ItemId.None)
                    ItemRules.Apply(FindReward(run, pool, stage, reward), hero);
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
            if (id == ItemId.HealingPotion)
                hero.Heal(hero.HealthAtPercent(50));
            else
                ItemRules.Apply(reward, hero);
            run.finaleRewards[stage - Lion] = id;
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
            if (!active)
            {
                if (run.finaleStage != 0 || run.finaleHealth != 0 || run.finaleScrolls != 0 || run.finaleHorns != 0 ||
                    run.finaleGuardianArmed || run.finaleFlask != 0 || run.finaleShortcut || run.finaleWon || run.finaleClosed || rewards?.Length > 0)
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
            if (!stageValid || run.finaleClosed && run.page != StoryPage.FinaleCard || run.finaleHealth <= 0 || run.finaleScrolls < 0 || run.finaleScrolls > 2 ||
                run.finaleHorns < 0 || run.finaleHorns > 2 || run.finaleFlask < 0 || run.finaleFlask > 2 ||
                run.finaleFlask != 0 && run.page < StoryPage.DeathDenAnteroom ||
                run.finaleShortcut && (run.bridgeFell || run.guardianResolved || run.page < StoryPage.DeathDenChapter || run.finaleStage < Lion) ||
                run.finaleWon && (!end || run.finaleStage != LastKing) || rewards == null || rewards.Length != 4 || run.ebonyKey)
                throw new ArgumentException("Invalid finale checkpoint.");
            for (var i = 0; i < rewards.Length; i++)
                if (!Enum.IsDefined(typeof(ItemId), rewards[i]) || (rewards[i] != ItemId.None) != (i + Lion < run.finaleStage))
                    throw new ArgumentException("Invalid finale rewards.");
        }
    }
}

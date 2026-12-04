using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace IronTournament.Core.Tests
{
    public sealed class BattleContractTests
    {
        [TestCase(CombatantId.Warrior, 58, 60, 36)]
        [TestCase(CombatantId.Mage, 58, 60, 58)]
        [TestCase(CombatantId.Warrior, 1, int.MaxValue, 1)]
        public void StoryBasicAttacksUseClassPenetrationAndDealAtLeastOneDamage(
            CombatantId heroId, int attack, int defense, int expectedDamage)
        {
            var hero = new CombatantState(Configuration(heroId, CombatantSide.Player), new CombatantStats(100, attack, 0));
            var enemy = new CombatantState(Configuration(CombatantId.Goblin, CombatantSide.Enemy),
                new CombatantStats(100, 20, defense));
            var random = heroId == CombatantId.Mage ? new ScriptedRandomSource(20) : new ScriptedRandomSource(99, 20);
            var battle = new Battle(new BattleState(hero, enemy), random, story: true);

            battle.Submit(AbilityId.BasicAttack);

            Assert.That(enemy.CurrentHealth, Is.EqualTo(100 - expectedDamage));
        }

        [Test]
        public void BattleStartsOnThePlayerTurnWithFullHealth()
        {
            var state = new BattleState(Combatant(CombatantId.Warrior, CombatantSide.Player), Goblin());

            Assert.That(state.Phase, Is.EqualTo(BattlePhase.PlayerTurn));
            Assert.That(state.IsOver, Is.False);
            Assert.That(state.Hero.CurrentHealth, Is.EqualTo(state.Hero.Stats.MaximumHealth));
            Assert.That(state.Opponent.CurrentHealth, Is.EqualTo(state.Opponent.Stats.MaximumHealth));
            Assert.That(state.Opponent.IsDefeated, Is.False);
        }

        [Test]
        public void AnAllyJoinsBelowHalfHealthAndReversalRestoresTheOriginalLineup()
        {
            var heroStats = new CombatantStats(100, 5, 0);
            var opponentStats = new CombatantStats(200, 70, 5);
            var mage = new CombatantConfiguration(CombatantId.Mage, CombatantSide.Player, "Mago", heroStats,
                new[]
                {
                    new AbilityConfiguration(AbilityId.BasicAttack, "Atacar", AbilityTarget.Opponent, true),
                    new AbilityConfiguration(AbilityId.RevertBattle, "Reverter Batalha", AbilityTarget.Self, false)
                });
            var hero = new CombatantState(mage, heroStats);
            var enemy = new CombatantState(Configuration(CombatantId.LupineBeast, CombatantSide.Enemy), opponentStats);
            var ally = Combatant(CombatantId.Vampire, CombatantSide.Enemy);
            var state = (BattleState)Activator.CreateInstance(typeof(BattleState),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
                new object[] { hero, enemy, ally, false }, null);
            var battle = new Battle(state, new SeededRandomSource(4));
            Assert.That(state.Ally, Is.Null);
            var result = battle.Submit(AbilityId.BasicAttack);
            Assert.That(hero.CurrentHealth, Is.LessThan(50).And.Positive);
            Assert.That(result.Events, Has.Some.TypeOf<AllyJoinedEvent>());
            Assert.That(state.Ally, Is.EqualTo(ally));

            result = battle.Submit(AbilityId.RevertBattle);
            Assert.That(result.IsAccepted, Is.True);
            Assert.That(state.Ally, Is.Null);
            Assert.That(hero.CurrentHealth, Is.EqualTo(100));
        }

        [Test]
        public void PrimordialVampireRestoresFifteenPercentOnItsThirdRound()
        {
            var stats = new CombatantStats(200, 18, 0);
            var hero = new CombatantState(Configuration(CombatantId.Mage, CombatantSide.Player), stats);
            var enemy = new CombatantState(Configuration(CombatantId.PrimordialVampire, CombatantSide.Enemy), stats);
            var battle = new Battle(new BattleState(hero, enemy), new SeededRandomSource(3));
            for (var round = 1; round < 3; round++)
                Assert.That(battle.Submit(AbilityId.BasicAttack).Events, Has.None.TypeOf<HealthRestoredEvent>());

            var result = battle.Submit(AbilityId.BasicAttack);
            Assert.That(result.Events, Has.Some.TypeOf<HealthRestoredEvent>());
            Assert.That(enemy.CurrentHealth, Is.EqualTo(176));
        }

        [Test]
        public void BronzeBellConsumesATurnAndOnlyDrivesAwayTheKrakenAtFiveHealth()
        {
            var hero = new CombatantState(Configuration(CombatantId.Warrior, CombatantSide.Player), new CombatantStats(500, 1000, 30));
            var kraken = new CombatantState(Configuration(CombatantId.CrystalKraken, CombatantSide.Enemy), new CombatantStats(170, 32, 42));
            var battle = new Battle(new BattleState(hero, kraken), new SeededRandomSource(3), story: true);

            Assert.That(battle.Submit(AbilityId.RingBronzeBell).IsAccepted, Is.True);
            Assert.That(battle.State.Round, Is.EqualTo(2));
            Assert.That(kraken.CurrentHealth, Is.EqualTo(170));
            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.PlayerTurn));
            battle.Submit(AbilityId.BasicAttack);
            Assert.That(kraken.CurrentHealth, Is.EqualTo(5));
            Assert.That(battle.Submit(AbilityId.BasicAttack).Events, Has.Some.TypeOf<HealthRestoredEvent>());
            Assert.That(kraken.CurrentHealth, Is.EqualTo(42));
            battle.Submit(AbilityId.BasicAttack);
            Assert.That(kraken.CurrentHealth, Is.EqualTo(5));
            Assert.That(battle.Submit(AbilityId.RingBronzeBell).IsAccepted, Is.True);
            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.Victory));
        }

        [Test]
        public void AncientFlashStartsBelowHalfHealthAndHasThreeTurnCooldown()
        {
            var stats = new CombatantStats(500, 100, 30);
            var heroConfig = new CombatantConfiguration(CombatantId.Warrior, CombatantSide.Player, "Guerreiro", stats,
                new[] { new AbilityConfiguration(AbilityId.Guard, "Defender", AbilityTarget.Self, true) });
            var hero = new CombatantState(heroConfig, stats);
            var kraken = new CombatantState(Configuration(CombatantId.CrystalKraken, CombatantSide.Enemy), new CombatantStats(180, 20, 20));
            typeof(CombatantState).GetMethod("TakeDamage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(kraken, new object[] { 90 });
            var battle = new Battle(new BattleState(hero, kraken), new SeededRandomSource(3), story: true);

            battle.Submit(AbilityId.RingBronzeBell);
            Assert.That(battle.State.HeroBlinded, Is.False, "No flash at exactly half HP.");
            battle.Submit(AbilityId.Guard);
            Assert.That(battle.State.HeroBlinded, Is.True);
            battle.Submit(AbilityId.Guard);
            Assert.That(kraken.CurrentHealth, Is.EqualTo(84), "The first guard after Flash deals half damage.");
            Assert.That(battle.State.HeroBlinded, Is.False);
            battle.Submit(AbilityId.Guard);
            Assert.That(kraken.CurrentHealth, Is.EqualTo(80));
            Assert.That(battle.State.HeroBlinded, Is.False);
            battle.Submit(AbilityId.Guard);
            Assert.That(kraken.CurrentHealth, Is.EqualTo(76));
            Assert.That(battle.State.HeroBlinded, Is.True);
        }

        [Test]
        public void BattleRejectsSwappedSides()
        {
            var hero = Combatant(CombatantId.Warrior, CombatantSide.Player);

            Assert.Throws<ArgumentException>(() => new BattleState(Goblin(), hero));
        }

        [Test]
        public void EncounterFactoryCreatesAnActiveBattleWithEncounterVariation()
        {
            var hero = Configuration(CombatantId.Warrior, CombatantSide.Player);
            var opponent = Configuration(CombatantId.DemonKing, CombatantSide.Enemy);
            var encounter = new EncounterConfiguration(opponent,
                EncounterConfiguration.RequiredEnemyStatVariancePercent,
                new List<ItemConfiguration>());

            var battle = EncounterBattleFactory.Create(hero, encounter, new SeededRandomSource(17));

            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.PlayerTurn));
            Assert.That(battle.State.Hero.Stats, Is.EqualTo(hero.BaseStats));
            Assert.That(battle.State.Opponent.Stats.MaximumHealth, Is.InRange(38, 52));
            Assert.That(battle.State.Opponent.CanRage, Is.True);
        }

        [Test]
        public void CombatantRejectsUninitializedStats()
        {
            var configuration = Configuration(CombatantId.Goblin, CombatantSide.Enemy);

            Assert.Throws<ArgumentOutOfRangeException>(() => new CombatantState(configuration, default));
        }

        [Test]
        public void AcceptedResultKeepsAnIsolatedCopyOfTheEvents()
        {
            var events = new List<BattleEvent>
            {
                new AbilityUsedEvent(CombatantId.Warrior, AbilityId.BasicAttack)
            };

            var result = ActionResult.Accepted(events);
            events.Clear();

            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.Events.Count, Is.EqualTo(1));
        }

        [Test]
        public void AcceptedResultRequiresEvents()
        {
            Assert.Throws<ArgumentException>(() => ActionResult.Accepted(new List<BattleEvent>()));
            Assert.Throws<ArgumentException>(() => ActionResult.Accepted(new List<BattleEvent> { null }));
        }

        [Test]
        public void RejectedResultRequiresAReasonAndHasNoEvents()
        {
            var result = ActionResult.Rejected(ActionRejection.BattleOver);

            Assert.That(result.IsAccepted, Is.False);
            Assert.That(result.Events, Is.Empty);
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionResult.Rejected(ActionRejection.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionResult.Rejected((ActionRejection)99));
        }

        [Test]
        public void EventsRejectInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AbilityUsedEvent(CombatantId.None, AbilityId.BasicAttack));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AbilityUsedEvent(CombatantId.Warrior, (AbilityId)99));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new DamageDealtEvent(CombatantId.Warrior, CombatantId.Goblin, DamageKind.Attack, -1, 10, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new DamageDealtEvent(CombatantId.Warrior, CombatantId.Goblin, DamageKind.Attack, 5, -1, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new DamageDealtEvent(CombatantId.Warrior, CombatantId.Goblin, DamageKind.None, 5, 10, false, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattleEndedEvent(BattlePhase.PlayerTurn));
        }

        private static CombatantState Goblin()
        {
            return Combatant(CombatantId.Goblin, CombatantSide.Enemy);
        }

        private static CombatantState Combatant(CombatantId id, CombatantSide side)
        {
            return new CombatantState(Configuration(id, side), new CombatantStats(45, 15, 3));
        }

        private static CombatantConfiguration Configuration(CombatantId id, CombatantSide side)
        {
            var attack = new AbilityConfiguration(AbilityId.BasicAttack, "Atacar", AbilityTarget.Opponent, true);
            return new CombatantConfiguration(
                id,
                side,
                id.ToString(),
                new CombatantStats(45, 15, 3),
                new[] { attack });
        }
    }
}

using System;

namespace IronTournament.Core
{
    internal readonly struct AttackOutcome
    {
        public AttackOutcome(int damage, bool isCritical, bool isPiercing, int attack = 0)
        {
            Damage = damage;
            IsCritical = isCritical;
            IsPiercing = isPiercing;
            Attack = attack;
        }

        public int Damage { get; }

        public bool IsCritical { get; }

        public bool IsPiercing { get; }
        public int Attack { get; }
    }

    internal static class AttackRules
    {
        public const int CriticalChancePercent = 7;
        public const int CriticalMultiplier = 2;
        public const int PiercingChancePercent = 10;
        public const int OpponentDamageVariancePercent = 20;

        public static AttackOutcome Resolve(
            CombatantState attacker,
            CombatantState target,
            bool isOpponent,
            IRandomSource random,
            int opponentAttackPercent = 100,
            int heroAttackPercent = 100,
            bool story = false)
        {
            if (isOpponent)
            {
                var attack = (int)((long)RollOpponentAttack(attacker, random) * opponentAttackPercent / 100);
                var damage = story ? StoryDamage(attack, target.Defense, 0) : Mitigate(attack, target);
                return new AttackOutcome(damage, false, false, attack);
            }

            var heroAttack = ScaleAttack(attacker, heroAttackPercent);
            if (IsArcane(attacker.Id))
            {
                return new AttackOutcome(heroAttack, false, false);
            }

            return Physical(attacker, target, random, heroAttack, story);
        }

        public static AttackOutcome ResolveStoryAbility(CombatantState attacker, CombatantState target, int penetration, bool canCrit, IRandomSource random, int heroAttackPercent, bool story)
        {
            var attack = ScaleAttack(attacker, heroAttackPercent);
            var damage = story ? StoryDamage(attack, target.Defense, penetration)
                : Math.Max(0, attack - (int)((long)target.Defense * (100 - penetration) / 100));
            var critical = canCrit && Roll(random, attacker.EffectiveCriticalChance);
            return new AttackOutcome(critical ? (int)Math.Min(int.MaxValue, (long)damage * CriticalMultiplier) : damage, critical, false);
        }

        public static int StoryDamage(int attack, int defense, int penetration) =>
            (int)Math.Max(1, (long)attack * 10000 / (10000 + (long)defense * (100 - penetration)));

        public static bool Roll(IRandomSource random, int chancePercent)
        {
            return random.Next(0, 100) < chancePercent;
        }

        private static bool IsArcane(CombatantId id)
        {
            return id == CombatantId.Mage || id == CombatantId.Vampire || id == CombatantId.Necromancer;
        }

        private static AttackOutcome Physical(CombatantState attacker, CombatantState target, IRandomSource random, int attack, bool story)
        {
            var isPiercing = !story && Roll(random, PiercingChancePercent);
            var damage = story ? StoryDamage(attack, target.Defense, 0) : isPiercing ? attack : Mitigate(attack, target);
            var isCritical = Roll(random, attacker.EffectiveCriticalChance);
            var total = isCritical ? Math.Min(int.MaxValue, (long)damage * CriticalMultiplier) : damage;
            return new AttackOutcome((int)total, isCritical, isPiercing);
        }

        private static int RollOpponentAttack(CombatantState attacker, IRandomSource random)
        {
            var attack = (long)attacker.Stats.Attack;
            var minimum = (int)(attack * (100 - OpponentDamageVariancePercent) / 100);
            var maximum = (int)Math.Min(int.MaxValue - 1, attack * (100 + OpponentDamageVariancePercent) / 100);
            return random.Next(minimum, maximum + 1);
        }

        private static int ScaleAttack(CombatantState attacker, int percent) =>
            (int)Math.Min(int.MaxValue, (long)attacker.Stats.Attack * percent / 100);

        private static int Mitigate(int attack, CombatantState target)
        {
            return Math.Max(0, attack - target.Defense);
        }
    }
}

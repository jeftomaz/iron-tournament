using System;

namespace IronTournament.Core
{
    internal static class FuryRules
    {
        public const int ThresholdPercent = 30;

        public static bool CanRageInCampaign(CombatantId id)
        {
            return id == CombatantId.Vampire || id == CombatantId.Necromancer || id == CombatantId.DemonKing;
        }

        public static bool IsTriggered(CombatantState combatant)
        {
            return combatant.CanRage
                && !combatant.HasRaged
                && !combatant.IsDefeated
                && combatant.IsHealthAtOrBelow(ThresholdPercent);
        }

        public static bool IsHeroReady(CombatantState hero)
        {
            return hero.HasAbility(AbilityId.Fury)
                && !hero.HasRaged
                && !hero.IsDefeated
                && hero.IsHealthAtOrBelow(ThresholdPercent);
        }

        public static int StoryBonus(CombatantState opponent)
        {
            if (opponent.HasRaged || (long)opponent.CurrentHealth * 100 >= (long)opponent.Stats.MaximumHealth * ThresholdPercent)
                return 0;
            return opponent.Id switch
            {
                CombatantId.Werewolf or CombatantId.CrystalKraken or CombatantId.LupineBeast or
                    CombatantId.Serpentarium or CombatantId.Vampire => 15,
                CombatantId.PrimordialVampire or CombatantId.HumanDevourer or CombatantId.TreasureGuardian or
                    CombatantId.MortalProjection or CombatantId.Necromancer => 25,
                _ => 0
            };
        }

        public static int Excess(CombatantState target)
        {
            return Math.Max(0, target.CurrentHealth - target.HealthAtPercent(ThresholdPercent));
        }
    }
}

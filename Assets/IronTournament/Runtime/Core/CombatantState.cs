using System;

namespace IronTournament.Core
{
    public sealed class CombatantState
    {
        public CombatantState(CombatantConfiguration configuration, CombatantStats stats)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (stats.MaximumHealth <= 0 || stats.Attack <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stats));
            }

            Configuration = configuration;
            Stats = stats;
            CurrentHealth = stats.MaximumHealth;
        }

        private CombatantState(CombatantState source)
        {
            Configuration = source.Configuration;
            CopyFrom(source);
        }

        public CombatantConfiguration Configuration { get; }

        public CombatantId Id => Configuration.Id;

        public CombatantSide Side => Configuration.Side;

        public CombatantStats Stats { get; private set; }

        public int CurrentHealth { get; private set; }

        public int GuardBonus { get; private set; }

        public int Defense => (int)Math.Min(int.MaxValue, (long)Stats.Defense + GuardBonus -
            (SuppressedEquipment == ItemId.MirrorShield ? 10 : 0) +
            (HasExcelsiorArmor && SuppressedEquipment != ItemId.LegendaryGear ? 10 : 0));
        public ItemId SuppressedEquipment { get; internal set; }
        internal bool HasExcelsiorArmor { get; set; }
        internal int EffectiveCriticalChance => SuppressedEquipment == ItemId.ChaosSword ? 7 : CriticalChancePercent;

        public bool CanRage { get; private set; }

        public bool HasRaged { get; private set; }

        public int HopeScrolls { get; private set; }
        internal int LootPotions { get; set; }
        internal int LootElixirs { get; set; }

        public int GuardianHorns { get; private set; }

        public bool IsGuardianArmed { get; private set; }

        public bool HasFlameCloak { get; private set; }
        public bool HasMirrorShield { get; private set; }
        public bool HasAmethystAmulet { get; private set; }
        public bool HasIceBlast { get; private set; }
        public bool HasForbiddenGuillotine { get; private set; }
        public bool HasArcaneLightning { get; private set; }
        public bool HasSecretRiposte { get; private set; }

        internal void LearnStoryAbility(bool iceBlast, bool guillotine, bool lightning = false, bool riposte = false)
        {
            if (((iceBlast || lightning) && Id != CombatantId.Mage) || ((guillotine || riposte) && Id != CombatantId.Warrior))
                throw new ArgumentException("Ability does not match the hero.");
            HasIceBlast = iceBlast; HasForbiddenGuillotine = guillotine;
            HasArcaneLightning = lightning; HasSecretRiposte = riposte;
        }

        public int FlameCloakDamage { get; private set; } = 5;
        public int CriticalChancePercent { get; private set; } = 7;

        internal void EquipStoryEquipment(int encounterIndex)
        {
            if (encounterIndex < 0) throw new ArgumentOutOfRangeException(nameof(encounterIndex));
            if (Id == CombatantId.Mage)
            {
                HasFlameCloak = true;
                FlameCloakDamage = encounterIndex == 0 ? 1 : encounterIndex == 1 ? 3 : 5;
            }
            else if (Id == CombatantId.Warrior)
                CriticalChancePercent = encounterIndex == 0 ? 7 : encounterIndex == 1 ? 10 : 14;
        }

        public bool IsDefeated => CurrentHealth == 0;

        public bool HasAbility(AbilityId ability)
        {
            var abilities = Configuration.Abilities;
            for (var index = 0; index < abilities.Count; index++)
            {
                if (abilities[index].Id == ability)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsHealthAtOrBelow(int percent)
        {
            return (long)CurrentHealth * 100 <= (long)Stats.MaximumHealth * percent;
        }

        public int HealthAtPercent(int percent)
        {
            return (int)((long)Stats.MaximumHealth * percent / 100);
        }

        internal void TakeDamage(int amount)
        {
            CurrentHealth = Math.Max(0, CurrentHealth - Math.Max(0, amount));
        }

        internal int Heal(int amount)
        {
            var healed = Math.Min(Math.Max(0, amount), Stats.MaximumHealth - CurrentHealth);
            CurrentHealth += healed;
            return healed;
        }

        internal void ApplyModifier(ItemModifier modifier)
        {
            switch (modifier.Kind)
            {
                case ItemModifierKind.MaximumHealth:
                    var maximumHealth = Bounded((long)Stats.MaximumHealth + modifier.Amount, 1);
                    Stats = new CombatantStats(maximumHealth, Stats.Attack, Stats.Defense);
                    CurrentHealth = Bounded((long)CurrentHealth + Math.Max(0, modifier.Amount), 0);
                    CurrentHealth = Math.Min(CurrentHealth, maximumHealth);
                    break;
                case ItemModifierKind.Attack:
                    Stats = new CombatantStats(
                        Stats.MaximumHealth,
                        Bounded((long)Stats.Attack + modifier.Amount, 1),
                        Stats.Defense);
                    break;
                case ItemModifierKind.Defense:
                    Stats = new CombatantStats(
                        Stats.MaximumHealth,
                        Stats.Attack,
                        Bounded((long)Stats.Defense + modifier.Amount, 0));
                    break;
            }
        }

        internal void RaiseGuard(int bonus)
        {
            GuardBonus = Math.Max(0, bonus);
        }

        internal void LowerGuard()
        {
            GuardBonus = 0;
        }

        internal void PrepareForEncounter()
        {
            GuardBonus = 0;
            SuppressedEquipment = ItemId.None;
            HasRaged = false;
        }

        internal void EnableRage()
        {
            CanRage = true;
        }

        internal void MarkRaged()
        {
            HasRaged = true;
        }

        internal void AddHopeScroll()
        {
            HopeScrolls++;
        }

        internal void ConsumeHopeScroll()
        {
            HopeScrolls = Math.Max(0, HopeScrolls - 1);
        }

        internal void AddGuardianHorn()
        {
            GuardianHorns++;
        }

        internal void ArmGuardian()
        {
            GuardianHorns = Math.Max(0, GuardianHorns - 1);
            IsGuardianArmed = true;
        }

        internal void DisarmGuardian()
        {
            IsGuardianArmed = false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void TrimDevelopmentConsumables(int scrolls, int horns)
        {
            HopeScrolls = Math.Min(HopeScrolls, scrolls);
            if (horns == 0) IsGuardianArmed = false;
            GuardianHorns = Math.Min(GuardianHorns, horns - (IsGuardianArmed ? 1 : 0));
        }
#endif

        internal void EquipFlameCloak()
        {
            HasFlameCloak = true;
        }

        internal void EquipMirrorShield()
        {
            if (Id != CombatantId.Warrior || HasMirrorShield) throw new InvalidOperationException("Mirror shield unavailable.");
            ApplyModifier(new ItemModifier(ItemModifierKind.Defense, 10));
            HasMirrorShield = true;
        }

        internal void EquipAmethystAmulet()
        {
            if (Id != CombatantId.Mage || HasAmethystAmulet) throw new InvalidOperationException("Amethyst amulet unavailable.");
            HasAmethystAmulet = true;
        }

        internal CombatantState Clone()
        {
            return new CombatantState(this);
        }

        internal void CopyFrom(CombatantState source)
        {
            if (source.Configuration != Configuration)
            {
                throw new ArgumentException("A snapshot must belong to the same combatant.", nameof(source));
            }

            Stats = source.Stats;
            CurrentHealth = source.CurrentHealth;
            GuardBonus = source.GuardBonus;
            SuppressedEquipment = source.SuppressedEquipment;
            HasExcelsiorArmor = source.HasExcelsiorArmor;
            CanRage = source.CanRage;
            HasRaged = source.HasRaged;
            HopeScrolls = source.HopeScrolls;
            LootPotions = source.LootPotions;
            LootElixirs = source.LootElixirs;
            GuardianHorns = source.GuardianHorns;
            IsGuardianArmed = source.IsGuardianArmed;
            HasFlameCloak = source.HasFlameCloak;
            HasMirrorShield = source.HasMirrorShield;
            HasAmethystAmulet = source.HasAmethystAmulet;
            HasIceBlast = source.HasIceBlast;
            HasForbiddenGuillotine = source.HasForbiddenGuillotine;
            HasArcaneLightning = source.HasArcaneLightning;
            HasSecretRiposte = source.HasSecretRiposte;
            FlameCloakDamage = source.FlameCloakDamage;
            CriticalChancePercent = source.CriticalChancePercent;
        }

        private static int Bounded(long value, int minimum)
        {
            return (int)Math.Min(int.MaxValue, Math.Max(minimum, value));
        }
    }
}

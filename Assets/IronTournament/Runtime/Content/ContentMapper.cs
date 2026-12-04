using System;
using System.Collections.Generic;
using IronTournament.Core;

namespace IronTournament.Content
{
    public static class ContentMapper
    {
        public static CombatantConfiguration BuildCombatant(CombatantDefinition definition, bool story = false)
        {
            EnsureValid(ContentValidator.Validate(definition));
            return MapCombatant(definition, story);
        }

        public static EncounterConfiguration BuildEncounter(EncounterDefinition definition, bool story = false)
        {
            EnsureValid(ContentValidator.Validate(definition));
            return MapEncounter(definition, story: story);
        }

        public static CampaignConfiguration BuildCampaign(CampaignDefinition definition)
        {
            EnsureValid(ContentValidator.Validate(definition));
            return MapCampaign(definition);
        }

        public static bool TryBuildCampaign(
            CampaignDefinition definition,
            out CampaignConfiguration configuration,
            out ContentValidationReport report)
        {
            report = ContentValidator.Validate(definition);
            if (!report.IsValid)
            {
                configuration = null;
                return false;
            }

            configuration = MapCampaign(definition);
            return true;
        }

        private static CampaignConfiguration MapCampaign(CampaignDefinition definition)
        {
            var encounters = new List<EncounterConfiguration>(definition.OrderedEncounters.Count);
            foreach (var encounter in definition.OrderedEncounters)
            {
                encounters.Add(MapEncounter(encounter, enemyDropsOnly: true));
            }

            return new CampaignConfiguration(encounters, definition.FinalPhase == null ? null : MapCombatant(definition.FinalPhase));
        }

        private static EncounterConfiguration MapEncounter(EncounterDefinition definition, bool enemyDropsOnly = false, bool story = false)
        {
            var drops = new List<ItemConfiguration>(definition.DropPool.Count);
            foreach (var drop in definition.DropPool)
            {
                var item = MapItem(drop);
                if (!enemyDropsOnly || item.IsEnemyDrop) drops.Add(item);
            }

            return new EncounterConfiguration(
                MapCombatant(definition.Opponent, story),
                definition.EnemyStatVariancePercent,
                drops);
        }

        private static CombatantConfiguration MapCombatant(CombatantDefinition definition, bool story = false)
        {
            var abilities = new List<AbilityConfiguration>(definition.Abilities.Count);
            foreach (var ability in definition.Abilities)
            {
                abilities.Add(MapAbility(ability));
            }

            var stats = definition.BaseStats;
            var attack = story ? definition.Id switch
            {
                CombatantId.Warrior => 28,
                CombatantId.Knight => 29,
                _ => stats.Attack
            } : stats.Attack;
            return new CombatantConfiguration(
                definition.Id,
                definition.Side,
                definition.DisplayName.Trim(),
                new CombatantStats(stats.MaximumHealth, attack, stats.Defense),
                abilities);
        }

        private static AbilityConfiguration MapAbility(AbilityDefinition definition)
        {
            return new AbilityConfiguration(
                definition.Id,
                definition.DisplayName.Trim(),
                definition.Target,
                definition.ConsumesTurn);
        }

        private static ItemConfiguration MapItem(ItemDefinition definition)
        {
            var modifiers = new List<ItemModifier>(definition.Modifiers.Count);
            foreach (var modifier in definition.Modifiers)
            {
                modifiers.Add(new ItemModifier(modifier.Kind, modifier.Amount));
            }

            return new ItemConfiguration(
                definition.Id,
                definition.DisplayName.Trim(),
                definition.DropWeight,
                modifiers);
        }

        private static void EnsureValid(ContentValidationReport report)
        {
            if (!report.IsValid)
            {
                throw new ContentValidationException(report);
            }
        }
    }
}

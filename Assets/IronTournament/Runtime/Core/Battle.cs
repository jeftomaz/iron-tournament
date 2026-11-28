using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IronTournament.Core
{
    public sealed class Battle : IBattle
    {
        public const int GuardDamage = 4;

        private readonly IRandomSource random;
        private readonly int storyFuryPercent;
        private readonly int storyPoisonDamage;
        private readonly BattleState encounterStart;
        private BattleState turnStart;

        public Battle(BattleState state, IRandomSource random, int storyFuryPercent = 0, int storyPoisonDamage = 0)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (state.Phase != BattlePhase.PlayerTurn)
            {
                throw new ArgumentException("The battle must start on the player turn.", nameof(state));
            }

            if (storyFuryPercent != 0 && storyFuryPercent != 10 && storyFuryPercent != 20 && storyFuryPercent != 30)
                throw new ArgumentOutOfRangeException(nameof(storyFuryPercent));
            if (storyPoisonDamage != 0 && storyPoisonDamage != 5) throw new ArgumentOutOfRangeException(nameof(storyPoisonDamage));

            State = state;
            this.random = random;
            this.storyFuryPercent = storyFuryPercent;
            this.storyPoisonDamage = storyPoisonDamage;
            encounterStart = state.Clone();
        }

        public BattleState State { get; }

        public IReadOnlyList<AbilityId> AvailableActions => ComputeAvailableActions();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool hasDevelopmentLoadout, developmentScroll, developmentHorn;
        private int originalScrolls, originalHorns;

        public void SetDevelopmentLoadout(int healthPercent, bool scroll, bool horn)
        {
            if (hasDevelopmentLoadout) return;
            if (State.Round != 1 || State.Phase != BattlePhase.PlayerTurn || turnStart != null)
                throw new InvalidOperationException("The test loadout must be set before the first action.");
            hasDevelopmentLoadout = true;
            developmentScroll = scroll;
            developmentHorn = horn;
            var hero = State.Hero;
            originalScrolls = hero.HopeScrolls;
            originalHorns = hero.GuardianHorns + (hero.IsGuardianArmed ? 1 : 0);
            hero.Heal(int.MaxValue);
            hero.TakeDamage(hero.CurrentHealth - Math.Max(1, hero.HealthAtPercent(Math.Max(1, Math.Min(100, healthPercent)))));
            if (scroll) hero.AddHopeScroll();
            if (horn) hero.AddGuardianHorn();
            encounterStart.RestoreFrom(State);
        }

        public void ClearDevelopmentConsumables()
        {
            if (!hasDevelopmentLoadout) return;
            State.Hero.TrimDevelopmentConsumables(originalScrolls, originalHorns);
        }
#endif

        public ActionResult Submit(AbilityId action)
        {
            if (State.IsOver)
            {
                return ActionResult.Rejected(ActionRejection.BattleOver);
            }

            if (!ComputeAvailableActions().Contains(action))
            {
                return ActionResult.Rejected(ActionRejection.UnavailableAction);
            }

            var events = new List<BattleEvent>();
            if (action == AbilityId.RevertTurn || action == AbilityId.RevertBattle)
            {
                Revert(action, events);
            }
            else
            {
                turnStart = State.Clone();
                PlayRound(action, events);
            }

            return ActionResult.Accepted(events);
        }

        private ReadOnlyCollection<AbilityId> ComputeAvailableActions()
        {
            var actions = new List<AbilityId>();
            if (!State.IsOver && FuryRules.IsHeroReady(State.Hero))
            {
                actions.Add(AbilityId.Fury);
            }
            else if (!State.IsOver)
            {
                var abilities = State.Hero.Configuration.Abilities;
                for (var index = 0; index < abilities.Count; index++)
                {
                    if (IsAvailable(abilities[index].Id))
                    {
                        actions.Add(abilities[index].Id);
                    }
                }
                if (State.StoryAbilityCooldown == 0)
                {
                    if (State.Hero.HasIceBlast) actions.Add(AbilityId.IceBlast);
                    if (State.Hero.HasForbiddenGuillotine) actions.Add(AbilityId.ForbiddenGuillotine);
                }
                if (State.AdvancedAbilityCooldown == 0 && State.Hero.HasArcaneLightning)
                    actions.Add(AbilityId.ArcaneLightning);
                if (State.AdvancedAbilityCooldown == 0 && State.Hero.HasSecretRiposte)
                    actions.Add(AbilityId.SecretRiposte);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (developmentScroll && !State.Hero.HasAbility(AbilityId.UseHopeScroll) && IsAvailable(AbilityId.UseHopeScroll))
                    actions.Add(AbilityId.UseHopeScroll);
                if (developmentHorn && !State.Hero.HasAbility(AbilityId.ArmGuardian) && IsAvailable(AbilityId.ArmGuardian))
                    actions.Add(AbilityId.ArmGuardian);
#endif
            }

            return new ReadOnlyCollection<AbilityId>(actions);
        }

        private bool IsAvailable(AbilityId ability)
        {
            var hero = State.Hero;
            var allowed = hero.HasAbility(ability);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            allowed |= (ability == AbilityId.UseHopeScroll && developmentScroll) ||
                (ability == AbilityId.ArmGuardian && developmentHorn);
#endif
            if (!allowed)
            {
                return false;
            }

            switch (ability)
            {
                case AbilityId.BasicAttack:
                case AbilityId.Guard:
                    return true;
                case AbilityId.RevertTurn:
                case AbilityId.RevertBattle:
                    return State.RevertCharges > 0 && turnStart != null;
                case AbilityId.UseHopeScroll:
                    return hero.HopeScrolls > 0 && hero.IsHealthAtOrBelow(ItemRules.HopeScrollThresholdPercent);
                case AbilityId.ArmGuardian:
                    return hero.GuardianHorns > 0 && !hero.IsGuardianArmed;
                default:
                    return false;
            }
        }

        private void Revert(AbilityId action, List<BattleEvent> events)
        {
            events.Add(new AbilityUsedEvent(State.Hero.Id, action));
            State.RestoreFrom(action == AbilityId.RevertTurn ? turnStart : encounterStart);
            State.ConsumeRevertCharge();
            turnStart = null;
        }

        private void PlayRound(AbilityId action, List<BattleEvent> events)
        {
            var hero = State.Hero;
            var opponent = State.Opponent;
            events.Add(new AbilityUsedEvent(hero.Id, action));
            State.AdvanceStoryAbilityCooldown();
            ResolveHeroAction(action, events);
            ApplyBurn(events);
            if (opponent.IsDefeated)
            {
                Finish(BattlePhase.Victory, events);
                return;
            }

            if (State.OpponentStunned) State.ClearOpponentStun();
            else ResolveOpponentTurn(events);
            if (hero.IsDefeated)
            {
                Finish(BattlePhase.Defeat, events);
                return;
            }

            ApplyBurn(events);
            if (opponent.IsDefeated)
            {
                Finish(BattlePhase.Victory, events);
                return;
            }

            hero.LowerGuard();
            State.AdvanceRound();
        }

        private void ResolveHeroAction(AbilityId action, List<BattleEvent> events)
        {
            var hero = State.Hero;
            switch (action)
            {
                case AbilityId.BasicAttack:
                    var outcome = AttackRules.Resolve(hero, State.Opponent, false, random);
                    Damage(hero, State.Opponent, DamageKind.Attack, outcome.Damage, outcome.IsCritical, outcome.IsPiercing, events);
                    break;
                case AbilityId.IceBlast:
                case AbilityId.ForbiddenGuillotine:
                    var special = AttackRules.ResolveStoryAbility(hero, State.Opponent, action == AbilityId.IceBlast ? 80 : 50,
                        action == AbilityId.ForbiddenGuillotine, random);
                    Damage(hero, State.Opponent, DamageKind.Attack, special.Damage, special.IsCritical, special.IsPiercing, events);
                    State.StartStoryAbilityCooldown();
                    if (action == AbilityId.IceBlast) State.WeakenOpponent();
                    break;
                case AbilityId.Guard:
                    hero.RaiseGuard(GuardBonus(hero.Stats.Defense));
                    if (!hero.HasMirrorShield)
                        Damage(hero, State.Opponent, DamageKind.Reflection, GuardDamage, false, false, events);
                    break;
                case AbilityId.ArcaneLightning:
                    var lightning = AttackRules.ResolveStoryAbility(hero, State.Opponent, 90, false, random);
                    Damage(hero, State.Opponent, DamageKind.Attack, lightning.Damage, lightning.IsCritical, lightning.IsPiercing, events);
                    State.StunOpponent(); State.StartAdvancedAbilityCooldown(3);
                    break;
                case AbilityId.SecretRiposte:
                    State.PrepareRiposte(); State.StartAdvancedAbilityCooldown(4);
                    break;
                case AbilityId.UseHopeScroll:
                    hero.ConsumeHopeScroll();
                    Heal(hero, hero.HealthAtPercent(ItemRules.HopeScrollHealPercent), events);
                    break;
                case AbilityId.ArmGuardian:
                    hero.ArmGuardian();
                    break;
                case AbilityId.Fury:
                    hero.MarkRaged();
                    Damage(hero, State.Opponent, DamageKind.Fury, FuryRules.Excess(State.Opponent), false, false, events);
                    break;
            }
        }

        private void ResolveOpponentTurn(List<BattleEvent> events)
        {
            var opponent = State.Opponent;
            var hero = State.Hero;
            if (FuryRules.IsTriggered(opponent))
            {
                events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.Fury));
                opponent.MarkRaged();
                StrikeHero(DamageKind.Fury, FuryRules.Excess(hero), false, false, events);
                return;
            }

            var furious = storyFuryPercent > 0 && (long)opponent.CurrentHealth * 100 < (long)opponent.Stats.MaximumHealth * 30;
            var bonus = furious ? (int)((long)hero.CurrentHealth * storyFuryPercent / 100) : 0;
            if (furious) events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.Fury));
            events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.BasicAttack));
            var outcome = AttackRules.Resolve(opponent, hero, true, random, State.OpponentWeakened ? 30 : 100, bonus);
            State.ClearOpponentWeakness();
            if (State.RipostePrepared)
            {
                State.ClearRiposte(); events.Add(new RiposteTriggeredEvent(hero.Id));
                Damage(hero, opponent, DamageKind.Attack, outcome.Attack, false, true, events);
                return;
            }
            var damage = outcome.Damage;
            if (hero.HasAmethystAmulet)
                damage -= (int)((long)damage * random.Next(15, 76) / 100);
            StrikeHero(DamageKind.Attack, damage, outcome.IsCritical, outcome.IsPiercing, events);
            if (storyPoisonDamage > 0 && !hero.IsDefeated)
                StrikeHero(DamageKind.Poison, storyPoisonDamage, false, false, events);
            if (hero.HasMirrorShield && hero.GuardBonus > 0)
                Damage(hero, opponent, DamageKind.Reflection, outcome.Attack / 2, false, false, events);
        }

        private void StrikeHero(DamageKind kind, int amount, bool isCritical, bool isPiercing, List<BattleEvent> events)
        {
            var hero = State.Hero;
            if (hero.IsGuardianArmed && amount >= hero.CurrentHealth)
            {
                InterceptWithGuardian(amount, events);
                return;
            }

            Damage(State.Opponent, hero, kind, amount, isCritical, isPiercing, events);
        }

        private void InterceptWithGuardian(int preventedDamage, List<BattleEvent> events)
        {
            var hero = State.Hero;
            var opponent = State.Opponent;
            hero.DisarmGuardian();
            events.Add(new GuardianInterceptedEvent(hero.Id, preventedDamage));

            var strike = (int)Math.Min(int.MaxValue, (long)ItemRules.GuardianWarriorAttack + hero.Stats.Attack);
            Damage(hero, opponent, DamageKind.GuardianStrike, strike, false, false, events);
            if (opponent.IsDefeated)
            {
                var recovery = hero.HealthAtPercent(ItemRules.GuardianRecoveryPercent) - hero.CurrentHealth;
                if (recovery > 0)
                {
                    Heal(hero, recovery, events);
                }

                return;
            }

            var recoil = hero.CurrentHealth - 1;
            if (recoil > 0)
            {
                Damage(opponent, hero, DamageKind.GuardianRecoil, recoil, false, false, events);
            }
        }

        private void ApplyBurn(List<BattleEvent> events)
        {
            if (State.Hero.HasFlameCloak && !State.Opponent.IsDefeated)
            {
                Damage(State.Hero, State.Opponent, DamageKind.Burn, State.Hero.FlameCloakDamage, false, false, events);
            }
        }

        private static void Damage(
            CombatantState source,
            CombatantState target,
            DamageKind kind,
            int amount,
            bool isCritical,
            bool isPiercing,
            List<BattleEvent> events)
        {
            target.TakeDamage(amount);
            events.Add(new DamageDealtEvent(
                source.Id,
                target.Id,
                kind,
                amount,
                target.CurrentHealth,
                isCritical,
                isPiercing));
        }

        private static void Heal(CombatantState target, int amount, List<BattleEvent> events)
        {
            var healed = target.Heal(amount);
            events.Add(new HealthRestoredEvent(target.Id, healed, target.CurrentHealth));
        }

        // A DEF efetiva durante a próxima ação inimiga é ceil(DEF × 1,5).
        private static int GuardBonus(int defense)
        {
            return defense / 2 + defense % 2;
        }

        private void Finish(BattlePhase result, List<BattleEvent> events)
        {
            State.Hero.LowerGuard();
            State.Finish(result);
            events.Add(new BattleEndedEvent(result));
        }
    }
}

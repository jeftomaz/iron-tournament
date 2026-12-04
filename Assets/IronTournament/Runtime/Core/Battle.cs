using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IronTournament.Core
{
    public sealed class Battle : IBattle
    {
        public const int GuardDamage = 4;
        public const int KrakenHealthFloor = 5;
        private const int KrakenRecoveryPercent = 25;
        private const int GuardianStrikePercent = 45;
        private const int DeathReflectionDamagePercent = 48;

        private readonly IRandomSource random;
        private readonly bool story;
        private readonly int storyPoisonDamage;
        private readonly BattleState encounterStart;
        private readonly bool legendary;
        private BattleState turnStart;

        public Battle(BattleState state, IRandomSource random, bool story = false, int storyPoisonDamage = 0, bool legendary = false)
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

            if (storyPoisonDamage != 0 && storyPoisonDamage != 5) throw new ArgumentOutOfRangeException(nameof(storyPoisonDamage));

            State = state;
            this.random = random;
            this.story = story;
            this.storyPoisonDamage = storyPoisonDamage;
            this.legendary = legendary;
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
            return Submit(action, State.Opponent.Id);
        }

        public ActionResult Submit(AbilityId action, CombatantId target)
        {
            if (State.IsOver) return ActionResult.Rejected(ActionRejection.BattleOver);
            if (!ComputeAvailableActions().Contains(action)) return ActionResult.Rejected(ActionRejection.UnavailableAction);
            var index = 0;
            while (index < State.Opponents.Count &&
                (State.Opponents[index].Id != target || State.Opponents[index].IsDefeated)) index++;
            if (index == State.Opponents.Count) return ActionResult.Rejected(ActionRejection.UnavailableAction);

            var events = new List<BattleEvent>();
            if (action == AbilityId.RevertTurn || action == AbilityId.RevertBattle)
            {
                Revert(action, events);
            }
            else
            {
                turnStart = State.Clone();
                State.SetOpponent(index);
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

            if (!State.IsOver && State.Opponent.Id == CombatantId.CrystalKraken)
                actions.Add(AbilityId.RingBronzeBell);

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
            var target = State.OpponentIndex;
            events.Add(new AbilityUsedEvent(hero.Id, action));
            State.AdvanceStoryAbilityCooldown();
            var actionPower = State.HeroBlinded ? 50 : 100;
            var krakenAtThreshold = State.Opponent.Id == CombatantId.CrystalKraken &&
                State.Opponent.CurrentHealth == KrakenHealthFloor;
            if (krakenAtThreshold && action == AbilityId.RingBronzeBell)
            {
                State.Opponent.TakeDamage(KrakenHealthFloor);
                Finish(BattlePhase.Victory, events);
                return;
            }
            if (action != AbilityId.RingBronzeBell) ResolveHeroAction(action, actionPower, events);
            State.HeroBlinded = false;
            if (!hero.IsDefeated)
            {
                ApplyBurn(events);
                ApplyLionFire(events);
            }
            var ally = State.Ally;
            if (ally != null && !ally.IsDefeated && !hero.IsDefeated && !State.Opponent.IsDefeated)
            {
                var attack = AttackRules.Resolve(ally, State.Opponent, false, random, story: story);
                events.Add(new AbilityUsedEvent(ally.Id, AbilityId.BasicAttack));
                Damage(ally, State.Opponent, DamageKind.Attack, attack.Damage, attack.IsCritical, attack.IsPiercing, events);
            }
            var stunned = State.OpponentStunned;
            State.ClearOpponentStun();
            for (var i = 0; i < State.Opponents.Count && !hero.IsDefeated; i++)
            {
                State.SetOpponent(i);
                if (State.Opponent.IsDefeated) continue;
                if (krakenAtThreshold && i == target)
                {
                    var kraken = State.Opponent;
                    events.Add(new AbilityUsedEvent(kraken.Id, AbilityId.CrystalRoar));
                    Heal(kraken, kraken.HealthAtPercent(KrakenRecoveryPercent) - kraken.CurrentHealth, events);
                    continue;
                }
                if (!(i == target && stunned))
                {
                    ResolveOpponentTurn(events, i == target && State.OpponentWeakened, actionPower);
                    if (!hero.IsDefeated) ApplyLionFire(events);
                }
                if (!hero.IsDefeated) ApplyBurn(events);
            }
            State.ClearOpponentWeakness();
            if (!State.OpponentsDefeated && State.TryDeployAlly())
                events.Add(new AllyJoinedEvent(State.Ally.Id));

            if (hero.IsDefeated) Finish(BattlePhase.Defeat, events);
            else if (State.OpponentsDefeated) Finish(BattlePhase.Victory, events);
            else
            {
                State.SetOpponent(target);
                if (State.Opponent.IsDefeated)
                    for (var i = 0; i < State.Opponents.Count; i++)
                        if (!State.Opponents[i].IsDefeated) { State.SetOpponent(i); break; }
                hero.LowerGuard();
                State.AdvanceRound();
            }
        }

        private void ApplyLionFire(List<BattleEvent> events)
        {
            if (State.Opponent.Id == CombatantId.LionStatue && !State.Opponent.IsDefeated)
                StrikeHero(DamageKind.Burn, 3, false, false, events);
        }

        private void ResolveHeroAction(AbilityId action, int power, List<BattleEvent> events)
        {
            var hero = State.Hero;
            switch (action)
            {
                case AbilityId.BasicAttack:
                    var outcome = AttackRules.Resolve(hero, State.Opponent, false, random, heroAttackPercent: HeroAttackPower(), story: story);
                    HeroStrike(action, outcome, events, power);
                    break;
                case AbilityId.IceBlast:
                case AbilityId.ForbiddenGuillotine:
                    var special = AttackRules.ResolveStoryAbility(hero, State.Opponent, action == AbilityId.IceBlast ? 80 : 50,
                        action == AbilityId.ForbiddenGuillotine, random, HeroAttackPower(), story);
                    HeroStrike(action, special, events, power);
                    State.StartStoryAbilityCooldown();
                    if (action == AbilityId.IceBlast) State.WeakenOpponent();
                    break;
                case AbilityId.Guard:
                    hero.RaiseGuard((int)((long)GuardBonus(hero.Stats.Defense) * power / 100));
                    if (!hero.HasMirrorShield)
                        Damage(hero, State.Opponent, DamageKind.Reflection, GuardDamage * power / 100, false, false, events);
                    break;
                case AbilityId.ArcaneLightning:
                    var lightning = AttackRules.ResolveStoryAbility(hero, State.Opponent, 90, false, random, HeroAttackPower(), story);
                    HeroStrike(action, lightning, events, power);
                    State.StunOpponent(); State.StartAdvancedAbilityCooldown(3);
                    break;
                case AbilityId.SecretRiposte:
                    State.PrepareRiposte(); State.StartAdvancedAbilityCooldown(4);
                    break;
                case AbilityId.UseHopeScroll:
                    hero.ConsumeHopeScroll();
                    Heal(hero, (int)((long)hero.HealthAtPercent(ItemRules.HopeScrollHealPercent) * power / 100), events);
                    break;
                case AbilityId.ArmGuardian:
                    hero.ArmGuardian();
                    break;
                case AbilityId.Fury:
                    hero.MarkRaged();
                    Damage(hero, State.Opponent, DamageKind.Fury,
                        (int)((long)FuryRules.Excess(State.Opponent) * power / 100), false, false, events);
                    break;
            }
        }

        private void ResolveOpponentTurn(List<BattleEvent> events, bool weakened, int heroActionPower)
        {
            var opponent = State.Opponent;
            var hero = State.Hero;
            var ally = State.Ally;
            var strike = opponent.Id == CombatantId.PrimordialVampire && State.Round % 3 == 0
                ? AbilityId.LifeDrain : AbilityId.BasicAttack;
            if (ally != null && !ally.IsDefeated && random.Next(0, 2) == 0)
            {
                if (FuryRules.IsTriggered(opponent))
                {
                    events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.Fury));
                    opponent.MarkRaged();
                    Damage(opponent, ally, DamageKind.Fury, FuryRules.Excess(ally), false, false, events);
                    return;
                }

                var attackAgainstAlly = ResolveOpponentStrike(opponent, ally, strike, weakened, events);
                Damage(opponent, ally, DamageKind.Attack, attackAgainstAlly.Damage, attackAgainstAlly.IsCritical, attackAgainstAlly.IsPiercing, events);
                DrainLife(strike, opponent, attackAgainstAlly.Damage, events);
                return;
            }
            if (FuryRules.IsTriggered(opponent))
            {
                events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.Fury));
                opponent.MarkRaged();
                StrikeHero(DamageKind.Fury, FuryRules.Excess(hero), false, false, events);
                return;
            }

            if (UseFinaleAbility(events)) return;

            var outcome = ResolveOpponentStrike(opponent, hero, strike, weakened, events);
            if (State.RipostePrepared)
            {
                State.ClearRiposte(); events.Add(new RiposteTriggeredEvent(hero.Id));
                HeroStrike(AbilityId.SecretRiposte, new AttackOutcome(outcome.Attack, false, true), events, heroActionPower);
                return;
            }
            var damage = outcome.Damage;
            if (opponent.Id == CombatantId.TreasureGuardian)
                damage = (int)((long)damage * GuardianStrikePercent / 100);
            if (legendary && hero.Id == CombatantId.Warrior)
            {
                damage = Math.Max(0, damage - hero.Stats.Defense * random.Next(50, 101) / 100);
                damage -= damage * random.Next(25, 51) / 100;
            }
            if (hero.HasAmethystAmulet)
                damage -= (int)((long)damage * random.Next(15, 76) / 100);
            var before = hero.CurrentHealth;
            StrikeHero(DamageKind.Attack, damage, outcome.IsCritical, outcome.IsPiercing, events);
            DrainLife(strike, opponent, before - hero.CurrentHealth, events);
            if (storyPoisonDamage > 0 && !hero.IsDefeated)
                StrikeHero(DamageKind.Poison, storyPoisonDamage, false, false, events);
            if (hero.HasMirrorShield && hero.GuardBonus > 0)
                Damage(hero, opponent, DamageKind.Reflection, (int)((long)outcome.Attack * heroActionPower / 200), false, false, events);
        }

        private AttackOutcome ResolveOpponentStrike(CombatantState opponent, CombatantState target, AbilityId strike,
            bool weakened, List<BattleEvent> events)
        {
            var outcome = AttackRules.Resolve(opponent, target, true, random, weakened ? 30 : 100, story: story);
            var bonus = story ? FuryRules.StoryBonus(opponent) : 0;
            if (bonus > 0)
            {
                opponent.MarkRaged();
                events.Add(new AbilityUsedEvent(opponent.Id, AbilityId.Fury));
                var damage = (int)Math.Min(int.MaxValue, (long)outcome.Damage * (100 + bonus) / 100);
                outcome = new AttackOutcome(damage, outcome.IsCritical, outcome.IsPiercing, outcome.Attack);
            }
            events.Add(new AbilityUsedEvent(opponent.Id, strike));
            return outcome;
        }

        private static void DrainLife(AbilityId strike, CombatantState opponent, int damage, List<BattleEvent> events)
        {
            if (strike == AbilityId.LifeDrain && damage > 0 && !opponent.IsDefeated)
                Heal(opponent, opponent.HealthAtPercent(15), events);
        }

        private int HeroAttackPower() => !legendary ? 100 : State.Hero.Id == CombatantId.Mage
            ? random.Next(125, 151) : random.Next(150, 201);

        private void HeroStrike(AbilityId action, AttackOutcome outcome, List<BattleEvent> events, int power = 100)
        {
            var hero = State.Hero;
            var opponent = State.Opponent;
            var damage = (long)outcome.Damage;
            damage = damage * State.HeroAttackPercent * power / 10000;
            State.HeroAttackPercent = 100;
            damage -= damage * State.BlockPercent / 100;
            State.BlockPercent = 0;
            Damage(hero, opponent, DamageKind.Attack, (int)Math.Min(damage, int.MaxValue), outcome.IsCritical, outcome.IsPiercing, events);
            if (State.ReflectPercent != 0)
            {
                StrikeHero(DamageKind.Reflection, (int)Math.Min(damage * State.ReflectPercent / 100, int.MaxValue), false, false, events);
                State.ReflectPercent = 0;
            }
            if (opponent.Id == CombatantId.DemonKingFinal && damage > 0)
            {
                State.ReceivedAbilities.TryGetValue(action, out var count);
                if (count < 2) State.ReceivedAbilities[action] = count + 1;
                if (count == 1) State.ReflectedReady.Add(action, State.Round);
            }
        }

        private bool UseFinaleAbility(List<BattleEvent> events)
        {
            var opponent = State.Opponent;
            var hero = State.Hero;
            var round = State.Round;
            var ability = AbilityId.None;
            var cooldown = 0;
            var reflected = AbilityId.None;
            var earliest = int.MaxValue;
            if (round >= State.SpecialReady)
            {
                switch (opponent.Id)
                {
                    case CombatantId.CrystalKraken when (long)opponent.CurrentHealth * 2 < opponent.Stats.MaximumHealth:
                        ability = AbilityId.AncientFlash; cooldown = 3;
                        State.HeroBlinded = true;
                        break;
                    case CombatantId.LambStatue:
                        ability = AbilityId.StatueBarrier; cooldown = 3;
                        State.BlockPercent = random.Next(75, 101);
                        break;
                    case CombatantId.EagleStatue:
                        ability = AbilityId.EagleScream; cooldown = 2;
                        State.HeroAttackPercent = random.Next(15, 51);
                        break;
                    case CombatantId.DemonKing when story:
                        ability = AbilityId.DemonicSpear; cooldown = 3;
                        break;
                    case CombatantId.DemonKingFinal:
                        foreach (var move in State.ReflectedReady)
                            if (move.Value <= round && move.Value < earliest)
                            {
                                reflected = move.Key;
                                earliest = move.Value;
                            }
                        if (reflected != AbilityId.None) ability = AbilityId.DeathReflection;
                        break;
                }
            }
            if (ability == AbilityId.None && opponent.Id == CombatantId.DemonKing && story &&
                round >= State.MirrorReady)
            {
                ability = AbilityId.MalignantMirror;
                State.MirrorReady = round + 3;
                State.ReflectPercent = random.Next(30, 51);
            }
            if (ability == AbilityId.None) return false;
            if (cooldown > 0) State.SpecialReady = round + cooldown;
            events.Add(new AbilityUsedEvent(opponent.Id, ability));
            if (ability == AbilityId.DemonicSpear)
                StrikeHero(DamageKind.Attack, 30, false, true, events);
            if (ability == AbilityId.DeathReflection)
            {
                var reflectionCooldown = reflected switch
                {
                    AbilityId.ArcaneLightning => 4, AbilityId.SecretRiposte => 5,
                    AbilityId.IceBlast or AbilityId.ForbiddenGuillotine => 2, _ => 1
                };
                State.ReflectedReady[reflected] = round + reflectionCooldown;
                var penetration = reflected switch
                {
                    AbilityId.ArcaneLightning => 90, AbilityId.IceBlast => 80,
                    AbilityId.ForbiddenGuillotine => 50, AbilityId.SecretRiposte => 100,
                    _ => hero.Id == CombatantId.Mage ? 100 : 0
                };
                var damage = story ? AttackRules.StoryDamage(opponent.Stats.Attack, hero.Defense, penetration)
                    : Math.Max(0, opponent.Stats.Attack - (int)((long)hero.Defense * (100 - penetration) / 100));
                var reflectedDamage = (int)((long)damage * DeathReflectionDamagePercent / 100);
                StrikeHero(DamageKind.Attack, reflectedDamage, false, penetration > 0, events);
                if (reflected == AbilityId.IceBlast) State.HeroAttackPercent = 30;
            }
            return true;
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
                Damage(State.Hero, State.Opponent, DamageKind.Burn, State.Hero.FlameCloakDamage * (legendary ? 2 : 1), false, false, events);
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
            if (target.Id == CombatantId.CrystalKraken)
                amount = Math.Min(amount, Math.Max(0, target.CurrentHealth - KrakenHealthFloor));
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

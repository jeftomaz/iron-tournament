using System;
using System.Collections.Generic;
using System.Linq;

namespace IronTournament.Core
{
    public enum BattlePhase
    {
        None,
        PlayerTurn,
        Victory,
        Defeat
    }

    public sealed class BattleState
    {
        public const int RevertChargesPerEncounter = 1;

        private readonly CombatantState[] opponents;
        private int opponentIndex;
        private readonly CombatantState reinforcement;
        private bool allyJoined;
        private CombatantState[] legion = Array.Empty<CombatantState>();
        public IReadOnlyList<CombatantState> Legion => Array.AsReadOnly(legion);
        public bool KingConfrontation { get; internal set; }
        internal int KingTargetIndex;
        internal bool LegionVampireHealed;

        internal void JoinLegion(CombatantState[] allies)
        {
            legion = allies.Select(ally => ally.Clone()).ToArray();
        }
        public CombatantState Ally => allyJoined ? reinforcement : null;

        internal bool TryDeployAlly()
        {
            if (reinforcement == null || allyJoined || Hero.IsDefeated ||
                (long)Hero.CurrentHealth * 2 >= Hero.Stats.MaximumHealth) return false;
            allyJoined = true;
            return true;
        }

        public BattleState(CombatantState hero, CombatantState opponent) : this(hero, new[] { opponent }) { }

        internal BattleState(CombatantState hero, CombatantState opponent, CombatantState reinforcement, bool allyJoined)
            : this(hero, new[] { opponent })
        {
            if (reinforcement == null || reinforcement.Id == hero.Id || reinforcement.Id == opponent.Id)
                throw new ArgumentException("Invalid ally.", nameof(reinforcement));
            this.reinforcement = reinforcement;
            this.allyJoined = allyJoined;
        }

        internal BattleState(CombatantState hero, CombatantState[] opponents)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (hero.Side != CombatantSide.Player) throw new ArgumentException("The hero must be a player.", nameof(hero));
            if (opponents.Length == 0 || opponents.Any(opponent => opponent == null ||
                opponent.Side != CombatantSide.Enemy || opponent.Id == hero.Id) ||
                opponents.Select(opponent => opponent.Id).Distinct().Count() != opponents.Length)
                throw new ArgumentException("Invalid opponents.", nameof(opponents));

            Hero = hero;
            this.opponents = (CombatantState[])opponents.Clone();
            Opponents = Array.AsReadOnly(this.opponents);
            Phase = BattlePhase.PlayerTurn;
            Round = 1;
            RevertCharges = hero.HasAbility(AbilityId.RevertTurn) || hero.HasAbility(AbilityId.RevertBattle)
                ? RevertChargesPerEncounter
                : 0;
        }

        private BattleState(BattleState source)
        {
            Hero = source.Hero.Clone();
            reinforcement = source.reinforcement?.Clone();
            allyJoined = source.allyJoined;
            opponents = source.opponents.Select(opponent => opponent.Clone()).ToArray();
            Opponents = Array.AsReadOnly(opponents);
            opponentIndex = source.opponentIndex;
            RestoreOpponentAbilities(source);
            Phase = source.Phase;
            Round = source.Round;
            RevertCharges = source.RevertCharges;
            StoryAbilityCooldown = source.StoryAbilityCooldown;
            AdvancedAbilityCooldown = source.AdvancedAbilityCooldown;
            OpponentStunned = source.OpponentStunned;
            RipostePrepared = source.RipostePrepared;
            OpponentWeakened = source.OpponentWeakened;
        }

        public CombatantState Hero { get; }

        public CombatantState Opponent => opponents[opponentIndex];
        public IReadOnlyList<CombatantState> Opponents { get; }
        internal bool OpponentsDefeated => Array.TrueForAll(opponents, opponent => opponent.IsDefeated);
        internal void SetOpponent(int index) => opponentIndex = index;
        internal int OpponentIndex => opponentIndex;

        public bool HeroBlinded { get; internal set; }

        internal bool KingDrainedLife;
        internal int RestrictionExpires, EruptionDamage, EruptionTicks, NecromancerRotation, SerpentPoisonTicks;
        internal int EruptionReady, SoulDrainReady, NecromancerBarrierReady;
        internal bool HeroSpecialsLocked;
        internal int SpecialReady, MirrorReady, BlockPercent, ReflectPercent, HeroAttackPercent = 100;
        internal readonly Dictionary<AbilityId, int> ReceivedAbilities = new();
        internal readonly Dictionary<AbilityId, int> ReflectedReady = new();

        private void RestoreOpponentAbilities(BattleState source)
        {
            HeroBlinded = source.HeroBlinded;
            KingConfrontation = source.KingConfrontation;
            KingTargetIndex = source.KingTargetIndex;
            LegionVampireHealed = source.LegionVampireHealed;
            JoinLegion(source.legion);
            KingDrainedLife = source.KingDrainedLife;
            RestrictionExpires = source.RestrictionExpires;
            EruptionDamage = source.EruptionDamage;
            EruptionTicks = source.EruptionTicks;
            NecromancerRotation = source.NecromancerRotation;
            SerpentPoisonTicks = source.SerpentPoisonTicks;
            EruptionReady = source.EruptionReady;
            SoulDrainReady = source.SoulDrainReady;
            NecromancerBarrierReady = source.NecromancerBarrierReady;
            HeroSpecialsLocked = source.HeroSpecialsLocked;
            SpecialReady = source.SpecialReady;
            MirrorReady = source.MirrorReady;
            BlockPercent = source.BlockPercent;
            ReflectPercent = source.ReflectPercent;
            HeroAttackPercent = source.HeroAttackPercent;
            ReceivedAbilities.Clear();
            foreach (var entry in source.ReceivedAbilities) ReceivedAbilities.Add(entry.Key, entry.Value);
            ReflectedReady.Clear();
            foreach (var entry in source.ReflectedReady) ReflectedReady.Add(entry.Key, entry.Value);
        }

        public BattlePhase Phase { get; private set; }

        public int Round { get; private set; }

        public int RevertCharges { get; private set; }

        public int StoryAbilityCooldown { get; private set; }
        public int AdvancedAbilityCooldown { get; private set; }
        public bool OpponentStunned { get; private set; }
        public bool RipostePrepared { get; private set; }
        public bool OpponentWeakened { get; private set; }
        internal void StartStoryAbilityCooldown(int turns) => StoryAbilityCooldown = turns;
        internal void AdvanceStoryAbilityCooldown()
        {
            StoryAbilityCooldown = Math.Max(0, StoryAbilityCooldown - 1);
            AdvancedAbilityCooldown = Math.Max(0, AdvancedAbilityCooldown - 1);
        }
        internal void StartAdvancedAbilityCooldown(int turns) => AdvancedAbilityCooldown = turns;
        internal void StunOpponent() => OpponentStunned = true;
        internal void ClearOpponentStun() => OpponentStunned = false;
        internal void PrepareRiposte() => RipostePrepared = true;
        internal void ClearRiposte() => RipostePrepared = false;
        internal void WeakenOpponent() => OpponentWeakened = true;
        internal void ClearOpponentWeakness() => OpponentWeakened = false;

        public bool IsOver => Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat;

        internal void AdvanceRound()
        {
            Round++;
        }

        internal void Finish(BattlePhase result)
        {
            Phase = result;
        }

        internal BattleState Clone()
        {
            return new BattleState(this);
        }

        internal void RestoreFrom(BattleState snapshot)
        {
            Hero.CopyFrom(snapshot.Hero);
            if (reinforcement != null) reinforcement.CopyFrom(snapshot.reinforcement);
            allyJoined = snapshot.allyJoined;
            for (var i = 0; i < opponents.Length; i++) opponents[i].CopyFrom(snapshot.opponents[i]);
            opponentIndex = snapshot.opponentIndex;
            RestoreOpponentAbilities(snapshot);
            Phase = snapshot.Phase;
            Round = snapshot.Round;
            StoryAbilityCooldown = snapshot.StoryAbilityCooldown;
            AdvancedAbilityCooldown = snapshot.AdvancedAbilityCooldown;
            OpponentStunned = snapshot.OpponentStunned;
            RipostePrepared = snapshot.RipostePrepared;
            OpponentWeakened = snapshot.OpponentWeakened;
        }

        internal void ConsumeRevertCharge()
        {
            RevertCharges = Math.Max(0, RevertCharges - 1);
        }
    }
}

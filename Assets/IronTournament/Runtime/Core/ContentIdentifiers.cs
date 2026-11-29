namespace IronTournament.Core
{
    public enum CombatantId
    {
        None,
        Warrior,
        Mage,
        Goblin,
        Skeleton,
        Knight,
        Werewolf,
        Vampire,
        Necromancer,
        DemonKing,
        GreaterSpecter,
        Serpentarium,
        HumanDevourer,
        TreasureGuardian,
        PassageSkeletonFront, PassageSkeletonDiagonal, PassageSkeletonSide, MortalProjection,
        LionStatue, LambStatue, EagleStatue, DemonKingFinal
    }

    public enum CombatantSide
    {
        None,
        Player,
        Enemy
    }

    public enum AbilityId
    {
        None,
        BasicAttack,
        Guard,
        RevertTurn,
        RevertBattle,
        UseHopeScroll,
        ArmGuardian,
        Fury,
        IceBlast,
        ForbiddenGuillotine,
        ArcaneLightning,
        SecretRiposte,
        StatueBarrier, EagleScream, DemonicSpear, MalignantMirror, DeathReflection
    }

    public enum AbilityTarget
    {
        None,
        Self,
        Opponent
    }

    public enum ItemId
    {
        None,
        HopeScroll,
        FlameCloak,
        BrotherhoodHorn,
        HealingPotion,
        AttackGem,
        DefenseRune,
        PowerCrystal,
        LifeElixir,
        DivineDefense,
        MirrorShield,
        AmethystAmulet
    }

    public enum ItemModifierKind
    {
        None,
        MaximumHealth,
        Attack,
        Defense
    }
}

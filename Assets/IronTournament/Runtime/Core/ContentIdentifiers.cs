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
        LionStatue, LambStatue, EagleStatue, DemonKingFinal,
        LesserSpecter, BoneAmalgamation, SpectralArmor, StoneColossus, LupineBeast, PrimordialVampire, CrystalKraken, LakeLady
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
        StatueBarrier, EagleScream, DemonicSpear, MalignantMirror, DeathReflection, LifeDrain, RingBronzeBell, CrystalRoar, AncientFlash, VitalAbsorption, CallLegion, RoyalRestriction, NecromanticEruption, SoulDrain, BarrierOfTheDead,
        UseHealingPotion, UseLifeElixir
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
        AmethystAmulet, ChaosSword, LegendaryGear
    }

    public enum ItemModifierKind
    {
        None,
        MaximumHealth,
        Attack,
        Defense
    }
}

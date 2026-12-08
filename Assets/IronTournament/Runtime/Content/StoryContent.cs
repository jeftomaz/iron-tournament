using System;
using IronTournament.Core;
using UnityEngine;

namespace IronTournament.Content
{
    [Serializable]
    public sealed class StoryLine { public string speaker; [TextArea] public string text; }
    [Serializable]
    public sealed class StoryDialogue { public string id; public StoryLine[] lines; }
    [Serializable]
    public sealed class GuardianQuestion { public string prompt; public string[] answers; }
    [Serializable]
    public sealed class StoryBestiaryEntry { public string id; public string title; public string text; }
    [Serializable]
    public sealed class StoryCreditLink { public string label; public string url; }
    [Serializable]
    public sealed class StoryCredit { public string role; public string description; public string attribution; public StoryCreditLink[] links; }
    [Serializable]
    public sealed class StoryScript { public StoryDialogue[] dialogues; public GuardianQuestion[] guardianQuestions; public string[] houses; public string[] bedrooms; public string[] graves; public string skeletonLetter; public string prisonerLetter; public string missionLetter; public string legionDiary; public string warriorDiary; public string vampireDiary; public string joanaLetter; public StoryBestiaryEntry[] secondBestiary; public string kingDiary; public StoryCredit[] credits; }

    [Serializable]
    public sealed class CombatantArt
    {
        public CombatantId id;
        public CombatantArtVariant equipment;
        public Sprite[] idle;
        public Sprite[] combat;
        public Sprite[] attack;
        public Sprite[] hurt;
        public Sprite[] down;
        public Sprite[] defend;
        public Sprite[] falling;
    }

    public enum CombatantArtVariant { Standard, WeaponOrCloak, MirrorShield, WeaponAndShield, FinalPhase, Legendary }

    [CreateAssetMenu(menuName = "Iron Tournament/Story proof")]
    public sealed class StoryContent : ScriptableObject
    {
        public CombatantDefinition warrior;
        public CombatantDefinition mage;
        public EncounterDefinition goblin;
        public Sprite opening;
        public Sprite campaignTitle;
        public Sprite[] warriorCloseUps;
        public Sprite[] mageCloseUps;
        public Sprite goblinCloseUp, childCloseUp, skeletonCloseUp, knightCloseUp, lakeLadyCloseUp, forestCloseUp;
        public Sprite letterOpened;
        public Sprite goblinCombat, skeletonCombat, knightCombat, werewolfCombat, vampireCombat;
        public Sprite serpentCombat, devourerCombat, devourerVenomCombat, guardianCombat;
        public Sprite[] graveObjects;
        public Sprite bridgeFar;
        public Sprite cageInterior;
        public EncounterDefinition skeleton;
        public EncounterDefinition knight;
        public EncounterDefinition werewolf;
        public Sprite bridge;
        public Sprite[] cages;
        public Sprite bridgeLetterAmulet, bridgeCrow, bridgeShield;
        public Sprite redKeyArt, purpleKeyArt, ebonyKeyArt;
        public Sprite brotherhoodHorn, mysteriousScroll, iceBlastScroll, guillotinePage, guardianMask, destinyCrystal, legionFragment;
        public Sprite foodPortion, chaosSword, flameCloak;
        public Sprite courtyard;
        public Sprite courtyardEntrance;
        public Sprite courtyardStatue;
        public Sprite courtyardBattle;
        public Sprite anteroom;
        public Sprite anteroomEntrance, anteroomInside, anteroomStatue, anteroomOpenedDoor;
        public Sprite hall;
        public Sprite hallCreatures, hallCeiling, hallExit;
        public Sprite hallCreature, hallRemains, hallChainedRemains;
        public Sprite cauldrons;
        public Sprite[] cauldronContents;
        public Sprite cauldronWithStake;
        public Sprite knightPose;
        public Sprite werewolfPose;
        public Sprite werewolfDead;
        public Sprite lakeNight;
        public Sprite lakeMorning;
        public Sprite lakeLady;
        public Sprite ruinsPath;
        public Sprite ruinsBones;
        public Sprite ruinsClearing;
        public Sprite ruinsCombat;
        public Sprite ruinsStairs;
        public Sprite ruinsCave;
        public Sprite ruinsSpiral, ruinsSpiralDepths, ruinsStoneLeft, ruinsStoneRight;
        public CombatantDefinition greaterSpecter;
        public Sprite wanderingGhost;
        public Sprite wanderingGhostFacingHero;
        public Sprite primordialBat, specterShock;
        public Sprite mediumSpecterCloseUp, greaterSpecterCloseUp;
        public Sprite devourerCloseUp, devourerAcidCloseUp;
        public Sprite[] catacombsScenes;
        public Sprite[] crackItems;
        public Sprite crackSkeleton;
        public Sprite[] mazeScenes;
        public CombatantDefinition serpentarium;
        public Sprite[] serpentScenes;
        public Sprite[] prisonScenes;
        public Sprite openCellGate, ripostePage, lightningScroll;
        public CombatantDefinition humanDevourer;
        public Sprite[] treasureScenes;
        public Sprite reunionChamber;
        public Sprite[] ripostePoses;
        public Sprite guillotinePose;
        public CombatantDefinition treasureGuardian;
        public CombatantDefinition vampireStory;
        public Sprite[] libraryScenes;
        public Sprite towerArch, towerWall, towerPortalHand;
        public Sprite towerLionStatue, towerLambStatue, towerEagleStatue;
        public Sprite passageFrontal, passageArena, passageSkeletonsCombat, passageCombat, necromancerCombat, projectionCloseUp, projectionLeftHand, projectionRightHand;
        public Sprite sacrificeLightBeam, unionGemArt, necromancerCaptureEnergy, necromancerProjection, necromancerSoulDrain;
        public Sprite projectionLeftAttack, projectionRightAttack, projectionLeftHurt, projectionRightHurt;
        public Sprite prisonerWarrior, prisonerMage, capturedLady, capturedVampire, capturedSpecter, fallenKing, demonWarriorFinal, demonMageFinal;
        public Sprite legionAmulet, warriorCrownActivation, mageCrownActivation;
        public Sprite[] melodyFragments;
        public Sprite statuesCombat, kingCombat, kingFinalCombat;
        public Sprite deathDenAnteroom, deathDenCorridor, deathDenWhole, deathDenCracked, deathDenDimension;
        public Sprite hoodedStatue, finalFlask, deathDenFire, deathDenSoul, deathDenMark, deathDenRock;
        public Sprite lionCloseUp, lambCloseUp, eagleCloseUp, kingCloseUp, kingFinalCloseUp;
        public Sprite passageSkeletonFront, passageSkeletonSide;
        public Sprite towerStar, towerVertical, towerHorizontal, towerDiagonal, towerEagle, towerLamb, towerLion;
        public Sprite secondGoblinArena, secondSkeletonArena, lesserSpecterArena, boneAmalgamationArena;
        public Sprite spectralArmorArena, stoneColossusArena, lupineBeastArena, primordialVampireArena;
        public CombatantDefinition lesserSpecter, boneAmalgamation, spectralArmor, stoneColossus, lupineBeast, primordialVampire;
        public CombatantDefinition crystalKraken;
        public CombatantArt krakenTentacles;
        public Sprite[] krakenWeakened, krakenRegenerating;
        public Sprite shadowEntrance, shadowTunnel, shadowShard, shadowCave, shadowHex, shadowCollapse, shadowCrystalCloseUp;
        public Sprite shadowSquirrel, bronzeBell, crystalDark, crystalBright, crystalResonance, crystalWater, crystalBridge;
        public Sprite[] crystalNotes;
        public Sprite village;
        public Sprite distantVillage;
        public Sprite forestPath;
        public Sprite swamp;
        public Sprite coldForest;
        public Sprite coldClearing;
        public Sprite skeletonHand;
        public Sprite coffin;
        public Sprite mountain;
        public Sprite grave;
        public Sprite[] houses;
        public Sprite[] bedrooms;
        public Sprite child;
        public Sprite childSaved;
        public Sprite villageEmbrace, lesserSpecterCloseUp;
        public Sprite childHurt;
        public Sprite childDead;
        public Sprite goblinDead;
        public Sprite skeletonGraveyard;
        public Sprite skeletonDead;
        public Sprite[] warriorPoses;
        public Sprite[] magePoses;
        public Sprite[] goblinPoses;
        public Sprite skeletonPose;
        public CombatantArt[] combatantArt;
        public TextAsset script;
        [NonSerialized] private StoryScript parsed;
        public StoryScript Script => parsed ??= JsonUtility.FromJson<StoryScript>(script.text);
        public CombatantArt Art(CombatantId id, CombatantArtVariant equipment = CombatantArtVariant.Standard)
        {
            if (combatantArt == null) return null;
            foreach (var art in combatantArt)
                if (art != null && art.id == id && art.equipment == equipment) return art;
            return null;
        }
        public StoryLine[] Dialogue(string id)
        {
            foreach (var dialogue in Script.dialogues) if (dialogue.id == id) return dialogue.lines;
            throw new ArgumentException("Missing story dialogue: " + id);
        }
    }
}

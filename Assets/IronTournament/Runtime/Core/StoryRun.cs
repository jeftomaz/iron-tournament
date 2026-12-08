using System;
using System.Collections.Generic;
using System.Linq;

namespace IronTournament.Core
{
    public enum StoryPage { Intro, Village, House, Rescue, Battle, AfterBattle, Reward, Farewell, Finished,
        Title, Chapter, Arrival, Approach, Food, LootLead, Burial, Exit,
        ColdForest, Graveyard, Grave, SkeletonEmergence, SkeletonBattle, SkeletonLetter, SkeletonReward,
        Castle, SkeletonFinished, Bridge, BridgeCage, BridgeFall, Courtyard, Anteroom,
        KnightBattle, KnightReward, CarnalHall, Cauldron, WerewolfBattle, WerewolfReward, WerewolfEmergence,
        LakeOfTears, WanderersStairs, GreaterSpecterIntro, GreaterSpecterBattle, GreaterSpecterAfter, CatacombsEntrance,
        CatacombsCracks, CatacombsCrack, CatacombsCollapse, MindMazeEntrance, MindMazeAcid, MindMaze,
        MindMazeGameOver, SerpentariumEntrance, SoulsPrisonEntrance, SerpentariumBattle, SerpentariumAfter,
        SoulsPrison, SoulsCell, PrisonerIntro, DevourerIntro, DevourerChoice, DevourerLastLine, DevourerBattle, DevourerAfter,
        ReunificationEntrance, TreasureEntrance, GuardianQuestions, GuardianJudgment, GuardianBattle, GuardianAfter, TreasureExplore, TreasureFinished,
        LibraryEntrance, Library, LibraryShelf, LibraryTable, VampireIntro, VampireBattle, VampireAfter, VampireDecision, LibraryExit, AnteroomAfterLibrary,
        TowerEntrance, TowerPuzzle, TowerPortal, PassageIntro, PassageThreat, PassageVictory, TowerReturn,
        DeathDenChapter, DeathDenAnteroom, DeathDenCorridor, FinaleIntro, FinaleBattle, FinaleReward, FinaleDialogue, FinaleCard }
    public enum SecondCampaignStop { None, Catacombs, PrimordialShelf, GoldDoor, EbonyDoor, CrystalBridge }
    public enum ShadowDepthsStage { None, Tunnel, Cavern, Collapse, Cemetery, Melody, KrakenIntro, KrakenBattle, Bridge }
    public enum SecondPrisonStage { None, Entrance, Cells, Battle, Rescue, Departed }
    public enum VillageMeeting { None, Vampire, Charles, Reunion }
    [Flags]
    public enum LegionAlly { None = 0, Vampire = 1, Werewolf = 2, LakeLady = 4, PreviousHero = 8, KnightSpirit = 16, TreasureGuardian = 32 }
    public enum ChildFate { Saved, Dying, Dead, Absent }
    public enum GraveContent { LucyLetter, SamuelLetter, Rosary, Doll, Cat, Empty, Skeleton }
    public enum CageContent { Remains, LetterAndAmulet, RedKey, MirrorShield, Flint, BlueKey, IceBlast, ForbiddenGuillotine }
    public enum CrackContent { LegionDiary, WhiteKey, HealingPotion, EmptyFlask, SleepingSnake, IndigoKey }
    public enum MazeLocation { A, B, C, D, E, F, G, H, I, J, K, L, M, Serpentarium, Exit }
    public enum CrownEnding { None, Revelation, ExecuteKing, TakeCrown, KingExecuted, CrownTaken }
    public enum NecromancerSacrifice { None, Captive, Hero }
    public enum GuardianDisposition { Disciplined, Pragmatic, Just }

    [Serializable]
    public sealed class StoryRun
    {
        public int version = 1;
        public int seed;
        public CombatantId hero;
        public StoryPage page;
        public int[] houses;
        public int visited;
        public int activeHouse = -1;
        public bool room;
        public int dialogue;
        public bool lastCallDeclined;
        public bool food;
        public bool foodCollected;
        public bool foodGiven;
        public bool equipment;
        public bool missionLetterRead;
        public bool crystal;
        public bool secondCampaign;
        public bool previousChildSaved;
        public int completionOrigin;
        public bool previousVampireSpared, previousGraveyardExplored, previousDevourerPoisoned, previousLakeLadyMet;
        public bool villageVampireMet, villageChildMet, villageReunited;
        public LegionAlly legionAllies;
        public bool knightSpiritFreed;
        public SecondCampaignStop secondCampaignBoundary;
        public VillageMeeting villageMeeting;
        public ShadowDepthsStage shadowDepths;
        private const int ShadowItems = 1 | (1 << 1) | (1 << 2) | (1 << 4) | (1 << 5);
        private bool KrakenRepelled => secondCampaign && shadowDepths == ShadowDepthsStage.Bridge;
        public SecondPrisonStage secondPrison;
        public bool secondPrisonReleased, secondPrisonDevourerDefeated, secondPrisonPotion;
        public int secondPrisonHealth, secondPrisonScrolls, secondPrisonHorns;
        public bool secondPrisonGuardianArmed;
        public bool HasSecondPrisonKey => bridgeFell ? HasShadowCrystal(2) : secondHallWhiteKey;
        public bool secondHallWhiteKey, secondHallPotionTaken;
        public int secondPrisonIndigoCell;
        public bool SecondPrisonActive => secondPrison is > SecondPrisonStage.None and < SecondPrisonStage.Departed;

        public void EnterSecondPrison()
        {
            Validate();
            if (!secondCampaign || secondPrison != SecondPrisonStage.None ||
                (bridgeFell ? !KrakenRepelled || page != StoryPage.GreaterSpecterAfter : page != StoryPage.ReunificationEntrance))
                throw new InvalidOperationException("The prison is unavailable.");
            secondCampaignBoundary = SecondCampaignStop.None;
            secondPrison = SecondPrisonStage.Entrance;
            dialogue = 0;
        }

        public void ReachSecondPrisonCells()
        {
            if (secondPrison != SecondPrisonStage.Entrance) throw new InvalidOperationException("The stairs are unavailable.");
            MoveSecondPrison(bridgeFell && previousDevourerPoisoned ? SecondPrisonStage.Battle : SecondPrisonStage.Cells);
        }

        public void OpenSecondPrisonCell()
        {
            if (secondPrison != SecondPrisonStage.Cells || !HasSecondPrisonKey || secondPrisonReleased)
                throw new InvalidOperationException("The cell is locked.");
            secondPrisonReleased = true;
            MoveSecondPrison(secondPrisonDevourerDefeated ? SecondPrisonStage.Rescue : SecondPrisonStage.Battle);
        }

        public void OpenSecondIndigoCell(int cell)
        {
            if (secondPrison != SecondPrisonStage.Cells || !bridgeFell || !HasShadowCrystal(5) ||
                secondPrisonIndigoCell != 0 || cell is not (3 or 4))
                throw new InvalidOperationException("The cell is locked.");
            secondPrisonIndigoCell = cell;
        }

        public bool LearnSecondPrisonSkill(int cell)
        {
            if (secondPrison != SecondPrisonStage.Cells || secondPrisonIndigoCell != cell) return false;
            if (cell == 3 && hero == CombatantId.Warrior && !secretRiposte) { secretRiposte = true; return true; }
            if (cell == 4 && hero == CombatantId.Mage && !arcaneLightning) { arcaneLightning = true; return true; }
            return false;
        }

        public void DepartSecondPrison()
        {
            if (secondPrison != SecondPrisonStage.Cells) throw new InvalidOperationException("The exit is unavailable.");
            if (!secondPrisonDevourerDefeated) MoveSecondPrison(SecondPrisonStage.Battle);
            else
            {
                page = StoryPage.ReunificationEntrance;
                MoveSecondPrison(SecondPrisonStage.Departed);
            }
        }

        internal void MoveSecondPrison(SecondPrisonStage stage)
        {
            secondPrison = stage;
            dialogue = 0;
        }
        public int shadowCrystalsCollected;
        public bool shadowPotionUsed;
        public int melodyKeepsakes;

        public bool HasMelodyFragment(int fragment) => secondCampaign && (fragment switch
        {
            1 => specterDefeated,
            2 => HasShadowCrystal(0),
            3 => HasShadowCrystal(1),
            4 or 5 or 6 => (melodyKeepsakes & (1 << (fragment - 1))) != 0,
            _ => false
        });

        public bool CollectMelodyKeepsake()
        {
            if (!secondCampaign) return false;
            var fragment = page == StoryPage.BridgeCage && activeCage == (int)CageContent.Remains ? 5 :
                page != StoryPage.Grave ? 0 : graves[activeGrave] switch
                {
                    (int)GraveContent.Doll => 4,
                    (int)GraveContent.Cat => 6,
                    _ => 0
                };
            if (fragment == 0 || HasMelodyFragment(fragment)) return false;
            melodyKeepsakes |= 1 << (fragment - 1);
            return true;
        }

        public bool HasShadowCrystal(int crystal) => crystal is >= 0 and < 6 && (shadowCrystalsCollected & (1 << crystal)) != 0;

        public void AdvanceShadowDepths(ShadowDepthsStage next)
        {
            if (!secondCampaign || page != StoryPage.GreaterSpecterAfter || !specterDefeated ||
                secondCampaignBoundary != SecondCampaignStop.None || (int)next != (int)shadowDepths + 1 ||
                next == ShadowDepthsStage.Collapse && !HasShadowCrystal(4) || next > ShadowDepthsStage.Bridge)
                throw new InvalidOperationException("Invalid Shadow Depths transition.");
            shadowDepths = next;
            dialogue = 0;
        }

        public void CollectShadowCrystal(int crystal)
        {
            if (shadowDepths != ShadowDepthsStage.Cavern || crystal is not (0 or 1 or 2 or 4 or 5) || HasShadowCrystal(crystal))
                throw new InvalidOperationException("The crystal item is unavailable.");
            shadowCrystalsCollected |= 1 << crystal;
            if (crystal == 4) AdvanceShadowDepths(ShadowDepthsStage.Collapse);
        }

        public void MigrateSecondCampaignBoundary()
        {
            if (secondCampaignBoundary == SecondCampaignStop.PrimordialShelf)
            {
                secondCampaignBoundary = SecondCampaignStop.None;
                dialogue = 0;
            }
        }

        public void MigrateShadowDepths()
        {
            if (secondCampaignBoundary != SecondCampaignStop.Catacombs) return;
            secondCampaignBoundary = SecondCampaignStop.None;
            AdvanceShadowDepths(ShadowDepthsStage.Tunnel);
        }

        public CombatantId FirstOpponent => secondCampaign && !previousChildSaved ? CombatantId.LesserSpecter : CombatantId.Goblin;
        public CombatantId GraveOpponent => secondCampaign && previousGraveyardExplored ? CombatantId.BoneAmalgamation : CombatantId.Skeleton;
        public CombatantId CourtyardOpponent => secondCampaign ? CombatantId.SpectralArmor : CombatantId.Knight;
        public CombatantId RuinsOpponent => secondCampaign ? CombatantId.StoneColossus : CombatantId.GreaterSpecter;
        public CombatantId HallOpponent => secondCampaign ? CombatantId.LupineBeast : CombatantId.Werewolf;
        public CombatantId LibraryOpponent => secondCampaign ? CombatantId.PrimordialVampire : CombatantId.Vampire;
        public int ExperiencePoints => (KrakenRepelled ? 2 : 0) +
            (secondCampaign && guardianDefeated ? 2 : 0) + (secondCampaign && necromancerFirstDefeated ? 2 : 0);
        public int SalvationFragments => LegionFragmentSources.Count();
        public bool LegionAmuletActive => SalvationFragments >= 2;

        public IEnumerable<CombatantId> LegionFragmentSources
        {
            get
            {
                if (!secondCampaign) yield break;
                if (GraveOpponent == CombatantId.BoneAmalgamation && skeletonDefeated)
                    yield return CombatantId.BoneAmalgamation;
                if (!bridgeFell && knightDefeated) yield return CombatantId.SpectralArmor;
                if (!bridgeFell && werewolfDefeated && villageReunited) yield return CombatantId.LupineBeast;
                if (!bridgeFell && vampireDefeated) yield return CombatantId.PrimordialVampire;
                if (bridgeFell && specterDefeated) yield return CombatantId.StoneColossus;
                if (KrakenRepelled) yield return CombatantId.CrystalKraken;
                if (GuardianRecruited) yield return CombatantId.TreasureGuardian;
            }
        }

        private LegionAlly RequiredLegionAllies => !secondCampaign ? LegionAlly.None :
            (villageReunited ? LegionAlly.Vampire : LegionAlly.None) |
            (specterDefeated ? LegionAlly.LakeLady : LegionAlly.None) |
            (secondPrisonReleased && secondPrison is SecondPrisonStage.Cells or SecondPrisonStage.Departed
                ? LegionAlly.PreviousHero : LegionAlly.None);

        private bool CanRecruitWerewolf => secondCampaign && vampireDefeated && !werewolfBurned;

        public void MigrateLegacyLegionAllies()
        {
            legionAllies = RequiredLegionAllies;
            if (CanRecruitWerewolf && !villageReunited) legionAllies |= LegionAlly.Werewolf;
        }

        public void ReuniteVillageFamily()
        {
            if (!secondCampaign || !previousVampireSpared || !previousChildSaved ||
                !villageVampireMet || !villageChildMet || page != StoryPage.Village)
                throw new InvalidOperationException("The reunion is unavailable.");
            villageReunited = crystal = true;
            legionAllies |= LegionAlly.Vampire;
        }

        public bool OfferSoupToSpecter()
        {
            if (FirstOpponent != CombatantId.LesserSpecter || page != StoryPage.AfterBattle || !food || victoryHealth <= 0)
                return false;
            food = false;
            foodGiven = true;
            return true;
        }

        public bool CollectSpecterCrystal()
        {
            if (FirstOpponent != CombatantId.LesserSpecter || page != StoryPage.AfterBattle || !foodGiven || crystal)
                return false;
            crystal = true;
            return true;
        }

        private bool IsSecondCampaignStopAvailable(SecondCampaignStop stop) => stop switch
        {
            SecondCampaignStop.Catacombs => page == StoryPage.GreaterSpecterAfter && specterDefeated,
            SecondCampaignStop.PrimordialShelf => page == StoryPage.VampireIntro && werewolfBurned,
            SecondCampaignStop.GoldDoor => page == StoryPage.AnteroomAfterLibrary && goldKey,
            SecondCampaignStop.EbonyDoor => page == StoryPage.AnteroomAfterLibrary && ebonyKey,
            SecondCampaignStop.CrystalBridge => shadowDepths == ShadowDepthsStage.Bridge,
            _ => false
        };

        public void ReopenSecondCampaignDoor(SecondCampaignStop door)
        {
            if (door is not (SecondCampaignStop.EbonyDoor or SecondCampaignStop.GoldDoor) ||
                !secondCampaign || !IsSecondCampaignStopAvailable(door) ||
                secondCampaignBoundary != SecondCampaignStop.None && secondCampaignBoundary != door)
                throw new InvalidOperationException("The door is unavailable.");
            secondCampaignBoundary = SecondCampaignStop.None;
        }

        public void FinishSecondCampaignExcerpt(SecondCampaignStop stop)
        {
            if (!secondCampaign || secondCampaignBoundary != SecondCampaignStop.None || !IsSecondCampaignStopAvailable(stop))
                throw new InvalidOperationException("The narrative boundary is unavailable.");
            secondCampaignBoundary = stop;
            dialogue = 0;
        }

        public ItemId reward;
        public int lootHealingEarned, lootHealingAvailable;
        public bool goblinHealingAtGraveEntry;
        public bool pendingCry;
        public int victoryHealth;
        public int rewardAttack;
        public int rewardDefense;
        public bool goblinExperience;
        public int[] graves;
        public int gravesVisited;
        public int activeGrave = -1;
        public int skeletonTrigger;
        public int skeletonGraveNumber;
        public bool skeletonAppeared;
        public bool skeletonDefeated;
        public int skeletonHealth;
        public int skeletonScrolls;
        public int skeletonHorns;
        public bool skeletonGuardianArmed;
        public ItemId skeletonReward;
        public int skeletonAttack;
        public int skeletonDefense;
        public bool skeletonExperience;
        public bool castleSeen;
        public int[] cages;
        public int cagesVisited;
        public int activeCage = -1;
        public bool bridgeFell;
        public bool bridgeThrewIntoCourtyard;
        public bool redKey;
        public bool blueKey;
        public bool flint;
        public bool mirrorShield;
        public bool amethystAmulet;
        public bool iceBlast;
        public bool forbiddenGuillotine;
        public bool crowScared;
        public bool knightDefeated;
        public int knightHealth;
        public int knightScrolls;
        public int knightHorns;
        public bool knightGuardianArmed;
        public ItemId knightReward;
        public int knightAttack;
        public int knightDefense;
        public int werewolfHealth;
        public int werewolfScrolls;
        public int werewolfHorns;
        public bool werewolfGuardianArmed;
        public ItemId werewolfReward;
        public int werewolfAttack;
        public int werewolfDefense;
        public int cauldronsVisited;
        public int activeCauldron = -1;
        public bool werewolfAppeared;
        public bool werewolfDefeated;
        public bool purpleKey;
        public bool woodenStake;
        public bool werewolfBurned;
        public bool anteroomTalked;
        public bool courtyardTalked;
        public bool hallIntroSeen;
        public bool specterDefeated;
        public int specterHealth;
        public int specterScrolls;
        public int specterHorns;
        public bool specterGuardianArmed;
        public int[] cracks;
        public int cracksVisited;
        public int crackItemsCollected;
        public int activeCrack = -1;
        public bool whiteKey;
        public bool indigoKey;
        public bool emptyFlask;
        public bool healingPotion;
        public bool mazeStarted;
        public int mazeHealth;
        public MazeLocation mazeLocation;
        public MazeLocation[] mazeTrail;
        public long mazePassages;
        public bool serpentDefeated;
        public int serpentScrolls;
        public int serpentHorns;
        public bool serpentGuardianArmed;
        public bool poisonFlask;
        public int prisonVisited;
        public int prisonOpened;
        public int activeCell = -1;
        public bool prisonerEncountered;
        public bool arcaneLightning;
        public bool secretRiposte;
        public bool venomDecisionMade;
        public bool devourerDefeated;
        public int devourerScrolls;
        public int devourerHorns;
        public bool devourerGuardianArmed;
        public int[] guardianAnswers;
        public bool guardianResolved;
        public bool guardianDefeated;
        public int guardianScrolls;
        public int guardianHorns;
        public bool guardianGuardianArmed;
        public bool legendaryCollected;
        public int[] libraryShelves;
        public int libraryVisited;
        public int activeShelf;
        public bool goldKey;
        public bool greenKey;
        public bool ebonyKey;
        public bool bestiary;
        public bool vampireAppeared;
        public bool vampireDefeated;
        public bool vampireKilled;
        public ItemId primordialReward;
        public int vampireHealth;
        public int vampireScrolls;
        public int vampireHorns;
        public bool vampireGuardianArmed;
        public int guardianHealth;
        public int towerLayout;
        public bool finaleShortcut, finaleGuardianArmed, finaleWon, finaleClosed, finaleCaptured;
        public void AdvanceCrownEnding(CrownEnding next)
        {
            if (!secondCampaign || !finaleWon || page != StoryPage.FinaleDialogue ||
                !(crownEnding == CrownEnding.None && next == CrownEnding.Revelation ||
                  crownEnding == CrownEnding.Revelation && next is CrownEnding.ExecuteKing or CrownEnding.TakeCrown ||
                  crownEnding == CrownEnding.ExecuteKing && next == CrownEnding.KingExecuted ||
                  crownEnding == CrownEnding.TakeCrown && next == CrownEnding.CrownTaken))
                throw new InvalidOperationException("The crown choice is unavailable.");
            crownEnding = next;
            dialogue = 0;
        }

        public bool FirstCampaignCompleted => !secondCampaign && (finaleCaptured || finaleWon);
        public bool finaleDirect;
        public bool necromancerFirstDefeated, unionGem;
        public CrownEnding crownEnding;
        public LegionAlly finaleSurvivors;
        public NecromancerSacrifice necromancerSacrifice;
        private bool GuardianRecruited => secondCampaign && guardianDefeated && GuardianPath() == GuardianDisposition.Just;
        private LegionAlly RecruitedLegionAllies => legionAllies |
            (knightSpiritFreed ? LegionAlly.KnightSpirit : LegionAlly.None) |
            (GuardianRecruited ? LegionAlly.TreasureGuardian : LegionAlly.None);
        public LegionAlly NecromancerCaptive => previousLakeLadyMet || bridgeFell ? LegionAlly.LakeLady
            : !previousChildSaved ? LegionAlly.None : previousVampireSpared ? LegionAlly.Vampire : LegionAlly.TreasureGuardian;
        public LegionAlly AvailableLegionAllies => necromancerSacrifice == NecromancerSacrifice.Captive
            ? RecruitedLegionAllies & ~NecromancerCaptive : RecruitedLegionAllies;

        public bool CanFreeKnightSpirit => secondCampaign && page == StoryPage.KnightReward && knightDefeated && !knightSpiritFreed;

        public void FreeKnightSpirit()
        {
            if (!CanFreeKnightSpirit) throw new InvalidOperationException("The spirit is unavailable.");
            Validate();
            knightSpiritFreed = true;
        }
        public int FirstFinaleRewardStage => finaleDirect ? 5 : 2;
        public int finaleStage, finaleHealth, finaleScrolls, finaleHorns, finaleFlask;
        public ItemId[] finaleRewards;

        public const int TowerFloorCount = 5;
        public const int TowerPaintingCount = 3;
        private const int SolvedTowerLayout = 0;
        private static readonly int[] TowerPlaces = { 1, 3, 9, 27, 81 };
        private static readonly int[,] TowerMoves =
        {
            {  1,  0,  0, -1,  0 },
            {  0,  1,  0,  0, -1 },
            {  0,  0,  1,  0,  1 },
            {  0,  0, -1,  1,  0 },
            { -1,  0,  0,  0,  1 }
        };

        public void EnterTower()
        {
            if (page != StoryPage.TreasureFinished && (secondCampaign || page != StoryPage.AnteroomAfterLibrary || !greenKey || !vampireDefeated))
                throw new InvalidOperationException("The tower is not available.");
            Validate();
            goldKey = greenKey = false;
            page = StoryPage.TowerEntrance; dialogue = 0;
        }

        public void BeginTowerPuzzle()
        {
            if (page != StoryPage.TowerEntrance) throw new InvalidOperationException("The tower puzzle is not available.");
            Validate();
            towerLayout = ShuffleTower();
            page = StoryPage.TowerPuzzle;
        }

        public void ResetTowerPuzzle()
        {
            if (page != StoryPage.TowerPuzzle) throw new InvalidOperationException("The tower puzzle is not active.");
            Validate();
            towerLayout = ShuffleTower();
        }

        private int ShuffleTower()
        {
            var random = new SeededRandomSource(seed ^ 0x5e6bc41f);
            var layout = SolvedTowerLayout;
            // The five rows are independent modulo three, so each floor must be turned to undo this shuffle.
            for (var floor = 0; floor < TowerFloorCount; floor++)
                layout = MoveTower(layout, floor, random.Next(0, 2) == 0 ? -1 : 1);
            return layout;
        }

        public int TowerRotation(int floor)
        {
            if ((uint)floor >= TowerFloorCount) throw new ArgumentOutOfRangeException(nameof(floor));
            return towerLayout / TowerPlaces[floor] % TowerPaintingCount;
        }

        public void TurnTowerFloor(int floor, int direction)
        {
            if (page != StoryPage.TowerPuzzle) throw new InvalidOperationException("The tower puzzle is not active.");
            if ((uint)floor >= TowerFloorCount) throw new ArgumentOutOfRangeException(nameof(floor));
            if (direction != -1 && direction != 1) throw new ArgumentOutOfRangeException(nameof(direction));
            Validate();
            towerLayout = MoveTower(towerLayout, floor, direction);
            if (towerLayout == SolvedTowerLayout) page = StoryPage.TowerPortal;
        }

        private static int MoveTower(int layout, int floor, int direction)
        {
            var result = 0;
            for (var i = 0; i < TowerFloorCount; i++)
            {
                var rotation = layout / TowerPlaces[i] % TowerPaintingCount;
                result += TowerPlaces[i] * ((rotation + TowerMoves[floor, i] * direction + TowerPaintingCount) % TowerPaintingCount);
            }
            return result;
        }

        public int CauldronsExplored
        {
            get { var n = 0; for (var i = 0; i < 5; i++) if ((cauldronsVisited & (1 << i)) != 0) n++; return n; }
        }

        public void EnterCarnalHall()
        {
            if (page != StoryPage.Anteroom || !redKey || purpleKey || knightReward == ItemId.None)
                throw new InvalidOperationException("The carnal hall is not available.");
            Validate();
            page = StoryPage.CarnalHall; dialogue = 0;
        }

        public void EnterCauldron(int slot, IRandomSource random)
        {
            if (page != StoryPage.CarnalHall || slot < 0 || slot >= 5)
                throw new InvalidOperationException("Invalid cauldron entry.");
            if (random == null) throw new ArgumentNullException(nameof(random));
            Validate();
            var fresh = (cauldronsVisited & (1 << slot)) == 0;
            var count = CauldronsExplored;
            var chances = new[] { 0, 10, 20, 30, 60 };
            if (!werewolfAppeared && fresh && count > 0 && random.Next(0, 100) < chances[count])
            { werewolfAppeared = true; page = StoryPage.WerewolfEmergence; dialogue = 0; return; }
            cauldronsVisited |= 1 << slot; activeCauldron = slot; page = StoryPage.Cauldron;
        }

        public bool CollectCauldronItem()
        {
            if (page != StoryPage.Cauldron) return false;
            Validate();
            if (secondCampaign && activeCauldron == 2 && !secondHallWhiteKey) { secondHallWhiteKey = true; return true; }
            if (activeCauldron == 1 && !woodenStake) { woodenStake = true; return true; }
            if (activeCauldron == 4 && !purpleKey) { purpleKey = true; redKey = false; return true; }
            return false;
        }

        public void LeaveCauldron()
        {
            if (page != StoryPage.Cauldron) throw new InvalidOperationException("No cauldron is open.");
            Validate(); activeCauldron = -1;
            if (!werewolfAppeared && CauldronsExplored == 5)
            { werewolfAppeared = true; page = StoryPage.WerewolfEmergence; dialogue = 0; }
            else page = StoryPage.CarnalHall;
        }

        public void LeaveCarnalHall()
        {
            if (page != StoryPage.CarnalHall || !werewolfDefeated || werewolfReward == ItemId.None)
                throw new InvalidOperationException("The hall is still locked.");
            Validate(); page = StoryPage.Anteroom; dialogue = 0; anteroomTalked = false;
        }

        public void EnterLibrary()
        {
            if (page != StoryPage.Anteroom || !purpleKey || !werewolfDefeated || werewolfReward == ItemId.None)
                throw new InvalidOperationException("The library is not available.");
            Validate();
            if (libraryShelves == null || libraryShelves.Length == 0)
            {
                libraryShelves = new[] { 0, 1, 2, 3, 4, 5, 6 };
                var random = new SeededRandomSource(seed ^ 0x273f8a51);
                for (var i = libraryShelves.Length - 1; i > 0; i--)
                { var j = random.Next(0, i + 1); var value = libraryShelves[i]; libraryShelves[i] = libraryShelves[j]; libraryShelves[j] = value; }
            }
            page = StoryPage.LibraryEntrance; dialogue = 0;
        }

        public void ExploreLibrary() { if (page != StoryPage.LibraryEntrance) throw new InvalidOperationException(); Validate(); page = StoryPage.Library; dialogue = 0; }
        public void EnterLibraryShelf(int slot)
        {
            if (page != StoryPage.Library || slot < 0 || slot >= 7) throw new InvalidOperationException();
            Validate(); activeShelf = libraryShelves[slot]; libraryVisited |= 1 << activeShelf; page = StoryPage.LibraryShelf;
            if (secondCampaign && activeShelf == 6 && !vampireAppeared)
            {
                bestiary = villageReunited && !werewolfBurned;
                BeginVampire(werewolfHealth);
            }
        }
        public bool CollectLibraryItem()
        {
            if (page != StoryPage.LibraryShelf) return false;
            Validate();
            switch (activeShelf)
            {
                case 1: if (goldKey) return false; goldKey = true; return true;
                case 4: if (hero != CombatantId.Mage || arcaneLightning) return false; arcaneLightning = true; return true;
                case 5: if (hero != CombatantId.Warrior || secretRiposte) return false; secretRiposte = true; return true;
                case 6:
                    if (bestiary || secondCampaign) return false;
                    bestiary = true; TriggerVampire(); return true;
                default: return false;
            }
        }
        public void LeaveLibraryShelf()
        {
            if (page != StoryPage.LibraryShelf) throw new InvalidOperationException();
            Validate();
            if (!secondCampaign && !vampireAppeared && LibraryShelvesExplored >= 6) TriggerVampire();
            else page = StoryPage.Library;
        }
        public int LibraryShelvesExplored
        {
            get { var count = 0; for (var i = 0; i < 7; i++) if ((libraryVisited & (1 << i)) != 0) count++; return count; }
        }
        private void TriggerVampire() => BeginVampire(werewolfHealth - werewolfHealth * 5 / 100);
        public void EnterLibraryTable() { if (page != StoryPage.Library) throw new InvalidOperationException(); Validate(); page = StoryPage.LibraryTable; }
        public bool CollectGreenKey()
        {
            if (page != StoryPage.LibraryTable || greenKey) return false;
            Validate(); greenKey = true; purpleKey = false; redKey = false; return true;
        }
        public void LeaveLibraryTable() { if (page != StoryPage.LibraryTable) throw new InvalidOperationException(); Validate(); page = StoryPage.Library; }
        public void BeginVampire(int health)
        {
            if ((page != StoryPage.Library && page != StoryPage.LibraryShelf) || vampireAppeared || health <= 0 || health > werewolfHealth)
                throw new InvalidOperationException("The vampire cannot appear.");
            Validate(); vampireAppeared = true; vampireHealth = health; page = StoryPage.VampireIntro; dialogue = 0;
        }
        public void FinishVampireDialogue() { if (page != StoryPage.VampireAfter || !vampireDefeated) throw new InvalidOperationException(); Validate(); page = secondCampaign ? StoryPage.Library : StoryPage.VampireDecision; dialogue = 0; }
        public void ResolveVampire(bool kill)
        {
            if (page != StoryPage.VampireDecision || (kill && !woodenStake)) throw new InvalidOperationException();
            Validate(); vampireKilled = kill; if (kill) woodenStake = false; page = StoryPage.LibraryExit; dialogue = 0;
        }
        public void ReturnFromLibrary() { if (page != StoryPage.LibraryExit || !vampireDefeated) throw new InvalidOperationException(); Validate(); page = StoryPage.AnteroomAfterLibrary; dialogue = 0; }
        public void OpenTreasureWithGoldKey()
        {
            if (page != StoryPage.AnteroomAfterLibrary || !goldKey || !vampireDefeated) throw new InvalidOperationException();
            Validate(); goldKey = greenKey = false; page = StoryPage.ReunificationEntrance; dialogue = 0;
        }

        public bool BurnWerewolf()
        {
            if (page != StoryPage.CarnalHall || !werewolfDefeated || werewolfReward == ItemId.None || !flint || werewolfBurned || villageReunited) return false;
            Validate(); werewolfBurned = true; return true;
        }

        public int ExploredCount
        {
            get { var n = 0; for (var i = 0; i < 5; i++) if ((visited & (1 << i)) != 0) n++; return n; }
        }
        public ChildFate Fate => secondCampaign ? ChildFate.Absent : lastCallDeclined ? ChildFate.Dead
            : ExploredCount >= 3 ? ChildFate.Dying : ChildFate.Saved;

        public int GravesExplored
        {
            get { var n = 0; for (var i = 0; i < 6; i++) if ((gravesVisited & (1 << i)) != 0) n++; return n; }
        }

        public int CagesExplored
        {
            get { var n = 0; if (cages != null) foreach (var cage in cages) if ((cagesVisited & (1 << cage)) != 0) n++; return n; }
        }

        public void EnterBridge()
        {
            if (page != StoryPage.SkeletonFinished || skeletonReward == ItemId.None)
                throw new InvalidOperationException("The bridge is not available.");
            Validate();
            if (cages == null || cages.Length == 0)
            {
                cages = new[] { 0, 1, 2, 3, 4, 6, 7 };
                var random = new SeededRandomSource(seed ^ 0x1a22b76d);
                for (var i = cages.Length - 1; i > 0; i--)
                { var j = random.Next(0, i + 1); var value = cages[i]; cages[i] = cages[j]; cages[j] = value; }
            }
            activeCage = -1; page = StoryPage.Bridge;
        }

        public void EnterCage(int slot, IRandomSource random)
        {
            if (page != StoryPage.Bridge || cages == null || cages.Length != 7 || slot < 0 || slot >= cages.Length)
                throw new InvalidOperationException("Invalid cage entry.");
            if (random == null) throw new ArgumentNullException(nameof(random));
            Validate();
            var cage = cages[slot];
            var fresh = (cagesVisited & (1 << cage)) == 0;
            var count = CagesExplored;
            var chances = new[] { 0, 5, 15, 25, 35, 50, 60 };
            if (fresh && count > 0 && random.Next(0, 100) < chances[count])
            {
                bridgeFell = !secondCampaign || random.Next(0, 2) == 0;
                bridgeThrewIntoCourtyard = !bridgeFell;
                activeCage = -1;
                dialogue = 0;
                page = bridgeFell ? StoryPage.BridgeFall : StoryPage.Courtyard;
                return;
            }
            cagesVisited |= 1 << cage; activeCage = cage; page = StoryPage.BridgeCage;
        }

        public void MigrateLegacyCages()
        {
            if (cages == null || cages.Length != 6) return;
            var mask = 0;
            foreach (var cage in cages)
            {
                if (cage < 0 || cage > 5 || (mask & (1 << cage)) != 0) throw new ArgumentException("Invalid legacy cage layout.");
                mask |= 1 << cage;
            }
            var expanded = new int[7];
            for (var i = 0; i < 6; i++) expanded[i] = cages[i] == (int)CageContent.BlueKey ? (int)CageContent.IceBlast : cages[i];
            expanded[6] = (int)CageContent.ForbiddenGuillotine;
            cages = expanded;
        }

        public bool ScareBridgeCrow()
        {
            if (page != StoryPage.BridgeCage || activeCage != (int)CageContent.MirrorShield || crowScared) return false;
            crowScared = true; return true;
        }

        public bool CollectBridgeItem()
        {
            if (page != StoryPage.BridgeCage) return false;
            Validate();
            switch ((CageContent)activeCage)
            {
                case CageContent.LetterAndAmulet:
                    if (hero != CombatantId.Mage || amethystAmulet) return false;
                    amethystAmulet = true; return true;
                case CageContent.RedKey:
                    if (redKey) return false;
                    redKey = true; return true;
                case CageContent.MirrorShield:
                    if (hero != CombatantId.Warrior || mirrorShield || !crowScared) return false;
                    mirrorShield = true; return true;
                case CageContent.Flint:
                    if (flint) return false;
                    flint = true; return true;
                case CageContent.BlueKey:
                    if (blueKey) return false;
                    blueKey = true; return true;
                case CageContent.IceBlast:
                    if (hero != CombatantId.Mage || iceBlast) return false;
                    iceBlast = true; return true;
                case CageContent.ForbiddenGuillotine:
                    if (hero != CombatantId.Warrior || forbiddenGuillotine) return false;
                    forbiddenGuillotine = true; return true;
                default: return false;
            }
        }

        public void LeaveCage()
        {
            if (page != StoryPage.BridgeCage) throw new InvalidOperationException("No cage is open.");
            Validate();
            activeCage = -1; page = StoryPage.Bridge;
        }

        public void LeaveBridge()
        {
            if (page != StoryPage.Bridge) throw new InvalidOperationException("The courtyard is not available.");
            Validate();
            page = StoryPage.Courtyard;
        }

        public void ReachLake()
        {
            if (page != StoryPage.BridgeFall || !bridgeFell) throw new InvalidOperationException("The lake is not available.");
            Validate(); page = StoryPage.LakeOfTears; dialogue = 0;
        }

        public void LandInCourtyard()
        {
            if (!bridgeThrewIntoCourtyard || page != StoryPage.Courtyard)
                throw new InvalidOperationException("The courtyard throw is unavailable.");
            Validate();
            bridgeThrewIntoCourtyard = false;
            dialogue = 0;
        }

        public void ReachWanderersStairs()
        {
            if (page != StoryPage.LakeOfTears || !bridgeFell) throw new InvalidOperationException("The stairs are not available.");
            Validate(); page = StoryPage.WanderersStairs; dialogue = 0;
        }

        public void MeetGreaterSpecter()
        {
            if (page != StoryPage.WanderersStairs || !bridgeFell) throw new InvalidOperationException("The specter is not available.");
            Validate(); page = StoryPage.GreaterSpecterIntro; dialogue = 0;
        }

        public void EnterCatacombs()
        {
            if (secondCampaign || page != StoryPage.GreaterSpecterAfter || !specterDefeated) throw new InvalidOperationException("The catacombs are not available.");
            Validate(); page = StoryPage.CatacombsEntrance; dialogue = 0;
        }

        public int CracksExplored
        {
            get { var n = 0; for (var i = 0; i < 6; i++) if ((cracksVisited & (1 << i)) != 0) n++; return n; }
        }

        public void BeginCrackExploration()
        {
            if (page != StoryPage.CatacombsEntrance || !specterDefeated) throw new InvalidOperationException("The cracks are not available.");
            Validate();
            cracks = new[] { 0, 1, 2, 3, 4, 5 };
            var random = new SeededRandomSource(seed ^ 0x26c197ab);
            for (var i = cracks.Length - 1; i > 0; i--)
            { var j = random.Next(0, i + 1); var value = cracks[i]; cracks[i] = cracks[j]; cracks[j] = value; }
            page = StoryPage.CatacombsCracks; dialogue = 0;
        }

        public void EnterCrack(int slot, IRandomSource random)
        {
            if (page != StoryPage.CatacombsCracks || cracks == null || slot < 0 || slot >= cracks.Length)
                throw new InvalidOperationException("Invalid crack entry.");
            if (random == null) throw new ArgumentNullException(nameof(random));
            Validate();
            var crack = cracks[slot];
            var fresh = (cracksVisited & (1 << crack)) == 0;
            var count = CracksExplored;
            var chances = new[] { 0, 0, 20, 30, 50 };
            if (fresh && count >= 2 && random.Next(0, 100) < chances[count])
            { page = StoryPage.CatacombsCollapse; return; }
            cracksVisited |= 1 << crack; activeCrack = crack; page = StoryPage.CatacombsCrack;
        }

        public bool CollectCrackItem()
        {
            if (page != StoryPage.CatacombsCrack) return false;
            Validate();
            var mask = 1 << activeCrack;
            if ((crackItemsCollected & mask) != 0) return false;
            switch ((CrackContent)activeCrack)
            {
                case CrackContent.WhiteKey: whiteKey = true; break;
                case CrackContent.HealingPotion: healingPotion = true; break;
                case CrackContent.EmptyFlask: emptyFlask = true; break;
                case CrackContent.IndigoKey: indigoKey = true; break;
                default: return false;
            }
            crackItemsCollected |= mask; return true;
        }

        public void LeaveCrack()
        {
            if (page != StoryPage.CatacombsCrack) throw new InvalidOperationException("No crack is open.");
            Validate(); activeCrack = -1;
            page = CracksExplored >= 5 ? StoryPage.CatacombsCollapse : StoryPage.CatacombsCracks;
        }

        public void EnterMindMaze()
        {
            if (page != StoryPage.CatacombsCollapse) throw new InvalidOperationException("The maze is not available.");
            Validate(); page = StoryPage.MindMazeEntrance; dialogue = 0;
        }

        public void EnterFirstMazeTunnel()
        {
            if (page != StoryPage.MindMazeEntrance || mazeStarted) throw new InvalidOperationException("The maze is not available.");
            Validate(); mazeStarted = true; mazeLocation = MazeLocation.A; mazeTrail = new[] { mazeLocation }; mazeHealth = Math.Max(0, specterHealth - 5);
            page = mazeHealth == 0 ? StoryPage.MindMazeGameOver : StoryPage.MindMazeAcid; dialogue = 0;
        }

        public void ContinueMindMaze()
        {
            if (page != StoryPage.MindMazeAcid) throw new InvalidOperationException("The maze is not available.");
            Validate(); page = StoryPage.MindMaze; dialogue = 0;
        }

        public MazeLocation[] MazeExits()
        {
            if (page != StoryPage.MindMaze) throw new InvalidOperationException("The maze is not available.");
            return MazeRoutes(mazeLocation);
        }

        private static MazeLocation[] MazeRoutes(MazeLocation location)
        {
            switch (location)
            {
                case MazeLocation.A: return new[] { MazeLocation.B };
                case MazeLocation.B: return new[] { MazeLocation.C, MazeLocation.F, MazeLocation.J };
                case MazeLocation.C: return new[] { MazeLocation.D, MazeLocation.E, MazeLocation.J };
                case MazeLocation.D: return new[] { MazeLocation.E, MazeLocation.I };
                case MazeLocation.E: return new[] { MazeLocation.F, MazeLocation.I };
                case MazeLocation.F: return new[] { MazeLocation.G };
                case MazeLocation.G: return new[] { MazeLocation.H, MazeLocation.J };
                case MazeLocation.H: return new[] { MazeLocation.A };
                case MazeLocation.I: return new[] { MazeLocation.H, MazeLocation.E };
                case MazeLocation.J: return new[] { MazeLocation.K, MazeLocation.G, MazeLocation.L, MazeLocation.C };
                case MazeLocation.K: return new[] { MazeLocation.J };
                case MazeLocation.L: return new[] { MazeLocation.J, MazeLocation.M };
                case MazeLocation.M: return new[] { MazeLocation.Exit, MazeLocation.Serpentarium };
                default: throw new InvalidOperationException("Invalid maze location.");
            }
        }

        public IEnumerable<(MazeLocation From, MazeLocation To)> ExploredMazePassages()
        {
            var visited = MazePassagesWithTrail();
            for (var from = MazeLocation.A; from < MazeLocation.M; from++)
            {
                var destinations = MazeRoutes(from);
                for (var i = 0; i < destinations.Length; i++)
                    if ((visited & MazePassageBit(from, i)) != 0)
                        yield return (from, destinations[i]);
            }
        }

        private static long MazePassageBit(MazeLocation from, int routeIndex) => 1L << (4 * (int)from + routeIndex);

        private long MazePassagesWithTrail()
        {
            var visited = mazePassages;
            if (mazeTrail == null) return visited;
            for (var i = 1; i < mazeTrail.Length; i++)
            {
                var from = mazeTrail[i - 1];
                visited |= MazePassageBit(from, Array.IndexOf(MazeRoutes(from), mazeTrail[i]));
            }
            return visited;
        }

        public void TraverseMaze(MazeLocation destination)
        {
            if (page != StoryPage.MindMaze)
                throw new InvalidOperationException("Invalid maze route.");
            var routeIndex = Array.IndexOf(MazeRoutes(mazeLocation), destination);
            if (routeIndex < 0)
                throw new InvalidOperationException("Invalid maze route.");
            Validate(); mazeHealth = Math.Max(0, mazeHealth - 5);
            if (mazeHealth == 0) { page = StoryPage.MindMazeGameOver; return; }
            if (destination == MazeLocation.Serpentarium) page = StoryPage.SerpentariumEntrance;
            else if (destination == MazeLocation.Exit) page = StoryPage.SoulsPrisonEntrance;
            else
            {
                mazePassages = MazePassagesWithTrail() | MazePassageBit(mazeLocation, routeIndex);
                var previous = mazeTrail == null || mazeTrail.Length == 0 ? new[] { mazeLocation } : mazeTrail;
                var count = Math.Min(5, previous.Length + 1);
                var trail = new MazeLocation[count];
                Array.Copy(previous, previous.Length - count + 1, trail, 0, count - 1);
                trail[count - 1] = destination; mazeTrail = trail; mazeLocation = destination;
            }
            dialogue = 0;
        }

        public bool CollectSerpentVenom()
        {
            if (page != StoryPage.SerpentariumAfter || !serpentDefeated || !emptyFlask || poisonFlask) return false;
            Validate(); emptyFlask = false; poisonFlask = true; return true;
        }

        public void LeaveSerpentarium()
        {
            if (page != StoryPage.SerpentariumAfter || !serpentDefeated) throw new InvalidOperationException("The serpentarium is not finished.");
            Validate(); page = StoryPage.SoulsPrisonEntrance; dialogue = 0;
        }

        public void EnterSoulsPrison()
        {
            if (page != StoryPage.SoulsPrisonEntrance) throw new InvalidOperationException("The prison is not available.");
            Validate(); prisonOpened = 1 << 1; page = StoryPage.SoulsPrison; dialogue = 0;
        }

        public void EnterPrisonCell(int cell)
        {
            if (page != StoryPage.SoulsPrison || cell < 0 || cell >= 5) throw new InvalidOperationException("Invalid prison cell.");
            Validate(); prisonVisited |= 1 << cell;
            if (cell == 4 && !prisonerEncountered)
            { prisonerEncountered = true; page = StoryPage.PrisonerIntro; dialogue = 0; return; }
            activeCell = cell; page = StoryPage.SoulsCell;
        }

        public bool OpenPrisonCell()
        {
            if (page != StoryPage.SoulsCell || (prisonOpened & (1 << activeCell)) != 0) return false;
            Validate();
            if (activeCell == 0 && whiteKey) whiteKey = false;
            else if ((activeCell == 2 || activeCell == 3) && indigoKey) indigoKey = false;
            else return false;
            prisonOpened |= 1 << activeCell; return true;
        }

        public bool CollectPrisonSkill()
        {
            if (page != StoryPage.SoulsCell || (prisonOpened & (1 << activeCell)) == 0) return false;
            Validate();
            if (activeCell == 2 && hero == CombatantId.Warrior && !secretRiposte) { secretRiposte = true; return true; }
            if (activeCell == 3 && hero == CombatantId.Mage && !arcaneLightning) { arcaneLightning = true; return true; }
            return false;
        }

        public void LeavePrisonCell()
        {
            if (page != StoryPage.SoulsCell) throw new InvalidOperationException("No prison cell is open.");
            Validate(); activeCell = -1; page = StoryPage.SoulsPrison;
        }

        public void MeetDevourer()
        {
            if (page != StoryPage.PrisonerIntro || !prisonerEncountered) throw new InvalidOperationException("The devourer is not available.");
            Validate(); page = StoryPage.DevourerIntro; dialogue = 0;
        }

        public void ConsiderVenom()
        {
            if (page != StoryPage.DevourerIntro || !prisonerEncountered) throw new InvalidOperationException("The poison choice is not available.");
            Validate(); page = StoryPage.DevourerChoice; dialogue = 0;
        }

        public void ChooseVenom(bool throwVenom)
        {
            if (page != StoryPage.DevourerChoice || venomDecisionMade || (throwVenom && !poisonFlask))
                throw new InvalidOperationException("The poison choice is not available.");
            Validate(); if (throwVenom) poisonFlask = false;
            venomDecisionMade = true; page = StoryPage.DevourerLastLine; dialogue = 0;
        }

        public void ReturnToPrisonAfterDevourer()
        {
            if (page != StoryPage.DevourerAfter || !devourerDefeated) throw new InvalidOperationException("The devourer is not defeated.");
            Validate(); prisonOpened |= 1 << 4; page = StoryPage.SoulsPrison; dialogue = 0;
        }

        public void LeaveSoulsPrison()
        {
            if (page != StoryPage.SoulsPrison || !devourerDefeated) throw new InvalidOperationException("The exit is not available.");
            Validate(); page = StoryPage.ReunificationEntrance; dialogue = 0;
        }

        public void EnterTreasureRoom()
        {
            if (page != StoryPage.ReunificationEntrance || SecondPrisonActive ||
                (bridgeFell ? !(secondCampaign ? secondPrisonDevourerDefeated : devourerDefeated) : !vampireDefeated))
                throw new InvalidOperationException("The treasure room is not available.");
            Validate(); page = StoryPage.TreasureEntrance; dialogue = 0;
        }

        public int GuardianQuestionCount => equipment || mirrorShield || amethystAmulet ? 8 : 7;

        public void BeginGuardianQuestions()
        {
            if (page != StoryPage.TreasureEntrance) throw new InvalidOperationException("The guardian is not available.");
            Validate(); guardianAnswers = Array.Empty<int>(); page = StoryPage.GuardianQuestions; dialogue = 0;
        }

        public void AnswerGuardian(GuardianDisposition answer)
        {
            if (page != StoryPage.GuardianQuestions || !Enum.IsDefined(typeof(GuardianDisposition), answer))
                throw new InvalidOperationException("The guardian answer is invalid.");
            Validate();
            var answers = new int[guardianAnswers.Length + 1]; Array.Copy(guardianAnswers, answers, guardianAnswers.Length);
            answers[answers.Length - 1] = (int)answer; guardianAnswers = answers;
            if (answers.Length == GuardianQuestionCount) page = StoryPage.GuardianJudgment;
        }

        public GuardianDisposition GuardianPath()
        {
            if (guardianAnswers == null || guardianAnswers.Length != GuardianQuestionCount)
                throw new InvalidOperationException("The guardian questions are incomplete.");
            var counts = new int[3]; foreach (var answer in guardianAnswers) counts[answer]++;
            var maximum = Math.Max(counts[0], Math.Max(counts[1], counts[2]));
            var winners = 0; var winner = 0;
            for (var i = 0; i < counts.Length; i++) if (counts[i] == maximum) { winners++; winner = i; }
            return (GuardianDisposition)(winners == 1 ? winner : guardianAnswers[guardianAnswers.Length - 1]);
        }

        public int GuardianAttackBonus() => GuardianPath() == GuardianDisposition.Disciplined ? 8 : 0;

        public int GuardianHeroBonus() => GuardianPath() == GuardianDisposition.Just ? 6 : 0;

        public void BeginGuardianBattle()
        {
            if (page != StoryPage.GuardianJudgment || GuardianPath() == GuardianDisposition.Pragmatic)
                throw new InvalidOperationException("The guardian battle is not available.");
            Validate(); page = StoryPage.GuardianBattle; dialogue = 0;
        }

        public void AcceptGuardianPassage()
        {
            if (page != StoryPage.GuardianJudgment || GuardianPath() != GuardianDisposition.Pragmatic)
                throw new InvalidOperationException("The guardian passage is not available.");
            Validate(); guardianResolved = true; page = StoryPage.TreasureExplore; dialogue = 0;
        }

        public void FinishGuardianDialogue()
        {
            if (page != StoryPage.GuardianAfter || !guardianDefeated) throw new InvalidOperationException("The guardian is not defeated.");
            Validate(); page = StoryPage.TreasureExplore; dialogue = 0;
        }

        public bool LegendaryAvailable => equipment && (hero == CombatantId.Warrior ? mirrorShield : amethystAmulet);

        public bool CollectLegendary()
        {
            if (page != StoryPage.TreasureExplore || !guardianResolved || !LegendaryAvailable || legendaryCollected) return false;
            Validate(); legendaryCollected = true; return true;
        }

        public void LeaveTreasureRoom()
        {
            if (page != StoryPage.TreasureExplore || !guardianResolved) throw new InvalidOperationException("The treasure exit is not available.");
            Validate(); page = StoryPage.TreasureFinished; dialogue = 0;
        }

        public void ReturnToColdForest()
        {
            if (page != StoryPage.Anteroom) throw new InvalidOperationException("The portal is not available.");
            Validate();
            graves = null; gravesVisited = 0; activeGrave = -1; skeletonTrigger = 0; skeletonGraveNumber = 0;
            skeletonAppeared = false; skeletonDefeated = false; skeletonHealth = 0; skeletonScrolls = 0;
            skeletonHorns = 0; skeletonGuardianArmed = false; skeletonReward = ItemId.None;
            skeletonAttack = 0; skeletonDefense = 0; skeletonExperience = false; castleSeen = false;
            lootHealingEarned &= 1;
            lootHealingAvailable = goblinHealingAtGraveEntry ? 1 : 0;
            cagesVisited = 0; activeCage = -1; bridgeFell = false; redKey = false; blueKey = false;
            flint = false; mirrorShield = false; amethystAmulet = false; iceBlast = false; forbiddenGuillotine = false; crowScared = false; knightDefeated = false;
            knightHealth = 0; knightScrolls = 0; knightHorns = 0; knightGuardianArmed = false;
            knightReward = ItemId.None; knightAttack = 0; knightDefense = 0;
            werewolfHealth = 0; werewolfScrolls = 0; werewolfHorns = 0; werewolfGuardianArmed = false;
            werewolfReward = ItemId.None; werewolfAttack = 0; werewolfDefense = 0;
            cauldronsVisited = 0; activeCauldron = -1; werewolfAppeared = false; werewolfDefeated = false;
            purpleKey = false; woodenStake = false; werewolfBurned = false; secondHallWhiteKey = secondHallPotionTaken = false;
            anteroomTalked = false;
            courtyardTalked = false;
            hallIntroSeen = false;
            legionAllies &= LegionAlly.Vampire;
            knightSpiritFreed = false;
            melodyKeepsakes = 0;
            page = StoryPage.ColdForest; dialogue = 0;
            Validate();
        }

        public void PrepareGraveyard()
        {
            if (page != StoryPage.ColdForest) throw new InvalidOperationException("The graveyard is not available.");
            if (graves != null && graves.Length != 0) return;
            var random = new SeededRandomSource(seed ^ 0x37b9a6d1);
            var pairs = new[] { 0, 1, 3, 4, 6, 7, 8 };
            var pair = pairs[random.Next(0, pairs.Length)];
            var first = pair < 6 ? pair : pair - 6;
            var second = pair < 6 ? pair + 1 : first + 3;
            graves = new[] { -1, -1, -1, -1, -1, -1 };
            if (random.Next(0, 2) == 0) { graves[first] = 0; graves[second] = 1; }
            else { graves[first] = 1; graves[second] = 0; }
            var remaining = new[] { 2, 3, 4, 5 };
            for (var i = remaining.Length - 1; i > 0; i--)
            { var j = random.Next(0, i + 1); var value = remaining[i]; remaining[i] = remaining[j]; remaining[j] = value; }
            var index = 0;
            for (var i = 0; i < graves.Length; i++) if (graves[i] < 0) graves[i] = remaining[index++];
            skeletonTrigger = random.Next(4, 7);
            if (crystal) skeletonGraveNumber = Array.IndexOf(graves, (int)GraveContent.Empty) + 1;
        }

        public void MigrateLegacyGrave()
        {
            if (graves == null || graves.Length == 0) return;
            if (skeletonGraveNumber != 0)
            {
                if (KeepSurprisedGraveContents && skeletonAppeared &&
                    graves[skeletonGraveNumber - 1] == (int)GraveContent.Skeleton)
                {
                    for (var contents = 0; contents <= (int)GraveContent.Empty; contents++)
                    {
                        if (Array.IndexOf(graves, contents) >= 0) continue;
                        graves[skeletonGraveNumber - 1] = contents;
                        break;
                    }
                }
                return;
            }
            if (skeletonAppeared)
            {
                if (!skeletonDefeated || page == StoryPage.SkeletonLetter || page == StoryPage.SkeletonReward || page == StoryPage.Castle)
                {
                    skeletonGraveNumber = activeGrave + 1;
                    if (!KeepSurprisedGraveContents) graves[activeGrave] = (int)GraveContent.Skeleton;
                }
                return;
            }
            if (!crystal) return;
            var empty = Array.IndexOf(graves, (int)GraveContent.Empty);
            if (empty < 0) throw new ArgumentException("No grave available for the skeleton.");
            skeletonGraveNumber = empty + 1;
        }

        public bool TriggersSkeleton(int slot)
        {
            if (slot < 0 || slot >= 6 || skeletonAppeared) return false;
            if (GraveOpponent == CombatantId.BoneAmalgamation) return true;
            if (crystal && skeletonGraveNumber != 0) return slot + 1 == skeletonGraveNumber;
            return (gravesVisited & (1 << slot)) == 0 && GravesExplored + 1 == skeletonTrigger;
        }

        public void EnterGrave(int slot)
        {
            if (page != StoryPage.Graveyard || graves == null || slot < 0 || slot >= graves.Length)
                throw new InvalidOperationException("Invalid grave entry.");
            activeGrave = slot;
            if (TriggersSkeleton(slot))
            {
                skeletonAppeared = true; skeletonGraveNumber = slot + 1;
                if (GraveOpponent == CombatantId.BoneAmalgamation)
                {
                    slot = Array.IndexOf(graves, (int)GraveContent.Empty);
                    skeletonGraveNumber = slot + 1;
                }
                if (!KeepSurprisedGraveContents) graves[slot] = (int)GraveContent.Skeleton;
                page = StoryPage.SkeletonEmergence;
                return;
            }
            gravesVisited |= 1 << slot;
            page = StoryPage.Grave;
        }

        private bool KeepSurprisedGraveContents => secondCampaign && !crystal && GraveOpponent == CombatantId.Skeleton;

        public static StoryRun CreateFromCompletion(CombatantId hero, int seed, StoryRun completed)
        {
            var hasCompletion = completed != null && completed.FirstCampaignCompleted && completed.finaleClosed;
            var run = Create(hero, seed, hasCompletion ? completed.hero : CombatantId.None,
                hasCompletion && completed.Fate == ChildFate.Saved, hasCompletion ? 1 : 0);
            if (run.secondCampaign)
            {
                run.previousVampireSpared = completed.vampireDefeated && !completed.vampireKilled;
                run.previousGraveyardExplored = completed.GravesExplored == 6;
                run.previousLakeLadyMet = completed.bridgeFell;
                run.previousDevourerPoisoned = completed.venomDecisionMade && completed.serpentDefeated &&
                    !completed.poisonFlask && !completed.emptyFlask &&
                    (completed.crackItemsCollected & (1 << (int)CrackContent.EmptyFlask)) != 0;
            }
            return run;
        }

        public static StoryRun Create(CombatantId hero, int seed, CombatantId completedHero = CombatantId.None,
            bool childSaved = false, int completion = 0)
        {
            if (hero != CombatantId.Warrior && hero != CombatantId.Mage) throw new ArgumentOutOfRangeException(nameof(hero));
            var run = new StoryRun { hero = hero, seed = seed, houses = new[] { 0, 1, 2, 3, 4 },
                secondCampaign = completedHero != CombatantId.None && completedHero != hero,
                previousChildSaved = childSaved, completionOrigin = completion };
            var random = new SeededRandomSource(seed);
            for (var i = 4; i > 0; i--)
            {
                var j = random.Next(0, i + 1);
                var value = run.houses[i]; run.houses[i] = run.houses[j]; run.houses[j] = value;
            }
            return run;
        }

        public void EnterHouse(int slot)
        {
            if (page != StoryPage.Village || slot < 0 || slot >= 5) throw new InvalidOperationException("Invalid house entry.");
            activeHouse = houses[slot]; room = false; page = StoryPage.House;
        }

        public bool LeaveHouse()
        {
            if (page != StoryPage.House) throw new InvalidOperationException("No house is open.");
            var fresh = (visited & (1 << activeHouse)) == 0;
            visited |= 1 << activeHouse;
            room = false; page = StoryPage.Village;
            pendingCry = fresh && !secondCampaign && ExploredCount <= 3;
            return pendingCry;
        }

        public bool CollectEquipment()
        {
            if (page != StoryPage.House || !missionLetterRead || equipment ||
                activeHouse != (hero == CombatantId.Warrior ? 0 : 1)) return false;
            equipment = true; return true;
        }

        public bool CollectFood()
        {
            if (page != StoryPage.House || activeHouse != 3 || foodCollected) return false;
            food = foodCollected = true; return true;
        }

        public bool GiveFood()
        {
            if ((page != StoryPage.AfterBattle && page != StoryPage.Food) || Fate != ChildFate.Saved || !food) return false;
            food = false; foodGiven = true; return true;
        }

        public void BeginRescue()
        {
            if (page != StoryPage.Village || (!secondCampaign && ExploredCount == 0))
                throw new InvalidOperationException("The forest is not available.");
            pendingCry = false; page = StoryPage.Approach; dialogue = 0;
        }

        public void ContinueExploration()
        {
            if (page != StoryPage.Village) throw new InvalidOperationException("Not in the village.");
            if (pendingCry && ExploredCount == 3) lastCallDeclined = true;
            pendingCry = false;
        }

        public void Validate()
        {
            if (!StoryEncounter.ValidLootHealing(this) || version != 1 || (hero != CombatantId.Warrior && hero != CombatantId.Mage) ||
                !Enum.IsDefined(typeof(StoryPage), page) || houses == null || houses.Length != 5 ||
                visited < 0 || visited > 31 || activeHouse < -1 || activeHouse > 4 || dialogue < 0 || dialogue > 80 ||
                completionOrigin < 0 || victoryHealth < 0 || victoryHealth > 9999 ||
                rewardAttack < 0 || rewardAttack > 9999 || rewardDefense < 0 || rewardDefense > 9999 || !Enum.IsDefined(typeof(ItemId), reward) ||
                gravesVisited < 0 || gravesVisited > 63 || activeGrave < -1 || activeGrave > 5 || skeletonGraveNumber < 0 || skeletonGraveNumber > 6 || skeletonHealth < 0 || skeletonHealth > 9999 ||
                skeletonScrolls < 0 || skeletonScrolls > 2 || skeletonHorns < 0 || skeletonHorns > 2 || !Enum.IsDefined(typeof(ItemId), skeletonReward) ||
                skeletonAttack < 0 || skeletonAttack > 9999 || skeletonDefense < 0 || skeletonDefense > 9999 ||
                cagesVisited < 0 || cagesVisited > 255 || activeCage < -1 || activeCage > 7 ||
                cauldronsVisited < 0 || cauldronsVisited > 31 || activeCauldron < -1 || activeCauldron > 4 ||
                cracksVisited < 0 || cracksVisited > 63 || crackItemsCollected < 0 || (crackItemsCollected & ~46) != 0 ||
                (crackItemsCollected & ~cracksVisited) != 0 || activeCrack < -1 || activeCrack > 5 ||
                knightHealth < 0 || knightHealth > 9999 || knightScrolls < 0 || knightScrolls > 3 || knightHorns < 0 || knightHorns > 3 ||
                knightAttack < 0 || knightAttack > 9999 || knightDefense < 0 || knightDefense > 9999 || !Enum.IsDefined(typeof(ItemId), knightReward) ||
                werewolfHealth < 0 || werewolfHealth > 9999 || werewolfScrolls < 0 || werewolfScrolls > 4 || werewolfHorns < 0 || werewolfHorns > 4 ||
                werewolfAttack < 0 || werewolfAttack > 9999 || werewolfDefense < 0 || werewolfDefense > 9999 || !Enum.IsDefined(typeof(ItemId), werewolfReward) ||
                specterHealth < 0 || specterHealth > 9999 || specterScrolls < 0 || specterScrolls > 3 || specterHorns < 0 || specterHorns > 3 ||
                mazeHealth < 0 || mazeHealth > 9999 || mazeLocation < MazeLocation.A || mazeLocation > MazeLocation.M ||
                serpentScrolls < 0 || serpentScrolls > 3 || serpentHorns < 0 || serpentHorns > 3 ||
                prisonVisited < 0 || prisonVisited > 31 || prisonOpened < 0 || prisonOpened > 31 || activeCell < -1 || activeCell > 4 ||
                devourerScrolls < 0 || devourerScrolls > 3 || devourerHorns < 0 || devourerHorns > 3 ||
                guardianScrolls < 0 || guardianScrolls > 4 || guardianHorns < 0 || guardianHorns > 4 ||
                libraryVisited < 0 || libraryVisited > 127 || activeShelf < 0 || activeShelf > 6 || vampireHealth < 0 || vampireHealth > 9999 ||
                vampireScrolls < 0 || vampireScrolls > 4 || vampireHorns < 0 || vampireHorns > 4 || guardianHealth < 0 || guardianHealth > 9999)
                throw new ArgumentException("Invalid story checkpoint.");
            var mask = 0;
            foreach (var h in houses) { if (h < 0 || h > 4 || (mask & (1 << h)) != 0) throw new ArgumentException("Invalid house layout."); mask |= 1 << h; }
            var hasGraves = graves != null && graves.Length != 0;
            var hasCages = cages != null && cages.Length != 0;
            var hasCracks = cracks != null && cracks.Length != 0;
            if (mazeTrail != null && mazeTrail.Length != 0)
            {
                if (!mazeStarted || mazeTrail.Length > 5 || mazeTrail[mazeTrail.Length - 1] != mazeLocation)
                    throw new ArgumentException("Invalid maze trail.");
                for (var i = 0; i < mazeTrail.Length; i++)
                    if (mazeTrail[i] < MazeLocation.A || mazeTrail[i] > MazeLocation.M ||
                        (i > 0 && Array.IndexOf(MazeRoutes(mazeTrail[i - 1]), mazeTrail[i]) < 0))
                        throw new ArgumentException("Invalid maze trail.");
            }
            if (mazePassages != 0)
            {
                long allowed = 0;
                for (var from = MazeLocation.A; from < MazeLocation.M; from++)
                    for (var i = 0; i < MazeRoutes(from).Length; i++)
                        allowed |= MazePassageBit(from, i);
                if (!mazeStarted || (mazePassages & ~allowed) != 0)
                    throw new ArgumentException("Invalid maze passages.");
            }
            if ((!secondCampaign && (previousVampireSpared || previousGraveyardExplored || previousDevourerPoisoned || previousLakeLadyMet || villageVampireMet ||
                villageChildMet || villageReunited || secondCampaignBoundary != SecondCampaignStop.None || villageMeeting != VillageMeeting.None)) ||
                (!Enum.IsDefined(typeof(VillageMeeting), villageMeeting)) ||
                !Enum.IsDefined(typeof(ItemId), primordialReward) ||
                (primordialReward != ItemId.None && (!secondCampaign || !vampireDefeated || !villageReunited)) ||
                (villageMeeting == VillageMeeting.Vampire && (page != StoryPage.Village || !previousVampireSpared)) ||
                (villageMeeting == VillageMeeting.Charles && (page != StoryPage.House || activeHouse != 3 || !previousChildSaved)) ||
                (villageMeeting == VillageMeeting.Reunion && (page != StoryPage.Village || !villageVampireMet || !villageChildMet)) ||
                (werewolfBurned && villageReunited) ||
                (knightSpiritFreed && (!secondCampaign || !knightDefeated)) ||
                (villageVampireMet && !previousVampireSpared) || (villageChildMet && !previousChildSaved) ||
                (villageReunited && (!villageVampireMet || !villageChildMet || !crystal)) ||
                (secondCampaign && page is >= StoryPage.CatacombsEntrance and < StoryPage.ReunificationEntrance or StoryPage.VampireDecision) ||
                (secondCampaign && vampireAppeared && (libraryVisited & (1 << 6)) == 0) ||
                (secondCampaignBoundary != SecondCampaignStop.None && !IsSecondCampaignStopAvailable(secondCampaignBoundary)))
                throw new ArgumentException("Invalid second campaign checkpoint.");
            var allowedAllies = RequiredLegionAllies | (CanRecruitWerewolf ? LegionAlly.Werewolf : LegionAlly.None);
            if ((legionAllies & ~allowedAllies) != 0 || (legionAllies & RequiredLegionAllies) != RequiredLegionAllies)
                throw new ArgumentException("Invalid Legion allies checkpoint.");
            if (!Enum.IsDefined(typeof(ShadowDepthsStage), shadowDepths) ||
                (shadowDepths != ShadowDepthsStage.None &&
                    (!secondCampaign || !specterDefeated ||
                     (secondPrison == SecondPrisonStage.Departed ? page < StoryPage.ReunificationEntrance : page != StoryPage.GreaterSpecterAfter) ||
                     secondCampaignBoundary is not (SecondCampaignStop.None or SecondCampaignStop.CrystalBridge))) ||
                (shadowCrystalsCollected & ~ShadowItems) != 0 ||
                (melodyKeepsakes & ~56) != 0 || melodyKeepsakes != 0 && (!secondCampaign || !hasGraves) ||
                HasMelodyFragment(5) && (cagesVisited & (1 << (int)CageContent.Remains)) == 0 ||
                (shadowDepths < ShadowDepthsStage.Cavern && shadowCrystalsCollected != 0) ||
                (HasShadowCrystal(4) != (shadowDepths >= ShadowDepthsStage.Collapse)) ||
                (shadowPotionUsed && !HasShadowCrystal(1)) ||
                ((secondCampaignBoundary == SecondCampaignStop.CrystalBridge) != (KrakenRepelled && secondPrison == SecondPrisonStage.None)))
                throw new ArgumentException("Invalid Shadow Depths checkpoint.");
            if (!Enum.IsDefined(typeof(SecondPrisonStage), secondPrison) ||
                secondHallWhiteKey && (!secondCampaign || (cauldronsVisited & 4) == 0) ||
                secondHallPotionTaken && (!secondCampaign || (cauldronsVisited & 8) == 0) ||
                secondPrison != SecondPrisonStage.None && (!secondCampaign ||
                    (SecondPrisonActive ? page != (bridgeFell ? StoryPage.GreaterSpecterAfter : StoryPage.ReunificationEntrance)
                        : page < StoryPage.ReunificationEntrance) || bridgeFell && !KrakenRepelled) ||
                secondPrisonReleased && (!HasSecondPrisonKey || secondPrison < SecondPrisonStage.Cells) ||
                secondPrisonDevourerDefeated && secondPrison < SecondPrisonStage.Cells ||
                secondPrison == SecondPrisonStage.Rescue && (!secondPrisonDevourerDefeated || !secondPrisonReleased) ||
                secondPrison == SecondPrisonStage.Departed && !secondPrisonDevourerDefeated ||
                secondPrisonIndigoCell != 0 && (secondPrison < SecondPrisonStage.Cells || !bridgeFell ||
                    !HasShadowCrystal(5) || secondPrisonIndigoCell is not (3 or 4)) ||
                secondPrisonHealth < 0 || (secondPrisonHealth > 0) != (secondPrisonDevourerDefeated || secondPrisonPotion) ||
                secondPrisonPotion && (!bridgeFell || secondPrison < SecondPrisonStage.Cells) ||
                secondPrisonScrolls is < 0 or > 2 || secondPrisonHorns is < 0 or > 2 ||
                secondPrisonHealth == 0 && (secondPrisonScrolls != 0 || secondPrisonHorns != 0 || secondPrisonGuardianArmed))
                throw new ArgumentException("Invalid second prison checkpoint.");
            var atFinale = page >= StoryPage.PassageIntro;
            StoryFinale.ValidateCheckpoint(this, atFinale);
            var atTower = page is StoryPage.TowerEntrance or StoryPage.TowerPuzzle or StoryPage.TowerPortal;
            var beyondTower = atFinale && !finaleShortcut;
            var afterGuardian = page is StoryPage.GuardianAfter or StoryPage.TreasureExplore or StoryPage.TreasureFinished ||
                (atTower || beyondTower) && guardianResolved;
            if ((page == StoryPage.TowerPuzzle ? towerLayout <= SolvedTowerLayout || towerLayout >= TowerPlaces[^1] * TowerPaintingCount : towerLayout != SolvedTowerLayout) ||
                ((atTower || atFinale) && (goldKey || greenKey || (atTower && dialogue != 0) ||
                    (bridgeFell ? !guardianResolved : !vampireDefeated))))
                throw new ArgumentException("Invalid tower checkpoint.");
            var atGuardian = page == StoryPage.GuardianQuestions || page == StoryPage.GuardianJudgment || page == StoryPage.GuardianBattle || afterGuardian;
            if (guardianAnswers != null)
            {
                if (guardianAnswers.Length > GuardianQuestionCount) throw new ArgumentException("Invalid guardian answers.");
                foreach (var answer in guardianAnswers) if (answer < 0 || answer > 2) throw new ArgumentException("Invalid guardian answer.");
            }
            var hasLibrary = libraryShelves != null && libraryShelves.Length != 0;
            var atLibrary = page == StoryPage.LibraryEntrance || page == StoryPage.Library || page == StoryPage.LibraryShelf || page == StoryPage.LibraryTable ||
                page == StoryPage.VampireIntro || page == StoryPage.VampireBattle || page == StoryPage.VampireAfter || page == StoryPage.VampireDecision ||
                page == StoryPage.LibraryExit || page == StoryPage.AnteroomAfterLibrary || (!bridgeFell && (page == StoryPage.ReunificationEntrance || page == StoryPage.TreasureEntrance || atGuardian || atTower || atFinale));
            if (hasLibrary)
            {
                if (libraryShelves.Length != 7) throw new ArgumentException("Invalid library layout.");
                mask = 0; foreach (var shelf in libraryShelves)
                { if (shelf < 0 || shelf > 6 || (mask & (1 << shelf)) != 0) throw new ArgumentException("Invalid library layout."); mask |= 1 << shelf; }
            }
            var atPrison = !secondCampaign && (page == StoryPage.SoulsPrison || page == StoryPage.SoulsCell || page == StoryPage.PrisonerIntro || page == StoryPage.DevourerIntro ||
                page == StoryPage.DevourerChoice || page == StoryPage.DevourerLastLine || page == StoryPage.DevourerBattle || page == StoryPage.DevourerAfter ||
                ((page == StoryPage.ReunificationEntrance || page == StoryPage.TreasureEntrance || atGuardian) && bridgeFell));
            var atMaze = page == StoryPage.MindMazeAcid || page == StoryPage.MindMaze || page == StoryPage.MindMazeGameOver ||
                page == StoryPage.SerpentariumEntrance || page == StoryPage.SoulsPrisonEntrance || page == StoryPage.SerpentariumBattle || page == StoryPage.SerpentariumAfter || atPrison;
            var afterCollapse = page == StoryPage.CatacombsCollapse || page == StoryPage.MindMazeEntrance || atMaze;
            var afterSpecter = page == StoryPage.GreaterSpecterAfter || (secondCampaign && bridgeFell && secondPrison == SecondPrisonStage.Departed) || page == StoryPage.CatacombsEntrance ||
                page == StoryPage.CatacombsCracks || page == StoryPage.CatacombsCrack || afterCollapse;
            var onAlternativePath = page == StoryPage.BridgeFall || page == StoryPage.LakeOfTears || page == StoryPage.WanderersStairs ||
                page == StoryPage.GreaterSpecterIntro || page == StoryPage.GreaterSpecterBattle || afterSpecter;
            if (hasCracks)
            {
                if (cracks.Length != 6) throw new ArgumentException("Invalid crack layout.");
                mask = 0;
                foreach (var crack in cracks)
                { if (crack < 0 || crack > 5 || (mask & (1 << crack)) != 0) throw new ArgumentException("Invalid crack layout."); mask |= 1 << crack; }
            }
            if (hasCages)
            {
                if (cages.Length != 7) throw new ArgumentException("Invalid cage layout.");
                mask = 0;
                foreach (var cage in cages)
                { if (cage < 0 || cage > 7 || cage == (int)CageContent.BlueKey || (mask & (1 << cage)) != 0) throw new ArgumentException("Invalid cage layout."); mask |= 1 << cage; }
            }
            if (hasGraves)
            {
                if (graves.Length != 6 || skeletonTrigger < 3 || skeletonTrigger > 6) throw new ArgumentException("Invalid grave layout.");
                mask = 0; var lucy = -1; var samuel = -1;
                for (var i = 0; i < 6; i++)
                {
                    var value = graves[i];
                    var maximum = skeletonAppeared && skeletonGraveNumber != 0 ? (int)GraveContent.Skeleton : (int)GraveContent.Empty;
                    if (value < 0 || value > maximum || (mask & (1 << value)) != 0) throw new ArgumentException("Invalid grave layout.");
                    mask |= 1 << value;
                    if (value == 0) lucy = i; else if (value == 1) samuel = i;
                }
                if (lucy >= 0 && samuel >= 0 && !(Math.Abs(lucy - samuel) == 3 || (lucy / 3 == samuel / 3 && Math.Abs(lucy - samuel) == 1)))
                    throw new ArgumentException("Letters must be adjacent.");
                if ((lucy < 0 || samuel < 0) && (!skeletonAppeared || skeletonGraveNumber == 0))
                    throw new ArgumentException("Missing grave letter.");
                if (skeletonGraveNumber != 0)
                {
                    var skeletonGrave = (GraveContent)graves[skeletonGraveNumber - 1];
                    var validGrave = skeletonAppeared
                        ? skeletonGrave == GraveContent.Skeleton ||
                            KeepSurprisedGraveContents && (mask & (1 << (int)GraveContent.Skeleton)) == 0
                        : skeletonGrave == GraveContent.Empty;
                    if (!validGrave) throw new ArgumentException("Invalid skeleton grave.");
                }
            }
            if ((page == StoryPage.House && activeHouse < 0) ||
                (room && (page != StoryPage.House || activeHouse < 2)) ||
                (food && (!foodCollected || foodGiven)) || (foodGiven && (!foodCollected || (secondCampaign ? FirstOpponent != CombatantId.LesserSpecter : Fate != ChildFate.Saved))) ||
                (lastCallDeclined && ExploredCount < 3) || (crystal && (secondCampaign ? !villageReunited && !foodGiven : Fate != ChildFate.Saved)) ||
                (pendingCry && (page != StoryPage.Village || secondCampaign || ExploredCount < 1 || ExploredCount > 3)) ||
                (!hasGraves && (gravesVisited != 0 || skeletonTrigger != 0 || skeletonGraveNumber != 0 || skeletonAppeared || skeletonDefeated)) ||
                (skeletonGraveNumber != 0 && !crystal && !skeletonAppeared) ||
                ((int)page >= (int)StoryPage.Graveyard && !hasGraves) ||
                ((int)page >= (int)StoryPage.ColdForest && (reward == ItemId.None || victoryHealth <= 0 || rewardAttack <= 0)) ||
                (page == StoryPage.Grave && (!hasGraves || activeGrave < 0 || (gravesVisited & (1 << activeGrave)) == 0)) ||
                (skeletonAppeared && (activeGrave < 0 || (!crystal && GraveOpponent == CombatantId.Skeleton && GravesExplored < skeletonTrigger - 1))) ||
                (hasGraves && !skeletonAppeared && skeletonGraveNumber == 0 && GravesExplored >= skeletonTrigger) ||
                ((page == StoryPage.SkeletonEmergence || page == StoryPage.SkeletonBattle) && (!skeletonAppeared || skeletonDefeated)) ||
                ((page == StoryPage.SkeletonLetter || page == StoryPage.SkeletonReward || page == StoryPage.Castle || page == StoryPage.SkeletonFinished) && !skeletonDefeated) ||
                (skeletonDefeated && (!skeletonAppeared || skeletonHealth <= 0)) ||
                (!skeletonDefeated && (skeletonHealth != 0 || skeletonScrolls != 0 || skeletonHorns != 0 || skeletonGuardianArmed)) ||
                (page == StoryPage.SkeletonReward && skeletonReward != ItemId.None) ||
                (goblinExperience && reward == ItemId.None) || (skeletonExperience && skeletonReward == ItemId.None) ||
                (skeletonReward != ItemId.None && !skeletonDefeated) || (castleSeen && skeletonReward == ItemId.None) ||
                ((page == StoryPage.Castle || page == StoryPage.SkeletonFinished) && skeletonReward == ItemId.None) ||
                (!hasCages && (cagesVisited != 0 || activeCage != -1 || bridgeFell || redKey || blueKey || flint || mirrorShield || amethystAmulet || iceBlast || forbiddenGuillotine || crowScared || knightDefeated)) ||
                ((int)page < (int)StoryPage.Bridge && (cagesVisited != 0 || redKey || blueKey || flint || mirrorShield || amethystAmulet || iceBlast || forbiddenGuillotine || crowScared || knightDefeated)) ||
                ((int)page >= (int)StoryPage.Bridge && (!hasCages || skeletonReward == ItemId.None)) ||
                (page == StoryPage.Anteroom && !knightDefeated) ||
                (anteroomTalked && !knightDefeated) ||
                (!knightDefeated && (knightHealth != 0 || knightScrolls != 0 || knightHorns != 0 || knightGuardianArmed || knightReward != ItemId.None || knightAttack != 0 || knightDefense != 0)) ||
                (!werewolfDefeated && (werewolfHealth != 0 || werewolfScrolls != 0 || werewolfHorns != 0 || werewolfGuardianArmed || werewolfReward != ItemId.None || werewolfAttack != 0 || werewolfDefense != 0)) ||
                (knightReward != ItemId.None && (!knightDefeated || knightHealth <= 0 || knightAttack <= 0)) ||
                (werewolfReward != ItemId.None && (!werewolfDefeated || werewolfHealth <= 0 || werewolfAttack <= 0)) ||
                (page == StoryPage.KnightBattle && knightDefeated) || (page == StoryPage.KnightReward && (!knightDefeated || knightHealth <= 0 || knightReward != ItemId.None)) ||
                (!knightDefeated && (cauldronsVisited != 0 || werewolfAppeared || werewolfDefeated || purpleKey || woodenStake || werewolfBurned || hallIntroSeen)) ||
                (cauldronsVisited != 0 && !redKey && !purpleKey && !greenKey && !atLibrary) ||
                ((page == StoryPage.CarnalHall || page == StoryPage.Cauldron || page == StoryPage.WerewolfBattle ||
                    page == StoryPage.WerewolfReward || page == StoryPage.WerewolfEmergence) && (!knightDefeated || knightReward == ItemId.None || (!redKey && !purpleKey))) ||
                (page == StoryPage.Cauldron ? activeCauldron < 0 || (cauldronsVisited & (1 << activeCauldron)) == 0 : activeCauldron != -1) ||
                (werewolfDefeated && (!werewolfAppeared || werewolfHealth <= 0 || knightReward == ItemId.None)) || (werewolfBurned && (!werewolfDefeated || !flint)) ||
                (purpleKey && (redKey || (cauldronsVisited & (1 << 4)) == 0)) ||
                (woodenStake && (cauldronsVisited & (1 << 1)) == 0) ||
                ((page == StoryPage.WerewolfBattle || page == StoryPage.WerewolfReward || page == StoryPage.WerewolfEmergence) && !werewolfAppeared) ||
                (page == StoryPage.WerewolfEmergence && werewolfDefeated) ||
                (page == StoryPage.WerewolfBattle && werewolfDefeated) || (page == StoryPage.WerewolfReward && !werewolfDefeated) ||
                (page == StoryPage.WerewolfReward && werewolfReward != ItemId.None) ||
                (page == StoryPage.CarnalHall && werewolfDefeated && werewolfReward == ItemId.None) ||
                (page == StoryPage.BridgeCage ? activeCage < 0 || (cagesVisited & (1 << activeCage)) == 0 : activeCage != -1) ||
                (bridgeFell != onAlternativePath) ||
                (bridgeThrewIntoCourtyard && (!secondCampaign || page != StoryPage.Courtyard || CagesExplored == 0)) ||
                (!specterDefeated && (specterHealth != 0 || specterScrolls != 0 || specterHorns != 0 || specterGuardianArmed)) ||
                (specterDefeated != afterSpecter) || (specterDefeated && specterHealth <= 0) ||
                (!hasCracks && (cracksVisited != 0 || crackItemsCollected != 0 || activeCrack != -1 || whiteKey || indigoKey || emptyFlask || healingPotion)) ||
                ((page == StoryPage.CatacombsCracks || page == StoryPage.CatacombsCrack || afterCollapse) && !hasCracks) ||
                (page == StoryPage.CatacombsCrack ? activeCrack < 0 || (cracksVisited & (1 << activeCrack)) == 0 : activeCrack != -1) ||
                (page == StoryPage.CatacombsCracks && CracksExplored >= 5) ||
                (afterCollapse && CracksExplored < 2) ||
                (!mazeStarted && (mazeHealth != 0 || mazeLocation != MazeLocation.A)) ||
                (mazeStarted != atMaze) ||
                (mazeStarted && ((page == StoryPage.MindMazeGameOver) != (mazeHealth == 0))) ||
                ((page == StoryPage.SerpentariumEntrance || page == StoryPage.SoulsPrisonEntrance || page == StoryPage.SerpentariumBattle || page == StoryPage.SerpentariumAfter || atPrison) && mazeLocation != MazeLocation.M) ||
                (!serpentDefeated && (serpentScrolls != 0 || serpentHorns != 0 || serpentGuardianArmed || poisonFlask)) ||
                (serpentDefeated && (page != StoryPage.SerpentariumAfter && page != StoryPage.SoulsPrisonEntrance && !atPrison)) ||
                (page == StoryPage.SerpentariumAfter && !serpentDefeated) ||
                (poisonFlask && (emptyFlask || (crackItemsCollected & (1 << (int)CrackContent.EmptyFlask)) == 0)) ||
                (whiteKey && (crackItemsCollected & (1 << (int)CrackContent.WhiteKey)) == 0) ||
                (indigoKey && (crackItemsCollected & (1 << (int)CrackContent.IndigoKey)) == 0) ||
                (emptyFlask && (crackItemsCollected & (1 << (int)CrackContent.EmptyFlask)) == 0) ||
                (healingPotion && (crackItemsCollected & (1 << (int)CrackContent.HealingPotion)) == 0) ||
                (!atPrison && (prisonVisited != 0 || prisonOpened != 0 || activeCell != -1 || prisonerEncountered || (!atLibrary && secondPrisonIndigoCell == 0 && (arcaneLightning || secretRiposte)) ||
                    venomDecisionMade || devourerDefeated || devourerScrolls != 0 || devourerHorns != 0 || devourerGuardianArmed)) ||
                (atPrison && (prisonOpened & (1 << 1)) == 0) ||
                ((prisonOpened & ~(prisonVisited | (1 << 1))) != 0) ||
                ((prisonOpened & (1 << 2)) != 0 && (prisonOpened & (1 << 3)) != 0) ||
                (whiteKey && (prisonOpened & 1) != 0) || (indigoKey && (prisonOpened & 12) != 0) ||
                (page == StoryPage.SoulsCell ? activeCell < 0 || (prisonVisited & (1 << activeCell)) == 0 : activeCell != -1) ||
                (arcaneLightning && (hero != CombatantId.Mage || ((prisonOpened & (1 << 3)) == 0 && secondPrisonIndigoCell != 4 && (libraryVisited & (1 << 4)) == 0))) ||
                (secretRiposte && (hero != CombatantId.Warrior || ((prisonOpened & (1 << 2)) == 0 && secondPrisonIndigoCell != 3 && (libraryVisited & (1 << 5)) == 0))) ||
                ((page == StoryPage.PrisonerIntro || page == StoryPage.DevourerIntro || page == StoryPage.DevourerChoice || page == StoryPage.DevourerLastLine ||
                    page == StoryPage.DevourerBattle || page == StoryPage.DevourerAfter) && (!prisonerEncountered || (prisonVisited & (1 << 4)) == 0)) ||
                (prisonerEncountered && (prisonVisited & (1 << 4)) == 0) || (venomDecisionMade && !prisonerEncountered) ||
                ((page == StoryPage.DevourerLastLine || page == StoryPage.DevourerBattle || page == StoryPage.DevourerAfter || devourerDefeated) && !venomDecisionMade) ||
                (!devourerDefeated && (devourerScrolls != 0 || devourerHorns != 0 || devourerGuardianArmed || (prisonOpened & (1 << 4)) != 0)) ||
                (devourerDefeated && (page != StoryPage.DevourerAfter && page != StoryPage.SoulsPrison && page != StoryPage.SoulsCell &&
                    page != StoryPage.ReunificationEntrance && page != StoryPage.TreasureEntrance && !atGuardian)) ||
                (atGuardian && (guardianAnswers == null || (bridgeFell ? !(secondCampaign ? secondPrisonDevourerDefeated : devourerDefeated) : !vampireDefeated))) ||
                (page == StoryPage.GuardianQuestions && guardianAnswers.Length >= GuardianQuestionCount) ||
                (atGuardian && page != StoryPage.GuardianQuestions && guardianAnswers.Length != GuardianQuestionCount) ||
                (!atGuardian && guardianAnswers != null && guardianAnswers.Length != 0) ||
                (guardianResolved != afterGuardian) ||
                (!guardianDefeated && (guardianScrolls != 0 || guardianHorns != 0 || guardianGuardianArmed)) ||
                (guardianDefeated && (!guardianResolved || GuardianPath() == GuardianDisposition.Pragmatic)) ||
                (guardianResolved && !guardianDefeated && GuardianPath() != GuardianDisposition.Pragmatic) ||
                (page == StoryPage.GuardianBattle && GuardianPath() == GuardianDisposition.Pragmatic) ||
                (page == StoryPage.GuardianAfter && !guardianDefeated) ||
                (legendaryCollected && (!guardianResolved || !LegendaryAvailable)) ||
                (atLibrary && (!hasLibrary || bridgeFell || !werewolfDefeated || werewolfReward == ItemId.None)) ||
                (!hasLibrary && (libraryVisited != 0 || goldKey || greenKey || ebonyKey || bestiary || vampireAppeared || vampireDefeated || vampireKilled)) ||
                (page == StoryPage.LibraryShelf && (libraryVisited & (1 << activeShelf)) == 0) ||
                (goldKey && (libraryVisited & (1 << 1)) == 0) || (bestiary && (libraryVisited & (1 << 6)) == 0) ||
                (vampireAppeared && (!hasLibrary || vampireHealth <= 0)) || (vampireDefeated && !vampireAppeared) ||
                (vampireKilled && !vampireDefeated) ||
                ((page == StoryPage.VampireIntro || page == StoryPage.VampireBattle) && (!vampireAppeared || vampireDefeated)) ||
                ((page == StoryPage.VampireAfter || page == StoryPage.VampireDecision || page == StoryPage.LibraryExit || page == StoryPage.AnteroomAfterLibrary) && !vampireDefeated) ||
                (page == StoryPage.DevourerAfter && !devourerDefeated) ||
                (page == StoryPage.DevourerBattle && devourerDefeated) ||
                (redKey && (cagesVisited & (1 << (int)CageContent.RedKey)) == 0) ||
                (blueKey && (cagesVisited & (1 << (int)CageContent.BlueKey)) == 0) ||
                (flint && (cagesVisited & (1 << (int)CageContent.Flint)) == 0) ||
                (mirrorShield && (hero != CombatantId.Warrior || (cagesVisited & (1 << (int)CageContent.MirrorShield)) == 0)) ||
                (amethystAmulet && (hero != CombatantId.Mage || (cagesVisited & (1 << (int)CageContent.LetterAndAmulet)) == 0)) ||
                (iceBlast && (hero != CombatantId.Mage || (cagesVisited & (1 << (int)CageContent.IceBlast)) == 0)) ||
                (forbiddenGuillotine && (hero != CombatantId.Warrior || (cagesVisited & (1 << (int)CageContent.ForbiddenGuillotine)) == 0)) ||
                (crowScared && (cagesVisited & (1 << (int)CageContent.MirrorShield)) == 0))
                throw new ArgumentException("Inconsistent story checkpoint.");
        }
    }

}

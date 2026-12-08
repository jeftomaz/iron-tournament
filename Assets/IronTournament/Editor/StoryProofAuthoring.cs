#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using IronTournament.Bootstrap;
using IronTournament.Content;
using IronTournament.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace IronTournament.Editor
{
    public static class StoryProofAuthoring
    {
        private const string Art = "Assets/IronTournament/Art/Backgrounds_new/Village/";
        private const string Objects = "Assets/IronTournament/Art/Objects/";
        private const string Items = Objects + "items/";
        private const string Keys = Objects + "Ruin_keys/";
        private const string Potions = Objects + "Potions/";
        private const string Forest = "Assets/IronTournament/Art/Backgrounds_new/bone_forest/";
        private const string Castle = "Assets/IronTournament/Art/Backgrounds_new/castle_entrance/";
        private const string Anteroom = "Assets/IronTournament/Art/Backgrounds_new/ephemeral_anteroom/";
        private const string Hall = "Assets/IronTournament/Art/Backgrounds_new/carnal_hall/";
        private const string Ruins = "Assets/IronTournament/Art/Backgrounds_new/fallen_ruins/";
        private const string Catacombs = "Assets/IronTournament/Art/Backgrounds_new/despair_catacombs/";
        private const string Maze = "Assets/IronTournament/Art/Backgrounds_new/minds_labytinth/";
        private const string Prison = "Assets/IronTournament/Art/Backgrounds_new/souls_prison/";
        private const string Treasure = "Assets/IronTournament/Art/Backgrounds_new/treasure_room/";
        private const string Library = "Assets/IronTournament/Art/Backgrounds_new/live_library/";
        private const string Tower = "Assets/IronTournament/Art/Backgrounds_new/tower_of_doom/";
        private const string Data = "Assets/IronTournament/Content/Story/";
        public const string ScenePath = "Assets/Scenes/StoryProof.unity";

        [MenuItem("Iron Tournament/Prepare story proof")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Data);
            AssetDatabase.Refresh();
            var content = AssetDatabase.LoadAssetAtPath<StoryContent>(Data + "StoryProof.asset");
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<StoryContent>();
                AssetDatabase.CreateAsset(content, Data + "StoryProof.asset");
            }
            content.warrior = Load<CombatantDefinition>("Assets/IronTournament/Content/Warrior.asset");
            content.mage = Load<CombatantDefinition>("Assets/IronTournament/Content/Mage.asset");
            content.goblin = Load<EncounterDefinition>("Assets/IronTournament/Content/GoblinEncounter.asset");
            content.opening = Import("opening_title_image", false, "Assets/IronTournament/Art/Backgrounds_new/");
            content.campaignTitle = content.opening;
            const string characters = "Assets/IronTournament/Art/Characters/";
            content.warriorCloseUps = Array.ConvertAll(new[] { "warrior_standard_close_up", "warrior_caos_sword_close_up", "warrior_morror_shield_close_up", "warrior_sword_shield_close_up", "warrior_excelsior_armor" }, name => Import(name, false, characters + "Warrior/Close_Ups/"));
            content.mageCloseUps = Array.ConvertAll(new[] { "mage_standard_close_up", "mage_flame_cloak_close_up", "mage_apocalypse_grimoir_close_up" }, name => Import(name, false, characters + "Mage/close_ups/"));
            content.goblinCloseUp = Import("goblin_close_up", false, characters + "Goblin/");
            content.childCloseUp = Import("village_child_close_up", false, characters + "Village_Child/");
            content.skeletonCloseUp = LargestSprite(characters + "Skeleton/skeleton_close_up.png");
            content.lesserSpecterCloseUp = LargestSprite(characters + "LessesSpecter/lesser_spectre_close_up.png");
            content.knightCloseUp = LargestSprite(characters + "Knight/knight_close_up.png");
            content.lakeLadyCloseUp = Import("lady_of_the_lake_close_up", false, characters + "Lady_of_the_lake/");
            content.forestCloseUp = Import("forest_cold_close_up", false, Forest);
            content.letterOpened = Import("letter_opened", false, Items);
            content.graveObjects = Array.ConvertAll(new[] { "letter_front", "letter_front", "rosary_flowers", "doll", "skeleton_human_cat" }, name => Import(name, false, Items));
            content.skeleton = Load<EncounterDefinition>("Assets/IronTournament/Content/SkeletonEncounter.asset");
            content.village = Background("village_close");
            content.distantVillage = Background("village_distant_view");
            content.forestPath = Import("swamp_floaded_path", false, Forest);
            content.swamp = Import("swamp_clearing", false, Forest);
            content.coldForest = Import("forest_cold_closed", false, Forest);
            content.coldClearing = Import("forest_cold_clearing_distant", false, Forest);
            content.skeletonHand = Import("forest_cold_skeleton_hand", false, Forest);
            content.coffin = Import("coffin_opened_straight_view", false, Forest);
            content.mountain = Import("forest_cold_mountain_view", false, Forest);
            content.grave = Import("forest_child_grave", true, Items);
            var rooms = new[] { "house_caos_sword", "house_flame_cloak", "house_bloodstein_living_room", "house_cauldron_living_room", "house_blood_circle_living_room" };
            content.houses = Array.ConvertAll(rooms, Background);
            content.bedrooms = Array.ConvertAll(new[] { "house_bloodstein_bedroom", "house_cauldron_bedroom", "house_blood_circle_bedroom" }, Background);
            content.child = CharacterPose("Village_Child/scared", "west");
            content.childSaved = CharacterPose("Village_Child/Idle", "west");
            content.villageEmbrace = LargestSprite(characters + "Village_Child/vampire_child_embrace.png");
            content.childHurt = CharacterPose("Village_Child/hurted", "south");
            content.childDead = CharacterPose("Village_Child/dead", "south");
            content.goblinDead = CharacterPose("Goblin/Static/Dead", "south");
            content.skeletonDead = CharacterPose("Skeleton/Static/Dead", "south");
            content.skeletonGraveyard = Import("forest_cold_clearing_graveyard", false, Forest);
            content.knightCombat = LargestSprite(Castle + "caslte_entrance_combat_knight_background.png");
            content.werewolfCombat = LargestSprite(Hall + "carnal_hall_combat_werewolf_combat.png");
            content.serpentCombat = LargestSprite(Maze + "minds_labyrinth_combat_serpentarium_background.png");
            content.devourerCombat = LargestSprite(Prison + "souls_prison_combat_human_devour_background.png");
            content.devourerVenomCombat = LargestSprite(Prison + "souls_prison_combat_human_devour_acid_dammaged_background.png");
            content.guardianCombat = LargestSprite(Treasure + "treasure_room_combat_treasure_guardian_background.png");
            content.vampireCombat = LargestSprite(Library + "live_library_combat_vampire_background.png");
            content.goblinCombat = LargestSprite(Forest + "forest_combat_goblin_background.png");
            content.skeletonCombat = LargestSprite(Forest + "forest_combat_skeleton_background.png");
            content.skeletonPose = Existing("Skeleton", "south-west");
            content.goblinPoses = new[] { Existing("Goblin", "east"), Existing("Goblin", "west"), Existing("Goblin", "south-west") };
            content.combatantArt = CombatantArtSets();
            SetSceneItemArt(content);
            SetSecondCampaignArt(content);
            content.warriorPoses = content.Art(CombatantId.Warrior).idle;
            content.magePoses = content.Art(CombatantId.Mage).idle;
            content.script = Load<TextAsset>(Data + "story-script.json");
            EditorUtility.SetDirty(content); AssetDatabase.SaveAssets();

            // This scene is isolated from the existing campaign demonstration and its tests.
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("StoryProof");
                var controller = root.AddComponent<StoryProofController>();
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            var proofScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var proof = UnityEngine.Object.FindFirstObjectByType<StoryProofController>();
            var serialized = new SerializedObject(proof);
            serialized.FindProperty("content").objectReferenceValue = Load<StoryContent>(Data + "StoryProof.asset");
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(proof);
            EditorSceneManager.MarkSceneDirty(proofScene);
            EditorSceneManager.SaveScene(proofScene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Battle.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("Story proof prepared: " + ScenePath);
        }

        public static void PrepareContinuation()
        {
            AssetDatabase.Refresh();
            var content = Load<StoryContent>(Data + "StoryProof.asset");
            content.knight = Load<EncounterDefinition>("Assets/IronTournament/Content/KnightEncounter.asset");
            content.werewolf = Load<EncounterDefinition>(Data + "WerewolfStoryEncounter.asset");
            content.bridge = Import("caslte_bridge_close_view", false, Castle);
            content.bridgeFar = Import("caslte_bridge_far_view", false, Castle);
            content.cageInterior = Import("caslte_bridge_opened_cage", false, Castle);
            content.cages = Array.ConvertAll(new[] { "caslte_bridge_cage_one_remains", "caslte_bridge_cage_two_letter_amulet_taken",
                "caslte_bridge_cage_three_red_key_taken", "caslte_bridge_cage_four_mirror_shield_taken", "caslte_bridge_cage_five_flint" },
                name => Import(name, false, Items));
            content.bridgeLetterAmulet = Load<Sprite>(Items + "caslte_bridge_cage_two_letter_amulet.png");
            content.bridgeCrow = Load<Sprite>(Items + "caslte_bridge_cage_four_mirror_shield_hidden.png");
            content.bridgeShield = Load<Sprite>(Items + "caslte_bridge_cage_four_mirror_shield_visible.png");
            content.courtyard = Import("castle_countryard_doorway", false, Castle);
            content.courtyardEntrance = Import("castle_countryard_entrance", false, Castle);
            content.courtyardStatue = Import("castle_countryard_statue", false, Castle);
            content.courtyardBattle = Import("castle_countryard_doorway_battle", false, Castle);
            content.anteroom = Import("ephemeral_anteroom_closed_door", false, Anteroom);
            content.anteroomEntrance = Import("ephemeral_anteroom_entrance", false, Anteroom);
            content.anteroomInside = Import("ephemeral_anteroom_inside", false, Anteroom);
            content.anteroomStatue = Import("ephemeral_anteroom_statue", false, Anteroom);
            content.anteroomOpenedDoor = Import("ephemeral_anteroom_opened_door", false, Anteroom);
            content.hall = Import("castle_carnal_hall", false, Hall);
            content.hallCreatures = LargestSprite(Hall + "castle_carnal_hall_creatures.png");
            content.hallCeiling = LargestSprite(Hall + "castle_carnal_hall_celling.png");
            content.hallExit = LargestSprite(Hall + "castle_carnal_hall_exiting.png");
            content.hallCreature = LargestSprite(Hall + "castle_carnal_hall_curled_creature.png");
            content.hallRemains = LargestSprite(Items + "castle_carnal_hall_mortal_remains.png");
            content.hallChainedRemains = LargestSprite(Items + "castle_carnal_hall_mortal_remains_chained.png");
            content.cauldrons = Import("castle_carnal_hall_cauldrons", false, Hall);
            content.cauldronContents = Array.ConvertAll(new[] { "castle_carnal_hall_cauldron_mortal_mixture", "castle_carnal_hall_cauldron_wooden_stake_taken",
                "castle_carnal_hall_cauldron_rats", "castle_carnal_hall_cauldron_empty", "castle_carnal_hall_cauldron_purple_key_taken" },
                name => Import(name, false, Hall));
            content.knightPose = Existing("Knight", "south-west");
            content.werewolfPose = Existing("Werewolf", "south-west");
            content.werewolfDead = Load<Sprite>("Assets/IronTournament/Art/Characters/Werewolf/Static/Dead/rotations/south.png");
            content.lakeNight = Load<Sprite>(Ruins + "fallen_ruins_lake_night.png");
            content.lakeMorning = Load<Sprite>(Ruins + "fallen_ruins_lake_lady.png");
            content.lakeLady = CharacterPose("Lady_of_the_lake/Idle", "west");
            content.ruinsPath = Load<Sprite>(Ruins + "fallen_ruins_path_afar.png");
            content.ruinsBones = Load<Sprite>(Ruins + "fallen_ruins_pth_bones.png");
            content.ruinsClearing = Load<Sprite>(Ruins + "fallen_ruins_stone_clearing.png");
            content.ruinsCombat = LargestSprite(Ruins + "fallen_ruins_combat_greater_spectre_background.png");
            content.ruinsStairs = Load<Sprite>(Ruins + "fallen_ruins_starway.png");
            content.ruinsCave = Load<Sprite>(Ruins + "fallen_ruins_cave_entrance.png");
            content.ruinsSpiral = LargestSprite(Ruins + "fallen_ruins_stone_clearing_staircase.png");
            content.ruinsSpiralDepths = LargestSprite(Ruins + "fallen_ruins_stone_clearing_staircase_depths.png");
            content.ruinsStoneLeft = LargestSprite(Ruins + "fragments/stone_fragment_1.png");
            content.ruinsStoneRight = LargestSprite(Ruins + "fragments/stone_fragment_2.png");
            content.greaterSpecter = Load<CombatantDefinition>("Assets/IronTournament/Content/GreaterSpecter.asset");
            content.wanderingGhost = CharacterPose("Medium_Spectre/Idle", "south-west");
            content.wanderingGhostFacingHero = CharacterPose("Medium_Spectre/Idle", "west");
            content.primordialBat = CharacterPose("Primordial_Bat/Attacking", "south-west");
            content.specterShock = CharacterPose("GreaterSpecter/Shock_Wave", "south-west");
            const string characters = "Assets/IronTournament/Art/Characters/";
            content.mediumSpecterCloseUp = LargestSprite(characters + "Medium_Spectre/medium_spectre_close_up.png");
            content.greaterSpecterCloseUp = LargestSprite(characters + "GreaterSpecter/greater_spectre_close_up.png");
            content.devourerCloseUp = LargestSprite(characters + "HumanDevourer/Close_Ups/human_devourer_standard_close_up.png");
            content.devourerAcidCloseUp = LargestSprite(characters + "HumanDevourer/Close_Ups/human_devourer_acid_damaged_close_up.png");
            content.catacombsScenes = Array.ConvertAll(new[] { "despair_catacombs_dark_hall_wall_cracks", "despair_catacombs_dark_hall_faces",
                "Glowing Fissures in the Vine-Covered Corridor", "despair_catacombs_crack_closeup", "despair_catacombs_landslide" },
                name => Load<Sprite>(Catacombs + name + ".png"));
            content.crackItems = new[] { Load<Sprite>(Items + "despair_catacombs_dairy_closed.png"),
                Load<Sprite>(Keys + "white_key.png"),
                Load<Sprite>(Potions + "small_health_potion.png"),
                LargestSprite(Potions + "despair_catacombs_empty_flask.png"),
                LargestSprite(Items + "despair_catacombs_sleeping_snake.png"),
                Load<Sprite>(Keys + "blue_key.png") };
            content.crackSkeleton = Load<Sprite>(Items + "despair_catacombs_traped_skeleton.png");
            content.mazeScenes = Array.ConvertAll(new[] { "entrance_two_tunnels", "entrance_three_tunnels", "entrance_four_tunnels",
                "entrance_two_tunnels_exit", "tunnel_dead_end" }, name => Load<Sprite>(Maze + name + ".png"));
            content.serpentarium = Load<CombatantDefinition>("Assets/IronTournament/Content/Serpentarium.asset");
            content.serpentScenes = Array.ConvertAll(new[] { "serpentarium_chamber_dark", "serpentarium_chamber_medium", "serpentarium_chamber_light" },
                name => Load<Sprite>(Maze + name + ".png"));
            content.prisonScenes = new[]
            {
                Prison + "entrance_hall", Prison + "vertical_prision_wide_view", Items + "cell_gate_locked", Prison + "cell_no_hero",
                Prison + "cell_bones", Prison + "cell_secret_riposta", Prison + "cell_arcane_lightning", Prison + "cell_survivor",
                Prison + "souls_prision_prisioner_sitting", Prison + "souls_prision_prisioner_standing",
                Prison + "vertical_prision_wide_view_damaged_exit_gate", Prison + "exit_stairway"
            }.Select(path => LargestSprite(path + ".png")).ToArray();
            content.openCellGate = LargestSprite(Items + "cell_gate_opened.png");
            content.ripostePage = LargestSprite(Items + "page_secret_riposta.png");
            content.lightningScroll = LargestSprite(Items + "scroll_arcane_lightning.png");
            content.humanDevourer = Load<CombatantDefinition>("Assets/IronTournament/Content/HumanDevourer.asset");
            content.treasureScenes = Array.ConvertAll(new[] { "treasure_room_view_wide", "treasure_room_view_circle", "treasure_room_view_circle_mask",
                "treasure_room_view_circle_golden_raylight", "treasure_room_exit_doorway", "armor_stand", "armor_stand_empty", "grimoir_stand", "grimoir_stand_empty" },
                name => LargestSprite(Treasure + name + ".png"));
            content.reunionChamber = Load<Sprite>(Treasure + "reunion_chamber.png");
            content.guillotinePose = CharacterPose("Warrior/Standard/Static/Prohibited_Guillotine", "north-east");
            content.ripostePoses = new[] { CharacterPose("Warrior/Standard/Static/Secret_Riposte_-_Stage_1", "north-east"),
                CharacterPose("Warrior/Standard/Static/Secret_Riposte_-_Stage_2", "north-east") };
            content.treasureGuardian = Load<CombatantDefinition>("Assets/IronTournament/Content/TreasureGuardian.asset");
            content.vampireStory = Load<CombatantDefinition>("Assets/IronTournament/Content/Story/VampireStory.asset");
            content.towerArch = Load<Sprite>(Tower + "tower_empty_arch.png");
            content.towerLionStatue = LargestSprite(Items + "lion_statue.png");
            content.towerLambStatue = LargestSprite(Items + "lamb_statue.png");
            content.towerEagleStatue = LargestSprite(Items + "eagle_statue.png");
            content.towerWall = LargestSprite(Tower + "tower_empty_wall.png");
            content.towerStar = TowerPainting("star");
            content.towerVertical = TowerPainting("line_vertical");
            content.towerHorizontal = TowerPainting("line_horizontal");
            content.towerDiagonal = TowerPainting("line_diagonal_down_left_up_right");
            content.towerEagle = TowerPainting("eagle");
            content.towerLamb = TowerPainting("lamb");
            content.towerLion = TowerPainting("lion");
            content.libraryScenes = new[]
            {
                Library + "live_library_corridor_entrance", Library + "live_library_center", Library + "live_library_book_stand_close_up",
                Library + "live_library_table", Library + "live_library_corridor_exit", Items + "live_library_diary_closed",
                Keys + "live_library_key_yellow", Items + "live_library_clothes_blooded", Items + "live_library_bestiary_closed",
                Keys + "live_library_key_green", Items + "live_library_book_stand"
            }.Select(path => LargestSprite(path + ".png")).ToArray();
            SetFinaleArt(content);
            SetSceneItemArt(content);
            SetSecondCampaignArt(content);
            EditorUtility.SetDirty(content); AssetDatabase.SaveAssets();
        }

        public static void PrepareFinale()
        {
            AssetDatabase.Refresh();
            var content = Load<StoryContent>(Data + "StoryProof.asset");
            SetFinaleArt(content);
            SetSecondCampaignArt(content);
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
        }

        private static void SetSceneItemArt(StoryContent content)
        {
            content.redKeyArt = LargestSprite(Keys + "red_key.png");
            content.purpleKeyArt = LargestSprite(Keys + "purple_key.png");
            content.ebonyKeyArt = LargestSprite(Keys + "ebony_key.png");
            content.brotherhoodHorn = LargestSprite(Items + "brotherhood_horn.png");
            content.cauldronWithStake = LargestSprite(Hall + "castle_carnal_hall_cauldron_wooden_stake.png");
            content.mysteriousScroll = LargestSprite(Items + "mysterious_scroll.png");
            content.iceBlastScroll = LargestSprite(Items + "ice_blast_scroll.png");
            content.guillotinePage = LargestSprite(Items + "forbidden_guillotine_page.png");
            content.guardianMask = LargestSprite(Items + "treasure_guardian_mask.png");
            content.destinyCrystal = LargestSprite(Items + "destiny_crystal.png");
            content.legionFragment = LargestSprite(Items + "legion_amulet_fragment.png");
            content.legionAmulet = LargestSprite(Items + "legion_amulet.png");
            content.foodPortion = LargestSprite(Items + "food_portion.png");
            content.chaosSword = LargestSprite(Items + "chaos_sword.png");
            content.flameCloak = LargestSprite(Items + "flame_cloak.png");
        }

        private static void SetSecondCampaignArt(StoryContent content)
        {
            const string art = "Assets/IronTournament/Art/";
            const string shadow = art + "Backgrounds_new/shadow_depths/";
            content.shadowEntrance = Import("shadow_depths_cave_entrance", false, shadow);
            content.shadowTunnel = Import("shadow_depths_cave_tunnel", false, shadow);
            content.shadowShard = Import("shadow_depths_cave_tunnel_amethyst_shard", false, shadow);
            content.shadowCave = Import("shadow_depths_amethyst_cave", false, shadow);
            content.shadowHex = Import("shadow_depths_amethyst_cave_hex", false, shadow);
            content.shadowCrystalCloseUp = LargestSprite(shadow + "amethyst_cristal_close_up.png");
            content.shadowCollapse = Import("shadow_depths_amethyst_cave_hex_fall", false, shadow);
            content.shadowSquirrel = Import("fossilized_squirrel", false, Items);
            content.bronzeBell = Import("copper_bell", false, Items);
            content.crystalDark = Import("crystal_platform_dark", false, shadow);
            content.crystalBright = Import("crystal_platform_bright", false, shadow);
            content.crystalResonance = Import("crystal_platform_ressonation", false, shadow);
            content.crystalWater = Import("crystal_platform_exit_empty", false, shadow);
            content.crystalBridge = Import("crystal_platform_exit_bridge", false, shadow);
            content.crystalNotes = Array.ConvertAll(new[] { "red_c5", "orange_d4", "yellow_e4", "green_f4", "cyan_g4", "blue_a4", "purple_b4" },
                note => Import("crystal_" + note, false, Items));
            content.crystalKraken = Load<CombatantDefinition>(Data + "CrystalKraken.asset");
            content.secondGoblinArena = Load<Sprite>(art + "Backgrounds_new/bone_forest/forest_combat_goblin_background.png");
            content.secondSkeletonArena = Load<Sprite>(art + "Backgrounds_new/bone_forest/forest_combat_skeleton_background.png");
            content.lesserSpecterArena = Load<Sprite>(art + "Backgrounds_new/bone_forest/forest_combat_lesser_spectre_background.png");
            content.boneAmalgamationArena = Load<Sprite>(art + "Backgrounds_new/bone_forest/forest_combat_bone_amalgamation_background.png");
            content.spectralArmorArena = Load<Sprite>(art + "Backgrounds_new/castle_entrance/caslte_entrance_combat_spectral_armor_background.png");
            content.stoneColossusArena = Load<Sprite>(art + "Backgrounds_new/fallen_ruins/fallen_ruins_combat_stone_colossus_background.png");
            content.lupineBeastArena = Load<Sprite>(art + "Backgrounds_new/carnal_hall/carnal_hall_combat_lupine_beast_combat.png");
            content.primordialVampireArena = Load<Sprite>(art + "Backgrounds_new/live_library/live_library_combat_primordial_vampire_background.png");
            content.lesserSpecter = Load<CombatantDefinition>(Data + "LesserSpecter.asset");
            content.boneAmalgamation = Load<CombatantDefinition>(Data + "BoneAmalgamation.asset");
            content.spectralArmor = Load<CombatantDefinition>(Data + "SpectralArmor.asset");
            content.stoneColossus = Load<CombatantDefinition>(Data + "StoneColossus.asset");
            content.lupineBeast = Load<CombatantDefinition>(Data + "LupineBeast.asset");
            content.primordialVampire = Load<CombatantDefinition>(Data + "PrimordialVampire.asset");
            var krakenHead = CombatArt(CombatantId.CrystalKraken, 0, "Crystal_Kraken/head", "Idle/rotations", "Idle/rotations",
                "Attacking/rotations", "Wounded/rotations", "Under_Water/rotations", allowMissingDirections: true);
            const string kraken = art + "Characters/Crystal_Kraken/";
            Sprite Pose(string part, string state, string direction) => LargestSprite(kraken + $"{part}/{state}/rotations/{direction}.png");
            Sprite[] Tentacles(string state) => new[] { Pose("tentacle", state, "south-east"), Pose("tentacle", state, "south-west") };
            content.krakenTentacles = new CombatantArt
            {
                id = CombatantId.CrystalKraken,
                combat = Tentacles("Idle"),
                attack = new[] { Pose("tentacle", "Attacking_-_Swipe", "south-east"), Pose("tentacle", "Attacking_-_Smash", "south-west") },
                hurt = Tentacles("Wounded"),
                down = Tentacles("Under_Water")
            };
            content.krakenWeakened = new[] { Pose("head", "Weakened", "south-west") }.Concat(Tentacles("Weakened")).ToArray();
            content.krakenRegenerating = new[] { Pose("head", "Regenearing", "south-west") }.Concat(Tentacles("Regenerating")).ToArray();
            var krakenDefinition = new SerializedObject(content.crystalKraken);
            krakenDefinition.FindProperty("portrait").objectReferenceValue = krakenHead.combat[1];
            krakenDefinition.ApplyModifiedPropertiesWithoutUndo();
            content.combatantArt = content.combatantArt.Where(artSet => artSet.id is not (CombatantId.LesserSpecter or CombatantId.BoneAmalgamation or CombatantId.SpectralArmor or CombatantId.StoneColossus or CombatantId.LupineBeast or CombatantId.PrimordialVampire or CombatantId.CrystalKraken))
                .Concat(new[]
                {
                    CombatArt(CombatantId.LesserSpecter, 0, "LessesSpecter", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", allowMissingDirections: true),
                    CombatArt(CombatantId.BoneAmalgamation, 0, "BoneAmalgamation", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", allowMissingDirections: true),
                    CombatArt(CombatantId.SpectralArmor, 0, "Spectral_Armor", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Defeated/rotations", allowMissingDirections: true),
                    CombatArt(CombatantId.StoneColossus, 0, "Stone_Colossus", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Defeated/rotations", allowMissingDirections: true),
                    CombatArt(CombatantId.LupineBeast, 0, "Lupine_Beast", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", allowMissingDirections: true),
                    CombatArt(CombatantId.PrimordialVampire, 0, "Primordial_Vampire", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Life_Drain/rotations", "Defeated/rotations", allowMissingDirections: true),
                    krakenHead
                }).ToArray();
        }

        private static void SetFinaleArt(StoryContent content)
        {
            const string art = "Assets/IronTournament/Art/";
            const string passage = art + "Backgrounds_new/passage_dimension/";
            const string den = art + "Backgrounds_new/death_den/";
            const string characters = art + "Characters/";
            content.towerPortalHand = Import("portal_skeleton_hand", true, Tower);
            content.passageFrontal = Import("floating_island_frontal", false, passage);
            content.sacrificeLightBeam = LargestSprite(passage + "sacrifice_light_beam.png");
            content.unionGemArt = LargestSprite(Items + "union_gem.png");
            content.necromancerCaptureEnergy = LargestSprite("Assets/Resources/StoryVfx/necromancer-capture-energy.png");
            content.necromancerProjection = CharacterPose("Necromancer/Static/Spectral_Projection", "south-west");
            content.necromancerSoulDrain = CharacterPose("Necromancer/Static/Soul_Drain", "south-west");
            content.passageArena = Import("floating_island_isometric", false, passage);
            content.passageSkeletonsCombat = LargestSprite(passage + "passage_dimension_combat_skeletons_background.png");
            content.passageCombat = LargestSprite(passage + "passage_dimension_combat_mortal_projection_background.png");
            content.necromancerCombat = LargestSprite(passage + "passage_dimension_combat_necromancer_background.png");
            content.prisonerWarrior = LargestSprite(art + "Characters/Warrior/Standard/Static/Injured_Prisoner/rotations/south-west.png");
            content.prisonerMage = LargestSprite(art + "Characters/Mage/Standard/Injured_Prisoner/rotations/south-west.png");
            content.capturedLady = LargestSprite(art + "Characters/Lady_of_the_lake/Captured/rotations/south-west.png");
            content.capturedVampire = LargestSprite(art + "Characters/Vampire/Static/Captured/rotations/south-west.png");
            content.capturedSpecter = LargestSprite(art + "Characters/LessesSpecter/Captured/rotations/south-west.png");
            content.fallenKing = LargestSprite(art + "Characters/Fallen_King/Static/Weakened/rotations/south-west.png");
            content.demonWarriorFinal = LargestSprite(art + "Characters/Demon_Warrior_Final/Static/Idle/rotations/south-east.png");
            content.demonMageFinal = LargestSprite(art + "Characters/Demon_Mage_Final/Static/Idle/rotations/south-east.png");
            content.warriorCrownActivation = LargestSprite(art + "Characters/Demon_Warrior/Static/Crown_Activation/rotations/south-east.png");
            content.mageCrownActivation = LargestSprite(art + "Characters/Demon_Mage/Static/Crown_Activation/rotations/south-east.png");
            content.melodyFragments = Enumerable.Range(1, 6)
                .Select(index => LargestSprite(art + $"Objects/items/ancient_melody_fragments/fragment_{index:00}.png")).ToArray();
            content.statuesCombat = LargestSprite(den + "death_den_combat_statues_background.png");
            content.kingCombat = LargestSprite(den + "death_den_combat_demon_king_phase_one_background.png");
            content.kingFinalCombat = LargestSprite(den + "death_den_combat_demon_king_phase_two_background.png");
            content.deathDenAnteroom = Import("demon_king_anteroom", false, den);
            content.deathDenCorridor = Import("demon_king_room_corridor", false, den);
            content.deathDenWhole = Import("demon_king_room_center_whole", false, den);
            content.deathDenCracked = Import("demon_king_room_center_cracked", false, den);
            content.deathDenDimension = Import("demon_king_room_center_dimension", false, den);
            content.hoodedStatue = Import("hooded_statue", true, Items);
            content.finalFlask = Import("last_healing_potion", true, Potions);
            content.deathDenFire = Import("fire_small", true, Items);
            content.deathDenSoul = Import("lost_soul", true, Items);
            content.deathDenMark = Import("black_mark", true, Items);
            content.deathDenRock = Import("fragment_medium", false, Objects + "rock_fragments/");
            content.projectionCloseUp = LargestSprite(characters + "Mortal_Projection/mortal_projection_close_up.png");
            content.projectionLeftHand = CharacterPose("Mortal_Projection/Left_hand/Idle", "south-west");
            content.projectionRightHand = CharacterPose("Mortal_Projection/Right_Hand/Idle", "south");
            var projection = characters + "Mortal_Projection/";
            content.projectionLeftAttack = LargestSprite(projection + "Left_hand/Attacking/rotations/south-west.png");
            content.projectionRightAttack = LargestSprite(projection + "Right_Hand/Attacking/rotations/south.png");
            content.projectionLeftHurt = LargestSprite(projection + "Left_hand/Wounded/rotations/south-west.png");
            content.projectionRightHurt = LargestSprite(projection + "Right_Hand/Wounded/rotations/south.png");
            content.lionCloseUp = LargestSprite(characters + "DemonKing/Statues/Lion/statue_lion_close_up.png");
            content.lambCloseUp = LargestSprite(characters + "DemonKing/Statues/Lamb/statue_lamb_close_up.png");
            content.eagleCloseUp = LargestSprite(characters + "DemonKing/Statues/Eagle/statue_eagle_close_up.png");
            content.kingCloseUp = LargestSprite(characters + "DemonKing/Static/demon_king_close_up.png");
            content.kingFinalCloseUp = LargestSprite(characters + "DemonKing_Final/demon_king_final_close_up.png");
            content.passageSkeletonFront = Existing("Skeleton", "south");
            content.passageSkeletonSide = Existing("Skeleton", "west");
            content.combatantArt = content.combatantArt.Where(artSet => artSet.id is not (CombatantId.MortalProjection or CombatantId.LionStatue or CombatantId.LambStatue or CombatantId.EagleStatue))
                .Concat(new[]
                {
                    FinaleArt(CombatantId.MortalProjection, "Mortal_Projection/Skull"),
                    FinaleArt(CombatantId.LionStatue, "DemonKing/Statues/Lion"),
                    FinaleArt(CombatantId.LambStatue, "DemonKing/Statues/Lamb", "Defending/rotations"),
                    FinaleArt(CombatantId.EagleStatue, "DemonKing/Statues/Eagle", "Screaming/rotations")
                }).ToArray();
        }

        private static CombatantArt FinaleArt(CombatantId id, string root, string defend = null) =>
            CombatArt(id, 0, root, "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", defend);

        private static Sprite CharacterPose(string characterAndState, string direction) => Load<Sprite>($"Assets/IronTournament/Art/Characters/{characterAndState}/rotations/{direction}.png");
        private static Sprite TowerPainting(string name) => LargestSprite(Objects + "paintings/painting_" + name + ".png");
        private static Sprite Existing(string character, string direction) => Load<Sprite>($"Assets/IronTournament/Art/Characters/{character}/Static/Idle/{(character == "Goblin" || character == "Knight" ? "rotations/" : "")}{direction}.png");
        private static Sprite FindLargestSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderByDescending(sprite => sprite.rect.width * sprite.rect.height).FirstOrDefault();
        private static Sprite LargestSprite(string path) => FindLargestSprite(path) ?? throw new InvalidOperationException("Missing asset: " + path);
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);

        private static CombatantArt[] CombatantArtSets() => new[]
        {
            CombatArt(CombatantId.Warrior, 0, "Warrior/Standard/Static", "Idle/rotations", "Combat_Stand/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Defending/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Warrior, 1, "Warrior/Caos_Sword", "Idle/rotations", "Combat_stance/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Defending/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Warrior, 2, "Warrior/Mirror_Shield", "Idle/rotations", "Combate_Stance/rotations", "Attacking_pose/rotations", "Wounded_pose/rotations", "Dead_pose/rotations", "Defensive_pose/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Warrior, 3, "Warrior/Sword_Shield", "Idle/rotations", "Combat_stance/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Defensive/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Mage, 0, "Mage/Standard", "Idle/rotations", "Combat_stance/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Amethyst_Defense/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Mage, 1, "Mage/Flame_Cloak", "Idle/rotations", "Combat_Stance/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Amethyst_Defense/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Goblin, 0, "Goblin/Static", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Hurted/rotations", "Dead/rotations"),
            CombatArt(CombatantId.Warrior, 5, "Warrior/Excelsior_Armour", "Idle/rotations", "Combat_stance/rotations", "Roverso_Slash/rotations", "Wounded/rotations", "Dead/rotations", "Defensive/rotations", "Falling/rotations"),
            CombatArt(CombatantId.Mage, 5, "Mage/Apocalypse_Grimoire", "Idle/rotations", "Combat_stance/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations", "Defensive/rotations", "Falling/rotations"),
            EnemyArt(CombatantId.Skeleton, "Skeleton"), EnemyArt(CombatantId.Knight, "Knight"),
            EnemyArt(CombatantId.Werewolf, "Werewolf"), EnemyArt(CombatantId.Vampire, "Vampire"),
            CombatArt(CombatantId.GreaterSpecter, 0, "GreaterSpecter", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations"),
            CombatArt(CombatantId.Serpentarium, 0, "Serpentarium", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations"),
            CombatArt(CombatantId.HumanDevourer, 0, "HumanDevourer", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Dead/rotations"),
            CombatArt(CombatantId.TreasureGuardian, 0, "TreasureGuardian", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Wounded/rotations", "Defeated/rotations"),
            CombatArt(CombatantId.Necromancer, 0, "Necromancer/Static", "Idle", "Idle", "Necromantic_Eruption/rotations", "Wounded/rotations", "Dead/rotations", "Barrier_of_the_Dead/rotations"),
            CombatArt(CombatantId.DemonKing, 0, "DemonKing", "Static/Idle", "Static/Idle", "Attacking/rotations", "Hurted/rotations", "Dead/rotations"),
            CombatArt(CombatantId.DemonKing, 4, "DemonKing_Final", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Hurted/rotations", "Dead/rotations")
        };

        private static CombatantArt EnemyArt(CombatantId id, string name) => CombatArt(id, 0, name + "/Static", name == "Knight" ? "Idle/rotations" : "Idle", name == "Knight" ? "Idle/rotations" : "Idle", "Attacking/rotations", "Wounded/rotations", "Dead/rotations");
        private static CombatantArt CombatArt(CombatantId id, int equipment, string root, string idle, string combat, string attack, string hurt, string down, string defend = null, string falling = null, bool allowMissingDirections = false)
        {
            Sprite[] Sprites(string folder, params string[] directions) => folder == null ? Array.Empty<Sprite>() :
                Array.ConvertAll(directions, direction =>
                {
                    var path = $"Assets/IronTournament/Art/Characters/{root}/{folder}/";
                    if (!allowMissingDirections) return Load<Sprite>(path + direction + ".png");
                    return FindLargestSprite(path + direction + ".png") ??
                        Directory.GetFiles(path, "*.png").OrderBy(file => file, StringComparer.Ordinal)
                            .Select(FindLargestSprite).First(sprite => sprite != null);
                });
            return new CombatantArt { id = id, equipment = (CombatantArtVariant)equipment,
                idle = Sprites(idle, "south-east", "north", "east", "north-east", "west", "south-west"),
                combat = Sprites(combat, "north-east", "south-west"), attack = Sprites(attack, "north-east", "south-west"),
                hurt = Sprites(hurt, "north-east", "south-west"), down = falling == null ?
                    Sprites(down, "north-east", "south-west") : Sprites(down, "north-east", "south-west", "west"),
                defend = Sprites(defend, "north-east", "south-west"), falling = Sprites(falling, "south", "south-west") };
        }

        [MenuItem("Iron Tournament/Play story proof")]
        public static void Preview()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
        private static Sprite Background(string name) => Import(name, false);
        private static Sprite Import(string name, bool trim, string folder = Art)
        {
            var path = folder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing art: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048; importer.isReadable = trim; importer.alphaIsTransparency = trim;
            importer.SaveAndReimport();
            if (!trim) return Load<Sprite>(path);
            var assetPath = Data + name + "-trimmed.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            var texture = Load<Texture2D>(path);
            var pixels = texture.GetPixels32();
            var minX = texture.width; var minY = texture.height; var maxX = 0; var maxY = 0;
            for (var y = 0; y < texture.height; y++)
                for (var x = 0; x < texture.width; x++)
                    if (pixels[y * texture.width + x].a >= 128)
                    { minX = Math.Min(minX,x); minY = Math.Min(minY,y); maxX = Math.Max(maxX,x); maxY = Math.Max(maxY,y); }
            if (minX > maxX || minY > maxY) throw new InvalidOperationException("Empty character art: " + path);
            var sprite = Sprite.Create(texture, new Rect(minX,minY,maxX-minX+1,maxY-minY+1), new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);
            sprite.name = name;
            if (existing != null)
            {
                EditorUtility.CopySerialized(sprite, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(sprite);
                return existing;
            }
            AssetDatabase.CreateAsset(sprite, assetPath);
            return sprite;
        }

        public static void BuildWeb()
        {
            Prepare();
            PlayerSettings.WebGL.template = "PROJECT:StoryProof";
            PlayerSettings.WebGL.decompressionFallback = true;
            var output = Environment.GetEnvironmentVariable("IRON_PROOF_BUILD") ?? "Builds/StoryProof-WebGL";
            var report = UnityEditor.BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Story Web build failed: " + report.summary.result);
        }
    }
}
#endif

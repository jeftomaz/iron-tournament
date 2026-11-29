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
        private const string Forest = "Assets/IronTournament/Art/Backgrounds_new/Forest/";
        private const string Castle = "Assets/IronTournament/Art/Backgrounds_new/castle_entrance/";
        private const string Anteroom = "Assets/IronTournament/Art/Backgrounds_new/ephemeral_anteroom/";
        private const string Hall = "Assets/IronTournament/Art/Backgrounds_new/carnal_hall/";
        private const string Ruins = "Assets/IronTournament/Art/Backgrounds_new/fallen_ruins/";
        private const string Catacombs = "Assets/IronTournament/Art/Backgrounds_new/despair_catacombs/";
        private const string Maze = "Assets/IronTournament/Art/Backgrounds_new/minds_labytinth/";
        private const string Prison = "Assets/IronTournament/Art/Backgrounds_new/souls_prison/";
        private const string Treasure = "Assets/IronTournament/Art/Backgrounds_new/treasure_room/";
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
            content.skeletonCloseUp = Import("skeleton_close_up", false, characters + "Skeleton/");
            content.knightCloseUp = Import("knight_close_up", false, characters + "Knight/");
            content.lakeLadyCloseUp = Import("lady_of_the_lake_close_up", false, characters + "Lady_of_the_lake/");
            content.forestCloseUp = Import("forest_cold_close_up", false, Forest);
            content.letterOpened = Import("letter_opened", false, "Assets/IronTournament/Art/Backgrounds_new/");
            content.graveObjects = Array.ConvertAll(new[] { "letter_front", "letter_front", "rosary_flowers", "doll", "skeleton_human_cat" }, name => Import(name, false, Forest));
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
            content.grave = Character("forest_child_grave");
            var rooms = new[] { "house_caos_sword", "house_flame_cloak", "house_bloodstein_living_room", "house_cauldron_living_room", "house_blood_circle_living_room" };
            content.houses = Array.ConvertAll(rooms, Background);
            content.bedrooms = Array.ConvertAll(new[] { "house_bloodstein_bedroom", "house_cauldron_bedroom", "house_blood_circle_bedroom" }, Background);
            content.child = CharacterPose("Village_Child/scared", "west");
            content.childSaved = CharacterPose("Village_Child/Idle", "west");
            content.childHurt = CharacterPose("Village_Child/hurted", "south");
            content.childDead = CharacterPose("Village_Child/dead", "south");
            content.goblinDead = CharacterPose("Goblin/Static/Dead", "south");
            content.skeletonDead = CharacterPose("Skeleton/Static/Dead", "south");
            content.skeletonGraveyard = Import("forest_cold_clearing_graveyard", false, Forest);
            content.skeletonPose = Existing("Skeleton", "south-west");
            content.goblinPoses = new[] { Existing("Goblin", "east"), Existing("Goblin", "west"), Existing("Goblin", "south-west") };
            content.combatantArt = CombatantArtSets();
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
            content.cages = Array.ConvertAll(new[] { "caslte_bridge_cage_one_remains", "caslte_bridge_cage_two_letter_amulet",
                "caslte_bridge_cage_three_red_key", "caslte_bridge_cage_four_mirror_shield_visible", "caslte_bridge_cage_five_flint",
                "caslte_bridge_cage_six_yellow_key" }, name => Import(name, false, Castle));
            Array.Resize(ref content.cages, 8);
            content.cages[6] = Import("scroll_arcane_lightning", false, "Assets/IronTournament/Art/Backgrounds_new/souls_prison/");
            content.cages[7] = content.graveObjects[0];
            content.cageCrow = Import("caslte_bridge_cage_four_mirror_shield_hidden", false, Castle);
            content.cagesCollected = Array.ConvertAll(new[] { "caslte_bridge_cage_one_remains", "caslte_bridge_cage_two_letter_amulet_taken",
                "caslte_bridge_cage_three_red_key_taken", "caslte_bridge_cage_four_mirror_shield_taken", "caslte_bridge_cage_five_flint",
                "caslte_bridge_cage_six_yellow_key" }, name => Import(name, false, Castle));
            Array.Resize(ref content.cagesCollected, 8);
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
            content.hallRemains = LargestSprite(Hall + "castle_carnal_hall_mortal_remains.png");
            content.hallChainedRemains = LargestSprite(Hall + "castle_carnal_hall_mortal_remains_chained.png");
            content.cauldrons = Import("castle_carnal_hall_cauldrons", false, Hall);
            content.cauldronContents = Array.ConvertAll(new[] { "castle_carnal_hall_cauldron_mortal_mixture", "castle_carnal_hall_cauldron_wooden_stake",
                "castle_carnal_hall_cauldron_rats", "castle_carnal_hall_cauldron_empty", "castle_carnal_hall_cauldron_purple_key" },
                name => Import(name, false, Hall));
            content.cauldronCollected = Array.ConvertAll(new[] { "castle_carnal_hall_cauldron_wooden_stake_taken",
                "castle_carnal_hall_cauldron_purple_key_taken" }, name => Import(name, false, Hall));
            content.knightPose = Existing("Knight", "south-west");
            content.werewolfPose = Existing("Werewolf", "south-west");
            content.werewolfDead = Load<Sprite>("Assets/IronTournament/Art/Characters/Werewolf/Static/Dead/rotations/south.png");
            content.lakeNight = Load<Sprite>(Ruins + "fallen_ruins_lake_night.png");
            content.lakeMorning = Load<Sprite>(Ruins + "fallen_ruins_lake_lady.png");
            content.lakeLady = CharacterPose("Lady_of_the_lake/Idle", "west");
            content.ruinsPath = Load<Sprite>(Ruins + "fallen_ruins_path_afar.png");
            content.ruinsBones = Load<Sprite>(Ruins + "fallen_ruins_pth_bones.png");
            content.ruinsClearing = Load<Sprite>(Ruins + "fallen_ruins_stone_clearing.png");
            content.ruinsStairs = Load<Sprite>(Ruins + "fallen_ruins_starway.png");
            content.ruinsCave = Load<Sprite>(Ruins + "fallen_ruins_cave_entrance.png");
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
            content.crackItems = new[] { Load<Sprite>(Catacombs + "despair_catacombs_dairy_closed.png"),
                Load<Sprite>("Assets/IronTournament/Art/Objects/Ruin_keys/white_key.png"),
                Load<Sprite>("Assets/IronTournament/Art/Objects/Potions/small_health_potion.png"),
                LargestSprite(Catacombs + "despair_catacombs_empty_flask.png"),
                LargestSprite(Catacombs + "despair_catacombs_sleeping_snake.png"),
                Load<Sprite>("Assets/IronTournament/Art/Objects/Ruin_keys/blue_key.png") };
            content.crackSkeleton = Load<Sprite>(Catacombs + "despair_catacombs_traped_skeleton.png");
            content.mazeScenes = Array.ConvertAll(new[] { "entrance_two_tunnels", "entrance_three_tunnels", "entrance_four_tunnels",
                "entrance_two_tunnels_exit", "tunnel_dead_end" }, name => Load<Sprite>(Maze + name + ".png"));
            content.serpentarium = Load<CombatantDefinition>("Assets/IronTournament/Content/Serpentarium.asset");
            content.serpentScenes = Array.ConvertAll(new[] { "serpentarium_chamber_dark", "serpentarium_chamber_medium", "serpentarium_chamber_light" },
                name => Load<Sprite>(Maze + name + ".png"));
            content.prisonScenes = Array.ConvertAll(new[] { "entrance_hall", "vertical_prision_wide_view", "cell_gate_locked", "cell_no_hero",
                "cell_bones", "cell_secret_riposta", "cell_arcane_lightning", "cell_survivor", "souls_prision_prisioner_sitting",
                "souls_prision_prisioner_standing", "vertical_prision_wide_view_damaged_exit_gate", "exit_stairway" },
                name => LargestSprite(Prison + name + ".png"));
            content.openCellGate = LargestSprite(Prison + "cell_gate_opened.png");
            content.ripostePage = LargestSprite(Prison + "page_secret_riposta.png");
            content.lightningScroll = LargestSprite(Prison + "scroll_arcane_lightning.png");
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
            content.towerWall = LargestSprite(Tower + "tower_empty_wall.png");
            content.towerStar = TowerPainting("star");
            content.towerVertical = TowerPainting("line_vertical");
            content.towerHorizontal = TowerPainting("line_horizontal");
            content.towerDiagonal = TowerPainting("line_diagonal_down_left_up_right");
            content.towerEagle = TowerPainting("eagle");
            content.towerLamb = TowerPainting("lamb");
            content.towerLion = TowerPainting("lion");
            content.libraryScenes = Array.ConvertAll(new[] { "live_library_corridor_entrance", "live_library_center", "live_library_book_stand_close_up",
                "live_library_table", "live_library_corridor_exit", "live_library_diary_closed", "live_library_key_yellow", "live_library_clothes_blooded",
                "live_library_bestiary_closed", "live_library_key_green", "live_library_book_stand" }, name => LargestSprite("Assets/IronTournament/Art/Backgrounds_new/live_library/" + name + ".png"));
            SetFinaleArt(content);
            EditorUtility.SetDirty(content); AssetDatabase.SaveAssets();
        }

        public static void PrepareFinale()
        {
            AssetDatabase.Refresh();
            var content = Load<StoryContent>(Data + "StoryProof.asset");
            SetFinaleArt(content);
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
        }

        private static void SetFinaleArt(StoryContent content)
        {
            const string art = "Assets/IronTournament/Art/";
            const string passage = art + "Backgrounds_new/passage_dimension/";
            const string den = art + "Backgrounds_new/death_den/";
            const string characters = art + "Characters/";
            content.towerPortalHand = Import("portal_skeleton_hand", true, Tower);
            content.passageFrontal = Import("floating_island_frontal", false, passage);
            content.passageArena = Import("floating_island_isometric", false, passage);
            content.deathDenAnteroom = Import("demon_king_anteroom", false, den);
            content.deathDenCorridor = Import("demon_king_room_corridor", false, den);
            content.deathDenWhole = Import("demon_king_room_center_whole", false, den);
            content.deathDenCracked = Import("demon_king_room_center_cracked", false, den);
            content.deathDenDimension = Import("demon_king_room_center_dimension", false, den);
            content.hoodedStatue = Import("hooded_statue", true, den);
            content.finalFlask = Import("last_healing_potion", true, den);
            content.deathDenFire = Import("fire_small", true, den);
            content.deathDenSoul = Import("lost_soul", true, den);
            content.deathDenMark = Import("black_mark", true, den);
            content.deathDenRock = Import("fragment_medium", false, den + "rock_fragments/");
            content.projectionCloseUp = LargestSprite(characters + "Mortal_Projection/mortal_projection_close_up.png");
            content.projectionLeftHand = CharacterPose("Mortal_Projection/Left_hand/Idle", "south-west");
            content.projectionRightHand = CharacterPose("Mortal_Projection/Right_Hand/Idle", "south-west");
            content.lionCloseUp = LargestSprite(characters + "DemonKing/Statues/Lion/statue_lion_close_up.png");
            content.lambCloseUp = LargestSprite(characters + "DemonKing/Statues/Lamb/statue_lamb_close_up.png");
            content.eagleCloseUp = LargestSprite(characters + "DemonKing/Statues/Eagle/statue_eagle_close_up.png");
            content.kingCloseUp = LargestSprite(characters + "DemonKing/Static/demon_king_close_up.png");
            content.kingFinalCloseUp = LargestSprite(characters + "DemonKing_Final/demon_king_final_close_up.png");
            content.passageSkeletonFront = Existing("Skeleton", "south");
            content.passageSkeletonSide = Existing("Skeleton", "west");
            content.combatantArt = content.combatantArt.Where(artSet => (int)artSet.id < (int)CombatantId.MortalProjection)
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
        private static Sprite TowerPainting(string name) => LargestSprite(Tower + "paintings/painting_" + name + ".png");
        private static Sprite Existing(string character, string direction) => Load<Sprite>($"Assets/IronTournament/Art/Characters/{character}/Static/Idle/{(character == "Goblin" || character == "Knight" ? "rotations/" : "")}{direction}.png");
        private static Sprite LargestSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderByDescending(sprite => sprite.rect.width * sprite.rect.height).FirstOrDefault() ?? throw new InvalidOperationException("Missing asset: " + path);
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
            EnemyArt(CombatantId.Necromancer, "Necromancer"),
            CombatArt(CombatantId.DemonKing, 0, "DemonKing", "Static/Idle", "Static/Idle", "Attacking/rotations", "Hurted/rotations", "Dead/rotations"),
            CombatArt(CombatantId.DemonKing, 4, "DemonKing_Final", "Idle/rotations", "Idle/rotations", "Attacking/rotations", "Hurted/rotations", "Dead/rotations")
        };

        private static CombatantArt EnemyArt(CombatantId id, string name) => CombatArt(id, 0, name + "/Static", name == "Knight" ? "Idle/rotations" : "Idle", name == "Knight" ? "Idle/rotations" : "Idle", "Attacking/rotations", "Wounded/rotations", "Dead/rotations");
        private static CombatantArt CombatArt(CombatantId id, int equipment, string root, string idle, string combat, string attack, string hurt, string down, string defend = null, string falling = null)
        {
            Sprite[] Sprites(string folder, params string[] directions) => folder == null ? Array.Empty<Sprite>() :
                Array.ConvertAll(directions, direction => Load<Sprite>($"Assets/IronTournament/Art/Characters/{root}/{folder}/{direction}.png"));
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
        private static Sprite Character(string name) => Import(name, true);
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

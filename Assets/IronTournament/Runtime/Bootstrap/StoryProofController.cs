using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IronTournament.Content;
using IronTournament.Core;
using IronTournament.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Bootstrap
{
    public sealed partial class StoryProofController : MonoBehaviour
    {
        private const float WideEncounterHeight = .23f;

        [SerializeField] private StoryContent content;
        private StoryView view;
        private StoryRun run;
        private StorySaveStore saves, completedCampaign;
        private IBattle battle;
        private bool busy;
        private (StoryRun run, int line) lastDevourerMotion;
        private bool cryResponse;
        private int inventoryCategory, inventoryPage, inventorySelection;
        private bool atHome = true;
        private string notice;
        private int mazeAcidDamage;
        private Image heroImage, opponentImage, allyImage;
        private Text heroHealth, opponentHealth;
        private Action resizeScreen, inventoryReturn;
        private readonly IRandomSource explorationRandom = new SeededRandomSource(Environment.TickCount);
        public StoryRun Run => run;
        public IBattle ActiveBattle => battle;
        public string SavePrefix { private get; set; } = "iron.story.proof.v1";
        private CombatantDefinition Hero => run.hero == CombatantId.Warrior ? content.warrior : content.mage;
        private CombatantConfiguration HeroConfiguration => ContentMapper.BuildCombatant(Hero, story: true);
        private CombatantArtVariant HeroEquipment => run.legendaryCollected ? CombatantArtVariant.Legendary : run.hero == CombatantId.Warrior && run.mirrorShield
            ? run.equipment ? CombatantArtVariant.WeaponAndShield : CombatantArtVariant.MirrorShield
            : run.equipment ? CombatantArtVariant.WeaponOrCloak : CombatantArtVariant.Standard;
        private CombatantArt HeroArt => content.Art(run.hero, HeroEquipment);
        private Sprite[] HeroPoses => HeroArt?.idle ?? (run.hero == CombatantId.Warrior ? content.warriorPoses : content.magePoses);
        private Sprite HeroCloseUp => run.hero == CombatantId.Mage
            ? Pose(content.mageCloseUps, run.legendaryCollected ? 2 : run.equipment ? 1 : 0, null)
            : Pose(content.warriorCloseUps, run.legendaryCollected ? 4 : run.mirrorShield ? run.equipment ? 3 : 2 : run.equipment ? 1 : 0, null);
        private Sprite CloseUp(string speaker) => speaker switch
        {
            "Protagonista" => HeroCloseUp,
            "Goblin" => content.goblinCloseUp,
            "Criança" => content.childCloseUp,
            "Esqueleto" => content.skeletonCloseUp,
            "Cavaleiro" => content.knightCloseUp,
            "Dama do lago" => content.lakeLadyCloseUp,
            "Fantasma" => content.mediumSpecterCloseUp,
            "Espectro Menor" => content.lesserSpecterCloseUp,
            "Espectro Maior" => content.greaterSpecterCloseUp,
            "Devorador" => run.secondCampaign && run.previousDevourerPoisoned ? content.devourerAcidCloseUp : content.devourerCloseUp,
            "Projeção Mortal" => content.projectionCloseUp,
            "Leão" => content.lionCloseUp,
            "Cordeiro" => content.lambCloseUp,
            "Águia" => content.eagleCloseUp,
            "Rei Demônio" when run.page == StoryPage.FinaleDialogue || run.page == StoryPage.FinaleIntro && run.finaleStage >= 5
                => run.finaleStage == 6 && (run.secondCampaign || run.page == StoryPage.FinaleDialogue)
                    ? content.kingFinalCloseUp : content.kingCloseUp,
            _ => null
        };
        private static Sprite Pose(Sprite[] sprites, int index, Sprite fallback) =>
            sprites != null && index < sprites.Length && sprites[index] != null ? sprites[index] : fallback;
        private EncounterConfiguration Encounter => StoryEncounterFor(content, content.goblin, run?.FirstOpponent);
        private EncounterConfiguration SkeletonEncounter => StoryEncounterFor(content, content.skeleton, run?.GraveOpponent);
        private EncounterConfiguration KnightEncounter => StoryEncounterFor(content, content.knight, run?.CourtyardOpponent);
        private EncounterConfiguration WerewolfEncounter => StoryEncounterFor(content, content.werewolf, run?.HallOpponent);
        private CombatantConfiguration GreaterSpecter => ContentMapper.BuildCombatant(run.secondCampaign ? content.stoneColossus : content.greaterSpecter);
        private CombatantConfiguration Serpentarium => ContentMapper.BuildCombatant(content.serpentarium);
        private CombatantConfiguration HumanDevourer => ContentMapper.BuildCombatant(content.humanDevourer);
        private CombatantConfiguration VampireStory => ContentMapper.BuildCombatant(run.secondCampaign ? content.primordialVampire : content.vampireStory);
        private CombatantConfiguration TreasureGuardian => ContentMapper.BuildCombatant(content.treasureGuardian);
        private CombatantState GuardianVictoryHero => StoryEncounter.RestoreGuardianVictory(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);
        private CombatantState SpecterVictoryHero => StoryEncounter.RestoreGreaterSpecterVictory(run,
            HeroConfiguration, Encounter, SkeletonEncounter);
        private CombatantState SerpentVictoryHero => StoryEncounter.RestoreSerpentVictory(run,
            HeroConfiguration, Encounter, SkeletonEncounter);
        private CombatantState DevourerVictoryHero => StoryEncounter.RestoreDevourerVictory(run,
            HeroConfiguration, Encounter, SkeletonEncounter);
        private CombatantState VampireVictoryHero => StoryEncounter.RestoreVampireVictory(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);
        private bool HasActiveBattle => battle != null && !battle.State.IsOver && (run.page switch
        {
            StoryPage.Battle or StoryPage.SkeletonBattle or StoryPage.KnightBattle or StoryPage.WerewolfBattle
                or StoryPage.GreaterSpecterBattle or StoryPage.SerpentariumBattle or StoryPage.DevourerBattle
                or StoryPage.GuardianBattle or StoryPage.VampireBattle or StoryPage.FinaleBattle => true,
            _ => run.shadowDepths == ShadowDepthsStage.KrakenBattle || run.secondPrison == SecondPrisonStage.Battle
        });

        private string InventoryStats
        {
            get
            {
                if (HasActiveBattle)
                {
                    var hero = battle.State.Hero;
                    return $"HP: {hero.CurrentHealth} · ATQ: {hero.Stats.Attack} · DEF: {hero.Defense}";
                }
                if (run.secondPrison != SecondPrisonStage.None && run.page < StoryPage.PassageIntro)
                {
                    var hero = run.guardianDefeated ? GuardianVictoryHero : SecondPrisonHero;
                    return $"HP: {hero.CurrentHealth} · ATQ: {hero.Stats.Attack} · DEF: {hero.Defense}";
                }
                if (run.shadowDepths != ShadowDepthsStage.None && run.page < StoryPage.PassageIntro)
                {
                    var hero = SpecterVictoryHero;
                    var stats = $"HP: {hero.CurrentHealth} · ATQ: {hero.Stats.Attack} · DEF: {hero.Defense}";
                    return run.ExperiencePoints > 0 ? $"{stats} · XP: {run.ExperiencePoints}" : stats;
                }
                if (run.page >= StoryPage.PassageIntro || run.primordialReward != ItemId.None)
                {
                    var hero = run.page >= StoryPage.PassageIntro ? RestoreFinaleHero(run) : VampireVictoryHero;
                    return $"HP: {hero.CurrentHealth} · ATQ: {hero.Stats.Attack} · DEF: {hero.Defense}";
                }
                if (run.reward == ItemId.None)
                {
                    var stats = HeroConfiguration.BaseStats;
                    return $"HP: {(run.victoryHealth > 0 ? run.victoryHealth : stats.MaximumHealth)} · ATQ: {stats.Attack} · DEF: {stats.Defense}";
                }
                return $"HP: {(run.guardianDefeated && !run.bridgeFell ? run.guardianHealth : run.vampireAppeared ? run.vampireHealth : run.mazeStarted ? run.mazeHealth : run.specterDefeated ? run.specterHealth : run.werewolfDefeated ? run.werewolfHealth : run.knightDefeated && run.knightHealth > 0 ? run.knightHealth : run.skeletonDefeated ? run.skeletonHealth : run.victoryHealth)} · " +
                    $"ATQ: {(run.guardianDefeated ? GuardianVictoryHero.Stats.Attack : run.vampireDefeated ? VampireVictoryHero.Stats.Attack : run.devourerDefeated ? DevourerVictoryHero.Stats.Attack : run.serpentDefeated ? SerpentVictoryHero.Stats.Attack : run.specterDefeated ? SpecterVictoryHero.Stats.Attack : run.werewolfReward != ItemId.None ? run.werewolfAttack : run.knightReward != ItemId.None ? run.knightAttack : run.skeletonReward != ItemId.None ? run.skeletonAttack : run.rewardAttack)} · " +
                    $"DEF: {(run.guardianDefeated ? GuardianVictoryHero.Stats.Defense : run.vampireDefeated ? VampireVictoryHero.Stats.Defense : run.devourerDefeated ? DevourerVictoryHero.Stats.Defense : run.serpentDefeated ? SerpentVictoryHero.Stats.Defense : run.specterDefeated ? SpecterVictoryHero.Stats.Defense : run.werewolfReward != ItemId.None ? run.werewolfDefense : run.knightReward != ItemId.None ? run.knightDefense : run.skeletonReward != ItemId.None ? run.skeletonDefense + (run.mirrorShield ? 10 : 0) : run.rewardDefense)}";
            }
        }

        private void Start()
        {
            var cameraObject = new GameObject("StoryCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(transform, false);
            cameraObject.tag = "MainCamera";
            cameraObject.transform.localPosition = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            saves = new StorySaveStore(SavePrefix, ValidSave);
            completedCampaign = new StorySaveStore(SavePrefix + ".completed", ValidSave);
            var canvas = new GameObject("StoryProofCanvas", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            view = canvas.AddComponent<StoryView>(); view.Initialize(); view.Resized += Resize;
            Home();
        }

        private void Resize() { if (!busy) (resizeScreen ?? Render)(); }
        private bool ValidSave(StoryRun saved)
        {
            var first = StoryEncounterFor(content, content.goblin, saved.FirstOpponent);
            var skeleton = StoryEncounterFor(content, content.skeleton, saved.GraveOpponent);
            var knight = StoryEncounterFor(content, content.knight, saved.CourtyardOpponent);
            var hall = StoryEncounterFor(content, content.werewolf, saved.HallOpponent);
            if (saved.reward != ItemId.None && !StoryEncounter.Rewards(saved, first).Any(x => x.Id == saved.reward)) return false;
            if (saved.skeletonReward != ItemId.None && !StoryEncounter.SkeletonRewards(saved, skeleton).Any(x => x.Id == saved.skeletonReward)) return false;
            if (saved.skeletonAppeared && saved.skeletonReward == ItemId.None)
            {
                var hero = saved.hero == CombatantId.Warrior ? content.warrior : content.mage;
                StoryEncounter.RestoreSkeletonHero(saved, ContentMapper.BuildCombatant(hero, story: true), first, saved.skeletonDefeated);
            }
            if (saved.knightDefeated && saved.knightHealth > 0)
            {
                var hero = ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true);
                StoryEncounter.RestoreKnightVictory(saved, hero, first, skeleton, knight);
                if (saved.werewolfDefeated)
                    StoryEncounter.RestoreWerewolfVictory(saved, hero, first, skeleton, knight, hall);
            }
            if (saved.specterDefeated)
            {
                var player = StoryEncounter.RestoreGreaterSpecterVictory(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton);
                if (saved.mazeStarted && saved.mazeHealth > player.Stats.MaximumHealth) return false;
            }
            if (saved.serpentDefeated)
                StoryEncounter.RestoreSerpentVictory(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton);
            if (saved.devourerDefeated)
                StoryEncounter.RestoreDevourerVictory(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton);
            if (saved.vampireDefeated)
                StoryEncounter.RestoreVampireVictory(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton, knight, hall);
            else if (saved.vampireAppeared)
                StoryEncounter.RestoreVampireEntry(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton, knight, hall);
            if (saved.secondPrison != SecondPrisonStage.None)
                StoryEncounter.RestoreSecondPrisonHero(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior
                    ? content.warrior : content.mage, story: true), first, skeleton, knight, hall);
            if (saved.guardianDefeated)
                StoryEncounter.RestoreGuardianVictory(saved, ContentMapper.BuildCombatant(saved.hero == CombatantId.Warrior ? content.warrior : content.mage, story: true), first, skeleton, knight, hall);
            if (saved.page >= StoryPage.PassageIntro) RestoreFinaleHero(saved);
            return true;
        }
        private void OnDestroy() { if (view != null) view.Resized -= Resize; }
        private void Save()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun) return;
#endif
            if (!saves.Save(run)) notice = saves.LastError;
        }
        private void Go(StoryPage page) { run.page = page; run.dialogue = 0; Save(); Render(); }
        private void Home()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun) { ShowDevelopment(); return; }
#endif
            view.SetAmbience("MainTheme");
            atHome = true;
            inventoryReturn = null;
            resizeScreen = Home;
            view.Draw(content.opening, "Até que o último caia", "", showChapter: false, showContext: false, home: true);
            view.AddTextSizeControl(Home);
            if (saves.TryLoad(out var saved) && !saved.finaleClosed)
            {
                view.Choice("Continuar", () => { run = saved; atHome = false; battle = null; if (run.page == StoryPage.Battle) StartBattle(); else if (run.page == StoryPage.SkeletonBattle) StartSkeletonBattle(); else Render(); }, 0, 2);
                view.Choice("Nova jornada", ConfirmNew, 1, 2, StoryButtonStyle.Secondary);
            }
            else if (saved != null && saved.FirstCampaignCompleted)
            {
                view.Choice("Continuar campanha", () => Begin(OtherProtagonist(saved.hero), Environment.TickCount), 0, 2);
                view.Choice("Escolher protagonista", Selection, 1, 2, StoryButtonStyle.Secondary);
            }
            else view.Choice("Escolher protagonista", Selection);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            view.AddHomeDevelopment(ShowDevelopment);
#endif
        }

        private void ConfirmNew()
        {
            view.SetAmbience(null);
            resizeScreen = ConfirmNew;
            view.Draw(content.distantVillage, "Nova jornada", "Deseja iniciar outra jornada? A partida salva será substituída ao confirmar a classe.", showChapter: false);
            view.Choice("Escolher classe", Selection, 0, 2); view.Choice("Voltar", Home, 1, 2, StoryButtonStyle.Secondary);
        }

        private void Selection()
        {
            view.SetAmbience(null);
            resizeScreen = Selection;
            view.Draw(null, "Escolha seu protagonista", "", showChapter: false, showContext: false);
            view.ClassPlates();
            view.Actor(content.warriorPoses[0], .28f, .27f, .43f);
            view.Actor(content.magePoses[0], .72f, .27f, .40f);
            view.Button(view.SceneArea, "Guerreiro", .04f, .16f, .43f, .13f, () => ConfirmHero(CombatantId.Warrior));
            view.Button(view.SceneArea, "Mago", .53f, .16f, .43f, .13f, () => ConfirmHero(CombatantId.Mage));
            view.Button(view.SceneArea, "Ver atributos", .04f, .02f, .43f, .13f, () => Attributes(content.warrior), style: StoryButtonStyle.Secondary);
            view.Button(view.SceneArea, "Ver atributos", .53f, .02f, .43f, .13f, () => Attributes(content.mage), style: StoryButtonStyle.Secondary);
            view.Choice("Voltar", Home, style: StoryButtonStyle.Secondary);
        }

        private void Attributes(CombatantDefinition hero)
        {
            resizeScreen = () => Attributes(hero);
            view.Draw(null, hero.DisplayName, "", showChapter: false, showContext: false);
            view.Actor(hero.Id == CombatantId.Warrior ? content.warriorPoses[0] : content.magePoses[0], .5f, hero.Id == CombatantId.Warrior ? .11f : .17f, .50f);
            var stats = ContentMapper.BuildCombatant(hero, story: true).BaseStats;
            view.Text("Atributos", $"HP {stats.MaximumHealth} · ATQ {stats.Attack} · DEF {stats.Defense}\n" +
                (hero.Id == CombatantId.Warrior
                ? "Um combatente experiênte, calejado pelos longos anos de batalhas. Resistente, porém suceptível à defesas fortes."
                : "Jovem e pronto para testar seus conhecimentos arcanos. Poderoso, porém vulnerável."),
                heightOverride: hero.Id == CombatantId.Warrior ? .40f : (float?)null);
            view.Choice("Selecionar", () => ConfirmHero(hero.Id), 0, 2); view.Choice("Voltar", Selection, 1, 2, StoryButtonStyle.Secondary);
        }

        private void ConfirmHero(CombatantId hero)
        {
            resizeScreen = () => ConfirmHero(hero);
            view.Draw(null, hero == CombatantId.Warrior ? "Guerreiro" : "Mago",
                "Confirmar este protagonista? A escolha substitui a partida salva.", showChapter: false);
            view.Actor(hero == CombatantId.Warrior ? content.warriorPoses[0] : content.magePoses[0], .5f, .17f, .50f);
            view.Choice("Confirmar", () => Begin(hero, Environment.TickCount), 0, 2);
            view.Choice("Voltar", Selection, 1, 2, StoryButtonStyle.Secondary);
        }

        public void Begin(CombatantId hero, int seed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            developmentRun = false;
            view.OpenDevelopment = null;
#endif
            completedCampaign.TryLoad(out var completed);
            if (saves.TryLoad(out var latest) && latest.FirstCampaignCompleted && latest.finaleClosed)
            {
                completed = latest;
                completedCampaign.Save(latest);
            }
            if (latest is { secondCampaign: true, finaleClosed: true, finaleWon: false }) completed = null;
            BeginRun(StoryRun.CreateFromCompletion(hero, seed, completed), save: true);
        }

        private static CombatantId OtherProtagonist(CombatantId hero) =>
            hero == CombatantId.Warrior ? CombatantId.Mage : CombatantId.Warrior;

        private void BeginRun(StoryRun next, bool save = false)
        {
            run = next;
            atHome = false;
            battle = null;
            inventoryReturn = null;
            notice = null;
            mazeAcidDamage = 0;
            cryResponse = false;
            melody.Clear();
            selectedNotes = 0;
            if (save) Save();
            Render();
        }

        public void Render()
        {
            if (view == null || busy) return;
            if (atHome) { Home(); return; }
            resizeScreen = null;
            view.SetAmbience(CampaignTrack());
            if (run.secondCampaign && RenderSecondCampaign()) return;
            switch (run.page)
            {
                case StoryPage.Intro: Dialogue("intro", null, "O chamado", () => Go(StoryPage.Title)); break;
                case StoryPage.Title:
                    view.Draw(content.campaignTitle, "Iron Tournament", "", showChapter: false, showContext: false);
                    view.SceneTitle("IRON\nTOURNAMENT");
                    view.Choice("Continuar", () => Go(StoryPage.Chapter)); break;
                case StoryPage.Chapter:
                    if (run.dialogue == 0)
                    {
                        view.ChapterCard("CAPÍTULO I\nO Caminho para o Fim do Mundo");
                        view.Choice("Continuar", () => { run.dialogue = 1; Save(); Render(); });
                    }
                    else Dialogue("chapter", null, "A Vila Maldita", () => Go(StoryPage.Arrival), dialogueOffset: 1);
                    break;
                case StoryPage.Arrival:
                    Draw(content.distantVillage, "A vila distante");
                    view.Actor(HeroPoses[1], .25f, .06f, .24f);
                    view.Choice("Entrar na vila", () => Go(StoryPage.Village)); break;
                case StoryPage.Village: Village(); break;
                case StoryPage.House: House(); break;
                case StoryPage.Approach:
                    Draw(content.forestPath, "Entre as árvores"); view.Actor(HeroPoses[1], .50f, .06f, .30f);
                    if (!run.secondCampaign || run.previousChildSaved)
                        view.Text("Floresta alagada", run.secondCampaign || run.Fate != ChildFate.Saved ? "Grunhidos ecoam entre as árvores." : "Os gritos vêm de um trecho alagado da floresta.");
                    view.Choice("Avançar", () => Go(StoryPage.Rescue)); break;
                case StoryPage.Rescue: Dialogue("rescue" + Branch, BackgroundForEncounter, "A Vila Maldita", StartBattle, true); break;
                case StoryPage.Battle: if (battle == null) StartBattle(); else BattleScreen(); break;
                case StoryPage.AfterBattle:
                    Dialogue("after" + Branch, BackgroundForEncounter, "Após a batalha", () => Go(run.Fate == ChildFate.Saved ? StoryPage.LootLead : run.Fate == ChildFate.Absent ? StoryPage.Reward : StoryPage.Burial), true); break;
                case StoryPage.Food: Food(); break;
                case StoryPage.LootLead: Dialogue("loot", content.swamp, "O que ficou", () => Go(StoryPage.Reward), true); break;
                case StoryPage.Burial:
                    Draw(content.swamp, "Um enterro digno"); view.Actor(HeroPoses[1], .28f, .08f, .24f);
                    view.Text(Hero.DisplayName, "O protagonista se afasta do monte de terra onde enterrou a criança.");
                    view.Choice("Continuar", () => Go(StoryPage.Reward)); break;
                case StoryPage.Reward: Reward(); break;
                case StoryPage.Farewell:
                    if (run.Fate == ChildFate.Saved)
                    {
                        if (run.dialogue == 3 && !run.foodGiven)
                        {
                            if (run.food) { Go(StoryPage.Food); break; }
                            run.dialogue = content.Dialogue("farewell").Length - 1; Save();
                        }
                        Dialogue("farewell", content.swamp, "Despedida", () =>
                        {
                            var received = run.foodGiven && !run.crystal;
                            if (received) run.crystal = true;
                            Go(StoryPage.Exit);
                            if (received) view.ShowGain("Cristal do Destino", "Recebido na floresta.");
                        }, true);
                    }
                    else Go(StoryPage.Exit);
                    break;
                case StoryPage.Exit:
                    Draw(content.forestPath, "O caminho continua"); view.Actor(HeroPoses[1], .5f, .18f, .22f);
                    view.Text("A jornada", "O protagonista avança entre a floresta.");
                    view.Choice("Continuar", () => Go(StoryPage.Finished)); break;
                case StoryPage.Finished:
                    if (run.secondCampaign) { Go(StoryPage.ColdForest); break; }
                    Draw(content.forestPath, "Fim do primeiro encontro");
                    view.Text("A jornada continua", "O protagonista segue pela floresta.");
                    view.Choice("Continuar", () => Go(StoryPage.ColdForest), 0, 2);
                    view.Choice("Menu", Home, 1, 2); break;
                case StoryPage.ColdForest:
                    Dialogue("skeletonIntro", run.dialogue >= 3 ? content.coldClearing : content.coldForest, "A floresta fria", () => { run.PrepareGraveyard(); Go(StoryPage.Graveyard); }); break;
                case StoryPage.Graveyard: Graveyard(); break;
                case StoryPage.Grave: Grave(); break;
                case StoryPage.SkeletonEmergence:
                    Draw(content.skeletonHand, "Algo se move sob a terra");
                    view.Text("Entre os túmulos", "Uma mão esquelética rompe a terra. Um esqueleto sai do túmulo.");
                    view.Choice("Enfrentar", StartSkeletonBattle); break;
                case StoryPage.SkeletonBattle: if (battle == null) StartSkeletonBattle(); else BattleScreen(); break;
                case StoryPage.SkeletonLetter:
                    Letter(content.Script.skeletonLetter, () => Go(StoryPage.SkeletonReward)); break;
                case StoryPage.SkeletonReward: SkeletonReward(); break;
                case StoryPage.Castle:
                    Draw(content.mountain, "Além das árvores"); view.Actor(HeroPoses[1], .25f, .08f, .24f);
                    view.Text("O castelo", "Além do topo das árvores, uma montanha e um castelo muito distante surgem no horizonte.");
                    view.Choice("Voltar aos túmulos", () => { run.castleSeen = true; Go(StoryPage.Graveyard); }); break;
                case StoryPage.SkeletonFinished:
                    if (run.dialogue > 0) { BridgeApproach(); break; }
                    Draw(content.mountain, "O caminho para o castelo");
                    view.Text("A jornada continua", "A Ponte das Dores leva à entrada do castelo.");
                    view.Choice("Seguir para a ponte", () => { run.dialogue = 1; Save(); Render(); }, 0, 2);
                    view.Choice("Menu", Home, 1, 2); break;
                case StoryPage.Bridge: Bridge(); break;
                case StoryPage.BridgeCage: Cage(); break;
                case StoryPage.BridgeFall:
                    Dialogue("bridgeFall", run.dialogue == 0 ? content.bridge : content.lakeNight, "A queda",
                        () => { run.ReachLake(); Save(); Render(); }); break;
                case StoryPage.LakeOfTears:
                    Dialogue("lakeOfTears", run.dialogue == content.Dialogue("lakeOfTears").Length - 1 ? content.ruinsPath : content.lakeMorning,
                        "Lago das Lágrimas", () => { run.ReachWanderersStairs(); Save(); Render(); }); break;
                case StoryPage.WanderersStairs:
                    Dialogue("wanderersStairs", run.dialogue == 0 ? content.ruinsBones :
                        run.dialogue == 1 || run.dialogue == content.Dialogue("wanderersStairs").Length - 1 ? content.ruinsClearing : content.ruinsStairs,
                        "Escadarias dos Vagantes", () => { run.MeetGreaterSpecter(); Save(); Render(); }); break;
                case StoryPage.GreaterSpecterIntro:
                    Dialogue("greaterSpecterIntro", content.ruinsClearing, "Encontro III · Espectro Maior", StartGreaterSpecterBattle); break;
                case StoryPage.GreaterSpecterBattle:
                    if (battle == null || battle.State.Opponent.Id != run.RuinsOpponent) StartGreaterSpecterBattle(); else BattleScreen(); break;
                case StoryPage.GreaterSpecterAfter:
                    Dialogue("greaterSpecterAfter", run.dialogue == content.Dialogue("greaterSpecterAfter").Length - 1 ? content.ruinsCave : content.ruinsClearing,
                        "O Espectro Maior", () => { run.EnterCatacombs(); battle = null; Save(); Render(); }); break;
                case StoryPage.CatacombsEntrance:
                    if (run.dialogue == 0)
                    {
                        view.ChapterCard("CAPÍTULO III B\nAs Catacumbas do Desespero");
                        view.Choice("Continuar", () => { run.dialogue = 1; Save(); Render(); });
                    }
                    else Dialogue("catacombsIntro", content.catacombsScenes[run.dialogue == 1 ? 0 : run.dialogue == 2 ? 1 : 2],
                        "Catacumbas do Desespero", () => { run.BeginCrackExploration(); Save(); Render(); }, dialogueOffset: 1);
                    break;
                case StoryPage.CatacombsCracks: CatacombsCracks(); break;
                case StoryPage.CatacombsCrack: CatacombsCrack(); break;
                case StoryPage.CatacombsCollapse:
                    Draw(content.catacombsScenes[4], "Desabamento");
                    view.Text("As catacumbas", "Pedras deslizam e fecham o caminho. O protagonista corre para a frente, avançando pelo corredor.", true);
                    view.Choice("Continuar", () => { if (view.AdvanceText()) return; run.EnterMindMaze(); Save(); Render(); }); break;
                case StoryPage.MindMazeEntrance:
                    Draw(content.mazeScenes[0], "Labirinto de Mentes");
                    view.Text("Escolher caminho", "O túnel se divide em passagens iluminadas pelas vinhas.");
                    view.Hotspot("Caminho 1", .10f, .35f, EnterMaze, display: "Entrar", investigation: false);
                    view.Hotspot("Caminho 2", .62f, .35f, EnterMaze, display: "Entrar", investigation: false);
                    view.Choice("Menu", Home, style: StoryButtonStyle.Secondary); break;
                case StoryPage.MindMazeAcid:
                    Dialogue("mazeAcid", content.mazeScenes[0], "O ácido", () => { run.ContinueMindMaze(); SkipMazeTunnels(); Save(); Render(); }); break;
                case StoryPage.MindMaze: MindMaze(); break;
                case StoryPage.MindMazeGameOver:
                    Draw(content.catacombsScenes[0], "O fim");
                    view.Text("Game over", "O ácido consumiu a última vida do protagonista." + (mazeAcidDamage > 0 ? $" Ácido: -{mazeAcidDamage} HP." : "")); view.Choice("Menu", Home); break;
                case StoryPage.SerpentariumEntrance:
                    Dialogue("serpentariumIntro", content.serpentScenes[run.dialogue < 3 ? 0 : run.dialogue == 3 ? 1 : 2],
                        "A câmara do Serpentário", StartSerpentariumBattle); break;
                case StoryPage.SerpentariumBattle:
                    if (battle == null || battle.State.Opponent.Id != CombatantId.Serpentarium) StartSerpentariumBattle(); else BattleScreen(); break;
                case StoryPage.SerpentariumAfter: SerpentariumAfter(); break;
                case StoryPage.SoulsPrisonEntrance:
                    Dialogue("soulsPrisonIntro", content.prisonScenes[run.dialogue == 0 ? 0 : 1], "Prisão de Almas",
                        () => { run.EnterSoulsPrison(); Save(); Render(); }); break;
                case StoryPage.SoulsPrison: SoulsPrison(); break;
                case StoryPage.SoulsCell: SoulsCell(); break;
                case StoryPage.PrisonerIntro:
                    Dialogue("prisonerIntro", content.prisonScenes[7], "O prisioneiro", () => { run.MeetDevourer(); Save(); Render(); }); break;
                case StoryPage.DevourerIntro:
                    Dialogue("devourerIntro", content.prisonScenes[1], "O Devorador de Humanos", () => { run.ConsiderVenom(); Save(); Render(); }); break;
                case StoryPage.DevourerChoice: DevourerChoice(); break;
                case StoryPage.DevourerLastLine:
                    Dialogue("devourerLastLine", content.prisonScenes[1], "O Devorador de Humanos", StartDevourerBattle); break;
                case StoryPage.DevourerBattle:
                    if (battle == null || battle.State.Opponent.Id != CombatantId.HumanDevourer) StartDevourerBattle(); else BattleScreen(); break;
                case StoryPage.DevourerAfter:
                    var gateIntact = run.dialogue == 0 && lastDevourerMotion != (run, 0);
                    Dialogue("devourerAfter", content.prisonScenes[gateIntact ? 1 : 10], "O Devorador caiu",
                        () => { run.ReturnToPrisonAfterDevourer(); battle = null; Save(); Render(); }); break;
                case StoryPage.ReunificationEntrance:
                    Dialogue("reunification", content.reunionChamber, "O caminho reunificado",
                        () => StartCoroutine(OpenReunificationDoor())); break;
                case StoryPage.TreasureEntrance:
                    Dialogue("treasureEntrance", content.treasureScenes[run.dialogue == 0 ? 0 : 1], "Câmara das Relíquias",
                        () => { run.BeginGuardianQuestions(); Save(); Render(); }); break;
                case StoryPage.GuardianQuestions: GuardianQuestions(); break;
                case StoryPage.GuardianJudgment:
                    var disposition = run.GuardianPath();
                    Dialogue(disposition == GuardianDisposition.Pragmatic ? "guardianPragmatic" : disposition == GuardianDisposition.Just ? "guardianJust" : "guardianDisciplined",
                        content.treasureScenes[1], "O Guardião do Tesouro", FinishGuardianScene); break;
                case StoryPage.GuardianBattle:
                    if (battle == null || battle.State.Opponent.Id != CombatantId.TreasureGuardian) StartGuardianBattle(); else BattleScreen(); break;
                case StoryPage.GuardianAfter:
                    Dialogue(run.GuardianPath() != GuardianDisposition.Just ? "guardianAfterDisciplined" :
                        run.secondCampaign ? "secondGuardianAfterJust" : "guardianAfterJust",
                        content.treasureScenes[1], "O Guardião do Tesouro", FinishGuardianScene); break;
                case StoryPage.TreasureExplore: TreasureExplore(); break;
                case StoryPage.TreasureFinished:
                    Draw(content.treasureScenes[4], "A escadaria");
                    view.Actor(HeroPoses[1], .25f, .08f, .25f);
                    view.Text("Câmara das Relíquias", "Um caminho além da sala leva a uma passagem para uma escadaria ampla.");
                    view.Choice("Entrar na torre", () => { run.EnterTower(); Save(); Render(); }); break;
                case StoryPage.TowerEntrance:
                    Draw(content.towerArch, "Torre da Perdição");
                    view.Actor(HeroPoses[1], .27f, .08f, .23f);
                    view.Text("Torre da Perdição", "Um arco de pedra ocupa o centro da torre. Não há escada, mas algo no alto chama sua atenção.");
                    view.Choice("Olhar para cima", () => { run.BeginTowerPuzzle(); Save(); Render(); }); break;
                case StoryPage.TowerPuzzle:
                case StoryPage.TowerPortal:
                    Tower(); break;
                case >= StoryPage.PassageIntro: RenderFinale(); break;
                case StoryPage.LibraryEntrance:
                    Dialogue("libraryEntrance", content.libraryScenes[run.dialogue == 0 ? 0 : 1], "Biblioteca Viva", () => { run.ExploreLibrary(); Save(); Render(); }); break;
                case StoryPage.Library: Library(); break;
                case StoryPage.LibraryShelf: LibraryShelf(); break;
                case StoryPage.LibraryTable: LibraryTable(); break;
                case StoryPage.VampireIntro:
                    Dialogue("vampireIntro", content.libraryScenes[1], "O Vampiro", StartVampireBattle); break;
                case StoryPage.VampireBattle:
                    if (battle == null || battle.State.Opponent.Id != run.LibraryOpponent) StartVampireBattle(); else BattleScreen(); break;
                case StoryPage.VampireAfter:
                    Dialogue("vampireAfter", content.libraryScenes[1], "O Vampiro", () => { run.FinishVampireDialogue(); Save(); Render(); }); break;
                case StoryPage.VampireDecision: VampireDecision(); break;
                case StoryPage.LibraryExit:
                    Dialogue("libraryExit", content.libraryScenes[4], "Saída da Biblioteca", () => { run.ReturnFromLibrary(); battle = null; Save(); Render(); }); break;
                case StoryPage.AnteroomAfterLibrary: AnteroomAfterLibrary(); break;
                case StoryPage.Courtyard:
                    if (!run.courtyardTalked) Dialogue("courtyardIntro", run.dialogue == 0 ? content.courtyardEntrance : content.courtyardStatue, "Pátio dos Caídos", () => { run.courtyardTalked = true; run.dialogue = 0; Save(); Render(); });
                    else Dialogue("knightIntro", content.courtyard, "Encontro III · Cavaleiro", StartKnightBattle);
                    break;
                case StoryPage.KnightBattle: if (battle == null || battle.State.Opponent.Id != run.CourtyardOpponent) StartKnightBattle(); else BattleScreen(); break;
                case StoryPage.KnightReward: LaterReward(KnightEncounter); break;
                case StoryPage.Anteroom: AnteroomScreen(); break;
                case StoryPage.CarnalHall: CarnalHall(); break;
                case StoryPage.Cauldron: Cauldron(); break;
                case StoryPage.WerewolfEmergence: Dialogue("werewolfIntro", content.hall, "A criatura", StartWerewolfBattle); break;
                case StoryPage.WerewolfBattle: if (battle == null || battle.State.Opponent.Id != run.HallOpponent) StartWerewolfBattle(); else BattleScreen(); break;
                case StoryPage.WerewolfReward: LaterReward(WerewolfEncounter); break;
            }
        }

        private string Branch => run.secondCampaign ? "D" : run.Fate == ChildFate.Saved ? "A" : run.Fate == ChildFate.Dying ? "B" : "C";
        private Sprite BackgroundForEncounter => content.swamp;
        private Sprite BackgroundForMessage => run.page == StoryPage.Arrival ? content.distantVillage
            : run.page == StoryPage.Village ? content.village
            : run.page == StoryPage.House ? (run.room ? content.bedrooms[run.activeHouse-2] : content.houses[run.activeHouse])
            : run.page == StoryPage.Library || run.page == StoryPage.LibraryShelf || run.page == StoryPage.LibraryTable || run.page == StoryPage.VampireIntro ? content.libraryScenes[1]
            : run.page == StoryPage.AnteroomAfterLibrary ? content.anteroom
            : run.page == StoryPage.TreasureExplore || run.page == StoryPage.TreasureFinished ? content.treasureScenes[1]
            : run.page == StoryPage.CatacombsCracks ? content.catacombsScenes[2]
            : run.page == StoryPage.CatacombsCrack ? content.catacombsScenes[3]
            : run.page == StoryPage.CatacombsCollapse ? content.catacombsScenes[4]
            : run.page == StoryPage.MindMazeEntrance || run.page == StoryPage.MindMazeAcid || run.page == StoryPage.MindMaze ? content.mazeScenes[0]
            : run.page == StoryPage.SerpentariumAfter ? content.serpentScenes[2]
            : run.page == StoryPage.SoulsPrison ? content.prisonScenes[1]
            : run.page == StoryPage.SoulsCell ? content.prisonScenes[2]
            : run.page == StoryPage.DevourerChoice || run.page == StoryPage.DevourerLastLine ? content.prisonScenes[1]
            : run.page == StoryPage.BridgeCage ? content.cageInterior
            : run.page == StoryPage.Bridge || run.page == StoryPage.BridgeFall ? content.bridge
            : run.page == StoryPage.Anteroom ? content.anteroom
            : run.page == StoryPage.ColdForest ? content.coldForest
            : run.page == StoryPage.CarnalHall || run.page == StoryPage.Cauldron || run.page == StoryPage.WerewolfReward ? content.cauldrons
            : (int)run.page >= (int)StoryPage.Graveyard ? content.skeletonGraveyard : BackgroundForEncounter;
        private string CampaignTrack()
        {
            if (run.villageMeeting == VillageMeeting.Reunion) return "ChildTheme";
            if (run.secondPrison is > SecondPrisonStage.None and < SecondPrisonStage.Departed ||
                run.secondPrison == SecondPrisonStage.None && run.shadowDepths != ShadowDepthsStage.None)
                return "TheVerticalPrison";

            return run.page switch
            {
                StoryPage.Arrival or StoryPage.Village or StoryPage.House => "DammedVillage",
                StoryPage.BridgeFall when run.dialogue > 0 => "TheLake",
                >= StoryPage.LakeOfTears and <= StoryPage.GreaterSpecterAfter => "TheLake",
                StoryPage.Approach or StoryPage.Rescue or StoryPage.Battle or StoryPage.AfterBattle or
                    StoryPage.Food or StoryPage.LootLead or StoryPage.Burial or StoryPage.Reward or StoryPage.Farewell or
                    StoryPage.Exit or StoryPage.Finished or >= StoryPage.ColdForest and <= StoryPage.WerewolfEmergence or
                    >= StoryPage.LibraryEntrance and <= StoryPage.AnteroomAfterLibrary => "BoneForest",
                >= StoryPage.CatacombsEntrance and <= StoryPage.MindMaze or StoryPage.SerpentariumEntrance or
                    StoryPage.SerpentariumBattle or StoryPage.SerpentariumAfter => "CavesOfDispair",
                StoryPage.SoulsPrisonEntrance or >= StoryPage.SoulsPrison and <= StoryPage.DevourerAfter or
                    >= StoryPage.TreasureEntrance and <= StoryPage.TreasureFinished => "TheVerticalPrison",
                StoryPage.PassageThreat when run.necromancerSacrifice == NecromancerSacrifice.Hero => "Rebirth",
                StoryPage.PassageIntro or StoryPage.PassageThreat or StoryPage.PassageVictory => "TheOtherSide",
                StoryPage.FinaleBattle when run.finaleStage < 2 => "TheOtherSide",
                >= StoryPage.DeathDenAnteroom and <= StoryPage.FinaleDialogue => "TheDemonKing",
                _ => null
            };
        }

        private void Draw(Sprite image, string title, bool combat = false)
        {
            view.SetAmbience(CampaignTrack());
            var mazeExit = run.page == StoryPage.SerpentariumEntrance || run.page == StoryPage.SoulsPrisonEntrance;
            var announcement = notice ?? (mazeExit && mazeAcidDamage > 0 ? $"Ácido: -{mazeAcidDamage} HP" : null);
            view.Draw(image, title, "", view.Portrait || combat ? "" : Hero.DisplayName + "\n" + InventoryStats, chapter:
                    run.page >= StoryPage.DeathDenChapter && run.finaleStage >= 2 ? run.secondCampaign ? 8 : 6 :
                    run.page >= StoryPage.PassageIntro ? 5 :
                    run.shadowDepths != ShadowDepthsStage.None && run.secondPrison != SecondPrisonStage.Departed ? 7 :
                    run.page == StoryPage.ReunificationEntrance || run.page == StoryPage.TreasureEntrance ||
                    run.page == StoryPage.GuardianQuestions || run.page == StoryPage.GuardianJudgment || run.page == StoryPage.GuardianBattle ||
                    run.page == StoryPage.GuardianAfter || run.page == StoryPage.TreasureExplore || run.page == StoryPage.TreasureFinished ||
                    run.page is StoryPage.TowerEntrance or StoryPage.TowerPuzzle or StoryPage.TowerPortal ? 5 :
                    run.page >= StoryPage.LibraryEntrance || run.page == StoryPage.Anteroom || run.page == StoryPage.CarnalHall ||
                    run.page == StoryPage.Cauldron || run.page == StoryPage.WerewolfBattle || run.page == StoryPage.WerewolfReward || run.page == StoryPage.WerewolfEmergence ? 4 :
                    run.page >= StoryPage.CatacombsEntrance ? 3 :
                    run.page >= StoryPage.Bridge || run.page == StoryPage.SkeletonFinished && run.dialogue > 0 ? 2 : 1, notice: announcement,
                openInventory: inventoryReturn == null && !busy ? (Action)OpenInventory : null, combat: combat, page: run.page);
            if (image == content.swamp && ((run.secondCampaign && !run.previousChildSaved) ||
                (run.page == StoryPage.Burial || run.page == StoryPage.Reward) &&
                (run.Fate == ChildFate.Dying || run.Fate == ChildFate.Dead)))
                view.Actor(content.grave, .70f, .29f, .13f);
        }

        private void Dialogue(string id, Sprite background, string title, Action done, bool actors = false, int dialogueOffset = 0,
            Action advance = null)
        {
            var lines = content.Dialogue(id);
            if (run.dialogue - dialogueOffset >= lines.Length) { done(); return; }
            var cinematic = id == "intro" || id == "chapter";
            if (cinematic) view.ChapterCard(null);
            else Draw(background, title);
            if (actors) EncounterActors();
            if (run.page >= StoryPage.PassageIntro) DrawFinaleDialogue(id, lines[run.dialogue - dialogueOffset].speaker);
            if (run.page < StoryPage.PassageIntro && id is not ("secondReunification" or "secondGuardianAfterJust") &&
                (id.StartsWith("second", StringComparison.Ordinal) || run.secondCampaign && id is ("libraryEntrance" or "libraryExit")))
                DrawSecondCampaignActors(id);
            if ((id == "treasureEntrance" && run.dialogue != 0) ||
                (id == "guardianPragmatic" && (run.secondCampaign || run.dialogue < lines.Length - 1)) ||
                id is "guardianJust" or "guardianDisciplined")
                DrawGuardianMask();
            if (run.secondCampaign && id is "treasureEntrance" or "guardianPragmatic" or "guardianJust" or "guardianDisciplined")
            {
                if (id == "treasureEntrance" && run.dialogue == 0) view.Actor(HeroPoses[1], .32f, .12f, .18f);
                else DrawGuardianHero();
            }
            if (id == "courtyardIntro")
            {
                view.Actor(HeroPoses[1], .29f, .20f, .15f);
                if (run.dialogue > 0 && run.dialogue < lines.Length - 1) view.StatueGlow(.71f, .60f);
            }
            var inAnteroom = id == "anteroomIntro" || id == "anteroomReturn" || id == "anteroomAfterLibrary";
            if (inAnteroom)
            {
                view.Actor(HeroPoses[1], .31f, .10f, .27f);
                view.Effect("violet-glow", .64f, .725f, .17f, loop: true);
            }
            if (id == "hallIntro")
            {
                if (run.dialogue == 0)
                {
                    view.Actor(content.hallRemains, .23f, .23f, .15f);
                    view.Actor(content.hallChainedRemains, .62f, .55f, .24f);
                }
                else if (run.dialogue is >= 1 and <= 3)
                {
                    view.Actor(content.hallCreature, .34f, .35f, .13f);
                    view.Actor(content.hallCreature, .52f, .46f, .11f);
                    view.Actor(content.hallCreature, .70f, .37f, .14f);
                }
            }
            if (id is "reunification" or "secondReunification")
            {
                DrawReunificationHero();
                if (run.dialogue > 0 && (run.secondCampaign || run.dialogue < lines.Length - 1)) view.StatueGlow(.81f, .77f);
            }
            if (id == "bridgeFall") BridgeFallActors();
            if (id == "lakeOfTears" && run.dialogue < lines.Length - 1)
            {
                if (run.dialogue == 0)
                    view.Actor(Pose(HeroArt?.down, 2, HeroPoses[1]), .26f, .12f, .115f);
                else
                {
                    view.Actor(HeroPoses[1], .26f, .13f, .16f);
                    view.Actor(content.lakeLady, .54f, .48f, .105f);
                }
            }
            if (id == "wanderersStairs") StairsActors(lines.Length);
            if (id == "knightIntro" || id == "werewolfIntro")
            {
                if (id == "knightIntro") WideEncounterActors(CombatantId.Knight, content.knightPose);
                else
                {
                    view.Actor(HeroPoses[2], .27f, .12f, ApparentHeight(.36f, HeroPoses[2], run.hero, 4f));
                    view.Actor(content.werewolfPose, .55f, .37f,
                        ApparentHeight(.36f, content.werewolfPose, CombatantId.Werewolf, 5.5f));
                }
            }
            if (id == "greaterSpecterIntro" || id == "greaterSpecterAfter" && run.dialogue < 5)
            {
                var art = content.Art(CombatantId.GreaterSpecter);
                var sprite = Pose(id == "greaterSpecterAfter" ? art?.hurt : art?.combat, 1, content.greaterSpecter.Portrait);
                WideEncounterActors(CombatantId.GreaterSpecter, sprite);
            }
            var serpentDialogue = id == "serpentariumIntro" && run.dialogue >= 4;
            if (serpentDialogue)
            {
                var sprite = Pose(content.Art(CombatantId.Serpentarium)?.combat, 1, content.serpentarium.Portrait);
                EncounterFraming(CombatantId.Serpentarium, HeroPoses[1], sprite, combat: false);
            }
            if (id == "prisonerIntro") PrisonCellLayers(4, run.dialogue >= 13, run.dialogue);
            if (id == "soulsPrisonIntro" && run.dialogue == 1) PrisonOverviewActors();
            var guardianDialogue = id == "secondGuardianAfterJust" && run.dialogue < lines.Length - 1 ||
                (id is "guardianAfterJust" or "guardianAfterDisciplined") && (run.dialogue == 0 || run.secondCampaign);
            if (guardianDialogue)
            {
                var sprite = Pose(content.Art(CombatantId.TreasureGuardian)?.hurt, 1, content.treasureGuardian.Portrait);
                DrawGuardianHero();
                view.Actor(sprite, .50f, .40f, .34f);
                if (id == "secondGuardianAfterJust" && run.dialogue > 0)
                    DrawSceneItem(content.legionFragment, "Fragmento do Amuleto da Legião", .43f, .37f, .075f);
            }
            else if (id == "secondGuardianAfterJust") DrawGuardianHero();
            var vampireDialogue = id == "vampireIntro" && run.dialogue >= 2 || id == "vampireAfter";
            if (vampireDialogue)
            {
                view.Actor(HeroPoses[2], .24f, .10f, .24f);
                var art = content.Art(CombatantId.Vampire);
                var sprite = Pose(id == "vampireAfter" ? art?.hurt : art?.combat, 1, content.vampireStory.Portrait);
                view.Actor(sprite, .70f, .28f, .33f);
            }
            if (id is "devourerIntro" or "devourerLastLine") PrisonOverviewActors(showDevourer: true);
            var line = lines[run.dialogue - dialogueOffset];
            var lakeLadyVoice = line.speaker == "Dama do lago" && id is ("secondShadowTunnel" or "secondCemetery" or "secondKraken");
            view.Text(line.speaker == "Protagonista" ? Hero.DisplayName : line.speaker,
                line.text.Replace("[classe do protagonista]", Hero.DisplayName)
                    .Replace("[classe anterior]", run.hero == CombatantId.Warrior ? "mago" : "guerreiro")
                    .Replace("[cativo]", run.NecromancerCaptive == LegionAlly.LakeLady ? "ela" : "ele")
                    .Replace("[resposta a Charles]", run.villageVampireMet ? "Entendo. Pode me acompanhar?" : "Fique aqui. Estará seguro.")
                    .Replace("*coff*", "coff"), true,
                cinematic, closeUp: lakeLadyVoice ? null : CloseUp(id == "devourerAfter" && run.dialogue == lines.Length - 1 ? "Devorador" : line.speaker));
            view.Choice("Continuar", () => { if (!view.AdvanceText()) (advance ?? AdvanceDialogue)(); });
            if (id == "devourerAfter") DevourerAfterActors();
        }

        private void AdvanceDialogue() { run.dialogue++; Save(); Render(); }

        private void BridgeFallActors(Sprite pursuer = null, bool towardCourtyard = false)
        {
            var falling = Pose(HeroArt?.falling, run.dialogue == 0 ? 1 : 0, HeroPoses[1]);
            if (run.dialogue == 0)
            {
                var armor = pursuer != null;
                var attacker = view.Actor(pursuer ?? content.primordialBat, .71f, armor ? .57f : .45f, armor ? .17f : .18f);
                var hero = view.Actor(falling, armor ? .57f : .46f, armor ? .32f : .36f, .14f);
                var throwOffset = towardCourtyard ? new Vector2(.19f, .29f) :
                    armor ? new Vector2(-.43f, -.19f) : new Vector2(-.24f, -.21f);
                view.MoveActor(attacker, armor ? new Vector2(-.08f, -.21f) : new Vector2(-.25f, -.07f), .34f,
                    onArrival: () => view.MoveActor(hero, throwOffset, .68f, falling: true,
                        hideAtEnd: towardCourtyard, endScale: towardCourtyard ? .47f : 1f));
            }
            else
            {
                var hero = view.Actor(falling, .51f, .76f, .12f);
                view.MoveActor(hero, new Vector2(0, -.29f), .65f, falling: true, hideAtEnd: true,
                    onArrival: () => view.Effect("water-splash", .51f, .47f, .28f), endScale: .55f);
            }
        }

        private void StairsActors(int lineCount)
        {
            if (run.dialogue == 0)
            {
                view.Actor(HeroPoses[1], .40f, .22f, .13f);
                return;
            }
            if (run.dialogue == 1 || run.dialogue == lineCount - 1)
            {
                var landed = run.dialogue != 1;
                view.Actor(landed ? Pose(HeroArt?.down, 2, HeroPoses[1]) : HeroPoses[1], .34f, .27f, landed ? .09f : .13f);
                if (landed)
                    view.Actor(Pose(content.Art(CombatantId.GreaterSpecter)?.combat, 1, content.greaterSpecter.Portrait),
                        .67f, .42f, .14f);
                return;
            }
            if (run.dialogue == lineCount - 2)
            {
                var hero = view.Actor(Pose(HeroArt?.falling, 1, HeroPoses[1]), .49f, .27f, .135f);
                view.Actor(content.specterShock, .70f, .55f, .19f);
                view.Effect("shockwave", .51f, .39f, .39f);
                view.MoveActor(hero, new Vector2(-.24f, -.24f), .65f, falling: true);
                return;
            }

            view.Actor(HeroPoses[1], .49f, .27f, .14f);
            var distantGhost = view.Actor(content.wanderingGhost, .72f, .64f, .105f);
            var passingGhost = view.Actor(content.wanderingGhost, .64f, .50f, .11f);
            view.MoveActor(distantGhost, new Vector2(-.06f, -.09f), 1.4f);
            view.MoveActor(passingGhost, new Vector2(-.04f, -.08f), 1.3f);
            var speaker = view.Actor(run.dialogue >= 4 ? content.wanderingGhostFacingHero : content.wanderingGhost,
                .55f, .34f, .13f);
            if (run.dialogue < 4) view.MoveActor(speaker, new Vector2(-.08f, -.08f), .9f);
        }

        private void WideEncounterActors(CombatantId opponent, Sprite sprite)
        {
            var courtyard = opponent == CombatantId.Knight;
            view.Actor(HeroPoses[2], .29f, courtyard ? .20f : .27f,
                ApparentHeight(WideEncounterHeight, HeroPoses[2], run.hero, 4f));
            view.Actor(sprite, .69f, courtyard ? .39f : .42f, ApparentHeight(WideEncounterHeight, sprite, opponent, 5.5f));
        }

        private void EncounterActors()
        {
            var before = run.page == StoryPage.Rescue;
            view.Actor(HeroPoses[2], before ? .20f : .25f, .12f, ApparentHeight(.27f, HeroPoses[2], run.hero, 4f));
            if (before) view.Actor(content.goblinPoses[1], .68f, .32f, ApparentHeight(.43f, content.goblinPoses[1], CombatantId.Goblin, 5.5f));
            else view.Actor(content.goblinDead, .51f, .32f, .15f);
            DrawEncounterChild();
        }

        private void DrawEncounterChild()
        {
            var rescue = run.page == StoryPage.Rescue;
            var fighting = run.page == StoryPage.Battle;
            if (run.secondCampaign)
            {
                if (rescue) view.Actor(content.goblinDead, .76f, .30f, .125f);
                return;
            }
            var pendingRescue = rescue || fighting;
            var child = run.Fate == ChildFate.Saved ? (pendingRescue ? content.child : content.childSaved)
                : run.Fate == ChildFate.Dying && (pendingRescue || run.page == StoryPage.AfterBattle && run.dialogue < content.Dialogue("afterB").Length - 1)
                    ? content.childHurt : content.childDead;
            view.Actor(child, fighting ? .52f : rescue ? .76f : .78f, fighting ? .16f : rescue ? .30f : .35f,
                ApparentHeight(fighting ? .34f : .43f, child, .8f, run.Fate == ChildFate.Saved ? child.rect.height : 30f, 5.5f));
        }

        private void Village()
        {
            Draw(content.village, "A vila em ruínas");
            view.Actor(HeroPoses[1], .46f, .015f, .16f);
            if (run.pendingCry)
            {
                var cry = run.ExploredCount == 1 ? "Ahhhhhhhh!" : "Outro grito emerge da floresta.";
                if (run.ExploredCount == 1 && cryResponse)
                    view.Text(Hero.DisplayName, "Alguém ainda habita aquele local?", closeUp: HeroCloseUp);
                else
                    view.Text(run.ExploredCount == 3 ? "Terceiro grito" : "Um grito na floresta", cry, closeUp: content.forestCloseUp);
                if (run.ExploredCount == 1 && !cryResponse)
                {
                    view.Choice("Continuar", () => { cryResponse = true; Render(); });
                    return;
                }
                view.Choice("Investigar agora", () => { cryResponse = false; run.BeginRescue(); Save(); Render(); }, 0, 2);
                view.Choice("Continuar explorando", () => { cryResponse = false; run.ContinueExploration(); Save(); Render(); }, 1, 2, StoryButtonStyle.Secondary);
                return;
            }
            cryResponse = false;
            if (run.secondCampaign) AddSecondVillageActor();
            var points = new[] { new Vector2(.08f,.55f), new Vector2(.36f,.65f), new Vector2(.75f,.49f), new Vector2(.08f,.22f), new Vector2(.68f,.20f) };
            for (var i = 0; i < 5; i++)
            {
                var slot = i; var house = run.houses[i];
                var caption = "Casa " + (i + 1);
                var visited = (run.visited & (1 << house)) != 0;
                var reward = run.crystal && !run.equipment && house == (run.hero == CombatantId.Warrior ? 0 : 1);
                view.Hotspot(caption, points[i].x, points[i].y,
                    () => { run.EnterHouse(slot); Save(); Render(); }, visited, reward, display: "Entrar");
            }
            view.SetExplorationObjective($"Casas visitadas: {run.ExploredCount}/5.");
            if (run.ExploredCount > 0 || run.secondCampaign)
            {
                view.Choice(run.lastCallDeclined || run.secondCampaign && !run.previousChildSaved ? "Seguir para a floresta" : "Investigar o som",
                    () => { run.BeginRescue(); Save(); Render(); }, 0, 2);
                view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
            }
            else view.Choice("Menu", Home, style: StoryButtonStyle.Secondary);
        }

        private void MissionLetter()
        {
            var mage = run.hero == CombatantId.Mage;
            var text = content.Script.missionLetter.Replace("[saudação]", mage ? "Arcana sectator" : "Frater in armis")
                .Replace("[lema]", mage ? "Lux per tenebras erumpat" : "Vires tuae fatum tuum aperiant")
                .Replace("[ordem]", mage ? "A Ordem" : "A Irmandade");
            Letter(text, () => { run.missionLetterRead = true; Save(); ReturnFromInventory(); });
        }

        private void OpenInventory()
        {
            if (busy || inventoryReturn != null) return;
            inventoryReturn = resizeScreen ?? Render;
            InventoryScreen();
        }

        private void ReturnFromInventory()
        {
            var resume = inventoryReturn ?? Render;
            inventoryReturn = null;
            resume();
        }

        private void InventoryScreen()
        {
            resizeScreen = InventoryScreen;
            var entries = InventoryEntries();
            var pageSize = view.InventoryPageSize;
            var pages = Math.Max(1, (entries.Count + pageSize - 1) / pageSize);
            inventorySelection = Mathf.Clamp(inventorySelection, 0, Math.Max(0, entries.Count - 1));
            inventoryPage = inventorySelection / pageSize;
            var first = inventoryPage * pageSize;
            var visible = entries.Skip(first).Take(pageSize).ToArray();
            inventorySelection = visible.Length == 0 ? first : Mathf.Clamp(inventorySelection, first, first + visible.Length - 1);
            var selected = visible.Length == 0 ? default : entries[inventorySelection];
            view.Inventory(Hero.DisplayName + "\n" + InventoryStats, inventoryCategory,
                visible.Select(entry => entry.name + (string.IsNullOrEmpty(entry.status) ? "" : " · " + entry.status)).ToArray(),
                visible.Length == 0 ? -1 : inventorySelection - first, inventoryPage, pages,
                visible.Length == 0 ? "Selecione outra categoria para consultar seus itens." : selected.name + "\n" + selected.description,
                category => { inventoryCategory = category; inventoryPage = inventorySelection = 0; InventoryScreen(); },
                index => { inventorySelection = first + index; InventoryScreen(); },
                page => { inventoryPage = page; inventorySelection = page * pageSize; InventoryScreen(); },
                ReturnFromInventory, primaryLabel: selected.actionLabel, primary: selected.action);
        }

        private List<(string name, string description, string status, string actionLabel, Action action)> InventoryEntries()
        {
            var entries = new List<(string name, string description, string status, string actionLabel, Action action)>();
            void Add(bool has, string name, string description, string status = "x1", string actionLabel = null, Action action = null)
            { if (has) entries.Add((name, description, status, actionLabel, action)); }
            if (inventoryCategory == 0)
            {
                var battleHero = HasActiveBattle ? battle.State.Hero : null;
                var potions = StoryEncounter.LootHealingCount(run, ItemId.HealingPotion, battleHero);
                var elixirs = StoryEncounter.LootHealingCount(run, ItemId.LifeElixir, battleHero);
                var explorationHero = battleHero == null && StoryEncounter.CanUseLootHealing(run) ? LootHealingHero() : null;
                var healingActions = battleHero != null && CanUseBattleInventoryAction() ? battle.AvailableActions : null;
                var canHealOutside = explorationHero != null && !explorationHero.IsDefeated &&
                    explorationHero.CurrentHealth < explorationHero.Stats.MaximumHealth;
                AddLootHealing(ItemId.HealingPotion, potions, AbilityId.UseHealingPotion);
                AddLootHealing(ItemId.LifeElixir, elixirs, AbilityId.UseLifeElixir);
                void AddLootHealing(ItemId item, int count, AbilityId ability)
                {
                    var usable = canHealOutside || healingActions?.Contains(ability) == true;
                    var detail = LootHealingDescription(item) + (battleHero != null ? " Usa o turno." : "");
                    Add(count > 0, LootHealingName(item), detail, $"x{count}", usable ? "Usar" : null,
                        usable ? () => UseLootHealingFromInventory(item, ability) : null);
                }
                Add(run.food, "Porção de comida", "Sopa de legumes.");
                Add(run.healingPotion, "Poção das Catacumbas", "Recupera 40 HP quando pode ser usada.", actionLabel: "Usar", action: UseInventoryPotion);
                Add(run.crystal, "Cristal do Destino", "Um cristal recebido durante a jornada.");
                var melodyClues = Enumerable.Range(1, 6).Where(run.HasMelodyFragment)
                    .Select(fragment => $"{fragment}. {MelodyFragmentNotes[fragment - 1]}").ToArray();
                Add(melodyClues.Length > 0, "Pergaminho da Melodia Anciã", string.Join("\n", melodyClues), $"{melodyClues.Length}/6");
                if (run.SalvationFragments > 0)
                {
                    var sources = run.LegionFragmentSources.Select(LegionFragmentName);
                    var status = run.LegionAmuletActive ? $"{run.SalvationFragments} fragmentos" : "1/2 fragmentos";
                    Add(true, "Amuleto da Legião", "Fragmentos reunidos\n" +
                        string.Join("\n", sources), status);
                }
                Add(run.unionGem, "Gema da União", "Permite convocar aliados com o Amuleto da Legião.");
                if (run.AvailableLegionAllies != LegionAlly.None)
                {
                    var allies = Enum.GetValues(typeof(LegionAlly)).Cast<LegionAlly>()
                        .Where(ally => ally != LegionAlly.None && (run.AvailableLegionAllies & ally) != 0)
                        .Select(ally =>
                        {
                            var profile = StoryEncounter.LegionAllyProfile(ally);
                            var stats = profile.Stats;
                            var heal = profile.FirstHitHeal > 0 ? $"\nRecupera {profile.FirstHitHeal} HP após sobreviver ao primeiro golpe." : "";
                            return $"{profile.Name}\nHP {stats.MaximumHealth} · ATQ {stats.Attack} · DEF {stats.Defense}{heal}";
                        });
                    Add(true, "Aliados da Legião", string.Join("\n\n", allies), "");
                }
                Add(run.redKey, "Chave Rubra", "Uma chave encontrada durante a jornada.");
                Add(run.blueKey, "Chave Azul", "Uma chave encontrada durante a jornada.");
                Add(run.purpleKey, "Chave Púrpura", "Uma chave encontrada durante a jornada.");
                Add(run.goldKey, "Chave Áurea", "Uma chave encontrada durante a jornada.");
                Add(run.greenKey, "Chave Virente", "Uma chave encontrada durante a jornada.");
                Add(run.ebonyKey, "Chave Ébano", "Uma chave encontrada durante a jornada.");
                Add(run.whiteKey || run.secondCampaign && run.HasSecondPrisonKey && !run.secondPrisonReleased, "Chave Alva", "Uma chave encontrada durante a jornada.");
                Add(run.indigoKey || run.HasShadowCrystal(5) && run.secondPrisonIndigoCell == 0, "Chave Índigo", "Uma chave encontrada durante a jornada.");
                Add(run.HasShadowCrystal(4), "Sino de bronze", "Um pequeno sino de bronze.");
                Add(run.flint, "Pederneira e metal", "Instrumentos para acender fogo.");
                Add(run.woodenStake, "Estaca de madeira", "Uma estaca encontrada no salão.");
                Add(run.emptyFlask, "Frasco vazio", "Um pequeno frasco de vidro.");
                Add(run.poisonFlask, "Frasco de veneno", "Um frasco com veneno do Serpentário.");
                var resources = InventoryResources();
                Add(resources.scrolls > 0, "Pergaminho Misterioso", "Em combate, cura 50% do HP máximo quando o HP está em 30% ou menos.", "x" + resources.scrolls);
                Add(resources.horns > 0, "Chifre da Irmandade", "Em combate, prepara uma proteção contra um golpe letal.", "x" + resources.horns);
                void Reward(ItemId id, IReadOnlyList<ItemConfiguration> offer, string source)
                {
                    if (id == ItemId.None) return;
                    var item = offer.First(x => x.Id == id);
                    Add(true, "Saque · " + source + ": " + item.DisplayName, "Registrado após o encontro. Efeito ao receber: " + DescribeItem(item) + ".", "Recebido");
                }
                if (run.reward != ItemId.None) Reward(run.reward, StoryEncounter.Rewards(run, Encounter), Encounter.Opponent.DisplayName);
                if (run.skeletonReward != ItemId.None) Reward(run.skeletonReward, StoryEncounter.SkeletonRewards(run, SkeletonEncounter), SkeletonEncounter.Opponent.DisplayName);
                if (run.knightReward != ItemId.None) Reward(run.knightReward, StoryEncounter.LaterRewards(run, KnightEncounter), KnightEncounter.Opponent.DisplayName);
                if (run.werewolfReward != ItemId.None) Reward(run.werewolfReward, StoryEncounter.LaterRewards(run, WerewolfEncounter), WerewolfEncounter.Opponent.DisplayName);
                if (run.primordialReward != ItemId.None) Reward(run.primordialReward, StoryEncounter.PrimordialRewards(run, Encounter), VampireStory.DisplayName);
            }
            else if (inventoryCategory == 1)
            {
                Add(run.equipment, run.hero == CombatantId.Mage ? "Manto de Chamas" : "Espada do Caos", "Equipamento encontrado na vila, ativo nos encontros.", "Equipado");
                Add(run.mirrorShield, "Escudo Espelho", "Aumenta a defesa e reflete parte do golpe ao defender.", "Equipado");
                Add(run.amethystAmulet, "Amuleto Ametista", "Absorve parte do dano recebido.", "Equipado");
                Add(run.legendaryCollected, run.hero == CombatantId.Warrior ? "Armadura de Excelsior" : "Grimório do Apocalipse", "Relíquia encontrada na Câmara das Relíquias.", "Obtido");
                Add(run.iceBlast, "Rajada de Gelo", "Habilidade aprendida durante a jornada.", "Aprendida");
                Add(run.forbiddenGuillotine, "Guilhotina Proibida", "Habilidade aprendida durante a jornada.", "Aprendida");
                Add(run.arcaneLightning, "Relâmpago Arcano", "Habilidade aprendida durante a jornada.", "Aprendida");
                Add(run.secretRiposte, "Riposta Secreta", "Habilidade aprendida durante a jornada.", "Aprendida");
            }
            else
            {
                Add(true, "Carta da Missão", "A carta recebida antes de partir para a vila.", "", "Ler", MissionLetter);
                Add(run.bestiary, "Bestiário", "Registros das criaturas encontradas.", "", "Ler", Bestiary);
            }
            return entries;
        }

        private (int scrolls, int horns) InventoryResources()
        {
            if (HasActiveBattle) return (battle.State.Hero.HopeScrolls, battle.State.Hero.GuardianHorns);
            if (run.page >= StoryPage.PassageIntro) return (run.finaleScrolls, run.finaleHorns);
            if (run.guardianDefeated) return (run.guardianScrolls, run.guardianHorns);
            if (run.secondPrison != SecondPrisonStage.None)
            {
                var hero = SecondPrisonHero;
                return (hero.HopeScrolls, hero.GuardianHorns);
            }
            if (run.primordialReward != ItemId.None)
            {
                var hero = VampireVictoryHero;
                return (hero.HopeScrolls, hero.GuardianHorns);
            }
            if (run.vampireDefeated) return (run.vampireScrolls, run.vampireHorns);
            if (run.devourerDefeated) return (run.devourerScrolls, run.devourerHorns);
            if (run.serpentDefeated) return (run.serpentScrolls, run.serpentHorns);
            if (run.specterDefeated) return (run.specterScrolls, run.specterHorns);
            if (run.werewolfDefeated) return (run.werewolfScrolls, run.werewolfHorns);
            if (run.knightDefeated) return (run.knightScrolls, run.knightHorns);
            if (run.skeletonDefeated) return (run.skeletonScrolls, run.skeletonHorns);
            return (run.reward == ItemId.HopeScroll ? 1 : 0, run.reward == ItemId.BrotherhoodHorn ? 1 : 0);
        }

        private void UseInventoryPotion()
        {
            var healed = StoryEncounter.UseCatacombsPotion(run, HeroConfiguration, Encounter, SkeletonEncounter);
            if (healed) { Save(); InventoryScreen(); }
            else Message("Poção de cura", "A poção não pode ser usada agora.", InventoryScreen);
        }

        private bool CanUseBattleInventoryAction() =>
            !battle.State.KingConfrontation || shownKingConfrontation == battle &&
                kingConfrontationLine >= content.Dialogue("secondKingConfrontation").Length;

        private CombatantState LootHealingHero()
        {
            if (run.page >= StoryPage.PassageIntro) return RestoreFinaleHero(run);
            if (run.guardianDefeated) return GuardianVictoryHero;
            if (run.secondPrison != SecondPrisonStage.None) return SecondPrisonHero;
            if (run.vampireDefeated) return VampireVictoryHero;
            if (run.vampireAppeared)
                return StoryEncounter.RestoreVampireEntry(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);
            if (run.devourerDefeated) return DevourerVictoryHero;
            if (run.serpentDefeated) return SerpentVictoryHero;
            if (run.mazeStarted) return StoryEncounter.RestoreMazeHero(run, HeroConfiguration, Encounter, SkeletonEncounter);
            if (run.specterDefeated) return SpecterVictoryHero;
            if (run.werewolfDefeated)
                return StoryEncounter.RestoreWerewolfVictory(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);
            if (run.knightDefeated)
                return StoryEncounter.RestoreKnightVictory(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter);
            return StoryEncounter.RestoreEarlyInventoryHero(run, HeroConfiguration, Encounter, SkeletonEncounter);
        }

        private void UseLootHealingFromInventory(ItemId item, AbilityId ability)
        {
            if (busy || inventoryReturn == null) return;
            if (HasActiveBattle)
            {
                if (!CanUseBattleInventoryAction() || !battle.AvailableActions.Contains(ability)) return;
                ReturnFromInventory();
                SubmitBattle(ability);
                return;
            }
            if (!StoryEncounter.CanUseLootHealing(run)) return;
            var healed = StoryEncounter.UseLootHealing(run, LootHealingHero(), item);
            if (healed == 0) return;
            Save();
            ReturnFromInventory();
            view.PlaySound("Heal");
            view.ShowGain(LootHealingName(item), HealingDetail(healed));
        }

        private void Bestiary()
        {
            var current = battle?.State.Opponent.Id ?? CombatantId.None;
            bool Known(CombatantId id, bool encountered) => encountered || current == id;
            var entries = new List<string>();
            if (run.secondCampaign && run.villageReunited && run.bestiary)
            {
                entries.AddRange(content.Script.secondBestiary.Select(entry => entry.title + "\n" + entry.text));
            }
            else if (run.secondCampaign)
            {
                var known = new HashSet<string> { current.ToString() };
                void Record(CombatantId id, bool encountered)
                {
                    if (encountered) known.Add(id.ToString());
                }

                Record(run.FirstOpponent, run.victoryHealth > 0);
                Record(run.GraveOpponent, run.skeletonDefeated);
                Record(run.CourtyardOpponent, run.knightDefeated);
                Record(run.RuinsOpponent, run.specterDefeated);
                Record(run.HallOpponent, run.werewolfDefeated);
                Record(run.LibraryOpponent, run.vampireDefeated);
                Record(CombatantId.Vampire, run.villageVampireMet);
                Record(CombatantId.CrystalKraken, run.shadowDepths == ShadowDepthsStage.Bridge);
                Record(CombatantId.HumanDevourer, run.secondPrisonDevourerDefeated);
                Record(CombatantId.TreasureGuardian, run.guardianResolved);
                Record(CombatantId.Necromancer, run.necromancerFirstDefeated);
                entries.AddRange(content.Script.secondBestiary.Where(entry => known.Contains(entry.id))
                    .Select(entry => entry.title + "\n" + entry.text));
            }
            else
            {
                if (Known(CombatantId.Goblin, run.victoryHealth > 0))
                    entries.Add(Entry(Encounter.Opponent, "Verde, pequeno e violento."));
                if (Known(CombatantId.Skeleton, run.skeletonAppeared))
                    entries.Add(Entry(SkeletonEncounter.Opponent, "Restos mortais reanimados."));
                if (Known(CombatantId.Knight, run.knightDefeated))
                    entries.Add(Entry(KnightEncounter.Opponent, "Um antigo herói caído."));
                if (Known(CombatantId.Werewolf, run.werewolfAppeared))
                    entries.Add(Entry(WerewolfEncounter.Opponent, "Fera chamada pela lua."));
                if (Known(CombatantId.Vampire, run.vampireDefeated))
                    entries.Add(Entry(VampireStory, "Criatura da noite e do sangue."));
                if (Known(CombatantId.TreasureGuardian, run.guardianDefeated))
                    entries.Add(Entry(TreasureGuardian));
            }
            if (run.page >= StoryPage.FinaleIntro && run.finaleStage >= 5)
                entries.Add("REI DEMÔNIO · FORMA 1\nLança Demoníaca atravessa a defesa. Espelho Maligno reflete de 50% a 75% do golpe.");
            if (run.page >= StoryPage.FinaleIntro && run.finaleStage == 6)
                entries.Add("REI DEMÔNIO · FORMA 2\nAprende ataques repetidos com Reflexo da Morte. Restrição Real suprime um equipamento e Absorção Vital drena HP.");
            Message("Bestiário", entries.Count == 0 ? "Nenhuma criatura registrada." : string.Join("\n\n", entries), InventoryScreen);

            static string Entry(CombatantConfiguration combatant, string description = "")
            {
                var stats = combatant.BaseStats;
                var heading = $"{combatant.DisplayName.ToUpperInvariant()} · HP {stats.MaximumHealth} · ATQ {stats.Attack} · DEF {stats.Defense}";
                return description.Length == 0 ? heading : $"{heading}\n{description}";
            }
        }

        private void BridgeApproach()
        {
            var lines = new[] { "Esse lugar, esquecido pela luz, emana uma energia sinistra.",
                "Os ventos cantam uma melodia de morte.", "Quantas vidas se perderam dentro e fora desses muros…" };
            if (run.dialogue == 1)
            {
                view.ChapterCard("CAPÍTULO II\nA Entrada do Abismo");
                view.Choice("Continuar", () => { run.dialogue++; Save(); Render(); });
                return;
            }
            var index = run.dialogue - 2;
            if (index >= lines.Length) { run.dialogue = 0; run.EnterBridge(); Save(); Render(); return; }
            Draw(content.bridgeFar, "Ponte das Dores");
            view.Actor(HeroPoses[1], .5f, .06f, .25f);
            view.Text("Narrador", lines[index], true);
            view.Choice("Continuar", () => { if (view.AdvanceText()) return; run.dialogue++; Save(); Render(); });
        }

        private void Letter(string text, Action done, int offset = 0)
        {
            resizeScreen = () => Letter(text, done, offset);
            var next = offset + view.Letter(content.letterOpened, text.Substring(offset));
            while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
            view.Choice("Continuar", () =>
            {
                if (view.AdvanceText()) return;
                if (next >= text.Length) done();
                else { view.PlaySound("Paper"); Letter(text, done, next); }
            });
        }

        private void Graveyard()
        {
            Draw(content.skeletonGraveyard, "A clareira dos túmulos");
            view.Actor(HeroPoses[1], .5f, .02f, .17f);
            var points = new[] { new Vector2(.23f,.63f), new Vector2(.68f,.55f), new Vector2(.08f,.40f),
                new Vector2(.50f,.37f), new Vector2(.10f,.18f), new Vector2(.74f,.23f) };
            for (var i = 0; i < points.Length; i++)
            {
                var slot = i; var visited = (run.gravesVisited & (1 << slot)) != 0;
                var grave = (GraveContent)run.graves[i];
                var reward = run.crystal && !visited && (grave == GraveContent.LucyLetter || grave == GraveContent.SamuelLetter);
                var danger = run.crystal && run.TriggersSkeleton(slot);
                view.Hotspot("Túmulo " + (slot + 1), points[i].x, points[i].y,
                    () => { run.EnterGrave(slot); Save(); Render(); }, visited, reward: reward, danger: danger);
            }
            view.SetContext($"Túmulos examinados: {run.GravesExplored}/6.");
            if (run.castleSeen)
            { view.Choice("Seguir viagem", () => Go(StoryPage.SkeletonFinished), 0, 2); view.Choice("Menu", Home, 1, 2); }
            else view.Choice("Menu", Home);
        }

        private void Bridge()
        {
            Draw(content.bridge, "Ponte das Dores");
            if (run.secondCampaign) view.Actor(HeroPoses[1], .54f, .12f, .20f);
            var points = new[] { new Vector2(.165f,.43f), new Vector2(.28f,.50f), new Vector2(.40f,.55f),
                new Vector2(.51f,.61f), new Vector2(.79f,.63f), new Vector2(.83f,.51f), new Vector2(.87f,.39f) };
            for (var i = 0; i < points.Length; i++)
            {
                var slot = i; var cage = (CageContent)run.cages[i];
                var visited = (run.cagesVisited & (1 << run.cages[i])) != 0;
                var reward = run.crystal && (cage == CageContent.RedKey && !run.redKey ||
                    cage == CageContent.LetterAndAmulet && run.hero == CombatantId.Mage && !run.amethystAmulet ||
                    cage == CageContent.MirrorShield && run.hero == CombatantId.Warrior && !run.mirrorShield ||
                    cage == CageContent.IceBlast && run.hero == CombatantId.Mage && !run.iceBlast ||
                    cage == CageContent.ForbiddenGuillotine && run.hero == CombatantId.Warrior && !run.forbiddenGuillotine);
                view.Hotspot("Gaiola " + (i + 1), points[i].x, points[i].y,
                    () => { run.EnterCage(slot, explorationRandom); Save(); Render(); }, visited, reward: reward, display: "Examinar");
            }
            view.SetContext($"Gaiolas examinadas: {run.CagesExplored}/7.");
            if (run.secondCampaign && run.CagesExplored == 0)
                view.Text("Narrador", "Há corpos nas gaiolas. Algumas das pessoas ainda vivas pedem ajuda.");
            view.Choice("Entrar no castelo", () => { run.LeaveBridge(); run.dialogue = 0; Save(); Render(); }, 0, 2);
            view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
        }

        private void Cage()
        {
            var cage = (CageContent)run.activeCage;
            var collected = cage == CageContent.LetterAndAmulet && run.amethystAmulet || cage == CageContent.RedKey && run.redKey ||
                cage == CageContent.MirrorShield && run.mirrorShield || cage == CageContent.Flint && run.flint || cage == CageContent.BlueKey && run.blueKey ||
                cage == CageContent.IceBlast && run.iceBlast || cage == CageContent.ForbiddenGuillotine && run.forbiddenGuillotine;
            Draw(content.cageInterior, "Dentro da gaiola");
            var melodyFragment = run.secondCampaign && cage == CageContent.Remains && !run.HasMelodyFragment(5);
            var remains = cage switch
            {
                CageContent.LetterAndAmulet when !collected => content.bridgeLetterAmulet,
                CageContent.MirrorShield when !run.crowScared => content.bridgeCrow,
                CageContent.MirrorShield when !collected => content.bridgeShield,
                _ when run.activeCage < (int)CageContent.Flint => content.cages[run.activeCage],
                _ => null
            };
            if (remains != null) view.Actor(remains, .51f, .16f, .48f);
            if (melodyFragment) DrawSceneItem(content.melodyFragments[4], "Fragmento 5 da Melodia Anciã", .67f, .23f, .085f);
            if (cage == CageContent.LetterAndAmulet && collected)
                view.Actor(content.graveObjects[0], .51f, .26f, .09f);
            if (!collected && cage is not (CageContent.Remains or CageContent.LetterAndAmulet or CageContent.MirrorShield))
            {
                (Sprite item, string label) = cage switch
                {
                    CageContent.RedKey => (content.redKeyArt, "Chave Rubra"),
                    CageContent.Flint => (content.cages[run.activeCage], "Pederneira e metal"),
                    CageContent.BlueKey => (content.crackItems[5], "Chave Azul"),
                    CageContent.IceBlast => (content.iceBlastScroll, "Rajada de Gelo"),
                    _ => (content.guillotinePage, "Guilhotina Proibida")
                };
                DrawSceneItem(item, label, cage == CageContent.RedKey ? .55f : .52f,
                    cage == CageContent.RedKey ? .24f : .27f, cage == CageContent.RedKey ? .08f : .14f);
            }
            var descriptions = new[] { "Restos de uma pessoa, algemas e trapos repousam no fundo.",
                "Há ossos, uma carta e um amuleto arroxeado.", "Uma chave avermelhada está entre os ossos.",
                "Um corvo se alimenta dos restos. Há algo redondo e brilhante sob eles.",
                "Há pederneiras e um pedaço de metal.", "Uma chave azulada está no fundo da gaiola.",
                "Há um pergaminho antigo no fundo da gaiola.", "Há uma página antiga de combate no fundo da gaiola." };
            view.Text("Investigar", collected ? "O objeto já foi recolhido." :
                cage == CageContent.MirrorShield && run.crowScared ? "Os restos escondiam um escudo espelhado." : descriptions[run.activeCage]);
            if (cage == CageContent.LetterAndAmulet)
                view.Hotspot("Ler carta", .45f, .26f, () => Letter(content.Script.prisonerLetter, Render));
            var hasObject = melodyFragment || cage != CageContent.Remains && !collected;
            if (melodyFragment)
                view.Choice("Recolher fragmento", () => Collected(run.CollectMelodyKeepsake(), "Fragmento 5 da Melodia Anciã", "Si"), 0, 2);
            else if (cage == CageContent.MirrorShield && !run.crowScared && hasObject)
                view.Choice("Espantar corvo", () => { run.ScareBridgeCrow(); Save(); Render(); }, 0, 2);
            else if (hasObject)
                view.Choice("Recolher objeto", () =>
                {
                    var obtained = run.CollectBridgeItem(); Save();
                    var result = obtained ? cage == CageContent.IceBlast ? "Você aprendeu Rajada de Gelo." : cage == CageContent.ForbiddenGuillotine ? "Você aprendeu Guilhotina Proibida." : "Objeto recolhido." : cage == CageContent.MirrorShield && run.hero == CombatantId.Mage
                        ? "O escudo é pesado demais para levantar." : cage == CageContent.LetterAndAmulet && run.hero == CombatantId.Warrior
                        ? "Você tenta pegar o amuleto arroxeado, porém ele se expande, criando espinhos, e fura sua mão, caindo de volta no fundo da gaiola." : cage == CageContent.IceBlast && run.hero == CombatantId.Warrior
                        ? "Um pergaminho com uma linguagem arcana que você não entende." : cage == CageContent.ForbiddenGuillotine && run.hero == CombatantId.Mage
                        ? "A página ensina um golpe com uma arma que você não possui." : "Não há outro objeto para recolher.";
                    Message("Gaiola", result, Render);
                    if (obtained) ShowBridgeGain(cage);
                }, 0, 2);
            view.Choice("Voltar à ponte", () => { run.LeaveCage(); Save(); Render(); }, hasObject ? 1 : 0,
                hasObject ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void AnteroomDialogue(string id, Action done)
        {
            Dialogue(id, content.anteroomStatue ?? content.anteroom, "Antessala Efêmera", done);
        }

        private void Passage(Sprite background, string title, Color? portal = null, Action compose = null)
        {
            Draw(background, title);
            if (portal.HasValue) DrawAnteroomPortal(portal.Value);
            compose?.Invoke();
            resizeScreen = () => Passage(background, title, portal, compose);
            view.Choice("Continuar", Render);
        }

        private void DrawAnteroomPortal(Color portal) =>
            view.Effect("anteroom-portal", .50f, .565f, .36f, loop: true, heightScale: 1.57f, tint: portal);

        private void OpenAnteroom(Action open, Color32 portal, bool rewind = false)
        {
            if (run.secondCampaign)
            {
                StartCoroutine(CrossSecondAnteroom(open, portal, rewind));
                return;
            }
            open(); Save();
            view.PlaySound("Lock");
            Passage(content.anteroomOpenedDoor ?? content.anteroom, "Antessala Efêmera", portal);
        }

        private void AnteroomScreen()
        {
            if (!run.anteroomTalked)
            {
                AnteroomDialogue(run.werewolfDefeated ? "anteroomReturn" : "anteroomIntro",
                    () => { run.anteroomTalked = true; run.dialogue = 0; Save(); Render(); }); return;
            }
            Draw(content.anteroom, "Antessala Efêmera");
            view.Text(run.hero == CombatantId.Mage ? "Fenda Espaço-Temporal" : "Portal Misterioso", "Escolha como abrir a porta.");
            var choices = new List<(string label, Action action)>();
            choices.Add(("Abrir sem chave", () => OpenAnteroom(() => { run.ReturnToColdForest(); battle = null; },
                run.secondCampaign ? new Color32(255, 255, 255, 255) : new Color32(155, 205, 227, 255), rewind: true)));
            if (run.redKey) choices.Add(("Usar Chave Rubra", () => OpenAnteroom(run.EnterCarnalHall, new Color32(255, 100, 85, 255))));
            if (run.purpleKey) choices.Add(("Usar Chave Púrpura", () => OpenAnteroom(run.EnterLibrary, new Color32(213, 130, 255, 255))));
            if (!run.secondCampaign && run.blueKey) choices.Add(("Usar Chave Azul", () => Message("Em desenvolvimento", "O caminho da chave azul ainda está em desenvolvimento.", Render)));
            choices.Add(("Menu", Home));
            for (var i = 0; i < choices.Count; i++)
            { var choice = choices[i]; view.Choice(choice.label, choice.action, i, choices.Count); }
        }

        private void Library()
        {
            Draw(content.libraryScenes[1], "Biblioteca Viva");
            if (run.secondCampaign)
                view.Actor(HeroPoses[1], .31f, .24f, .14f);
            else view.Actor(content.libraryScenes[10], .50f, .04f, .25f);
            var points = new[] { new Vector2(.03f,.24f), new Vector2(.08f,.55f), new Vector2(.27f,.66f),
                new Vector2(.65f,.66f), new Vector2(.81f,.55f), new Vector2(.86f,.24f), new Vector2(.45f,.14f) };
            for (var i = 0; i < points.Length; i++)
            {
                var slot = i; var shelf = run.libraryShelves[i]; var visited = (run.libraryVisited & (1 << shelf)) != 0;
                view.Hotspot("Estante " + (i + 1), points[i].x, points[i].y,
                    () => { run.EnterLibraryShelf(slot); Save(); Render(); }, visited,
                    reward: run.crystal && (shelf == 1 && !run.goldKey || shelf == 4 && run.hero == CombatantId.Mage && !run.arcaneLightning || shelf == 5 && run.hero == CombatantId.Warrior && !run.secretRiposte),
                    danger: run.crystal && shelf == 6 && !run.vampireAppeared, display: "Examinar");
            }
            view.Hotspot("Mesa", .44f, .28f, () => { run.EnterLibraryTable(); Save(); Render(); }, reward: run.crystal && !run.greenKey);
            view.Text("Investigar", "Examine as estantes e a mesa no centro da biblioteca.");
            if (run.secondCampaign && run.vampireDefeated)
                view.Choice("Sair da biblioteca", () => Go(StoryPage.LibraryExit), 0, 2);
            view.Choice("Menu", Home, run.secondCampaign && run.vampireDefeated ? 1 : 0, run.secondCampaign && run.vampireDefeated ? 2 : 1);
        }

        private void LibraryShelf()
        {
            var shelf = run.activeShelf;
            Draw(content.libraryScenes[2], "Estante");
            var item = shelf switch
            {
                0 or 2 => content.libraryScenes[5],
                1 when !run.goldKey => content.libraryScenes[6],
                3 => content.libraryScenes[7],
                4 when !run.arcaneLightning => content.lightningScroll,
                5 when !run.secretRiposte => content.ripostePage,
                6 when !run.bestiary && !run.secondCampaign => content.libraryScenes[8],
                _ => null
            };
            if (item != null) view.Actor(item, .55f, shelf == 3 ? .17f : .29f, shelf is 0 or 2 or 3 or 6 ? .36f : .19f);
            if (shelf == 3) view.Actor(content.graveObjects[0], .62f, .30f, .12f);
            var descriptions = new[] { "Um diário está entre os livros.", "Uma chave amarelada repousa entre livros antigos.", "Outro diário repousa na estante.",
                "Uma pilha de roupas ensanguentadas guarda uma carta.", "Um pergaminho antigo contém o Relâmpago Arcano.",
                "Uma página antiga contém a Riposta Secreta.", "Um livro envolvido por rosas tem os talos espinhosos fechando suas páginas." };
            view.Text("Estante", item == null ? "Não há nenhum objeto para recolher nesta estante." : descriptions[shelf]);
            Action action = null; string label = null;
            if (shelf == 0 || shelf == 2 || shelf == 3)
            {
                label = "Ler"; var text = shelf == 0 ? content.Script.warriorDiary : shelf == 2 ? content.Script.vampireDiary : content.Script.joanaLetter;
                action = () => Letter(text, Render);
            }
            else if (shelf == 1 && !run.goldKey || shelf == 4 && !run.arcaneLightning || shelf == 5 && !run.secretRiposte || shelf == 6 && !run.bestiary && !run.secondCampaign)
            {
                label = shelf == 4 || shelf == 5 ? "Examinar habilidade" : "Recolher";
                action = () =>
                {
                    var collected = run.CollectLibraryItem(); Save();
                    var text = !collected ? "Você não compreende esta habilidade." : shelf == 1 ? "Você encontrou a Chave Áurea." :
                        shelf == 4 ? "Você aprendeu Relâmpago Arcano." : shelf == 5 ? "Você aprendeu Riposta Secreta." : "Os espinhos das rosas ferem sua mão.";
                    Message("Estante", text, Render);
                    if (collected)
                    {
                        if (shelf == 1) view.ShowGain("Chave Áurea", "Uma chave dourada.");
                        else if (shelf == 6) view.ShowGain("Bestiário", "Consulta das criaturas já enfrentadas no inventário.");
                        else ShowPrisonSkill(shelf == 5);
                    }
                };
            }
            if (action != null) view.Choice(label, action, 0, 2);
            view.Choice("Voltar", () => { run.LeaveLibraryShelf(); Save(); Render(); }, action == null ? 0 : 1, action == null ? 1 : 2, StoryButtonStyle.Secondary);
        }

        private void LibraryTable()
        {
            Draw(content.libraryScenes[3], "Mesa");
            if (!run.greenKey) view.Actor(content.libraryScenes[9], .52f, .46f, .13f);
            view.Text("Mesa", run.greenKey ? "Páginas e livros estão espalhados entre as velas." : "Uma chave esverdeada está parcialmente coberta pelas páginas.");
            if (!run.greenKey) view.Choice("Recolher Chave Virente", () => Collected(run.CollectGreenKey(), "Chave Virente", "Uma chave esverdeada."), 0, 2);
            view.Choice("Voltar", () => { run.LeaveLibraryTable(); Save(); Render(); }, run.greenKey ? 0 : 1, run.greenKey ? 1 : 2, StoryButtonStyle.Secondary);
        }

        private void VampireDecision()
        {
            Draw(content.libraryScenes[1], "O Vampiro");
            view.Actor(Pose(content.Art(CombatantId.Vampire)?.hurt, 1, content.vampireStory.Portrait), .70f, .26f, .25f);
            view.Text("O Vampiro", "A criatura permanece caída diante de você.");
            if (run.woodenStake) view.Choice("Finalizar com a estaca", () => { run.ResolveVampire(true); Save(); Render(); }, 0, 2);
            view.Choice("Deixar o vampiro", () => { run.ResolveVampire(false); Save(); Render(); }, run.woodenStake ? 1 : 0, run.woodenStake ? 2 : 1);
        }

        private void AnteroomAfterLibrary()
        {
            if (run.dialogue < content.Dialogue("anteroomAfterLibrary").Length)
            {
                AnteroomDialogue("anteroomAfterLibrary", () => { Save(); Render(); }); return;
            }
            DrawEbonyOffer();
            var choices = new List<(string label, Action action)>();
            if (!run.ebonyKey) choices.Add(("Recolher Chave Ébano", () => { run.ebonyKey = true; Collected(true, "Chave Ébano", "Uma chave negra."); }));
            if (run.goldKey) choices.Add(("Usar Chave Áurea", () => OpenAnteroom(run.OpenTreasureWithGoldKey, new Color32(255, 210, 112, 255))));
            if (run.greenKey) choices.Add(("Usar Chave Virente", () => OpenAnteroom(run.EnterTower, new Color32(139, 229, 154, 255))));
            if (run.ebonyKey) choices.Add(("Usar Chave Ébano", () => OpenAnteroom(() => EnterFinale(true), new Color32(85, 62, 104, 255))));
            for (var i = 0; i < choices.Count; i++) { var choice = choices[i]; view.Choice(choice.label, choice.action, i, choices.Count, stacked: true); }
        }

        private void DrawEbonyOffer()
        {
            Draw(content.anteroomStatue, "Antessala Efêmera");
            if (run.secondCampaign) view.Actor(HeroPoses[1], .38f, .23f, .21f);
            if (!run.ebonyKey)
            {
                var key = view.Actor(content.ebonyKeyArt, run.secondCampaign ? .623f : .62f, run.secondCampaign ? .648f : .62f, run.secondCampaign ? .065f : .12f);
                key.rectTransform.localRotation = Quaternion.Euler(0, 0, 28f);
            }
            view.Text("A porta", run.ebonyKey ? "A porta permanece fechada." :
                "A estátua oferece a Chave Ébano.");
        }

        private void Tower()
        {
            Draw(content.towerWall, "Torre da Perdição");
            var portal = run.page == StoryPage.TowerPortal;
            var solution = new (Sprite art, bool reverse)[,]
            {
                { (content.towerStar, false), (content.towerHorizontal, false), (content.towerStar, false) },
                { (content.towerDiagonal, true), (content.towerLion, false), (content.towerDiagonal, false) },
                { (content.towerVertical, false), (content.towerLamb, false), (content.towerVertical, false) },
                { (content.towerDiagonal, false), (content.towerEagle, false), (content.towerDiagonal, true) },
                { (content.towerStar, false), (content.towerHorizontal, false), (content.towerStar, false) }
            };
            for (var i = 0; i < StoryRun.TowerFloorCount; i++)
            {
                var floor = i;
                var rotation = run.TowerRotation(floor);
                var paintings = new (Sprite art, bool reverse)[StoryRun.TowerPaintingCount];
                for (var j = 0; j < paintings.Length; j++)
                    paintings[(j + rotation) % paintings.Length] = solution[floor, j];
                view.TowerFloor(floor + 1, paintings,
                    portal ? null : direction =>
                    {
                        if (!busy) StartCoroutine(TurnTower(floor, direction));
                    });
            }
            if (portal) view.TowerPortal();
            view.SetContext(portal ? "A torre estremece. Um portal se abre diante dos quadros." :
                "Os andares giram e movem os quadros.");
            if (!portal)
                view.Choice("Reiniciar puzzle", () => { run.ResetTowerPuzzle(); Save(); Render(); }, 0, 2);
            else
                view.Choice("Continuar", () => { if (!busy) StartCoroutine(TowerHand()); }, 0, 2);
            view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
        }

        private IEnumerator TurnTower(int floor, int direction)
        {
            var shifts = Enumerable.Range(0, StoryRun.TowerFloorCount).Select(run.TowerRotation).ToArray();
            run.TurnTowerFloor(floor, direction);
            for (var i = 0; i < shifts.Length; i++)
            {
                var delta = run.TowerRotation(i) - shifts[i];
                shifts[i] = delta == 2 ? -1 : delta == -2 ? 1 : delta;
            }
            busy = true;
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
            Save();
            view.PlaySound("StoneTurn");
            yield return view.RotateTower(shifts);
            busy = false;
            Render();
            if (run.page == StoryPage.TowerPortal)
            {
                view.PlaySound("Portal");
                view.TowerRumble();
            }
        }

        private void CatacombsCracks()
        {
            Draw(content.catacombsScenes[2], "As fendas");
            var points = new[] { new Vector2(.30f,.41f), new Vector2(.48f,.50f), new Vector2(.67f,.60f),
                new Vector2(.84f,.30f), new Vector2(.66f,.13f), new Vector2(.46f,.035f) };
            for (var i = 0; i < points.Length; i++)
            {
                var slot = i; var crack = (CrackContent)run.cracks[i];
                var visited = (run.cracksVisited & (1 << (int)crack)) != 0;
                var reward = run.crystal && crack == CrackContent.HealingPotion && (run.crackItemsCollected & (1 << (int)crack)) == 0;
                view.Hotspot("Fenda " + (i + 1), points[i].x, points[i].y,
                    () => { run.EnterCrack(slot, explorationRandom); Save(); Render(); }, visited, reward: reward, display: "Examinar");
            }
            view.SetContext($"Fendas examinadas: {run.CracksExplored}/6.");
            view.Choice("Menu", Home, style: StoryButtonStyle.Secondary);
        }

        private void CatacombsCrack()
        {
            var crack = (CrackContent)run.activeCrack;
            Draw(content.catacombsScenes[3], "Dentro da fenda");
            var collected = (run.crackItemsCollected & (1 << (int)crack)) != 0;
            if (crack == CrackContent.EmptyFlask) view.Actor(content.crackSkeleton, .49f, .28f, .37f);
            if (!collected && content.crackItems[(int)crack] != null)
                view.Actor(content.crackItems[(int)crack], .53f, .20f, crack == CrackContent.EmptyFlask ? .13f : .24f);
            var descriptions = new[] { "Um diário repousa na fenda.", "Há uma chave alva entre as pedras.", "Uma poção de cura repousa na fenda.",
                "Um esqueleto preso na fenda segura um frasco vazio.", "Uma cobra está escondida, ainda adormecida.", "Uma chave índigo repousa entre as pedras." };
            view.Text("Investigar", collected ? "O objeto foi recolhido." : descriptions[(int)crack]);
            if (crack == CrackContent.LegionDiary)
            {
                view.Choice("Ler diário", () =>
                {
                    var mage = run.hero == CombatantId.Mage;
                    var text = content.Script.legionDiary.Replace("[saudação]", mage ? "Arcana sectator" : "Frater in armis")
                        .Replace("[lema]", mage ? "Lux per tenebras erumpat" : "Vires tuae fatum tuum aperiant")
                        .Replace("[ordem]", mage ? "A Ordem" : "A Irmandade");
                    Letter(text, Render);
                }, 0, 2);
            }
            else if (crack != CrackContent.SleepingSnake && !collected)
                view.Choice("Recolher", () =>
                {
                    var (name, detail) = crack switch
                    {
                        CrackContent.WhiteKey => ("Chave Alva", "Uma chave branca."),
                        CrackContent.IndigoKey => ("Chave Índigo", "Uma chave índigo."),
                        CrackContent.HealingPotion => ("Poção de Cura", "Consumível · recupera até 40 HP ao usar."),
                        _ => ("Frasco vazio", "Um pequeno frasco de vidro.")
                    };
                    Collected(run.CollectCrackItem(), name, detail);
                }, 0, 2);
            view.Choice("Voltar às fendas", () => { run.LeaveCrack(); Save(); Render(); },
                crack == CrackContent.LegionDiary || crack != CrackContent.SleepingSnake && !collected ? 1 : 0,
                crack == CrackContent.LegionDiary || crack != CrackContent.SleepingSnake && !collected ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void EnterMaze()
        {
            var previousHealth = run.specterHealth;
            run.EnterFirstMazeTunnel();
            mazeAcidDamage = previousHealth - run.mazeHealth;
            Save(); Render();
        }

        private void SkipMazeTunnels()
        {
            while (run.page == StoryPage.MindMaze && run.mazeLocation != MazeLocation.K && run.MazeExits().Length == 1)
            {
                var previousHealth = run.mazeHealth;
                run.TraverseMaze(run.MazeExits()[0]);
                mazeAcidDamage += previousHealth - run.mazeHealth;
            }
        }

        private void MoveThroughMaze(MazeLocation destination)
        {
            var previousHealth = run.mazeHealth;
            run.TraverseMaze(destination);
            mazeAcidDamage = previousHealth - run.mazeHealth;
            SkipMazeTunnels(); Save(); Render();
        }

        private void MindMaze()
        {
            var exits = run.MazeExits();
            var deadEnd = run.mazeLocation == MazeLocation.K;
            var final = run.mazeLocation == MazeLocation.M;
            var background = deadEnd ? content.mazeScenes[4] : final ? content.mazeScenes[3] :
                exits.Length == 1 ? content.catacombsScenes[0] : content.mazeScenes[exits.Length - 2];
            Draw(background, "Labirinto de Mentes");
            var acid = mazeAcidDamage > 0 ? $" · Ácido: -{mazeAcidDamage} HP" : "";
            var description = deadEnd ? "Correntes rompidas, ossadas, armas e armaduras quebradas cobrem o local." :
                final ? "Uma passagem está limpa; a outra tem rastros de sangue e ácido." : "O ácido escorre pelos túneis.";
            view.Text(deadEnd ? "Beco sem saída" : "Escolher caminho",
                $"{description}\nHP {run.mazeHealth}{acid}");
            if (exits.Length == 1)
            {
                var destination = exits[0];
                view.Choice(deadEnd ? "Retornar" : "Avançar", () => MoveThroughMaze(destination), 0, 3);
            }
            else
            {
                for (var i = 0; i < exits.Length; i++)
                {
                    var destination = exits[i];
                    view.Hotspot(final ? i == 0 ? "Passagem limpa" : "Seguir os rastros" : "Caminho " + (i + 1),
                        .07f + i * (.78f / (exits.Length - 1)), .35f,
                        () => MoveThroughMaze(destination), display: final ? i == 0 ? "Limpa" : "Rastros" : (i + 1).ToString(), investigation: false);
                }
            }
            var actionCount = exits.Length == 1 ? 3 : 2;
            view.Choice("Mapa", () => ShowMazeMap(background), actionCount - 2, actionCount, StoryButtonStyle.Secondary);
            view.Choice("Menu", Home, actionCount - 1, actionCount, StoryButtonStyle.Secondary);
        }

        private void ShowMazeMap(Sprite background)
        {
            resizeScreen = () => ShowMazeMap(background);
            Draw(background, "Mapa do labirinto");
            view.MazeMap(run.mazeLocation, run.ExploredMazePassages().ToArray());
            view.Text("Mapa", "O losango dourado marca sua posição. As setas mostram o sentido percorrido.");
            view.Choice("Voltar ao labirinto", Render, style: StoryButtonStyle.Secondary);
        }

        private void SerpentariumAfter()
        {
            Draw(content.serpentScenes[2], "Após o Serpentário");
            var sprite = Pose(content.Art(CombatantId.Serpentarium)?.down, 1, content.serpentarium.Portrait);
            view.Actor(sprite, .65f, .23f, .45f);
            view.SetContext("O Serpentário caiu.");
            var canCollect = run.emptyFlask && !run.poisonFlask;
            if (canCollect)
                view.Choice("Recolher veneno", () => Collected(run.CollectSerpentVenom(), "Frasco de veneno", "Um frasco com veneno do Serpentário."), 0, 2);
            view.Choice("Avançar", () => { run.LeaveSerpentarium(); battle = null; Save(); Render(); }, canCollect ? 1 : 0, canCollect ? 2 : 1);
        }

        private void SoulsPrison()
        {
            Draw(content.prisonScenes[run.devourerDefeated ? 10 : 1], "Prisão de Almas");
            PrisonOverviewActors();
            var points = new[] { new Vector2(.11f,.65f), new Vector2(.29f,.73f), new Vector2(.46f,.73f),
                new Vector2(.64f,.73f), new Vector2(.77f,.48f) };
            for (var i = 0; i < points.Length; i++)
            {
                var cell = i; var visited = (run.prisonVisited & (1 << i)) != 0;
                var reward = run.crystal && (i == 2 && run.hero == CombatantId.Warrior && !run.secretRiposte ||
                    i == 3 && run.hero == CombatantId.Mage && !run.arcaneLightning);
                var danger = run.crystal && i == 4 && !run.prisonerEncountered;
                view.Hotspot("Cela " + (i + 1), points[i].x, points[i].y,
                    () => { run.EnterPrisonCell(cell); Save(); Render(); }, visited, reward, danger, "Examinar");
            }
            view.Text("Investigar", run.devourerDefeated ? "O portão está danificado e deixa uma passagem estreita." : "Algumas celas estão fechadas. A grande passagem também está trancada.");
            if (run.devourerDefeated) view.Choice("Avançar", () => { run.LeaveSoulsPrison(); Save(); Render(); }, 0, 2);
            view.Choice("Menu", Home, run.devourerDefeated ? 1 : 0, run.devourerDefeated ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void PrisonCellLayers(int cell, bool opened, int prisonerLine = -1)
        {
            const int captureLine = 14;
            if (cell == 2 && !run.secretRiposte)
                view.Actor(content.ripostePage, .76f, .26f, .105f);
            if (cell == 3 && !run.arcaneLightning)
                view.Actor(content.lightningScroll, .74f, .22f, .11f);
            if (prisonerLine is >= 0 and < captureLine)
            {
                var standing = prisonerLine >= 6;
                var approaching = prisonerLine == 6;
                var prisoner = view.Actor(content.prisonScenes[standing ? 9 : 8], approaching ? .57f : standing ? .50f : .70f,
                    approaching ? .17f : standing ? .145f : .20f, approaching ? .43f : standing ? .45f : .34f);
                if (approaching) view.MoveActor(prisoner, new Vector2(-.07f, -.025f), .45f, endScale: .45f / .43f);
            }

            view.SceneOverlay(opened ? content.openCellGate : content.prisonScenes[2], "Grades");
            if (prisonerLine >= 13)
            {
                var art = content.Art(CombatantId.HumanDevourer);
                var sprite = Pose(prisonerLine < captureLine ? art?.attack : art?.combat, 1, content.humanDevourer.Portrait);
                view.Actor(sprite, .66f, .065f, .58f);
            }
            var hero = HeroPoses[1];
            var height = cell >= 2 ? .47f : .42f;
            view.Actor(hero, .25f, .045f, ApparentHeight(height, hero, run.hero, 4f));
        }

        private static readonly Vector2 DevourerBridge = new(.67f, .54f);
        private static readonly Vector2 DevourerGate = new(.86f, .705f);
        private static readonly Vector2 PrisonHeroAfterBattle = new(.48f, .46f);
        private static readonly Vector2 PrisonHeroDodge = new(.34f, .35f);

        private void PrisonOverviewActors(bool showDevourer = false)
        {
            if (showDevourer)
                ViewDevourer(EnemyArt(CombatantId.HumanDevourer)?.combat, DevourerBridge, .19f);
            PrisonHeroOnBridge(new Vector2(.25f, .27f));
        }

        private Image PrisonHeroOnBridge(Vector2 position)
        {
            var sprite = HeroPoses[3];
            return view.Actor(sprite, position.x, position.y, ApparentHeight(.115f, sprite, run.hero, 4f));
        }

        private Image ViewDevourer(Sprite[] poses, Vector2 position, float height) =>
            view.Actor(Pose(poses, 1, content.humanDevourer.Portrait), position.x, position.y, height);

        private void DevourerAfterActors()
        {
            var line = run.dialogue;
            var animate = (line == 0 || line == 2) && lastDevourerMotion != (run, line);
            var art = EnemyArt(CombatantId.HumanDevourer);
            Image devourer = null;
            if (line < 2 || animate)
            {
                var launched = animate && line == 0;
                devourer = ViewDevourer(line == 2 ? art?.attack : art?.hurt,
                    launched ? DevourerBridge : DevourerGate, launched ? .19f : .155f);
            }
            var hero = PrisonHeroOnBridge(line < 2 || animate ? PrisonHeroAfterBattle : PrisonHeroDodge);
            if (animate) StartCoroutine(PlayDevourerAfter(hero, devourer, line));
        }

        private IEnumerator PlayDevourerAfter(Image hero, Image devourer, int line)
        {
            busy = true;
            var canvas = (RectTransform)view.transform;
            var viewSize = canvas.rect.size;
            var buttons = view.GetComponentsInChildren<Button>().Where(button => button.interactable).ToArray();
            foreach (var button in buttons) button.interactable = false;
            yield return new WaitForSecondsRealtime(.22f);

            if (line == 0)
            {
                view.PlaySound("Hit");
                yield return view.MoveActor(devourer, DevourerGate - DevourerBridge, .48f, endScale: .155f / .19f);
                view.ReplaceSceneArt(content.prisonScenes[10]);
                view.PlaySound("StoneTurn");
                view.Effect("shockwave", .86f, .78f, .23f);
                yield return new WaitForSecondsRealtime(.32f);
            }
            else
            {
                var ledge = new Vector2(.51f, .415f);
                view.PlaySound("DevourerAttack");
                view.MoveActor(hero, PrisonHeroDodge - PrisonHeroAfterBattle, .30f);
                yield return view.MoveActor(devourer, ledge - DevourerGate, .46f, endScale: 1.22f);
                view.SetActorPose(devourer, Pose(EnemyArt(CombatantId.HumanDevourer)?.hurt, 1, devourer.sprite));
                yield return view.MoveActor(devourer, new Vector2(0, .095f - ledge.y), .70f,
                    falling: true, hideAtEnd: true, endScale: .37f);
                view.PlaySound("Hit");
                view.Effect("water-splash", .51f, .095f, .18f);
                view.Effect("embers", .51f, .11f, .13f, delay: .14f);
                yield return new WaitForSecondsRealtime(.35f);
            }

            lastDevourerMotion = (run, line);
            busy = false;
            if (canvas.rect.size != viewSize) Render();
            else foreach (var button in buttons) button.interactable = true;
            if (line == 0 && battle?.State is { Phase: BattlePhase.Victory, Opponent: { Id: CombatantId.HumanDevourer } })
                ShowExperience(BattleExperience.For(CombatantId.HumanDevourer));
        }

        private void SoulsCell()
        {
            var cell = run.activeCell;
            var opened = (run.prisonOpened & (1 << cell)) != 0;
            Draw(content.prisonScenes[3 + cell], opened ? "Dentro da cela" : "Cela trancada");
            PrisonCellLayers(cell, opened);
            if (!opened)
            {
                view.Text("Investigar", "As grades estão trancadas.");
                var hasKey = cell == 0 ? run.whiteKey : (cell == 2 || cell == 3) && run.indigoKey;
                if (hasKey)
                    view.Choice(cell == 0 ? "Usar Chave Alva" : "Usar Chave Índigo", () => { run.OpenPrisonCell(); Save(); Render(); }, 0, 2);
                view.Choice("Voltar à prisão", () => { run.LeavePrisonCell(); Save(); Render(); }, hasKey ? 1 : 0, hasKey ? 2 : 1, StoryButtonStyle.Secondary);
                return;
            }
            var descriptions = new[] { "A cela está vazia. Correntes repousam perto de uma cama quebrada e uma poça de água.",
                "Ossadas e restos de roupas cobrem o chão. Em um canto, há um chifre quebrado sem utilidade.",
                "Um esqueleto segura uma página antiga: Riposta Secreta.",
                "Entre os restos de um esqueleto há um pergaminho fechado: Relâmpago Arcano.",
                "Trapos e palha formam um colchão improvisado. Há ratos mortos e um pedaço de papel." };
            view.Text("Investigar", descriptions[cell]);
            var skill = cell == 2 || cell == 3;
            var collected = cell == 2 ? run.secretRiposte : cell == 3 && run.arcaneLightning;
            if (cell == 4) view.Choice("Ler carta", () => Letter(content.Script.prisonerLetter, Render), 0, 2);
            if (skill && !collected)
                view.Choice("Examinar habilidade", () =>
                {
                    var learned = run.CollectPrisonSkill(); Save();
                    Message("Habilidade", learned ? cell == 2 ? "Você aprendeu Riposta Secreta." : "Você aprendeu Relâmpago Arcano." :
                        cell == 2 ? "A página ensina um golpe com uma arma que você não possui." : "Um pergaminho com uma linguagem arcana que você não entende.", Render);
                    if (learned) ShowPrisonSkill(cell == 2);
                }, 0, 2);
            var hasAction = cell == 4 || skill && !collected;
            view.Choice("Voltar à prisão", () => { run.LeavePrisonCell(); Save(); Render(); }, hasAction ? 1 : 0, hasAction ? 2 : 1, StoryButtonStyle.Secondary);
        }

        private void DevourerChoice()
        {
            if (!run.poisonFlask) { run.ChooseVenom(false); Save(); Render(); return; }
            Draw(content.prisonScenes[1], "O Devorador de Humanos");
            PrisonOverviewActors(showDevourer: true);
            view.SetContext("O frasco está ao seu alcance.");
            view.Choice("Arremessar", () =>
            {
                run.ChooseVenom(true); Save();
                Message("O frasco", "A criatura golpeia o frasco, que cai no fundo do fosso.", Render);
            }, 0, 2);
            view.Choice("Guardar", () => { run.ChooseVenom(false); Save(); Render(); }, 1, 2, StoryButtonStyle.Secondary);
        }

        private Image DrawReunificationHero() => view.Actor(HeroPoses[1], .39f, .13f, .21f);
        private Coroutine ReunificationDoor(float duration = .65f) => StartCoroutine(view.OpenDoubleDoor(
            content.reunionChamber, content.treasureScenes[0], new Rect(.38f, .615f, .25f, .25f), duration));

        private void EnterRelicChamber()
        {
            run.EnterTreasureRoom();
            Save();
            Render();
        }

        private IEnumerator OpenReunificationDoor()
        {
            DrawLockedScene(content.reunionChamber, "O caminho reunificado");
            var hero = DrawReunificationHero();
            view.PlaySound("Lock");
            yield return ReunificationDoor();
            if (run.secondCampaign)
            {
                busy = false;
                AdvanceDialogue();
                yield break;
            }
            hero.transform.SetAsLastSibling();
            yield return view.MoveActor(hero, new Vector2(.115f, .47f), .60f, hideAtEnd: true, endScale: .52f);
            busy = false;
            EnterRelicChamber();
        }

        private void FinishGuardianScene() => StartCoroutine(AnimateGuardian());

        private void AdvanceGuardianScene()
        {
            if (run.page == StoryPage.GuardianAfter)
            {
                run.FinishGuardianDialogue();
                battle = null;
            }
            else if (run.GuardianPath() == GuardianDisposition.Pragmatic) run.AcceptGuardianPassage();
            else
            {
                StartGuardianBattle();
                return;
            }
            Save();
            Render();
        }

        private IEnumerator AnimateGuardian()
        {
            DrawLockedScene(content.treasureScenes[1], "O Guardião do Tesouro");
            DrawGuardianHero();
            var art = content.Art(CombatantId.TreasureGuardian);
            var defeated = run.page == StoryPage.GuardianAfter;
            if (!defeated && run.GuardianPath() == GuardianDisposition.Pragmatic)
                yield return view.MoveActor(DrawGuardianMask(), new Vector2(0, -.03f), .45f, hideAtEnd: true, endScale: .25f);
            else
            {
                if (defeated)
                {
                    var wounded = view.Actor(art.hurt[1], .50f, .40f, .34f);
                    yield return view.MoveActor(wounded, Vector2.zero, .24f, hideAtEnd: true, endScale: .34f);
                }
                else view.MoveActor(DrawGuardianMask(), new Vector2(-.035f, .13f), .65f, hideAtEnd: true, endScale: .72f);

                yield return MoveGuardianTreasure(art.down[1], defeated);
                if (!defeated)
                {
                    view.Actor(art.combat[1], .50f, .40f, .34f);
                    yield return new WaitForSecondsRealtime(.30f);
                }
            }
            busy = false;
            AdvanceGuardianScene();
        }

        private IEnumerator MoveGuardianTreasure(Sprite pile, bool scatter)
        {
            var offsets = new[] { new Vector2(-.30f, -.17f), new Vector2(-.16f, .18f),
                new Vector2(.19f, .16f), new Vector2(.33f, -.18f) };
            const float height = .09f;
            var width = height * pile.rect.width / pile.rect.height / offsets.Length;
            Coroutine movement = null;
            for (var i = 0; i < offsets.Length; i++)
            {
                var source = new Rect((float)i / offsets.Length, 0, 1f / offsets.Length, 1);
                var floor = new Vector2(.50f + (i - offsets.Length / 2f) * width, .40f);
                var position = scatter ? floor : floor + offsets[i];
                var piece = view.SpriteSection(pile, source, new Rect(position, new Vector2(width, height)));
                movement = view.MoveActor(piece, scatter ? offsets[i] : -offsets[i], .65f, hideAtEnd: !scatter);
            }
            yield return movement;
        }

        private void DrawLockedScene(Sprite background, string title, bool combat = false)
        {
            busy = true;
            Draw(background, title, combat);
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
        }

        private void GuardianQuestions()
        {
            Draw(content.treasureScenes[1], "O Guardião do Tesouro");
            if (run.secondCampaign) DrawGuardianHero();
            DrawGuardianMask();
            var questionNumber = run.guardianAnswers.Length;
            var question = content.Script.guardianQuestions[questionNumber];
            view.Question("Máscara", question.prompt.Replace("[classe do protagonista]", Hero.DisplayName));
            var order = Enumerable.Range(0, question.answers.Length).ToArray();
            var random = new SeededRandomSource(run.seed ^ 0x54b1c78b);
            for (var i = order.Length - 1; i > 0; i--)
            {
                var other = random.Next(0, i + 1);
                (order[i], order[other]) = (order[other], order[i]);
            }

            // A nonzero rotation moves every disposition between questions and stays stable on redraw.
            var offset = 0;
            for (var i = 0; i < questionNumber; i++)
                offset = (offset + random.Next(1, order.Length)) % order.Length;
            var rowHeight = view.StackedChoiceHeight(question.answers);
            for (var i = 0; i < order.Length; i++)
            {
                var index = order[(i + offset) % order.Length];
                var answer = (GuardianDisposition)index;
                view.Choice(question.answers[index], () => { run.AnswerGuardian(answer); Save(); Render(); },
                    i, order.Length, stacked: true, rowHeight: rowHeight);
            }
        }

        private Image DrawGuardianMask() => view.Actor(content.guardianMask, .50f, .45f, .10f);
        private void DrawGuardianHero() => view.Actor(HeroPoses[2], .24f, .17f, .22f);

        private void TreasureExplore()
        {
            Draw(content.treasureScenes[3], "Câmara das Relíquias");
            var warrior = run.hero == CombatantId.Warrior;
            view.Actor(HeroPoses[1], .19f, .09f, .23f);
            var available = run.LegendaryAvailable && !run.legendaryCollected;
            var stand = warrior ? 5 : 7;
            view.Actor(content.treasureScenes[stand + (available ? 0 : 1)], .50f, .40f, warrior ? .23f : .16f);
            view.Text("Câmara das Relíquias", "Os tesouros retornaram aos seus lugares. Um raio de luz ilumina o centro da sala.");
            if (available) view.Choice(warrior ? "Recolher armadura" : "Recolher grimório", () =>
                Collected(run.CollectLegendary(), warrior ? "Armadura de Excelsior" : "Grimório do Apocalipse",
                    warrior ? "+20% de ATQ · +10 DEF." : "+10% no ataque básico · Manto de Chamas: 7 de dano por ação."), 0, 2);
            view.Choice("Seguir pelo corredor", () => { run.LeaveTreasureRoom(); Save(); Render(); }, available ? 1 : 0, available ? 2 : 1);
        }

        private void CarnalHall()
        {
            if (!run.hallIntroSeen)
            {
                var background = run.dialogue switch
                {
                    1 or 2 or 3 => content.hallCreatures,
                    4 => content.hallCeiling,
                    5 => content.cauldrons,
                    _ => content.hall
                };
                if (run.secondCampaign)
                    background = run.dialogue == 0 ? content.hall : content.cauldrons;
                Dialogue(run.secondCampaign ? "secondHallIntro" : "hallIntro", background, "Salão Carnal",
                    () => { run.hallIntroSeen = true; run.dialogue = 0; Save(); Render(); });
                return;
            }
            Draw(content.cauldrons, "Salão Carnal");
            if (run.werewolfDefeated && !run.werewolfBurned) view.Actor(run.secondCampaign ? EnemyArt(run.HallOpponent).down[1] : content.werewolfDead, .50f, .12f, .18f);
            var points = new[] { new Vector2(.10f,.48f), new Vector2(.27f,.48f), new Vector2(.43f,.48f),
                new Vector2(.60f,.48f), new Vector2(.76f,.48f) };
            if (run.secondCampaign)
            {
                view.Actor(HeroPoses[1], .39f, .15f, ApparentHeight(.21f, HeroPoses[1], run.hero, 4f));
                for (var i = 0; i < points.Length; i++) points[i] = new Vector2(.115f + .165f * i, .50f);
            }
            for (var i = 0; i < points.Length; i++)
            {
                var slot = i; var visited = (run.cauldronsVisited & (1 << i)) != 0;
                view.Hotspot("Caldeirão " + (i + 1), points[i].x, points[i].y,
                    () => { run.EnterCauldron(slot, explorationRandom); Save(); Render(); }, visited,
                    reward: run.secondCampaign && run.crystal && (slot == 1 && !run.woodenStake || slot == 4 && !run.purpleKey), display: "Examinar");
            }
            view.Text("Investigar", run.werewolfDefeated ? run.secondCampaign ? "A Besta Lupina foi derrotada. A porta está aberta." : "O lobisomem foi derrotado. A porta está aberta." : run.secondCampaign ? "A porta está fechada." : "As criaturas fugiram para a escuridão. A porta está fechada.");
            if (run.werewolfDefeated)
            {
                var canBurn = run.flint && !run.werewolfBurned && !run.villageReunited;
                if (canBurn)
                    view.Choice("Queimar o corpo", () => { run.BurnWerewolf(); Save(); Message("Pederneira",
                        run.secondCampaign ? "Você ateia fogo ao corpo da Besta Lupina." : "Você ateia fogo ao corpo do lobisomem.", Render); }, 0, 2);
                view.Choice("Deixar o salão", () => { run.LeaveCarnalHall(); Save(); Passage(content.hallExit, "Salão Carnal", compose: run.secondCampaign ? DrawSecondHallExit : null); }, canBurn ? 1 : 0, canBurn ? 2 : 1);
            }
            else view.Choice("Menu", Home);
        }

        private void Cauldron()
        {
            var slot = run.activeCauldron;
            var background = slot == 1 && !run.woodenStake && content.cauldronWithStake != null
                ? content.cauldronWithStake : content.cauldronContents[run.secondCampaign && slot == 2 ? 3 : slot];
            Draw(background, "Caldeirão " + (slot + 1));
            var descriptions = new[] { "Restos fétidos flutuam no líquido avermelhado.", "Há uma estaca de madeira na mistura rasa.",
                "Uma ninhada de ratos dorme no caldeirão.", "O caldeirão está vazio.", "Uma chave púrpura boia na mistura." };
            view.Text("Investigar", slot == 1 && run.woodenStake ? "A estaca foi recolhida." :
                slot == 4 && run.purpleKey ? "A chave foi recolhida." : descriptions[slot]);
            var whiteKey = run.secondCampaign && slot == 2;
            if (whiteKey) view.Text("Investigar", run.secondHallWhiteKey ? "A chave foi recolhida." : "Uma chave pálida repousa no fundo.");
            if (run.secondCampaign && slot == 3)
            {
                view.Text("Investigar", run.secondHallPotionTaken ? "O caldeirão está vazio." : "Um frasco de poção repousa no caldeirão.");
                if (!run.secondHallPotionTaken)
                {
                    view.Actor(content.finalFlask, .52f, .40f, .14f);
                    view.Choice("Beber poção", () =>
                    {
                        var healed = StoryEncounter.UseSecondHallPotion(run, HeroConfiguration, Encounter, SkeletonEncounter,
                            KnightEncounter, WerewolfEncounter);
                        Save();
                        Render();
                        view.ShowGain("Poção de cura", HealingDetail(healed));
                    }, 0, 2);
                }
                view.Choice("Voltar ao salão", () => { run.LeaveCauldron(); Save(); Render(); },
                    run.secondHallPotionTaken ? 0 : 1, run.secondHallPotionTaken ? 1 : 2, StoryButtonStyle.Secondary);
                return;
            }
            var hasItem = slot == 1 && !run.woodenStake || slot == 4 && !run.purpleKey || whiteKey && !run.secondHallWhiteKey;
            var item = slot == 1 ? "Estaca de madeira" : whiteKey ? "Chave Alva" : "Chave Púrpura";
            if (hasItem && (slot != 1 || content.cauldronWithStake == null))
                DrawSceneItem(slot == 4 ? content.purpleKeyArt : whiteKey ? content.crackItems[1] : null, item, .52f, whiteKey ? .44f : .47f, .14f);
            if (hasItem) view.Choice("Recolher", () => Collected(run.CollectCauldronItem(),
                item, slot == 1 ? "Uma estaca de ponta afiada." : whiteKey ? "Uma chave pálida." : "Uma chave púrpura."), 0, 2);
            view.Choice("Voltar ao salão", () => { run.LeaveCauldron(); Save(); Render(); }, hasItem ? 1 : 0, hasItem ? 2 : 1);
        }

        private void Grave()
        {
            var grave = (GraveContent)run.graves[run.activeGrave];
            if (grave == GraveContent.Skeleton)
            {
                Draw(content.coffin, "Dentro do túmulo");
                view.Actor(run.GraveOpponent == CombatantId.BoneAmalgamation ? EnemyArt(run.GraveOpponent).down[1] : content.skeletonDead, .65f, .25f, .19f);
                view.Text("Investigar", "Restam apenas os ossos do Esqueleto.");
                view.Choice("Voltar aos túmulos", () => Go(StoryPage.Graveyard)); return;
            }
            Draw(content.coffin, "Dentro do túmulo");
            if (run.secondCampaign && grave is not (GraveContent.Empty or GraveContent.Cat))
                DrawCoffinRemains();
            var letter = grave == GraveContent.LucyLetter || grave == GraveContent.SamuelLetter;
            var fragment = run.secondCampaign ? grave == GraveContent.Doll ? 4 : grave == GraveContent.Cat ? 6 : 0 : 0;
            if (fragment != 0)
            {
                var available = !run.HasMelodyFragment(fragment);
                if (grave == GraveContent.Cat) view.Actor(content.graveObjects[(int)grave], .48f, .29f, .30f);
                if (available) DrawSceneItem(content.melodyFragments[fragment - 1], $"Fragmento {fragment} da Melodia Anciã", .52f, .32f, .14f);
                view.Text("Investigar", available ? "Um fragmento de pergaminho repousa junto aos restos mortais." : "O fragmento foi recolhido.");
                if (available)
                    view.Choice("Recolher fragmento", () => Collected(run.CollectMelodyKeepsake(),
                        $"Fragmento {fragment} da Melodia Anciã", MelodyFragmentNotes[fragment - 1]), 0, 2);
                view.Choice("Voltar aos túmulos", () => Go(StoryPage.Graveyard), available ? 1 : 0, available ? 2 : 1);
                return;
            }
            if ((int)grave < content.graveObjects.Length)
                view.Actor(content.graveObjects[(int)grave], run.secondCampaign ? .51f : .49f, .31f, run.secondCampaign ? .15f : .32f);
            view.Text("Investigar", letter ? "Há uma carta junto aos restos mortais." : content.Script.graves[(int)grave]);
            if (letter)
            {
                view.Choice("Ler carta", () => Letter(content.Script.graves[(int)grave], Render), 0, 2);
                view.Choice("Voltar aos túmulos", () => Go(StoryPage.Graveyard), 1, 2);
            }
            else view.Choice("Voltar aos túmulos", () => Go(StoryPage.Graveyard));
        }

        private void DrawCoffinRemains() =>
            view.SpriteSection(content.graveObjects[(int)GraveContent.Cat],
                new Rect(0, .52f, 1, .48f), new Rect(.405f, .43f, .14f, .10f));

        private void SkeletonReward()
        {
            Draw(content.skeletonGraveyard, "Escolha um saque");
            view.Actor(run.GraveOpponent == CombatantId.BoneAmalgamation ? EnemyArt(run.GraveOpponent).down[1] : content.skeletonDead, .65f, .25f, .19f);
            var offer = StoryEncounter.SkeletonRewards(run, SkeletonEncounter);
            var experience = BattleExperience.For(run.GraveOpponent);
            if (run.GraveOpponent == CombatantId.BoneAmalgamation)
                view.Annotation("Fragmento do Amuleto da Legião", .06f, .66f);
            view.Text("Experiência de batalha", $"ATQ +{experience.Attack} · DEF +{experience.Defense}\nEscolha um dos itens encontrados.");
            for (var i = 0; i < offer.Count; i++)
            {
                var item = offer[i];
                view.RewardChoice(item.DisplayName, DescribeItem(item), () =>
                {
                    var hero = battle != null && battle.State.Opponent.Id == run.GraveOpponent && battle.State.Phase == BattlePhase.Victory
                        ? battle.State.Hero : StoryEncounter.RestoreSkeletonHero(run, HeroConfiguration, Encounter, true);
                    StoryEncounter.ChooseSkeletonReward(run, SkeletonEncounter, item.Id, hero); Save(); Render();
                    ShowReward(item, experience);
                }, i, offer.Count);
            }
        }

        private void LaterReward(EncounterConfiguration encounter)
        {
            var knight = encounter.Opponent.Id == run.CourtyardOpponent;
            Draw(knight ? run.secondCampaign ? content.spectralArmorArena : content.courtyardBattle : content.hall, "Escolha um saque");
            if (run.secondCampaign)
            {
                var opponent = encounter.Opponent.Id;
                var fallen = EnemyArt(opponent).down[1];
                if (knight) SpectralArmorRemains(fallen);
                else
                {
                    view.Actor(HeroPoses[1], .43f, .13f, .19f);
                    view.Actor(fallen, .59f, .27f, .18f);
                }
            }
            else if (knight)
                WideEncounterActors(run.CourtyardOpponent, Pose(content.Art(run.CourtyardOpponent)?.down, 1, content.knightPose));
            var gain = BattleExperience.For(encounter.Opponent.Id);
            if (encounter.Opponent.Id == CombatantId.SpectralArmor)
                DrawSceneItem(content.legionFragment, "Fragmento do Amuleto da Legião", .61f, .38f, .085f);
            view.Text(run.secondCampaign ? encounter.Opponent.DisplayName : knight ? "O Cavaleiro caiu" : "O Lobisomem caiu",
                run.secondCampaign ? $"ATQ +{gain.Attack} · DEF +{gain.Defense}\nEscolha um saque." : knight ? $"Sua marca foi apagada, mas reconheço um {(run.hero == CombatantId.Warrior ? "de nós" : "de vocês")}. Descanse em paz.\nATQ +{gain.Attack} · DEF +{gain.Defense}" :
                $"A criatura caiu.\nATQ +{gain.Attack} · DEF +{gain.Defense}");
            var offer = StoryEncounter.LaterRewards(run, encounter);
            var canFreeSpirit = run.CanFreeKnightSpirit;
            var choices = offer.Count + (canFreeSpirit ? 1 : 0);
            for (var i = 0; i < offer.Count; i++)
            {
                var item = offer[i];
                view.RewardChoice(item.DisplayName, DescribeItem(item), () =>
                {
                    var hero = HeroConfiguration;
                    var player = knight ? StoryEncounter.RestoreKnightVictory(run, hero, Encounter, SkeletonEncounter, KnightEncounter)
                        : StoryEncounter.RestoreWerewolfVictory(run, hero, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);
                    StoryEncounter.ChooseLaterReward(run, encounter, item.Id, player); battle = null; Save();
                    if (knight && !run.secondCampaign) Passage(content.anteroomEntrance ?? content.anteroom, "Antessala Efêmera");
                    else Render();
                    ShowReward(item, gain);
                }, i, choices);
            }
            if (canFreeSpirit)
                view.RewardChoice("Libertar o espírito do Cavaleiro", "Recruta o Cavaleiro para a Legião.", () =>
                {
                    run.FreeKnightSpirit();
                    Save();
                    Render();
                    view.ShowGain("Cavaleiro recrutado", "Espírito do Cavaleiro adicionado aos aliados da Legião.");
                }, offer.Count, choices);
        }

        private void House()
        {
            var id = run.activeHouse;
            Draw(run.room ? content.bedrooms[id-2] : content.houses[id], run.room ? "O quarto" : "Dentro da casa");
            if (run.secondCampaign && !run.room && id == 3) AddSecondHouseActor();
            view.Text("Investigar", run.room ? "O silêncio pesa neste cômodo." : id < 2 ? "Há tábuas quebradas no chão. Um sopro de ar escapa pela abertura." : "Há marcas de luta entre os móveis quebrados.");
            if (!run.room && id < 2 && run.missionLetterRead &&
                (run.secondCampaign || !run.equipment || (id == 0) != (run.hero == CombatantId.Warrior)))
            {
                view.Hotspot("Buraco no chão", .61f, .14f, InspectEquipment);
                if (!run.equipment || (id == 0) != (run.hero == CombatantId.Warrior))
                    view.Actor(id == 0 ? content.chaosSword : content.flameCloak, .60f, .19f, .11f);
            }
            if (!run.room && id == 3 && !run.foodCollected)
            {
                view.Actor(content.foodPortion, .48f, run.secondCampaign ? .28f : .32f, .07f);
                view.Hotspot("Caldeirão", .41f, .38f, () => Collected(run.CollectFood(), "Porção de comida", "Sopa de legumes."));
            }
            if (!run.room && id >= 2)
                view.Hotspot("Quarto", id == 3 ? .05f : .72f, .50f, () => { run.room = true; Save(); Render(); });
            view.Hotspot("Observar", .04f, .04f, () => Message("O que restou",
                run.room ? content.Script.bedrooms[id-2] : content.Script.houses[id], Render));
            view.Choice(run.room ? "Voltar à sala" : "Voltar à vila", () =>
            { if (run.room) run.room = false; else run.LeaveHouse(); Save(); Render(); }, style: StoryButtonStyle.Secondary);
        }

        private void InspectEquipment()
        {
            var sword = run.activeHouse == 0;
            var compatible = sword == (run.hero == CombatantId.Warrior);
            if (compatible && run.equipment)
            { Message("Buraco no chão", "Você já recolheu o equipamento. A carta dizia: A Ordem e a Irmandade cairão. O Rei vive.", Render); return; }
            var opening = sword ? "Você encontra uma espada antiga." : "Você encontra um manto antigo.";
            var result = sword
                ? (compatible ? "Ela é pesada, mas você consegue a levantar." : "Ela é pesada demais para você levantar.")
                : (compatible ? "Ele está estranhamente quente, mas você o consegue pegar." : "Ele queima sua mão e você não consegue pegar ele.");
            if (!compatible)
            {
                Message("Buraco no chão", opening + "\n\n" + result, Render);
                return;
            }
            if (!run.CollectEquipment()) return;
            Save(); Message("Buraco no chão", opening + "\n\n" + result,
                () => Letter("A Ordem e a Irmandade cairão.\n…\nO Rei vive.", Render));
            view.ShowGain(sword ? "Espada do Caos" : "Manto de Chamas", sword
                ? "Aumenta a chance de acerto crítico."
                : "Causa queimaduras durante o combate.");
        }

        private void Food()
        {
            if (!run.food) { run.page = StoryPage.Farewell; run.dialogue = run.foodGiven ? 3 : content.Dialogue("farewell").Length - 1; Save(); Render(); return; }
            Draw(content.swamp, "Um pouco de comida"); EncounterActors();
            view.Text("Criança", "Faz tempo que não como.", closeUp: content.childCloseUp);
            view.Choice("Entregar", () => { run.GiveFood(); Save();
                Message("Criança", "Obrigado!", () => { run.page = StoryPage.Farewell; run.dialogue = 3; Save(); Render(); }); }, 0, 2);
            view.Choice("Guardar", () => { run.page = StoryPage.Farewell; run.dialogue = content.Dialogue("farewell").Length - 1; Save(); Render(); }, 1, 2, StoryButtonStyle.Secondary);
        }

        private void Reward()
        {
            Draw(BackgroundForEncounter, "Escolha um saque");
            if (run.secondCampaign) SecondForestActors(run.FirstOpponent == CombatantId.LesserSpecter, defeated: true);
            else if (run.Fate == ChildFate.Saved) EncounterActors();
            var offer = StoryEncounter.Rewards(run, Encounter);
            var experience = BattleExperience.For(run.FirstOpponent);
            view.Text("Experiência de batalha", $"ATQ +{experience.Attack} · DEF +{experience.Defense}\nEscolha um dos itens encontrados.");
            for (var i = 0; i < offer.Count; i++)
            {
                var item = offer[i];
                view.RewardChoice(item.DisplayName, DescribeItem(item), () =>
                {
                    var rewarded = battle?.State.Hero ?? StoryEncounter.RestoreVictoryHero(run, HeroConfiguration);
                    StoryEncounter.ChooseReward(run, Encounter, item.Id);
                    StoryEncounter.ApplyGoblinExperience(run, rewarded);
                    StoryEncounter.ApplyReward(run, Encounter, rewarded);
                    run.victoryHealth = rewarded.CurrentHealth;
                    run.rewardAttack = rewarded.Stats.Attack;
                    run.rewardDefense = rewarded.Stats.Defense;
                    Save(); Render();
                    ShowReward(item, experience);
                }, i, offer.Count);
            }
        }

        private void Collected(bool obtained, string title, string detail)
        {
            if (!obtained) return;
            Save();
            Render();
            view.ShowGain(title, detail);
        }

        private void DrawSceneItem(Sprite item, string label, float x, float y, float height)
        {
            if (item != null) view.Actor(item, x, y, height);
            else view.Annotation(label, x - .13f, y);
        }

        private void ShowBridgeGain(CageContent cage)
        {
            var (name, detail) = cage switch
            {
                CageContent.LetterAndAmulet => ("Amuleto Ametista", "Absorve de 15% a 30% do dano de cada ataque recebido."),
                CageContent.RedKey => ("Chave Rubra", "Uma chave avermelhada."),
                CageContent.MirrorShield => ("Escudo Espelho", "DEF +10. Ao defender, bloqueia 60% do dano restante e reflete metade do que bloqueou."),
                CageContent.Flint => ("Pederneira e metal", "Uma pederneira e um pedaço de metal."),
                CageContent.BlueKey => ("Chave Azul", "Adicionada ao inventário."),
                CageContent.IceBlast => ("Rajada de Gelo", "Habilidade aprendida. Enfraquece o próximo ataque inimigo."),
                CageContent.ForbiddenGuillotine => ("Guilhotina Proibida", "Habilidade aprendida. Ignora metade da DEF inimiga."),
                _ => throw new ArgumentOutOfRangeException(nameof(cage))
            };
            view.ShowGain(name, detail);
        }

        private void ShowPrisonSkill(bool riposte) => view.ShowGain(riposte ? "Riposta Secreta" : "Relâmpago Arcano", riposte
            ? "Habilidade aprendida. Evita o próximo golpe e devolve o ataque."
            : "Habilidade aprendida. Paralisa o inimigo no próximo turno.");

        private static string ExperienceDetail(ExperienceGain gain) => $"ATQ +{gain.Attack} · DEF +{gain.Defense}";

        private void ShowExperience(ExperienceGain gain, int points = 0)
        {
            if (gain.Attack > 0 || gain.Defense > 0)
                view.ShowGain("Experiência de batalha", (points > 0 ? $"+{points} XP · " : "") + ExperienceDetail(gain));
        }

        private void ShowReward(ItemConfiguration item, ExperienceGain? experience = null)
        {
            var detail = item.Id is ItemId.HealingPotion or ItemId.LifeElixir ? "Guardado no inventário." : DescribeItem(item);
            if (experience.HasValue) detail += $"\nExperiência: {ExperienceDetail(experience.Value)}";
            view.ShowGain(item.DisplayName, detail);
        }

        private static string HealingDetail(int healed) => healed > 0 ? $"HP +{healed}" : "HP já estava cheio.";

        private static string LootHealingName(ItemId item) => item == ItemId.HealingPotion ? "Poção de Cura" : "Elixir da Vida";

        private static string LootHealingDescription(ItemId item) =>
            item == ItemId.HealingPotion ? "Recupera 50% do HP máximo." : "Recupera todo o HP.";

        private static string DescribeItem(ItemConfiguration item)
        {
            switch (item.Id)
            {
                case ItemId.HealingPotion:
                case ItemId.LifeElixir: return LootHealingDescription(item.Id) + " Guardado no inventário.";
                case ItemId.HopeScroll: return "cura 50% do HP máximo com HP ≤ 30%";
                case ItemId.BrotherhoodHorn: return "Ao ser armado, protege de um golpe letal.";
                default: return string.Join(", ", item.Modifiers.Select(x => (x.Kind == ItemModifierKind.Attack ? "ATQ" : x.Kind == ItemModifierKind.Defense ? "DEF" : "HP máximo") + " +" + x.Amount));
            }
        }

        private void Message(string title, string text, Action done, int offset = 0)
        {
            resizeScreen = () => Message(title, text, done, offset);
            var paragraphEnd = text.IndexOf("\n\n", offset, StringComparison.Ordinal);
            var end = paragraphEnd >= 0 ? paragraphEnd : text.Length;
            if (end - offset > 150)
            {
                end = offset + 150;
                var space = text.LastIndexOf(' ', end - 1, end - offset);
                if (space > offset) end = space;
            }
            var next = end;
            while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
            Draw(BackgroundForMessage, title);
            if (run.page == StoryPage.SkeletonLetter)
            { view.Actor(run.GraveOpponent == CombatantId.BoneAmalgamation ? EnemyArt(run.GraveOpponent).down[1] : content.skeletonDead, .65f, .25f, .19f); view.Annotation("Placeholder: carta do esqueleto", .05f, .68f); }
            if (title == "Criança" && run.page == StoryPage.Food) EncounterActors();
            view.Text(title, text.Substring(offset, end - offset).Trim(), true, closeUp: title == "Criança" ? content.childCloseUp : null);
            view.Choice("Continuar", () => { if (view.AdvanceText()) return; if (next >= text.Length) done(); else Message(title, text, done, next); });
        }

        private void StartBattle()
        {
            battle = StoryEncounter.Create(run, HeroConfiguration, Encounter);
            run.page = StoryPage.Battle; run.dialogue = 0; Save(); BattleScreen();
        }

        private void StartSkeletonBattle()
        {
            battle = StoryEncounter.CreateSkeleton(run, HeroConfiguration, Encounter, SkeletonEncounter);
            run.page = StoryPage.SkeletonBattle; run.dialogue = 0; Save(); BattleScreen();
        }

        private void StartKnightBattle()
        {
            battle = StoryEncounter.CreateKnight(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter);
            run.page = StoryPage.KnightBattle; run.dialogue = 0; Save(); BattleScreen();
        }

        private void StartWerewolfBattle()
        {
            run.page = StoryPage.WerewolfBattle; run.dialogue = 0;
            battle = StoryEncounter.CreateWerewolf(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter,
                run.villageReunited ? ContentMapper.BuildCombatant(content.vampireStory) : null);
            Save(); BattleScreen();
        }

        private void StartGreaterSpecterBattle()
        {
            run.page = StoryPage.GreaterSpecterBattle; run.dialogue = 0;
            battle = StoryEncounter.CreateGreaterSpecter(run, HeroConfiguration, Encounter, SkeletonEncounter, GreaterSpecter);
            Save(); BattleScreen();
        }

        private void StartSerpentariumBattle()
        {
            run.page = StoryPage.SerpentariumBattle; run.dialogue = 0;
            battle = StoryEncounter.CreateSerpentarium(run, HeroConfiguration, Encounter, SkeletonEncounter, Serpentarium);
            Save(); BattleScreen();
        }

        private void StartDevourerBattle()
        {
            run.page = StoryPage.DevourerBattle; run.dialogue = 0;
            battle = StoryEncounter.CreateDevourer(run, HeroConfiguration, Encounter, SkeletonEncounter, HumanDevourer);
            Save(); BattleScreen();
        }

        private void StartVampireBattle()
        {
            run.page = StoryPage.VampireBattle; run.dialogue = 0;
            battle = StoryEncounter.CreateVampire(run, HeroConfiguration, Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter, VampireStory,
                run.secondCampaign && !run.werewolfBurned ? ContentMapper.BuildCombatant(content.lupineBeast) : null);
            Save(); BattleScreen();
        }

        private void StartGuardianBattle()
        {
            if (run.page == StoryPage.GuardianJudgment) run.BeginGuardianBattle();
            battle = StoryEncounter.CreateTreasureGuardian(run, HeroConfiguration, Encounter, SkeletonEncounter, TreasureGuardian, KnightEncounter, WerewolfEncounter);
            Save(); BattleScreen();
        }

        private void BattleScreen()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun && battle is Battle developmentBattle)
            {
                var settings = activeDevelopment ?? development;
                developmentBattle.SetDevelopmentLoadout(settings.Health,
                    settings.Has(StoryDevelopmentScenario.Item.Scroll), settings.Has(StoryDevelopmentScenario.Item.Horn));
            }
#endif
            var state = battle.State;
            allyImage = null;
            if (run.page == StoryPage.FinaleBattle)
                DrawFinaleBattle(state);
            else
            {
                var opponentId = state.Opponent.Id;
                var (title, fallback) = opponentId switch
                {
                    CombatantId.Skeleton => ("Encontro II · Esqueleto", content.skeletonPose),
                    CombatantId.Knight => ("Encontro III · Cavaleiro", content.knightPose),
                    CombatantId.Werewolf => ("Encontro IV · Lobisomem", content.werewolfPose),
                    CombatantId.GreaterSpecter => ("Ruínas dos Esquecidos", content.greaterSpecter.Portrait),
                    CombatantId.Serpentarium => ("Encontro IV · Serpentário", content.serpentarium.Portrait),
                    CombatantId.HumanDevourer => ("Encontro V · Devorador", content.humanDevourer.Portrait),
                    CombatantId.TreasureGuardian => ("Guardião do Tesouro", content.treasureGuardian.Portrait),
                    CombatantId.Vampire => ("Vampiro", content.vampireStory.Portrait),
                    _ => ("A Vila Maldita", content.goblinPoses[2])
                };
                DrawBattleArena(opponentId, run.secondCampaign ? state.Opponent.Configuration.DisplayName : title);
                var heroSprite = Pose(HeroArt?.combat, 0, HeroPoses[3]);
                var opponentSprite = Pose(EnemyArt(opponentId)?.combat, 1, run.secondCampaign ? SecondBattlePortrait(opponentId) ?? fallback : fallback);
                (heroImage, opponentImage) = run.secondCampaign ? SecondBattleActors(opponentId, heroSprite, opponentSprite)
                    : EncounterFraming(opponentId, heroSprite, opponentSprite);
                if (state.Ally != null) DrawBattleAlly(state.Ally);
                if (opponentId == CombatantId.Goblin) DrawEncounterChild();
                view.BeginBattleHud();
                heroHealth = view.Health(true, Hero.DisplayName, state.Hero.CurrentHealth, state.Hero.Stats.MaximumHealth);
                opponentHealth = view.Health(false, state.Opponent.Configuration.DisplayName, state.Opponent.CurrentHealth, state.Opponent.Stats.MaximumHealth);
            }
            view.SetBattleStatus($"Sua vez · Rodada {state.Round}" +
                (run.hero == CombatantId.Mage ? $"\nReversões: {state.RevertCharges}" : ""));
            var abilities = Hero.Abilities;
            var visible = abilities.Where(x => battle.AvailableActions.Contains(x.Id))
                .Select(x => (x.Id, x.DisplayName)).ToList();
            if (battle.AvailableActions.Contains(AbilityId.CallLegion)) visible.Add((AbilityId.CallLegion, "Convocar a Legião"));
            if (battle.AvailableActions.Contains(AbilityId.RingBronzeBell)) visible.Add((AbilityId.RingBronzeBell, "Tocar sino"));
            if (battle.AvailableActions.Contains(AbilityId.IceBlast)) visible.Add((AbilityId.IceBlast, "Rajada de Gelo"));
            if (battle.AvailableActions.Contains(AbilityId.ForbiddenGuillotine)) visible.Add((AbilityId.ForbiddenGuillotine, "Guilhotina Proibida"));
            if (battle.AvailableActions.Contains(AbilityId.ArcaneLightning)) visible.Add((AbilityId.ArcaneLightning, "Relâmpago Arcano"));
            if (battle.AvailableActions.Contains(AbilityId.SecretRiposte)) visible.Add((AbilityId.SecretRiposte, "Riposta Secreta"));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (developmentRun)
            {
                visible.RemoveAll(entry => entry.Id is AbilityId.UseHopeScroll or AbilityId.ArmGuardian);
                if (battle.AvailableActions.Contains(AbilityId.UseHopeScroll)) visible.Add((AbilityId.UseHopeScroll, "Usar pergaminho"));
                if (battle.AvailableActions.Contains(AbilityId.ArmGuardian)) visible.Add((AbilityId.ArmGuardian, "Armar chifre"));
            }
#endif
            if (state.HeroBlinded)
            {
                view.SetBattleStatus($"Ofuscado · Rodada {state.Round}");
                var random = new SeededRandomSource(run.seed ^ unchecked(state.Round * 397));
                var reordered = false;
                for (var i = visible.Count - 1; i > 0; i--)
                {
                    var j = random.Next(0, i + 1);
                    (visible[i], visible[j]) = (visible[j], visible[i]);
                    reordered |= i != j;
                }
                if (!reordered && visible.Count > 1)
                    (visible[0], visible[1]) = (visible[1], visible[0]);
            }
            for (var i = 0; i < visible.Count; i++)
            {
                var ability = visible[i];
                var consumesTurn = battle.State.Hero.Configuration.Abilities.FirstOrDefault(candidate => candidate.Id == ability.Id)?.ConsumesTurn
                    ?? (ability.Id is not (AbilityId.RevertTurn or AbilityId.RevertBattle or AbilityId.CallLegion));
                var effect = ability.Id switch
                {
                    AbilityId.RingBronzeBell => "Sino de bronze",
                    AbilityId.CallLegion => "Convoca os aliados recrutados",
                    AbilityId.BasicAttack => run.hero == CombatantId.Mage ? "Dano mágico" : "Dano físico",
                    AbilityId.Guard => "Reduz dano recebido",
                    AbilityId.RevertTurn => "Volta ao turno anterior",
                    AbilityId.RevertBattle => "Reinicia o encontro",
                    AbilityId.IceBlast => "Enfraquece o inimigo",
                    AbilityId.ForbiddenGuillotine => "Penetra a defesa",
                    AbilityId.ArcaneLightning => "Paralisa ou enfraquece chefes",
                    AbilityId.SecretRiposte => "Desvia e contra-ataca",
                    AbilityId.UseHopeScroll => "Recupera HP",
                    AbilityId.ArmGuardian => "Protege de golpe letal",
                    _ => ""
                };
                view.ActionChoice(state.HeroBlinded ? AbilityId.None : ability.Id,
                    state.HeroBlinded ? "▦ ▦ ▦" : ability.DisplayName, state.HeroBlinded ? "Ofuscado" : effect,
                    state.HeroBlinded || consumesTurn,
                    () => SubmitBattle(ability.Id), i, visible.Count);
            }
        }

        private bool DevourerHitByVenom => run.venomDecisionMade && run.serpentDefeated &&
            !run.emptyFlask && !run.poisonFlask && (run.crackItemsCollected & (1 << (int)CrackContent.EmptyFlask)) != 0;

        private void DrawBattleArena(CombatantId opponent, string title)
        {
            Draw(BattleBackground(opponent), title, combat: true);
            view.ArenaAtmosphere(opponent switch
            {
                CombatantId.Skeleton or CombatantId.BoneAmalgamation => StoryArenaAtmosphere.Style.GraveDust,
                CombatantId.Knight or CombatantId.SpectralArmor => StoryArenaAtmosphere.Style.ForgeSparks,
                CombatantId.Werewolf or CombatantId.LupineBeast => StoryArenaAtmosphere.Style.HallEmbers,
                CombatantId.GreaterSpecter or CombatantId.StoneColossus => StoryArenaAtmosphere.Style.SpectralWisps,
                CombatantId.Serpentarium => StoryArenaAtmosphere.Style.VenomHaze,
                CombatantId.HumanDevourer when (run.secondCampaign ? run.previousDevourerPoisoned : DevourerHitByVenom) => StoryArenaAtmosphere.Style.AcidBubbles,
                CombatantId.HumanDevourer or CombatantId.CrystalKraken => StoryArenaAtmosphere.Style.PrisonDrips,
                CombatantId.TreasureGuardian => StoryArenaAtmosphere.Style.TreasureGlints,
                CombatantId.Vampire or CombatantId.PrimordialVampire => StoryArenaAtmosphere.Style.LibraryAsh,
                CombatantId.PassageSkeletonFront => StoryArenaAtmosphere.Style.BoneShards,
                CombatantId.MortalProjection or CombatantId.Necromancer => StoryArenaAtmosphere.Style.ProjectionFlare,
                CombatantId.LionStatue or CombatantId.LambStatue or CombatantId.EagleStatue => StoryArenaAtmosphere.Style.StatueGleams,
                CombatantId.DemonKing => StoryArenaAtmosphere.Style.KingCinders,
                CombatantId.DemonKingFinal => StoryArenaAtmosphere.Style.DimensionalRifts,
                _ => StoryArenaAtmosphere.Style.ForestSpores
            });
        }

        private Sprite BattleBackground(CombatantId id) => run.secondCampaign ? SecondBattleArena(id) : id switch
        {
            CombatantId.Goblin => content.goblinCombat,
            CombatantId.Skeleton => content.skeletonCombat,
            CombatantId.Knight => content.knightCombat,
            CombatantId.Werewolf => content.werewolfCombat,
            CombatantId.GreaterSpecter => content.ruinsCombat,
            CombatantId.Serpentarium => content.serpentCombat,
            CombatantId.HumanDevourer => DevourerHitByVenom ? content.devourerVenomCombat : content.devourerCombat,
            CombatantId.TreasureGuardian => content.guardianCombat,
            CombatantId.Vampire => content.vampireCombat,
            CombatantId.PassageSkeletonFront => content.passageSkeletonsCombat,
            CombatantId.MortalProjection => content.passageCombat,
            CombatantId.DemonKing => content.kingCombat,
            CombatantId.DemonKingFinal => content.kingFinalCombat,
            CombatantId.LionStatue or CombatantId.LambStatue or CombatantId.EagleStatue => content.statuesCombat,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        private (Image hero, Image opponent) EncounterFraming(CombatantId opponent, Sprite heroSprite, Sprite opponentSprite, bool combat = true)
        {
            var (heroX, heroY, heroHeight, enemyX, enemyY, enemyHeight) = opponent switch
            {
                CombatantId.Skeleton => (.30f, .25f, .27f, .76f, .49f, .34f),
                CombatantId.Knight => (.32f, .27f, WideEncounterHeight, .73f, .55f, WideEncounterHeight),
                CombatantId.Werewolf => (.30f, .27f, .26f, .72f, .53f, .28f),
                CombatantId.GreaterSpecter => (.29f, .20f, .34f, .70f, .51f, .27f),
                CombatantId.Serpentarium => (.30f, .30f, .19f, .71f, .52f, .38f),
                CombatantId.HumanDevourer => (.30f, .29f, .25f, .72f, .53f, .39f),
                CombatantId.TreasureGuardian => (.31f, .25f, .20f, .73f, .48f, .34f * 1.4f),
                CombatantId.Vampire => (.27f, .29f, .25f, .73f, .55f, .23f),
                _ => (.31f, .22f, .27f, .75f, .51f, .43f)
            };
            if (!combat)
                (heroX, heroY, enemyX, enemyY, enemyHeight) = opponent switch
                {
                    CombatantId.Serpentarium => (.28f, .17f, .69f, .35f, .34f),
                    _ => (.28f, .21f, .69f, .39f, .34f)
                };

            var large = opponent is CombatantId.Serpentarium or CombatantId.HumanDevourer or CombatantId.TreasureGuardian or CombatantId.GreaterSpecter;
            var hero = view.Actor(heroSprite, heroX, heroY, opponent == CombatantId.GreaterSpecter
                ? heroHeight : ApparentHeight(heroHeight, heroSprite, run.hero, 4f));
            var enemy = view.Actor(opponentSprite, enemyX, enemyY,
                large ? enemyHeight : ApparentHeight(enemyHeight, opponentSprite, opponent, 5.5f));
            return (hero, enemy);
        }

        private static float ApparentHeight(float warriorHeight, Sprite sprite, CombatantId id, float distance)
        {
            // Body pixels exclude transparent margins and weapons; depths are provisional camera calibration.
            var meters = id == CombatantId.Warrior ? 1.8f : id == CombatantId.Mage ? 1.7f :
                id == CombatantId.Goblin ? .8f : id == CombatantId.Knight || id == CombatantId.GreaterSpecter ? 2f : 1.5f;
            var bodyPixels = id == CombatantId.Warrior || id == CombatantId.Skeleton || id == CombatantId.Knight ? 46f :
                id == CombatantId.Mage ? 42f : 30f;
            return ApparentHeight(warriorHeight, sprite, meters, bodyPixels, distance);
        }

        private static float ApparentHeight(float warriorHeight, Sprite sprite, float meters, float bodyPixels, float distance) =>
            warriorHeight * (46f / 48f) * (meters / 1.8f) * (4f / distance) * sprite.rect.height / bodyPixels;

        public void SubmitBattle(AbilityId action)
        {
            if (busy || inventoryReturn != null || !HasActiveBattle) return;
            var heroHp = battle.State.Hero.CurrentHealth;
            var opponentHp = battle.State.Opponents.ToDictionary(opponent => opponent.Id, opponent => opponent.CurrentHealth);
            foreach (var member in battle.State.Legion) opponentHp.Add(member.Id, member.CurrentHealth);
            if (battle.State.Ally != null) opponentHp.Add(battle.State.Ally.Id, battle.State.Ally.CurrentHealth);
            var result = run.page == StoryPage.FinaleBattle && battle is Battle finale
                ? finale.Submit(action, finaleTarget)
                : battle.Submit(action);
            if (!result.IsAccepted) return;
            StartCoroutine(Playback(result, heroHp, opponentHp));
        }

        private IEnumerator Playback(ActionResult result, int heroHp, Dictionary<CombatantId, int> opponentHp)
        {
            busy = true;
            view.SetBattleStatus("Resolvendo ação");
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
            var riposteAtOpponent = false;
            var guarding = false;
            var iceBlast = false;
            var riposteAnchorMin = Vector2.zero; var riposteAnchorMax = Vector2.zero;
            Image attacker = null;
            Sprite attackRecovery = null;
            void FinishAttackPose()
            {
                if (attacker == null) return;
                view.SetActorPose(attacker, attackRecovery);
                attacker = null;
            }

            foreach (var change in result.Events)
            {
                if (change is AllyJoinedEvent joined)
                {
                    FinishAttackPose();
                    var ally = battle.State.Ally ?? battle.State.Legion.Single(member => member.Id == joined.Ally);
                    opponentHp[joined.Ally] = ally.CurrentHealth;
                    if (run.page == StoryPage.FinaleBattle) DrawFinaleAlly(ally);
                    else DrawBattleAlly(ally);
                    view.SetBattleStatus(ally.Configuration.DisplayName + " se junta à batalha");
                    yield return new WaitForSecondsRealtime(.28f);
                    if (battle.State.Legion.Count >= 2 && battle.State.Legion[battle.State.Legion.Count - 1].Id == joined.Ally)
                    {
                        view.Effect("shockwave", opponentImage, .36f);
                        view.SetBattleStatus("O selo se rompe");
                        yield return new WaitForSecondsRealtime(.35f);
                    }
                }
                else if (change is KingConfrontationEvent)
                {
                    view.SetBattleStatus("O Rei recupera todo o HP");
                    yield return new WaitForSecondsRealtime(.45f);
                }
                else if (change is DamageDealtEvent damage)
                {
                    var hero = damage.Target == run.hero;
                    var legionMember = battle.State.Legion.Any(member => member.Id == damage.Target);
                    var ally = legionMember || battle.State.Ally?.Id == damage.Target;
                    var target = hero ? heroImage : ally && !legionMember ? allyImage : OpponentImage(damage.Target);
                    if (damage.Kind == DamageKind.Burn) view.Effect("embers", target, .24f);
                    if (!hero && iceBlast && damage.Kind == DamageKind.Attack) view.Effect("ice-shatter", target, .28f);
                    var lostHealth = (hero ? heroHp : opponentHp[damage.Target]) - damage.RemainingHealth;
                    if (hero) heroHp = damage.RemainingHealth; else opponentHp[damage.Target] = damage.RemainingHealth;
                    if (!ally && (hero || run.page != StoryPage.FinaleBattle || finaleTarget == damage.Target))
                        view.SetHealth(hero ? heroHealth : opponentHealth, damage.RemainingHealth,
                            hero ? battle.State.Hero.Stats.MaximumHealth : battle.State.Opponents.Single(opponent => opponent.Id == damage.Target).Stats.MaximumHealth);
                    if (lostHealth > 0)
                    {
                        view.PlaySound("Hit");
                        var image = target;
                        if (attacker == image) FinishAttackPose();
                        var art = hero ? HeroArt : EnemyArt(damage.Target);
                        var direction = hero || ally ? 0 : 1;
                        var previous = image.sprite;
                        var reaction = hero && damage.Kind == DamageKind.Attack && damage.RemainingHealth > 0
                            ? guarding ? previous : battle.State.Hero.HasAmethystAmulet ? Pose(art?.defend, direction, previous) : null
                            : null;
                        var parts = damage.Target switch
                        {
                            CombatantId.MortalProjection when damage.Source == run.hero =>
                                new[] { (projectionLeftHand, content.projectionLeftHurt), (projectionRightHand, content.projectionRightHurt) },
                            CombatantId.CrystalKraken =>
                                new[] { (krakenLeft, content.krakenTentacles.hurt[0]), (krakenRight, content.krakenTentacles.hurt[1]) },
                            _ => null
                        };
                        yield return view.Hit(image, reaction ?? Pose(art?.hurt, direction, previous),
                            damage.RemainingHealth == 0 ? Pose(art?.down, direction, previous) : previous,
                            lostHealth, damage.IsCritical, parts);
                    }
                    FinishAttackPose();
                    if (riposteAtOpponent && !hero)
                    {
                        heroImage.rectTransform.anchorMin = riposteAnchorMin; heroImage.rectTransform.anchorMax = riposteAnchorMax;
                        view.SetActorPose(heroImage, Pose(HeroArt?.combat, 0, HeroPoses[3])); riposteAtOpponent = false;
                    }
                }
                else if (change is HealthRestoredEvent healed)
                {
                    view.PlaySound("Heal");
                    var hero = healed.Target == run.hero;
                    if (hero) heroHp = healed.CurrentHealth; else opponentHp[healed.Target] = healed.CurrentHealth;
                    if (!battle.State.Legion.Any(member => member.Id == healed.Target))
                        view.SetHealth(hero ? heroHealth : opponentHealth, healed.CurrentHealth,
                            hero ? battle.State.Hero.Stats.MaximumHealth : battle.State.Opponent.Stats.MaximumHealth);
                }
                else if (change is RiposteTriggeredEvent)
                {
                    FinishAttackPose();
                    view.PlayAbilitySound(run.hero, AbilityId.BasicAttack);
                    view.SetActorPose(heroImage, HeroEquipment == CombatantArtVariant.Standard
                        ? content.ripostePoses[1] : Pose(HeroArt?.attack, 0, heroImage.sprite));
                    riposteAnchorMin = heroImage.rectTransform.anchorMin; riposteAnchorMax = heroImage.rectTransform.anchorMax;
                    var shift = opponentImage.rectTransform.anchorMin.x - riposteAnchorMax.x - .02f;
                    heroImage.rectTransform.anchorMin += new Vector2(shift, 0); heroImage.rectTransform.anchorMax += new Vector2(shift, 0);
                    riposteAtOpponent = true;
                    yield return new WaitForSecondsRealtime(.22f);
                }
                else if (change is AbilityUsedEvent used)
                {
                    FinishAttackPose();
                    var heroActing = used.Actor == run.hero;
                    var legionActing = battle.State.Legion.Any(member => member.Id == used.Actor);
                    var allyActing = legionActing || battle.State.Ally?.Id == used.Actor;
                    view.SetBattleStatus(heroActing ? "Sua ação" : allyActing ? "Turno do aliado" : "Turno inimigo");
                    view.PlayAbilitySound(used.Actor, used.Ability);
                    iceBlast = used.Ability == AbilityId.IceBlast && heroActing;
                    if (used.Ability == AbilityId.Fury)
                    {
                        view.SetBattleStatus("Golpe de Fúria");
                        yield return new WaitForSecondsRealtime(.45f);
                        continue;
                    }
                    if (used.Ability == AbilityId.CallLegion)
                    {
                        view.SetBattleStatus("O Amuleto da Legião brilha");
                        view.Effect("violet-glow", .34f, .34f, .19f);
                        view.Actor(content.legionAmulet, .34f, .31f, .055f);
                        yield return new WaitForSecondsRealtime(.45f);
                        continue;
                    }
                    if (used.Ability == AbilityId.RingBronzeBell)
                    {
                        view.PlayCrystalNote(7);
                        var retreats = battle.State.Phase == BattlePhase.Victory;
                        view.SetBattleStatus(retreats ? "O Kraken recua" : "O sino ecoa pela caverna");
                        yield return new WaitForSecondsRealtime(.45f);
                        if (retreats)
                        {
                            view.PlaySound("Rage");
                            AnimateKrakenWater(opponentImage, emerging: false);
                            yield return new WaitForSecondsRealtime(.60f);
                        }
                        continue;
                    }
                    if (used.Ability == AbilityId.AncientFlash)
                    {
                        view.SetBattleStatus("Lampejo antigo");
                        view.SetActorPose(opponentImage, KrakenHead.attack[1]);
                        view.Effect("shockwave", .51f, .47f, .70f);
                        yield return new WaitForSecondsRealtime(.36f);
                        continue;
                    }
                    if (used.Ability == AbilityId.CrystalRoar)
                    {
                        view.SetBattleStatus("O Kraken ruge e se regenera");
                        view.SetActorPose(opponentImage, content.krakenRegenerating[0]);
                        view.SetActorPose(krakenLeft, content.krakenRegenerating[1]);
                        view.SetActorPose(krakenRight, content.krakenRegenerating[2]);
                        view.ShakeScene();
                        yield return new WaitForSecondsRealtime(.36f);
                        continue;
                    }
                    if (used.Ability == AbilityId.LifeDrain) view.SetBattleStatus("Drenagem vital");
                    if (used.Ability is AbilityId.UseHealingPotion or AbilityId.UseLifeElixir)
                    {
                        view.SetBattleStatus(LootHealingName(used.Ability == AbilityId.UseHealingPotion ? ItemId.HealingPotion : ItemId.LifeElixir));
                        continue;
                    }
                    var abilityStatus = used.Ability switch
                    {
                        AbilityId.VitalAbsorption => "Absorção Vital",
                        AbilityId.RoyalRestriction => "Restrição Real",
                        AbilityId.NecromanticEruption => "Erupção necromântica",
                        AbilityId.SoulDrain => "Drenagem da Alma",
                        AbilityId.BarrierOfTheDead => "Barreira dos Mortos",
                        AbilityId.BasicAttack when used.Actor == CombatantId.Necromancer => "Projeção Espectral",
                        _ => null
                    };
                    if (abilityStatus != null) view.SetBattleStatus(abilityStatus);
                    var strike = used.Ability is AbilityId.BasicAttack or AbilityId.IceBlast or AbilityId.LifeDrain ||
                        used.Ability is AbilityId.ForbiddenGuillotine or AbilityId.ArcaneLightning
                            or AbilityId.DemonicSpear or AbilityId.DeathReflection or AbilityId.VitalAbsorption
                            or AbilityId.NecromanticEruption or AbilityId.SoulDrain;
                    if (used.Ability is AbilityId.StatueBarrier or AbilityId.MalignantMirror or AbilityId.EagleScream)
                        view.SetBattleStatus(used.Ability == AbilityId.StatueBarrier ? "Barreira de pedra" :
                            used.Ability == AbilityId.MalignantMirror ? "Espelho maligno" : "Grito da Águia");
                    if (used.Ability == AbilityId.Guard)
                    {
                        view.SetBattleStatus("Defendendo");
                        view.SetActorPose(heroImage, Pose(HeroArt?.defend, 0, heroImage.sprite));
                        guarding = true;
                        yield return new WaitForSecondsRealtime(.22f);
                        continue;
                    }
                    if (strike && used.Actor == CombatantId.MortalProjection)
                    {
                        var left = UnityEngine.Random.Range(0, 2) == 0;
                        attacker = left ? projectionLeftHand : projectionRightHand;
                        attackRecovery = attacker.sprite;
                        view.SetActorPose(attacker, left ? content.projectionLeftAttack : content.projectionRightAttack);
                        yield return view.Lunge(attacker, heroImage);
                        continue;
                    }
                    if (strike && used.Actor == CombatantId.CrystalKraken)
                    {
                        var side = (battle.State.Round + 1) % 2;
                        attacker = side == 0 ? krakenLeft : krakenRight;
                        attackRecovery = attacker.sprite;
                        view.SetActorPose(attacker, content.krakenTentacles.attack[side]);
                        yield return view.Lunge(attacker, heroImage);
                        continue;
                    }
                    var image = heroActing ? heroImage : allyActing && !legionActing ? allyImage : OpponentImage(used.Actor);
                    var art = heroActing ? HeroArt : EnemyArt(used.Actor);
                    var direction = heroActing || allyActing ? 0 : 1;
                    var previous = image.sprite;
                    if (strike)
                    {
                        var dedicatedPose = used.Ability switch
                        {
                            AbilityId.BasicAttack when used.Actor == CombatantId.Necromancer => content.necromancerProjection,
                            AbilityId.SoulDrain => content.necromancerSoulDrain,
                            AbilityId.LifeDrain => Pose(art?.hurt, direction, previous),
                            AbilityId.ForbiddenGuillotine when HeroEquipment == CombatantArtVariant.Standard => content.guillotinePose,
                            _ => null
                        };
                        view.SetActorPose(image, dedicatedPose ?? Pose(art?.attack, direction, previous));
                    }
                    else if (used.Ability is AbilityId.StatueBarrier or AbilityId.EagleScream or AbilityId.BarrierOfTheDead)
                        view.SetActorPose(image, Pose(art?.defend, direction, previous));
                    else if (used.Ability == AbilityId.SecretRiposte)
                        view.SetActorPose(image, HeroEquipment == CombatantArtVariant.Standard ? content.ripostePoses[0] : Pose(art?.defend, direction, previous));
                    yield return view.Lunge(image, new Vector2(heroActing || allyActing ? 10 : -10, 4), .12f);
                    if (strike)
                    {
                        attacker = image;
                        attackRecovery = previous;
                    }
                    else if (used.Ability != AbilityId.SecretRiposte) view.SetActorPose(image, previous);
                }
            }
            FinishAttackPose();
            busy = false;
            if (run.page == StoryPage.FinaleBattle)
            {
                if (battle.State.IsOver) CompleteFinaleBattle();
                else RenderFinaleBattle();
                yield break;
            }
            var skeleton = run.page == StoryPage.SkeletonBattle;
            var knight = run.page == StoryPage.KnightBattle;
            var werewolf = run.page == StoryPage.WerewolfBattle;
            var specter = run.page == StoryPage.GreaterSpecterBattle;
            var serpent = run.page == StoryPage.SerpentariumBattle;
            var devourer = run.page == StoryPage.DevourerBattle;
            var guardian = run.page == StoryPage.GuardianBattle;
            var vampire = run.page == StoryPage.VampireBattle;
            if (battle.State.Phase == BattlePhase.Victory)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (developmentRun && battle is Battle developmentBattle) developmentBattle.ClearDevelopmentConsumables();
#endif
                view.PlaySound("Defeat");
                if (skeleton)
                {
                    var hero = battle.State.Hero; run.skeletonDefeated = true; run.skeletonHealth = hero.CurrentHealth;
                    StoryEncounter.RecordBattleLootHealing(run, battle);
                    run.skeletonScrolls = hero.HopeScrolls; run.skeletonHorns = hero.GuardianHorns;
                    run.skeletonGuardianArmed = hero.IsGuardianArmed; Go(run.secondCampaign ? StoryPage.SkeletonReward : StoryPage.SkeletonLetter);
                }
                else if (run.shadowDepths == ShadowDepthsStage.KrakenBattle)
                {
                    StoryEncounter.RecordKrakenVictory(run, battle); battle = null; Save(); Render();
                    view.ShowGain("Kraken repelido", $"+{run.ExperiencePoints} XP · +1 fragmento do Amuleto da Legião");
                }
                else if (run.secondPrison == SecondPrisonStage.Battle)
                {
                    StoryEncounter.RecordSecondDevourerVictory(run, battle);
                    battle = null;
                    Save();
                    Render();
                    ShowExperience(BattleExperience.For(CombatantId.HumanDevourer));
                }
                else if (knight || werewolf) { StoryEncounter.RecordLaterVictory(run, battle); Save(); Render(); }
                else if (specter) { StoryEncounter.RecordGreaterSpecterVictory(run, battle); Save(); Render(); }
                else if (serpent) { StoryEncounter.RecordSerpentVictory(run, battle); Save(); Render(); }
                else if (devourer) { StoryEncounter.RecordDevourerVictory(run, battle); Save(); Render(); }
                else if (guardian) { StoryEncounter.RecordGuardianVictory(run, battle); Save(); Render(); }
                else if (vampire) { StoryEncounter.RecordVampireVictory(run, battle); Save(); Render(); }
                else { run.victoryHealth = battle.State.Hero.CurrentHealth; Go(StoryPage.AfterBattle); }

                if (specter || serpent || vampire || guardian)
                {
                    var gain = BattleExperience.For(battle.State.Opponent.Id);
                    if (specter && run.secondCampaign)
                        view.ShowGain("Dama do Lago recrutada", $"+1 fragmento do Amuleto da Legião\nExperiência: {ExperienceDetail(gain)}");
                    else ShowExperience(guardian ? new ExperienceGain(gain.Attack + run.GuardianHeroBonus(), gain.Defense) : gain,
                        guardian && run.secondCampaign ? 2 : 0);
                }
            }
            else if (battle.State.Phase == BattlePhase.Defeat)
            {
                Draw(BattleBackground(battle.State.Opponent.Id), "Derrota"); view.Text("Tentar novamente", "O estado anterior à batalha foi preservado. Você não precisa repetir a exploração.");
                view.Choice("Repetir batalha", skeleton ? (Action)StartSkeletonBattle : knight ? (Action)StartKnightBattle : werewolf ? (Action)StartWerewolfBattle : specter ? (Action)StartGreaterSpecterBattle : serpent ? (Action)StartSerpentariumBattle : devourer ? (Action)StartDevourerBattle : guardian ? (Action)StartGuardianBattle : vampire ? (Action)StartVampireBattle : run.shadowDepths == ShadowDepthsStage.KrakenBattle ? StartKrakenBattle : run.secondPrison == SecondPrisonStage.Battle ? StartSecondDevourer : StartBattle, 0, 2); view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
            }
            else BattleScreen();
        }
    }
}

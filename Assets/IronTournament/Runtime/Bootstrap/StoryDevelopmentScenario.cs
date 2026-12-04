#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using IronTournament.Content;
using IronTournament.Core;

namespace IronTournament.Bootstrap
{
    internal sealed class StoryDevelopmentScenario
    {
        internal CombatantId Hero = CombatantId.Warrior;
        internal StoryPage Page = StoryPage.Village;
        internal int Variant;
        internal bool SecondCampaign;
        internal int VillageHistory;
        internal ShadowDepthsStage ShadowStage;
        internal int Health = 100;
        internal bool PrisonRoute = true;
        internal GuardianDisposition Guardian = GuardianDisposition.Just;
        internal readonly bool[] Items = new bool[Enum.GetValues(typeof(Item)).Length];
        internal readonly int[] Rewards = new int[4];
        internal bool InjuredChild;
        internal int Seed = 417;

        internal enum Item { Equipment, Food, Crystal, BridgeEquipment, BridgeSkill, RedKey, Flint, Stake, WhiteKey, IndigoKey, Potion, Flask, Venom, LateSkill, Bestiary, GoldKey, GreenKey, EbonyKey, Relic, Scroll, Horn }

        internal bool Has(Item item) => Items[(int)item];

        internal int Variants => Page switch
        {
            StoryPage.House => 8,
            StoryPage.SoulsCell or StoryPage.Cauldron => 5,
            StoryPage.Grave or StoryPage.CatacombsCrack => 6,
            StoryPage.BridgeCage => 7,
            StoryPage.LibraryShelf => SecondCampaign ? 6 : 7,
            StoryPage.Courtyard or StoryPage.BridgeFall or StoryPage.AnteroomAfterLibrary => 2,
            StoryPage.MindMaze => 13,
            StoryPage.FinaleBattle => 7,
            StoryPage.FinaleIntro => 5,
            StoryPage.FinaleReward => 4,
            StoryPage.FinaleDialogue or StoryPage.FinaleCard => 2,
            _ => 1
        };

        internal static readonly (StoryPage Page, string Label)[] Scenes =
        {
            (StoryPage.Intro, "Narração inicial"), (StoryPage.Title, "Abertura"), (StoryPage.Chapter, "Capítulo I"),
            (StoryPage.Arrival, "Chegada à vila"), (StoryPage.Village, "Vila Maldita"), (StoryPage.House, "Casa na vila"),
            (StoryPage.Approach, "O grito na floresta"), (StoryPage.Rescue, "Resgate da criança"),
            (StoryPage.Battle, "Combate · Goblin"), (StoryPage.AfterBattle, "Após o Goblin"), (StoryPage.LootLead, "Vestígios do Goblin"),
            (StoryPage.Burial, "Enterro da criança"), (StoryPage.Reward, "Saque · Goblin"), (StoryPage.Food, "Entregar comida"),
            (StoryPage.Farewell, "Despedida da criança"), (StoryPage.Exit, "Saída da vila"), (StoryPage.Finished, "Fim da vila"),
            (StoryPage.ColdForest, "Floresta fria"), (StoryPage.Graveyard, "Cemitério"), (StoryPage.Grave, "Dentro do túmulo"),
            (StoryPage.SkeletonEmergence, "Aparição do Esqueleto"), (StoryPage.SkeletonBattle, "Combate · Esqueleto"),
            (StoryPage.SkeletonLetter, "Carta do Esqueleto"), (StoryPage.SkeletonReward, "Saque · Esqueleto"),
            (StoryPage.Castle, "Castelo ao longe"), (StoryPage.SkeletonFinished, "Caminho para o castelo"),
            (StoryPage.Bridge, "Ponte das Dores"), (StoryPage.BridgeCage, "Gaiola da ponte"), (StoryPage.BridgeFall, "Queda da ponte"),
            (StoryPage.LakeOfTears, "Lago das Lágrimas"), (StoryPage.WanderersStairs, "Escadarias dos Vagantes"),
            (StoryPage.GreaterSpecterIntro, "Aparição do Espectro"), (StoryPage.GreaterSpecterBattle, "Combate · Espectro Maior"),
            (StoryPage.GreaterSpecterAfter, "Após o Espectro"), (StoryPage.CatacombsEntrance, "Catacumbas do Desespero"),
            (StoryPage.CatacombsCracks, "Fendas das catacumbas"), (StoryPage.CatacombsCrack, "Dentro da fenda"),
            (StoryPage.CatacombsCollapse, "Desabamento"), (StoryPage.MindMazeEntrance, "Entrada do labirinto"),
            (StoryPage.MindMazeAcid, "Primeiro túnel"), (StoryPage.MindMaze, "Labirinto de Mentes"), (StoryPage.MindMazeGameOver, "Labirinto · derrota"),
            (StoryPage.SerpentariumEntrance, "Câmara do Serpentário"), (StoryPage.SerpentariumBattle, "Combate · Serpentário"),
            (StoryPage.SerpentariumAfter, "Após o Serpentário"), (StoryPage.SoulsPrisonEntrance, "Entrada da prisão"),
            (StoryPage.SoulsPrison, "Prisão de Almas"), (StoryPage.SoulsCell, "Dentro da cela"), (StoryPage.PrisonerIntro, "Prisioneiro"),
            (StoryPage.DevourerIntro, "Aparição do Devorador"), (StoryPage.DevourerChoice, "Devorador · escolha do veneno"),
            (StoryPage.DevourerLastLine, "Devorador · última fala"), (StoryPage.DevourerBattle, "Combate · Devorador"),
            (StoryPage.DevourerAfter, "Após o Devorador"), (StoryPage.Courtyard, "Pátio dos Caídos"),
            (StoryPage.KnightBattle, "Combate · Cavaleiro"), (StoryPage.KnightReward, "Saque · Cavaleiro"), (StoryPage.Anteroom, "Antessala Efêmera"),
            (StoryPage.CarnalHall, "Salão Carnal"), (StoryPage.Cauldron, "Caldeirão"), (StoryPage.WerewolfEmergence, "Aparição do Lobisomem"),
            (StoryPage.WerewolfBattle, "Combate · Lobisomem"), (StoryPage.WerewolfReward, "Saque · Lobisomem"),
            (StoryPage.LibraryEntrance, "Entrada da biblioteca"), (StoryPage.Library, "Biblioteca Viva"),
            (StoryPage.LibraryShelf, "Estante da biblioteca"), (StoryPage.LibraryTable, "Mesa da biblioteca"),
            (StoryPage.VampireIntro, "Aparição do Vampiro"), (StoryPage.VampireBattle, "Combate · Vampiro"), (StoryPage.VampireAfter, "Após o Vampiro"),
            (StoryPage.VampireDecision, "Destino do Vampiro"), (StoryPage.LibraryExit, "Saída da biblioteca"), (StoryPage.AnteroomAfterLibrary, "Retorno à antessala"),
            (StoryPage.ReunificationEntrance, "Caminho reunificado"), (StoryPage.TreasureEntrance, "Entrada da Câmara das Relíquias"),
            (StoryPage.GuardianQuestions, "Perguntas da Máscara"), (StoryPage.GuardianJudgment, "Julgamento da Máscara"),
            (StoryPage.GuardianBattle, "Combate · Guardião"), (StoryPage.GuardianAfter, "Após o Guardião"),
            (StoryPage.TreasureExplore, "Câmara das Relíquias"), (StoryPage.TreasureFinished, "Escadaria das Relíquias"),
            (StoryPage.TowerEntrance, "Base da torre"), (StoryPage.TowerPuzzle, "Quadros da torre"), (StoryPage.TowerPortal, "Portal da torre"),
            (StoryPage.PassageIntro, "Dimensão Passagem"), (StoryPage.PassageThreat, "Ameaça da Projeção Mortal"),
            (StoryPage.PassageVictory, "Após a Projeção Mortal"), (StoryPage.TowerReturn, "Retorno à torre"),
            (StoryPage.DeathDenChapter, "Capítulo V"), (StoryPage.DeathDenAnteroom, "Antecâmara do Recanto"),
            (StoryPage.DeathDenCorridor, "Corredor do Recanto"), (StoryPage.FinaleIntro, "Diálogo no Recanto"),
            (StoryPage.FinaleBattle, "Combate final"), (StoryPage.FinaleReward, "Saque do Recanto"),
            (StoryPage.FinaleDialogue, "Desfecho"), (StoryPage.FinaleCard, "O Fim?")
        };

        internal static readonly (string Label, (StoryPage Page, ShadowDepthsStage Shadow, string Label)[] Scenes)[] SecondAreas =
        {
            ("Vila Maldita", new[]
            {
                (StoryPage.Arrival, ShadowDepthsStage.None, "Chegada à vila"),
                (StoryPage.Village, ShadowDepthsStage.None, "Vila Maldita"),
                (StoryPage.House, ShadowDepthsStage.None, "Casa na vila"),
                (StoryPage.Approach, ShadowDepthsStage.None, "Caminho pela floresta"),
                (StoryPage.Rescue, ShadowDepthsStage.None, "Encontro na floresta"),
                (StoryPage.Battle, ShadowDepthsStage.None, "Combate na floresta"),
                (StoryPage.AfterBattle, ShadowDepthsStage.None, "Após o combate na floresta"),
                (StoryPage.Reward, ShadowDepthsStage.None, "Saque da floresta")
            }),
            ("Floresta e cemitério", new[]
            {
                (StoryPage.ColdForest, ShadowDepthsStage.None, "Floresta fria"),
                (StoryPage.Graveyard, ShadowDepthsStage.None, "Clareira dos túmulos"),
                (StoryPage.Grave, ShadowDepthsStage.None, "Dentro do túmulo"),
                (StoryPage.SkeletonEmergence, ShadowDepthsStage.None, "Aparição do Amálgama"),
                (StoryPage.SkeletonBattle, ShadowDepthsStage.None, "Combate · Amálgama de Ossos"),
                (StoryPage.SkeletonLetter, ShadowDepthsStage.None, "Carta no túmulo"),
                (StoryPage.SkeletonReward, ShadowDepthsStage.None, "Saque · Amálgama de Ossos"),
                (StoryPage.Castle, ShadowDepthsStage.None, "Castelo ao longe")
            }),
            ("Ponte, lago e ruínas", new[]
            {
                (StoryPage.Bridge, ShadowDepthsStage.None, "Ponte das Dores"),
                (StoryPage.BridgeCage, ShadowDepthsStage.None, "Gaiola da ponte"),
                (StoryPage.BridgeFall, ShadowDepthsStage.None, "Queda da ponte"),
                (StoryPage.LakeOfTears, ShadowDepthsStage.None, "Lago das Lágrimas"),
                (StoryPage.WanderersStairs, ShadowDepthsStage.None, "Escadarias dos Vagantes"),
                (StoryPage.GreaterSpecterIntro, ShadowDepthsStage.None, "Aparição do Colosso"),
                (StoryPage.GreaterSpecterBattle, ShadowDepthsStage.None, "Combate · Colosso de Pedra"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.None, "Após o Colosso")
            }),
            ("Profundezas Sombrias e Kraken", new[]
            {
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Tunnel, "Túnel das Profundezas"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Cavern, "Caverna dos cristais"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Collapse, "Desabamento"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Cemetery, "Cemitério da Luz"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Melody, "Melodia dos cristais"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.KrakenIntro, "Aparição do Kraken"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.KrakenBattle, "Combate · Kraken de Cristal"),
                (StoryPage.GreaterSpecterAfter, ShadowDepthsStage.Bridge, "Ponte de cristal")
            }),
            ("Pátio, antessala e salão", new[]
            {
                (StoryPage.Courtyard, ShadowDepthsStage.None, "Pátio dos Caídos"),
                (StoryPage.KnightBattle, ShadowDepthsStage.None, "Combate · Armadura Espectral"),
                (StoryPage.KnightReward, ShadowDepthsStage.None, "Saque · Armadura Espectral"),
                (StoryPage.Anteroom, ShadowDepthsStage.None, "Antessala Efêmera"),
                (StoryPage.CarnalHall, ShadowDepthsStage.None, "Salão Carnal"),
                (StoryPage.Cauldron, ShadowDepthsStage.None, "Caldeirão"),
                (StoryPage.WerewolfEmergence, ShadowDepthsStage.None, "Aparição da Besta Lupina"),
                (StoryPage.WerewolfBattle, ShadowDepthsStage.None, "Combate · Besta Lupina"),
                (StoryPage.WerewolfReward, ShadowDepthsStage.None, "Saque · Besta Lupina")
            }),
            ("Biblioteca Viva e Vampiro Primordial", new[]
            {
                (StoryPage.LibraryEntrance, ShadowDepthsStage.None, "Entrada da biblioteca"),
                (StoryPage.Library, ShadowDepthsStage.None, "Biblioteca Viva"),
                (StoryPage.LibraryShelf, ShadowDepthsStage.None, "Estante da biblioteca"),
                (StoryPage.LibraryTable, ShadowDepthsStage.None, "Mesa da biblioteca"),
                (StoryPage.VampireIntro, ShadowDepthsStage.None, "Aparição do Vampiro Primordial"),
                (StoryPage.VampireBattle, ShadowDepthsStage.None, "Combate · Vampiro Primordial"),
                (StoryPage.VampireAfter, ShadowDepthsStage.None, "Após o Vampiro Primordial"),
                (StoryPage.LibraryExit, ShadowDepthsStage.None, "Saída da biblioteca"),
                (StoryPage.AnteroomAfterLibrary, ShadowDepthsStage.None, "Retorno à antessala")
            })
        };

        internal bool AtTower => Page >= StoryPage.TowerEntrance;
        internal bool Shared => Page >= StoryPage.ReunificationEntrance && Page <= StoryPage.TreasureFinished || AtTower;
        internal bool IsPrisonRoute => Shared ? PrisonRoute : Page == StoryPage.BridgeFall || Page >= StoryPage.LakeOfTears && Page <= StoryPage.DevourerAfter;
        internal bool HasBridge => Page >= StoryPage.Bridge;
        internal bool HasCracks => !SecondCampaign && IsPrisonRoute && (Shared || Page >= StoryPage.CatacombsCracks);
        internal bool HasLibrary => !IsPrisonRoute && (Shared || Page >= StoryPage.LibraryEntrance);
        internal bool HasPrison => IsPrisonRoute && (Shared || Page >= StoryPage.SoulsPrison);
        internal bool HasHall => !IsPrisonRoute && (Shared || Page >= StoryPage.LibraryEntrance ||
            Page is StoryPage.CarnalHall or StoryPage.Cauldron or StoryPage.WerewolfEmergence or StoryPage.WerewolfBattle or StoryPage.WerewolfReward);
        internal bool HasChildOutcome => !SecondCampaign && Page is StoryPage.Approach or StoryPage.Rescue or StoryPage.Battle or StoryPage.AfterBattle or StoryPage.Reward;

        internal IReadOnlyList<ItemConfiguration> RewardChoices(StoryContent content, int index)
        {
            var run = CreateRun();
            return index switch
            {
                0 => StoryEncounter.Rewards(run, StoryProofController.StoryEncounterFor(content, content.goblin, run.FirstOpponent)),
                1 => StoryEncounter.SkeletonRewards(run, StoryProofController.StoryEncounterFor(content, content.skeleton, run.GraveOpponent)),
                2 => StoryEncounter.LaterRewards(run, StoryProofController.StoryEncounterFor(content, content.knight, run.CourtyardOpponent)),
                _ => StoryEncounter.LaterRewards(run, StoryProofController.StoryEncounterFor(content, content.werewolf, run.HallOpponent))
            };
        }

        private StoryRun CreateRun()
        {
            if (!SecondCampaign) return StoryRun.Create(Hero, Seed);
            var previousHero = Hero == CombatantId.Warrior ? CombatantId.Mage : CombatantId.Warrior;
            var run = StoryRun.Create(Hero, Seed, previousHero, childSaved: VillageHistory != 2, completion: 1);
            run.previousVampireSpared = VillageHistory == 0;
            run.previousGraveyardExplored = true;
            return run;
        }

        private ItemId Reward(IReadOnlyList<ItemConfiguration> choices, int index) => choices[Rewards[index] % choices.Count].Id;

        internal StoryRun Build(StoryContent content)
        {
            var run = BuildCheckpoint(content);
            int SetHealth(int hp) => hp == 0 ? 0 : Math.Max(1, hp * Health / 100);
            if (run.page >= StoryPage.PassageIntro) run.finaleHealth = SetHealth(run.finaleHealth);
            else if (run.guardianDefeated && !run.bridgeFell) run.guardianHealth = SetHealth(run.guardianHealth);
            else if (run.vampireAppeared) run.vampireHealth = SetHealth(run.vampireHealth);
            else if (run.mazeStarted) run.mazeHealth = SetHealth(run.mazeHealth);
            else if (run.specterDefeated) run.specterHealth = SetHealth(run.specterHealth);
            else if (run.werewolfDefeated) run.werewolfHealth = SetHealth(run.werewolfHealth);
            else if (run.knightDefeated) run.knightHealth = SetHealth(run.knightHealth);
            else if (run.skeletonDefeated) run.skeletonHealth = SetHealth(run.skeletonHealth);
            else run.victoryHealth = SetHealth(run.victoryHealth);
            return run;
        }

        private StoryRun BuildCheckpoint(StoryContent content)
        {
            var hero = ContentMapper.BuildCombatant(Hero == CombatantId.Warrior ? content.warrior : content.mage);
            var run = CreateRun();
            var goblin = StoryProofController.StoryEncounterFor(content, content.goblin, run.FirstOpponent);
            var skeleton = StoryProofController.StoryEncounterFor(content, content.skeleton, run.GraveOpponent);
            run.equipment = Has(Item.Equipment);
            run.food = run.foodCollected = Has(Item.Food);
            var childInjured = Page == StoryPage.Burial || HasChildOutcome && InjuredChild;
            run.crystal = !SecondCampaign && Has(Item.Crystal) && !childInjured;
            if (SecondCampaign && run.previousVampireSpared && Page is not (StoryPage.Arrival or StoryPage.Village or StoryPage.House))
            {
                run.page = StoryPage.Village;
                run.villageChildMet = run.villageVampireMet = true;
                run.ReuniteVillageFamily();
            }
            if (childInjured) run.visited = 7;
            if (Page == StoryPage.Food) run.food = run.foodCollected = true;
            if (Page == StoryPage.House)
            {
                run.page = StoryPage.Village;
                run.EnterHouse(Variant < 5 ? Variant : Array.IndexOf(run.houses, Variant - 3));
                run.room = Variant >= 5;
                return run;
            }
            if (Page <= StoryPage.Exit)
            {
                run.victoryHealth = hero.BaseStats.MaximumHealth;
                if (Page is StoryPage.Farewell or StoryPage.Food or StoryPage.Exit or StoryPage.Finished) GoblinReward(run, hero, goblin);
                return At(run, Page);
            }

            run.victoryHealth = hero.BaseStats.MaximumHealth;
            GoblinReward(run, hero, goblin);
            if (Page == StoryPage.ColdForest) return At(run, Page);
            run.page = StoryPage.ColdForest; run.PrepareGraveyard(); run.page = StoryPage.Graveyard;
            if (Page == StoryPage.Graveyard) return run;
            if (Page == StoryPage.Grave)
            {
                run.EnterGrave(Variant);
                if (run.page != StoryPage.Grave) { run.gravesVisited |= 1 << Variant; run.skeletonHealth = run.victoryHealth; run.skeletonDefeated = true; run.page = StoryPage.Grave; }
                return run;
            }
            run.gravesVisited = run.crystal ? 0 : (1 << (run.skeletonTrigger - 1)) - 1;
            run.EnterGrave(run.crystal ? run.skeletonGraveNumber - 1 : run.skeletonTrigger - 1);
            if (Page is StoryPage.SkeletonEmergence or StoryPage.SkeletonBattle) return At(run, Page);
            run.skeletonDefeated = true; run.skeletonHealth = run.victoryHealth;
            run.page = StoryPage.SkeletonReward;
            if (Page is StoryPage.SkeletonLetter or StoryPage.SkeletonReward) return At(run, Page);
            var skeletonHero = StoryEncounter.RestoreSkeletonHero(run, hero, goblin, true);
            StoryEncounter.ChooseSkeletonReward(run, skeleton, Reward(StoryEncounter.SkeletonRewards(run, skeleton), 1), skeletonHero);
            if (Page is StoryPage.Castle or StoryPage.SkeletonFinished) return At(run, Page);

            run.page = StoryPage.SkeletonFinished; run.EnterBridge();
            BridgeItems(run);
            if (Page == StoryPage.Bridge) return run;
            if (Page == StoryPage.BridgeCage)
            {
                run.activeCage = Variant >= (int)CageContent.BlueKey ? Variant + 1 : Variant;
                run.cagesVisited |= 1 << run.activeCage;
                return At(run, Page);
            }
            return IsPrisonRoute ? BuildPrisonRoute(run, content, hero, goblin, skeleton) : BuildLibraryRoute(run, content, hero, goblin, skeleton);
        }

        private static StoryRun At(StoryRun run, StoryPage page)
        {
            run.page = page; run.dialogue = 0;
            run.Validate();
            return run;
        }

        private void GoblinReward(StoryRun run, CombatantConfiguration hero, EncounterConfiguration goblin)
        {
            run.page = StoryPage.Reward;
            var player = StoryEncounter.RestoreVictoryHero(run, hero);
            StoryEncounter.ChooseReward(run, goblin, Reward(StoryEncounter.Rewards(run, goblin), 0));
            StoryEncounter.ApplyGoblinExperience(run, player);
            StoryEncounter.ApplyReward(run, goblin, player);
            run.victoryHealth = player.CurrentHealth; run.rewardAttack = player.Stats.Attack; run.rewardDefense = player.Stats.Defense;
        }

        private void BridgeItems(StoryRun run)
        {
            void Grant(CageContent item, bool enabled) { if (enabled) run.cagesVisited |= 1 << (int)item; }
            run.redKey = Has(Item.RedKey) || HasHall;
            run.flint = Has(Item.Flint);
            run.mirrorShield = Hero == CombatantId.Warrior && Has(Item.BridgeEquipment);
            run.amethystAmulet = Hero == CombatantId.Mage && Has(Item.BridgeEquipment);
            run.iceBlast = Hero == CombatantId.Mage && Has(Item.BridgeSkill);
            run.forbiddenGuillotine = Hero == CombatantId.Warrior && Has(Item.BridgeSkill);
            Grant(CageContent.RedKey, run.redKey); Grant(CageContent.Flint, run.flint);
            Grant(CageContent.MirrorShield, run.mirrorShield); Grant(CageContent.LetterAndAmulet, run.amethystAmulet);
            Grant(CageContent.IceBlast, run.iceBlast); Grant(CageContent.ForbiddenGuillotine, run.forbiddenGuillotine);
        }

        private StoryRun BuildLibraryRoute(StoryRun run, StoryContent content, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.LeaveBridge();
            if (Page == StoryPage.Courtyard) { run.courtyardTalked = Variant == 1; return run; }
            run.courtyardTalked = true;
            At(run, StoryPage.KnightBattle);
            if (Page == StoryPage.KnightBattle) return run;
            var knight = StoryProofController.StoryEncounterFor(content, content.knight, run.CourtyardOpponent);
            var player = StoryEncounter.CreateKnight(run, hero, goblin, skeleton, knight).State.Hero;
            run.knightDefeated = true; run.knightHealth = player.CurrentHealth;
            run.knightScrolls = player.HopeScrolls; run.knightHorns = player.GuardianHorns;
            At(run, StoryPage.KnightReward);
            if (Page == StoryPage.KnightReward) return run;
            StoryEncounter.ChooseLaterReward(run, knight, Reward(StoryEncounter.LaterRewards(run, knight), 2), player);
            if (Page == StoryPage.Anteroom) return run;

            run.EnterCarnalHall();
            if (Has(Item.Stake)) { run.woodenStake = true; run.cauldronsVisited |= 1 << 1; }
            if (Page == StoryPage.CarnalHall) return run;
            if (Page == StoryPage.Cauldron)
            {
                run.activeCauldron = Variant; run.cauldronsVisited |= 1 << Variant;
                return At(run, Page);
            }
            run.werewolfAppeared = true;
            if (Page == StoryPage.WerewolfEmergence) return At(run, Page);
            At(run, StoryPage.WerewolfBattle);
            if (Page == StoryPage.WerewolfBattle) return run;
            var werewolf = StoryProofController.StoryEncounterFor(content, content.werewolf, run.HallOpponent);
            player = StoryEncounter.CreateWerewolf(run, hero, goblin, skeleton, knight, werewolf).State.Hero;
            run.werewolfDefeated = true; run.werewolfHealth = player.CurrentHealth;
            run.werewolfScrolls = player.HopeScrolls; run.werewolfHorns = player.GuardianHorns;
            At(run, StoryPage.WerewolfReward);
            if (Page == StoryPage.WerewolfReward) return run;
            StoryEncounter.ChooseLaterReward(run, werewolf, Reward(StoryEncounter.LaterRewards(run, werewolf), 3), player);
            run.cauldronsVisited |= 1 << 4; run.purpleKey = true; run.redKey = false;
            run.LeaveCarnalHall(); run.EnterLibrary();
            var mage = Hero == CombatantId.Mage;
            if (Has(Item.LateSkill))
            {
                run.libraryVisited |= 1 << (mage ? 4 : 5);
                run.arcaneLightning = mage; run.secretRiposte = !mage;
            }
            if (!SecondCampaign && Has(Item.Bestiary)) { run.bestiary = true; run.libraryVisited |= 1 << 6; }
            if (Has(Item.GoldKey) || Shared) { run.goldKey = true; run.libraryVisited |= 1 << 1; }
            if (Has(Item.GreenKey)) { run.greenKey = true; run.purpleKey = false; }
            run.ebonyKey = Has(Item.EbonyKey) && (Shared || Page == StoryPage.AnteroomAfterLibrary);
            if (Page == StoryPage.LibraryEntrance) return run;
            run.ExploreLibrary();
            if (Page == StoryPage.Library) return run;
            if (Page == StoryPage.LibraryTable) { run.EnterLibraryTable(); return run; }
            if (Page == StoryPage.LibraryShelf)
            {
                run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, Variant));
                return run;
            }
            if (SecondCampaign) run.EnterLibraryShelf(Array.IndexOf(run.libraryShelves, 6));
            else run.BeginVampire(run.werewolfHealth);
            if (Page is StoryPage.VampireIntro or StoryPage.VampireBattle) return At(run, Page);
            run.vampireDefeated = true; run.vampireScrolls = run.werewolfScrolls; run.vampireHorns = run.werewolfHorns;
            At(run, StoryPage.VampireAfter);
            if (Page == StoryPage.VampireAfter) return run;
            if (SecondCampaign)
            {
                if (run.villageReunited)
                    StoryEncounter.ChoosePrimordialReward(run, goblin, StoryEncounter.PrimordialRewards(run, goblin)[0].Id);
                else run.legionAllies |= LegionAlly.Werewolf;
                run.FinishVampireDialogue();
                At(run, StoryPage.LibraryExit);
            }
            else
            {
                run.FinishVampireDialogue();
                if (Page == StoryPage.VampireDecision) return run;
                run.ResolveVampire(false);
            }
            if (Page == StoryPage.LibraryExit) return run;
            run.ReturnFromLibrary();
            if (Page == StoryPage.AnteroomAfterLibrary)
            {
                if (Variant == 1) run.dialogue = content.Dialogue(SecondCampaign ? "secondAnteroomAfterLibrary" : "anteroomAfterLibrary").Length;
                return run;
            }
            run.OpenTreasureWithGoldKey();
            return BuildTreasure(run, content);
        }

        private StoryRun BuildPrisonRoute(StoryRun run, StoryContent content, CombatantConfiguration hero,
            EncounterConfiguration goblin, EncounterConfiguration skeleton)
        {
            run.bridgeFell = true; At(run, StoryPage.BridgeFall);
            if (Page == StoryPage.BridgeFall) { run.dialogue = Variant; return run; }
            run.ReachLake();
            if (Page == StoryPage.LakeOfTears) return run;
            run.ReachWanderersStairs();
            if (Page == StoryPage.WanderersStairs) return run;
            run.MeetGreaterSpecter();
            if (Page == StoryPage.GreaterSpecterIntro) return run;
            At(run, StoryPage.GreaterSpecterBattle);
            if (Page == StoryPage.GreaterSpecterBattle) return run;
            var specter = ContentMapper.BuildCombatant(SecondCampaign ? content.stoneColossus : content.greaterSpecter);
            var player = StoryEncounter.CreateGreaterSpecter(run, hero, goblin, skeleton, specter).State.Hero;
            run.specterDefeated = true; run.specterHealth = player.CurrentHealth;
            if (SecondCampaign) run.legionAllies |= LegionAlly.LakeLady;
            run.specterScrolls = player.HopeScrolls; run.specterHorns = player.GuardianHorns;
            At(run, StoryPage.GreaterSpecterAfter);
            if (Page == StoryPage.GreaterSpecterAfter)
            {
                if (ShadowStage >= ShadowDepthsStage.Tunnel) run.AdvanceShadowDepths(ShadowDepthsStage.Tunnel);
                if (ShadowStage >= ShadowDepthsStage.Cavern)
                {
                    run.AdvanceShadowDepths(ShadowDepthsStage.Cavern);
                    if (Has(Item.Potion)) run.CollectShadowCrystal(1);
                    if (Has(Item.WhiteKey)) run.CollectShadowCrystal(2);
                    if (Has(Item.IndigoKey)) run.CollectShadowCrystal(5);
                }
                if (ShadowStage >= ShadowDepthsStage.Collapse) run.CollectShadowCrystal(4);
                for (var stage = ShadowDepthsStage.Cemetery; stage <= ShadowStage; stage++)
                    run.AdvanceShadowDepths(stage);
                if (ShadowStage == ShadowDepthsStage.Bridge)
                    run.FinishSecondCampaignExcerpt(SecondCampaignStop.CrystalBridge);
                return run;
            }
            run.EnterCatacombs();
            if (Page == StoryPage.CatacombsEntrance) return run;
            run.BeginCrackExploration();
            void Grant(CrackContent item, bool collected)
            {
                if (!collected) return;
                run.cracksVisited |= 1 << (int)item; run.crackItemsCollected |= 1 << (int)item;
            }
            run.whiteKey = Has(Item.WhiteKey);
            run.indigoKey = Has(Item.IndigoKey);
            run.healingPotion = Has(Item.Potion);
            run.emptyFlask = Has(Item.Flask);
            Grant(CrackContent.WhiteKey, run.whiteKey); Grant(CrackContent.IndigoKey, run.indigoKey);
            Grant(CrackContent.HealingPotion, run.healingPotion); Grant(CrackContent.EmptyFlask, run.emptyFlask);
            if (Page == StoryPage.CatacombsCracks) return run;
            if (Page == StoryPage.CatacombsCrack)
            {
                run.activeCrack = Variant; run.cracksVisited |= 1 << run.activeCrack;
                return At(run, Page);
            }
            run.cracksVisited |= (1 << (int)CrackContent.LegionDiary) | (1 << (int)CrackContent.SleepingSnake);
            At(run, StoryPage.CatacombsCollapse);
            if (Page == StoryPage.CatacombsCollapse) return run;
            run.EnterMindMaze();
            if (Page == StoryPage.MindMazeEntrance) return run;
            run.EnterFirstMazeTunnel();
            if (Page == StoryPage.MindMazeAcid) return run;
            run.ContinueMindMaze();
            if (Page == StoryPage.MindMazeGameOver) { run.mazeHealth = 0; return At(run, Page); }
            var location = Page == StoryPage.MindMaze ? Variant : (int)MazeLocation.M;
            var routes = new[] { "", "B", "BC", "BCD", "BCE", "BF", "BFG", "BFGH", "BCDI", "BJ", "BJK", "BJL", "BJLM" };
            foreach (var step in routes[location]) run.TraverseMaze((MazeLocation)(step - 'A'));
            if (Page == StoryPage.MindMaze) return run;
            if (Page is StoryPage.SerpentariumEntrance or StoryPage.SerpentariumBattle or StoryPage.SerpentariumAfter ||
                Has(Item.Venom) && HasPrison || Page == StoryPage.DevourerChoice)
            {
                run.TraverseMaze(MazeLocation.Serpentarium);
                if (Page == StoryPage.SerpentariumEntrance) return run;
                At(run, StoryPage.SerpentariumBattle);
                if (Page == StoryPage.SerpentariumBattle) return run;
                run.serpentDefeated = true; run.serpentScrolls = run.specterScrolls; run.serpentHorns = run.specterHorns;
                if (HasPrison)
                {
                    run.poisonFlask = true; run.emptyFlask = false;
                    Grant(CrackContent.EmptyFlask, true);
                }
                At(run, StoryPage.SerpentariumAfter);
                if (Page == StoryPage.SerpentariumAfter) return run;
                run.LeaveSerpentarium();
            }
            else run.TraverseMaze(MazeLocation.Exit);
            if (Page == StoryPage.SoulsPrisonEntrance) return run;
            run.EnterSoulsPrison();
            if (Has(Item.LateSkill))
            {
                var spellCell = Hero == CombatantId.Mage ? 3 : 2;
                run.indigoKey = false; run.prisonVisited |= 1 << spellCell; run.prisonOpened |= 1 << spellCell;
                run.arcaneLightning = Hero == CombatantId.Mage; run.secretRiposte = !run.arcaneLightning;
            }
            if (Page == StoryPage.SoulsPrison) return run;
            if (Page == StoryPage.SoulsCell && Variant != 4) { run.EnterPrisonCell(Variant); return run; }
            run.EnterPrisonCell(4);
            if (Page == StoryPage.PrisonerIntro) return run;
            run.MeetDevourer();
            if (Page == StoryPage.DevourerIntro) return run;
            run.ConsiderVenom();
            if (Page == StoryPage.DevourerChoice) return run;
            run.ChooseVenom(false);
            if (Page == StoryPage.DevourerLastLine) return run;
            At(run, StoryPage.DevourerBattle);
            if (Page == StoryPage.DevourerBattle) return run;
            run.devourerDefeated = true;
            run.devourerScrolls = run.serpentDefeated ? run.serpentScrolls : run.specterScrolls;
            run.devourerHorns = run.serpentDefeated ? run.serpentHorns : run.specterHorns;
            At(run, StoryPage.DevourerAfter);
            if (Page == StoryPage.DevourerAfter) return run;
            run.ReturnToPrisonAfterDevourer();
            if (Page == StoryPage.SoulsCell) { run.EnterPrisonCell(4); return run; }
            run.LeaveSoulsPrison();
            return BuildTreasure(run, content);
        }

        private StoryRun BuildTreasure(StoryRun run, StoryContent content)
        {
            if (Page == StoryPage.ReunificationEntrance) return run;
            run.EnterTreasureRoom();
            if (Page == StoryPage.TreasureEntrance) return run;
            run.BeginGuardianQuestions();
            if (Page == StoryPage.GuardianQuestions) return run;
            var disposition = Guardian;
            if (disposition == GuardianDisposition.Pragmatic && Page is StoryPage.GuardianBattle or StoryPage.GuardianAfter)
                disposition = GuardianDisposition.Just;
            for (var i = 0; i < run.GuardianQuestionCount; i++) run.AnswerGuardian(disposition);
            if (Page == StoryPage.GuardianJudgment) return run;
            if (disposition == GuardianDisposition.Pragmatic) run.AcceptGuardianPassage();
            else
            {
                run.BeginGuardianBattle();
                if (Page == StoryPage.GuardianBattle) return run;
                run.guardianResolved = run.guardianDefeated = true;
                if (!run.bridgeFell) run.guardianHealth = run.vampireHealth;
                run.guardianScrolls = run.bridgeFell ? run.devourerScrolls : run.vampireScrolls;
                run.guardianHorns = run.bridgeFell ? run.devourerHorns : run.vampireHorns;
                At(run, StoryPage.GuardianAfter);
                if (Page == StoryPage.GuardianAfter) return run;
                run.FinishGuardianDialogue();
            }
            if (Has(Item.Relic) && run.LegendaryAvailable) run.CollectLegendary();
            if (Page == StoryPage.TreasureFinished || AtTower) run.LeaveTreasureRoom();
            if (AtTower) run.EnterTower();
            if (Page == StoryPage.TowerPuzzle) run.BeginTowerPuzzle();
            if (Page == StoryPage.TowerPortal) return At(run, Page);
            if (Page >= StoryPage.PassageIntro)
            {
                At(run, StoryPage.TowerPortal);
                StoryFinale.Enter(run, StoryProofController.FinaleEntryHero(run, content), false);
                run.finaleStage = Page switch
                {
                    StoryPage.PassageIntro => 0,
                    StoryPage.PassageThreat => 1,
                    StoryPage.FinaleBattle => Variant,
                    StoryPage.FinaleIntro or StoryPage.FinaleReward => Variant + 2,
                    StoryPage.FinaleDialogue or StoryPage.FinaleCard => Variant == 0 ? 2 : 6,
                    _ => 2
                };
                var pool = ContentMapper.BuildEncounter(content.goblin).DropPool;
                for (var stage = 2; stage < run.finaleStage; stage++)
                    run.finaleRewards[stage - 2] = StoryFinale.Rewards(run, pool, stage)[0].Id;
                run.finaleWon = (Page is StoryPage.FinaleDialogue or StoryPage.FinaleCard) && Variant == 1;
                return At(run, Page);
            }
            return run;
        }
    }
}
#endif

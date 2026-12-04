#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using IronTournament.Core;
using IronTournament.Presentation;
using UnityEngine;
using UnityEngine.UI;
using Item = IronTournament.Bootstrap.StoryDevelopmentScenario.Item;

namespace IronTournament.Bootstrap
{
    public sealed partial class StoryProofController
    {
        private static readonly string[] DevelopmentTabs = { "Cenas", "Itens", "Estado" };
        private const int AllAreas = -1;
        private const int InterfacePreview = -2;
        private const int IsometricPreview = -3;
        private const int CombatPreview = -4;
        private static readonly (StoryPage Page, string Label)[] InterfaceScenes =
        {
            (StoryPage.Village, "Exploração · Vila Maldita"),
            (StoryPage.GuardianQuestions, "Diálogo · Máscara"),
            (StoryPage.Battle, "Combate · Goblin")
        };
        private static readonly string[] DevCages = { "Restos", "Carta e Amuleto", "Guilhotina", "Chave Rubra", "Pederneira", "Escudo Espelho", "Rajada de Gelo" };
        private static readonly string[] DevCracks = { "Diário", "Chave Alva", "Poção de cura", "Frasco vazio", "Serpente", "Chave Índigo" };
        private static readonly (StoryPage Start, string Label)[] DevelopmentAreas =
        {
            (StoryPage.Intro, "Vila Maldita e Goblin"),
            (StoryPage.ColdForest, "Floresta e cemitério"),
            (StoryPage.Bridge, "Ponte, lago e escadarias"),
            (StoryPage.CatacombsEntrance, "Catacumbas e fendas"),
            (StoryPage.MindMazeEntrance, "Labirinto e Serpentário"),
            (StoryPage.SoulsPrisonEntrance, "Prisão de Almas e Devorador"),
            (StoryPage.Courtyard, "Pátio, antessala e salão"),
            (StoryPage.LibraryEntrance, "Biblioteca Viva e Vampiro"),
            (StoryPage.ReunificationEntrance, "Relíquias e Máscara"),
            (StoryPage.TowerEntrance, "Torre da Perdição"),
            (StoryPage.PassageIntro, "Dimensão Passagem"),
            (StoryPage.DeathDenChapter, "Recanto da Morte")
        };
        private readonly StoryDevelopmentScenario development = new StoryDevelopmentScenario();
        private StoryDevelopmentScenario activeDevelopment;
        private bool developmentRun;
        private int developmentTab, developmentListPage, developmentArea = AllAreas;
        private string developmentError;
        private readonly Dictionary<(IsometricVillageScene.Area, int), IsometricVillageScene.Position> isometricPositions = new();
        private IsometricVillageScene.Area isometricArea;
        private int isometricHouse, isometricVisited, isometricInspected;

        private void ShowDevelopment()
        {
            if (busy) return;
            view.SetAmbience(null);
            view.OpenDevelopment = null;
            inventoryReturn = null;
            if (developmentArea == IsometricPreview)
            {
                ShowIsometricPreview();
                return;
            }
            if (developmentArea == CombatPreview)
            {
                ShowCombatPreview();
                return;
            }
            resizeScreen = ShowDevelopment;
            var sceneLabel = development.SecondCampaign
                ? StoryDevelopmentScenario.SecondAreas.SelectMany(area => area.Scenes)
                    .Single(scene => scene.Page == development.Page && scene.Shadow == development.ShadowStage).Label
                : StoryDevelopmentScenario.Scenes.Single(scene => scene.Page == development.Page).Label;
            var rows = new List<(string Label, Action Select)>();
            if (developmentTab == 0)
            {
                DevelopmentScenes(rows);
            }
            else if (developmentTab == 1) DevelopmentItems(rows);
            else
            {
                rows.Add(("Protagonista · " + DevelopmentHero, () =>
                    development.Hero = development.Hero == CombatantId.Warrior ? CombatantId.Mage : CombatantId.Warrior));
                if (development.Variants > 1)
                    rows.Add(($"Variação · {DevelopmentVariant}", () => development.Variant = (development.Variant + 1) % development.Variants));
                if (development.SecondCampaign)
                    rows.Add(("Histórico da vila · " + new[] { "Reencontro da família", "Charles salvo", "Charles morreu" }[development.VillageHistory],
                        () => development.VillageHistory = (development.VillageHistory + 1) % 3));
                if (development.HasChildOutcome)
                    rows.Add(("Criança · " + (development.InjuredChild ? "Ferida" : "Salva"), () => development.InjuredChild = !development.InjuredChild));
                if (development.Shared)
                    rows.Add(("Rota · " + (development.PrisonRoute ? "Prisão de Almas" : "Biblioteca Viva"), () =>
                        development.PrisonRoute = !development.PrisonRoute));
                if (development.Page >= StoryPage.GuardianJudgment && development.Page <= StoryPage.TreasureFinished || development.AtTower)
                    rows.Add(("Máscara · " + DevelopmentDisposition, () =>
                    {
                        var next = (GuardianDisposition)(((int)development.Guardian + 1) % 3);
                        development.Guardian = next == GuardianDisposition.Pragmatic &&
                            development.Page is StoryPage.GuardianBattle or StoryPage.GuardianAfter ? GuardianDisposition.Just : next;
                    }));
                rows.Add(($"HP inicial de teste · {development.Health}%", () =>
                    development.Health = development.Health == 100 ? 50 : development.Health == 50 ? 25 : 100));
                rows.Add(($"Semente · {development.Seed} · Sortear", () => development.Seed = Environment.TickCount));
            }
            var rowCount = view.InventoryPageSize;
            var pages = Math.Max(1, (rows.Count + rowCount - 1) / rowCount);
            developmentListPage = Mathf.Clamp(developmentListPage, 0, pages - 1);
            var start = developmentListPage * rowCount;
            var visible = rows.Skip(start).Take(rowCount).ToArray();
            var selectedLabel = developmentArea == InterfacePreview
                ? Array.Find(InterfaceScenes, entry => entry.Page == development.Page).Label : sceneLabel;
            var selected = developmentTab == 0 ? Array.FindIndex(visible, row => row.Label == selectedLabel) : -1;
            var detail = developmentError ?? sceneLabel +
                (development.Variants > 1 ? " · " + DevelopmentVariant : "") +
                "\n\n" + (developmentTab == 1
                    ? "Toque para incluir ou remover. A cena acrescenta os itens necessários à progressão."
                    : developmentArea == InterfacePreview && developmentTab == 0
                    ? "Escolha um momento e inicie o teste. Use Configurar teste na cena para trocar de momento."
                    : "Escolha uma cena e ajuste os itens e o estado antes de iniciar. A sessão de teste fica na memória.");
            view.Inventory($"Campanha {(development.SecondCampaign ? 2 : 1)} · {DevelopmentHero} · {sceneLabel}", developmentTab, visible.Select(row => row.Label).ToArray(),
                selected, developmentListPage, pages, detail, tab =>
                {
                    developmentTab = tab;
                    developmentListPage = 0;
                    developmentError = null;
                    ShowDevelopment();
                },
                index => { visible[index].Select(); developmentError = null; ShowDevelopment(); },
                page => { developmentListPage = page; ShowDevelopment(); },
                ExitDevelopment, "DESENVOLVIMENTO", DevelopmentTabs, "Iniciar teste", LaunchDevelopment);
        }

        private void DevelopmentScenes(List<(string Label, Action Select)> rows)
        {
            if (developmentArea == AllAreas)
            {
                rows.Add(($"Campanha {(development.SecondCampaign ? 2 : 1)} · Trocar campanha", () =>
                {
                    development.SecondCampaign = !development.SecondCampaign;
                    SelectDevelopmentScene(StoryPage.Village);
                    developmentListPage = 0;
                }));
                if (development.SecondCampaign)
                {
                    for (var i = 0; i < StoryDevelopmentScenario.SecondAreas.Length; i++)
                    {
                        var area = i;
                        rows.Add((StoryDevelopmentScenario.SecondAreas[area].Label,
                            () => { developmentArea = area; developmentListPage = 0; }));
                    }
                }
                else
                {
                    rows.Add(("Prévia de interface", () =>
                    {
                        developmentArea = InterfacePreview;
                        developmentListPage = 0;
                        SelectDevelopmentScene(StoryPage.Village);
                    }));
                    rows.Add(("Validação de combate", () => developmentArea = CombatPreview));
                    rows.Add(("Vila Maldita isométrica", () =>
                    {
                        developmentArea = IsometricPreview;
                        isometricArea = IsometricVillageScene.Area.Arrival;
                        isometricHouse = isometricVisited = isometricInspected = 0;
                        isometricPositions.Clear();
                    }));
                    for (var i = 0; i < DevelopmentAreas.Length; i++)
                    {
                        var area = i;
                        rows.Add((DevelopmentAreas[area].Label, () => { developmentArea = area; developmentListPage = 0; }));
                    }
                }
                return;
            }

            if (developmentArea == InterfacePreview)
            {
                foreach (var entry in InterfaceScenes)
                    rows.Add((entry.Label, () => SelectDevelopmentScene(entry.Page)));
            }
            rows.Add(("Todas as áreas", () =>
            {
                developmentListPage = developmentArea == InterfacePreview ? 0 : (developmentArea + (development.SecondCampaign ? 1 : 4)) / view.InventoryPageSize;
                developmentArea = AllAreas;
            }));
            if (developmentArea == InterfacePreview) return;
            if (development.SecondCampaign)
            {
                foreach (var entry in StoryDevelopmentScenario.SecondAreas[developmentArea].Scenes)
                    rows.Add((entry.Label, () => SelectDevelopmentScene(entry.Page, entry.Shadow)));
                return;
            }
            var scenes = StoryDevelopmentScenario.Scenes;
            var first = Array.FindIndex(scenes, entry => entry.Page == DevelopmentAreas[developmentArea].Start);
            var last = developmentArea + 1 == DevelopmentAreas.Length ? scenes.Length
                : Array.FindIndex(scenes, entry => entry.Page == DevelopmentAreas[developmentArea + 1].Start);
            foreach (var entry in scenes.Skip(first).Take(last - first))
                rows.Add((entry.Label, () => SelectDevelopmentScene(entry.Page)));
        }

        private void ShowCombatPreview()
        {
            resizeScreen = ShowCombatPreview;
            view.Inventory("", 0, new[] { "Ruínas dos Esquecidos · Mago", "Dimensão Passagem · Guerreiro" },
                -1, 0, 1, developmentError ?? "Selecione um combate para testar a arena, os personagens e as ações.",
                _ => { }, index =>
                {
                    var ruins = index == 0;
                    var preview = new StoryDevelopmentScenario
                    {
                        Page = ruins ? StoryPage.GreaterSpecterBattle : StoryPage.FinaleBattle,
                        Variant = ruins ? 0 : 1,
                        Hero = ruins ? CombatantId.Mage : CombatantId.Warrior
                    };
                    preview.Items[(int)Item.BridgeSkill] = true;
                    preview.Items[(int)Item.Equipment] = ruins;
                    preview.Items[(int)Item.LateSkill] = !ruins;
                    developmentError = null;
                    StartDevelopmentScenario(preview);
                }, _ => { }, () =>
                {
                    developmentArea = AllAreas;
                    developmentListPage = 0;
                    ShowDevelopment();
                }, "VALIDAÇÃO DE COMBATE", Array.Empty<string>());
        }

        private void ShowIsometricPreview()
        {
            resizeScreen = ShowIsometricPreview;
            var arrival = isometricArea == IsometricVillageScene.Area.Arrival;
            var street = isometricArea == IsometricVillageScene.Area.Street;
            var bedroom = isometricArea == IsometricVillageScene.Area.Bedroom;
            var inside = !arrival && !street;
            view.SetAmbience(inside ? null : "WindAmbience");
            var title = arrival ? "Trilha da entrada" : street ? "Rua da vila" : $"Casa {isometricHouse + 1} · {(bedroom ? "Quarto" : "Sala")}";
            view.Draw(null, title, "", notice: "Vila Maldita · Desenvolvimento");
            view.SetExplorationObjective(arrival ? "Siga pela trilha até a vila." : street
                ? "Ande pelo chão e escolha uma das cinco portas."
                : IsometricRoomDescription(bedroom));

            var key = (isometricArea, inside ? isometricHouse : -1);
            if (!isometricPositions.TryGetValue(key, out var position))
            {
                position = new IsometricVillageScene.Position(arrival ? new Vector2Int(-3, -3) : Vector2Int.one);
                isometricPositions.Add(key, position);
            }

            var map = view.SceneArea.gameObject.AddComponent<IsometricVillageScene>();
            var inspected = (isometricInspected & (1 << isometricHouse)) != 0;
            if (arrival)
            {
                view.Choice("Entrar na vila", () => VisitIsometricArea(IsometricVillageScene.Area.Street), 0, 2);
                view.Choice("Voltar", CloseIsometricPreview, 1, 2, StoryButtonStyle.Secondary);
            }
            else if (street)
            {
                string ZoomCaption() => position.Overview ? "Explorar" : "Ver área";
                Text zoomLabel = null;
                var zoom = view.Choice(ZoomCaption(), () =>
                {
                    map.SetOverview(!position.Overview);
                    zoomLabel.text = ZoomCaption();
                }, 0, 2, StoryButtonStyle.Secondary);
                zoom.name = "Zoom da vila";
                zoomLabel = zoom.GetComponentInChildren<Text>();
                view.Choice("Voltar", () => VisitIsometricArea(IsometricVillageScene.Area.Arrival), 1, 2, StoryButtonStyle.Secondary);
            }
            else
            {
                view.Choice(bedroom ? "Voltar à sala" : "Voltar à vila",
                    () => VisitIsometricArea(bedroom ? IsometricVillageScene.Area.Room : IsometricVillageScene.Area.Street),
                    style: StoryButtonStyle.Secondary);
            }

            Canvas.ForceUpdateCanvases();
            map.Initialize(isometricArea, isometricHouse, inspected, development.Hero == CombatantId.Mage, position, view.Portrait);
            if (street)
            {
                for (var i = 0; i < 5; i++)
                {
                    var house = i;
                    var door = IsometricVillageScene.DoorCell(house);
                    map.Bind(door, IsometricVillageScene.DoorMarker(house),
                        view.MapHotspot($"Casa {house + 1}", Vector2.zero, () =>
                        {
                            position.Cell = door;
                            isometricHouse = house;
                            isometricVisited |= 1 << house;
                            VisitIsometricArea(IsometricVillageScene.Area.Room);
                        }, (isometricVisited & (1 << house)) != 0, label: (house + 1).ToString()));
                }
            }
            if (!inside || bedroom) return;
            if (isometricHouse >= 2)
            {
                var room = IsometricVillageScene.BedroomDoor(isometricHouse);
                Bind(room, 26, "Quarto", () => VisitIsometricArea(IsometricVillageScene.Area.Bedroom));
            }
            if (!inspected && isometricHouse is 0 or 1 or 3)
            {
                var cell = isometricHouse == 3 ? new Vector2Int(2, 2) : new Vector2Int(3, 1);
                Bind(cell, isometricHouse == 3 ? 17 : 5, isometricHouse == 3 ? "Caldeirão" : "Alçapão", () =>
                {
                    isometricInspected |= 1 << isometricHouse;
                    ShowIsometricPreview();
                });
            }

            void Bind(Vector2Int cell, float height, string caption, Action activate) =>
                map.Bind(cell, IsometricVillageScene.PointAt(cell, height), view.MapHotspot(caption, Vector2.zero, activate));
        }

        private string IsometricRoomDescription(bool bedroom)
        {
            if (bedroom) return isometricHouse switch
            {
                2 => "A cama e a parede guardam marcas de luta.",
                3 => "Uma lança atravessa a cama junto à parede.",
                _ => "Restaram marcas de resistência junto à cama."
            };
            var inspected = (isometricInspected & (1 << isometricHouse)) != 0;
            return isometricHouse switch
            {
                0 => inspected ? "Sob o assoalho, havia uma espada e uma carta." : "Um sopro frio vem das tábuas sob os destroços.",
                1 => inspected ? "O alçapão guardava um manto chamuscado." : "Ainda há brasas na lareira e sob a mobília caída.",
                2 => "Um rastro atravessa o salão até a porta do quarto.",
                3 => inspected ? "A porção de sopa foi recolhida." : "Ainda resta sopa junto ao caldeirão tombado.",
                _ => "Marcas no chão levam até o quarto ao fundo."
            };
        }

        private void VisitIsometricArea(IsometricVillageScene.Area area)
        {
            isometricArea = area;
            ShowIsometricPreview();
        }

        private void CloseIsometricPreview()
        {
            isometricPositions.Clear();
            developmentArea = AllAreas;
            developmentListPage = 0;
            ShowDevelopment();
        }

        private void SelectDevelopmentScene(StoryPage page, ShadowDepthsStage shadow = ShadowDepthsStage.None)
        {
            development.Page = page;
            development.ShadowStage = shadow;
            development.Variant = 0;
        }

        private string DevelopmentHero => development.Hero == CombatantId.Warrior ? "Guerreiro" : "Mago";

        private string DevelopmentVariant => development.Page switch
        {
            StoryPage.MindMaze => ((MazeLocation)development.Variant).ToString(),
            StoryPage.FinaleBattle or StoryPage.FinaleIntro or StoryPage.FinaleReward =>
                new[] { "Três esqueletos", "Projeção Mortal", "Leão", "Cordeiro", "Águia", "Rei Demônio I", "Rei Demônio II" }
                    [development.Variant + (development.Page == StoryPage.FinaleBattle ? 0 : 2)],
            StoryPage.FinaleDialogue or StoryPage.FinaleCard => development.Variant == 0 ? "Derrota" : "Vitória",
            StoryPage.BridgeFall => development.Variant == 0 ? "Na ponte" : "Sobre o lago",
            StoryPage.Courtyard => development.Variant == 0 ? "Chegada" : development.SecondCampaign ? "Armadura Espectral" : "Cavaleiro",
            StoryPage.AnteroomAfterLibrary => development.Variant == 0 ? "Estátua" : "Portas",
            StoryPage.BridgeCage => DevCages[development.Variant],
            StoryPage.CatacombsCrack => DevCracks[development.Variant],
            StoryPage.House => development.Variant < 5 ? $"Casa {development.Variant + 1}" : $"Quarto {development.Variant - 4}",
            _ => (development.Variant + 1).ToString()
        };

        private string DevelopmentDisposition => development.Guardian switch
        {
            GuardianDisposition.Disciplined => "Disciplinado",
            GuardianDisposition.Pragmatic => "Pragmático",
            _ => "Justo"
        };

        private void DevelopmentItems(List<(string Label, Action Select)> rows)
        {
            void Add(Item item, string name, bool available = true)
            {
                if (!available) return;
                rows.Add((name + (development.Has(item) ? " · Sim" : " · Não"), () =>
                {
                    development.Items[(int)item] = !development.Has(item);
                    if (development.Has(item) && item is Item.Flask or Item.Venom)
                        development.Items[(int)(item == Item.Flask ? Item.Venom : Item.Flask)] = false;
                }));
            }

            var mage = development.Hero == CombatantId.Mage;
            Add(Item.Equipment, mage ? "Manto de Chamas" : "Espada do Caos");
            Add(Item.Food, "Porção de comida", development.Page != StoryPage.Food);
            Add(Item.Crystal, "Cristal do Destino", !development.SecondCampaign && development.Page != StoryPage.Burial &&
                !(development.HasChildOutcome && development.InjuredChild));
            Add(Item.BridgeEquipment, mage ? "Amuleto Ametista" : "Escudo Espelho", development.HasBridge);
            Add(Item.BridgeSkill, mage ? "Rajada de Gelo" : "Guilhotina Proibida", development.HasBridge);
            Add(Item.RedKey, "Chave Rubra", development.HasBridge && !development.HasHall);
            Add(Item.Flint, "Pederneira", development.HasBridge);
            Add(Item.Stake, "Estaca de madeira", development.HasHall);
            var shadowItems = development.ShadowStage >= ShadowDepthsStage.Cavern;
            Add(Item.WhiteKey, "Chave Alva", development.HasCracks || shadowItems);
            Add(Item.IndigoKey, "Chave Índigo", development.HasCracks && !development.Has(Item.LateSkill) || shadowItems);
            Add(Item.Potion, "Poção de cura", development.HasCracks || shadowItems);
            Add(Item.Flask, "Frasco vazio", development.HasCracks && development.Page != StoryPage.DevourerChoice);
            Add(Item.Venom, "Frasco de veneno", development.HasPrison && development.Page != StoryPage.DevourerChoice);
            Add(Item.LateSkill, mage ? "Relâmpago Arcano" : "Riposta Secreta", development.HasPrison || development.HasLibrary);
            Add(Item.Bestiary, "Bestiário", development.HasLibrary && !development.SecondCampaign);
            Add(Item.GoldKey, "Chave Áurea", development.HasLibrary && !development.Shared);
            Add(Item.GreenKey, "Chave Virente", development.HasLibrary && !development.Shared);
            Add(Item.EbonyKey, "Chave Ébano", development.HasLibrary &&
                (development.Shared || development.Page == StoryPage.AnteroomAfterLibrary));
            Add(Item.Relic, mage ? "Grimório do Apocalipse" : "Armadura de Excelsior",
                (development.Page is StoryPage.TreasureExplore or StoryPage.TreasureFinished || development.AtTower) &&
                development.Has(Item.Equipment) && development.Has(Item.BridgeEquipment));
            Add(Item.Scroll, "Pergaminho Misterioso · combate");
            Add(Item.Horn, "Chifre da Irmandade · combate");

            void AddReward(int index, string label, bool available)
            {
                if (!available) return;
                var choices = development.RewardChoices(content, index);
                rows.Add(($"{label} · {choices[development.Rewards[index]].DisplayName}", () =>
                    development.Rewards[index] = (development.Rewards[index] + 1) % choices.Count));
            }

            AddReward(0, development.SecondCampaign ? "Saque da floresta" : "Saque do Goblin", development.Page >= StoryPage.ColdForest ||
                development.Page is StoryPage.Food or StoryPage.Farewell or StoryPage.Exit or StoryPage.Finished);
            AddReward(1, development.SecondCampaign ? "Saque do Amálgama" : "Saque do Esqueleto", development.HasBridge ||
                development.Page is StoryPage.Castle or StoryPage.SkeletonFinished);
            AddReward(2, development.SecondCampaign ? "Saque da Armadura Espectral" : "Saque do Cavaleiro", development.HasHall || development.Page == StoryPage.Anteroom);
            AddReward(3, development.SecondCampaign ? "Saque da Besta Lupina" : "Saque do Lobisomem", development.HasLibrary);
        }

        private void LaunchDevelopment() => StartDevelopmentScenario(development);

        private void StartDevelopmentScenario(StoryDevelopmentScenario settings)
        {
            StoryRun scenario;
            try
            {
                scenario = settings.Build(content);
                scenario.Validate();
                if (!ValidSave(scenario)) throw new InvalidOperationException("Invalid scenario checkpoint.");
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                Debug.LogWarning($"Não foi possível iniciar {settings.Page}: {error}");
                developmentError = "A combinação selecionada não pôde ser iniciada.";
                ShowDevelopment();
                return;
            }

            developmentRun = true;
            activeDevelopment = settings;
            run = scenario;
            battle = null;
            inventoryReturn = null;
            notice = null;
            mazeAcidDamage = 0;
            cryResponse = false;
            melody.Clear();
            selectedNotes = 0;
            krakenEmerging = false;
            atHome = false;
            view.OpenDevelopment = ShowDevelopment;
            Render();
        }

        private void ExitDevelopment()
        {
            developmentRun = false;
            view.OpenDevelopment = null;
            run = null;
            battle = null;
            developmentError = null;
            Home();
        }
    }
}
#endif

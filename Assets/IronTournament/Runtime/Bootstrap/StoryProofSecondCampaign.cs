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
    public sealed partial class StoryProofController
    {
        internal static EncounterConfiguration StoryEncounterFor(StoryContent content, EncounterDefinition definition, CombatantId? opponent)
        {
            var standard = ContentMapper.BuildEncounter(definition, story: true);
            var alternative = opponent switch
            {
                CombatantId.LesserSpecter => content.lesserSpecter,
                CombatantId.BoneAmalgamation => content.boneAmalgamation,
                CombatantId.SpectralArmor => content.spectralArmor,
                CombatantId.LupineBeast => content.lupineBeast,
                _ => null
            };
            return alternative == null ? standard : new EncounterConfiguration(ContentMapper.BuildCombatant(alternative),
                standard.EnemyStatVariancePercent, standard.DropPool.ToArray());
        }

        private string LegionFragmentName(CombatantId source) => source switch
        {
            CombatantId.BoneAmalgamation => content.boneAmalgamation.DisplayName,
            CombatantId.SpectralArmor => content.spectralArmor.DisplayName,
            CombatantId.LupineBeast => content.lupineBeast.DisplayName,
            CombatantId.PrimordialVampire => content.primordialVampire.DisplayName,
            CombatantId.StoneColossus => content.stoneColossus.DisplayName,
            CombatantId.CrystalKraken => content.crystalKraken.DisplayName,
            CombatantId.TreasureGuardian => content.treasureGuardian.DisplayName,
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        };

        private bool RenderSecondCampaign()
        {
            if (run.villageMeeting != VillageMeeting.None)
            {
                RenderVillageMeeting();
                return true;
            }
            if (run.SecondPrisonActive)
            {
                RenderSecondPrison();
                return true;
            }
            if (run.secondCampaignBoundary != SecondCampaignStop.None)
            {
                EndSecondCampaignView();
                return true;
            }

            if (run.shadowDepths != ShadowDepthsStage.None && run.secondPrison != SecondPrisonStage.Departed)
            {
                RenderShadowDepths();
                return true;
            }

            switch (run.page)
            {
                case StoryPage.ReunificationEntrance:
                    if (!run.bridgeFell && run.secondPrison == SecondPrisonStage.Departed)
                    {
                        DrawSecondReunification();
                        return true;
                    }
                    Dialogue("secondReunification", content.reunionChamber, "O caminho reunificado", () =>
                    {
                        if (run.dialogue == content.Dialogue("secondReunification").Length) StartCoroutine(OpenReunificationDoor());
                        else DrawSecondReunification();
                    });
                    return true;
                case StoryPage.Rescue:
                    var offscreenGoblin = run.previousChildSaved && run.dialogue == 0;
                    Dialogue(run.previousChildSaved ? "secondGoblin" : "secondSpecter",
                        offscreenGoblin ? content.forestPath : content.swamp, "Floresta alagada", StartBattle);
                    return true;
                case StoryPage.AfterBattle:
                    SecondFirstVictory();
                    return true;
                case StoryPage.SkeletonEmergence when run.GraveOpponent == CombatantId.BoneAmalgamation:
                    Dialogue("secondAmalgamation", content.skeletonGraveyard, "Clareira dos túmulos", StartSkeletonBattle);
                    return true;
                case StoryPage.Courtyard when run.bridgeThrewIntoCourtyard:
                    Dialogue("secondBridgeCourtyard", run.dialogue == 0 ? content.bridge : content.courtyardEntrance,
                        "Pátio dos Caídos", () => { run.LandInCourtyard(); Save(); Render(); });
                    return true;
                case StoryPage.Courtyard:
                    Dialogue("secondArmor", content.courtyardEntrance, "Pátio dos Caídos", StartKnightBattle);
                    return true;
                case StoryPage.KnightReward when run.dialogue < content.Dialogue("secondArmorAfter").Length:
                    Dialogue("secondArmorAfter", content.spectralArmorArena, "Armadura Espectral", Render);
                    return true;
                case StoryPage.BridgeFall:
                    Dialogue("secondBridgeFall", run.dialogue == 0 ? content.bridge : content.lakeNight, "A queda",
                        () => { run.ReachLake(); view.RevealAfterBlackout(); Save(); Render(); });
                    return true;
                case StoryPage.LakeOfTears:
                    Dialogue("secondLake", run.dialogue == content.Dialogue("secondLake").Length - 1 ? content.ruinsPath : content.lakeMorning, "Lago das Lágrimas",
                        () => { run.ReachWanderersStairs(); Save(); Render(); });
                    return true;
                case StoryPage.WanderersStairs:
                    Dialogue("secondStairs", run.dialogue == 0 ? content.ruinsBones : content.ruinsClearing, "Escadarias dos Vagantes",
                        () => { run.MeetGreaterSpecter(); Save(); Render(); });
                    return true;
                case StoryPage.GreaterSpecterIntro:
                    Dialogue("secondColossus", content.ruinsClearing, "Colosso de Pedra", StartGreaterSpecterBattle);
                    return true;
                case StoryPage.GreaterSpecterAfter:
                    Dialogue("secondColossusAfter", run.dialogue switch
                    {
                        7 => content.ruinsSpiral,
                        8 => content.ruinsSpiralDepths,
                        _ => content.ruinsClearing
                    },
                        "Escadarias dos Vagantes", () => AdvanceShadowDepths(ShadowDepthsStage.Tunnel));
                    return true;
                case StoryPage.Anteroom when !run.courtyardTalked:
                    Dialogue("secondCourtyard", run.dialogue == 0 ? content.courtyardEntrance : content.courtyardStatue, "Pátio dos Caídos",
                        () => { run.courtyardTalked = true; run.dialogue = 0; Save(); Render(); });
                    return true;
                case StoryPage.Anteroom when !run.anteroomTalked:
                    var anteroomId = run.werewolfDefeated ? "secondAnteroomReturn" : "secondAnteroom";
                    var anteroomArt = (run.werewolfDefeated, run.dialogue) switch
                    {
                        (true, 0) => content.courtyardEntrance,
                        (true, 1) or (false, 0) => content.anteroomEntrance,
                        (true, 2) or (false, 1) => content.anteroomInside,
                        _ => content.anteroomStatue
                    };
                    Dialogue(anteroomId, anteroomArt, "Antessala Efêmera",
                        () => { run.anteroomTalked = true; run.dialogue = 0; Save(); Render(); });
                    return true;
                case StoryPage.WerewolfEmergence:
                    Dialogue("secondLupine", content.cauldrons, "Besta Lupina", StartWerewolfBattle);
                    return true;
                case StoryPage.WerewolfReward when run.villageReunited && run.dialogue < content.Dialogue("secondLupineAfter").Length:
                    Dialogue("secondLupineAfter", content.hall, "Besta Lupina", Render);
                    return true;
                case StoryPage.VampireIntro:
                    Dialogue(run.werewolfBurned ? "secondPrimordialAlone" : run.villageReunited ? "secondPrimordialReunited" : "secondPrimordial",
                        content.libraryScenes[1], "Vampiro Primordial", StartVampireBattle);
                    return true;
                case StoryPage.VampireAfter:
                    SecondLibraryVictory();
                    return true;
                case StoryPage.AnteroomAfterLibrary:
                    SecondLibraryReturn();
                    return true;
                default:
                    return false;
            }
        }

        private void StartVillageMeeting(VillageMeeting meeting)
        {
            run.villageMeeting = meeting;
            run.dialogue = 0;
            Save();
            Render();
        }

        private void RenderVillageMeeting()
        {
            var meeting = run.villageMeeting;
            var id = meeting == VillageMeeting.Charles ? "secondCharles" :
                meeting == VillageMeeting.Vampire ? "secondVillageVampire" : "secondReunion";
            Dialogue(id, meeting == VillageMeeting.Charles ? content.houses[3] : content.village, "A Vila Maldita", () =>
            {
                run.villageMeeting = VillageMeeting.None;
                run.dialogue = 0;
                if (meeting == VillageMeeting.Charles)
                {
                    run.villageChildMet = true;
                    if (run.villageVampireMet)
                    {
                        run.LeaveHouse();
                        StartVillageMeeting(VillageMeeting.Reunion);
                        return;
                    }
                }
                else if (meeting == VillageMeeting.Vampire) run.villageVampireMet = true;
                else run.ReuniteVillageFamily();
                Save();
                Render();
                if (meeting == VillageMeeting.Reunion)
                    view.ShowGain("Vampiro recrutado", "Vampiro fortalecido adicionado aos aliados da Legião. Cristal do Destino recebido.");
            });
        }

        private void AddSecondVillageActor()
        {
            if (!run.previousVampireSpared || run.villageReunited) return;
            SecondVillageVampire();
            if (!run.villageVampireMet)
                view.Hotspot("Vampiro", .49f, .35f, () => StartVillageMeeting(VillageMeeting.Vampire), display: "Conversar");
        }

        private void AddSecondHouseActor()
        {
            if (!run.previousChildSaved || run.villageReunited) return;
            SecondHouseChild();
            if (!run.villageChildMet)
                view.Hotspot("Charles", .63f, .26f, () => StartVillageMeeting(VillageMeeting.Charles), display: "Conversar");
            else if (run.villageVampireMet)
                view.Hotspot("Pedir que acompanhe", .63f, .26f, () =>
                {
                    run.LeaveHouse();
                    StartVillageMeeting(VillageMeeting.Reunion);
                }, display: "Pedir que acompanhe");
        }

        private void SecondFirstVictory()
        {
            if (run.previousChildSaved)
            {
                Go(StoryPage.Reward);
                return;
            }
            if (run.foodGiven)
            {
                Dialogue("secondSpecterSoup", run.dialogue < 2 ? content.swamp : content.coffin, "O túmulo de Charles", () =>
                {
                    var collected = run.CollectSpecterCrystal();
                    Go(StoryPage.Reward);
                    if (collected) view.ShowGain("Cristal do Destino", "Recolhido no túmulo de Charles.");
                });
                return;
            }
            var id = run.villageVampireMet ? "secondSpecterAfterMet" : "secondSpecterAfter";
            if (run.dialogue < content.Dialogue(id).Length)
            {
                Dialogue(id, content.swamp, "Espectro Menor", Render);
                return;
            }
            Draw(content.swamp, "Espectro Menor");
            DrawSecondCampaignActors("secondSpecterAfter");
            if (run.food)
            {
                view.Text(Hero.DisplayName, "Não posso fazer muito por você agora, mas…");
                view.Choice("Entregar a sopa", () =>
                {
                    if (!run.OfferSoupToSpecter()) return;
                    run.dialogue = 0;
                    Save();
                    Render();
                }, 0, 2);
            }
            view.Choice("Continuar", () => Go(StoryPage.Reward), run.food ? 1 : 0, run.food ? 2 : 1);
        }

        private void SecondLibraryVictory()
        {
            var foughtWithBeast = (run.AvailableLegionAllies & LegionAlly.Werewolf) != 0;
            var id = run.werewolfBurned || !foughtWithBeast ? "secondPrimordialAfterAlone" :
                run.villageReunited ? "secondPrimordialAfterReunited" : "secondPrimordialAfter";
            if (run.dialogue < content.Dialogue(id).Length)
            {
                Dialogue(id, content.libraryScenes[1], "Vampiro Primordial", Render);
                return;
            }
            if (!run.villageReunited || run.primordialReward != ItemId.None)
            {
                run.FinishVampireDialogue();
                battle = null;
                Save();
                Render();
                return;
            }

            Draw(content.libraryScenes[1], "Escolha um saque");
            var offer = StoryEncounter.PrimordialRewards(run, Encounter);
            for (var i = 0; i < offer.Count; i++)
            {
                var item = offer[i];
                view.RewardChoice(item.DisplayName, DescribeItem(item), () =>
                {
                    StoryEncounter.ChoosePrimordialReward(run, Encounter, item.Id);
                    Save();
                    Render();
                    ShowReward(item);
                }, i, offer.Count);
            }
        }

        private IEnumerator CrossSecondAnteroom(Action open, Color32 portal, bool rewind)
        {
            if (busy) yield break;
            busy = true;
            Draw(content.anteroomOpenedDoor ?? content.anteroom, "Antessala Efêmera");
            DrawAnteroomPortal(portal);
            view.PlaySound("Lock");
            view.Text("Antessala Efêmera", "Você é enviado para um local diferente");
            yield return new WaitForSecondsRealtime(3f);
            if (rewind)
            {
                yield return view.Whiteout();
                open();
                Save();
                busy = false;
                Message("Floresta dos Ossos", "Um clarão consome tudo.\n\nQuando sua visão retorna, você está novamente na Floresta dos Ossos.\n\nO tempo parece ter voltado atrás. Tudo o que aconteceu desde então foi desfeito.", Render);
                yield break;
            }
            open();
            Save();
            busy = false;
            Render();
        }

        private void DrawSecondHallExit()
        {
            var hero = view.Actor(HeroPoses[3], .48f, .36f, .11f);
            view.MoveActor(hero, new Vector2(-.21f, .24f), .95f, endScale: .78f);
            view.Text("Salão Carnal", "A porta se abriu. Você volta pelo salão.");
        }

        private void SecondLibraryReturn()
        {
            if (run.dialogue < content.Dialogue("secondAnteroomAfterLibrary").Length)
            {
                AnteroomDialogue("secondAnteroomAfterLibrary", Render);
                return;
            }
            DrawEbonyOffer();
            var choices = new System.Collections.Generic.List<(string label, Action action)>();
            if (!run.ebonyKey) choices.Add(("Recolher Chave Ébano", () => { run.ebonyKey = true; Save(); Render(); }));
            if (run.goldKey) choices.Add(("Usar Chave Áurea", OpenSecondGoldDoor));
            else choices.Add(("Voltar à Biblioteca Viva", () => Go(StoryPage.Library)));
            if (run.ebonyKey) choices.Add(("Usar Chave Ébano", ConfirmSecondEbony));
            for (var i = 0; i < choices.Count; i++)
                view.Choice(choices[i].label, choices[i].action, i, choices.Count);
        }

        private void OpenSecondGoldDoor() => OpenAnteroom(() =>
        {
            run.ReopenSecondCampaignDoor(SecondCampaignStop.GoldDoor);
            run.OpenTreasureWithGoldKey();
            run.ebonyKey = false;
        }, new Color32(255, 210, 112, 255));

        private void ConfirmSecondEbony()
        {
            resizeScreen = ConfirmSecondEbony;
            DrawEbonyOffer();
            var allies = Enum.GetValues(typeof(LegionAlly)).Cast<LegionAlly>()
                .Where(ally => ally != LegionAlly.None && (run.AvailableLegionAllies & ally) != 0)
                .Select(ally => StoryEncounter.LegionAllyProfile(ally).Name).ToArray();
            view.Text("Chave Ébano", $"Fragmentos: {run.SalvationFragments}\nAliados: {(allies.Length == 0 ? "nenhum" : string.Join(", ", allies))}\nA passagem leva direto ao Rei Demônio e impede a obtenção da Gema da União. Esta rota termina em O Mal Triunfa e não permite voltar.");
            view.Choice("Atravessar com a Ébano", () =>
            {
                OpenAnteroom(() =>
                {
                    run.ReopenSecondCampaignDoor(SecondCampaignStop.EbonyDoor);
                    EnterFinale(true);
                }, new Color32(85, 62, 104, 255));
            }, 0, 2);
            view.Choice("Voltar", () =>
            {
                run.ReopenSecondCampaignDoor(SecondCampaignStop.EbonyDoor);
                Save();
                Render();
            }, 1, 2, StoryButtonStyle.Secondary);
        }

        private void EndSecondCampaignView()
        {
            var (background, title) = run.page switch
            {
                StoryPage.GreaterSpecterAfter => (content.crystalBridge, CemeteryTitle),
                StoryPage.VampireIntro => (content.libraryScenes[2], "Biblioteca Viva"),
                _ => (content.anteroom, "Antessala Efêmera")
            };
            if (run.secondCampaignBoundary == SecondCampaignStop.EbonyDoor)
            {
                ConfirmSecondEbony();
                return;
            }
            Draw(background, title);
            if (run.secondCampaignBoundary == SecondCampaignStop.CrystalBridge)
            {
                view.Actor(HeroPoses[1], .40f, .13f, .21f);
                view.Text(CemeteryTitle, "Um caminho contínuo de cristal emerge da água e forma uma ponte à sua frente.");
                view.Choice("Atravessar a ponte", EnterSecondPrison, 0, 2);
                view.Choice("Menu principal", Home, 1, 2, StoryButtonStyle.Secondary);
            }
            else if (run.secondCampaignBoundary == SecondCampaignStop.GoldDoor)
                view.Choice("Usar Chave Áurea", OpenSecondGoldDoor);
            else
            {
                view.Text("Fim do trecho jogável", "O roteiro desta rota continua em desenvolvimento.");
                view.Choice("Menu principal", Home);
            }
        }

        private const string PrisonTitle = "Prisão de Almas";
        private CombatantState SecondPrisonHero => StoryEncounter.RestoreSecondPrisonHero(run, HeroConfiguration,
            Encounter, SkeletonEncounter, KnightEncounter, WerewolfEncounter);

        private void EnterSecondPrison()
        {
            run.EnterSecondPrison();
            Save();
            Render();
        }

        private void DrawSecondReunification()
        {
            Draw(content.reunionChamber, "O caminho reunificado");
            ReunificationDoor(0);
            DrawReunificationHero();
            var canVisit = !run.bridgeFell && run.secondPrison == SecondPrisonStage.None;
            view.Choice("Entrar na Câmara das Relíquias", () => { run.EnterTreasureRoom(); Save(); Render(); }, 0, canVisit ? 2 : 1);
            if (canVisit) view.Choice("Descer à Prisão de Almas", EnterSecondPrison, 1, 2, StoryButtonStyle.Secondary);
        }

        private void RenderSecondPrison()
        {
            switch (run.secondPrison)
            {
                case SecondPrisonStage.Entrance:
                    if (run.bridgeFell)
                        Dialogue("secondPrisonEntrance", content.prisonScenes[run.dialogue == 0 ? 0 : 1], PrisonTitle,
                            () => { run.ReachSecondPrisonCells(); Save(); Render(); });
                    else { run.ReachSecondPrisonCells(); Save(); Render(); }
                    break;
                case SecondPrisonStage.Battle:
                    if (battle == null)
                    {
                        var id = run.secondPrisonReleased ? "secondDevourerWithPrisoner" :
                            run.previousDevourerPoisoned ? "secondDevourerAcid" : "secondDevourer";
                        Dialogue(id, content.prisonScenes[run.secondPrisonReleased && run.dialogue < 3 ? 3 : 1],
                            PrisonTitle, StartSecondDevourer);
                    }
                    else BattleScreen();
                    break;
                case SecondPrisonStage.Rescue:
                    var rescuedId = run.previousDevourerPoisoned ? "secondPrisonRescueAfterAcid" : "secondPrisonRescue";
                    Dialogue(rescuedId, content.prisonScenes[!run.previousDevourerPoisoned && run.dialogue < 2 ? 10 : 3],
                        PrisonTitle, () =>
                    {
                        StoryEncounter.RecruitPreviousHero(run, SecondPrisonHero);
                        Save();
                        Render();
                        view.ShowGain("Primeiro protagonista recrutado", PreviousHeroSpecial);
                    });
                    break;
                case SecondPrisonStage.Cells:
                    if (run.secondPrisonDevourerDefeated && !run.secondPrisonReleased)
                    {
                        var aftermath = run.previousDevourerPoisoned ? "secondDevourerAfter" : "secondDevourerLocked";
                        if (run.dialogue < content.Dialogue(aftermath).Length)
                        {
                            Dialogue(aftermath, content.prisonScenes[10], PrisonTitle, Render);
                            break;
                        }
                    }
                    DrawSecondPrisonCells();
                    break;
            }
        }

        private void StartSecondDevourer()
        {
            var previous = ContentMapper.BuildCombatant(run.hero == CombatantId.Warrior ? content.mage : content.warrior, story: true);
            battle = StoryEncounter.CreateSecondDevourer(run, SecondPrisonHero, HumanDevourer, previous);
            BattleScreen();
        }

        private string PreviousHeroSpecial => run.hero == CombatantId.Warrior ? "Pergaminho Misterioso" : "Chifre da Irmandade";

        private Sprite PreviousPrisonerArt => run.hero == CombatantId.Warrior ? content.prisonerMage : content.prisonerWarrior;

        private void DrawSecondPrisonCells()
        {
            Draw(content.prisonScenes[10], PrisonTitle);
            PrisonOverviewActors();
            var points = new[] { new Vector2(.11f, .65f), new Vector2(.29f, .73f), new Vector2(.46f, .73f),
                new Vector2(.64f, .73f), new Vector2(.77f, .48f) };
            for (var i = 0; i < points.Length; i++)
            {
                var cell = i;
                if (!run.bridgeFell && cell is not (1 or 4)) continue;
                var skill = cell == 2 && run.hero == CombatantId.Warrior && !run.secretRiposte ||
                    cell == 3 && run.hero == CombatantId.Mage && !run.arcaneLightning;
                view.Hotspot($"Cela {cell + 1}", points[i].x, points[i].y, () => InspectSecondCell(cell),
                    reward: run.crystal && skill && run.secondPrisonIndigoCell == 0 && run.HasShadowCrystal(5), display: "Examinar");
            }
            view.Choice("Seguir pela saída", () =>
            {
                run.DepartSecondPrison();
                Save();
                if (run.secondPrison == SecondPrisonStage.Departed)
                    Passage(content.prisonScenes[11], PrisonTitle, compose: () =>
                    {
                        view.Actor(HeroPoses[3], .50f, .12f, .20f);
                        view.Text(PrisonTitle, "A escadaria sobe em direção ao castelo.");
                    });
                else Render();
            }, 0, 2);
            view.Choice("Menu", Home, 1, 2, StoryButtonStyle.Secondary);
        }

        private void InspectSecondCell(int cell)
        {
            resizeScreen = () => InspectSecondCell(cell);
            var opened = run.secondPrisonIndigoCell == cell + 1;
            var art = cell switch { 1 => content.prisonScenes[3], 2 => content.prisonScenes[5], 3 => content.prisonScenes[6],
                4 => content.prisonScenes[7], _ => content.prisonScenes[3] };
            Draw(art, $"Cela {cell + 1}");
            Action action = null;
            string label = null;
            switch (cell)
            {
                case 0:
                    view.Text("Cela aberta", run.secondPrisonPotion ? "A cela está vazia." : "Um frasco repousa perto das correntes.");
                    if (!run.secondPrisonPotion)
                    {
                        view.Actor(content.finalFlask, .66f, .28f, .11f);
                        label = "Beber poção";
                        action = () =>
                        {
                            var healed = StoryEncounter.UseSecondPrisonPotion(run, SecondPrisonHero);
                            Save();
                            InspectSecondCell(cell);
                            view.ShowGain("Poção de cura", HealingDetail(healed));
                        };
                    }
                    break;
                case 1:
                    view.Text("Cela do protagonista", run.secondPrisonReleased ? "As grades estão abertas." : "Uma figura ferida está deitada além das grades.");
                    if (!run.secondPrisonReleased)
                    {
                        view.Actor(PreviousPrisonerArt, .24f, .29f, .21f);
                        view.SceneOverlay(content.prisonScenes[2], "Grades");
                        if (run.HasSecondPrisonKey)
                        {
                            label = "Usar Chave Alva";
                            action = () => { run.OpenSecondPrisonCell(); Save(); Render(); };
                        }
                    }
                    break;
                case 4:
                    view.Actor(content.letterOpened, .72f, .24f, .07f);
                    view.Text("Cela aberta", "Uma carta repousa sobre os trapos.");
                    label = "Ler carta";
                    action = () => Letter(content.Script.prisonerLetter, () => InspectSecondCell(cell));
                    break;
                default:
                    view.Text("Cela", opened ? "Há um registro junto aos ossos." : "As grades estão fechadas.");
                    if (!opened && run.secondPrisonIndigoCell == 0 && run.HasShadowCrystal(5))
                    {
                        label = "Usar Chave Índigo";
                        action = () => { run.OpenSecondIndigoCell(cell + 1); Save(); InspectSecondCell(cell); };
                    }
                    else if (opened)
                    {
                        var canLearn = cell == 2 ? run.hero == CombatantId.Warrior && !run.secretRiposte
                            : run.hero == CombatantId.Mage && !run.arcaneLightning;
                        var unlearned = cell == 2 ? !run.secretRiposte : !run.arcaneLightning;
                        if (unlearned)
                            view.Actor(cell == 2 ? content.ripostePage : content.lightningScroll, .73f, .25f, .11f);
                        if (canLearn)
                        {
                            label = "Examinar habilidade";
                            action = () => { if (run.LearnSecondPrisonSkill(cell + 1)) { Save(); InspectSecondCell(cell); ShowPrisonSkill(cell == 2); } };
                        }
                    }
                    break;
            }
            if (action != null) view.Choice(label, action, 0, 2);
            view.Choice("Voltar às celas", Render, action == null ? 0 : 1, action == null ? 1 : 2, StoryButtonStyle.Secondary);
        }

        private const string ShadowTitle = "Profundezas Sombrias";
        private const string CemeteryTitle = "Cemitério da Luz";
        private static readonly string[] NoteNames = { "Dó", "Ré", "Mi", "Fá", "Sol", "Lá", "Si" };
        private static readonly int[] CrystalMelody = { (1 << 0) | (1 << 5), 1 << 6, 1 << 5, 1 << 0, 1 << 6, 1 << 5 };
        private static readonly float[] MelodyDurations = { 1f, 1f, 1f / 3f, 1f / 3f, 1f / 3f, 1f };
        private static readonly string[] MelodyFragmentNotes = { "Dó + Lá", "Si", "Lá", "Dó", "Si", "Lá" };
        private readonly List<int> melody = new List<int>(CrystalMelody.Length);
        private int selectedNotes;
        private bool krakenEmerging;
        private Image krakenLeft, krakenRight;
        private CombatantArt KrakenHead => content.Art(CombatantId.CrystalKraken);

        private void AdvanceShadowDepths(ShadowDepthsStage stage)
        {
            run.AdvanceShadowDepths(stage);
            battle = null;
            Save();
            Render();
        }

        private void RenderShadowDepths()
        {
            switch (run.shadowDepths)
            {
                case ShadowDepthsStage.Tunnel:
                    var tunnel = run.dialogue switch
                    {
                        < 4 => content.shadowEntrance,
                        4 => content.shadowTunnel,
                        5 => content.shadowShard,
                        _ => content.shadowCave
                    };
                    Dialogue("secondShadowTunnel", tunnel, ShadowTitle, () => AdvanceShadowDepths(ShadowDepthsStage.Cavern));
                    break;
                case ShadowDepthsStage.Cavern:
                    Draw(content.shadowHex, ShadowTitle);
                    view.Text("A caverna", "Seis cristais cercam a clareira. Há rachaduras ao redor das cavidades.");
                    view.Actor(HeroPoses[1], .49f, .45f, .14f);
                    var crystals = new[] { new Vector2(.48f, .80f), new Vector2(.83f, .68f), new Vector2(.85f, .44f),
                        new Vector2(.48f, .24f), new Vector2(.16f, .43f), new Vector2(.15f, .69f) };
                    for (var i = 0; i < crystals.Length; i++)
                    {
                        var slot = i;
                        view.Hotspot($"Cristal {i + 1}", crystals[i].x - .055f, crystals[i].y - .04f, () => InspectShadowCrystal(slot),
                            visited: run.HasShadowCrystal(i), reward: !run.HasShadowCrystal(i) && i is 2 or 5,
                            danger: i == 4, display: (i + 1).ToString());
                    }
                    view.Choice("Menu", Home, style: StoryButtonStyle.Secondary);
                    break;
                case ShadowDepthsStage.Collapse:
                    Draw(content.shadowCollapse, ShadowTitle);
                    var falling = view.Actor(Pose(HeroArt?.falling, 0, HeroPoses[1]), .49f, .54f, .14f);
                    view.MoveActor(falling, new Vector2(.03f, -.16f), .65f, falling: true, hideAtEnd: true, endScale: .40f);
                    view.Text("O desabamento", "O chão treme. Pedregulhos caem do teto e o piso se abre sob seus pés.");
                    view.Choice("Continuar", () => AdvanceShadowDepths(ShadowDepthsStage.Cemetery));
                    break;
                case ShadowDepthsStage.Cemetery:
                    Dialogue("secondCemetery", run.dialogue < 5 ? content.crystalDark : content.crystalBright, CemeteryTitle, () =>
                    {
                        melody.Clear();
                        selectedNotes = 0;
                        AdvanceShadowDepths(ShadowDepthsStage.Melody);
                    });
                    break;
                case ShadowDepthsStage.Melody:
                    DrawCrystalMelody();
                    break;
                case ShadowDepthsStage.KrakenIntro:
                    Dialogue("secondKraken", content.crystalWater, CemeteryTitle, StartKrakenBattle);
                    break;
                case ShadowDepthsStage.KrakenBattle:
                    if (battle == null || battle.State.Opponent.Id != CombatantId.CrystalKraken) StartKrakenBattle();
                    else BattleScreen();
                    break;
                default:
                    throw new InvalidOperationException("Invalid Shadow Depths scene.");
            }
        }

        private void InspectShadowCrystal(int slot)
        {
            resizeScreen = () => InspectShadowCrystal(slot);
            var (name, description, sprite) = slot switch
            {
                0 => ("Fragmento 2 da Melodia Anciã", "Um fragmento de pergaminho está preso ao cristal.", content.melodyFragments[1]),
                1 => ("Fragmento 3 da Melodia Anciã", "Um fragmento de pergaminho está preso ao cristal.", content.melodyFragments[2]),
                2 => ("Chave Alva", "Uma chave branca repousa junto ao cristal.", content.crackItems[1]),
                3 => ("Diário do Rei", "Uma página está presa na cavidade.", content.crackItems[0]),
                4 => ("Sino de bronze", "Um sino de bronze está encaixado na cavidade.", content.bronzeBell),
                _ => ("Chave Índigo", "Uma chave índigo repousa junto ao cristal.", content.crackItems[5])
            };
            var collected = run.HasShadowCrystal(slot);
            Draw(content.shadowCrystalCloseUp ?? content.shadowHex, $"Cristal {slot + 1}");
            if (!collected) DrawSceneItem(sprite, name, .50f, .39f, .19f);
            view.Text(name, collected ? "Você já recolheu este item." : description);
            var count = !collected ? 2 : 1;
            if (count == 2)
            {
                if (slot == 3) view.Choice("Ler diário", () => Letter(content.Script.kingDiary, () => InspectShadowCrystal(slot)), 0, 2);
                else view.Choice("Recolher " + name, () =>
                {
                    run.CollectShadowCrystal(slot);
                    Save();
                    Render();
                    if (slot == 4)
                    {
                        view.PlaySound("StoneTurn");
                        view.ShakeScene();
                    }
                }, 0, 2);
            }
            view.Choice("Voltar aos cristais", Render, count - 1, count, StoryButtonStyle.Secondary);
        }

        private void DrawCrystalMelody()
        {
            Draw(content.crystalBright, CemeteryTitle);
            view.Actor(HeroPoses[1], .40f, .46f, .13f);
            var points = new[] { new Vector2(.12f, .49f), new Vector2(.22f, .64f), new Vector2(.39f, .70f),
                new Vector2(.58f, .70f), new Vector2(.76f, .64f), new Vector2(.86f, .49f), new Vector2(.53f, .25f) };
            for (var i = 0; i < points.Length; i++)
            {
                var note = i;
                var bit = 1 << i;
                var point = points[i];
                var selected = (selectedNotes & bit) != 0;
                view.Actor(content.crystalNotes[i], point.x, point.y, .19f);
                var button = view.Button(view.SceneArea, (selected ? "✓ " : "") + NoteNames[i],
                    point.x - .069f, point.y - .055f, .138f, .10f, () =>
                    {
                        if (!selected && selectedNotes != 0 && (selectedNotes & (selectedNotes - 1)) != 0) return;
                        selectedNotes ^= bit;
                        view.PlayCrystalNote(note);
                        Render();
                    }, style: selected ? StoryButtonStyle.Primary : StoryButtonStyle.Secondary, sound: null);
                if (view.Portrait)
                {
                    var bounds = (RectTransform)button.transform;
                    bounds.anchorMin = bounds.anchorMax = new Vector2(point.x, point.y - .005f);
                    bounds.sizeDelta = new Vector2(44f, 44f);
                    bounds.anchoredPosition = Vector2.zero;
                }
                button.interactable = melody.Count < CrystalMelody.Length;
            }
            var entered = melody.Concat(Enumerable.Repeat(0, CrystalMelody.Length - melody.Count));
            var score = string.Join(" · ", entered.Select(notes => notes == 0 ? "—" :
                string.Join("+", NoteNames.Where((_, note) => (notes & (1 << note)) != 0))));
            view.Text("Sequência", score + "\nSelecione uma ou duas notas por posição.");
            view.Choice("Adicionar", () => { melody.Add(selectedNotes); selectedNotes = 0; Render(); }, 0, 4)
                .interactable = selectedNotes != 0 && melody.Count < CrystalMelody.Length;
            view.Choice("Apagar última", () => { melody.RemoveAt(melody.Count - 1); Render(); }, 1, 4, StoryButtonStyle.Secondary)
                .interactable = melody.Count != 0;
            view.Choice("Reproduzir", () => StartCoroutine(PlayCrystalMelody(melody.ToArray(), check: true)), 2, 4)
                .interactable = melody.Count == CrystalMelody.Length;
            view.Choice("Ouvir a melodia", () => StartCoroutine(PlayCrystalMelody(CrystalMelody, check: false)), 3, 4, StoryButtonStyle.Secondary)
                .interactable = Enumerable.Range(1, 6).All(run.HasMelodyFragment);
        }

        private IEnumerator PlayCrystalMelody(int[] notes, bool check, bool echo = false)
        {
            busy = true;
            foreach (var button in view.GetComponentsInChildren<Button>()) button.interactable = false;
            for (var i = 0; i < notes.Length; i++)
            {
                for (var note = 0; note < NoteNames.Length; note++)
                    if ((notes[i] & (1 << note)) != 0) view.PlayCrystalNote(note);
                if (check && notes[i] != CrystalMelody[i])
                {
                    view.Text($"Posição {i + 1}", "Os cristais estremecem e a melodia se interrompe.");
                    view.ShakeScene();
                    yield return new WaitForSecondsRealtime(.65f);
                    melody.RemoveRange(i, melody.Count - i);
                    selectedNotes = 0;
                    busy = false;
                    Render();
                    yield break;
                }
                yield return new WaitForSecondsRealtime(MelodyDurations[i]);
            }

            if (check)
            {
                Draw(content.crystalResonance, CemeteryTitle);
                view.Text("A melodia reverbera", "O chão se ilumina. Das águas se ergue uma criatura de cristais esverdeados.");
                yield return PlayCrystalMelody(CrystalMelody, check: false, echo: true);
                busy = false;
                krakenEmerging = true;
                AdvanceShadowDepths(ShadowDepthsStage.KrakenIntro);
            }
            else if (!echo)
            {
                busy = false;
                Render();
            }
        }

        private void StartKrakenBattle()
        {
            if (run.shadowDepths == ShadowDepthsStage.KrakenIntro)
                run.AdvanceShadowDepths(ShadowDepthsStage.KrakenBattle);
            battle = StoryEncounter.CreateCrystalKraken(run, HeroConfiguration, Encounter, SkeletonEncounter,
                ContentMapper.BuildCombatant(content.crystalKraken));
            Save();
            BattleScreen();
        }

        private Image DrawKraken(bool weakened = false)
        {
            var tentacles = content.krakenTentacles.combat;
            var poses = weakened ? content.krakenWeakened : null;
            krakenLeft = view.Actor(poses?[1] ?? tentacles[0], .23f, .47f, .22f);
            var head = view.Actor(poses?[0] ?? KrakenHead.combat[1], .52f, .38f, .34f);
            krakenRight = view.Actor(poses?[2] ?? tentacles[1], .82f, .32f, .27f);
            krakenLeft.name = "KrakenLeft";
            head.name = "KrakenHead";
            krakenRight.name = "KrakenRight";
            return head;
        }

        private void AnimateKrakenWater(Image head, bool emerging)
        {
            const float duration = .55f;
            void Animate(Image part, Sprite waterPose, float x, float y)
            {
                var aboveWater = part.sprite;
                var offset = Vector2.up * .21f;
                view.SetActorPose(part, waterPose);
                view.Effect("water-splash", x, y, .23f);
                if (emerging)
                {
                    var rect = part.rectTransform;
                    rect.anchorMin -= offset;
                    rect.anchorMax -= offset;
                    view.MoveActor(part, offset, duration, onArrival: () => view.SetActorPose(part, aboveWater));
                }
                else view.MoveActor(part, -offset, duration, hideAtEnd: true);
            }

            Animate(krakenLeft, content.krakenTentacles.down[0], .23f, .47f);
            Animate(head, KrakenHead.down[1], .52f, .38f);
            Animate(krakenRight, content.krakenTentacles.down[1], .82f, .32f);
        }

        private Sprite SecondBattlePortrait(CombatantId opponent) => opponent switch
        {
            CombatantId.LesserSpecter => content.lesserSpecter.Portrait,
            CombatantId.BoneAmalgamation => content.boneAmalgamation.Portrait,
            CombatantId.SpectralArmor => content.spectralArmor.Portrait,
            CombatantId.StoneColossus => content.stoneColossus.Portrait,
            CombatantId.LupineBeast => content.lupineBeast.Portrait,
            CombatantId.PrimordialVampire => content.primordialVampire.Portrait,
            CombatantId.CrystalKraken => content.crystalKraken.Portrait,
            _ => null
        };

        private Sprite SecondBattleArena(CombatantId opponent) => opponent switch
        {
            CombatantId.CrystalKraken => content.crystalWater,
            CombatantId.Goblin => content.secondGoblinArena,
            CombatantId.Skeleton => content.secondSkeletonArena,
            CombatantId.LesserSpecter => content.lesserSpecterArena,
            CombatantId.BoneAmalgamation => content.boneAmalgamationArena,
            CombatantId.SpectralArmor => content.spectralArmorArena,
            CombatantId.StoneColossus => content.stoneColossusArena,
            CombatantId.LupineBeast => content.lupineBeastArena,
            CombatantId.PrimordialVampire => content.primordialVampireArena,
            CombatantId.HumanDevourer => run.previousDevourerPoisoned ? content.devourerVenomCombat : content.devourerCombat,
            CombatantId.TreasureGuardian => content.guardianCombat,
            CombatantId.PassageSkeletonFront => content.passageSkeletonsCombat,
            CombatantId.Necromancer => content.necromancerCombat ?? content.passageArena,
            CombatantId.DemonKing => content.kingCombat,
            CombatantId.DemonKingFinal => content.kingFinalCombat,
            CombatantId.LionStatue or CombatantId.LambStatue or CombatantId.EagleStatue => content.statuesCombat,
            _ => throw new ArgumentOutOfRangeException(nameof(opponent))
        };

        private (Image hero, Image opponent) SecondBattleActors(CombatantId id, Sprite hero, Sprite opponent)
        {
            if (id == CombatantId.CrystalKraken)
                return (view.Actor(hero, .35f, .19f, ApparentHeight(.24f, hero, run.hero, 4f)),
                    DrawKraken(battle.State.Opponent.CurrentHealth == Battle.KrakenHealthFloor));
            if (id is CombatantId.HumanDevourer or CombatantId.TreasureGuardian)
                return EncounterFraming(id, hero, opponent);
            var (heroX, heroY, heroHeight, enemyX, enemyY, enemyHeight) = id switch
            {
                CombatantId.Goblin => (.28f, .24f, .28f, .67f, .45f, .15f),
                CombatantId.LesserSpecter => (.28f, .25f, .28f, .67f, .49f, .17f),
                CombatantId.Skeleton => (.30f, .24f, .28f, .67f, .45f, .25f),
                CombatantId.BoneAmalgamation => (.29f, .25f, .28f, .66f, .42f, .33f),
                CombatantId.SpectralArmor => (.30f, .24f, .27f, .68f, .40f, .32f),
                CombatantId.StoneColossus => (.27f, .23f, .21f, .67f, .39f, .56f),
                CombatantId.LupineBeast => (.24f, .29f, .25f, .68f, .43f, .37f),
                CombatantId.PrimordialVampire => (.23f, .27f, .26f, .69f, .42f, .36f),
                    _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
            return (view.Actor(hero, heroX, heroY, ApparentHeight(heroHeight, hero, run.hero, 4f)),
                view.Actor(opponent, enemyX, enemyY, enemyHeight));
        }

        private void DrawBattleAlly(CombatantState ally)
        {
            var art = EnemyArt(ally.Id);
            var lupine = ally.Id == CombatantId.LupineBeast;
            var (x, y, height) = lupine ? (.48f, .20f, .28f) : (.43f, .20f, .23f);
            var fallback = ally.Id == CombatantId.Warrior ? content.warrior.Portrait : content.mage.Portrait;
            allyImage = view.Actor(Pose(ally.IsDefeated ? art?.down : art?.combat, 0, fallback), x, y,
                ally.IsDefeated ? height * .68f : height);
        }

        private void SecondVillageVampire() =>
            view.Actor(EnemyArt(CombatantId.Vampire).idle[5], .55f, .39f, .15f);

        private void SecondHouseChild() => view.Actor(content.childSaved, .67f, .29f, .09f);

        private void SecondForestActors(bool specter, bool defeated)
        {
            view.Actor(HeroPoses[3], .34f, .20f, ApparentHeight(.22f, HeroPoses[3], run.hero, 4f));
            if (!specter)
            {
                view.Actor(content.goblinDead, .69f, .35f, .095f);
                var goblin = EnemyArt(CombatantId.Goblin);
                var sprite = defeated ? goblin.down[1] : run.dialogue == 1 ? goblin.idle[0] : goblin.idle[5];
                var actor = view.Actor(sprite, .63f, defeated ? .27f : .42f, defeated ? .09f : .115f);
                if (!defeated && run.dialogue == 1)
                    view.MoveActor(actor, Vector2.zero, .45f, onArrival: () => view.SetActorPose(actor, goblin.idle[5]));
                return;
            }

            var line = run.dialogue;
            if (!defeated && line == 0) return;
            var ghost = EnemyArt(CombatantId.LesserSpecter);
            var emerging = !defeated && line == 1;
            var attacking = !defeated && line == content.Dialogue("secondSpecter").Length - 1;
            var spirit = view.Actor(attacking ? ghost.attack[1] : ghost.idle[5], .70f, emerging ? .34f : .45f, .115f);
            if (emerging)
            {
                view.ShakeScene();
                view.MoveActor(spirit, new Vector2(0, .11f), .72f);
            }
            if (attacking) StartCoroutine(view.Lunge(spirit, new Vector2(-24, -6), .4f));
        }

        private void DrawSecondCampaignActors(string id)
        {
            var line = run.dialogue;
            if (id == "secondBridgeFall")
            {
                BridgeFallActors(EnemyArt(CombatantId.SpectralArmor).attack[1]);
                return;
            }
            if (id == "secondBridgeCourtyard")
            {
                var armor = EnemyArt(CombatantId.SpectralArmor);
                if (line == 0) BridgeFallActors(armor.attack[1], towardCourtyard: true);
                else
                {
                    var fallingHero = view.Actor(Pose(HeroArt?.falling, 0, HeroPoses[1]), .48f, .42f, .13f);
                    view.MoveActor(fallingHero, new Vector2(-.08f, -.25f), .45f, falling: true,
                        onArrival: () => view.SetActorPose(fallingHero, Pose(HeroArt?.down, 2, HeroPoses[1])));
                    var pursuer = view.Actor(armor.combat[1], .63f, .58f, .085f);
                    view.MoveActor(pursuer, new Vector2(-.02f, -.20f), .65f, endScale: 1.65f);
                }
                return;
            }
            if (id == "secondArmorAfter")
            {
                SpectralArmorRemains(EnemyArt(CombatantId.SpectralArmor).down[1]);
                if (line == 2)
                {
                    var spirit = view.Actor(content.wanderingGhost, .68f, .40f, .13f);
                    view.MoveActor(spirit, new Vector2(.02f, .44f), 1.3f, hideAtEnd: true, endScale: .6f);
                }
                return;
            }

            switch (id)
            {
                case "secondGoblin":
                    if (line == 0) view.Actor(HeroPoses[1], .49f, .07f, .27f);
                    else SecondForestActors(specter: false, defeated: false);
                    return;
                case "secondSpecter":
                case "secondSpecterAfter":
                case "secondSpecterAfterMet":
                    SecondForestActors(specter: true, defeated: id != "secondSpecter");
                    return;
                case "secondSpecterSoup":
                    if (line < 2)
                    {
                        SecondForestActors(specter: true, defeated: true);
                        view.Actor(content.foodPortion, .64f, .31f, .055f);
                    }
                    else
                    {
                        DrawCoffinRemains();
                        view.Actor(content.destinyCrystal, .51f, .34f, .13f);
                    }
                    return;
            }
            var leavingLake = id == "secondLake" && line == content.Dialogue(id).Length - 1;
            var openingPrisonerCell = id == "secondDevourerWithPrisoner" && line < 3;
            var besideDevourerRemains = id == "secondPrisonRescue" && line < 2;
            if (!openingPrisonerCell && id.StartsWith("secondDevourer", StringComparison.Ordinal) || besideDevourerRemains)
            {
                PrisonOverviewActors();
                var art = EnemyArt(CombatantId.HumanDevourer);
                var fallen = besideDevourerRemains || id is "secondDevourerAfter" or "secondDevourerLocked";
                if (id != "secondDevourerLocked" || line < 3)
                {
                    if (!fallen && run.previousDevourerPoisoned)
                        view.Actor(content.devourerVenomCombat, .66f, .55f, .22f);
                    else ViewDevourer(fallen ? art.down : art.combat, new Vector2(.66f, .55f), fallen ? .15f : .22f);
                }
                if (id == "secondDevourerWithPrisoner")
                    view.Actor(PreviousPrisonerArt, .41f, .37f, .12f);
                if (id == "secondDevourerLocked" && line >= 3)
                    view.Actor(PreviousPrisonerArt, .75f, .70f, .075f);
                return;
            }
            if (id == "secondPrisonEntrance" && line > 0)
            {
                PrisonOverviewActors();
                var ghost = view.Actor(content.wanderingGhost, .53f, .36f, .085f);
                view.MoveActor(ghost, new Vector2(.06f, .26f), 1.3f, hideAtEnd: true, endScale: .62f);
                return;
            }
            var prone = id == "secondLake" && line == 0 || id == "secondCemetery" && line < 2;
            var (x, y, height) = id switch
            {
                "secondVillageVampire" or "secondReunion" => (.38f, .25f, .18f),
                "secondCharles" => (.32f, .24f, .19f),
                "secondAmalgamation" => (.35f, .16f, .20f),
                "secondArmor" or "secondCourtyard" => (.36f, .17f, .18f),
                "secondLake" when leavingLake => (.63f, .27f, .14f),
                "secondLake" => (.26f, .13f, prone ? .10f : .17f),
                "secondStairs" when line == 0 => (.43f, .21f, .14f),
                "secondStairs" or "secondColossus" => (.37f, .29f, .17f),
                "secondColossusAfter" when line == 8 => (.82f, .49f, .10f),
                "secondColossusAfter" => (.37f, .29f, .17f),
                "secondAnteroomReturn" when line == 0 => (.50f, .17f, .17f),
                "secondAnteroom" when line < 2 => (.50f, .17f + .04f * line, .19f),
                "secondAnteroomReturn" when line < 3 => (.50f, .17f + .04f * (line - 1), .19f),
                "secondAnteroom" or "secondAnteroomReturn" or "secondAnteroomAfterLibrary" => (.38f, .23f, .21f),
                "secondHallIntro" or "secondLupine" or "secondLupineAfter" => (.39f, .15f, .21f),
                "libraryEntrance" or "libraryExit" when line == 0 => (.49f, .13f, .22f),
                "libraryEntrance" or "secondPrimordial" or "secondPrimordialReunited" or "secondPrimordialAlone"
                    or "secondPrimordialAfter" or "secondPrimordialAfterReunited" or "secondPrimordialAfterAlone" => (.30f, .20f, .16f),
                "secondPrisonEntrance" => (.50f, .16f, .19f),
                "secondDevourerWithPrisoner" or "secondPrisonRescue" or "secondPrisonRescueAfterAcid" => (.47f, .14f, .25f),
                "secondShadowTunnel" when line == 5 => (.46f, .21f, .15f),
                "secondShadowTunnel" when line == 6 => (.43f, .25f, .13f),
                "secondShadowTunnel" => (.50f, .21f, .16f),
                "secondCemetery" => (.35f, .37f, prone ? .10f : .16f),
                "secondKraken" => (.35f, .19f, .24f),
                _ => (.27f, .17f, .20f)
            };
            var hero = prone ? Pose(HeroArt?.down, 2, HeroPoses[1]) : HeroPoses[1];
            var heroActor = view.Actor(hero, x, y, prone ? height : ApparentHeight(height, hero, run.hero, 4f));

            switch (id)
            {
                case "secondDevourerWithPrisoner":
                case "secondPrisonRescue":
                case "secondPrisonRescueAfterAcid":
                    view.Actor(PreviousPrisonerArt, .24f, .29f, .21f);
                    if ((id == "secondPrisonRescue" && line == 7) || (id == "secondPrisonRescueAfterAcid" && line == 3))
                        DrawSceneItem(run.hero == CombatantId.Warrior ? content.mysteriousScroll : content.brotherhoodHorn,
                            PreviousHeroSpecial, .37f, .30f, .105f);
                    break;
                case "secondAnteroom" when line >= 2:
                case "secondAnteroomReturn" when line >= 3:
                case "secondAnteroomAfterLibrary":
                    if (line < content.Dialogue(id).Length - 1)
                        view.Effect("violet-glow", .654f, .714f, .05f, loop: true);
                    if (id == "secondAnteroomAfterLibrary" && line >= 9 && !run.ebonyKey)
                        view.Actor(content.ebonyKeyArt, .623f, .648f, .065f);
                    break;
                case "secondHallIntro" when line == 0:
                    view.Actor(content.hallRemains, .24f, .23f, .14f);
                    view.Actor(content.hallChainedRemains, .61f, .55f, .22f);
                    break;
                case "libraryExit":
                    view.MoveActor(heroActor, new Vector2(.01f, .31f), .85f, endScale: .44f);
                    break;
                case "secondCourtyard":
                    if (line > 0 && line < content.Dialogue(id).Length - 1) view.StatueGlow(.71f, .60f);
                    break;
                case "secondLake" when line > 0 && !leavingLake:
                    view.Actor(content.lakeLady, .55f, .47f, .105f);
                    break;
                case "secondStairs" when line is 1 or 2:
                    view.Actor(content.lakeLady, .52f, .45f, .105f);
                    break;
                case "secondColossusAfter":
                    if (line < 7)
                    {
                        view.Actor(EnemyArt(CombatantId.StoneColossus).down[1], .69f, .40f, .25f);
                        view.Actor(content.lakeLady, .51f, .44f, .105f);
                    }
                    if (line == 4)
                        view.Actor(content.melodyFragments[0], .44f, .38f, .065f);
                    if (line == 7) view.ShakeScene();
                    if (line == 8) view.MoveActor(heroActor, new Vector2(-.21f, -.22f), .95f, endScale: .68f);
                    break;
                case "secondVillageVampire":
                    SecondVillageVampire();
                    break;
                case "secondCharles":
                    SecondHouseChild();
                    if (!run.foodCollected) view.Actor(content.foodPortion, .48f, .28f, .07f);
                    break;
                case "secondReunion":
                    if (line == 5) view.Actor(content.villageEmbrace, .55f, .385f, .16f);
                    else
                    {
                        SecondVillageVampire();
                        var child = view.Actor(content.childSaved, line < 5 ? .47f : .62f, line < 5 ? .31f : .38f, .085f);
                        if (line == 4) view.MoveActor(child, new Vector2(.07f, .065f), .65f);
                    }
                    if (line == content.Dialogue(id).Length - 1)
                        view.Actor(content.destinyCrystal, .485f, .44f, .052f);
                    break;
                case "secondKraken":
                    var krakenHead = DrawKraken();
                    if (krakenEmerging)
                    {
                        krakenEmerging = false;
                        AnimateKrakenWater(krakenHead, emerging: true);
                    }
                    break;
                case "secondAmalgamation":
                    var amalgamation = view.Actor(EnemyArt(CombatantId.BoneAmalgamation).combat[1], .63f, .28f, .17f);
                    var bones = content.graveObjects[(int)GraveContent.Cat];
                    var skull = view.SpriteSection(bones, new Rect(.1f, .67f, .4f, .30f), new Rect(.22f, .57f, .06f, .065f));
                    var ribs = view.SpriteSection(bones, new Rect(.47f, .62f, .48f, .34f), new Rect(.79f, .28f, .07f, .075f));
                    view.ShakeScene();
                    view.MoveActor(skull, new Vector2(.36f, -.12f), .55f, hideAtEnd: true);
                    view.MoveActor(ribs, new Vector2(-.21f, .16f), .55f, hideAtEnd: true);
                    view.MoveActor(amalgamation, new Vector2(0, .07f), .62f, endScale: 1.5f);
                    break;
                case "secondArmor":
                    SecondSceneEnemy(CombatantId.SpectralArmor, .66f, .26f, .28f);
                    if (line == 1) view.PlaySound("WindAmbience");
                    break;
                case "secondStairs" when line == 3:
                    AssembleStoneColossus();
                    break;
                case "secondColossus":
                    SecondSceneEnemy(CombatantId.StoneColossus, .66f, .42f, .47f);
                    break;
                case "secondLupine":
                    var beast = EnemyArt(CombatantId.LupineBeast);
                    if (line == 0)
                    {
                        var landing = view.Actor(beast.attack[1], .41f, .62f, .29f);
                        view.MoveActor(heroActor, new Vector2(-.14f, -.03f), .36f);
                        view.MoveActor(landing, new Vector2(.13f, -.36f), .42f,
                            onArrival: () => { view.SetActorPose(landing, beast.combat[1]); view.ShakeScene(); });
                    }
                    else SecondSceneEnemy(CombatantId.LupineBeast, .54f, .26f, .29f);
                    break;
                case "secondLupineAfter":
                    view.Actor(EnemyArt(CombatantId.LupineBeast).down[1], .64f, .24f, .16f);
                    var vampire = view.Actor(EnemyArt(CombatantId.Vampire).idle[0], .54f, .29f, .19f);
                    if (line == 3) view.Actor(content.legionFragment, .49f, .37f, .07f);
                    if (line == 4) view.MoveActor(vampire, new Vector2(.22f, .40f), .8f, hideAtEnd: true, endScale: .5f);
                    break;
                case "secondPrimordialReunited":
                    if (line <= 5)
                    {
                        var friend = view.Actor(EnemyArt(CombatantId.Vampire).idle[0], .47f, .25f, .17f);
                        if (line == 2) view.Actor(content.libraryScenes[8], .40f, .33f, .075f);
                        if (line == 5)
                        {
                            var attacker = view.Actor(EnemyArt(CombatantId.PrimordialVampire).attack[1], .76f, .50f, .25f);
                            view.MoveActor(attacker, new Vector2(-.20f, -.19f), .35f);
                            view.MoveActor(friend, new Vector2(-.27f, .10f), .42f, hideAtEnd: true);
                        }
                    }
                    if (line > 5) SecondSceneEnemy(CombatantId.PrimordialVampire, .74f, .31f, .24f);
                    break;
                case "secondPrimordialAlone":
                    SecondSceneEnemy(CombatantId.PrimordialVampire, .69f, .40f, .29f);
                    break;
                case "secondPrimordial":
                    var ally = view.Actor(EnemyArt(CombatantId.LupineBeast).idle[0], .48f, .21f, .22f);
                    if (line == 0)
                    {
                        view.Actor(content.libraryScenes[8], .57f, .49f, .075f);
                        view.MoveActor(ally, new Vector2(-.08f, -.02f), .40f);
                    }
                    if (line == 7) view.MoveActor(ally, new Vector2(-.07f, -.04f), .32f);
                    if (line >= 7) SecondSceneEnemy(CombatantId.PrimordialVampire, .74f, .31f, .24f);
                    break;
                case "secondPrimordialAfterAlone":
                case "secondPrimordialAfter":
                case "secondPrimordialAfterReunited":
                    view.Actor(EnemyArt(CombatantId.PrimordialVampire).down[1], .74f, .26f, .14f);
                    if (id != "secondPrimordialAfterAlone")
                    {
                        var survivor = view.Actor(EnemyArt(CombatantId.LupineBeast).idle[0], .48f, .21f, .22f);
                        if (id == "secondPrimordialAfterReunited" && line == 2)
                            view.MoveActor(survivor, new Vector2(-.25f, .24f), .80f, hideAtEnd: true, endScale: .62f);
                    }
                    if (line == content.Dialogue(id).Length - 1)
                        view.Actor(content.legionFragment, id == "secondPrimordialAfter" ? .43f : .72f, .35f, .07f);
                    break;
            }
        }

        private void SecondSceneEnemy(CombatantId id, float x, float y, float height) =>
            view.Actor(EnemyArt(id).combat[1], x, y, height);

        private void SpectralArmorRemains(Sprite armor)
        {
            var hero = HeroPoses[1];
            view.Actor(hero, .30f, .24f, ApparentHeight(.27f, hero, run.hero, 4f));
            view.Actor(armor, .68f, .38f, .20f);
        }

        private void AssembleStoneColossus()
        {
            var colossus = view.Actor(EnemyArt(CombatantId.StoneColossus).combat[1], .66f, .42f, .47f);
            colossus.color = Color.clear;
            var left = view.Actor(content.ruinsStoneLeft, .40f, .38f, .11f);
            var right = view.Actor(content.ruinsStoneRight, .82f, .40f, .13f);
            view.ShakeScene();
            view.MoveActor(left, new Vector2(.22f, .16f), .72f, hideAtEnd: true,
                onArrival: () => colossus.color = Color.white);
            view.MoveActor(right, new Vector2(-.12f, .18f), .72f, hideAtEnd: true);
        }
    }
}

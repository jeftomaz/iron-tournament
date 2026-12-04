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
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        };

        private bool RenderSecondCampaign()
        {
            if (run.villageMeeting != VillageMeeting.None)
            {
                RenderVillageMeeting();
                return true;
            }
            if (run.secondCampaignBoundary != SecondCampaignStop.None)
            {
                EndSecondCampaignView();
                return true;
            }

            if (run.shadowDepths != ShadowDepthsStage.None)
            {
                RenderShadowDepths();
                return true;
            }

            switch (run.page)
            {
                case StoryPage.Rescue:
                    Dialogue(run.previousChildSaved ? "secondGoblin" : "secondSpecter", content.swamp, "Floresta alagada", StartBattle);
                    return true;
                case StoryPage.AfterBattle:
                    SecondFirstVictory();
                    return true;
                case StoryPage.SkeletonEmergence when run.GraveOpponent == CombatantId.BoneAmalgamation:
                    Dialogue("secondAmalgamation", content.skeletonGraveyard, "Clareira dos túmulos", StartSkeletonBattle);
                    return true;
                case StoryPage.Courtyard:
                    Dialogue("secondArmor", content.courtyard, "Pátio dos Caídos", StartKnightBattle);
                    return true;
                case StoryPage.BridgeFall:
                    Dialogue("secondBridgeFall", run.dialogue == 0 ? content.bridge : content.lakeNight, "A queda",
                        () => { run.ReachLake(); Save(); Render(); });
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
                    Dialogue("secondColossusAfter", run.dialogue < 4 ? content.ruinsClearing : content.ruinsCave,
                        "Escadarias dos Vagantes", () => AdvanceShadowDepths(ShadowDepthsStage.Tunnel));
                    return true;
                case StoryPage.Anteroom when !run.courtyardTalked:
                    Dialogue("secondCourtyard", content.courtyardStatue, "Pátio dos Caídos",
                        () => { run.courtyardTalked = true; run.dialogue = 0; Save(); Passage(content.anteroomEntrance, "Antessala Efêmera"); });
                    return true;
                case StoryPage.Anteroom when !run.anteroomTalked:
                    var anteroomId = run.werewolfDefeated ? "secondAnteroomReturn" : "secondAnteroom";
                    var anteroomArt = run.werewolfDefeated && run.dialogue < 2
                        ? run.dialogue == 0 ? content.courtyardEntrance : content.anteroomEntrance
                        : content.anteroomStatue;
                    Dialogue(anteroomId, anteroomArt, "Antessala Efêmera",
                        () => { run.anteroomTalked = true; run.dialogue = 0; Save(); Render(); });
                    return true;
                case StoryPage.WerewolfEmergence:
                    Dialogue("secondLupine", content.hall, "Besta Lupina", StartWerewolfBattle);
                    return true;
                case StoryPage.WerewolfReward when run.villageReunited && run.dialogue < content.Dialogue("secondLupineAfter").Length:
                    Dialogue("secondLupineAfter", content.hall, "Besta Lupina", Render);
                    return true;
                case StoryPage.VampireIntro when run.werewolfBurned:
                    FinishSecondExcerpt(SecondCampaignStop.PrimordialShelf);
                    return true;
                case StoryPage.VampireIntro:
                    Dialogue(run.villageReunited ? "secondPrimordialReunited" : "secondPrimordial",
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
                    view.ShowGain("Vampiro recrutado", "Vampiro fortalecido adicionado aos aliados da Legião.");
            });
        }

        private void AddSecondVillageActor()
        {
            if (!run.previousVampireSpared || run.villageReunited) return;
            SecondVillageVampire();
            if (!run.villageVampireMet)
                view.Hotspot("Vampiro", .52f, .33f, () => StartVillageMeeting(VillageMeeting.Vampire), display: "Conversar");
        }

        private void AddSecondHouseActor()
        {
            if (!run.previousChildSaved || run.villageReunited) return;
            SecondHouseChild();
            if (!run.villageChildMet)
                view.Hotspot("Charles", .645f, .27f, () => StartVillageMeeting(VillageMeeting.Charles), display: "Conversar");
            else if (run.villageVampireMet)
                view.Hotspot("Pedir que acompanhe", .645f, .27f, () =>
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
                Dialogue("secondSpecterSoup", content.coffin, "O túmulo de Charles", () => Go(StoryPage.Reward));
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
            var id = run.villageReunited ? "secondPrimordialAfterReunited" : "secondPrimordialAfter";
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
                }, i, offer.Count);
            }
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
            if (run.goldKey) choices.Add(("Usar Chave Áurea", () => FinishSecondExcerpt(SecondCampaignStop.GoldDoor)));
            if (run.ebonyKey) choices.Add(("Usar Chave Ébano", () => FinishSecondExcerpt(SecondCampaignStop.EbonyDoor)));
            for (var i = 0; i < choices.Count; i++)
                view.Choice(choices[i].label, choices[i].action, i, choices.Count);
        }

        private void FinishSecondExcerpt(SecondCampaignStop stop)
        {
            run.FinishSecondCampaignExcerpt(stop);
            battle = null;
            Save();
            Render();
        }

        private void EndSecondCampaignView()
        {
            var (background, title) = run.page switch
            {
                StoryPage.GreaterSpecterAfter => (content.crystalBridge, CemeteryTitle),
                StoryPage.VampireIntro => (content.libraryScenes[2], "Biblioteca Viva"),
                _ => (content.anteroom, "Antessala Efêmera")
            };
            Draw(background, title);
            if (run.secondCampaignBoundary == SecondCampaignStop.CrystalBridge)
                view.Text(CemeteryTitle, "Um caminho contínuo de cristal emerge da água e forma uma ponte à sua frente.");
            else view.Text("Fim do trecho jogável", "O roteiro desta rota continua em desenvolvimento.");
            view.Choice("Menu principal", Home);
        }

        private const string ShadowTitle = "Profundezas Sombrias";
        private const string CemeteryTitle = "Cemitério da Luz";
        private static readonly string[] NoteNames = { "Dó", "Ré", "Mi", "Fá", "Sol", "Lá", "Si" };
        private static readonly int[] CrystalMelody = { (1 << 0) | (1 << 5), 1 << 6, 1 << 5, 1 << 0, 1 << 6, 1 << 5 };
        private static readonly float[] MelodyDurations = { 1f, 1f, 1f / 3f, 1f / 3f, 1f / 3f, 1f };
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
            view.SetAmbience("DungeonAmbience");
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
                    var crystals = new[] { new Vector2(.38f, .76f), new Vector2(.62f, .69f), new Vector2(.72f, .49f),
                        new Vector2(.60f, .26f), new Vector2(.32f, .30f), new Vector2(.23f, .54f) };
                    for (var i = 0; i < crystals.Length; i++)
                    {
                        var slot = i;
                        view.Hotspot($"Cristal {i + 1}", crystals[i].x, crystals[i].y, () => InspectShadowCrystal(slot),
                            visited: run.HasShadowCrystal(i), reward: !run.HasShadowCrystal(i) && i is 2 or 5,
                            danger: i == 4, display: (i + 1).ToString());
                    }
                    view.Choice("Menu", Home, style: StoryButtonStyle.Secondary);
                    break;
                case ShadowDepthsStage.Collapse:
                    Draw(content.shadowCollapse, ShadowTitle);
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
                0 => ("Esquilo fossilizado", "Um pequeno esqueleto fossilizado repousa entre as rachaduras.", content.shadowSquirrel),
                1 => ("Poção de cura", "Recupera até 40 HP ao usar.", content.crackItems[2]),
                2 => ("Chave Alva", "Uma chave branca repousa junto ao cristal.", content.crackItems[1]),
                3 => ("Diário do Rei", "Uma página está presa na cavidade.", content.crackItems[0]),
                4 => ("Sino de bronze", "Um sino de bronze está encaixado na cavidade.", content.bronzeBell),
                _ => ("Chave Índigo", "Uma chave índigo repousa junto ao cristal.", content.crackItems[5])
            };
            var collected = run.HasShadowCrystal(slot);
            Draw(content.shadowHex, $"Cristal {slot + 1}");
            if (!collected) view.Actor(sprite, .5f, .30f, .37f);
            view.Text(name, collected ? "Você já recolheu este item." : description);
            var count = !collected && slot != 0 ? 2 : 1;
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
            var points = new[] { new Vector2(.12f, .51f), new Vector2(.23f, .69f), new Vector2(.39f, .75f),
                new Vector2(.57f, .75f), new Vector2(.73f, .69f), new Vector2(.85f, .51f), new Vector2(.49f, .25f) };
            for (var i = 0; i < points.Length; i++)
            {
                var note = i;
                var bit = 1 << i;
                var point = points[i];
                var selected = (selectedNotes & bit) != 0;
                view.Actor(content.crystalNotes[i], point.x, point.y, .22f);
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
            view.Choice("Ouvir a melodia", () => StartCoroutine(PlayCrystalMelody(CrystalMelody, check: false)), 3, 4, StoryButtonStyle.Secondary);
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
            _ => throw new ArgumentOutOfRangeException(nameof(opponent))
        };

        private (Image hero, Image opponent) SecondBattleActors(CombatantId id, Sprite hero, Sprite opponent)
        {
            if (id == CombatantId.CrystalKraken)
                return (view.Actor(hero, .35f, .19f, ApparentHeight(.24f, hero, run.hero, 4f)),
                    DrawKraken(battle.State.Opponent.CurrentHealth == Battle.KrakenHealthFloor));
            var (heroX, heroY, heroHeight, enemyX, enemyY, enemyHeight) = id switch
            {
                CombatantId.Goblin => (.28f, .24f, .28f, .67f, .45f, .15f),
                CombatantId.LesserSpecter => (.28f, .25f, .28f, .67f, .49f, .17f),
                CombatantId.Skeleton => (.30f, .24f, .28f, .67f, .45f, .25f),
                CombatantId.BoneAmalgamation => (.29f, .25f, .28f, .66f, .42f, .33f),
                CombatantId.SpectralArmor => (.30f, .24f, .28f, .68f, .40f, .35f),
                CombatantId.StoneColossus => (.26f, .25f, .23f, .67f, .37f, .55f),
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
            allyImage = view.Actor(ally.IsDefeated ? art.down[0] : art.combat[0], x, y,
                ally.IsDefeated ? height * .68f : height);
        }

        private void SecondVillageVampire() =>
            view.Actor(EnemyArt(CombatantId.Vampire).idle[0], .57f, .37f, .14f);

        private void SecondHouseChild() => view.Actor(content.childSaved, .70f, .31f, .12f);

        private void DrawSecondCampaignActors(string id)
        {
            if (id == "secondBridgeFall")
            {
                BridgeFallActors(EnemyArt(CombatantId.SpectralArmor).attack[1]);
                return;
            }

            var line = run.dialogue;
            var leavingLake = id == "secondLake" && line == content.Dialogue(id).Length - 1;
            var prone = (id is "secondLake" or "secondCemetery") && line == 0;
            var (x, y, height) = id switch
            {
                "secondVillageVampire" or "secondReunion" => (.38f, .26f, .15f),
                "secondCharles" => (.45f, .22f, .18f),
                "secondGoblin" or "secondSpecter" or "secondSpecterAfter" or "secondSpecterAfterMet" => (.32f, .24f, .21f),
                "secondSpecterSoup" => (.36f, .17f, .20f),
                "secondAmalgamation" => (.33f, .25f, .19f),
                "secondArmor" or "secondCourtyard" => (.36f, .17f, .18f),
                "secondLake" when leavingLake => (.63f, .27f, .14f),
                "secondLake" => (.26f, .13f, prone ? .10f : .17f),
                "secondStairs" when line == 0 => (.43f, .21f, .14f),
                "secondStairs" or "secondColossus" => (.37f, .29f, .17f),
                "secondColossusAfter" when line >= 4 => (.48f, .20f, .14f),
                "secondColossusAfter" => (.38f, .30f, .17f),
                "secondAnteroomReturn" when line < 2 => (.50f, .17f, .17f),
                "secondAnteroom" or "secondAnteroomReturn" or "secondAnteroomAfterLibrary" => (.31f, .16f, .23f),
                "secondLupine" or "secondLupineAfter" => (.43f, .13f, .23f),
                "secondPrimordial" or "secondPrimordialReunited" or "secondPrimordialAfter"
                    or "secondPrimordialAfterReunited" => (.30f, .21f, .18f),
                "secondShadowTunnel" when line == 5 => (.46f, .21f, .15f),
                "secondShadowTunnel" when line == 6 => (.43f, .25f, .13f),
                "secondShadowTunnel" => (.50f, .21f, .16f),
                "secondCemetery" => (.35f, .37f, prone ? .10f : .16f),
                "secondKraken" => (.35f, .19f, .24f),
                _ => (.27f, .17f, .20f)
            };
            var hero = prone ? Pose(HeroArt?.down, 2, HeroPoses[1]) : HeroPoses[1];
            view.Actor(hero, x, y, prone ? height : ApparentHeight(height, hero, run.hero, 4f));

            switch (id)
            {
                case "secondAnteroom":
                case "secondAnteroomReturn" when line >= 2:
                case "secondAnteroomAfterLibrary":
                    view.Effect("violet-glow", .64f, .725f, .17f, loop: true);
                    break;
                case "secondCourtyard":
                    if (line < content.Dialogue(id).Length - 1) view.StatueGlow(.71f, .60f);
                    break;
                case "secondLake" when !leavingLake:
                    view.Actor(content.lakeLady, .55f, .47f, .105f);
                    break;
                case "secondStairs" when line is 1 or 2:
                case "secondColossusAfter" when line < 3:
                    view.Actor(content.lakeLady, .59f, .44f, .11f);
                    break;
                case "secondVillageVampire":
                    SecondVillageVampire();
                    break;
                case "secondCharles":
                    SecondHouseChild();
                    break;
                case "secondReunion":
                    SecondVillageVampire();
                    view.Actor(content.childSaved, .60f, .315f, .10f);
                    break;
                case "secondKraken":
                    var krakenHead = DrawKraken();
                    if (krakenEmerging)
                    {
                        krakenEmerging = false;
                        AnimateKrakenWater(krakenHead, emerging: true);
                    }
                    break;
                case "secondGoblin":
                    view.Actor(content.goblinDead, .64f, .29f, .10f);
                    SecondSceneEnemy(CombatantId.Goblin, .68f, .40f, .15f);
                    break;
                case "secondSpecter" when line >= 1:
                case "secondSpecterAfter":
                case "secondSpecterAfterMet":
                    SecondSceneEnemy(CombatantId.LesserSpecter, .69f, .44f, .15f);
                    break;
                case "secondAmalgamation":
                    SecondSceneEnemy(CombatantId.BoneAmalgamation, .64f, .35f, .26f);
                    break;
                case "secondArmor":
                    SecondSceneEnemy(CombatantId.SpectralArmor, .66f, .26f, .28f);
                    break;
                case "secondStairs" when line == 3:
                case "secondColossus":
                    SecondSceneEnemy(CombatantId.StoneColossus, .62f, .42f, .48f);
                    break;
                case "secondLupine":
                    SecondSceneEnemy(CombatantId.LupineBeast, .56f, .31f, .30f);
                    break;
                case "secondLupineAfter":
                    view.Actor(EnemyArt(CombatantId.LupineBeast).down[1], .64f, .24f, .16f);
                    if (line < content.Dialogue(id).Length - 1)
                        view.Actor(EnemyArt(CombatantId.Vampire).idle[0], .53f, .37f, .20f);
                    break;
                case "secondPrimordialReunited":
                    if (line <= 5) view.Actor(EnemyArt(CombatantId.Vampire).idle[0], .47f, .20f, .19f);
                    if (line >= 5) SecondSceneEnemy(CombatantId.PrimordialVampire, .74f, .31f, .24f);
                    break;
                case "secondPrimordial":
                    view.Actor(EnemyArt(CombatantId.LupineBeast).idle[0], .48f, .17f, .22f);
                    if (line >= 7) SecondSceneEnemy(CombatantId.PrimordialVampire, .74f, .31f, .24f);
                    break;
                case "secondPrimordialAfter":
                case "secondPrimordialAfterReunited":
                    view.Actor(EnemyArt(CombatantId.PrimordialVampire).down[1], .74f, .26f, .14f);
                    view.Actor(EnemyArt(CombatantId.LupineBeast).idle[0], .48f, .17f, .22f);
                    break;
            }
        }

        private void SecondSceneEnemy(CombatantId id, float x, float y, float height) =>
            view.Actor(EnemyArt(id).combat[1], x, y, height);
    }
}

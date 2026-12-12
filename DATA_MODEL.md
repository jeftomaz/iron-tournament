# Modelo de dados

Não há banco de dados no escopo inicial. Este arquivo registra dados de jogo e persistência local.

## Definições estáticas

Definições são `ScriptableObject` em `Content`; o núcleo recebe valores de runtime sem referências a `UnityEngine`.

| Tipo | Responsabilidade |
|---|---|
| `CombatantDefinition` | Identidade estável, lado, atributos-base, capacidades e sprite opcional |
| `AbilityDefinition` | Identidade estável, nome de exibição, alvo e consumo de turno; a regra do efeito fica no `Core` |
| `ItemDefinition` | Peso de drop e modificadores aplicados |
| `EncounterDefinition` | Oponente, pool de drops e variação fixa de `±15%` dos atributos inimigos |
| `CampaignDefinition` | Ordem fixa dos encontros, configuração opcional da fase final e condição de conclusão |

O adaptador `ContentMapper` cria `CombatantConfiguration`, `AbilityConfiguration`, `ItemConfiguration`, `EncounterConfiguration` e `CampaignConfiguration` imutáveis no `Core`. `Content` referencia `Core`; o sentido inverso é proibido.

### Valores canônicos

| Combatente | HP | ATK | DEF | Habilidades / regra |
|---|---:|---:|---:|---|
| Guerreiro (equipado) | 150 | 25 | 20 | `BasicAttack`, `Guard`, `UseHopeScroll` |
| Mago (equipado) | 120 | 30 | 5 | `BasicAttack`, `RevertTurn`, `RevertBattle`, `ArmGuardian` |
| Goblin | 40 | 15 | 15 | `BasicAttack` |
| Esqueleto | 50 | 20 | 20 | `BasicAttack` |
| Cavaleiro | 100 | 35 | 35 | `BasicAttack` |
| Lobisomem | 120 | 45 | 18 | `BasicAttack` |
| Vampiro | 130 | 55 | 20 | `BasicAttack`; fúria |
| Necromante | 160 | 65 | 22 | `BasicAttack`; fúria |
| Rei Demônio | 200 | 75 | 25 | `BasicAttack`; fúria |
| Rei Demônio — fase 2 | 250 | 90 | 30 | `BasicAttack`; configuração opcional |

| Item | Peso | Efeito | Exclusivo |
|---|---:|---|---|
| Poção de Cura (`HealingPotion`) | 3 | Cura 40 HP | — |
| Gema de Sangue (`AttackGem`) | 3 | Modificador `Attack` +10 | — |
| Runa do Guardião (`DefenseRune`) | 3 | Modificador `Defense` +5 | — |
| Cristal da Ruína (`PowerCrystal`) | 2 | Modificador `Attack` +15 | — |
| Elixir da Vida (`LifeElixir`) | 1 | Cura total | — |
| Defesa Divina (`DivineDefense`) | 1 | Modificador `Defense` +15 | — |
| Pergaminho Misterioso (`HopeScroll`) | — | +1 uso de `UseHopeScroll`: com HP ≤ 30%, cura 50% do máximo e gasta o turno | Guerreiro |
| Manto de Chamas (`FlameCloak`) | 2 | 5 de dano após a ação do herói e após o turno inimigo; não volta a ser oferecido a quem já o tem | Mago |
| Chifre da Irmandade (`BrotherhoodHorn`) | — | +1 uso de `ArmGuardian` (gasta o turno): o próximo golpe letal é interceptado com 30 + ATK do Mago; se vencer, HP sobe a 30%, senão fica em 1 | Mago |

As ofertas de inimigos excluem o Pergaminho e o Chifre. A composição clássica os filtra no `ContentMapper` e a prova narrativa usa o pool anterior apenas para validar recompensas já escolhidas em checkpoints.

### Assets da cena de batalha

Local: `Assets/IronTournament/Content/`. `Campaign.asset` é a composição canônica; a cena `Battle` ainda usa o encontro isolado selecionado até a integração da campanha no bootstrap.

| Asset | HP | ATK | DEF | Habilidades |
|---|---:|---:|---:|---|
| `Warrior.asset` | 150 | 25 | 20 | `BasicAttack.asset`, `Guard.asset`, `UseHopeScroll.asset` |
| `Mage.asset` | 120 | 30 | 5 | `MagicAttack.asset`, `RevertTurn.asset`, `RevertBattle.asset`, `ArmGuardian.asset` |
| `Goblin.asset` | 40 | 15 | 15 | `BasicAttack.asset` |
| `Skeleton.asset` | 50 | 20 | 20 | `BasicAttack.asset` |
| `Knight.asset` | 100 | 35 | 35 | `BasicAttack.asset` |
| `Werewolf.asset` | 120 | 45 | 18 | `BasicAttack.asset` |
| `Vampire.asset` | 130 | 55 | 20 | `BasicAttack.asset` |
| `Necromancer.asset` | 160 | 65 | 22 | `BasicAttack.asset` |
| `DemonKing.asset` | 200 | 75 | 25 | `BasicAttack.asset` |
| `DemonKingPhase2.asset` | 250 | 90 | 30 | `BasicAttack.asset` |

- `MagicAttack.asset` mantém o ID `BasicAttack`, mira o oponente e consome turno; o nome de exibição é `Ataque mágico`.
- `RevertTurn.asset` e `RevertBattle.asset` miram o próprio Mago e não consomem turno. Recursos de itens do Mago seguem a etapa de campanha.
- `Campaign.asset` ordena `GoblinEncounter`, `SkeletonEncounter`, `KnightEncounter`, `WerewolfEncounter`, `VampireEncounter`, `NecromancerEncounter` e `DemonKingEncounter`.
- `CampaignDefinition.FinalPhase` e `CampaignConfiguration.FinalPhase` aceitam somente Rei Demônio inimigo ou `null`; `Campaign.asset` referencia `DemonKingPhase2`. O `CampaignRun` preserva HP e fúria entre fases, sem experiência nem saque; a campanha termina após a segunda vitória.
- Cada encontro declara variação de ±15% e o pool completo de nove itens. O núcleo filtra exclusivos pela classe e não oferece saque após o Rei Demônio; fúria continua sendo regra do núcleo.
- Ambas as ações consomem turno; Atacar mira o oponente e Defender mira o próprio combatente.
- Experiência por vitória: Goblin +2/+1, Esqueleto +3/+1, Cavaleiro +3/+2, Lobisomem +4/+2, Vampiro +4/+3 e Necromante +5/+3 (ATQ/DEF). Rei Demônio e modo inimigo não concedem esses ganhos.
- A seleção isolada atual da cena não consome drops; saque e avanço dependem da integração de `CampaignRun`.
- O registro de sprites direcionais e cenários fica na cena `Battle`, ligado a cada `CombatantDefinition`; não duplica definições de combate nem regras do `Core`.

## Estado de runtime

| Tipo | Responsabilidade |
|---|---|
| `CombatantState` | HP, atributos efetivos, efeitos e recursos atuais; hoje expõe HP, atributos, defesa temporária (`GuardBonus`) fúria (`CanRage`, `HasRaged`) e recursos de itens (pergaminhos, chifres, guardião armado, manto) |
| `BattleState` | Participantes, fase, turno, flags e histórico do encontro; hoje expõe herói, oponente, fase (`PlayerTurn`, `Victory`, `Defeat`), rodada e cargas de reversão |
| `CampaignRun` | Campanha ou modo inimigo (`Mode`): sequência de oponentes, herói persistente, encontro atual, oferta de drop, itens obtidos, fase (`Battle`, `DropChoice`, `Completed`, `Failed`) e `FinalSnapshot` ao concluir a campanha |
| `ActionResult` | Eventos produzidos por uma ação aceita ou motivo de rejeição (`BattleOver`, `UnavailableAction`) |
| Snapshot (`BattleState.Clone`, interno ao `Core`) | Cópia íntegra restaurável do estado do encontro, sem o estado do gerador aleatório |
| `ProgressData` | Imutável: um `HeroSnapshot` por classe concluída; o modo inimigo libera com Guerreiro e Mago concluídos; `WithCompletedCampaign` substitui o snapshot da classe |
| `HeroSnapshot` | Classe (Guerreiro ou Mago), nome e atributos finais com melhorias; cada atributo limitado a 9999 |
| `ExperienceGain` | Ganhos imutáveis de ATQ e DEF; `CampaignRun.LastExperience` expõe o último ganho aplicado |

## Integridade

- Definições são imutáveis durante a partida.
- IDs de combatente, habilidade e item são enums fechados; `None` e valores fora da enumeração são inválidos.
- O mapeamento falha antes de alcançar o núcleo se encontrar referência ausente, atributo inválido, duplicidade de habilidade/drop/modificador, peso não positivo ou texto de exibição inseguro.
- Construtores das configurações do núcleo repetem as validações estruturais para impedir dados inválidos por chamadas que não passam pelo adaptador.
- Nomes de exibição são limitados a 48 caracteres e não aceitam controles nem tags rich text.
- HP, ATK e DEF efetivos do inimigo são sorteados em ±15% dos valores-base uma vez na criação do encontro, com arredondamento e limite mínimo válido.
- Reversão restaura os atributos efetivos já sorteados; nunca recria nem sorteia novamente o inimigo.
- HP e atributos carregados são limitados a faixas válidas.
- Save local será versionado, validado e gravado de forma atômica.
- O histórico de reversão começa e termina dentro de cada encontro.
- Antes de cada ação do Mago que gasta turno, o núcleo guarda o `turnStartSnapshot`; ao iniciar o encontro, guarda o `encounterStartSnapshot`.
- `Reverter Turno` restaura o `turnStartSnapshot` anterior à última ação do Mago. Exemplo: ataque A, resposta B, reversão; o estado volta para antes de A e o Mago escolhe novamente.
- `Reverter Batalha` restaura o `encounterStartSnapshot` e também devolve o controle ao Mago.
- A restauração inclui participantes, HP, atributos efetivos, efeitos, recursos consumíveis, fase, flags e histórico. Depois dela, a carga compartilhada é marcada como consumida.
- O estado do gerador aleatório não pertence ao snapshot; resultados futuros são sorteados novamente.
- A reversão não pode ser acionada após a derrota do Mago.
- Com o Manto de Chamas equipado, cada turno que consome ação, do Mago ou do inimigo, aplica 5 de dano direto ao inimigo; ações sem consumo não aplicam o efeito.
- HP atual, itens e melhorias do jogador continuam entre encontros; ações reversíveis anteriores não.
- Apenas o snapshot final da campanha, já com as melhorias obtidas, pode ser persistido para outros modos.
- A progressão da campanha não usa sorteio para escolher ou ordenar inimigos.
- O `Core` define quais habilidades gastam turno: todas, exceto `RevertTurn` e `RevertBattle`; o `consumesTurn` dos assets deve coincidir com essa regra.
- `CampaignConfiguration` e o `ContentValidator` exigem exatamente os sete encontros na ordem canônica; campanhas truncadas, estendidas ou reordenadas são rejeitadas.

## Checkpoint da prova narrativa (versão 1)

- `StoryRun`: versão, seed, protagonista, página/índice do diálogo, permutação das cinco casas, máscara de casas visitadas, casa/quarto aberto, grito pendente, recusa final, comida/coleta/entrega, leitura da carta da missão, equipamento, Cristal, recompensa e atributos após saque.
- Sessões de desenvolvimento montam um `StoryRun` validado em memória. Consumíveis extras de teste pertencem ao combate e são removidos da recompensa ao registrar a vitória. O checkpoint da jornada usa seu armazenamento habitual.
- O checkpoint mantém os seis túmulos, máscara de visitas, limite de aparição, número do túmulo fixo quando há Cristal, resultado do Esqueleto, recursos e saque. Saves anteriores com Cristal reservam o túmulo vazio ao carregar, mesmo se já examinado; após o encontro, preservam o estado já alcançado.
- As cartas de Lucy e Samuel começam em túmulos adjacentes. Sem Cristal, a surpresa do Esqueleto substitui o conteúdo na primeira campanha. Na segunda, interrompe a investigação e preserva o conteúdo para a revisita. Ao carregar um save antigo da segunda campanha, o conteúdo único ausente é restaurado no túmulo interrompido. Seed, encontro e oferta permanecem estáveis ao carregar ou repetir.
- `StoryEncounter`: inimigo e oferta reproduzíveis pela seed, equipamentos da vila exclusivos por classe, Manto com 1 de dano no Goblin, Espada com 7% de crítico; saques excluem Manto, agora encontrado na vila. A campanha clássica conserva seu pool e Manto de 5 de dano.
- No Esqueleto, o herói mantém HP, experiência, recompensa e recursos do Goblin; o Manto causa 3 de dano e a Espada oferece 10% de crítico.
- Checkpoints preservam flags de experiência. Após o saque do primeiro encontro, validam os atributos salvos contra as fichas atuais e históricas, incluindo Guerreiro 150/25/20 e 120/30/23 e Mago 110/30/5. Se mais de uma ficha reproduz os atributos salvos, usar a mais recente e manter o HP salvo.
- `CombatantState` inclui dano do Manto e chance de crítico, copiados nas reversões; sem equipamento narrativo mantém os valores antigos.
- Equipamentos da ponte: `MirrorShield` é exclusivo do Guerreiro, concede 10 DEF uma vez e reflete metade do ataque inimigo sorteado ao defender; `AmethystAmulet` é exclusivo do Mago e absorve de 15% a 75% do dano após a DEF em cada ataque. Percentuais e metades são arredondados para baixo; ambos são preservados nos snapshots e não são oferecidos novamente quando equipados.
- Ponte: sete gaiolas embaralhadas, conteúdos visitados, corvo, queda, itens e habilidades recolhidas; visitas inéditas da 2ª à 7ª usam chances de 5%, 15%, 25%, 35%, 50% e 60%. Saves de seis gaiolas são migrados, preservando a chave azul legada. Rajada de Gelo e Guilhotina Proibida usam o ATQ atual, penetram 80% e 50% da DEF e têm recarga de duas e uma ações, respectivamente. O gelo reduz o próximo ataque inimigo em 40%. A reversão restaura recarga e efeito.
- Na segunda campanha, a interrupção da Armadura Espectral sorteia as duas rotas com chances iguais. `bridgeThrewIntoCourtyard` persiste a chegada forçada ao pátio até o confronto. Saves anteriores retomam diretamente a cena salva no pátio.
- Na Prisão de Almas da segunda campanha, Alva abre a cela do primeiro protagonista. O resgate registra o aliado e entrega Pergaminho ao Guerreiro ou Chifre ao Mago. Índigo abre apenas uma das duas celas de habilidade na rota B. Se resgatado antes do Devorador, o primeiro protagonista entra com 25% do HP máximo e a ficha-base da classe. A campanha registra o uso de ácido na jornada anterior para disparar o encontro antes das celas na rota B.
- Caminho B: a queda mantém os itens da ponte; lago, escadarias e Espectro Maior mantêm checkpoints. A vitória no Espectro preserva HP e consumíveis e concede ATQ +4 e DEF +2 uma vez.
- Catacumbas: seis fendas embaralhadas registram visitas e coletas separadamente; o desabamento tem chances de 20%, 30% e 50% nas aberturas inéditas 3–5 e é garantido após a quinta. A poção coletada cura 40 HP uma vez; chaves e frasco permanecem para uso posterior. Saves anteriores recebem `activeCrack = -1` na migração.
- Labirinto: o checkpoint registra posição, HP e `mazePassages`, com quatro bits por ponto na ordem de `MazeRoutes`. O histórico anterior de até cinco pontos recupera as passagens conhecidas em saves antigos. Ambos são validados contra as rotas existentes. Cada travessia causa 5 de dano, inclusive o retorno de K a J. HP zero encerra a tentativa e a poção pode curar durante a exploração.
- Serpentário: 145 HP, 29 ATQ e 35 DEF base e Fúria B. Um golpe que causa dano envenena o protagonista por três rodadas, incluindo a da aplicação. O veneno causa 5% do HP máximo por rodada, arredondado para baixo, sem acumular nem renovar enquanto estiver ativo. A reversão restaura a duração restante. A vitória concede ATQ +4 e DEF +3 e permite usar o frasco vazio para recolher veneno.
- Prisão de Almas: a chave alva abre a primeira cela; a índigo abre apenas uma das duas celas de habilidade. O Devorador tem 180 HP, 36 ATQ, 42 DEF e Fúria A; seu encontro preserva a escolha de arremessar ou guardar o veneno e concede ATQ +4 e DEF +3.
- Relâmpago Arcano usa ATQ atual com 90% de penetração, paralisa um inimigo comum ou reduz o próximo golpe de um chefe em 40%, com recarga de três ações. A Riposta Secreta evita e devolve o golpe direto até 125% do ATQ do protagonista, com recarga de quatro ações.
- Biblioteca Viva: sete estantes embaralhadas por seed, visitas, coleta de habilidades e chaves e estado do Vampiro são persistidos. A Chave Virente substitui a Púrpura; ao usar Áurea ou Virente, ambas desaparecem. O Vampiro surge após a sexta estante investigada ou imediatamente ao recolher o bestiário; o golpe inicial reduz em 5% o HP atual, enquanto os espinhos provocam apenas reação de dor.
- Na segunda campanha, a estante-gatilho inicia o encontro com o Primordial. O Bestiário entregue pelo Vampiro após o reencontro com Charles inclui todo o catálogo da segunda campanha. Na volta à Antessala, a saída regular usa Áurea; Ébano oferece o atalho irreversível. A Virente ainda pode ser recolhida na mesa.
- Em combate narrativo, o Vampiro pode usar sucção a partir da terceira rodada, com recarga de três rodadas. O golpe causa metade do dano calculado e, ao ferir o alvo, cura 10% do HP máximo do Vampiro. A reversão restaura a recarga.
- O Guardião tem 210 HP, 39 ATQ, 45 DEF e Fúria A. O caminho disciplinado acrescenta 8 ATQ ao Guardião antes da variação. O golpe aplica 45% do dano calculado após a DEF. Empates seguem a última resposta. Cada vitória concede o ganho fixo vigente de +7 ATQ/+4 DEF. No caminho justo, o protagonista recebe mais 6 ATQ. A passagem pragmática não exige combate. A relíquia exige os dois itens especiais da classe.
- Torre: `towerLayout` registra os cinco giros em base 3, com o andar inferior no dígito menos significativo. Na matriz, a linha indica o andar acionado e a coluna indica o andar afetado. Os 243 estados são alcançáveis. A abertura e o reinício de `TowerPuzzle` partem da solução (`0`) e aplicam um giro da matriz por andar, com sentidos sorteados pela semente da partida. Grava o tabuleiro ao girar ou reiniciar e passa a `TowerPortal` ao zerar. Checkpoints existentes mantêm seu tabuleiro ao carregar.
- Retorno temporal: `Anteroom` exige `knightDefeated`; `ReturnToColdForest` preserva o estado após o Goblin e a permutação das gaiolas e limpa o estado do Esqueleto, do Cavaleiro e da ponte. A operação está ligada à antessala e aos encontros posteriores.
- Cavaleiro e Lobisomem: o checkpoint preserva recursos, recompensas e atributos após as vitórias; encontros e saques são reproduzíveis pela seed. Caldeirões registram visita, coleta e aparição do Lobisomem; o retorno temporal limpa o progresso posterior ao Goblin.
- Lobisomem narrativo: 155 HP, 33 ATQ, 35 DEF e Fúria B.
- `StoryContent` separa a arte do menu (`opening`) da arte opcional do título (`campaignTitle`) e referencia `story-script.json`, com textos distintos para casas e quartos. Os PNGs originais permanecem intactos; sprites derivados usam limites do alpha.
- `StorySaveStore`: duas entradas PlayerPrefs alternadas com revisão e timestamp UTC e SHA-256 do timestamp com o JSON; seleciona a revisão válida mais recente e ignora versão, enums, máscaras, permutação, saques fora da oferta ou combinações inválidas. Checksum detecta corrupção, não impede adulteração pelo próprio jogador.
- Cada slot expira sete dias após a gravação e é removido no próximo acesso. Ler não renova o prazo. Slots legados válidos recebem o timestamp na primeira leitura.
- O diário `.completed` guarda a conclusão mais recente da primeira campanha. A segunda fixa o protagonista oposto e o histórico de Charles, Vampiro, túmulos, Dama do Lago e ácido do Devorador ao iniciar. Saves legados com vitória da primeira campanha continuam liberando a segunda.
- Após vencer o Espectro Menor, entregar a sopa a consome e salva a entrega. O Cristal do Destino entra no inventário ao concluir a cena do caixão. Saves que já registraram o Cristal mantêm a coleta.
- As Profundezas persistem a fase da caverna, os itens recolhidos e os recursos após o Kraken. Retomar o Cemitério reinicia a composição da melodia. Retomar o combate reconstrói a entrada do encontro. O checkpoint antigo junto às escadarias abre o túnel.
- Kraken: 170 HP, 32 ATQ, 42 DEF e Fúria B. O Lampejo Antigo ocorre abaixo de 50% de HP, ofusca a próxima ação e recarrega em três turnos. O sino consome um turno e só encerra o combate a 5 HP. Nesse limite, outra ação que consome turno faz o Kraken voltar a 25% do HP máximo (42 HP).
- O checkpoint da ponte registra a vitória sobre o Kraken e dá direito a 2 XP e um fragmento do Amuleto da Legião. Os dois ganhos são derivados ao carregar o save, inclusive em checkpoints anteriores. A aplicação dos patamares de XP faz parte do balanceamento geral.
- Os fragmentos da Legião são derivados das vitórias registradas: Armadura Espectral e Vampiro Primordial na rota A, Colosso de Pedra e Kraken na B, Amálgama de Ossos como fonte extra e Besta Lupina na A após a reunião do Vampiro com Charles. A vitória justa sobre o Guardião acrescenta um fragmento e o recruta. O Espírito do Cavaleiro pode ser libertado antes do saque da Armadura Espectral. O inventário registra separadamente os fragmentos e a Gema da União, obtida após o segundo duelo com o Necromante.
- `legionAllies` persiste o recrutamento separadamente. A reunião com Charles recruta o Vampiro, vencer o Colosso recruta a Dama do Lago e o Lobisomem precisa participar da vitória sobre o Primordial. Em saves antigos, o Lobisomem é recuperado quando entrou desde o início do combate.
- O trecho final persiste fase, rota, vida, recursos, frasco escolhido, saques e desfecho. A chave Ébano é consumida no acesso direto ao Recanto. O frasco de cura de 100% é definido pela semente, e o outro cura 50%; ambos somem após a primeira escolha. Checkpoints anteriores continuam válidos. Retomar um combate restaura o estado de entrada da fase.
- Na campanha narrativa, a Poção de Cura do saque recupera 50% do HP máximo e o Elixir da Vida recupera 100%, até o limite de HP. Cada fonte tem um bit em `lootHealingEarned` e outro em `lootHealingAvailable`. Checkpoints antigos preservam a cura já aplicada. Reversões do Mago e repetições restauram o inventário com o estado do combate. `goblinHealingAtGraveEntry` guarda a disponibilidade do saque inicial para o retorno pela Antessala.
- A Dimensão Passagem começa com três esqueletos que agem em ordem após o herói e termina com a Projeção Mortal (205 HP, 38 ATQ, 42 DEF e Fúria A). A vitória sobre a Projeção dá +10 ATQ e +5 DEF.
- O Recanto tem Leão (125/30/35), Cordeiro e Águia (115/30/35), com +10 ATQ/+5 DEF de experiência cada, e duas formas do Rei Demônio (270/35/55 e 420/50/60, Fúria S). O Espelho Maligno devolve 50–75% do dano infligido. O Reflexo da Morte aplica 48% do dano após a DEF restante ao aplicar a penetração do golpe aprendido. As estátuas e a primeira forma oferecem um entre dois saques. Na campanha 1, a captura na segunda forma ou ao atingir 126 HP do Rei registra a conclusão. Na campanha 2, dois aliados convocados juntos quebram o selo. A derrota mostra “O Mal Triunfa”. A vitória registra a escolha e o desfecho da coroa.

- A segunda campanha persiste a fase da Prisão, as chaves consumidas, o resgate e os recursos da jornada. O sacrifício do herói registra 1 HP no checkpoint e a cena de renascimento repõe o HP máximo antes da revanche. Sacrificar o cativo mantém o HP e exclui o aliado da convocação. A vitória sobre o Guardião e a primeira vitória sobre o Necromante concedem 2 XP cada, derivados dos resultados salvos.
- A convocação fica disponível abaixo de 30% de HP do protagonista na segunda forma, com dois fragmentos e a Gema da União. Cada aliado vivo age por rodada e o Rei alterna o alvo. A escolha da coroa persiste em etapas distintas. Checkpoints de combate continuam restaurando a entrada do encontro.
- O Rei repõe o HP no confronto abaixo de 30% e após a entrada da Legião, caso já tenha sofrido dano. `finaleSurvivors` registra os aliados vivos na vitória e aceita apenas membros recrutados e disponíveis. Checkpoints anteriores à inclusão do campo carregam o desfecho com a lista vazia.

### Regras de combate narrativo

- Guerreiro 150/28/20 e Mago 120/30/5 (HP/ATQ/DEF). O mapeamento narrativo substitui apenas os valores revisados das definições compartilhadas com a demonstração clássica.
- Dano-base de um acerto: `max(1, floor(ATQ × 100 ÷ (100 + DEF × (1 − penetração))))`. O ataque básico do Guerreiro ignora 0% da DEF e o do Mago, 100%. Críticos e modificadores específicos incidem sobre o cálculo do respectivo golpe.
- Abaixo de 30% do HP máximo, Fúria B acrescenta 15% ao dano de um golpe e Fúria A, 25%, arredondando para baixo. Cada inimigo usa o bônus uma vez por encontro, com a marca restaurada pela reversão. Fúria S segue as ações próprias do Rei Demônio.

### Progressão e desvios da primeira campanha

A experiência acumulada na entrada do Recanto considera vitórias e exclui saque, equipamentos e o prêmio da rota justa.

| Rota | Combates que a rota permite pular | ATQ/DEF acumulados | Relíquia |
|---|---|---:|---|
| A · Áurea | Guardião pela rota pragmática | +26/+14 | Disponível na Câmara se cumprir os requisitos |
| A · Virente | Guardião | +26/+14 | Fora da rota |
| A · Ébano | Guardião, trio de esqueletos e Projeção Mortal | +16/+9 | Fora da rota |
| B · Saída direta do labirinto | Serpentário e Guardião pela rota pragmática | +23/+12 | Disponível na Câmara se cumprir os requisitos |
| B · Câmara do Serpentário | Guardião pela rota pragmática | +27/+15 | Disponível na Câmara se cumprir os requisitos |

- Os encontros compartilhados antes da ponte são Goblin e Esqueleto. O caminho A exige Cavaleiro, Lobisomem e Vampiro. Poupar o Vampiro é uma escolha após a vitória. O caminho B exige Espectro Maior e Devorador. O caminho normal do Recanto inclui as três estátuas. A Ébano vai direto à primeira forma do Rei.
- A saída direta do labirinto abre mão de +4 ATQ/+3 DEF e da coleta de veneno do Serpentário. Pela Ébano, o trio e a Projeção são pulados juntos. O ganho de +10 ATQ/+5 DEF da Dimensão vem apenas da Projeção.

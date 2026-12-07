# Contratos de UI

| Componente | Responsabilidade | Não deve fazer |
|---|---|---|
| `BattleView` | Exibir combatentes, cenário e detalhes da oferta de saque | Calcular ou aplicar dano |
| `BattleCombatantAnimator` | Reproduzir sequências de sprites e restaurar o estado visual estável | Interpretar eventos ou decidir resultados de combate |
| `BattleHud` | Exibir HP, estados e mensagens | Alterar o estado da batalha |
| `ActionMenu` | Mostrar ações ou saques disponíveis e enviar a escolha | Decidir disponibilidade ou efeitos |
| `BattleEventPlayer` | Apresentar eventos em sequência | Criar resultados de combate |
| `BattlePresenter` | Enviar escolhas ao `IBattle`, sincronizar a apresentação e informar o encerramento | Criar configurações ou implementar regras |
| `BattleBootstrap` | Mapear conteúdo, iniciar a campanha e fornecer sua batalha ativa | Alterar estado de combate ou regras |
| `MainMenuController` | Exibir tópicos do menu e carregar `Battle` pelo botão de início | Definir regras ou estado da campanha |

## Referências de tela

| Plataforma | Aspect ratio | Área de referência | Prioridade |
|---|:---:|:---:|---|
| Navegador mobile | `9:16` | `360 × 640` | Inicial |
| Navegador desktop | `16:9` | `1280 × 720` | Posterior |

## Regras vinculantes

- Direção aprovada em 2026-11-01 para as novas telas: gerar cenários quadrados (`1:1`) uma única vez para desktop e mobile. Manter a imagem inteira, sem esticar nem recortar para preencher a tela; os pontos clicáveis acompanham suas coordenadas na imagem.
- Desktop: cenário quadrado com menus e demais conteúdos nas áreas laterais disponíveis. Mobile em retrato: mesmo cenário quadrado, com menus e demais conteúdos acima e/ou abaixo. A interface ocupa o espaço excedente sem encobrir pontos de interação; o layout quadrado ainda precisa ser implementado nas telas existentes.

- Entrada da demonstração clássica: `Assets/Scenes/MainMenu.unity`, com os tópicos consultáveis `Regras`, `Objetivo` e `Desafios`, cabeçalho e texto informativo, e o botão `Iniciar campanha`; o tópico ativo só altera esse briefing e a cor do rótulo. A escala deve preservar todos os controles em telas largas; ele carrega `Battle` sem carregar estado de jogo.
- Cena-base de combate: `Assets/Scenes/Battle.unity`; o layout legado de `BattleView` alterna composição por orientação e recorta o cenário mantendo sua proporção. Sua substituição deve seguir a direção de cenários quadrados acima.
- `BattleView` mantém um registro visual por combatente configurado: definição de conteúdo, encontro quando for adversário, quatro sprites (`east`, `north-east`, `west`, `south-west`), cenário e legenda. `SelectPlayer` e `SelectEncounter` selecionam os dois participantes antes do combate, expõem `SelectedPlayer` e `SelectedEncounter` ao bootstrap e rejeitam referências inválidas ou mudanças durante combate. Guerreiro/Goblin permanecem o padrão.
- A cena `Battle` é a entrada habilitada no build desta vertical; a inicialização do combate continua sendo fornecida pelo bootstrap.
- Introdução: controlado `east` e adversário `west`, frente a frente, com o cenário do adversário. Ao clicar em `Iniciar combate`, usar controlado `north-east` em primeiro plano e adversário `south-west` acima e à direita; ocultar o botão. A transição é a mesma para Guerreiro, Mago e modo inimigo.
- `Assets/IronTournament/Prefabs/BattleCombatant.prefab` é compartilhado por ambos os lados; variar o sprite na instância, sem duplicar o prefab.
- Cada instância do prefab usa `BattleCombatantAnimator`. Perfis opcionais associam `Idle`, `Attack`, `Hurt`, `Wounded` e `Down` a sequências de sprites; um estado ausente conserva o idle ou sprite estático configurado. A orientação é definida pelo perfil visual, não pelo estado semântico.
- A arte dos combatentes configurada em `StoryContent` é compartilhada pela prova narrativa e pela cena clássica: ataque e defesa são transitórios, ferimento aparece na reação ao dano e derrota usa a pose caída. A prova seleciona as variantes pelos equipamentos; espada e escudo juntos usam `Sword_Shield`. A segunda fase do Rei usa seu próprio conjunto.
- Assets usados na cena-base: filtro point, sem mipmaps/compressão e 48 pixels por unidade; personagens usam múltiplos inteiros em pixels de tela.
- A escala da demonstração clássica será refinada em PR dedicada após a limpeza das branches, com proporções-base por personagem e fator de profundidade do inimigo.
- `BattleHud.ShowHealth` recebe lado, HP atual e máximo válidos; só apresenta valores. Sem estado recebido, exibe `HP — / —`. `SetStatus` apresenta mensagens literais de até 80 caracteres, sem controles nem interpretação rich text.
- `BattlePresenter.Initialize` configura `ActionMenu` pelas `AbilityConfiguration` do herói. Ao encerrar uma batalha, `EncounterConcluded` informa o resultado depois da reprodução; a próxima `IBattle` ativa entra somente por `BeginNextEncounter`. O menu cria botões a partir dos dois modelos existentes, usa os nomes do conteúdo e mantém `SetAvailableActions` como única fonte da disponibilidade das ações. `ActionSelected` envia o `AbilityId`; `ConfigureDrops` exibe a oferta recebida e `DropSelected` envia apenas o `ItemId` escolhido.
- `BattleEventPlayer.PlayEvents` recebe os `BattleEvent` aprovados e o `BattleState` do encontro: mapeia IDs pelos participantes, apresenta ataque mágico, defesa, fúria, cura, guardião, dano com crítico/penetração/reflexão e encerramento. O HP muda na interface somente quando o respectivo evento é apresentado, usando o estado recebido; não calcula resultados nem modifica o núcleo.
- O lote é validado integralmente antes da reprodução: rejeitar participantes externos, HP acima do máximo, eventos nulos e encerramento fora do fim. `Play` reutiliza as mesmas rotinas de efeitos; a lista recebida é copiada antes de iniciar.
- A sequência bloqueia o menu por `SetPresentationBlocked`; atualizações de disponibilidade durante a animação só aparecem após o desbloqueio, preservando o bloqueio recebido do controlador. `Cancel` e desativação restauram cores/posições, ocultam o feedback e descartam a sequência pendente.
- Cancelar também descarta atualizações de HP ainda não apresentadas; o controlador deve redesenhar o estado vigente antes de reabrir as ações.
- `BattleEventPlayer.End` recebe o `BattleEndedEvent` aprovado do núcleo e encerra a sequência após os efeitos anteriores; reutiliza a mensagem do HUD para vitória/derrota, oculta as ações e escurece o vencido. Não deduz resultado pelo HP, não altera a saúde e rejeita novas sequências após o encerramento. Cancelar antes do evento descarta também o resultado pendente.
- A UI consome estado somente para exibição.
- Na recompensa de batalha, apresentar “Experiência de batalha” com ganhos de ATQ e DEF junto à oferta de saque; na prova narrativa, Goblin, Esqueleto, Cavaleiro e Lobisomem aplicam os dois ganhos ao confirmar o saque.
- Ao receber `BattleView.CombatStarted`, `BattleBootstrap` mapeia o herói selecionado e a configuração `Campaign`, cria o `CampaignRun` e entrega sua batalha ativa ao `BattlePresenter`. Cada vitória é concluída pelo núcleo: o bootstrap mostra a oferta recebida, envia a escolha ao `CampaignRun` e troca a cena para o próximo encontro; derrota e conclusão final permanecem terminais. Escolhas passam por `Submit`, ficam bloqueadas durante os eventos e são reabertas com `AvailableActions`. Ao retomar uma apresentação interrompida, redesenhar o estado vigente do núcleo. Sem inicialização, as ações permanecem desabilitadas.
- Durante `DropChoice`, `BattleView` apresenta nome e efeito de cada item em `DropDetails`, numa área exclusiva acima das ações; esse texto não decide nem aplica efeitos e é ocultado ao iniciar o próximo encontro ou encerrar a campanha.
- `BattleBootstrap` usa as seleções validadas de `BattleView` e `ContentMapper`; a variação de atributos, fúria, drops e efeitos dos itens continuam no `Core`.
- `Presentation` pode referenciar `Core` e `Content`; o núcleo não referencia `UnityEngine` nem componentes de interface.
- Toda escolha passa pela validação do núcleo.
- Entrada fica bloqueada enquanto eventos do turno estão sendo apresentados.
- Ao concluir `Reverter Turno` ou `Reverter Batalha`, a apresentação descarta eventos visuais pendentes, redesenha o snapshot restaurado e reabre imediatamente o `ActionMenu` do Mago, com a carga atual recebida do núcleo.
- Cada orientação usa composição própria; preservar a proporção com barras, nunca deformar a interface.
- Sprites usam filtro point e escala inteira sempre que possível.
- Textos fornecidos pelo jogador terão limite e tratamento de caracteres de controle/rich text.

- O template Web apresenta a descrição e os controles antes de baixar o jogo. Após **Jogar**, indica o carregamento, oferece nova tentativa em caso de falha e entrega o foco ao canvas ao concluir.

## Validação visual

- PR de interface inclui captura ou vídeo curto do fluxo alterado.
- Capturas versionadas ficam em `docs/evidence/` e são vinculadas no PR.
- Revisão manual usa ambas as resoluções de referência e verifica legibilidade, navegação e estados extremos.
- Testes PlayMode cobrem transições e interações; a aprovação visual continua humana.
- Quando disponível, a pipeline publica uma build como artefato do PR para validação da integração.

## Abertura local

- Abrir a raiz do repositório no Unity Hub com a versão definida em `PROJECT.md`, carregar a cena alterada e iniciar Play Mode.
- Acompanhar o resultado na Game View; Scene e Inspector mostram hierarquia e estado de runtime.
- Em tarefas de UI, o agente abre o projeto e inicia Play Mode quando tiver acesso ao Unity Editor; caso contrário, informa o procedimento ao desenvolvedor.

## Prova narrativa — StoryProof

- A abertura combina a arte do castelo com o logotipo e “Até que o último caia”. Em desktop a arte ocupa seu próprio quadro ao lado das ações. Em retrato fica entre o título e as ações. Texto grande e Desenvolvimento ocupam a área de utilidades fora da ilustração.
- Cores de referência e direção visual: `ART_STYLE_GUIDE.md`; paleta editável em `ArtSource/Palettes/IronTournament.gpl`. As famílias orientam a arte sem limitar rigidamente os pixels.
- `GameSkin` compartilha fundos e placas de borda pixelada entre a campanha e a demonstração clássica. Bronze identifica ações principais e ataques básicos, aço identifica alternativas e defesa, e roxo identifica habilidades e o acesso ao inventário. A seleção também muda o desenho da borda. Molduras e gravuras são passivas ao toque.
- Usar Alegreya Sans Medium em diálogos, descrições, números e botões, com Inter como reserva. Deutsch Gothic identifica o jogo e Saltblack Combat identifica cenas e capítulos. A opção Texto grande no menu mantém localmente o aumento de 20% e amplia o espaço de leitura e das escolhas.
- Em retrato, `StoryView` empilha cabeçalho, cenário quadrado, faixa de leitura e ações. Na referência 360 × 640, vila e diálogos reservam 240 px para o cenário. O combate reserva cerca de 300 px quando precisa acomodar mais ações. Em desktop, a coluna direita de 420 px reúne leitura e ações, ao lado do cenário. Texto grande usa 464 px. O cenário mantém os pontos clicáveis e a proporção.
- A orientação acompanha as dimensões da área de jogo; mudanças de tamanho redesenham a composição.
- Pontos de investigação usam um olho pixelado sobre aço. Perigo (!) e recompensa (+) têm cor e marca próprias. A revisita muda a placa e ganha ✓. No labirinto, bifurcações têm números locais. O botão Mapa abre o diagrama dos trechos percorridos com setas de sentido e um losango dourado na posição atual. A consulta preserva posição e HP.
- Casas visitadas usam marca de revisita; não alteram a contagem ao reabrir. Gritos bloqueiam a abertura de casas até escolher investigar ou continuar; a última recusa fixa o desfecho de morte anterior ao combate.
- Os seis túmulos são pontos clicáveis: com o Cristal, cartas não examinadas recebem azul; o único túmulo com o Esqueleto recebe vermelho. O túmulo do Esqueleto não contém outros objetos; após o combate, os túmulos restantes continuam acessíveis.
- A floresta alagada, floresta fria, clareira, túmulos, mão do Esqueleto e montanha usam as artes locais; pontos clicáveis acompanham os túmulos da imagem.
- Falas digitadas na faixa de contexto ocupam até duas linhas por bloco, conforme a largura disponível. Um toque completa o bloco atual e o próximo o substitui pela continuação ou avança a fala. As cartas mantêm sua paginação própria.
- `StoryView.ChapterCard(title)` apresenta os títulos dos capítulos em tela preta integral. Capturas em `docs/evidence/story-360x640.png` e `story-1280x720.png`.
- As trocas de cenário usam dissolução de 0,20 s. Capítulos, arenas, cartas e inventário usam escurecimento breve. Atualizações da mesma tela mantêm a leitura direta. As transições comuns deixam os controles disponíveis.
- A faixa reúne diálogos, descrições de exploração, estado do combate e as confirmações de nova partida ou protagonista. Em retrato fica entre o cenário e as ações e no desktop usa a área de leitura da coluna direita. Descrições extensas têm rolagem. Menu inicial, seleção de classe, atributos e telas de abertura dispensam a faixa. A narração inicial é centralizada sobre o fundo preto.
- Close-ups disponíveis: Mago e Guerreiro conforme equipamento, Goblin, criança, Esqueleto, Cavaleiro e Dama do lago; o grito na vila usa a floresta, seguido pela resposta do protagonista. Referência visual: `docs/dialogue-layout.html`.
- A Antessala Efêmera mostra a entrada ao chegar e mantém o enquadramento do cordeiro durante a conversa. A porta aberta exibe o portal animado em azul frio sem chave e nas cores Rubra, Púrpura, Áurea e Virente ao usar suas chaves.
- A narração do Salão Carnal acompanha as vistas de entrada, criaturas, teto e caldeirões. A saída tem vista própria. A interação de coleta na gaiola desaparece após recolher o objeto; a carta continua consultável.
- O cabeçalho dá acesso ao inventário durante exploração, diálogos e entre ações de combate. Fechar retorna à cena aberta. Durante o combate, a tela consulta os atributos e os consumíveis do turno atual. Mobile empilha lista paginada, detalhes e ação do item selecionado. Desktop mostra lista e detalhes lado a lado. Ler e Usar executam a ação exibida para o item selecionado.
- A Poção de Cura e o Elixir da Vida do saque exibem quantidade no inventário. Usar fica disponível com HP abaixo do máximo. Em combate, fecha o inventário e usa o turno. O item de 40 HP aparece como Poção das Catacumbas.
- Na coleta e no inventário, identifique o item e descreva o que já é observável. Apresente usos situacionais nas cenas correspondentes. As instruções de quebra-cabeça explicam os controles. O Bestiário mostra criaturas que o jogador já encontrou.
- Um card temporário sobre o cenário confirma coletas, habilidades, saques e experiência na campanha. Mostra o efeito ou ganho aplicado, incluindo o HP efetivamente recuperado, sem bloquear ações ou reaparecer ao carregar um checkpoint.
- O HUD da faixa mostra nomes, HP atual/máximo, barras e o estado da rodada. A barra muda de cor com HP ≤ 25%. Cada perda efetiva de HP tinge o sprite atingido de vermelho e exibe `−N HP` contornado acima dele. O valor acompanha os eventos apresentados, inclusive em golpes letais. Ofertas de saque exibem a descrição de cada item.
- O HUD de combate fica abaixo da arena em retrato e à direita em desktop, junto às ações. Mostra a rodada e os combatentes separados por “Vs.”. As escolhas formam duas colunas, exibem efeito e custo de turno e podem ser percorridas por Tab. A lista rola quando excede o espaço.
- StoryProof e a demonstração clássica compartilham efeitos de ações de `StoryAudio`. Ataques usam amostras por combatente e a defesa usa um efeito por tipo. A trilha de StoryProof acompanha as áreas e eventos de Trilha Sonora no Obsidian. O menu principal toca Main Theme, e os créditos tocam Main Theme - Lullaby. Entradas e saídas usam fades graduais de 3 s, com pelo menos 2 s sem música entre faixas. A faixa em reprodução recomeça imediatamente ao chegar ao fim, com volume contínuo. Efeitos de ação continuam disponíveis. As fontes ficam em `Assets/Resources/StoryAudio/SOURCE.txt`.
- StoryProof usa cinco efeitos pixel art CC0 do PVFX Foundry em `Assets/Resources/StoryVfx`, com atlas de filtragem Point, pivôs e duração por quadro.
- Na ponte, a queda acelerada começa quando o morcego alcança o protagonista. Na vista do lago, o protagonista diminui de escala até atingir a água e gerar o respingo. Deslocamentos e investidas interpolam a posição em tempo real.
- Defender usa a pose da variante equipada até a resposta inimiga. Um golpe não letal bloqueado mantém a pose de defesa e usa a reação de cor se houver perda de HP. Ataques e habilidades usam poses específicas quando disponíveis para a variante equipada.
- Botões de combate ficam bloqueados durante apresentação dos eventos. `StoryProofController` envia `Submit` ao mesmo núcleo da demonstração clássica; não reimplementa regras. O aviso «Golpe de Fúria» antecede a animação do ataque quando o núcleo anuncia o bônus.
- A altura aparente usa o corpo entre cabeça e pés, sem margens nem armas, e profundidades virtuais 4 m/5,5 m como referência; os valores por cena podem ser ajustados para o enquadramento, sem deformar sprites.
- A camada de atmosfera das arenas usa partículas pixeladas por cenário, atrás dos combatentes e sem interceptar cliques.
- Cada encontro jogável de StoryProof usa uma arena própria, com posições e escala ajustadas às áreas de apoio desenhadas na arte. As três estátuas compartilham a arena, cada forma do Rei tem a sua e a arena do Devorador acompanha o uso do veneno. Na Projeção Mortal, crânio e mãos têm posicionamento independente. O enquadramento do Guardião reserva espaço para a pose de ataque.
- A vista fechada da Floresta dos Ossos antecede a clareira distante. A exploração dos túmulos usa a vista do cemitério.
- Nas celas, os itens se alinham às ossadas, o prisioneiro se aproxima por trás das grades e o protagonista ocupa o primeiro plano, com escala maior nas celas largas. A pose de captura do Devorador inclui o prisioneiro.
- Na vista isométrica, o portão troca para a arte danificada no impacto do Devorador. Depois da última investida, o protagonista desvia e o Devorador diminui de escala ao cair até o fundo do fosso. As duas animações bloqueiam as ações até terminar. O retrato do Devorador permanece intacto durante toda a primeira campanha. O retrato queimado é exclusivo da segunda.
- As respostas da Máscara mudam de posição de uma pergunta para a seguinte. A ordem depende da semente da partida e fica estável ao redesenhar a pergunta. As opções ocupam uma coluna e a altura acompanha o maior texto da pergunta. Em retrato, a arte cede espaço às respostas. Em telas menores a lista rola.
- Desenvolvimento oferece Cenas por área, Itens aplicáveis e Estado, com protagonista, variação, rota, HP inicial e semente. Na lista de áreas, Trocar campanha alterna o catálogo. A segunda campanha permite configurar o histórico da vila. Configurar teste reabre o seletor durante a sessão. Iniciar teste cria um cenário em memória, e Voltar abre o menu principal.
- Desenvolvimento → Prévia de interface abre Vila Maldita, Máscara e Goblin pelas mesmas telas da campanha, em sessões de teste na memória.
- Desenvolvimento → Validação de combate abre Mago contra Espectro Maior ou Guerreiro contra Projeção Mortal na interface da campanha, em sessões de teste na memória.
- Na campanha, a chegada, a rua, as salas e os quartos da Vila Maldita usam a ilustração estática de cada cena. As cinco entradas usam pontos de investigação sobre a imagem e indicam revisitas.
- Desenvolvimento → Vila Maldita isométrica começa na trilha do portão, sobre o mesmo terreno que liga a entrada à rua. A câmera acompanha o protagonista de perto nas duas áreas. Na rua, Ver área enquadra as cinco portas numeradas e Explorar retoma o acompanhamento. Clique ou toque no piso ou use as setas para andar. Clique no losango para interagir ou pressione E na célula ou em uma célula adjacente.
- O chão da rua vem de um Tilemap isométrico. Os Rule Tiles de pedra, terra e grama escolhem variações e bordas conforme seus vizinhos. A área caminhável usa a grade de 10 × 10 e os obstáculos da cena.
- As cinco portas levam a interiores próprios. As casas 1 e 2 têm alçapões, a casa 4 tem um caldeirão investigável e as casas 3, 4 e 5 têm quartos. A sessão de teste preserva posições, revisitas e descobertas em memória.
- A prévia usa sprites iluminados pelo URP 2D em câmera ortográfica, com interface e marcadores no Canvas. Os losangos têm área de 44 × 44 px. O desfoque e o escurecimento seguem as faixas de terreno ao redor da área caminhável nos dois enquadramentos.
- Não mostrar valores iniciais antes de escolher Ver atributos. Confirmar troca de protagonista antes de substituir o checkpoint. O menu encerra a tentativa depois do cartão final. A captura na primeira campanha habilita continuar com o outro protagonista.

- Cartas usam a arte aberta em tela cheia, com texto digitado e paginado; a carta da missão fica acessível na vila e no inventário. A vista distante da ponte precede a investigação, e os conteúdos das gaiolas são sobrepostos ao fundo aberto. O Cristal destaca em azul a Chave Rubra e os equipamentos e habilidades compatíveis com a classe. A gaiola do escudo alterna entre corvo, escudo visível e restos após a coleta.
- No capítulo II da segunda campanha, as duas rotas mostram o arremesso pela Armadura Espectral. O Pátio usa a vista geral e depois aproxima a estátua. Nas Ruínas, a Dama flutua sobre o lago, os blocos convergem na clareira e a descida usa as duas vistas da escadaria em espiral.
- Objetos que o jogador coleta, move, revela ou altera usam sprites independentes, posicionados em runtime sobre a base do cenário. O estado da interação controla sua visibilidade. Quando houver oclusão, sobrepor a camada de primeiro plano à peça. Imagens de referência com fundo e objeto juntos ficam em `ArtSource`. O segundo caldeirão usa as duas artes existentes da mesma vista para mostrar a estaca antes e depois da coleta.
- Na primeira campanha, as cinco casas são os pontos de investigação na vila; a carta da missão é acessível pelo inventário, e o bilhete do equipamento só aparece para a classe compatível. No labirinto, túneis sem ramificação são percorridos automaticamente, mantendo o dano de cada trecho e exibindo a perda acumulada até a próxima escolha.
- O Morcego Primordial derruba o protagonista na ponte. A variante de equipamento seleciona a pose de queda e a pose deitada ao amanhecer. Nas escadarias os Espectros Médios descem, um deles para para falar e a onda do Espectro Maior derruba o herói de volta à área circular. A escala no pátio e na arena circular acompanha a distância do enquadramento.
- Fendas, labirinto, Serpentário, Prisão de Almas, sala de reunificação, biblioteca e relíquias usam as artes locais. Na Câmara, usar o suporte com a relíquia da classe enquanto a coleta estiver disponível e o suporte vazio nos demais estados. Os três desfechos do Guardião mantêm os diálogos e a recompensa condicionais.
- A porta da sala da águia usa recortes da vista fechada e revela o interior da Câmara. Na segunda campanha, as opções de entrada na Câmara e de descida à Prisão aparecem após a abertura, conforme a rota. A pilha da pose derrotada do Guardião fornece os recortes que se juntam sob a máscara e se dispersam após a vitória. Na via pragmática, a máscara se recolhe.
- A torre mostra o arco na chegada e preserva a imagem quadrada inteira. Em retrato, a área de ações cede espaço à cena. A parede plana tem cinco faixas numeradas da base ao topo, com três quadros e controles laterais em cada andar. A solução alinha Águia, Cordeiro e Leão no centro, de cima para baixo, com estrelas e linhas formando a moldura. A diagonal oposta usa a mesma arte virada no eixo vertical. A apresentação anima somente os andares movidos, mostra a passagem pela borda oposta e bloqueia ações até concluir o giro. Reiniciar puzzle retorna ao embaralhamento da semente da partida. A solução abre o portal após o giro. O modo Desenvolvimento dá acesso à base, aos quadros e ao portal.

- Ao atravessar o portal, a mão se aproxima por 1,8 s com os controles bloqueados. O preto cobre toda a interface antes de concluir o movimento e permanece até a entrada na Dimensão Passagem.
- Na Dimensão Passagem, os três esqueletos cercam o protagonista nas poses frontal, diagonal e lateral. Destacar o alvo selecionado e mostrar sua barra de HP. Na antecâmara, os frascos têm a mesma aparência e os dois controles somem após a escolha. O desfecho da primeira campanha mostra “O Fim?” antes de apresentar as ações.
- A Projeção Mortal sorteia uma mão a cada ataque para avançar em direção ao protagonista. Ao receber dano do protagonista, crânio e mãos assumem as poses de ferimento com um único indicador de dano sobre o crânio.
- Na segunda campanha, a aparição do Necromante estremece a cena. A captura suspende o cativo ao lado do Necromante. O sacrifício do herói usa 5 s de tela preta, feixe de luz, recuperação à vista e clarão branco. A revanche termina com o Necromante caído e um portal pálido.
- No retorno da Dimensão Passagem, as estátuas de `tower_of_doom` ocupam os dois lados do arco. O brilho violeta acompanha a estátua que fala. Ao fim do diálogo, o protagonista atravessa o arco com os olhos das estátuas apagados.
- No Recanto da Morte da primeira campanha, a voz permanece misteriosa até a aparição do Rei. Cada estátua aparece ao final do diálogo, no centro do círculo. O Cordeiro fica sobre quatro patas. A primeira forma surge entre chamas e pedras suspensas. A segunda se revela quando a sala rachada cede ao abismo, com marcas no chão e almas distantes.
- A entrada do Guardião no Bestiário exibe os atributos-base do asset. O HUD de combate mostra o HP efetivo do encontro.
- No capítulo III da segunda campanha, a Antessala alterna entrada frontal, câmara e vista do Cordeiro. O portal usa a cor da chave por cerca de 3 s. A abertura sem chave termina em clarão branco. As coletas dos caldeirões e das cavidades usam camadas próprias, com os pontos centrados sobre os objetos. Na Prisão, as grades passam à frente do primeiro protagonista ferido.
- No Cemitério da Luz, os sete cristais têm nome e som. A composição aceita até duas notas por posição, com confirmação e remoção da última posição. A reprodução de referência exige os seis fragmentos. Uma posição errada interrompe a reprodução e preserva o trecho correto.
- Na segunda campanha, o apoio dos personagens acompanha o piso da ilustração em cada vista. Poses aéreas ficam reservadas às aparições e quedas. Nas arenas, criaturas pequenas e o Colosso preservam a diferença de escala e os aliados têm posição própria entre o herói e o adversário.
- No capítulo I da segunda campanha, Charles fica junto ao caldeirão e o Vampiro aguarda na praça. O reencontro usa a pose do abraço. O Goblin fala fora de cena antes de aparecer junto ao corpo do primeiro. O Espectro emerge do túmulo, e a sopa e o cristal aparecem em vistas distintas.
- No Cemitério da Luz, a cabeça e os dois tentáculos do Kraken emergem após a melodia e têm poses de ataque e ferimento. A 5 HP, exibem a pose enfraquecida. Ao repelir o Kraken com o sino, as três partes submergem antes de revelar a ponte.
- O combate do Kraken exibe Tocar sino entre as ações. Durante o Lampejo Antigo, os rótulos ficam ofuscados e a ordem muda.
- O card após o recuo mostra os 2 XP e o fragmento do Amuleto da Legião. O inventário consulta o XP e a contagem de fragmentos do checkpoint.
- O inventário mostra as fontes de fragmentos e o estado do Amuleto da Legião. Uma entrada própria lista os aliados recrutados e suas fichas para o confronto final, inclusive quando o amuleto ainda está inativo.
- A confirmação da Ébano lista os fragmentos e aliados antes de consumir a chave. Na segunda forma, a convocação aparece quando os requisitos forem satisfeitos. A derrota na segunda campanha mostra “O Mal Triunfa” e a vitória oferece as duas ações escritas para a coroa.
- No Recanto da segunda campanha, os controles dos frascos ficam abaixo das mãos das estátuas. As aparições usam o centro do círculo após o diálogo. A transformação troca a sala rachada pela dimensão. A convocação mostra o amuleto e posiciona os aliados em duas fileiras. Os desfechos da coroa usam o recorte da pose de ativação, as formas do herói e do Rei e os sobreviventes registrados na batalha.
- Após o cartão final da segunda campanha, os créditos usam a tela de capítulo com rolagem vertical contínua. Arrastar, usar a roda ou navegar por Tab interrompe a rolagem automática. Os quatro recursos de áudio têm links e o botão Menu principal fica disponível durante a leitura.

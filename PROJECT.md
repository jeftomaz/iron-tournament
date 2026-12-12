# Iron Tournament

## Objetivo

RPG 2D de combate por turnos em Unity, com apresentação inspirada em RPGs 16-bit. A primeira campanha narrativa vai da Vila Maldita ao Recanto da Morte. A segunda começa com o outro protagonista e segue `StoryMode/Campanha 2A.md` no Obsidian e as notas vinculadas até as escolhas da coroa.

## Referência

- `../ironturn-exemplo/`: especificação funcional externa em Java; opcional para consulta e não versionada neste repositório. Suas regras serão revisadas, não portadas literalmente.
- `Assets/IronTournament/Art/Characters/`: sprites por personagem, separados entre poses estáticas e futuras animações.
- `Assets/IronTournament/Art/Backgrounds_new/`: cenários por área. A subpasta `classic_battle` reúne as arenas clássicas e `generation-metadata.json`.
- `Assets/IronTournament/Art/Objects/`: objetos e camadas interativas, com grupos para chaves, poções, quadros e fragmentos.
- Ao mover arte, preservar o `.meta` e atualizar caminhos usados pelo editor ou pelos testes. Recursos carregados pelo Unity via `Resources` ficam na hierarquia desse diretório.

## Stack

- Unity `6000.5.7f1`
- C#
- Projeto 2D pixel-perfect
- Interface de batalha em Unity UI (uGUI), na assembly `Presentation`; contratos dos componentes e decisões visuais em `UI_CONTRACTS.md`.
- GameCI executa testes EditMode e build WebGL em contêiner na pipeline do GitHub Actions
- Build Web para execução no navegador
- CI: testes EditMode e build WebGL usam GameCI em contêiner no runner hospedado Ubuntu, com `UNITY_LICENSE`, `UNITY_EMAIL` e `UNITY_PASSWORD` como secrets.

## Plataformas e telas

- Foco inicial: navegador mobile em `9:16`, com área de referência `360 × 640`.
- Desktop: navegador em `16:9`, com área de referência `1280 × 720`.
- Os cenários gerados usam formato quadrado (`1:1`), com uma única imagem compartilhada entre desktop e mobile. A distribuição de cenário e interface segue `UI_CONTRACTS.md`.
- A primeira publicação Web é cliente estático: multiplayer, autenticação e backend não fazem parte deste escopo.

## Configuração local

- Perfil local versionado: `Assets/Settings/Build Profiles/Web - Desktop - Development.asset`; usa a lista global de cenas e habilita Development.
- No editor e nas builds com Development Build, o menu principal abre o seletor Desenvolvimento da campanha. A build pública exclui o seletor e os ajustes de teste.
- `Data/Plugins/lib_burst_generated.*` são saídas geradas pelo Burst e permanecem locais, fora do controle de versão.

## Estrutura inicial

- `Core`: regras e estado de runtime sem referência ao Unity.
- `Content`: definições em `ScriptableObject` e referências de assets.
- `Presentation`: cenas, interface e reprodução de eventos.
- `ArtSource`: arquivos gerados e prévias ainda não normalizados para importação pelo Unity.
- `Tests/EditMode`: testes do núcleo sem carregar cenas.
- `Tests/PlayMode`: testes da apresentação carregando o menu e a cena de batalha.

## Mapa técnico

| Limite | Pode depender de | Responsabilidade e contrato |
|---|---|---|
| `Core` | .NET | Estado somente leitura, ações válidas e eventos do combate; sem `UnityEngine`. |
| `Content` | `Core`, Unity | `ScriptableObject`, validação e conversão para configurações puras do núcleo. |
| `Presentation` | `Core`, `Content`, Unity | Cenas, interface e reprodução de eventos; envia ações, sem calcular ou alterar o estado. |
| `Bootstrap` | `Core`, `Content`, `Presentation`, Unity | Cria a campanha pelo conteúdo e entrega cada batalha ativa ao apresentador; não contém regras. |
| `Tests/EditMode` | `Core` e/ou `Content` | Regras puras e contratos de mapeamento sem cenas. |
| CI | GitHub Actions, GameCI | Valida EditMode e o build WebGL em contêineres Linux. |

- Dependências seguem `Content -> Core` e `Presentation -> Content/Core`; referências circulares não são aceitas.
- A fronteira pública é `ação -> Core -> estado/eventos`: adaptadores convertem conteúdo na inicialização e a interface apenas apresenta a resposta.
- O bootstrap fornece cada batalha via `IBattle` ao apresentador da cena; `Presentation` não instancia o núcleo com atributos, campanha ou fonte aleatória próprios. Detalhes da ligação em `UI_CONTRACTS.md`.
- `StoryProof` é a entrada do build da prova; `MainMenu` e `Battle` preservam a demonstração clássica. Na demonstração clássica, `MainMenu` carrega `Battle`; a cena de batalha concentra as variantes visuais dos encontros, enquanto definições e regras permanecem em `Content/Core`.
- Estado restaurável e fonte aleatória são isolados para que a reversão não retroceda a sequência aleatória.
- Mudanças de assemblies, contratos públicos e implementações dependentes podem integrar a mesma entrega coesa, com revisão da fronteira.

## Premissas confirmadas

- Combates sequenciais, inicialmente `1 x 1`.
- A campanha segue a ordem fixa: Goblin, Esqueleto, Cavaleiro, Lobisomem, Vampiro, Necromante e Rei Demônio.
- Cada inimigo tem atributos-base canônicos; ao criar o encontro, HP, ATK e DEF efetivos variam independentemente em ±15% e permanecem fixos até seu encerramento.
- Variação de dano, crítico, penetração e drops também permanecem probabilísticos.
- Regras de combate independentes da interface e das animações.
- Animações usam sequências de sprites configuradas por estado semântico na `Presentation`; estados ausentes mantêm o sprite estático ou o idle disponível, sem alterar o `Core`.
- Configurações em `ScriptableObject`; estado da partida em objetos de runtime.
- O núcleo deve ser testável sem carregar cenas.
- O protótipo Java é referência de design, não fonte de verdade para comportamentos defeituosos.

## Decisões confirmadas

- O Mago mantém `Reverter Turno` e `Reverter Batalha`, com uma carga compartilhada por encontro e sem gastar turno.
- `Reverter Turno` retorna ao início da vez anterior do Mago e devolve imediatamente o controle a ele; toda a rodada desfeita é restaurada.
- `Reverter Batalha` retorna ao estado de entrada do encontro. Ambas as reversões restauram o estado integral, mas não a sequência aleatória, e ficam indisponíveis após a morte.
- Arquitetura idiomática para Unity, sem preservar os padrões GoF apenas por equivalência acadêmica.
- Primeiro marco: Guerreiro contra Goblin, com fluxo completo e testes.
- A entrega navegável usa a primeira campanha em WebGL. O workflow Unity CI publica no GitHub Pages por execução manual na main com os testes e o build aprovados.
- O Render é um destino opcional de publicação estática do WebGL compilado no GitHub Actions. A configuração operacional está no `README.md`.
- O golpe de cada inimigo varia ±20% sobre o ATK antes da DEF (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Vampiro, Necromante e Rei Demônio entram em fúria uma vez por encontro: no turno do inimigo com HP ≤ 30%, em vez de atacar, reduzem o HP do herói a 30% do máximo, se estiver acima (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Defender: a DEF efetiva vira `ceil(DEF × 1,5)` durante a próxima ação inimiga e o inimigo sofre 4 de dano direto (definido na revisão do PR #6; confirmado por João Lucas, 2026-10-04).
- Manto de Chamas: quando equipado pelo Mago, causa 5 de dano direto ao inimigo ao término de cada turno que consome ação, seja do Mago ou do inimigo; ações sem consumo de turno não o disparam (confirmado no IronTurn, 2026-10-04).
- Após cada vitória que não é a última, a campanha sorteia dois saques distintos pelos pesos de `DATA_MODEL.md`.
- Pergaminho Misterioso: com HP ≤ 30%, cura 50% do HP máximo e gasta o turno (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Manto de Chamas: não volta a ser oferecido a quem já o tem (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Chifre da Irmandade: armar gasta o turno; o próximo golpe letal é interceptado por um golpe de 30 + ATK do Mago; se o inimigo cair, o HP do Mago sobe a 30% do máximo, senão fica em 1 (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Modo inimigo: o inimigo escolhido joga com seus atributos-base e enfrenta um oponente sorteado por tier (Goblin/Esqueleto, Cavaleiro/Lobisomem, Vampiro/Necromante), sem repetir o escolhido; antes do chefe escolhe 1 de 3 itens base; o chefe é o snapshot final de uma classe concluída, sorteada, sem variação nem fúria (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Fúria do herói no modo inimigo: com HP ≤ 30%, vira a única ação, gasta o turno e reduz o oponente a 30% do HP máximo, uma vez por encontro (decisão de João Lucas, 2026-10-04, a partir do protótipo).
- Vampiro e Necromante, como heróis do modo inimigo, atacam ignorando a DEF; os demais usam o ataque físico com crítico e penetração (decisão de João Lucas, 2026-10-04, a partir do protótipo).

## Restrições

- No Recanto, seguir as notas de encontro do Obsidian. A primeira campanha termina em “O Fim?” após a captura. A segunda registra a vitória após o confronto com o Rei e oferece as decisões escritas para a coroa.
- Reutilizar a arte existente, inclusive por composição, recorte ou animação. Criar peças novas somente quando houver necessidade identificada. Se a arte necessária ainda estiver pendente, usar placeholder com o nome do objeto.
- Não instalar dependências sem aprovação.
- Não colocar regras de combate em componentes de UI ou animação.
- Na prova narrativa, manter a proporção dos sprites e ajustar o enquadramento por cena, com perspectiva virtual como referência.

## Colaboração

| Membro | Entregas próprias | Limite de responsabilidade |
|---|---|---|
| Jeferson Tomaz | Arquitetura entre assemblies, tipos de `Content`, adaptação `Content -> Core`, bootstrap, persistência Web, CI, build WebGL e integração da `main` | Não implementa regra de combate na integração nem comportamento visual nos adaptadores |
| João Lucas | Estado e regras puras do `Core`, fluxo de turnos, aleatoriedade injetável, Guerreiro, Mago, reversão, inimigos, itens, drops, campanha, modo inimigo e testes EditMode | Não referencia `UnityEngine`, cenas, animações ou componentes de UI |
| João Pedro | Cenas, prefabs, assets configurados, layouts mobile/desktop, HUD, menus, apresentação dos eventos, animações, áudio e testes PlayMode da interface | Não calcula resultados nem altera diretamente o estado de batalha |

### Contrato de integração

- João Lucas expõe estado somente leitura, ações válidas e eventos resultantes; João Pedro envia apenas a escolha do jogador e apresenta a resposta.
- Jeferson define e revisa as fronteiras públicas entre `Core`, `Content` e `Presentation`; contratos e implementações relacionadas podem compartilhar a PR da entrega.
- João Pedro instancia os `ScriptableObject`; Jeferson mantém seus tipos e validação; João Lucas define quais valores o núcleo requer.
- Testes EditMode das regras pertencem a João Lucas; testes PlayMode e evidência visual pertencem a João Pedro; Jeferson mantém a execução de ambos na CI.
- O fluxo Git, os gates de integração e a validação local seguem `AGENTS.md`; Jeferson integra a `main` somente depois de revisar base, escopo e checks do PR.
- O estado visual é acompanhado localmente pelo Unity Editor, em Play Mode, nas janelas Game, Scene e Inspector.

## CI

- Toda PR executa o check `policy`, sem secrets, para validar destino `main`, base atualizada, ausência de empilhamento e declaração de tarefa única.
- Os runners hospedados `ubuntu-latest` executam os contêineres GameCI para testes EditMode e build WebGL.
- O runner macOS e a sessão do Unity Hub não são dependências da CI; ficam disponíveis apenas para desenvolvimento local.
- Cada job restaura e salva somente `Library`, com chave separada por alvo, sistema e fontes/configuração do Unity; a primeira execução continua fria.
- Toda PR interna executa EditMode e PlayMode. O build WebGL roda em paralelo para mudanças de cenas, configuração, pacotes, plugins, assemblies, ferramentas de editor ou pipeline; também pode ser iniciado manualmente para a entrega final. O check `build` informa quando não houve build. PRs de forks executam somente `policy`, sem GameCI, cache ou secrets, e precisam ser reproduzidas numa branch interna criada da `main` antes do merge.
- A `main` só recebe código já validado pela PR atualizada; novas pushes na mesma PR cancelam a execução anterior.

## Segurança do repositório público

- Segredos ficam somente em GitHub Actions Secrets; nunca em arquivos, logs, exemplos ou histórico Git.
- A licença Personal e as credenciais da conta Unity ficam exclusivamente nos secrets `UNITY_LICENSE`, `UNITY_EMAIL` e `UNITY_PASSWORD`; nunca em arquivo versionado, log ou artefato.
- O runner atende somente este repositório e código de colaboradores confiáveis; PRs de forks não executam CI nele.
- A cache não inclui arquivos de credencial, artefatos ou secrets: apenas o diretório transitório `Library` do Unity.
- Código vindo de fork só entra após revisão e validação completa numa branch interna confiável.
- Antes do merge, revisar o diff e a saída da CI para detectar chaves, tokens ou dados pessoais.

## Planejamento técnico da exploração 2D Top-down

Viabilidade alta na base Unity atual. A visão 3/4 vem dos sprites sobre uma grade ortogonal em XY, com câmera ortográfica, pixel art e movimento em quatro direções. As duas campanhas fornecem a narrativa e o combate por turnos para a nova exploração.

| Reaproveitamento | Escopo |
|---|---|
| Integral | `Core` com `Battle`, `StoryRun`, encontros, inventário e progressão. `StoryContent`, assets de conteúdo, checkpoint local, interface de batalha, trilha e pipeline WebGL como base. |
| Com adaptação | Sprites direcionais, objetos e efeitos compatíveis com a escala do mapa. Fundos estáticos servem de referência para os tiles. `Bootstrap` liga os pontos de entrada, saídas e encontros ao fluxo narrativo existente. `Presentation` reutiliza HUD, diálogo e feedback onde couber. |
| Específico do projeto | Controle cardinal e alvos de interação, mapas e prefabs de portas e NPCs, transições com pontos de entrada e integração de escolhas e puzzles às regras de campanha. Validar IDs de destino e ações permitidas antes de alterar `StoryRun`. |

- Organização prevista: regras puras em `Runtime/Core`, definições serializadas em `Runtime/Content`, componentes de exploração em `Runtime/Presentation/Exploration` e integração em `Runtime/Bootstrap`. Usar prefabs para personagens, portas e objetos interativos e ScriptableObjects para definições reutilizadas.
- Base já instalada: Unity 6, C#, URP 2D, Tilemap, Tilemap Extras para Rule Tiles e Pixel Perfect. Usar Rigidbody2D e Collider2D do Unity, com TilemapCollider2D e CompositeCollider2D no cenário. Os pacotes instalados seguem a [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) ou a [Unity Package Distribution License](https://unity.com/legal/licenses/Unity_Package_Distribution_License), conforme o pacote.
- Candidatos para o piloto: Input System 1.20.1 para teclado e toque e Cinemachine 3.1.8 para acompanhamento e transições com Pixel Perfect do URP. Validar a convivência com o input legado da interface. [Input System](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.inputsystem.html) · [Cinemachine](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.cinemachine.html) · [Pixel Perfect](https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/2d-urp/2d-pixelperfect/configure)
- Para animação cardinal, começar com Animator e sprites existentes. Avaliar 2D Animation 15.1.0 se houver rig e 2D Aseprite Importer 5.0.3 se o fluxo usar arquivos `.aseprite`. [2D Animation](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.2d.animation.html) · [2D Aseprite Importer](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.2d.aseprite.html)
- Topdown2dTemplate é um projeto Unreal Engine com arquivo `.uproject`. O README permite uso comercial e serve de referência para o fluxo de exploração. A base técnica do piloto vem dos componentes nativos do Unity. [Topdown2dTemplate](https://github.com/BobaPho/Topdown2dTemplate)
- Tiled é um editor externo GPL. SuperTiled2Unity usa licença MIT e a tag v2.3.0 é de abril de 2025. Avaliar o par se o Tilemap nativo limitar a produção. Confirmar reimportação de mapas e build WebGL no editor do projeto. [Licenças do Tiled](https://github.com/mapeditor/tiled/blob/master/COPYING) · [SuperTiled2Unity](https://github.com/Seanba/SuperTiled2Unity) · [Tags do importador](https://github.com/Seanba/SuperTiled2Unity/tags)
- Yarn Spinner 3 tem integração MIT e documenta suporte ao Unity 2022.3 ou posterior. Provar um diálogo com escolha e evento no WebGL. Manter a progressão em `StoryRun` e ligar o diálogo por um adaptador com comandos explícitos. [Compatibilidade](https://docs.yarnspinner.dev/yarn-spinner-for-unity/overview) · [Licença e código](https://github.com/YarnSpinnerTool/YarnSpinner-Unity)
- Antes de adotar pacotes, conferir versões, manutenção, licença e avisos de terceiros, fixar as versões aprovadas e testar com o editor do projeto e o WebGL. Validar o piloto em 360 × 640 e 1280 × 720 antes de expandir o conteúdo.

## Prova narrativa

- Cena: `Assets/Scenes/StoryProof.unity`; executar por `Iron Tournament > Play story proof`.
- Fluxo: seleção com consulta de atributos, introdução, vila distante, cinco casas embaralhadas com quartos, três oportunidades de resgate, Goblin, diálogo, um saque entre dois e Cristal apenas quando a criança salva recebe comida.
- Continuação: floresta fria, seis túmulos, Esqueleto, carta, saque, visão do castelo e retorno opcional aos túmulos restantes. Com Cristal, o Esqueleto ocupa sozinho o túmulo vazio; sem Cristal, surge entre a 4ª e a 6ª abertura inédita, substituindo o conteúdo desse túmulo.
- `StoryRun` valida exploração, inventário e checkpoints no `Core`; `StoryEncounter` reaproveita `Battle` e `DropTable`. A apresentação envia escolhas e reproduz eventos, sem calcular dano.
- `StorySaveStore` mantém um checkpoint local com dois slots alternados e checksum; carregar durante combate reinicia o encontro com a mesma configuração, não o turno intermediário. No navegador, o progresso pertence à origem e ao perfil usados, sem sincronização entre dispositivos.
- A campanha narrativa e a demonstração clássica têm sequências de encontros próprias. A narrativa usa o Bestiário como referência e registra a calibração do Guardião e do Rei Demônio em `DATA_MODEL.md`.
- Arte recebida é referenciada sem sobrescrever PNGs. Sprites recortados por alpha ficam em assets derivados; poses mantêm proporção. Itens usam nomes/descrições na interface enquanto sua arte específica não estiver integrada.
- A prova usa `opening_title_image`, narração inicial sobre preto, a faixa de contexto para diálogos e descrições, com os close-ups disponíveis, barras de HP e sons; a interface usa sprites CC0.
- Continuação autorizada: Ponte das Dores, Pátio dos Caídos, Antessala Efêmera e Salão Carnal. Caminhos ainda não definidos são bloqueados com aviso de desenvolvimento.
- A queda da ponte inicia o caminho B até o Guardião e a saída da Câmara das Relíquias, que leva à torre. Depois da Biblioteca Viva, o caminho A pode passar pela Câmara com a Chave Áurea ou seguir diretamente à torre com a Virente.
- A porta sem chave retorna ao início da Floresta dos Ossos, revertendo o progresso posterior ao Goblin e preservando a posição das gaiolas da campanha. A chave rubra abre o salão e permanece até a coleta da púrpura; revisitas preservam o estado do salão.
- No salão, a aparição do Lobisomem é garantida após a investigação de todos os caldeirões.
- Contrato da continuação: o `Core` valida escolhas de exploração e mantém distribuição das gaiolas, objetos recolhidos, chaves, visitas, encontros e estado do salão; a `Presentation` apenas envia escolhas e apresenta resultados. Os novos encontros reutilizam o combate e preservam recursos do protagonista.
- O checkpoint deve validar os novos estados, preservar a configuração de cada encontro e aceitar saves anteriores válidos. O retorno pela porta restaura um estado registrado após o Goblin, sem alterar a distribuição das gaiolas da tentativa; a reversão de combate continua limitada ao encontro e não restaura a sequência aleatória.
- O estado após o Goblin deve incluir vida, atributos, efeitos, consumíveis e saque, e ser independente dos estados posteriores. O retorno remove progresso e recompensas obtidos na floresta e depois dela; a distribuição das gaiolas fica fora desse estado restaurado.
- Gaiolas e caldeirões distinguem posição, conteúdo, investigação e coleta; os itens coletados e o desfecho do Lobisomem não são recriados ao revisitar o salão.

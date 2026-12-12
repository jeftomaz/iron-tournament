# Roadmap

Responsáveis: `JT` Jeferson Tomaz, `JL` João Lucas, `JP` João Pedro. Itens relacionados podem formar uma entrega coesa na mesma PR.

## Fase 0 — Base do projeto

- `done` `JT` Inicializar Unity, assemblies `Core/Content/Presentation`, testes EditMode e pipeline WebGL.
- `done` `JP` Criar cenários estáticos de batalha para heróis e inimigos; a integração no Unity permanece pendente.
- `done` `JT` Proteger a `main` com PR obrigatória e checks de testes EditMode e build WebGL em contêiner GameCI.
- `done` `JT` Definir tipos de `Content`, validadores e adaptação para os modelos puros do `Core`.
- `doing` `JT` Manter o mapa de arquitetura, contratos e decisões estruturais para a integração e a entrega final.
- `done` `JL` Implementar contratos fundamentais: estados, fases, ações, eventos, resultados e fonte aleatória injetável.
- `done` `JP` Preparar cena-base, importação pixel-perfect, prefab compartilhado dos combatentes e composições `360x640` e `1280x720`.

## Fase 1 — Vertical Guerreiro x Goblin

- `done` `JL` Implementar ataque físico, defesa temporária, reflexão, crítico de 7%, penetração de 10%, resposta do Goblin, vitória e derrota; cobrir regras e extremos em EditMode.
- `done` `JP` Completar apresentação Guerreiro/Goblin: componentes, ligação ao `IBattle`, assets de conteúdo e cena no build preparados.
- `done` `JT` Compor configurações Guerreiro/Goblin, ligar cena ao núcleo e validar o fluxo na CI e no build WebGL.

## Fase 2 — Mago e reversão

- `done` `JL` Implementar ataque que ignora defesa, carga compartilhada por encontro, snapshots completos de turno/batalha e continuidade da aleatoriedade; testar ataque A, resposta B, reversão para antes de A e nova escolha do Mago.
- `done` `JL` Cobrir por testes a restauração de HP, atributos, efeitos, consumíveis, fase, flags e histórico, além da proibição após morte.
- `done` `JP` Apresentar Mago contra os seis inimigos na cena compartilhada, com ataque mágico, as duas reversões, cancelamento dos efeitos desfeitos e retorno imediato do controle.
- `todo` `JT` Integrar os checkpoints à `Presentation` e revisar isolamento entre estado restaurável e fonte aleatória.

## Fase 3 — Campanha, inimigos e itens

- `done` `JT` Definir contratos e dados opcionais da segunda fase do Rei Demônio.
- `done` `JL` Integrar a transição para a segunda fase do Rei, preservando HP e fúria, sem experiência nem saque entre fases.
- `done` `JL` Implementar a sequência fixa dos sete inimigos, variação de ±15% nos atributos por encontro, variação de dano, fúria de Vampiro/Necromante/Rei Demônio e transição entre encontros.
- `done` `JL` Implementar drops ponderados, escolha entre dois tipos distintos, melhorias permanentes e itens exclusivos: Pergaminho, Manto de Chamas (5 de dano direto após cada turno que consome ação, de qualquer lado) e Chifre da Irmandade.
- `done` `JP` Configurar assets dos sete inimigos, incluindo o Cavaleiro, e reutilizar a cena compartilhada para transição e escolha de saque.
- `done` `JT` Criar e validar os assets `ScriptableObject` canônicos, garantindo Mago equipado com 30 ATK e faixas válidas para a variação dos inimigos.
- `done` `JT` Integrar `CampaignRun` à cena: campanha linear, troca de encontro, escolha de saque e encerramento após o Rei Demônio.
- `done` `JT` Criar tela inicial com regras, objetivo, desafios e entrada para a campanha.

## Fase 4 — Progresso e modo inimigo

- `done` `JL` Implementar `ProgressData`, conclusão por classe, desbloqueio após Guerreiro e Mago, snapshot final com melhorias e regras do modo inimigo por tiers.
- `todo` `JT` Implementar save local versionado, validação de faixas, escrita atômica compatível com WebGL e testes de corrupção/migração.
- `todo` `JP` Implementar seleção de classe, indicadores de progresso, desbloqueio, seleção de inimigo, drop pré-boss e apresentação do herói final.
- `todo` `JT` Integrar campanha, persistência e modo inimigo sem expor save ou alteração de estado pela UI.

## Fase 5 — Fechamento

- `done` `JT` Refinar o menu demonstrável e apresentar, sem sobreposição, os efeitos dos dois itens oferecidos após cada vitória.
- `todo` `JP` Refinar a escala dos personagens na demonstração clássica após a limpeza das branches, com proporções-base e redução por perspectiva.
- `doing` `JP` Completar arte, animações, áudio e testes PlayMode; anexar evidência visual mobile/desktop aos PRs.
- `done` `JL` Executar testes de regressão e ajustar balanceamento apenas por valores canônicos aprovados.
- `done` `JT` Publicar a primeira campanha no GitHub Pages e validar a compilação em Chrome desktop e retrato emulado.
- `doing` Validar a primeira publicação WebGL no Render em desktop e mobile.
- `todo` `JT` Após a publicação das alterações acumuladas, medir etapas e cache do build Unity/WebGL para identificar o custo necessário e possíveis falhas de desenvolvimento ou CI.
- `done` `JT` Versionar o perfil Web de desenvolvimento e as configurações Unity/URP locais para reprodução em outras máquinas.

## Entrega acadêmica — primeira campanha

- `todo` Testar a versão Web pública da Vila Maldita ao cartão **O Fim?**, incluindo bifurcações, as duas classes e a retomada de checkpoint. Corrigir bloqueios encontrados, republicar e repetir os trechos afetados.
- `done` Detalhar no PDF o quebra-cabeça da torre e as condições de vitória, derrota e retomada no Recanto da Morte.
- `done` Explicar em `Battle.Revert` por que a carga é consumida após restaurar o snapshot e por que a sequência aleatória continua avançando.
- `todo` Ensaiar e gravar a defesa de cinco minutos com pitch, escolhas de design e gameplay da versão pública. Revisar as perguntas técnicas do roteiro e conferir o acesso à gravação.
- `todo` Confirmar a data da prova e o canal de entrega. Designar um integrante para enviar o PDF e os links do GitHub e do GitHub Pages no ZIP ou formulário, conforme orientação da disciplina.

## Prova narrativa — vila e Goblin

- `doing` Avaliar o redesenho em Desenvolvimento → Prévia de interface com Vila Maldita, Máscara e Goblin.
- `done` Integrar e enquadrar as arenas de todos os encontros jogáveis da primeira campanha.
- `done` Restaurar os fundos estáticos da Vila Maldita na campanha padrão.
- `done` `JT` Entregar prova isolada em StoryProof com seleção, cenários quadrados, exploração/itens, três desfechos, combate existente, saque e checkpoint; testes e build WebGL aprovados, revisão funcional no navegador.
- `done` `JP` Recuperar a prévia aprovada de abertura, menus, diálogos, indicadores e efeitos, substituindo a interface restrita por assets redistribuíveis.
- `done` `JT` Continuar a prova até o encerramento do encontro com o Esqueleto, com túmulos, combate, carta, saque e checkpoint.

- `done` `JP` Aproximar molduras e botões da prévia original com pacote redistribuível; validar visualmente.
- `done` `JT` Destacar cartas e perigo do Esqueleto com o Cristal do Destino no cemitério.
- `done` `JP` Conciliar as artes locais da vila e floresta com o fluxo de túmulos e pós-vitória integrado.
- `done` `JP` Aplicar a composição de referência ao encontro do Goblin e reutilizar a faixa contextual e o feedback de dano na prova narrativa.
- `done` `JP` Refinar a abertura, a largura dos fundos em retrato e a paginação das falas.

## Exploração 2D Top-down

- `done` Avaliar viabilidade e reorganizar o planejamento técnico.
- `done` Retirar a prévia isométrica de Desenvolvimento e seus recursos exclusivos.
- `todo` Validar as versões e licenças dos pacotes candidatos antes de configurar o piloto.
- `todo` Prototipar a rua e um interior da Vila Maldita com Tilemaps, movimento cardinal, câmera e colisões.
- `todo` Ligar portas, investigação, um NPC com escolha e um puzzle ao estado narrativo.
- `todo` Validar teclado e toque, câmera, retorno pelo checkpoint e encontro por turnos em PlayMode e WebGL nas duas proporções de referência.

## Prova narrativa — caminhos A e B

- `done` `JT` Agilizar validação e integração por entregas coesas.
- `done` `JL` Implementar e validar os equipamentos da ponte no núcleo de combate.
- `done` `JL` Implementar e validar o estado da exploração da Ponte das Dores.
- `done` `JT` Implementar o retorno temporal ao estado após o Goblin.
- `done` `JT` Preparar o encontro com o Cavaleiro, preservando recursos e equipamentos.
- `doing` `JP` Concluir revisão visual em desktop e arte própria para as sete gaiolas e habilidades da ponte.
- `done` `JT` Completar os contratos e a jornada até o encerramento do Salão Carnal.
- `done` `JL` Implementar exploração e encontros dos caminhos A e B até a Câmara das Relíquias.
- `done` `JP` Integrar as vistas da Antessala Efêmera às conversas e passagens.
- `done` `JP` Compor a queda da ponte, o lago, as escadarias e os encontros abertos com as poses e escalas do roteiro.
- `done` `JP` Mostrar no mapa parcial do Labirinto de Mentes a posição atual e as passagens já percorridas.
- `done` `JT` Abrir cenas diretamente em modo de desenvolvimento e configurar o estado inicial de teste.
- `doing` `JT` Validar build WebGL e integrar a jornada até o encerramento da Câmara das Relíquias.
- `done` Implementar o acesso à Torre da Perdição, o quebra-cabeça dos cinco andares e a abertura do portal.
- `done` Aplicar a matriz de movimentos da torre e embaralhar a partir da solução, a cinco movimentos do portal, com opção de reinício.
- `done` Completar a Dimensão Passagem e o Recanto da Morte, incluindo o atalho da Chave Ébano e os dois desfechos.

## Balanceamento das campanhas narrativas

Referências no Obsidian: `Protagonistas`, `Inimigos (Bestiário)`, `Looting` e notas dos encontros.

- `done` Atualizar as fichas de Guerreiro, Mago e inimigos das duas campanhas. Aplicar a fórmula de dano com DEF e penetração, mínimo de 1 por acerto, e os novos gatilhos e bônus de Fúria B/A.
- `todo` Substituir os ganhos fixos por vitória por XP e patamares de HP/ATQ/DEF em 2, 4, 7 e 11 XP. Conceder XP uma vez por encontro superado conforme o Bestiário e zero por desvio. Preservar XP e recompensas ao retomar checkpoints e restaurar o estado anterior no retorno temporal.
- `done` Armazenar Poção de Cura e Elixir da Vida do saque narrativo. Permitir uso no inventário, com custo de uma ação durante o combate.
- `todo` Rever os ganhos de saque de +4/+6, limitados separadamente a +8 ATQ e +8 DEF por campanha. Atualizar a exibição de atributos, XP e efeitos na seleção, no HUD, no Bestiário e no inventário.
- `done` Aplicar os efeitos e recargas de Rajada de Gelo, Relâmpago Arcano e Riposta Secreta.
- `todo` Definir onde Confusão Espacial e Trovão Metálico são aprendidos antes de ligar essas habilidades.
- `done` Aplicar os efeitos revisados do Amuleto Ametista, Escudo Espelho e relíquias na campanha narrativa.
- `done` Aplicar a sucção de vida do Vampiro e do Vampiro Primordial.
- `done` Aplicar o veneno do Serpentário por três rodadas e os bônus de ATQ do Guardião por desfecho.
- `todo` Validar as duas classes e as rotas com e sem desvios, incluindo o preparo por XP na entrada do Recanto, a retomada de checkpoints anteriores e a consistência entre combate e interface.

## Ajustes da primeira campanha

- `done` Animar a abertura da porta da sala da águia e a montagem e dispersão das peças do Guardião com a arte existente.
- `done` Exibir as respostas completas ao Guardião em retrato e paisagem, inclusive com Texto grande.
- `done` Revisar a escala dos inimigos nas arenas e ampliar o Guardião para 1,4 vez o tamanho anterior.
- `done` Destacar, em um card compacto, os ganhos de cada item recolhido e da experiência de batalha.
- `done` Alongar a animação da mão do portal e escurecer totalmente a tela pouco antes de ela cobrir a visão.
- `done` Sortear qual mão da Projeção Mortal executa cada ataque e fazer as mãos reagirem aos golpes do protagonista.
- `done` Usar as estátuas da pasta `tower_of_doom` no retorno da Dimensão Passagem.
- `done` Mostrar as estátuas e ambas as formas do Rei Demônio no Recanto antes de transitar para suas arenas de combate.
- `done` Refinar as animações e transições de tela da campanha.
- `done` Recalibrar as proporções dos personagens e dos itens da Prisão de Almas, das celas à arena. Animar o impacto no portão, a esquiva e a queda no fosso.
- `done` Consultar o roteiro do Obsidian e aplicar os atributos do Guardião conforme as respostas do protagonista.
- `done` Revisar a progressão por vitória para preparar o protagonista para o próximo encontro. Definir quais combates podem ser pulados e validar a dificuldade das rotas que abrem mão da experiência correspondente.
- `done` Rebalancear Guardião e Rei Demônio junto à progressão. Testar primeiro ajustes de HP para alongar os duelos, depois calibrar ATQ, DEF e modificadores para aliviar o Guardião e tornar o Rei mais exigente.
- `done` Na primeira campanha, a captura conclui a jornada ao cair na segunda forma ou atingir o selo de 126 HP. Derrotas anteriores permitem repetir o encontro. O roteiro 1.8 mantém o HP entre formas.
- `done` Aplicar Espelho Maligno, Reflexo da Morte, Restrição Real e Absorção Vital no Recanto.

## Segunda campanha

- `done` Oferecer continuação com o outro protagonista ou retorno ao menu após concluir a primeira campanha.
- `done` Disponibilizar no Desenvolvimento o seletor das duas campanhas e atalhos para as cenas jogáveis da segunda.
- `done` Implementar as variações da vila, da floresta e da ponte e os trechos escritos até a decisão Áurea/Ébano e a aparição do Kraken de Cristal.
- `doing` Revisar o capítulo I da segunda campanha do início à saída da clareira. Ajustes aplicados na vila, nos encontros e nos túmulos. Falta verificar em PlayMode em retrato e paisagem.
- `doing` Revisar o capítulo II da segunda campanha da Ponte das Dores às saídas das rotas A e B. Cenas e coletas ajustadas, com validação em PlayMode pendente.
- `doing` Revisar o capítulo III da segunda campanha nas rotas 3A e 3B. Conferir a travessia, os encontros e a leitura dos pontos em PlayMode em retrato e paisagem. Definir quais equipamentos o Rei retira do primeiro protagonista antes de transferir seus itens para o combate na Prisão.
- `doing` Revisar o capítulo IV da segunda campanha da sala da águia ao retorno à torre. Ajustes aplicados. Conferir as duas rotas e os sacrifícios em PlayMode em retrato e paisagem.
- `doing` Revisar o capítulo V da segunda campanha. Conferir em PlayMode a antecâmara, as duas formas, a Ébano, a convocação e os desfechos. Confirmar a pose do Cordeiro e o momento da convocação diante das divergências entre as notas do Obsidian.
- `done` Integrar as poses da cabeça e dos tentáculos de `Assets/IronTournament/Art/Characters/Crystal_Kraken` à aparição, ao combate e ao recuo. Usar o cenário das Profundezas Sombrias e abrir a ponte de cristal após repelir o Kraken. Validar composição em retrato e paisagem.
- `done` Validar o Lampejo Antigo, o sino que consome turno e o limite de 5 HP. Corrigir a regeneração para 25% do HP máximo quando outra ação é usada no limite. Conceder 2 XP e o fragmento da rota B ao repelir o Kraken.
- `done` Registrar as fontes de fragmentos por rota e ativar o Amuleto da Legião com dois fragmentos. Persistir recrutamento separadamente e aplicar as condições e fichas de Vampiro, Lobisomem e Dama do Lago.
- `done` Distribuir os seis fragmentos da Melodia Anciã e consultar as notas no inventário.
- `done` Ligar a ponte de cristal e a Áurea à Prisão de Almas e à Câmara das Relíquias. Usar Alva para resgatar o primeiro protagonista, com Pergaminho ou Chifre conforme a classe.
- `done` Mostrar fragmentos e aliados antes de confirmar a Ébano. Levar direto à primeira forma do Rei, sem retorno e com desfecho exclusivo **O Mal Triunfa**.
- `done` Ligar a Câmara, a Torre, os dois duelos do Necromante e as escolhas do sacrifício até o Recanto.
- `done` Convocar a Legião abaixo de 30% do HP do herói na segunda forma, com dois fragmentos e a Gema da União. Dois aliados juntos quebram o selo. Ligar executar o Rei e tomar a coroa.
- `done` Exibir os créditos do Obsidian em rolagem vertical depois do cartão final da segunda campanha.
- `done` Aplicar a trilha original com repetição e transições por área e evento, do reencontro na vila aos créditos.
- `done` Ligar o encontro solo com o Vampiro Primordial após queimar o Lobisomem e retomar checkpoints deixados na estante.
- `done` Recrutar o Espírito do Cavaleiro ao libertá-lo após a Armadura Espectral e o Guardião após vencer no caminho justo.
- `todo` Preparar os sprites isolados do corvo, Escudo Espelho, Amuleto Ametista, Armadura de Excelsior e Grimório do Apocalipse.
- `doing` Compor investigação e coleta com camadas nas cenas das duas campanhas. As cenas jogáveis com sprites disponíveis já os exibem separadamente. Substituir os marcadores de arte pendentes nas gaiolas.
- `todo` Revisar a arte do Morcego Primordial e compor as aparições restantes.
- `todo` Validar a build WebGL completa, do início aos créditos, pelas duas rotas principais e pelo atalho da Ébano.

## Melhorias futuras — não prioritárias

- `done` `JP` Remover o texto redundante acima da vista inicial da vila.
- `done` Substituir o som dos botões e integrar efeitos de interação, ambientação e combate.
- `done` `JP` Aplicar fogo, gelo, brilho, onda de choque e respingo com [PVFX Foundry, CC0](https://nerijs.itch.io/pvfx-foundry) na prova narrativa.
- `done` `JP` Validar visualmente o inventário com abas, detalhes e ações contextuais em mobile e desktop.
- `done` Unificar a tipografia, ampliar a barra lateral no desktop e incluir a opção Texto grande.
- `done` Aplicar a identidade visual de ferro e bronze à campanha e à demonstração clássica.
- `done` Aplicar os efeitos de combate dos itens lendários nos encontros posteriores à Câmara das Relíquias.

- `done` `JT` Atualizar os atributos dos assets canônicos e preservar checkpoints narrativos anteriores.
- `done` `JL` Aplicar ganhos fixos por vitória no núcleo da primeira campanha do caminho principal, adicionais ao saque; o Rei não concede ganho.
- `done` `JP` Apresentar a experiência de batalha junto ao saque na demonstração clássica e na prova narrativa.
- `done` `JT` Corrigir a condição do pre-commit para validar Unity também em commits com listas grandes de arquivos; autorizado pelo usuário.
- `done` `JP` Corrigir o corte da segunda descrição de saque no desktop da demonstração clássica.
- `todo` `JP` Corrigir referências inválidas de seleção e imagem do botão inicial no menu clássico.

- `done` `JP` Menu principal: trocar “Um chamado nas trevas” por “Até que o último caia” e remover “Capítulo 1: A Vila”, “Uma jornada. Duas classes. Suas escolhas.”, “A Jornada” e “Escolha seu protagonista e descubra o que restou da vila”.
- `done` `JP` Informações do Guerreiro: apresentar “HP 120; ATQ 30; DEF 23; Um combatente experiênte, calejado pelos longos anos de batalhas. Resistente, porém suceptível à defesas fortes.” no lugar das informações atuais.
- `done` `JP` Informações do Mago: substituir as informações atuais por “Jovem e pronto para testar seus conhecimentos arcanos. Poderoso, porém vulnerável.”
- `done` `JT` Definir o contrato de arte do título e tela integral de capítulo antes de ligar a abertura.
- `doing` `JP` Abertura da campanha: arte de título e cartões dos dois primeiros capítulos implementados; completar cartões dos capítulos seguintes.
- `done` `JP` Na vila, apresentar apenas “Ahhhhhh” em balão vindo da floresta; o restante é fala do personagem.
- `done` `JP` Ajustar o tamanho dos protagonistas na imagem da vila distante.
- `todo` `JP` Pesquisar assets de partículas compatíveis com distribuição Web para vento na imagem do protagonista diante da vila distante.
- `done` `JP` Disponibilizar o inventário no cabeçalho das cenas jogáveis, inclusive na investigação da ponte e entre ações de combate.
- `done` `JP` Atualizar assets, especialmente criança e Goblin, para os novos modelos em `Assets/IronTournament/Art/Characters/`.
- `todo` `JP` Ampliar os close-ups de diálogo conforme a arte disponível.

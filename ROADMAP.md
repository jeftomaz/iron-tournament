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
- `doing` `JT` Preparar a entrega acadêmica da primeira campanha, publicar no GitHub Pages e validar o build nos navegadores-alvo.
- `todo` `JT` Após a publicação das alterações acumuladas, medir etapas e cache do build Unity/WebGL para identificar o custo necessário e possíveis falhas de desenvolvimento ou CI.
- `done` `JT` Versionar o perfil Web de desenvolvimento e as configurações Unity/URP locais para reprodução em outras máquinas.

## Prova narrativa — vila e Goblin

- `doing` Avaliar o redesenho em Desenvolvimento → Prévia de interface com Vila Maldita, Máscara e Goblin.
- `done` Integrar e enquadrar as arenas de todos os encontros jogáveis da primeira campanha.
- `done` Restaurar os fundos estáticos da Vila Maldita na campanha padrão.
- `done` Montar a prévia isométrica de desenvolvimento com chegada, rua, cinco casas, três quartos e ruínas nos arredores.
- `done` Migrar o terreno da rua da prévia para o Tilemap isométrico, com paleta editável e regras de transição.
- `done` Unificar a chegada e a rua da prévia no terreno isométrico, restaurar a câmera próxima e detalhar a ambientação.
- `todo` Testar o Dungeon Architect em Desenvolvimento quando o pacote licenciado estiver disponível.
- `todo` Avaliar a viabilidade do conjunto isométrico na prévia.
- `done` `JT` Entregar prova isolada em StoryProof com seleção, cenários quadrados, exploração/itens, três desfechos, combate existente, saque e checkpoint; testes e build WebGL aprovados, revisão funcional no navegador.
- `done` `JP` Recuperar a prévia aprovada de abertura, menus, diálogos, indicadores e efeitos, substituindo a interface restrita por assets redistribuíveis.
- `done` `JT` Continuar a prova até o encerramento do encontro com o Esqueleto, com túmulos, combate, carta, saque e checkpoint.

- `done` `JP` Aproximar molduras e botões da prévia original com pacote redistribuível; validar visualmente.
- `done` `JT` Destacar cartas e perigo do Esqueleto com o Cristal do Destino no cemitério.
- `done` `JP` Conciliar as artes locais da vila e floresta com o fluxo de túmulos e pós-vitória integrado.
- `done` `JP` Aplicar a composição de referência ao encontro do Goblin e reutilizar a faixa contextual e o feedback de dano na prova narrativa.
- `done` `JP` Refinar a abertura, a largura dos fundos em retrato e a paginação das falas.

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
- `todo` Rever o saque narrativo, com poção armazenável de 50% do HP máximo, elixir de cura total e ganhos de +4/+6, limitados separadamente a +8 ATQ e +8 DEF por campanha. Atualizar a exibição de atributos, XP e efeitos na seleção, no HUD, no Bestiário e no inventário.
- `todo` Aplicar os efeitos, penetrações e recargas revisados dos golpes de classe, incluindo Rajada de Gelo, Relâmpago Arcano e Riposta Secreta. Integrar Confusão Espacial e Trovão Metálico após definir onde são aprendidos. Impedir acúmulo dos efeitos de controle.
- `todo` Alinhar Amuleto Ametista, Escudo Espelho e relíquias aos efeitos revisados de `Protagonistas`. Conferir Manto e Espada conforme a progressão dos encontros.
- `todo` Aplicar o veneno do Serpentário (5% do HP máximo por rodada, por três rodadas, sem acúmulo), a sucção de vida do Vampiro e do Vampiro Primordial e os bônus do Guardião por desfecho (+8 ATQ ao Guardião no disciplinado, 0 XP na passagem pragmática, +6 ATQ ao protagonista no justo).
- `todo` Validar as duas classes e as rotas com e sem desvios, incluindo o preparo por XP na entrada do Recanto, a retomada de checkpoints anteriores e a consistência entre combate e interface.

## Ajustes da primeira campanha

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
- `todo` Revisar as habilidades do Recanto pelo Bestiário, incluindo Espelho Maligno, Reflexo da Morte, Restrição Real e Absorção Vital. Na primeira campanha, restaurar o HP do protagonista entre formas e registrar como conclusão a captura ao cair na segunda forma ou atingir o selo de 126 HP. Permitir repetir derrotas anteriores à segunda forma.

## Segunda campanha

- `done` Oferecer continuação com o outro protagonista ou retorno ao menu após vencer a primeira campanha.
- `done` Disponibilizar no Desenvolvimento o seletor das duas campanhas e atalhos para as cenas jogáveis da segunda.
- `done` Implementar as variações da vila, da floresta e da ponte e os trechos escritos até a decisão Áurea/Ébano e a aparição do Kraken de Cristal.
- `done` Integrar as poses da cabeça e dos tentáculos de `Assets/IronTournament/Art/Characters/Crystal_Kraken` à aparição, ao combate e ao recuo. Usar o cenário das Profundezas Sombrias e abrir a ponte de cristal após repelir o Kraken. Validar composição em retrato e paisagem.
- `done` Validar o Lampejo Antigo, o sino que consome turno e o limite de 5 HP. Corrigir a regeneração para 25% do HP máximo quando outra ação é usada no limite. Conceder 2 XP e o fragmento da rota B ao repelir o Kraken.
- `done` Registrar as fontes de fragmentos por rota e ativar o Amuleto da Legião com dois fragmentos. Persistir recrutamento separadamente e aplicar as condições e fichas de Vampiro, Lobisomem e Dama do Lago.
- `todo` Após a liberação da Prisão de Almas, recrutar o primeiro protagonista ao resgatá-lo com a Chave Alva e entregar o Pergaminho ou o Chifre conforme a classe.
- `todo` Antes de confirmar a Chave Ébano, exibir os fragmentos e aliados disponíveis. Levar direto à primeira forma do Rei, sem retorno, preservando apenas as recompensas e alianças já obtidas.
- `todo` Implementar o encontro 2.8. Abrir a convocação quando o herói cair abaixo de 30% de HP na segunda forma, com dois fragmentos e a Gema da União. Alternar alvos, quebrar o selo com dois aliados distintos convocados juntos e registrar a vitória após vencer a segunda forma.
- `todo` Ligar os trechos de `Campanha 2A` após a ponte de cristal e as escolhas da Antessala até o Recanto, incluindo a Prisão de Almas, o Necromante e o encontro 2.8. Confirmar as opções de roteiro para recrutar o Espírito do Cavaleiro e o Guardião do Tesouro.
- `todo` Preparar os sprites isolados do corvo, Escudo Espelho, Amuleto Ametista, estaca, Armadura de Excelsior e Grimório do Apocalipse.
- `doing` Compor investigação e coleta com camadas nas cenas das duas campanhas. As cenas jogáveis com sprites disponíveis já os exibem separadamente. Substituir os marcadores de arte pendentes nas gaiolas, no caldeirão e nos suportes das relíquias.
- `todo` Revisar a arte do Morcego Primordial e compor as aparições do Espírito do Cavaleiro e dos aliados, a convocação e a quebra do selo do Rei Demônio.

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

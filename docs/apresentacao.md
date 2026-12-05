# Defesa de Iron Tournament

Gravação de **5 minutos**, com a versão Web pública rodando no navegador. Abra a página antes da gravação e prepare um perfil de navegador com um checkpoint da primeira campanha perto do final. Use outro perfil com uma jornada nova para a abertura.

| Tempo | Parte | O que mostrar e dizer |
| --- | --- | --- |
| 0:00–0:35 | Pitch | “Iron Tournament é um RPG tático de fantasia sombria. Você decide quem ajudar, que caminho seguir e como sobreviver ao próximo duelo. Cada escolha muda os recursos com que você chega ao Rei Demônio.” Mostre o título e a página do jogo. |
| 0:35–1:15 | Design | Na seleção, abra **Ver atributos**. Compare o Guerreiro, com defesa ativa, e o Mago, que pode desfazer uma ação arriscada. Mostre como o cenário e os controles se organizam para a leitura. |
| 1:15–2:00 | Exploração | Na Vila Maldita, inspecione uma casa e reaja ao chamado de socorro. Mostre como os diálogos e os pontos interativos apresentam pistas e opções. |
| 2:00–3:35 | Combate | Jogue contra o Goblin. Mostre o HP, uma ação básica, uma ação de classe e a resposta do inimigo. Ao vencer, leia os ganhos e compare os dois saques oferecidos. Passe para a próxima cena se houver tempo. |
| 3:35–4:25 | Progressão | No perfil com checkpoint, clique em **Continuar**, mostre o inventário e o Recanto da Morte. Demonstre uma ação no encontro final ou mostre o cartão **O Fim?** preparado no ensaio. |
| 4:25–5:00 | Fechamento | Explique a divisão entre regras, conteúdo e interface. Mostre o repositório e indique onde o público encontra o jogo e as instruções. |

Ensaie cronometrando os cliques e as animações. Se o Goblin durar mais que o previsto, mostre os saques e o Recanto a partir do checkpoint preparado. Confirme que a rede e o áudio funcionam antes de gravar.

## Perguntas para a defesa

- **Quem calcula o dano?** O Core valida a ação, aplica as regras e devolve estado e eventos. A Presentation reproduz o resultado e atualiza o HUD.
- **Como foi possível testar combate fora das cenas?** As regras são classes C# sem dependência de UnityEngine. Os testes EditMode podem usar uma fonte aleatória controlada. Os de PlayMode exercitam os fluxos no Unity.
- **O que a reversão do Mago restaura?** O estado do turno anterior ou da entrada do encontro. As opções compartilham uma carga por combate. A sequência aleatória continua avançando.
- **Como funciona o checkpoint?** O jogo alterna dois slots locais, valida a integridade da carga e reabre o encontro desde o início se o checkpoint foi gravado durante a batalha.
- **Por que a segunda campanha fica fora da demonstração?** A primeira tem o percurso completo usado na defesa. A continuação já oferece trechos jogáveis e ainda tem roteiros e encontros pendentes.

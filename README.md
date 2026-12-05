# Iron Tournament

RPG 2D de fantasia sombria em que exploração, escolhas e duelos por turnos definem o caminho até o Recanto da Morte. Escolha o Guerreiro ou o Mago, investigue a Vila Maldita e combine habilidades e saques para chegar ao Rei Demônio.

## Como jogar

1. No menu, selecione **Escolher protagonista** e confirme sua classe. **Ver atributos** mostra o perfil de cada herói.
2. Use o mouse ou toque nas áreas destacadas do cenário e nos botões de diálogo e exploração.
3. No seu turno, escolha uma ação disponível. O Guerreiro pode defender. O Mago pode reverter um turno ou a batalha, com uma carga compartilhada por encontro.
4. Após vencer, confira os ganhos de experiência e escolha um saque quando houver uma oferta. Use **Inventário** para consultar equipamentos e itens.
5. Use **Continuar** no menu para retomar o checkpoint. Ao carregar durante um combate, o encontro recomeça com a mesma configuração. O progresso Web fica no navegador e na origem usados.

A primeira campanha vai da Vila Maldita ao cartão **O Fim?**. Uma vitória permite começar a segunda com o outro protagonista. A continuação está em desenvolvimento.

## Gameplay

| Exploração e escolhas | Combate por turnos |
| --- | --- |
| ![Exploração no Salão Carnal](docs/evidence/caminho-a-salao-desktop.png) | ![Herói e inimigo durante um combate narrativo](docs/evidence/validacao-combate-360x640.png) |

## Executar no Unity

É necessário o Unity Hub, o editor Unity **6000.5.7f1** com o módulo **Web Build Support** e uma licença Unity ativa.

```bash
git clone https://github.com/jeftomaz/iron-tournament.git
cd iron-tournament
scripts/install-git-hooks.sh
```

Adicione a pasta ao Unity Hub. Após importar os assets, abra `Assets/Scenes/StoryProof.unity` e inicie o Play Mode. O menu **Iron Tournament > Play story proof** também abre essa cena. O botão **Desenvolvimento** oferece atalhos de teste no Editor e em builds de desenvolvimento.

## Compilar para Web

Em **File > Build Profiles**, selecione a plataforma **Web** e use **Switch Platform** se necessário. Confirme que `StoryProof` é a primeira cena ativa. Para reproduzir a versão pública, deixe **Development Build** desmarcado. Escolha **Build and Run** para gerar a pasta e testar a build no navegador.

O workflow **Unity CI** disponibiliza o artefato `webgl` nas execuções que compilam WebGL. Os arquivos da build devem ser servidos via HTTP(S).

### Publicação

O endereço previsto é [jeftomaz.github.io/iron-tournament](https://jeftomaz.github.io/iron-tournament/). Após integrar a PR da entrega, selecione **GitHub Actions** em **Settings > Pages**. Execute **Unity CI** manualmente na `main`, com a opção **Publicar no GitHub Pages**. A publicação depende do build e dos testes aprovados.

## Código e validação

| Caminho | Responsabilidade |
| --- | --- |
| `Assets/IronTournament/Runtime/Core` | Regras puras de combate, exploração e progressão |
| `Assets/IronTournament/Runtime/Content` | Definições do Unity e adaptação para o núcleo |
| `Assets/IronTournament/Runtime/Presentation` | Interface, cenários, áudio e reprodução de eventos |
| `Assets/IronTournament/Runtime/Bootstrap` | Integração das cenas, das campanhas e dos checkpoints |
| `Assets/IronTournament/Tests` | Testes EditMode e PlayMode |

Use `scripts/verify.sh editmode`, `scripts/verify.sh playmode` ou `scripts/verify.sh webgl` para executar a validação correspondente. `scripts/verify.sh all` executa as três etapas.

[Documentação do jogo em PDF](output/pdf/Documentacao_IronTournament.pdf) · [Roteiro da apresentação](docs/apresentacao.md)

Equipe: Jeferson Tomaz, João Lucas e João Pedro.

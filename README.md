# Iron Tournament

RPG 2D de fantasia sombria em que exploração, escolhas e duelos por turnos definem o caminho até o Recanto da Morte. Escolha o Guerreiro ou o Mago, investigue a Vila Maldita e combine habilidades e saques para chegar ao Rei Demônio.

[Jogue no navegador](https://jeftomaz.github.io/iron-tournament/)

## Como jogar

1. No menu, selecione **Escolher protagonista** e confirme sua classe. **Ver atributos** mostra o perfil de cada herói.
2. Use o mouse ou toque nas áreas destacadas do cenário e nos botões de diálogo e exploração.
3. No seu turno, escolha uma ação disponível. O Guerreiro pode defender. O Mago pode reverter um turno ou a batalha, com uma carga compartilhada por encontro.
4. Após vencer, confira os ganhos de experiência e escolha um saque quando houver uma oferta. Use **Inventário** para consultar equipamentos e itens.
5. Use **Continuar** no menu para retomar o checkpoint. Ao carregar durante um combate, o encontro recomeça com a mesma configuração. O progresso Web fica no navegador e na origem usados.

A primeira campanha vai da Vila Maldita ao cartão **O Fim?**. Concluí-la libera a segunda com o outro protagonista. A segunda campanha leva ao confronto pela coroa e termina com os créditos.

## Gameplay

| Exploração e escolhas | Combate por turnos |
| --- | --- |
| ![Exploração de casas na Vila Maldita](docs/evidence/web-vila-1280x720.png) | ![Guerreiro e Goblin na segunda rodada do combate](docs/evidence/web-goblin-1280x720.png) |

## Executar no Unity

É necessário o Unity Hub, o editor Unity **6000.5.7f1** e uma licença Unity ativa.

```bash
git clone https://github.com/jeftomaz/iron-tournament.git
cd iron-tournament
scripts/install-git-hooks.sh
```

Adicione a pasta ao Unity Hub. Após importar os assets, abra `Assets/Scenes/StoryProof.unity` e inicie o Play Mode. O menu **Iron Tournament > Play story proof** também abre essa cena. O botão **Desenvolvimento** oferece atalhos de teste no Editor e em builds de desenvolvimento.

## Compilar para Web

Instale **Web Build Support** pelo Unity Hub. Em **File > Build Profiles**, selecione a plataforma **Web** e use **Switch Platform** se necessário. Confirme que `StoryProof` é a primeira cena ativa. Para reproduzir a versão pública, deixe **Development Build** desmarcado. Escolha **Build and Run** para gerar a pasta e testar a build no navegador.

O workflow **Unity CI** disponibiliza o artefato `webgl` nas execuções que compilam WebGL. Os arquivos da build devem ser servidos via HTTP(S).

### Publicação

O GitHub Pages usa **GitHub Actions** como fonte. Para publicar uma nova versão, execute **Unity CI** manualmente na `main` com a opção **Publicar no GitHub Pages**. A publicação depende do build e dos testes aprovados.

### Render

1. Após integrar o Blueprint na `main`, execute **Unity CI** com **Publicar no Render**. Após os testes, o workflow anexa o WebGL a uma pré-release pública `render-webgl-<SHA>`.
2. No Render, crie um **Blueprint** deste repositório para publicar o mesmo commit da `main`. O Static Site baixa o pacote usando `RENDER_GIT_REPO_SLUG` e `RENDER_GIT_COMMIT`, preenchidas pelo Render.
3. Copie a URL de **Settings → Deploy → Deploy Hook** para o secret `RENDER_DEPLOY_HOOK_URL` em **GitHub → Settings → Secrets and variables → Actions**. As próximas execuções manuais acionam o deploy do commit validado. Acompanhe o resultado no painel do Render.

Os secrets `UNITY_LICENSE`, `UNITY_EMAIL` e `UNITY_PASSWORD` continuam no GitHub Actions. O site no Render dispensa chaves de API e variáveis manuais. Em produção, use a build sem **Development Build**, com compressão e cache de dados WebGL habilitados. No navegador, compare o primeiro carregamento e a recarga na aba **Network**, com o cache habilitado, e verifique a fluidez em um celular real.

Para validar a retomada, avance até um checkpoint, recarregue, selecione **Continuar** e repita após fechar e reabrir a aba no mesmo endereço e perfil. O último checkpoint vale por sete dias desde a gravação. Durante um combate, a retomada volta ao início do encontro. Limpar os dados do site apaga o progresso.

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

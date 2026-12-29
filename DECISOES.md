# Decisões e resultados

Complementa o `PLANO.md`. Entrega das etapas 1 a 6, em 29/12/2026.

## Mudanças no mapeamento, pedidas depois da entrega

Valem sobre a seção 3 do `PLANO.md`.

| Controle | Ação |
|---|---|
| Direcional esquerdo / direito | Diminuir / aumentar volume, repetindo ao segurar |
| Y, toque | Minimizar a janela em foco, em qualquer programa |
| Y, segurar 0,8 s | Fechar a janela em foco, em qualquer programa |
| Analógico esquerdo | Cursor rápido |
| Analógico direito | Cursor lento e preciso. Se os dois forem usados juntos, vale este |
| LT / RT | Livres |
| Menu, segurar 1 s | Ligar ou desligar o mapeamento, em qualquer lugar, inclusive no Big Picture e em jogos |

- Y não age na área de trabalho, na barra de tarefas nem no menu Iniciar: fechar a área de trabalho abriria a tela de desligar o PC.
- Fechar equivale a clicar no X da janela, então o programa ainda pode pedir para salvar.
- `cursor_rapido=direito`, no `config.ini`, desfaz a troca dos analógicos.

## Decisões tomadas durante a execução

| Assunto | Decisão | Motivo |
|---|---|---|
| Pasta | O projeto fica na própria `ControlOnPC`, sem subpasta `controle-pc` | O `PLANO.md` já estava nela |
| Controle | Qualquer controle XInput serve, sem checar marca ou modelo | Pedido do usuário. O 8BitDo já aparece como XInput |
| Bateria no ícone | Não incluída por enquanto | No cabo, o 8BitDo se apresenta como controle com fio e não informa a bateria. Falta verificar no 2.4 GHz |
| Vibração | Longa ao ligar e curta ao desligar, só com o Menu segurado | Pedido do usuário. A pausa automática continua sem vibrar, como no plano |
| Mais de um controle | Todos os conectados são somados | Cabo e receptor 2.4 GHz aparecem como dois controles. Ler só o primeiro ignorava o que estava em uso (defeito da versão 1.0.0) |
| Teclado virtual | Teclado de toque do Windows. Sem teclado próprio | O `osk.exe` ignora cliques simulados e não deixa nem ser fechado. O teclado de toque aceita, e já tem Ç e teclas grandes |
| Arquivos extras | `Engine.cs` (decide o que fazer) e `Simulate.cs` (`--simular`) | A simulação roda o mesmo código do uso real |
| X na Netflix | Nova opção `x_no_navegador=midia` ou `espaco` | A regra 7 depende de testar na Netflix. Assim a troca não exige recompilar |
| Y | Só age se a janela em foco for a mesma em que o Y foi apertado | Evita fechar a janela errada se o foco mudar no meio |
| Botões já apertados | Ao iniciar, retomar ou reconectar, são ignorados até serem soltos | Evita clique ou atalho sem querer |
| Menu na pausa automática | Liga o mapeamento até sair daquela janela. Desligar ali volta à pausa automática | Ao sair do jogo, o mapeamento volta sozinho |
| Tela cheia | Partes do Windows não contam: explorer, menu Iniciar, busca, captura e bloqueio | Alt+Tab e a área de trabalho cobrem a tela, mas não são jogos |
| Movimento | `SendInput` com posição absoluta | O movimento relativo passaria pela aceleração do mouse, e as velocidades do `config.ini` não valeriam |
| Escolha do início automático | Fica em `iniciar_com_windows`, no `config.ini` | Um lugar só. O menu do ícone edita essa linha e preserva o resto |

## Medições

Neste PC, com variantes de teste do programa. As metas eram menos de 1 MB, menos de 40 MB de RAM e CPU perto de 0%.

| Estado | RAM (working set) | CPU, em % de um núcleo |
|---|---|---|
| Em uso | 23,6 MB | 0,3 a 0,8% |
| Parado, com o controle real | 26,4 MB | 0,2% |
| Pausado | 23,5 MB | abaixo do mensurável em 28 s |
| Sem controle | 23,1 MB | abaixo do mensurável em 28 s |

O executável tem cerca de 46 KB. Em uso, são 120 leituras por segundo.

## O que foi testado

**Simulação** (`ControlePC.exe --simular`): 102 verificações das regras, já com o mapeamento novo, todas passando.

**Com um controle falso e ações reais**, em um Brave de perfil temporário: mover, clicar, acertar um botão de 16 px, arrastar, voltar, rolar, entrar e sair da tela cheia, trocar de aba, pausar um áudio com X, abrir o teclado, digitar "adç" e fechar o teclado.

**No Windows:** pausa automática com uma janela real em tela cheia, instância única e fechamento limpo. O início automático foi testado em um registro privado, não no do Windows.

**Controle físico:** detectado e sem deriva. A, B, X, Y, direcional para baixo, View e os dois analógicos lidos corretamente.

**Pelo usuário, com o controle na mão:** o usuário confirmou a lista de testes, o Menu segurado no Big Picture e em jogos, e a vibração.

## O que não foi testado

- Chrome: não está instalado.
- Outros modelos de controle.

## Bom saber

- **Y segurado no Brave** abre a pergunta "Fechar todas as guias?", com "Fechar tudo" selecionado. É do Brave, e dá para desligar em "Não perguntar novamente".
- **X controla um player por vez.** Com mais de um aberto, o Windows escolhe qual.
- **Se um programa for pausado sem ser jogo**, coloque o nome dele em `nunca_pausar`. O `--diagnostico` mostra o nome do programa em foco.

## Aviso "ms-gamebar" ao apertar o botão do meio

O botão do meio chama a Xbox Game Bar. Sem ela instalada, o Windows mostra "Obter um aplicativo para abrir este 'ms-gamebar' link". A pedido do usuário, o próprio programa evita isso ao abrir (`GameBar.cs`): na chave `HKCU\Software\Classes\ms-gamebar`, grava `NoOpenWith` (vazio) e o comando `systray.exe`, do Windows, que abre e fecha sem mostrar nada.

- Só age se a Game Bar não estiver instalada. Se ela for instalada depois, desfaz na próxima abertura.
- Não mexe no comando que outro programa tenha gravado ali.
- Para desfazer: `silenciar_gamebar=nao` no `config.ini` e "Recarregar configuração" no ícone.

## Steam

O Big Picture ocupa a tela inteira, então o mapeamento começa pausado nele; segurar Menu liga. O programa não esconde o controle dos outros: com o mapeamento ligado, a Steam ou o jogo também recebem os botões.

Com a Steam aberta, o programa continua lendo o controle, que aparece uma vez só. Se o cursor andar dobrado ou um botão fizer duas coisas, a Steam também está usando o controle: desligue o layout de área de trabalho dela, nas configurações de controle.

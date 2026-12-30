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
| Bateria no ícone | Não incluída | No cabo e no 2.4 GHz, o 8BitDo se apresenta como controle com fio, sem bateria e sempre "cheio". Mostrar isso seria falso |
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

## Revisão da versão 1.0.3

Uma revisão com cinco pontos de vista (segurança, usuário, programação, testes e chefia) apontou 30 itens, todos tratados. As decisões que mudam o uso ou o código:

| Assunto | Decisão | Motivo |
|---|---|---|
| Y em tela cheia | Segurar não fecha programas em tela cheia que não sejam navegador. O toque ainda minimiza, e `fechar_tela_cheia=sim` libera | Fechava um jogo sem perguntar |
| Y com A apertado | Ignorado | Era um esbarrão no meio de um arrasto, e fechava a janela |
| Um de dois controles sai | Solta o que estava preso e continua com o outro | O outro ficava 2 s parado, e o mapeamento ligado em um jogo era desligado |
| Recusar o início automático | Um "não" também fica em `HKCU\Software\ControlePC`. Arquivo ilegível ou valor estranho não muda nada no Windows | O "não" era esquecido se o arquivo sumisse, estivesse em uso ou dissesse `false` |
| Linhas erradas no `config.ini` | Listadas ao recarregar | `1.800` virava 1,8 pixel por segundo, sem aviso |
| Erro inesperado | Solta o clique e aparece no ícone | Fechava o programa com o clique preso |
| Arquivos novos | `Loop.cs` (laço principal), `Setup.cs` (tudo o que é gravado no Windows) e `Version.cs` (o número da versão) | O laço e o registro não podiam ser testados |

## Modo administrador, retirado na versão 1.1.1

O Windows ignora os cliques de um programa comum em janelas de administrador, como as de instaladores e a do RAMMap. A versão 1.1.0 tinha um modo opcional que abria o Controle PC com essa permissão, por uma tarefa do Agendador. O usuário testou e funcionou, mas o modo saiu:

- Com ele ligado, um programa malicioso que já estivesse no PC podia usar o Controle PC para também ganhar permissão de administrador. Quem não ligou o modo não foi afetado.
- A correção bloqueou o caso testado, mas a auditoria de segurança não chegou ao fim. Não dava para garantir que ela cobria tudo.
- Onde o modo ficou ligado, a 1.1.1 percebe ao abrir e oferece desligar (`OldAdminMode.cs`). Quem apaga a tarefa é o `schtasks.exe`, do próprio Windows, depois de o usuário dar permissão.
- Para o modo voltar, o caminho é a assinatura digital, que permite alcançar essas janelas sem rodar como administrador.

O código dos botões, do cursor e do laço é o mesmo da 1.0.3.

## Análise automática do GitHub

Ligada em 29/12/2026. Roda sozinha a cada envio para a `main` e uma vez por semana, com o conjunto ampliado de regras, e desconfia também do que vem do próprio PC, porque o programa não usa a internet. A primeira, na versão 1.1.1, deu 14 avisos de três origens. Nenhum era risco no uso normal, mas os três pontos foram mudados no código:

| Origem | Avisos | O que a conferência mostrou | Mudança |
|---|---|---|---|
| Testes do `--simular` na pasta temporária do Windows | 12 | Correto: a pasta muda com uma variável do Windows. Só os testes a usavam | Uma pasta ao lado do programa, apagada no fim |
| Caminho do teclado de toque | 1 | Alarme falso: trocar as variáveis do Windows não muda o caminho | Caminho fixo, no disco do Windows |
| Caminho da cópia antiga da 1.1.0 | 1 | Alarme falso, pelo mesmo motivo. O programa só confere se o arquivo existe | Caminho fixo, no disco do Windows |

Com o caminho fixo, a oferta de desligar o modo da 1.1.0 não aparece se a pasta `Program Files` tiver sido mudada de disco, algo raro e sem suporte da Microsoft.

## Medições

Neste PC, com variantes de teste do programa. As metas eram menos de 1 MB, menos de 40 MB de RAM e CPU perto de 0%.

| Estado | RAM (working set) | CPU, em % de um núcleo |
|---|---|---|
| Em uso | 23,6 MB | 0,3 a 0,8% |
| Parado, com o controle real | 26,4 MB | 0,2% |
| Pausado | 23,5 MB | abaixo do mensurável em 28 s |
| Sem controle | 23,1 MB | abaixo do mensurável em 28 s |

Em uso, são 120 leituras por segundo.

**Depois das economias para jogos** (devolver memória 2 s após desligar e usar a espera comum quando o cursor está parado): ligado e parado, 26,6 MB e 0,17% de um núcleo, contra 28,7 MB e 0,19% antes. Desligado, 3,4 MB e 0,06 a 0,08% de um núcleo.

**Versão 1.0.3**, contada em ciclos do processador, com o Brave em tela cheia: ligado, 27,6 MB e 0,22% de um núcleo; desligado, 2 MB e 0,06%, igual à versão anterior medida logo antes. O executável tem 89 KB, contra 56 KB: a diferença é código novo, principalmente testes do `--simular`, e não pesa com o programa aberto.

## O que foi testado

**Simulação** (`.\ControlePC.exe --simular`): 222 verificações, todas passando. Incluem o laço completo com vários controles, o `config.ini` em uma pasta só do teste e o registro em uma cópia privada. Para conferir os testes, 35 defeitos foram postos no código, um por vez, e todos foram detectados.

**Com um controle falso e ações reais**, em um Brave de perfil temporário: mover, clicar, acertar um botão de 16 px, arrastar, voltar, rolar, entrar e sair da tela cheia, trocar de aba, pausar um áudio com X, abrir o teclado, digitar "adç" e fechar o teclado.

**No Windows:** pausa automática com uma janela real em tela cheia, instância única e fechamento limpo. Início automático: com `iniciar_com_windows=false`, reabrir o programa manteve desligado, inclusive depois de apagar o `config.ini`. Uma `xinput1_4.dll` falsa ao lado do `.exe` era aberta pela versão anterior e é ignorada pela 1.0.3.

**Controle físico:** detectado e sem deriva. A, B, X, Y, direcional para baixo, View e os dois analógicos lidos corretamente.

**Pelo usuário, com o controle na mão:** o usuário confirmou a lista de testes, o Menu segurado no Big Picture e em jogos, e a vibração. Na 1.0.3, confirmou também que Y segurado não fecha um jogo em tela cheia, que o clique esquerdo abre o menu do ícone e que, com dois controles, um sair não trava o outro.

## O que não foi testado

- Chrome: não está instalado.
- Outros modelos de controle.
- "Remover do Windows e sair", pelo menu do ícone. O que ele apaga foi testado em uma cópia privada do registro.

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

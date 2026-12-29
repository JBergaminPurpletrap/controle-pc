# Controle PC

Use um controle de videogame como mouse e atalhos no Windows. Foi feito para ver filmes no navegador e mexer no PC de longe, sem levantar.

- Um único arquivo de cerca de 50 KB, que não precisa de instalação nem de administrador.
- Usa cerca de 26 MB de RAM e quase nada de processador.
- Fica só no ícone perto do relógio e não acessa a internet.

## Como usar

1. Baixe o `ControlePC.exe` em [Releases](../../releases/latest) e coloque em uma pasta fixa.
2. Conecte o controle e abra o programa.
3. Procure o ícone de controle perto do relógio. Ele pode estar nos ícones ocultos.

O programa não tem assinatura digital, então o Windows pode mostrar um alerta na primeira vez. Se preferir, [compile você mesmo](#compilar).

**Precisa de:** Windows 11, ou Windows 10 a partir da versão 1903, e um controle compatível com XInput (padrão Xbox).

## Mapa dos botões

| Controle | Ação |
|---|---|
| Analógico esquerdo | Cursor rápido |
| Analógico direito | Cursor lento e preciso |
| A | Clicar. Segurar arrasta |
| B | Voltar. Com o navegador em tela cheia, sai dela |
| X | Pausar e continuar o vídeo |
| Y, toque | Minimizar a janela em foco |
| Y, segurar 0,8 s | Fechar a janela em foco |
| Direcional para cima / baixo | Rolar a página |
| Direcional para a esquerda / direita | Diminuir / aumentar o volume |
| LB / RB | Aba anterior / próxima do navegador |
| View, toque | Entrar e sair da tela cheia do vídeo (envia a tecla F) |
| View, segurar 0,6 s | Abrir e fechar o teclado virtual |
| **Menu, segurar 1 s** | **Ligar ou desligar o mapeamento**. O controle vibra: longo ao ligar, curto ao desligar |

View é o botão de dois quadrados e Menu é o de três linhas. LT, RT e os cliques dos analógicos não fazem nada.

Com mais de um controle conectado, todos funcionam ao mesmo tempo.

## Ícone

| Cor | Significado |
|---|---|
| Verde | Mapeamento ligado |
| Laranja | Pausado |
| Cinza, riscado | Nenhum controle encontrado |

Com o botão direito no ícone, dá para pausar, escolher se o programa inicia com o Windows, abrir e recarregar a configuração, ou sair.

## Jogos e Steam

O mapeamento pausa sozinho quando um programa que não é navegador ocupa a tela inteira, como um jogo ou o Big Picture da Steam, e volta quando você sai. Para usar o mapeamento ali mesmo, segure Menu por 1 segundo.

- O jogo ou a Steam **também recebem os botões** enquanto o mapeamento está ligado.
- Se o cursor andar dobrado, a Steam também está usando o controle como mouse. Desligue o layout de área de trabalho nas configurações de controle dela.
- Em jogos online com anti-cheat, o mais seguro é sair do programa antes de jogar.

## O que ele muda no Windows

As duas mudanças valem só para o seu usuário e podem ser desligadas:

| Mudança | Para quê | Como desligar |
|---|---|---|
| Entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` | Iniciar com o Windows | Desmarque no menu do ícone |
| Comando para o link `ms-gamebar`, em `HKCU\Software\Classes` | Evitar o aviso "Obter um aplicativo para abrir este link" ao apertar o botão do meio. Só em PCs sem a Xbox Game Bar | `silenciar_gamebar=nao` na configuração |

Para remover o programa, desligue as duas, recarregue a configuração, saia pelo ícone e apague a pasta.

## Configuração

Use "Abrir configuração" no ícone. O programa cria o `config.ini` se ele não existir. Depois de salvar, escolha "Recarregar configuração".

| Opção | O que faz |
|---|---|
| `velocidade_rapida`, `velocidade_precisa` | Velocidade máxima de cada analógico, em pixels por segundo |
| `cursor_rapido` | Qual analógico é o rápido: `esquerdo` ou `direito` |
| `zona_morta` | Aumente se o cursor andar sozinho |
| `curva` | Maior deixa o movimento mais suave perto do centro |
| `x_no_navegador` | Troque para `espaco` se o X não pausar o vídeo |
| `sempre_pausar`, `nunca_pausar` | Nomes de programas em que a pausa automática erra |

## Problemas comuns

- **Nada funciona em uma janela:** se ela for de um programa aberto como administrador, o Windows bloqueia os comandos.
- **O X controla o vídeo errado:** com mais de um vídeo ou música abertos, o Windows escolhe qual recebe o comando.
- **O View digitou "f":** havia um campo de texto selecionado.
- **O controle não aparece:** abra um terminal na pasta e rode `ControlePC.exe --diagnostico` para ver o que o programa está lendo, sem mexer no mouse.

## Compilar

Não precisa instalar nada: o compilador já vem no Windows. Baixe o código e rode `build.bat`.

`ControlePC.exe --simular` confere as regras dos botões sem um controle e sem enviar nada ao Windows.

## O que já foi testado

Windows 11, Brave, Netflix e um 8BitDo Ultimate 2C, no cabo e no 2.4 GHz. O Big Picture da Steam e jogos em tela cheia também. Outros controles e outros navegadores ainda não foram verificados. Se algo falhar no seu PC, conte em [Issues](../../issues), com o modelo do controle e o que aconteceu. Os detalhes estão em [DECISOES.md](DECISOES.md), e o plano original, em [PLANO.md](PLANO.md).

## Licença

[MIT](LICENSE).

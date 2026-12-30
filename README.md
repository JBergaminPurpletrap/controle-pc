# Controle PC

Use um controle de videogame como mouse e atalhos no Windows. Foi feito para ver filmes no navegador e mexer no PC de longe, sem levantar.

- Um único arquivo de cerca de 100 KB, que não precisa de instalação nem de administrador.
- Ligado, usa cerca de 27 MB de RAM e 0,2% de um núcleo do processador. Pausado, como durante um jogo, cai para uns 3 MB e 0,06%.
- Fica só no ícone perto do relógio e não acessa a internet.

## Como usar

1. Baixe o `ControlePC.exe` em [Releases](../../releases/latest) e coloque em uma pasta só dele, por exemplo `Documentos\Controle PC`. Não deixe em Downloads nem abra de dentro de um `.zip`: o início automático guarda o caminho do arquivo.
2. Conecte o controle e abra o programa.
3. Procure o ícone de controle perto do relógio. Ele pode estar nos ícones ocultos.

O programa não tem assinatura digital, então o Windows pode mostrar um alerta na primeira vez. Para conferir o arquivo, compare o resultado de `Get-FileHash .\ControlePC.exe`, no PowerShell, com o SHA-256 da página da versão. Se preferir, [compile você mesmo](#compilar).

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
| Y, segurar 0,8 s | Fechar a janela em foco. Não fecha jogos e outros programas em tela cheia |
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

Clique no ícone para pausar, escolher se o programa inicia com o Windows, abrir e recarregar a configuração, remover ou sair.

## Jogos e Steam

O mapeamento pausa sozinho quando um programa que não é navegador ocupa a tela inteira, como um jogo ou o Big Picture da Steam, e volta quando você sai. Para usar o mapeamento ali mesmo, segure Menu por 1 segundo.

- **Jogos em janela não pausam sozinhos**, e segurar Y fecha a janela deles. Coloque o nome do jogo em `sempre_pausar`.
- O jogo ou a Steam **também recebem os botões** enquanto o mapeamento está ligado.
- Se o cursor andar dobrado, a Steam também está usando o controle como mouse. Desligue o layout de área de trabalho nas configurações de controle dela.
- Em jogos online com anti-cheat, o mais seguro é sair do programa antes de jogar.
- **Antes de deixar alguém jogar à distância no seu PC** (Remote Play, Parsec e parecidos), saia do programa. O controle da outra pessoa aparece no Windows como um controle comum e passaria a mexer no seu mouse.

## Janelas de administrador

Instaladores e alguns programas de sistema rodam como administrador, e o Windows ignora neles os cliques de programas comuns. Para o controle funcionar ali também, marque "Funcionar em janelas de administrador" no menu do ícone. O Windows pede permissão uma vez.

- O programa se copia para `C:\Program Files\Controle PC` e passa a abrir de lá, por uma tarefa do Agendador chamada `ControlePC`. O `config.ini` que vale passa a ser o dessa pasta.
- A sua conta precisa ser de administrador.
- O próprio pedido de permissão do Windows continua precisando do mouse ou do teclado.
- Um programa com essa permissão pode mais no seu PC. Se você não usa janelas assim, deixe desligado, que é o padrão. Para voltar, desmarque a opção.

## O que ele muda no Windows

As mudanças valem só para o seu usuário:

| Mudança | Para quê | Como desligar |
|---|---|---|
| Entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` | Iniciar com o Windows | Desmarque no menu do ícone |
| Comando para o link `ms-gamebar`, em `HKCU\Software\Classes` | Evitar o aviso "Obter um aplicativo para abrir este link" ao apertar o botão do meio. Só em PCs sem a Xbox Game Bar | `silenciar_gamebar=nao` na configuração |
| Anotação em `HKCU\Software\ControlePC` | Lembrar que você desligou uma das duas acima, mesmo se o `config.ini` sumir | É apagada quando você liga de novo |
| Tarefa `ControlePC` no Agendador e a pasta `C:\Program Files\Controle PC` | Só com o modo administrador ligado | Desmarque no menu do ícone. A pasta pode ser apagada depois |

Para remover o programa, escolha "Remover do Windows e sair" no ícone, que apaga tudo isso, menos a pasta do programa. Depois apague a pasta.

## Configuração

Use "Abrir configuração" no ícone. O programa cria o `config.ini` se ele não existir. Depois de salvar, escolha "Recarregar configuração". Se alguma linha não for entendida, o programa mostra qual é e usa o valor padrão.

| Opção | O que faz |
|---|---|
| `velocidade_rapida`, `velocidade_precisa` | Velocidade máxima de cada analógico, em pixels por segundo |
| `cursor_rapido` | Qual analógico é o rápido: `esquerdo` ou `direito` |
| `zona_morta` | Aumente se o cursor andar sozinho |
| `curva` | Maior deixa o movimento mais suave perto do centro |
| `x_no_navegador` | Troque para `espaco` se o X não pausar o vídeo |
| `segurar_Y_ms`, `segurar_View_ms`, `segurar_pausa_ms` | Quanto tempo segurar Y, View e Menu, em milissegundos |
| `repeticao_volume_ms`, `repeticao_rolagem_ms` | Intervalo entre as repetições do direcional segurado, em milissegundos |
| `navegadores` | Programas tratados como navegador: não pausam em tela cheia e usam LB, RB e View. Acrescente o seu, por exemplo `vivaldi` |
| `pausar_em_jogos` | `nao` desliga a pausa automática em tela cheia |
| `sempre_pausar`, `nunca_pausar` | Nomes de programas em que a pausa automática erra, por exemplo `nunca_pausar=vlc` |
| `fechar_tela_cheia` | `sim` deixa o Y segurado fechar também jogos e outros programas em tela cheia |

## Problemas comuns

- **Nada funciona em uma janela:** ela deve ser de um programa aberto como administrador, e o Windows bloqueia os comandos. Veja [Janelas de administrador](#janelas-de-administrador).
- **O X controla o vídeo errado:** com mais de um vídeo ou música abertos, o Windows escolhe qual recebe o comando.
- **O View digitou "f":** havia um campo de texto selecionado.
- **O mapeamento pausa ao ver um vídeo no VLC ou em outro navegador:** em tela cheia, o programa parece um jogo. Coloque o nome dele em `nunca_pausar` ou em `navegadores`.
- **O ícone fica cinza com o controle ligado:** o controle não é XInput. É o caso de muitos controles de PlayStation e Nintendo, que precisam de um conversor, e de modelos com uma chave ou combinação para trocar para o modo Xbox.
- **O programa parou por um erro:** clique no ícone e em "Mostrar o erro", e conte em [Issues](../../issues).
- **O controle não aparece:** abra um terminal na pasta e rode `.\ControlePC.exe --diagnostico` para ver o que o programa está lendo, sem mexer no mouse.

## Compilar

Não precisa instalar nada: o compilador já vem no Windows. Baixe o código e rode `build.bat`.

`.\ControlePC.exe --simular` confere as regras dos botões sem um controle e sem enviar nada ao Windows.

## O que já foi testado

Windows 11, Brave, Netflix e um 8BitDo Ultimate 2C, no cabo e no 2.4 GHz. O Big Picture da Steam e jogos em tela cheia também. Outros controles e outros navegadores ainda não foram verificados. Se algo falhar no seu PC, conte em [Issues](../../issues), com o modelo do controle e o que aconteceu. Os detalhes estão em [DECISOES.md](DECISOES.md), e o plano original, em [PLANO.md](PLANO.md).

## Licença

[MIT](LICENSE).

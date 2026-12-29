# Controle do PC pelo 8BitDo Ultimate 2C

> **Documento histórico.** Este é o plano original, guardado como foi escrito. O mapa dos botões, a configuração e outros pontos mudaram depois. O que vale hoje está no [README](README.md), e os motivos, em [DECISOES.md](DECISOES.md).

Plano completo de um programa leve para Windows que transforma o controle em mouse e atalhos. Uso principal: ver Netflix no Brave de longe e mexer no PC sem levantar.

## 1. Instruções para o Claude Code

Execute as etapas 1 a 6 da seção 9 em sequência, sem esperar confirmação entre elas.

- **Pode:** criar, editar, compilar e executar qualquer coisa dentro da pasta do projeto.
- **Não pode:** instalar programas, pedir administrador, mudar configurações do Windows ou mexer em arquivos fora da pasta. Única exceção: o próprio programa, quando o usuário o abrir, grava a entrada de início automático (seção 7).
- **Dúvidas:** escolha a opção mais simples que respeite este plano e anote em `DECISOES.md`. Só pare se algo impedir o projeto inteiro.
- **Testes sem o usuário:** use o modo simulado (seção 8). Não afirme que algo funciona no controle real sem ter testado nele.
- **No fim:** entregue o `.exe`, um resumo do que foi testado e do que não foi, e a lista de testes da seção 10.

## 2. Decisões do usuário

| Assunto | Decisão |
|---|---|
| Sistema | Só Windows por enquanto |
| Prioridade | Ser muito leve e não atrapalhar nada. Na dúvida entre um recurso a mais e leveza, vence a leveza |
| Onde fica | Só nos ícones ocultos, perto do relógio. Sem janela e sem botão na barra de tarefas |
| Navegador | Brave é o principal, Chrome em seguida. Testar nos dois, se estiverem instalados |
| Tela | Um monitor |
| Jogos | Pausar sozinho |
| Início | Abre com o Windows por padrão, com um botão simples para desligar isso |
| Aviso de pausa | Só muda o ícone. Sem vibração e sem aviso na tela |
| Conexão | Cabo e 2.4 GHz agora, Bluetooth depois |

## 3. Mapeamento

| Controle | Ação | Envio ao Windows |
|---|---|---|
| Analógico direito | Cursor rápido | Movimento do mouse |
| Analógico esquerdo | Cursor lento e preciso | Movimento do mouse |
| A | Selecionar. Segurar arrasta | Botão esquerdo, pressionado enquanto A estiver |
| B | Voltar | Esc com o navegador em tela cheia. No resto, botão "voltar" do mouse (XButton1) |
| Y, toque | Fechar a aba atual | Ctrl+W |
| Y, segurar 0,8 s | Fechar todas as abas da janela | Ctrl+Shift+W |
| X | Pausar e continuar o vídeo | Tecla de mídia play/pause |
| View, toque | Entrar e sair da tela cheia | F |
| View, segurar 0,6 s | Abrir e fechar o teclado virtual | Ver seção 6 |
| Direcional cima/baixo | Rolar a página, repetindo ao segurar | Roda do mouse |
| LB / RB | Aba anterior / próxima | Ctrl+Shift+Tab / Ctrl+Tab |
| LT / RT | Diminuir / aumentar volume, repetindo ao segurar | Teclas de volume |
| View + Menu, segurar 1 s | Pausar ou retomar o programa | Interno |

**Livres:** Menu sozinho, direcional para os lados e cliques dos analógicos. L4 e R4 normalmente só copiam outro botão no Windows, então não entram no plano.

### Regras dos botões

1. Se os dois analógicos forem usados juntos, vale só o esquerdo.
2. Y e View têm duas funções: o toque age **ao soltar**, e o segurar age ao completar o tempo. Nunca os dois.
3. Se Menu for apertado com View, cancelar a função do View até ambos serem soltos.
4. Y, LB, RB e View (toque) só agem com um navegador em primeiro plano.
5. LT e RT contam como apertados acima de 30% do curso.
6. Se o controle desconectar ou o programa pausar com A apertado, soltar o clique.
7. Se a tecla de mídia não pausar a Netflix no Brave, usar a barra de espaço quando o navegador estiver em primeiro plano.

## 4. Tecnologia

**C# com .NET Framework 4.8 e Windows Forms, em um único `.exe`, sem bibliotecas externas.**

- O .NET Framework 4.8 já vem no Windows 10 (versão 1903 em diante) e no Windows 11.
- Compilar com `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. Ele aceita só até C# 5: sem `$"..."`, sem `?.`, sem `nameof`.

| Parte | Recurso |
|---|---|
| Ler o controle | `XInputGetState` (`xinput1_4.dll`) |
| Mouse e teclado | `SendInput` (`user32.dll`) |
| Programa em primeiro plano | `GetForegroundWindow` e nome do processo |
| Ícone | `NotifyIcon` |

**Metas:** executável abaixo de 1 MB, menos de 40 MB de RAM, CPU perto de 0% com o controle parado.

**Para continuar leve**
- Um processo só, sem serviço do Windows, sem internet e sem gravar registros em uso normal.
- Pausado, ler o controle só 5 vezes por segundo, o bastante para perceber View + Menu.
- Criar o teclado próprio, se existir, só quando for aberto, e liberá-lo ao fechar.
- Medir RAM e CPU ativo, parado e pausado, e colocar os números no resumo final.

## 5. Cursor e pausa automática

**Cursor**
- Calcular pelo tempo decorrido, com zona morta radial e curva de resposta.
- Guardar a fração de pixel, senão o modo preciso trava.
- Ler cerca de 125 vezes por segundo em uso e 30 parado. Sem controle, procurar a cada 2 segundos.

**Pausa automática**
- Pausar quando um programa que não seja navegador ocupar a tela inteira. Retomar ao sair.
- Não tratar a área de trabalho (`Progman`, `WorkerW`) nem janela maximizada como tela cheia.
- Navegador em tela cheia não pausa: é o caso da Netflix.
- `sempre_pausar` e `nunca_pausar`, na configuração, corrigem erros de detecção.
- A pausa manual tem prioridade: só sai com View + Menu ou pelo menu do ícone.

## 6. Teclado virtual

A preferência é o teclado do Windows (`osk.exe` ou o teclado de toque).

**Risco:** o Windows pode bloquear cliques simulados nesse teclado, porque ele roda com nível de proteção maior. Testar isso cedo.

**Se bloquear:** criar um teclado próprio e simples dentro do programa:
- letras, números, espaço, apagar, Enter e acentos do português;
- teclas grandes, legíveis de longe;
- janela que não rouba o foco (`WS_EX_NOACTIVATE`), digitando com `KEYEVENTF_UNICODE`.

## 7. Ícone, início automático e configuração

O programa abre direto no ícone, sem mostrar janela. Compilar como aplicativo de janela (`/target:winexe`), para não abrir terminal. O Windows decide se um ícone novo fica nos ocultos ou visível; o padrão costuma ser oculto, e o programa não deve tentar mudar isso.

**Menu do ícone** (botão direito)
- Pausar / Retomar
- **Iniciar com o Windows** (marcado por padrão; um clique liga ou desliga)
- Abrir configuração
- Recarregar configuração
- Sair

O ícone tem três aparências: ativo, pausado e sem controle.

**Início automático:** entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, sem administrador. Gravar na primeira abertura e respeitar a escolha depois. Se o `.exe` mudar de pasta, atualizar o caminho.

**config.ini**

```ini
[cursor]
velocidade_rapida=1800   ; pixels por segundo
velocidade_precisa=350
zona_morta=0.15
curva=2.0                ; maior = mais suave perto do centro

[tempos]
segurar_Y_ms=800
segurar_View_ms=600
segurar_pausa_ms=1000
repeticao_volume_ms=120
repeticao_rolagem_ms=60

[geral]
iniciar_com_windows=sim
pausar_em_jogos=sim
navegadores=brave,chrome,msedge,firefox,opera
sempre_pausar=
nunca_pausar=
```

Se o arquivo faltar ou tiver valor inválido, usar os padrões e continuar funcionando.

## 8. Arquivos e testes

```
controle-pc/
  PLANO.md
  DECISOES.md
  build.bat
  app.manifest       DPI por monitor, sem administrador
  config.ini
  src/
    Program.cs       início, instância única, laço principal
    Tray.cs          ícone, menu e início automático
    Gamepad.cs       XInput, conexão e reconexão
    Cursor.cs        zona morta, curva e movimento
    Buttons.cs       toque, segurar, repetir e combinações
    Actions.cs       envio de mouse e teclado
    ActiveApp.cs     navegador, tela cheia e pausa
    Keyboard.cs      teclado virtual
    Config.cs        leitura do config.ini
```

**Modos de teste**
- `--diagnostico`: mostra botões e analógicos ao vivo, sem mexer no mouse.
- `--simular`: roda sequências falsas de botões e registra as ações que seriam enviadas, sem enviá-las. Serve para conferir as regras da seção 3 sem o controle.

## 9. Etapas

| Etapa | Fazer | Pronto quando |
|---|---|---|
| 1. Leitura | `build.bat`, `Gamepad.cs`, `--diagnostico` | Compila sem erro e detecta o controle, se estiver conectado |
| 2. Cursor | Dois analógicos, zona morta, curva, `config.ini` | O cursor não anda sozinho |
| 3. Botões | Seção 3 completa e `--simular` | Todas as regras passam na simulação |
| 4. Teclado virtual | Testar o do Windows. Se bloquear, fazer o próprio | Dá para digitar em um campo do Brave |
| 5. Uso diário | Ícone, início automático, pausa em jogos, reconexão | Uma só instância aberta e metas da seção 4 medidas |
| 6. Revisão | Reler o plano, corrigir falhas, escrever o resumo | Lista da seção 10 entregue |

**Depois, fora desta entrega:** Bluetooth, que o fabricante indica para Android e pode exigir outro leitor, como a SDL3; Linux; e funções para os botões livres.

## 10. Teste final com o controle na mão

**No cabo**
- [ ] O cursor fica parado quando ninguém toca nos analógicos.
- [ ] Dá para acertar o X de uma aba com o analógico esquerdo.
- [ ] A clica e arrasta. B volta e sai da tela cheia.
- [ ] Y rápido fecha uma aba. Y segurado fecha todas.
- [ ] LB e RB trocam de aba. LT e RT mudam o volume.
- [ ] O direcional rola a página.
- [ ] Na Netflix: X pausa, View alterna a tela cheia, A clica em "pular" quando o botão aparece.
- [ ] Segurar View abre o teclado e dá para buscar um filme.

**No 2.4 GHz**
- [ ] Repetir os principais, sentado no lugar de sempre, e ajustar as velocidades.

**No dia a dia**
- [ ] Um jogo em tela cheia pausa o programa, e sair dele retoma.
- [ ] Desligar e ligar o controle reconecta sozinho.
- [ ] Depois de reiniciar o PC, o programa abre. Com a opção desmarcada, não abre.

## 11. Limitações conhecidas

- O Windows bloqueia cliques simulados em programas de administrador, na tela de permissão e na tela de bloqueio.
- A Steam pode ter um mapeamento próprio do controle. Se o cursor andar dobrado, desativar o dela.
- Em jogos online com anti-cheat, o mais seguro é sair do programa pelo ícone antes de jogar.
- View envia a letra F. Com um campo de texto selecionado, vai digitar "f" em vez de mudar a tela.
- Anúncios obrigatórios continuam. O programa só clica em "pular" quando existe o botão.

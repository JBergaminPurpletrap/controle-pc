using System;
using System.Collections.Generic;
using System.IO;

namespace ControlePC
{
    /// <summary>
    /// --simular: roda sequências falsas de botões pelo mesmo Engine do uso real,
    /// com relógio falso, e confere as ações que seriam enviadas. Nada é enviado.
    /// </summary>
    static partial class Simulate
    {
        static readonly IntPtr Window1 = new IntPtr(1), Window2 = new IntPtr(2);
        static TextWriter output;
        static int passed, failed;

        /// <summary>Controle, janela e relógio falsos.</summary>
        class Fake
        {
            public readonly Engine Engine;
            public readonly List<string> Log = new List<string>();
            public long Now = 10000;
            public int MoveX, MoveY, Interval;
            public bool Connected = true;
            public IntPtr Target;   // janela enviada com a última ação
            public AppInfo App;

            public Fake(string ini, AppInfo app)
            {
                App = app;
                Engine = new Engine(Config.Parse(ini),
                    delegate(Act a, IntPtr w) { Log.Add(a.ToString()); Target = w; },
                    delegate(int x, int y) { MoveX += x; MoveY += y; });
                Hold(100, Btn.None);
            }

            public Fake Hold(int ms, Btn down) { return Hold(ms, down, 0, 0, 0, 0); }

            public Fake Hold(int ms, Btn down, float lx, float ly, float rx, float ry)
            {
                PadState pad = new PadState();
                pad.Pressed = down; pad.LX = lx; pad.LY = ly; pad.RX = rx; pad.RY = ry;
                long end = Now + ms, last = Now;
                while (Now < end)
                {
                    Interval = Engine.Step(Connected, pad, App, Now, (Now - last) / 1000.0);
                    last = Now;
                    Now = Math.Min(end, Now + Math.Max(1, Interval));
                }
                return this;
            }

            public Fake Tap(Btn b) { return Hold(100, b).Hold(100, Btn.None); }
            public string Text { get { return string.Join(" ", Log.ToArray()); } }
            public int Count(Act a) { return Log.FindAll(delegate(string s) { return s == a.ToString(); }).Count; }
        }

        static AppInfo App(IntPtr window, string process, bool browser, bool fullscreen)
        {
            AppInfo app = new AppInfo();
            app.Window = window; app.Process = process; app.IsBrowser = browser; app.Fullscreen = fullscreen; app.CanManage = true;
            return app;
        }
        static AppInfo Brave { get { return App(Window1, "brave", true, false); } }
        static AppInfo BraveFull { get { return App(Window1, "brave", true, true); } }
        static AppInfo Notepad { get { return App(Window2, "notepad", false, false); } }
        static AppInfo Game { get { return App(Window2, "jogo", false, true); } }

        static void Section(string name) { output.WriteLine(); output.WriteLine(name); }

        static void Check(string name, object expected, object actual)
        {
            bool ok = Equals(expected, actual);
            if (ok) passed++; else failed++;
            output.WriteLine((ok ? "  ok     " : "  FALHOU ") + name + "  ->  [" + actual + "]" + (ok ? "" : "  esperado [" + expected + "]"));
        }

        static void Between(string name, int min, int max, int actual)
        {
            bool ok = actual >= min && actual <= max;
            if (ok) passed++; else failed++;
            output.WriteLine((ok ? "  ok     " : "  FALHOU ") + name + "  ->  [" + actual + "]" + (ok ? "" : "  esperado de " + min + " a " + max));
        }

        public static int Run(TextWriter writer)
        {
            output = writer; passed = failed = 0;
            Mapping(); TapAndHold(); PauseRules(); SeveralPads(); CursorRules(); Rates(); ConfigRules(); WindowRules(); ExactLimits(); LoopRules(); SetupRules();
            output.WriteLine();
            output.WriteLine(passed + " passaram, " + failed + " falharam");
            return failed == 0 ? 0 : 1;
        }

        static void Mapping()
        {
            Section("Mapeamento");
            Check("A aperta e solta o botão esquerdo", "LeftDown LeftUp", new Fake("", Notepad).Tap(Btn.A).Text);
            Check("A segurado mantém o clique", "LeftDown", new Fake("", Notepad).Hold(3000, Btn.A).Text);
            Check("B fora da tela cheia volta", "MouseBack", new Fake("", Brave).Tap(Btn.B).Text);
            Check("B com navegador em tela cheia manda Esc", "Escape", new Fake("", BraveFull).Tap(Btn.B).Text);
            Check("X manda a tecla de mídia", "PlayPause", new Fake("", Brave).Tap(Btn.X).Text);
            Check("X com x_no_navegador=espaco, no navegador", "Space", new Fake("x_no_navegador=espaco", Brave).Tap(Btn.X).Text);
            Check("X com x_no_navegador=espaco, fora dele", "PlayPause", new Fake("x_no_navegador=espaco", Notepad).Tap(Btn.X).Text);
            Check("LB e RB trocam de aba", "PrevTab NextTab", new Fake("", Brave).Tap(Btn.LB).Tap(Btn.RB).Text);
            Check("LB segurado troca uma vez só", "PrevTab", new Fake("", Brave).Hold(2000, Btn.LB).Text);
            Between("Direcional esquerdo segurado 1 s repete o volume", 8, 9, new Fake("", Notepad).Hold(1000, Btn.DPadLeft).Count(Act.VolumeDown));
            Between("Direcional direito segurado 1 s repete o volume", 8, 9, new Fake("", Notepad).Hold(1000, Btn.DPadRight).Count(Act.VolumeUp));
            Between("Direcional para baixo rola 1 s", 15, 17, new Fake("", Notepad).Hold(1000, Btn.DPadDown).Count(Act.ScrollDown));
            Between("Direcional para cima rola 1 s", 15, 17, new Fake("", Notepad).Hold(1000, Btn.DPadUp).Count(Act.ScrollUp));
            Check("LB, RB e View não agem fora do navegador", "",
                new Fake("", Notepad).Tap(Btn.LB).Tap(Btn.RB).Tap(Btn.View).Text);
            Check("Botões livres não fazem nada", "",
                new Fake("", Brave).Tap(Btn.Menu).Tap(Btn.LT).Tap(Btn.RT).Tap(Btn.L3).Tap(Btn.R3).Text);
        }

        static void TapAndHold()
        {
            Section("Toque e segurar");
            Check("Y não age antes de soltar", "", new Fake("", Brave).Hold(500, Btn.Y).Text);
            Check("Y toque minimiza a janela", "Minimize", new Fake("", Brave).Tap(Btn.Y).Text);
            Check("Y toque minimiza fora do navegador", "Minimize", new Fake("", Notepad).Tap(Btn.Y).Text);
            Check("Y por 750 ms ainda é toque", "Minimize", new Fake("", Brave).Hold(750, Btn.Y).Hold(50, Btn.None).Text);
            Check("Y segurado fecha a janela, e soltar não faz mais nada", "CloseWindow", new Fake("", Brave).Hold(3000, Btn.Y).Hold(100, Btn.None).Text);

            Fake f = new Fake("", Notepad).Hold(300, Btn.Y);
            f.App = Brave; f.Hold(1500, Btn.Y).Hold(100, Btn.None);
            Check("Y apertado em outra janela não fecha a nova", "", f.Text);

            f = new Fake("", Brave).Hold(300, Btn.Y);
            f.App = App(Window2, "brave", true, false); f.Hold(1500, Btn.Y).Hold(100, Btn.None);
            Check("Y não fecha uma janela diferente da que estava na frente", "", f.Text);

            AppInfo desktop = App(Window1, "explorer", false, false); desktop.CanManage = false;
            Check("Y na área de trabalho não faz nada", "", new Fake("", desktop).Tap(Btn.Y).Hold(1500, Btn.Y).Hold(100, Btn.None).Text);

            Check("View toque alterna a tela cheia", "Fullscreen", new Fake("", BraveFull).Tap(Btn.View).Text);
            Check("View segurado abre o teclado, uma vez", "ToggleKeyboard", new Fake("", Brave).Hold(2000, Btn.View).Hold(100, Btn.None).Text);
            Check("View segurado abre o teclado fora do navegador", "ToggleKeyboard", new Fake("", Notepad).Hold(700, Btn.View).Hold(100, Btn.None).Text);
            Check("Menu cancela o View, em qualquer ordem de soltar", "",
                new Fake("", Brave).Hold(200, Btn.View).Hold(200, Btn.View | Btn.Menu).Hold(700, Btn.View).Hold(100, Btn.None).Text);
            Check("View de novo com Menu ainda apertado continua cancelado", "",
                new Fake("", Brave).Hold(100, Btn.View | Btn.Menu).Hold(100, Btn.Menu).Hold(100, Btn.View | Btn.Menu).Hold(100, Btn.View).Hold(100, Btn.None).Text);
            Check("Depois de soltar os dois, View volta a funcionar", "Fullscreen",
                new Fake("", Brave).Hold(100, Btn.View | Btn.Menu).Hold(100, Btn.None).Tap(Btn.View).Text);
        }

        static void PauseRules()
        {
            Section("Pausa e conexão");
            const Btn combo = Btn.Menu;

            Fake f = new Fake("", Brave).Hold(900, combo).Hold(100, Btn.None);
            Check("Menu por 0,9 s não pausa", "Active", f.Engine.Status.ToString());

            f = new Fake("", Brave).Hold(5000, combo);
            Check("Menu por 5 s pausa uma vez só", "Paused", f.Engine.Status.ToString());
            f.Hold(300, Btn.None).Tap(Btn.A).Tap(Btn.X).Tap(Btn.RB);
            Check("Pausado, nenhum botão age", "", f.Text);
            Check("Pausado, lê 5 vezes por segundo", 200, f.Interval);
            f.Hold(1500, combo).Hold(300, Btn.None);
            Check("Segurar Menu retoma", "Active", f.Engine.Status.ToString());
            Check("Pausar e retomar não envia nada", "", f.Text);
            Check("View + Menu também pausa, sem abrir o teclado", "Paused", new Fake("", Brave).Hold(1500, Btn.View | Btn.Menu).Hold(300, Btn.None).Engine.Status.ToString());

            f = new Fake("", Brave).Hold(200, Btn.A).Hold(1200, Btn.A | combo).Hold(300, Btn.A);
            Check("Pausar com A apertado solta o clique", "LeftDown LeftUp", f.Text);

            f = new Fake("", Brave).Hold(200, Btn.A);
            f.Connected = false; f.Hold(100, Btn.A);
            Check("Desconectar com A apertado solta o clique", "LeftDown LeftUp", f.Text);
            Check("Sem controle, o estado muda", "NoPad", f.Engine.Status.ToString());
            Check("Sem controle, procura a cada 2 s", 2000, f.Interval);
            f.Hold(4000, Btn.None); f.Connected = true; f.Hold(300, Btn.A);
            Check("Reconectar com A apertado não clica", "LeftDown LeftUp", f.Text);
            f.Hold(100, Btn.None).Tap(Btn.A);
            Check("Depois de reconectar, A volta a clicar", "LeftDown LeftUp LeftDown LeftUp", f.Text);

            f = new Fake("", Brave).Hold(200, Btn.A);
            f.App = Game; f.Hold(1000, Btn.A);
            Check("Jogo em tela cheia pausa e solta o clique", "AutoPaused LeftDown LeftUp", f.Engine.Status + " " + f.Text);
            f.App = Brave; f.Hold(1000, Btn.A);
            Check("Sair do jogo retoma, sem clicar com o A que já estava apertado", "Active LeftDown LeftUp", f.Engine.Status + " " + f.Text);

            f = new Fake("", Brave); f.Engine.RequestToggle(); f.Hold(300, Btn.None);
            f.App = Game; f.Hold(500, Btn.None); f.App = Brave; f.Hold(500, Btn.None);
            Check("Pausa manual continua depois de sair de um jogo", "Paused", f.Engine.Status.ToString());
            f.Engine.RequestToggle(); f.Hold(300, Btn.None);
            Check("O menu do ícone retoma", "Active", f.Engine.Status.ToString());

            f = new Fake("", Game).Hold(1500, combo).Hold(300, Btn.None);
            Check("Segurar Menu retoma por cima da pausa automática", "Active", f.Engine.Status.ToString());
            f.App = Brave; f.Hold(300, Btn.None); f.App = Game; f.Hold(300, Btn.None);
            Check("... só até sair daquela janela", "AutoPaused", f.Engine.Status.ToString());

            AppInfo bigPicture = App(Window2, "steamwebhelper", false, true);
            f = new Fake("", bigPicture);
            Check("Big Picture começa pausado", "AutoPaused", f.Engine.Status.ToString());
            f.Hold(1500, combo).Hold(300, Btn.None).Tap(Btn.A);
            Check("Segurar Menu liga o mapeamento no Big Picture", "Active LeftDown LeftUp", f.Engine.Status + " " + f.Text);
            f.Hold(1500, combo).Hold(300, Btn.None).Tap(Btn.A);
            Check("Segurar Menu de novo desliga", "AutoPaused LeftDown LeftUp", f.Engine.Status + " " + f.Text);
            f.App = Brave; f.Hold(300, Btn.None);
            Check("Depois de desligar ali, sair do Big Picture retoma sozinho", "Active", f.Engine.Status.ToString());

            string buzz = "";
            f = new Fake("", Brave); f.Engine.MenuToggled = delegate(bool on) { buzz += on ? "ligou " : "desligou "; };
            f.Hold(3000, combo).Hold(300, Btn.None).Hold(3000, combo).Hold(300, Btn.None);
            Check("Segurar Menu avisa uma vez ao desligar e uma ao ligar", "desligou ligou", buzz.Trim());
            f.App = Game; f.Hold(500, Btn.None); buzz = ""; f.Hold(1500, combo).Hold(300, Btn.None).Hold(1500, combo).Hold(300, Btn.None);
            Check("... também dentro de um jogo", "ligou desligou", buzz.Trim());
            buzz = ""; f.App = Brave; f.Hold(500, Btn.None); f.App = Game; f.Hold(500, Btn.None); f.App = Brave; f.Hold(500, Btn.None);
            f.Engine.RequestToggle(); f.Hold(300, Btn.None);
            Check("Pausa automática e menu do ícone não vibram", "", buzz);

            Check("Navegador em tela cheia não pausa", "Active", new Fake("", BraveFull).Engine.Status.ToString());
            Check("pausar_em_jogos=nao", "Active", new Fake("pausar_em_jogos=nao", Game).Engine.Status.ToString());
            Check("nunca_pausar vence a tela cheia", "Active", new Fake("nunca_pausar=Jogo.exe", Game).Engine.Status.ToString());
            Check("sempre_pausar vale fora da tela cheia", "AutoPaused", new Fake("sempre_pausar=notepad", Notepad).Engine.Status.ToString());
        }

        /// <summary>Cabo e receptor 2.4 GHz aparecem como dois controles, e um deles fica parado.</summary>
        static void SeveralPads()
        {
            Section("Mais de um controle");
            PadState?[] slots = new PadState?[4];
            int emptyReads = 0;
            string motors = "";
            Gamepad gamepad = new Gamepad(delegate(uint i, out PadState p)
            {
                if (!slots[i].HasValue) emptyReads++;
                p = slots[i].GetValueOrDefault();
                return slots[i].HasValue;
            }, delegate(uint i, bool on) { motors += (i + 1) + (on ? "+" : "-") + " "; });
            PadState idle = new PadState(), menu = new PadState(), stick = new PadState(), pad;
            menu.Pressed = Btn.Menu; menu.LX = 0.05f;
            stick.Pressed = Btn.A; stick.LX = -0.8f; stick.RY = 0.5f;

            slots[0] = idle; slots[1] = menu;
            gamepad.Read(0, out pad);
            Check("Botão do segundo controle vale com o primeiro parado", Btn.Menu, pad.Pressed);
            slots[0] = stick; gamepad.Read(8, out pad);
            Check("Botões dos dois se somam", Btn.Menu | Btn.A, pad.Pressed);
            Check("Em cada analógico vale o mais inclinado", "-0.8 0.5", string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1}", pad.LX, pad.RY));

            slots[0] = null;
            Check("Um deles sair avisa, e o outro continua valendo", "True Menu True", gamepad.Read(16, out pad) + " " + pad.Pressed + " " + pad.OneLeft);
            Check("... uma vez só", "True Menu False", gamepad.Read(24, out pad) + " " + pad.Pressed + " " + pad.OneLeft);
            slots[2] = stick; gamepad.Read(2100, out pad);
            Check("Controle ligado depois é encontrado em 2 s", Btn.Menu | Btn.A, pad.Pressed);
            emptyReads = 0;
            for (long t = 2108; t < 4000; t += 8) gamepad.Read(t, out pad);
            Check("Posições vazias não são consultadas o tempo todo", 0, emptyReads);
            gamepad.Vibrate(200);
            Check("Vibrar liga o motor dos conectados", "2+ 3+", motors.Trim());
            gamepad.Read(4000, out pad); gamepad.Read(4150, out pad);
            Check("Continua vibrando até completar o tempo", "2+ 3+", motors.Trim());
            gamepad.Read(4200, out pad); gamepad.Read(4300, out pad);
            Check("Depois para, uma vez só", "2+ 3+ 2- 3-", motors.Trim());
            motors = ""; gamepad.StopVibration();
            Check("Parar sem estar vibrando não faz nada", "", motors);
            gamepad.Vibrate(5000); motors = ""; gamepad.StopVibration();
            Check("Fechar o programa no meio para a vibração", "2- 3-", motors.Trim());
            slots[1] = null; slots[2] = null; gamepad.Read(4400, out pad);
            Check("Sem nenhum, fica sem controle", false, gamepad.Read(6400, out pad));
        }

        static void CursorRules()
        {
            Section("Cursor");
            Fake f = new Fake("", Notepad).Hold(5000, Btn.None, 0.10f, -0.10f, 0.09f, 0.10f);
            Check("Folga dentro da zona morta não move", "0,0", f.MoveX + "," + f.MoveY);

            Between("Esquerdo no máximo anda perto de 1800 px/s", 1750, 1810, new Fake("", Notepad).Hold(1000, Btn.None, 1, 0, 0, 0).MoveX);
            Between("Direito no máximo anda perto de 350 px/s", 335, 352, new Fake("", Notepad).Hold(1000, Btn.None, 0, 0, 1, 0).MoveX);
            Between("cursor_rapido=direito desfaz a troca", 1750, 1810, new Fake("cursor_rapido=direito", Notepad).Hold(1000, Btn.None, 0, 0, 1, 0).MoveX);
            Between("Para cima diminui o Y", -352, -335, new Fake("", Notepad).Hold(1000, Btn.None, 0, 0, 0, 1).MoveY);
            Between("Diagonal não anda mais rápido", 1200, 1290, new Fake("", Notepad).Hold(1000, Btn.None, 1, 1, 0, 0).MoveX);

            f = new Fake("", Notepad).Hold(1000, Btn.None, -1, 0, 1, 0);
            Between("Os dois juntos: vale o preciso", 335, 352, f.MoveX);
            Between("Movimento muito lento não trava", 3, 6, new Fake("", Notepad).Hold(2000, Btn.None, 0, 0, 0.23f, 0).MoveX);

            f = new Fake("", Notepad); f.Engine.RequestToggle(); f.Hold(1000, Btn.None, 0, 0, 1, 1);
            Check("Pausado, o cursor não anda", "0,0", f.MoveX + "," + f.MoveY);
        }

        static void Rates()
        {
            Section("Ritmo de leitura");
            Check("Em uso, a cada 8 ms", 8, new Fake("", Notepad).Hold(100, Btn.None, 1, 0, 0, 0).Interval);
            Check("Botão segurado conta como uso", 8, new Fake("", Notepad).Hold(5000, Btn.A).Interval);
            Check("Parado, a cada 33 ms", 33, new Fake("", Notepad).Hold(3000, Btn.None).Interval);
        }

        static void ConfigRules()
        {
            Section("Configuração");
            Config d = Config.Parse("");
            string standard = "1800 350 0.15 2 False 800 600 1000 120 60 Default True Default False False brave+chrome+msedge+firefox+opera  ";
            Check("Vazio usa os padrões, sem reclamar", standard + "| 0", Describe(d) + "| " + d.Problems.Count);
            Config model = Config.Parse(Config.Model);
            Check("O config.ini que acompanha o programa é igual aos padrões", standard.Replace("Default", "Yes") + "| 0", Describe(model) + "| " + model.Problems.Count);
            Check("Lê valores, comentários e vírgula decimal", "900 0.2 No", Few("[cursor]\r\nvelocidade_rapida = 900 ; texto\r\nzona_morta=0,2\r\n[geral]\r\nINICIAR_COM_WINDOWS=não;nota\r\n"));
            Check("Só com \\r no fim das linhas", "900 0.2 Default", Few("[cursor]\rvelocidade_rapida=900\rzona_morta=0.2"));

            Config bad = Config.Parse("velocidade_rapida=1.800\nvelocidade_precisa=25000\nzona_morta=abc\ncurva=NaN\nsegurar_Y_ms=\nsegurar_View_ms=0.8\n" +
                "iniciar_com_windows=talvez\nx_no_navegador=tecla\ncursor_rapido=cima\nlixo\n=\nvelocidade_rapda=900");
            Check("Valores inválidos usam os padrões", standard.Replace("60 Default", "60 Unknown"), Describe(bad));
            Check("... e cada um é listado", 12, bad.Problems.Count);
            Check("... com linha, valor e o que usar", "Linha 1: velocidade_rapida=1.800 (use um número de 50 a 20000, sem ponto de milhar)",
                bad.Problems.Find(delegate(string p) { return p.Contains("Linha 1:"); }));

            foreach (string yes in new string[] { "sim", "S", "1", "true", "on", "yes", "\"sim\"" })
                Check("iniciar_com_windows=" + yes, Choice.Yes, Config.Parse("iniciar_com_windows=" + yes).StartWithWindows);
            foreach (string no in new string[] { "nao", "Não", "n", "0", "false", "off", "no", "\"nao\"", "nao ; nota" })
                Check("iniciar_com_windows=" + no, Choice.No, Config.Parse("iniciar_com_windows=" + no).StartWithWindows);

            Check("Lista vazia de navegadores usa os padrões", true, Config.Parse("navegadores=").Browsers.Contains("brave"));
            foreach (string list in new string[] { "Vivaldi.exe , brave", "vivaldi;brave", "vivaldi,brave   ; os meus", "\"C:\\Program Files\\Vivaldi\\vivaldi.exe\",brave" })
                Check("navegadores=" + list, "vivaldi brave", string.Join(" ", Config.Parse("navegadores=" + list).Browsers.ToArray()));
            Check("nunca_pausar com caminho completo", "meu jogo", Config.Parse(@"nunca_pausar=C:\Jogos\Meu Jogo.exe").NeverPause[0]);

            Check("Trocar um valor preserva o resto", "[geral]\r\niniciar_com_windows=nao ; nota\r\nx=1\r\n",
                Config.SetValue("[geral]\r\niniciar_com_windows=sim ; nota\r\nx=1\r\n", "geral", "iniciar_com_windows", "nao"));
            Check("Trocar um valor ausente acrescenta na seção", "[geral]\r\niniciar_com_windows=nao\r\nx=1\r\n",
                Config.SetValue("[geral]\r\nx=1\r\n", "geral", "iniciar_com_windows", "nao"));
            foreach (string text in new string[] { "", "x=1", "[geral]", "[geral]\niniciar_com_windows=sim", "[geral]\riniciar_com_windows=sim\r", "iniciar_com_windows=",
                "[geral]\r\niniciar_com_windows\u00A0=sim\r\n", "[geral]\r\n;iniciar_com_windows=sim\r\n", Config.Model })
                Check("Gravar nao em [" + (text.Length > 60 ? "config.ini" : text.Replace("\r", "\\r").Replace("\n", "\\n")) + "]", Choice.No,
                    Config.Parse(Config.SetValue(text, "geral", "iniciar_com_windows", "nao")).StartWithWindows);
        }

        static string Few(string ini)
        {
            Config c = Config.Parse(ini);
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2}", c.FastSpeed, c.DeadZone, c.StartWithWindows);
        }

        /// <summary>Todos os valores, para uma opção nova não escapar da comparação com o modelo.</summary>
        static string Describe(Config c)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6} {7} {8} {9} {10} {11} {12} {13} {14} {15} {16} {17}",
                c.FastSpeed, c.SlowSpeed, c.DeadZone, c.Curve, c.FastOnRight, c.HoldY, c.HoldView, c.HoldPause, c.VolumeRepeat, c.ScrollRepeat,
                c.StartWithWindows, c.PauseInGames, c.SilenceGameBar, c.CloseFullscreen, c.SpaceInBrowser,
                string.Join("+", c.Browsers.ToArray()), string.Join("+", c.AlwaysPause.ToArray()), string.Join("+", c.NeverPause.ToArray()));
        }

        static void WindowRules()
        {
            Section("Tela cheia");
            Rect screen = new Rect(0, 0, 1920, 1080);
            // Valores lidos do Brave em tela cheia neste PC: zoomed, mas sem barra de título.
            Check("Brave em tela cheia", true, ActiveApp.CoversScreen(new Rect(0, 0, 1920, 1080), screen, true, false));
            Check("Jogo sem borda", true, ActiveApp.CoversScreen(new Rect(0, 0, 1920, 1080), screen, false, false));
            Check("Janela maximizada", false, ActiveApp.CoversScreen(new Rect(-8, -8, 1928, 1040), screen, true, true));
            Check("Maximizada com a barra de tarefas escondida", false, ActiveApp.CoversScreen(new Rect(-8, -8, 1928, 1088), screen, true, true));
            Check("Janela comum", false, ActiveApp.CoversScreen(new Rect(100, 100, 900, 700), screen, false, true));
            Check("Área de trabalho e menu Iniciar não contam", true, ActiveApp.IsShell("Explorer") && ActiveApp.IsShell("SearchHost"));
            Check("Y vale em pasta aberta e em programas", true, ActiveApp.IsManageable("explorer", "CabinetWClass") && ActiveApp.IsManageable("brave", "Chrome_WidgetWin_1"));
            Check("Y não vale na área de trabalho, na barra de tarefas nem no menu Iniciar", false,
                ActiveApp.IsManageable("explorer", "Progman") || ActiveApp.IsManageable("explorer", "WorkerW") || ActiveApp.IsManageable("explorer", "Shell_TrayWnd") || ActiveApp.IsManageable("startmenuexperiencehost", "Windows.UI.Core.CoreWindow"));
            Check("Programa comum não é do sistema", false, ActiveApp.IsShell("jogo"));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;

namespace ControlePC
{
    /// <summary>Gamepad, Engine e Loop juntos, no mesmo passo do uso real. Só o relógio, os controles e a janela são falsos.</summary>
    static partial class Simulate
    {
        class Rig
        {
            public readonly PadState?[] Slots = new PadState?[4];
            public readonly Loop Loop;
            public readonly List<string> Log = new List<string>(), Motors = new List<string>(), Shown = new List<string>();
            public AppInfo App;
            public int X, Trims, Interval;
            public long Now = 10000;
            long next = 10000;

            public Rig(string ini, AppInfo app, int pads)
            {
                App = app;
                for (int i = 0; i < pads; i++) Slots[i] = new PadState();
                Gamepad gamepad = new Gamepad(
                    delegate(uint i, out PadState p) { p = Slots[i].GetValueOrDefault(); return Slots[i].HasValue; },
                    delegate(uint i, bool on) { Motors.Add((i + 1) + (on ? "+" : "-") + Now); });
                Loop = new Loop(Config.Parse(ini), delegate(Status s) { Shown.Add(s.ToString()); }, gamepad,
                    delegate(Config c) { return App; },
                    delegate(Act a, IntPtr w) { Log.Add(a.ToString()); },
                    delegate(int x, int y) { X += x; });
                Loop.TrimMemory = delegate { Trims++; };
                Run(300);
            }

            public string Status { get { return Shown[Shown.Count - 1]; } }
            public string Text { get { return string.Join(" ", Log.ToArray()); } }

            public Rig Run(int ms)
            {
                long end = Now + ms;
                while (next < end)
                {
                    Now = Math.Max(Now, next);
                    Interval = Loop.Tick(Now / 1000.0 + 1e-7);
                    next = Now + Interval;
                }
                Now = end;
                return this;
            }

            /// <summary>O primeiro controle passa a mandar estes botões.</summary>
            public Rig Hold(int ms, Btn b) { return Hold(ms, b, 0); }
            public Rig Hold(int ms, Btn b, float lx) { Slots[0] = Pad(b, lx); return Run(ms); }

            /// <summary>Quanto tempo o motor ficou ligado; -1 se nunca recebeu ordem de parar.</summary>
            public int Buzz(int pad)
            {
                long on = -1, off = -1;
                foreach (string m in Motors)
                {
                    if (m.StartsWith(pad + "+")) on = long.Parse(m.Substring(2));
                    if (m.StartsWith(pad + "-")) off = long.Parse(m.Substring(2));
                }
                return off < on || on < 0 ? -1 : (int)(off - on);
            }
        }

        static PadState Pad(Btn b, float lx)
        {
            PadState p = new PadState();
            p.Pressed = b; p.LX = lx;
            return p;
        }

        static void LoopRules()
        {
            Section("Laço completo: um controle sai e outro fica");
            Rig r = new Rig("", Notepad, 2).Hold(100, Btn.A);
            r.Slots[0] = null; r.Run(50);
            Check("Sair com A apertado solta o clique", "LeftDown LeftUp", r.Text);
            Check("... sem mostrar que ficou sem controle", "Active", string.Join(" ", r.Shown.ToArray()));
            r.Slots[1] = Pad(Btn.X, 0); r.Run(50);
            Check("... e o que ficou responde na hora", "LeftDown LeftUp PlayPause", r.Text);

            r = new Rig("", Notepad, 2);
            r.Slots[0] = null; r.Slots[1] = Pad(Btn.None, 1); r.X = 0; r.Run(1000);
            Between("O cursor do que ficou não congela", 1700, 1810, r.X);

            r = new Rig("", Brave, 2).Hold(300, Btn.Y); r.Slots[0] = null; r.Run(300);
            Check("Sair com Y apertado não minimiza", "", r.Text);
            r = new Rig("", Brave, 2).Hold(300, Btn.View); r.Slots[0] = null; r.Run(300);
            Check("Sair com View apertado não muda a tela cheia", "", r.Text);

            r = new Rig("", Notepad, 2); r.Slots[0] = null; r.Slots[1] = null; r.Run(50);
            Check("Sair os dois mostra que ficou sem controle", "NoPad 2000", r.Status + " " + r.Interval);

            Section("Laço completo: ligado pelo Menu dentro de um jogo");
            r = new Rig("", Game, 2).Hold(1500, Btn.Menu).Hold(300, Btn.None);
            Check("Segurar Menu liga", "Active", r.Status);
            r.Slots[0] = null; r.Run(5000);
            Check("Um dos dois controles sair não desliga", "Active", r.Status);
            r = new Rig("", Game, 1).Hold(1500, Btn.Menu).Hold(300, Btn.None);
            r.Slots[0] = null; r.Run(3000).Hold(3000, Btn.None);
            Check("O controle cair e voltar, na mesma janela, não desliga", "Active", r.Status);
            r.Slots[0] = null; r.Run(3000); r.App = Brave; r.Hold(3000, Btn.None); r.App = Game; r.Run(500);
            Check("... mas trocar de janela enquanto isso desliga", "AutoPaused", r.Status);
            r = new Rig("", Game, 1).Hold(1500, Btn.Menu).Hold(300, Btn.None);
            r.App = new AppInfo(); r.Run(20); r.App = Game; r.Run(500);
            Check("Um instante sem janela em foco não desliga", "Active", r.Status);

            r = new Rig("", Brave, 1).Hold(500, Btn.Menu); r.Slots[0] = null; r.Run(1000);
            r.Hold(1200, Btn.Menu);
            Check("Menu contado antes de cair não vale na volta", "Active", r.Status);
            r.Hold(2000, Btn.Menu);
            Check("... mas segurar mais 1 s vale", "Paused", r.Status);

            int slowest = 0;
            for (int phase = 0; phase < 200; phase += 7)
            {
                r = new Rig("", Game, 1).Hold(1000 + phase, Btn.None);
                long start = r.Now;
                while (r.Status != "Active" && r.Now - start < 3000) r.Hold(1, Btn.Menu);
                slowest = Math.Max(slowest, (int)(r.Now - start));
            }
            Check("Pausado, lê mais rápido enquanto conta o Menu", 33, new Rig("", Game, 1).Hold(500, Btn.Menu).Interval);
            Between("Pausado, ligar leva no máximo 1,25 s", 1000, 1250, slowest);
            r = new Rig("", Brave, 1).Hold(3000, Btn.Menu);
            Check("Depois de desligar, Menu ainda apertado não mantém a leitura rápida", 200, r.Interval);

            Section("Laço completo: vibração, memória e saída");
            r = new Rig("", Brave, 1).Hold(1500, Btn.Menu).Hold(1000, Btn.None);
            Between("Desligar vibra perto de 200 ms", 195, 240, r.Buzz(1));
            r.Motors.Clear(); r.Hold(1500, Btn.Menu).Hold(1000, Btn.None);
            Between("Ligar vibra perto de 400 ms", 395, 440, r.Buzz(1));
            r = new Rig("", Game, 1);
            while (r.Motors.Count == 0) r.Hold(1, Btn.Menu);
            r.Run(50); r.Slots[0] = null; r.Run(50); r.Hold(3000, Btn.None);
            Between("Controle que cai vibrando recebe a ordem de parar", 0, 2500, r.Buzz(1));

            r = new Rig("", Brave, 1).Run(10000);
            Check("Ligado, não devolve memória", 0, r.Trims);
            r.Hold(1100, Btn.Menu); r.Hold(1500, Btn.None);
            Check("Desligado há pouco, ainda não", 0, r.Trims);
            r.Hold(10000, Btn.None);
            Check("Desligado há 2 s, devolve uma vez só", 1, r.Trims);

            Check("Sair com A apertado solta o clique", "LeftDown LeftUp", RunThread(false));
            Check("Um erro inesperado solta o clique e aparece no ícone", "LeftDown LeftUp Failed", RunThread(true));
        }

        /// <summary>A thread de verdade, com A apertado, até o programa sair ou dar erro.</summary>
        static string RunThread(bool crash)
        {
            List<string> log = new List<string>();
            bool boom = false;
            Gamepad gamepad = new Gamepad(delegate(uint i, out PadState p) { p = Pad(i == 0 && log.Count > 0 ? Btn.A : Btn.None, 0); return i == 0; }, delegate { });
            Loop loop = new Loop(new Config(), delegate(Status s) { lock (log) log.Add(s.ToString()); }, gamepad,
                delegate { if (boom) throw new InvalidOperationException("teste"); return Notepad; },
                delegate(Act a, IntPtr w) { lock (log) log.Add(a.ToString()); }, delegate { });
            loop.TrimMemory = delegate { };
            loop.Start();
            for (int i = 0; i < 200 && log.Count < 2; i++) Thread.Sleep(5);
            boom = crash;
            for (int i = 0; crash && i < 200 && log.Count < 4; i++) Thread.Sleep(5);
            loop.Stop();
            lock (log) return string.Join(" ", log.ToArray()).Replace("Active ", "");
        }

        /// <summary>Aperta, confere de novo depois do tempo exato e solta 1 ms depois.</summary>
        static string Exactly(Btn b, int ms)
        {
            Fake f = new Fake("", Brave);
            f.Engine.Step(true, Pad(b, 0), Brave, f.Now, 0);
            f.Engine.Step(true, Pad(b, 0), Brave, f.Now + ms, 0);
            f.Engine.Step(true, Pad(Btn.None, 0), Brave, f.Now + ms + 1, 0);
            return (f.Text + " " + f.Engine.Status).Trim();
        }

        static void ExactLimits()
        {
            Section("Limites exatos");
            Check("Y por 799 ms é toque", "Minimize Active", Exactly(Btn.Y, 799));
            Check("Y por 800 ms fecha", "CloseWindow Active", Exactly(Btn.Y, 800));
            Check("View por 599 ms é toque", "Fullscreen Active", Exactly(Btn.View, 599));
            Check("View por 600 ms abre o teclado", "ToggleKeyboard Active", Exactly(Btn.View, 600));
            Check("Menu por 999 ms não desliga", "Active", Exactly(Btn.Menu, 999));
            Check("Menu por 1000 ms desliga", "Paused", Exactly(Btn.Menu, 1000));

            Section("Y e jogos");
            Fake f = new Fake("nunca_pausar=jogo", Game);
            Check("Y segurado não fecha um jogo em tela cheia", "", f.Hold(3000, Btn.Y).Hold(100, Btn.None).Text);
            Check("... mas o toque minimiza", "Minimize", f.Tap(Btn.Y).Text);
            Check("... a janela conferida, e não outra", Window2, f.Target);
            Check("fechar_tela_cheia=sim libera", "CloseWindow",
                new Fake("nunca_pausar=jogo\nfechar_tela_cheia=sim", Game).Hold(3000, Btn.Y).Hold(100, Btn.None).Text);
            f = new Fake("", BraveFull).Hold(3000, Btn.Y);
            Check("Navegador em tela cheia continua fechando", "CloseWindow 1", f.Text + " " + f.Target);
            Check("Y com A segurado é ignorado", "LeftDown LeftUp",
                new Fake("", Notepad).Hold(200, Btn.A).Hold(1500, Btn.A | Btn.Y).Hold(100, Btn.A).Hold(100, Btn.None).Text);
            Check("A apertado no meio do Y cancela o Y", "LeftDown LeftUp",
                new Fake("", Notepad).Hold(200, Btn.Y).Hold(1500, Btn.A | Btn.Y).Hold(100, Btn.Y).Hold(100, Btn.None).Text);

            Section("Atrasos e trocas no meio");
            f = new Fake("", Notepad).Hold(8, Btn.DPadDown);
            f.Now += 3600000; f.Hold(24, Btn.DPadDown);
            Check("Rolagem não dispara uma rajada depois de 1 h suspenso", 2, f.Log.Count);
            f = new Fake("", Notepad).Hold(80, Btn.None, 1, 0, 0, 0);
            int before = f.MoveX;
            f.Engine.Step(true, Pad(Btn.None, 1), Notepad, f.Now + 3600000, 3600);
            Between("O cursor não salta depois de 1 h suspenso", 80, 91, f.MoveX - before);
            f = new Fake("", Notepad).Hold(100, Btn.A); f.Engine.Config = Config.Parse("sempre_pausar=notepad"); f.Hold(300, Btn.A);
            Check("Recarregar a configuração e pausar com A apertado solta o clique", "LeftDown LeftUp", f.Text);
            Check("nunca_pausar vence sempre_pausar", "Active", new Fake("sempre_pausar=jogo\nnunca_pausar=jogo", Game).Engine.Status.ToString());
            Check("LT e RT com outro botão não atrapalham", "PlayPause", new Fake("", Notepad).Hold(100, Btn.LT | Btn.RT).Hold(100, Btn.LT | Btn.RT | Btn.X).Hold(100, Btn.None).Text);
            Between("Metade do curso com a curva padrão", 300, 312, new Fake("", Notepad).Hold(1000, Btn.None, 0.5f, 0, 0, 0).MoveX);
            Between("curva=1 é proporcional", 725, 745, new Fake("curva=1", Notepad).Hold(1000, Btn.None, 0.5f, 0, 0, 0).MoveX);
            Check("zona_morta=0.9 ignora 0,89", 0, new Fake("zona_morta=0.9", Notepad).Hold(1000, Btn.None, 0.89f, 0, 0, 0).MoveX);
        }
    }
}

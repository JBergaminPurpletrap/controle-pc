using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace ControlePC
{
    static class Program
    {
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
        [DllImport("kernel32.dll")] static extern int GetFileType(IntPtr handle);

        [STAThread]
        static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (mode == "--simular" || mode == "--diagnostico") return RunInConsole(mode, args);

            bool first;
            using (new Mutex(true, @"Local\ControlePC", out first))
            {
                if (!first) return 0;
                Application.Run(new Tray());
            }
            return 0;
        }

        /// <summary>É um programa de janela: sem saída redirecionada, precisa criar o próprio terminal.</summary>
        static int RunInConsole(string mode, string[] args)
        {
            int type = GetFileType(GetStdHandle(-11));
            bool redirected = type == 1 || type == 3;   // arquivo ou pipe
            if (redirected)
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
            else
            {
                AllocConsole();
                Console.OutputEncoding = new UTF8Encoding(false);
                Console.Title = "Controle PC " + mode;
            }

            if (mode == "--diagnostico")
            {
                int seconds;
                Diagnose(redirected, args.Length > 1 && int.TryParse(args[1], out seconds) ? seconds : 0);
                return 0;
            }
            int result = Simulate.Run(Console.Out);
            if (!redirected) { Console.WriteLine("Aperte uma tecla para fechar."); Console.ReadKey(true); }
            return result;
        }

        /// <summary>Mostra o que o controle envia, sem mexer no mouse.</summary>
        static void Diagnose(bool redirected, int seconds)
        {
            Console.WriteLine("Mexa no controle. Nada é enviado ao Windows. Feche esta janela para sair.");
            Gamepad gamepad = new Gamepad();
            ActiveApp activeApp = new ActiveApp();
            Config cfg = Config.Load();
            Stopwatch clock = Stopwatch.StartNew();
            string last = null;
            while (seconds == 0 || clock.ElapsedMilliseconds < seconds * 1000)
            {
                PadState p;
                bool connected = gamepad.Read(clock.ElapsedMilliseconds, out p);
                AppInfo app = activeApp.Get(cfg);
                string text = !connected ? "Sem controle" : string.Format(
                    "Controle {0} | esq {1,5:0.00} {2,5:0.00} | dir {3,5:0.00} {4,5:0.00} | {5}",
                    gamepad.Connected, p.LX, p.LY, p.RX, p.RY, p.Down == Btn.None ? "nenhum botão" : p.Down.ToString());
                text += " | " + (app.Process ?? "?") + (app.IsBrowser ? " (navegador)" : "") + (app.Fullscreen ? " (tela cheia)" : "");
                if (text != last)
                {
                    if (redirected) Console.WriteLine(text);
                    else Console.Write("\r" + text.PadRight(Console.WindowWidth - 1).Substring(0, Console.WindowWidth - 1));
                    last = text;
                }
                Thread.Sleep(connected ? 33 : 500);
            }
        }
    }

    /// <summary>Laço principal: lê o controle, passa ao Engine e dorme o tempo que ele pedir.</summary>
    class Loop
    {
        readonly Engine engine;
        readonly Action<Status> statusChanged;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread thread;
        volatile bool stopping;

        public Loop(Config cfg, Action<Status> statusChanged)
        {
            this.statusChanged = statusChanged;
            engine = new Engine(cfg, Actions.Send, Actions.Move);
            thread = new Thread(Run, 256 * 1024);
            thread.IsBackground = true;
            thread.Name = "Controle";
        }

        public Config Config { get { return engine.Config; } set { engine.Config = value; } }
        public bool ManuallyPaused { get { return engine.ManuallyPaused; } }
        public void Start() { thread.Start(); }
        public void TogglePause() { engine.RequestToggle(); wake.Set(); }
        public void Stop() { stopping = true; wake.Set(); thread.Join(1000); }

        void Run()
        {
            Gamepad gamepad = new Gamepad();
            ActiveApp activeApp = new ActiveApp();
            // Vibrada longa ao ligar, curta ao desligar: dá para saber sem olhar para a tela.
            engine.MenuToggled = delegate(bool on) { gamepad.Vibrate(on ? 400 : 200); };
            Stopwatch clock = Stopwatch.StartNew();
            double last = 0;
            Status shown = Status.NoPad;
            using (Sleeper sleeper = new Sleeper(wake))
            {
                try
                {
                    while (!stopping)
                    {
                        PadState pad;
                        bool connected = gamepad.Read(clock.ElapsedMilliseconds, out pad);
                        AppInfo app = connected ? activeApp.Get(engine.Config) : new AppInfo();
                        double now = clock.Elapsed.TotalSeconds;
                        int wait = engine.Step(connected, pad, app, (long)(now * 1000), now - last);
                        last = now;
                        if (engine.Status != shown) { shown = engine.Status; statusChanged(shown); }
                        sleeper.Sleep(wait);
                    }
                }
                finally { engine.Release(); gamepad.StopVibration(); }
            }
        }
    }

    /// <summary>
    /// Espera precisa. O Sleep comum arredonda para uns 15 ms, o que daria 64 leituras por segundo;
    /// este timer chega a 8 ms sem acelerar o relógio do Windows inteiro.
    /// </summary>
    class Sleeper : IDisposable
    {
        [DllImport("kernel32.dll", EntryPoint = "CreateWaitableTimerExW")]
        static extern IntPtr CreateWaitableTimerEx(IntPtr security, IntPtr name, uint flags, uint access);
        [DllImport("kernel32.dll")]
        static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long due, int period, IntPtr routine, IntPtr arg, bool resume);

        class TimerHandle : WaitHandle
        {
            public TimerHandle(IntPtr handle) { SafeWaitHandle = new SafeWaitHandle(handle, true); }
        }

        readonly WaitHandle[] handles;   // [0] acorda antes da hora, [1] timer

        public Sleeper(WaitHandle wake)
        {
            const uint HighResolution = 2, AllAccess = 0x1F0003;
            IntPtr timer = CreateWaitableTimerEx(IntPtr.Zero, IntPtr.Zero, HighResolution, AllAccess);
            handles = timer == IntPtr.Zero ? new WaitHandle[] { wake } : new WaitHandle[] { wake, new TimerHandle(timer) };
        }

        public void Sleep(int ms)
        {
            long due = -10000L * ms;   // negativo = a partir de agora, em unidades de 100 ns
            if (handles.Length == 2 && SetWaitableTimer(handles[1].SafeWaitHandle, ref due, 0, IntPtr.Zero, IntPtr.Zero, false))
                WaitHandle.WaitAny(handles);
            else
                handles[0].WaitOne(ms);
        }

        public void Dispose() { if (handles.Length == 2) handles[1].Dispose(); }
    }
}

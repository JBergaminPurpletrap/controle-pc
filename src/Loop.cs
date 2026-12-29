using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ControlePC
{
    /// <summary>
    /// Laço principal: lê o controle, passa ao Engine e dorme o tempo que ele pedir.
    /// Controle, janela em foco e envio entram pelo construtor, para a simulação rodar este mesmo passo.
    /// </summary>
    class Loop
    {
        const double TrimAfter = 2;

        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr min, IntPtr max);

        readonly Gamepad gamepad;
        readonly Func<Config, AppInfo> foreground;
        readonly Engine engine;
        readonly Action<Status> statusChanged;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread thread;
        volatile bool stopping;
        volatile Exception error;

        double last;
        Status shown = Status.NoPad;
        double trimAt = TrimAfter;   // quando devolver memória; infinito = não devolver

        /// <summary>Entrega ao Windows a memória que não está em uso.</summary>
        public Action TrimMemory = delegate { SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1)); };

        public Loop(Config cfg, Action<Status> statusChanged)
            : this(cfg, statusChanged, new Gamepad(), new ActiveApp().Get, Actions.Send, Actions.Move) { }

        public Loop(Config cfg, Action<Status> statusChanged, Gamepad gamepad, Func<Config, AppInfo> foreground,
            Action<Act, IntPtr> send, Action<int, int> move)
        {
            this.statusChanged = statusChanged; this.gamepad = gamepad; this.foreground = foreground;
            engine = new Engine(cfg, send, move);
            // Vibrada longa ao ligar, curta ao desligar: dá para saber sem olhar para a tela.
            engine.MenuToggled = delegate(bool on) { gamepad.Vibrate(on ? 400 : 200); };
            thread = new Thread(Run, 256 * 1024);
            thread.IsBackground = true;
            thread.Name = "Controle";
        }

        public Config Config { get { return engine.Config; } set { engine.Config = value; } }
        public bool ManuallyPaused { get { return engine.ManuallyPaused; } }
        /// <summary>O erro que parou o laço, ou null.</summary>
        public Exception Error { get { return error; } }
        public void Start() { thread.Start(); }
        public void TogglePause() { engine.RequestToggle(); wake.Set(); }
        public void Stop() { stopping = true; wake.Set(); thread.Join(1000); }

        void Run()
        {
            Stopwatch clock = Stopwatch.StartNew();
            try
            {
                using (Sleeper sleeper = new Sleeper(wake))
                    while (!stopping) sleeper.Sleep(Tick(clock.Elapsed.TotalSeconds));
            }
            // Sem isto, um erro fecharia o programa com o clique preso. Assim ele aparece no ícone.
            catch (Exception e) { error = e; }
            engine.Release();
            if (error != null) statusChanged(Status.Failed);
            try { gamepad.StopVibration(); }
            catch (Exception) { }   // o controle já não responde
        }

        /// <summary>Um passo do laço. Recebe os segundos do relógio e devolve quantos ms esperar.</summary>
        public int Tick(double now)
        {
            long ms = (long)(now * 1000);
            PadState pad;
            bool connected = gamepad.Read(ms, out pad);
            AppInfo app = connected ? foreground(engine.Config) : new AppInfo();
            int wait = engine.Step(connected, pad, app, ms, now - last);
            last = now;
            if (engine.Status != shown)
            {
                shown = engine.Status; statusChanged(shown);
                trimAt = shown == Status.Active ? double.PositiveInfinity : now + TrimAfter;
            }
            // Desligado, entrega ao jogo a memória que não está em uso.
            if (now >= trimAt) { trimAt = double.PositiveInfinity; TrimMemory(); }
            return wait;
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

        const int PreciseBelow = 20;   // em ms; a espera comum erra por até uns 15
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
            // Só o cursor em movimento precisa de precisão; nas esperas longas, a comum pesa menos.
            if (ms < PreciseBelow && handles.Length == 2 && SetWaitableTimer(handles[1].SafeWaitHandle, ref due, 0, IntPtr.Zero, IntPtr.Zero, false))
                WaitHandle.WaitAny(handles);
            else
                handles[0].WaitOne(ms);
        }

        public void Dispose() { if (handles.Length == 2) handles[1].Dispose(); }
    }
}

using System;

namespace ControlePC
{
    enum Status { NoPad, Active, Paused, AutoPaused, Failed }

    /// <summary>
    /// Junta controle, janela em primeiro plano e configuração e decide o que fazer.
    /// Não chama o Windows: recebe o relógio e devolve quantos ms esperar até a próxima leitura.
    /// </summary>
    class Engine
    {
        const int InUse = 8, Idle = 33, WhenPaused = 200, NoPadSearch = 2000;
        const int IdleAfter = 1000;

        readonly Action<int, int> move;
        readonly Buttons buttons;
        readonly CursorMotion cursor = new CursorMotion();

        volatile Config cfg;
        volatile bool toggleRequested;
        volatile bool manual;
        volatile Status status = Status.NoPad;
        bool wasConnected, wasPaused;
        IntPtr resumedWindow;   // janela em que o usuário retomou por cima da pausa automática
        long lastUse;

        public Engine(Config cfg, Action<Act, IntPtr> send, Action<int, int> move)
        {
            this.cfg = cfg; this.move = move;
            buttons = new Buttons(send);
        }

        /// <summary>Chamado quando Menu segurado liga (true) ou desliga (false) o mapeamento.</summary>
        public Action<bool> MenuToggled = delegate { };

        public Config Config { get { return cfg; } set { cfg = value; } }
        public Status Status { get { return status; } }
        public bool ManuallyPaused { get { return manual; } }

        /// <summary>Pausar/Retomar pelo menu do ícone. Pode vir de outra thread.</summary>
        public void RequestToggle() { toggleRequested = true; }

        /// <summary>Solta o que estiver preso antes de o programa fechar.</summary>
        public void Release() { buttons.Reset(Btn.None); }

        public int Step(bool connected, PadState pad, AppInfo app, long now, double seconds)
        {
            Config c = cfg;
            // Sem controle ou no meio de uma troca de janela não há o que comparar: a escolha continua valendo.
            if (connected && app.Window != IntPtr.Zero && app.Window != resumedWindow) resumedWindow = IntPtr.Zero;
            bool auto = AutoPause(app, c);
            if (toggleRequested) { toggleRequested = false; Toggle(ref auto, app, c); }

            if (!connected)
            {
                if (wasConnected) { buttons.Reset(Btn.None); cursor.Reset(); wasConnected = false; }
                status = Status.NoPad;
                return NoPadSearch;
            }
            if (!wasConnected) { wasConnected = true; buttons.Reset(pad.Pressed); buttons.RestartMenu(); lastUse = now; }
            else if (pad.OneLeft) { buttons.Reset(pad.Pressed); cursor.Reset(); }

            if (buttons.MenuHeld(pad.Pressed, now, c))
            {
                Toggle(ref auto, app, c);
                MenuToggled(!manual && !auto);
            }

            bool paused = manual || auto;
            if (paused != wasPaused) { wasPaused = paused; buttons.Reset(pad.Pressed); cursor.Reset(); lastUse = now; }
            status = manual ? Status.Paused : auto ? Status.AutoPaused : Status.Active;
            if (paused) return buttons.CountingMenu ? Idle : WhenPaused;

            int dx, dy;
            cursor.Step(pad, c, seconds, out dx, out dy);
            if (dx != 0 || dy != 0) move(dx, dy);
            buttons.Update(pad.Pressed, app, now, c);

            if (pad.Pressed != Btn.None || CursorMotion.Outside(pad.LX, pad.LY, c.DeadZone) || CursorMotion.Outside(pad.RX, pad.RY, c.DeadZone))
                lastUse = now;
            return now - lastUse < IdleAfter ? InUse : Idle;
        }

        void Toggle(ref bool auto, AppInfo app, Config c)
        {
            if (!manual && !auto)
            {
                // Ligado à mão em um jogo: desligar volta à pausa automática, que acaba ao sair dele.
                resumedWindow = IntPtr.Zero;
                auto = AutoPause(app, c);
                manual = !auto;
                return;
            }
            manual = false;
            if (auto) { resumedWindow = app.Window; auto = false; }
        }

        bool AutoPause(AppInfo app, Config c)
        {
            if (app.Window == IntPtr.Zero || app.Window == resumedWindow) return false;
            if (app.Process != null && c.NeverPause.Contains(app.Process)) return false;
            if (app.Process != null && c.AlwaysPause.Contains(app.Process)) return true;
            return c.PauseInGames && app.Fullscreen && !app.IsBrowser;
        }
    }
}

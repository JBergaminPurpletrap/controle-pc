using System;

namespace ControlePC
{
    /// <summary>Regras de toque, segurar, repetir e combinações. Só decide; quem envia é Actions.</summary>
    class Buttons
    {
        const Btn ViewAndMenu = Btn.View | Btn.Menu;

        readonly Action<Act, IntPtr> send;
        Btn blocked;            // já estavam apertados ao começar: ignorar até soltar
        Btn previous;
        bool leftDown;

        long yStart; bool yDone; IntPtr yWindow;
        long viewStart; bool viewDone, viewCancelled;
        long menuStart = -1; bool menuDone;
        long nextVolumeDown, nextVolumeUp, nextScrollUp, nextScrollDown;

        public Buttons(Action<Act, IntPtr> send) { this.send = send; }

        void Emit(Act act) { send(act, IntPtr.Zero); }

        /// <summary>Solta o clique e ignora o que estiver apertado até ser solto.</summary>
        public void Reset(Btn down)
        {
            if (leftDown) { leftDown = false; Emit(Act.LeftUp); }
            blocked = down;
            previous = Btn.None;
        }

        /// <summary>Recomeça a contagem do Menu: o tempo de antes de o controle cair não vale.</summary>
        public void RestartMenu() { menuStart = -1; menuDone = false; }

        /// <summary>Menu apertado e ainda sem completar o tempo.</summary>
        public bool CountingMenu { get { return menuStart >= 0 && !menuDone; } }

        /// <summary>True uma vez, quando Menu completa o tempo. Vale também em pausa: é o que liga e desliga.</summary>
        public bool MenuHeld(Btn down, long now, Config cfg)
        {
            if ((down & Btn.Menu) == 0) { RestartMenu(); return false; }
            if (menuStart < 0) menuStart = now;
            if (menuDone || now - menuStart < cfg.HoldPause) return false;
            menuDone = true;
            return true;
        }

        public void Update(Btn raw, AppInfo app, long now, Config cfg)
        {
            blocked &= raw;
            Btn down = raw & ~blocked;
            Btn pressed = down & ~previous;
            Btn released = previous & ~down;
            previous = down;

            if ((pressed & Btn.A) != 0) { leftDown = true; Emit(Act.LeftDown); }
            if ((released & Btn.A) != 0 && leftDown) { leftDown = false; Emit(Act.LeftUp); }
            if ((pressed & Btn.B) != 0) Emit(app.IsBrowser && app.Fullscreen ? Act.Escape : Act.MouseBack);
            if ((pressed & Btn.X) != 0) Emit(app.IsBrowser && cfg.SpaceInBrowser ? Act.Space : Act.PlayPause);
            if ((pressed & Btn.LB) != 0 && app.IsBrowser) Emit(Act.PrevTab);
            if ((pressed & Btn.RB) != 0 && app.IsBrowser) Emit(Act.NextTab);

            Repeat(Btn.DPadLeft, Act.VolumeDown, cfg.VolumeRepeat, down, pressed, now, ref nextVolumeDown);
            Repeat(Btn.DPadRight, Act.VolumeUp, cfg.VolumeRepeat, down, pressed, now, ref nextVolumeUp);
            Repeat(Btn.DPadUp, Act.ScrollUp, cfg.ScrollRepeat, down, pressed, now, ref nextScrollUp);
            Repeat(Btn.DPadDown, Act.ScrollDown, cfg.ScrollRepeat, down, pressed, now, ref nextScrollDown);

            UpdateY(down, pressed, released, app, now, cfg);
            UpdateView(raw, down, pressed, released, app, now, cfg);
        }

        void UpdateY(Btn down, Btn pressed, Btn released, AppInfo app, long now, Config cfg)
        {
            if ((pressed & Btn.Y) != 0)
            {
                yStart = now; yDone = false;
                yWindow = app.CanManage ? app.Window : IntPtr.Zero;
            }
            if ((down & Btn.A) != 0) yWindow = IntPtr.Zero;   // no meio de um arrasto, Y é esbarrão
            // Só vale na mesma janela em que o Y foi apertado: se o foco mudar no meio, nada é fechado.
            bool sameWindow = yWindow != IntPtr.Zero && app.Window == yWindow;
            if ((down & Btn.Y) != 0 && !yDone && now - yStart >= cfg.HoldY)
            {
                yDone = true;
                // Tela cheia fora do navegador costuma ser um jogo: fechar perderia o progresso.
                bool allowed = !app.Fullscreen || app.IsBrowser || cfg.CloseFullscreen;
                if (sameWindow && allowed) send(Act.CloseWindow, yWindow);
            }
            if ((released & Btn.Y) != 0 && !yDone && sameWindow) send(Act.Minimize, yWindow);
        }

        void UpdateView(Btn raw, Btn down, Btn pressed, Btn released, AppInfo app, long now, Config cfg)
        {
            if ((raw & ViewAndMenu) == ViewAndMenu) viewCancelled = true;

            if ((pressed & Btn.View) != 0) { viewStart = now; viewDone = false; }
            if (!viewCancelled && !viewDone)
            {
                if ((down & Btn.View) != 0 && now - viewStart >= cfg.HoldView) { viewDone = true; Emit(Act.ToggleKeyboard); }
                if ((released & Btn.View) != 0 && app.IsBrowser) Emit(Act.Fullscreen);
            }

            if ((raw & ViewAndMenu) == Btn.None) viewCancelled = false;
        }

        void Repeat(Btn button, Act act, int every, Btn down, Btn pressed, long now, ref long next)
        {
            if ((down & button) == 0) return;
            if ((pressed & button) == 0 && now < next) return;
            Emit(act);
            // Mantém o ritmo, mas sem disparar uma rajada depois de um atraso.
            next = (pressed & button) == 0 && now - next < every ? next + every : now + every;
        }
    }
}

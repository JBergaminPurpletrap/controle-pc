using System;

namespace ControlePC
{
    /// <summary>Regras de toque, segurar, repetir e combinações. Só decide; quem envia é Actions.</summary>
    class Buttons
    {
        const Btn Combo = Btn.View | Btn.Menu;

        readonly Action<Act> emit;
        Btn blocked;            // já estavam apertados ao começar: ignorar até soltar
        Btn previous;
        bool leftDown;

        long yStart; bool yDone; IntPtr yWindow;
        long viewStart; bool viewDone, viewCancelled;
        long menuStart = -1; bool menuDone;
        long nextVolumeDown, nextVolumeUp, nextScrollUp, nextScrollDown;

        public Buttons(Action<Act> emit) { this.emit = emit; }

        /// <summary>Solta o clique e ignora o que estiver apertado até ser solto.</summary>
        public void Reset(Btn down)
        {
            if (leftDown) { leftDown = false; emit(Act.LeftUp); }
            blocked = down;
            previous = Btn.None;
        }

        /// <summary>True uma vez, quando Menu completa o tempo. Vale também em pausa: é o que liga e desliga.</summary>
        public bool MenuHeld(Btn down, long now, Config cfg)
        {
            if ((down & Btn.Menu) == 0) { menuStart = -1; menuDone = false; return false; }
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

            if ((pressed & Btn.A) != 0) { leftDown = true; emit(Act.LeftDown); }
            if ((released & Btn.A) != 0 && leftDown) { leftDown = false; emit(Act.LeftUp); }
            if ((pressed & Btn.B) != 0) emit(app.IsBrowser && app.Fullscreen ? Act.Escape : Act.MouseBack);
            if ((pressed & Btn.X) != 0) emit(app.IsBrowser && cfg.SpaceInBrowser ? Act.Space : Act.PlayPause);
            if ((pressed & Btn.LB) != 0 && app.IsBrowser) emit(Act.PrevTab);
            if ((pressed & Btn.RB) != 0 && app.IsBrowser) emit(Act.NextTab);

            Repeat(Btn.Left, Act.VolumeDown, cfg.VolumeRepeat, down, pressed, now, ref nextVolumeDown);
            Repeat(Btn.Right, Act.VolumeUp, cfg.VolumeRepeat, down, pressed, now, ref nextVolumeUp);
            Repeat(Btn.Up, Act.ScrollUp, cfg.ScrollRepeat, down, pressed, now, ref nextScrollUp);
            Repeat(Btn.Down, Act.ScrollDown, cfg.ScrollRepeat, down, pressed, now, ref nextScrollDown);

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
            // Só vale na mesma janela em que o Y foi apertado: se o foco mudar no meio, nada é fechado.
            bool sameWindow = yWindow != IntPtr.Zero && app.Window == yWindow;
            if ((down & Btn.Y) != 0 && !yDone && now - yStart >= cfg.HoldY)
            {
                yDone = true;
                if (sameWindow) emit(Act.CloseWindow);
            }
            if ((released & Btn.Y) != 0 && !yDone && sameWindow) emit(Act.Minimize);
        }

        void UpdateView(Btn raw, Btn down, Btn pressed, Btn released, AppInfo app, long now, Config cfg)
        {
            if ((raw & Combo) == Combo) viewCancelled = true;

            if ((pressed & Btn.View) != 0) { viewStart = now; viewDone = false; }
            if (!viewCancelled && !viewDone)
            {
                if ((down & Btn.View) != 0 && now - viewStart >= cfg.HoldView) { viewDone = true; emit(Act.ToggleKeyboard); }
                if ((released & Btn.View) != 0 && app.IsBrowser) emit(Act.Fullscreen);
            }

            if ((raw & Combo) == Btn.None) viewCancelled = false;
        }

        void Repeat(Btn button, Act act, int every, Btn down, Btn pressed, long now, ref long next)
        {
            if ((down & button) == 0) return;
            if ((pressed & button) == 0 && now < next) return;
            emit(act);
            // Mantém o ritmo, mas sem disparar uma rajada depois de um atraso.
            next = (pressed & button) == 0 && now - next < every ? next + every : now + every;
        }
    }
}

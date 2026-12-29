using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>Ícone perto do relógio, seu menu e o início automático.</summary>
    class Tray : ApplicationContext
    {
        readonly Loop loop;
        readonly NotifyIcon icon = new NotifyIcon();
        readonly MenuItem pause, startup;
        readonly Icon active = Draw(Status.Active), paused = Draw(Status.Paused), noPad = Draw(Status.NoPad);
        readonly SynchronizationContext ui;

        public Tray()
        {
            ui = new WindowsFormsSynchronizationContext();
            Config cfg = Config.Load();
            Autostart.Apply(cfg.StartWithWindows);
            GameBar.Apply(cfg.SilenceGameBar);

            pause = new MenuItem("Pausar", delegate { loop.TogglePause(); });
            startup = new MenuItem("Iniciar com o Windows", delegate { ToggleStartup(); });
            ContextMenu menu = new ContextMenu(new MenuItem[] {
                pause, startup, new MenuItem("-"),
                new MenuItem("Abrir configuração", delegate { OpenConfig(); }),
                new MenuItem("Recarregar configuração", delegate { Reload(); }),
                new MenuItem("-"),
                new MenuItem("Sair", delegate { ExitThread(); })
            });
            menu.Popup += delegate
            {
                pause.Text = loop.ManuallyPaused ? "Retomar" : "Pausar";
                startup.Checked = loop.Config.StartWithWindows;
            };
            icon.ContextMenu = menu;
            Show(Status.NoPad);
            icon.Visible = true;

            loop = new Loop(cfg, delegate(Status s) { ui.Post(delegate { Show(s); }, null); });
            loop.Start();
        }

        protected override void ExitThreadCore()
        {
            loop.Stop();
            icon.Visible = false;
            icon.Dispose();
            base.ExitThreadCore();
        }

        void Show(Status status)
        {
            switch (status)
            {
                case Status.Active: icon.Icon = active; icon.Text = "Controle PC: ativo"; break;
                case Status.Paused: icon.Icon = paused; icon.Text = "Controle PC: pausado"; break;
                case Status.AutoPaused: icon.Icon = paused; icon.Text = "Controle PC: pausado pelo programa em tela cheia"; break;
                default: icon.Icon = noPad; icon.Text = "Controle PC: sem controle"; break;
            }
        }

        void ToggleStartup()
        {
            bool on = !loop.Config.StartWithWindows;
            Try(delegate { Config.SaveStartWithWindows(on); Reload(); });
        }

        void Reload()
        {
            loop.Config = Config.Load();
            Autostart.Apply(loop.Config.StartWithWindows);
            GameBar.Apply(loop.Config.SilenceGameBar);
        }

        void OpenConfig()
        {
            Try(delegate { Config.EnsureFile(); using (Process.Start(Config.FilePath)) { } });
        }

        // Só para o que o usuário pediu no menu: aqui um aviso é resposta, não interrupção.
        static void Try(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)) throw;
                MessageBox.Show("Não deu certo: " + e.Message, "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Um controle com três aparências, diferentes na forma e não só na cor.</summary>
        static Icon Draw(Status status)
        {
            Size size = SystemInformation.SmallIconSize;
            using (Bitmap bitmap = new Bitmap(size.Width, size.Height))
            using (Graphics g = Graphics.FromImage(bitmap))
            using (GraphicsPath body = new GraphicsPath())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size.Width / 16f, size.Height / 16f);
                body.AddArc(0.5f, 3, 7, 7, 180, 90);
                body.AddArc(8.5f, 3, 7, 7, 270, 90);
                body.AddArc(11, 9, 4.5f, 5, 0, 120);
                body.AddLine(10.5f, 11, 5.5f, 11);
                body.AddArc(0.5f, 9, 4.5f, 5, 60, 120);
                body.CloseFigure();

                Color color = status == Status.Active ? Color.FromArgb(46, 184, 92)
                    : status == Status.Paused ? Color.FromArgb(240, 160, 30) : Color.FromArgb(140, 140, 140);
                using (Brush fill = new SolidBrush(color))
                using (Pen line = new Pen(color, 1.6f))
                using (Pen white = new Pen(Color.White, 1.5f))
                {
                    if (status == Status.NoPad)
                    {
                        g.DrawPath(line, body);
                        g.DrawLine(line, 2, 15, 14, 1);
                    }
                    else
                    {
                        g.FillPath(fill, body);
                        if (status == Status.Paused)
                        {
                            g.DrawLine(white, 6.4f, 4.5f, 6.4f, 9.5f);
                            g.DrawLine(white, 9.6f, 4.5f, 9.6f, 9.5f);
                        }
                        else
                        {
                            g.DrawLine(white, 2.8f, 7, 6.8f, 7);
                            g.DrawLine(white, 4.8f, 5, 4.8f, 9);
                            g.FillEllipse(Brushes.White, 9.8f, 5.6f, 2.8f, 2.8f);
                        }
                    }
                }
                return Icon.FromHandle(bitmap.GetHicon());   // três ícones, vivos até o programa fechar
            }
        }
    }

    /// <summary>Entrada em HKCU\...\Run. Não precisa de administrador.</summary>
    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "ControlePC";

        public static void Apply(bool on)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                    Apply(key, on, Application.ExecutablePath);
            }
            catch (UnauthorizedAccessException) { }   // política da máquina: o programa funciona igual
            catch (IOException) { }
        }

        /// <summary>Só escreve quando muda, inclusive se o .exe mudou de pasta.</summary>
        public static void Apply(RegistryKey run, bool on, string exe)
        {
            string wanted = "\"" + exe + "\"";
            string current = run.GetValue(Name) as string;
            if (on && current != wanted) run.SetValue(Name, wanted);
            if (!on && current != null) run.DeleteValue(Name, false);
        }
    }
}

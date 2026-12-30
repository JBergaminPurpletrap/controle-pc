using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>Ícone perto do relógio e seu menu.</summary>
    class Tray : ApplicationContext
    {
        readonly Loop loop;
        readonly NotifyIcon icon = new NotifyIcon();
        readonly MenuItem pause, startup, admin;
        readonly Icon active = Draw(Status.Active), paused = Draw(Status.Paused), noPad = Draw(Status.NoPad);
        readonly SynchronizationContext ui;

        /// <summary>O que abrir depois que este programa fechar, ao trocar de modo.</summary>
        public Action Next;

        public Tray()
        {
            ui = new WindowsFormsSynchronizationContext();
            Config cfg = Config.Load();
            // Na abertura, falhar não merece uma janela: o programa funciona igual.
            Setup.Apply(Registry.CurrentUser, cfg, SetStart, GameBar.IsInstalled());

            pause = new MenuItem("Pausar", delegate { if (loop.Error == null) loop.TogglePause(); else Warn(loop.Error.ToString()); });
            MenuItem version = new MenuItem("Controle PC " + AppVersion.Number);
            version.Enabled = false;
            startup = new MenuItem("Iniciar com o Windows", delegate { ToggleStartup(); });
            admin = new MenuItem("Funcionar em janelas de administrador", delegate { ToggleAdmin(); });
            admin.Checked = Admin.Active;
            ContextMenu menu = new ContextMenu(new MenuItem[] {
                pause, startup, admin, new MenuItem("-"),
                new MenuItem("Abrir configuração", delegate { OpenConfig(); }),
                new MenuItem("Recarregar configuração", delegate { Reload(); }),
                new MenuItem("-"), version,
                new MenuItem("Remover do Windows e sair", delegate { RemoveAndExit(); }),
                new MenuItem("Sair", delegate { ExitThread(); })
            });
            menu.Popup += delegate
            {
                pause.Text = loop.Error != null ? "Mostrar o erro" : loop.ManuallyPaused ? "Retomar" : "Pausar";
                startup.Checked = StartsWithWindows;
            };
            icon.ContextMenu = menu;
            // O NotifyIcon só abre o menu com o botão direito, e o A do controle é o esquerdo.
            MethodInfo open = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            icon.MouseUp += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left && open != null) open.Invoke(icon, null); };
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
                case Status.Failed: icon.Icon = noPad; icon.Text = "Controle PC: parou por um erro. Saia e abra de novo"; break;
                default: icon.Icon = noPad; icon.Text = "Controle PC: sem controle"; break;
            }
        }

        static bool StartsWithWindows { get { return Admin.Active ? Admin.StartsAtLogon() : Autostart.IsOn(Registry.CurrentUser); } }

        static void SetStart(bool on)
        {
            if (Admin.Active) Admin.SetLogon(on);
            // No modo administrador quem abre é a tarefa; os dois juntos abririam duas vezes.
            Autostart.Apply(Registry.CurrentUser, on && !Admin.Active, Application.ExecutablePath);
        }

        void ToggleAdmin()
        {
            if (Admin.Active)
            {
                if (!Admin.DeleteTask()) { Warn("O Windows não deixou desligar o modo administrador."); return; }
                Next = Admin.OpenAsNormal;
                ExitThread();
                return;
            }
            if (MessageBox.Show("O Controle PC vai passar a funcionar também em janelas de programas abertos como administrador.\n\n" +
                "Para isso, ele se copia para Arquivos de Programas e passa a abrir com permissão de administrador. O Windows vai pedir essa permissão agora, uma vez só.\n\n" +
                "Continuar?", "Controle PC", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
            if (!Admin.RunElevated(StartsWithWindows ? Admin.On : Admin.Off)) return;   // negado, ou o erro já foi mostrado
            Next = delegate { if (!Admin.StartTask()) Warn("O modo administrador foi ligado, mas não abriu. Abra o programa de novo."); };
            ExitThread();
        }

        void ToggleStartup()
        {
            bool on = !StartsWithWindows, saved = true;
            try { Config.SaveStartWithWindows(Config.FilePath, on, Setup.RefusedOptions(Registry.CurrentUser)); }
            catch (IOException) { saved = false; }
            catch (UnauthorizedAccessException) { saved = false; }

            if (!Setup.SetStart(Registry.CurrentUser, on, saved, SetStart))
                Warn("O Windows não deixou mudar o início automático.");
            else if (on && !saved)
                Warn("Ligado, mas não foi possível gravar no config.ini. Se ele tiver iniciar_com_windows=nao, a próxima abertura desliga de novo.");
        }

        void Reload()
        {
            Config fresh = Config.Load();
            if (fresh.Unreadable)
            {
                Warn("Não foi possível ler o config.ini. Nada mudou. Feche o programa que o estiver usando e tente de novo.");
                return;
            }
            loop.Config = fresh;
            bool ok = Setup.Apply(Registry.CurrentUser, fresh, SetStart, GameBar.IsInstalled());

            string text = ok ? "" : "O Windows não deixou mudar o início automático ou o aviso da Game Bar.\n\n";
            if (fresh.Problems.Count > 0) text += "Linhas ignoradas no config.ini:\n\n" + string.Join("\n", fresh.Problems.ToArray());
            if (text != "") Warn(text.Trim());
        }

        void RemoveAndExit()
        {
            loop.Stop();
            bool removed = !Admin.Active || Admin.DeleteTask();
            if (Setup.Remove(Registry.CurrentUser) && removed)
                MessageBox.Show("Pronto. O programa não deixou nada no Windows. Para terminar, apague a pasta:\n\n" + Application.StartupPath,
                    "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else Warn("O Windows não deixou apagar tudo. O README mostra o que apagar à mão.");
            ExitThread();
        }

        void OpenConfig()
        {
            Try(delegate
            {
                if (Admin.Active) Admin.EnsureConfig();
                else Config.EnsureFile(Config.FilePath, Setup.RefusedOptions(Registry.CurrentUser));
                Admin.Open(Config.FilePath);
            });
        }

        // Só para o que o usuário pediu no menu: aqui um aviso é resposta, não interrupção.
        static void Try(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)) throw;
                Warn("Não deu certo: " + e.Message);
            }
        }

        static void Warn(string text) { MessageBox.Show(text, "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Warning); }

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
}

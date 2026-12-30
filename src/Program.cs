using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ControlePC
{
    static class Program
    {
        const string MutexName = @"Local\ControlePC";

        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
        [DllImport("kernel32.dll")] static extern int GetFileType(IntPtr handle);

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == Admin.InstallVerb) return Admin.Install(args);
            if (args.Length > 0) return RunInConsole(args);
            if (!AlreadyOpen() && Admin.StartInstead()) return 0;

            bool first;
            Action next = null;   // abrir de novo em outro modo, só depois de liberar o mutex
            using (TakeMutex(out first))
            {
                if (first)
                {
                    Tray tray = new Tray();
                    Application.Run(tray);
                    next = tray.Next;
                }
                else MessageBox.Show("O Controle PC já está aberto. Procure o ícone de controle perto do relógio; ele pode estar nos ícones ocultos.",
                    "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            if (next != null) next();
            return 0;
        }

        static Mutex TakeMutex(out bool first)
        {
            try { return new Mutex(true, MutexName, out first); }
            catch (UnauthorizedAccessException) { first = false; }          // aberto como administrador
            catch (WaitHandleCannotBeOpenedException) { first = true; }   // outro programa usa o nome para outra coisa
            return null;
        }

        static bool AlreadyOpen()
        {
            try
            {
                Mutex mutex;
                if (!Mutex.TryOpenExisting(MutexName, out mutex)) return false;
                mutex.Dispose();
                return true;
            }
            catch (UnauthorizedAccessException) { return true; }
        }

        /// <summary>É um programa de janela: sem saída redirecionada, precisa criar o próprio terminal.</summary>
        static int RunInConsole(string[] args)
        {
            int type = GetFileType(GetStdHandle(-11));
            bool redirected = type == 1 || type == 3;   // arquivo ou pipe
            if (redirected)
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
            else
            {
                AllocConsole();
                Console.OutputEncoding = new UTF8Encoding(false);
                Console.Title = "Controle PC";
            }

            string mode = args[0].ToLowerInvariant();
            int seconds = 0, result;
            if (mode == "--simular" && args.Length == 1) result = Simulate.Run(Console.Out);
            else if (mode == "--diagnostico" && (args.Length == 1 || args.Length == 2 && int.TryParse(args[1], out seconds) && seconds > 0))
            {
                Diagnose(redirected, seconds);
                return 0;
            }
            else result = Help(mode);
            if (!redirected) { Console.WriteLine("Aperte uma tecla para fechar."); Console.ReadKey(true); }
            return result;
        }

        static int Help(string mode)
        {
            Console.WriteLine("Controle PC " + AppVersion.Number);
            Console.WriteLine();
            Console.WriteLine("  ControlePC.exe                          abre o programa, perto do relógio");
            Console.WriteLine("  ControlePC.exe --diagnostico            mostra o que o controle envia, sem mexer no mouse");
            Console.WriteLine("  ControlePC.exe --diagnostico 30         o mesmo, por 30 segundos");
            Console.WriteLine("  ControlePC.exe --simular                confere as regras dos botões, sem enviar nada");
            return mode == "--ajuda" || mode == "--help" || mode == "-h" || mode == "/?" ? 0 : 2;
        }

        /// <summary>Mostra o que o controle envia, sem mexer no mouse.</summary>
        static void Diagnose(bool redirected, int seconds)
        {
            Console.WriteLine("Controle PC " + AppVersion.Number + ". Mexa no controle. Nada é enviado ao Windows. Feche esta janela para sair.");
            if (AlreadyOpen()) Console.WriteLine("Atenção: o Controle PC também está aberto perto do relógio, e ele continua mexendo no mouse.");
            Gamepad gamepad = new Gamepad();
            ActiveApp activeApp = new ActiveApp();
            Config cfg = Config.Load();
            if (cfg.Unreadable) Console.WriteLine("Não foi possível ler o config.ini. Usando os valores padrão.");
            foreach (string problem in cfg.Problems) Console.WriteLine("config.ini, ignorado. " + problem);

            Stopwatch clock = Stopwatch.StartNew();
            string last = null;
            while (seconds == 0 || clock.Elapsed.TotalSeconds < seconds)
            {
                PadState p;
                bool connected = gamepad.Read(clock.ElapsedMilliseconds, out p);
                AppInfo app = activeApp.Get(cfg);
                string text = !connected ? "Sem controle XInput (padrão Xbox)" : string.Format(
                    "Controle {0} | esq {1,5:0.00} {2,5:0.00} | dir {3,5:0.00} {4,5:0.00} | {5}",
                    gamepad.Connected, p.LX, p.LY, p.RX, p.RY, p.Pressed == Btn.None ? "nenhum botão" : p.Pressed.ToString());
                text += " | " + (app.Process ?? "?") + (app.IsBrowser ? " (navegador)" : "") + (app.Fullscreen ? " (tela cheia)" : "");
                if (text != last)
                {
                    if (redirected) Console.WriteLine(text);
                    else
                    {
                        // Lida uma vez por linha: a janela pode ser redimensionada no meio.
                        int width = Math.Max(1, Console.WindowWidth - 1);
                        Console.Write("\r" + text.PadRight(width).Substring(0, width));
                    }
                    last = text;
                }
                Thread.Sleep(connected ? 33 : 500);
            }
        }
    }
}

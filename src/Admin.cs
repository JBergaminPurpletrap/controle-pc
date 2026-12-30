using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>
    /// Modo administrador, opcional. O Windows ignora cliques de um programa comum em janelas de administrador,
    /// então uma tarefa do Agendador abre o programa já com essa permissão, sem perguntar a cada vez.
    /// O .exe fica em Arquivos de Programas: se estivesse em uma pasta comum, qualquer programa poderia
    /// trocá-lo e virar administrador também.
    /// </summary>
    static class Admin
    {
        public const string InstallVerb = "--instalar-admin", On = "ligado", Off = "desligado", Update = "atualizar";
        const string TaskName = "ControlePC", LogonTag = "<LogonTrigger>";

        static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Controle PC");
        static readonly string Exe = Path.Combine(Folder, "ControlePC.exe");

        /// <summary>Este processo tem permissão de administrador.</summary>
        public static readonly bool Elevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        /// <summary>Este processo é a cópia protegida, aberta pela tarefa.</summary>
        public static readonly bool Active = Elevated && RunningFrom(Exe);

        static bool RunningFrom(string path) { return string.Equals(Application.ExecutablePath, path, StringComparison.OrdinalIgnoreCase); }

        // ---- Do lado do programa comum

        /// <summary>Com o modo ligado, abre a cópia protegida no lugar desta. False = seguir como programa comum.</summary>
        public static bool StartInstead()
        {
            if (Elevated || !File.Exists(Exe) || !TaskExists()) return false;
            if (IsNewer(AppVersion.Number, FileVersionInfo.GetVersionInfo(Exe).FileVersion) &&
                MessageBox.Show("Esta versão é mais nova que a instalada no modo administrador. Atualizar? O Windows vai pedir permissão.",
                    "Controle PC", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                RunElevated(Update);
            return StartTask();
        }

        public static bool IsNewer(string mine, string installed)
        {
            Version a, b;
            if (!Version.TryParse(mine, out a) || !Version.TryParse(installed, out b)) return false;
            return new Version(a.Major, a.Minor, Math.Max(0, a.Build)) > new Version(b.Major, b.Minor, Math.Max(0, b.Build));
        }

        /// <summary>Abre este mesmo .exe com permissão, só para instalar. False se o usuário negar ou algo falhar.</summary>
        public static bool RunElevated(string logon)
        {
            ProcessStartInfo info = new ProcessStartInfo(Application.ExecutablePath, InstallVerb + " " + UserSid + " " + logon);
            info.UseShellExecute = true;
            info.Verb = "runas";
            try
            {
                using (Process p = Process.Start(info)) { p.WaitForExit(); return p.ExitCode == 0; }
            }
            catch (Win32Exception) { return false; }   // o usuário negou
        }

        public static bool StartTask() { return Tasks("/run /tn " + TaskName) == 0; }

        // ---- Do lado do programa com permissão

        /// <summary>Instala ou atualiza: copia, protege e cria a tarefa.</summary>
        public static int Install(string[] args)
        {
            try
            {
                if (args.Length != 3 || !Elevated) return 2;
                // Quem deu a senha pode ser outra conta; a tarefa abriria na sessão errada.
                if (args[1] != UserSid) throw new InvalidOperationException("Este modo só funciona se a sua própria conta for de administrador.");

                bool update = args[2] == Update;
                bool logon = update ? StartsAtLogon() : args[2] == On;
                Directory.CreateDirectory(Folder);
                if (!RunningFrom(Exe))
                {
                    if (update) Tasks("/end /tn " + TaskName);
                    CopyExe();
                    string config = Path.Combine(Folder, "config.ini");
                    if (!update && File.Exists(Config.FilePath)) File.Copy(Config.FilePath, config, true);
                }
                EnsureConfig();
                if (!CreateTask(logon)) throw new InvalidOperationException("O Agendador de Tarefas recusou a tarefa.");
                return 0;
            }
            catch (Exception e)
            {
                MessageBox.Show("Não foi possível ligar o modo administrador. " + e.Message, "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        static void CopyExe()
        {
            for (int tries = 0; ; tries++)
            {
                try { File.Copy(Application.ExecutablePath, Exe, true); return; }
                catch (IOException) { if (tries == 20) throw; }   // a cópia antiga ainda está fechando
                catch (UnauthorizedAccessException) { if (tries == 20) throw; }
                Thread.Sleep(250);
            }
        }

        /// <summary>
        /// Cria o config.ini protegido, se faltar. O usuário pode escrever nele sem ser administrador,
        /// mas não apagar: trocá-lo por um atalho levaria o programa a gravar em outro arquivo.
        /// </summary>
        public static void EnsureConfig()
        {
            string path = Path.Combine(Folder, "config.ini");
            Config.EnsureFile(path, Setup.RefusedOptions(Registry.CurrentUser));
            FileSecurity security = File.GetAccessControl(path, AccessControlSections.Access);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User, FileSystemRights.Read | FileSystemRights.Write, AccessControlType.Allow));
            File.SetAccessControl(path, security);
        }

        public static bool StartsAtLogon()
        {
            string xml;
            return Tasks("/query /xml /tn " + TaskName, out xml) == 0 && xml.Contains(LogonTag);
        }

        /// <summary>No modo administrador, o início com o Windows é da tarefa, e não da chave Run.</summary>
        public static void SetLogon(bool on)
        {
            if (on != StartsAtLogon() && !CreateTask(on)) throw new UnauthorizedAccessException();
        }

        public static bool DeleteTask() { return Tasks("/delete /f /tn " + TaskName) == 0; }

        /// <summary>Abre pelo Explorer, que não tem permissão de administrador, para ela não passar adiante.</summary>
        public static void Open(string path)
        {
            ProcessStartInfo info = Elevated
                ? new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + path + "\"")
                : new ProcessStartInfo(path);
            info.UseShellExecute = !Elevated;
            using (Process.Start(info)) { }
        }

        public static void OpenAsNormal() { Open(Application.ExecutablePath); }

        static bool CreateTask(bool logon)
        {
            // Dentro da pasta protegida: em uma comum, outro programa poderia trocar o arquivo antes de ele ser lido.
            string file = Path.Combine(Folder, "tarefa.xml");
            File.WriteAllText(file, TaskXml(Exe, UserSid, logon), Encoding.Unicode);
            try { return Tasks("/create /f /tn " + TaskName + " /xml \"" + file + "\"") == 0; }
            finally { File.Delete(file); }
        }

        public static string TaskXml(string exe, string sid, bool logon)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                "  <RegistrationInfo><Description>Abre o Controle PC com permissão para funcionar em janelas de administrador.</Description></RegistrationInfo>\r\n" +
                "  <Triggers>" + (logon ? LogonTag + "<UserId>" + sid + "</UserId></LogonTrigger>" : "") + "</Triggers>\r\n" +
                "  <Principals><Principal id=\"Author\"><UserId>" + sid + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n" +
                // Sem estes, a tarefa pararia na bateria ou depois de 3 dias, e rodaria com prioridade baixa.
                "  <Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>\r\n" +
                "  <Actions Context=\"Author\"><Exec><Command>\"" + System.Security.SecurityElement.Escape(exe) + "\"</Command></Exec></Actions>\r\n" +
                "</Task>\r\n";
        }

        static string UserSid { get { return WindowsIdentity.GetCurrent().User.Value; } }
        static bool TaskExists() { return Tasks("/query /tn " + TaskName) == 0; }
        static int Tasks(string args) { string ignored; return Tasks(args, out ignored); }

        static int Tasks(string args, out string output)
        {
            ProcessStartInfo info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), args);
            info.UseShellExecute = false; info.CreateNoWindow = true;
            info.RedirectStandardOutput = info.RedirectStandardError = true;
            using (Process p = Process.Start(info))
            {
                p.ErrorDataReceived += delegate { };
                p.BeginErrorReadLine();
                output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }
    }
}

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace ControlePC
{
    /// <summary>Arquivo e registro de verdade, mas em uma pasta e em um registro só do teste.</summary>
    static partial class Simulate
    {
        // Abre um arquivo como se fosse um HKCU, sem administrador e sem aparecer para outros programas.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegLoadAppKeyW(string file, out SafeRegistryHandle key, int access, int options, int reserved);

        const string Exe = @"C:\a b\ControlePC.exe", RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run", LinkPath = @"Software\Classes\ms-gamebar";

        static void SetupRules()
        {
            // Ao lado do programa, como o config.ini: a pasta temporária vem de uma variável que outro programa pode trocar.
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ControlePC-teste-" + Guid.NewGuid().ToString("N")), problem = "";
            try { Directory.CreateDirectory(folder); }
            catch (IOException e) { problem = e.Message; }
            catch (UnauthorizedAccessException e) { problem = e.Message; }
            Section("Pasta do teste");
            Check("Cria uma pasta ao lado do programa", "", problem);
            if (problem != "") return;
            try
            {
                ConfigFile(Path.Combine(folder, "config.ini"));
                SafeRegistryHandle handle;
                int error = RegLoadAppKeyW(Path.Combine(folder, "registro"), out handle, 0xF003F, 0, 0);
                Section("Registro, em uma cópia privada");
                Check("Abre o registro de teste", 0, error);
                if (error != 0) return;
                using (RegistryKey user = RegistryKey.FromHandle(handle))
                {
                    StartChoice(user);
                    GameBarLink(user);
                }
                OldAdminTask();
            }
            finally
            {
                try { Directory.Delete(folder, true); }
                catch (IOException) { }   // o Windows ainda pode estar fechando o registro de teste
                catch (UnauthorizedAccessException) { }
            }
        }

        static void ConfigFile(string path)
        {
            Section("Arquivo config.ini");
            string[] none = { }, start = { Setup.StartOption };
            Check("Sem arquivo: vale o padrão", "Default False", Config.Load(path).StartWithWindows + " " + Config.Load(path).Unreadable);
            Config.EnsureFile(path, start);
            Check("Recriar o arquivo respeita o que foi recusado", "No Yes", Config.Load(path).StartWithWindows + " " + Config.Load(path).SilenceGameBar);
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Check("Aberto por outro programa: não adivinha", "Unknown Unknown True",
                    Config.Load(path).StartWithWindows + " " + Config.Load(path).SilenceGameBar + " " + Config.Load(path).Unreadable);

            foreach (Encoding encoding in new Encoding[] { Encoding.GetEncoding(1252), Encoding.Unicode, new UTF8Encoding(true), new UTF8Encoding(false) })
            {
                File.WriteAllText(path, "iniciar_com_windows=não\r\nx_no_navegador=espaço\r\n", encoding);
                Config c = Config.Load(path);
                Check("não e espaço em " + encoding.WebName + (encoding.GetPreamble().Length > 0 ? " com BOM" : ""), "No True 0", c.StartWithWindows + " " + c.SpaceInBrowser + " " + c.Problems.Count);
            }

            File.Delete(path); Config.SaveStartWithWindows(path, false, none);
            Check("Desligar sem arquivo cria um completo", "No 0 True", Config.Load(path).StartWithWindows + " " + Config.Load(path).Problems.Count + " " + File.ReadAllText(path).Contains("zona_morta"));
            Config.SaveStartWithWindows(path, true, none);
            Check("Desligar e ligar devolve o arquivo original", true, File.ReadAllText(path) == Config.Model);
        }

        static Config Say(Choice start, Choice gameBar)
        {
            Config c = new Config();
            c.StartWithWindows = start; c.SilenceGameBar = gameBar;
            return c;
        }

        static void StartChoice(RegistryKey user)
        {
            Func<Choice, string> open = delegate(Choice c)
            {
                bool ok = Setup.Apply(user, Say(c, Choice.No), Exe, true);
                using (RegistryKey run = user.OpenSubKey(RunPath)) return (run == null ? null : run.GetValue("ControlePC")) + (ok ? "" : " recusado");
            };
            string on = "\"" + Exe + "\"";
            Check("config.ini ilegível na primeira vez: não liga sem saber", "", open(Choice.Unknown));
            Check("Primeira vez: inicia com o Windows, com aspas no caminho", on, open(Choice.Default));
            Check("config.ini ilegível: fica como estava", on, open(Choice.Unknown));
            Check("config.ini diz não: desliga", "", open(Choice.No));
            Check("... config.ini ilegível: continua desligado", "", open(Choice.Unknown));
            Check("... config.ini sumiu: continua desligado", "", open(Choice.Default));
            Check("... config.ini volta a dizer sim: liga", on, open(Choice.Yes));
            Check("... e a recusa é esquecida", on, open(Choice.Default));

            Setup.SetStart(user, false, false, Exe);
            Check("Desligar pelo menu sem conseguir gravar o config.ini vale contra o sim dele", "", open(Choice.Yes));
            Setup.SetStart(user, true, true, Exe);
            Check("... até ligar pelo menu", on, open(Choice.Yes));
            Setup.SetStart(user, false, true, Exe);
            Check("Desligar pelo menu", false, Autostart.IsOn(user));
            Check("... é lembrado se o config.ini sumir", "", open(Choice.Default));

            using (RegistryKey run = user.CreateSubKey(RunPath)) run.SetValue("Outro", "x");
            Setup.SetStart(user, true, true, Exe); Autostart.Apply(user, true, @"D:\ControlePC.exe");
            using (RegistryKey run = user.OpenSubKey(RunPath)) Check("Mudar de pasta atualiza o caminho", "\"D:\\ControlePC.exe\"", run.GetValue("ControlePC"));
            open(Choice.No);
            using (RegistryKey run = user.OpenSubKey(RunPath)) Check("Desligar preserva os outros programas", "Outro", string.Join(" ", run.GetValueNames()));

            open(Choice.Yes); Setup.Apply(user, Say(Choice.Yes, Choice.Yes), Exe, false);
            Check("Remover apaga tudo o que foi gravado", true, Setup.Remove(user));
            using (RegistryKey own = user.OpenSubKey(@"Software\ControlePC")) Check("... inclusive as recusas", true, own == null);
            Check("... o link da Game Bar e o início automático", "sem link False", LinkText(user) + " " + Autostart.IsOn(user));
            Check("Remover de novo não falha", true, Setup.Remove(user));
            Setup.SetStart(user, false, true, Exe); Setup.SetStart(user, true, true, Exe);
            using (RegistryKey own = user.OpenSubKey(@"Software\ControlePC")) Check("Sem nenhuma recusa, a chave própria não fica para trás", true, own == null);
        }

        static void OldAdminTask()
        {
            Section("Modo administrador da versão 1.1.0");
            Check("Reconhece a tarefa que ele criou", true, OldAdminMode.IsOurs("<Exec><Command>\"C:\\Program Files\\Controle PC\\ControlePC.exe\"</Command></Exec>"));
            Check("Não mexe em uma tarefa de outro programa com o mesmo nome", false, OldAdminMode.IsOurs("<Exec><Command>C:\\Outro\\ControlePC.exe</Command></Exec>"));
            Check("Sem tarefa, não faz nada", false, OldAdminMode.IsOurs(""));
        }

        static string LinkText(RegistryKey user)
        {
            using (RegistryKey link = user.OpenSubKey(LinkPath))
            {
                if (link == null) return "sem link";
                string[] names = link.GetValueNames(); Array.Sort(names);
                using (RegistryKey command = link.OpenSubKey(@"shell\open\command"))
                    return (string.Join(" ", names) + " " + (command == null ? "" : Path.GetFileName(command.GetValue("") as string))).Trim();
            }
        }

        static void GameBarLink(RegistryKey user)
        {
            const string ours = "NoOpenWith URL Protocol systray.exe";
            GameBar.Apply(user, true, true); Check("Game Bar instalada: não mexe", "sem link", LinkText(user));
            GameBar.Apply(user, false, false); Check("silenciar_gamebar=nao: não mexe", "sem link", LinkText(user));
            GameBar.Apply(user, true, false); Check("Sem a Game Bar: silencia", ours, LinkText(user));
            GameBar.Apply(user, true, false); Check("... e repetir não muda", ours, LinkText(user));
            GameBar.Apply(user, true, true); Check("Game Bar instalada depois: não deixa resto", "sem link", LinkText(user));
            GameBar.Apply(user, true, false); GameBar.Apply(user, false, false); Check("Opção desligada depois: não deixa resto", "sem link", LinkText(user));

            GameBar.Apply(user, true, false);
            using (RegistryKey other = user.CreateSubKey(LinkPath + @"\shell\editar")) other.SetValue("", "de outro programa");
            GameBar.Apply(user, false, false);
            using (RegistryKey other = user.OpenSubKey(LinkPath + @"\shell\editar")) Check("Preserva o que outro programa pôs ao lado", "URL Protocol", LinkText(user) + (other == null ? " apagou" : ""));
            user.DeleteSubKeyTree(LinkPath);

            GameBar.Apply(user, true, false);
            using (RegistryKey other = user.CreateSubKey(LinkPath + @"\DefaultIcon")) { }
            GameBar.Apply(user, false, false); Check("... inclusive só uma chave ao lado", "URL Protocol", LinkText(user));
            user.DeleteSubKeyTree(LinkPath);

            using (RegistryKey command = user.CreateSubKey(LinkPath + @"\shell\open\command")) command.SetValue("", @"C:\outro.exe");
            GameBar.Apply(user, true, false); GameBar.Apply(user, false, false); GameBar.Apply(user, true, true);
            Check("Comando de outro programa fica intacto", "outro.exe", LinkText(user));
            Check("... também ao remover", "outro.exe", (Setup.Remove(user) ? "" : "falhou ") + LinkText(user));
        }
    }
}

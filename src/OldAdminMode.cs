using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ControlePC
{
    /// <summary>
    /// A versão 1.1.0 tinha um modo administrador, retirado por segurança. Onde ele ficou ligado, uma tarefa do
    /// Agendador continuaria abrindo a cópia antiga com permissão. Aqui o programa oferece apagar essa tarefa.
    /// </summary>
    static class OldAdminMode
    {
        const string TaskName = "ControlePC", OldCopy = @"\Controle PC\ControlePC.exe";
        static readonly string Schtasks = Path.Combine(Environment.SystemDirectory, "schtasks.exe");

        /// <summary>Pergunta só se o modo estiver ligado. True se o usuário aceitou e ele foi desligado.</summary>
        public static bool OfferToTurnOff()
        {
            if (!IsOn()) return false;
            if (MessageBox.Show("O modo administrador da versão 1.1.0 ainda está ligado neste PC. Ele foi retirado por segurança: " +
                "um programa malicioso que já esteja no PC poderia usá-lo para ganhar permissão de administrador.\n\n" +
                "Desligar agora? O Windows vai pedir permissão.", "Controle PC", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;

            DeleteTask();
            if (!IsOn()) return true;
            MessageBox.Show("O modo administrador continua ligado, porque a permissão não foi dada ou o Windows recusou. " +
                "O programa pergunta de novo na próxima vez que abrir.", "Controle PC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        public static bool IsOn()
        {
            // O arquivo é barato de conferir; o Agendador só é consultado em quem usou o modo.
            if (!File.Exists(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + OldCopy)) return false;
            ProcessStartInfo info = new ProcessStartInfo(Schtasks, "/query /xml /tn " + TaskName);
            info.UseShellExecute = false; info.CreateNoWindow = true;
            info.RedirectStandardOutput = info.RedirectStandardError = true;
            try
            {
                using (Process p = Process.Start(info))
                {
                    p.ErrorDataReceived += delegate { };
                    p.BeginErrorReadLine();
                    return IsOurs(p.StandardOutput.ReadToEnd());
                }
            }
            catch (Win32Exception) { return false; }   // não pode impedir o programa de abrir
        }

        /// <summary>A tarefa abre a cópia da 1.1.0, e não outro programa com o mesmo nome.</summary>
        public static bool IsOurs(string taskXml)
        {
            return taskXml.IndexOf(OldCopy, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Quem apaga é o programa do próprio Windows, e só ele recebe a permissão.
        static void DeleteTask()
        {
            ProcessStartInfo info = new ProcessStartInfo(Schtasks, "/delete /f /tn " + TaskName);
            info.UseShellExecute = true; info.Verb = "runas"; info.WindowStyle = ProcessWindowStyle.Hidden;
            try { using (Process p = Process.Start(info)) p.WaitForExit(); }
            catch (Win32Exception) { }   // o usuário negou
        }
    }
}

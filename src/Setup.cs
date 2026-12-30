using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>
    /// Tudo o que o programa grava no Windows, só no usuário atual e sem administrador. Recebe a raiz
    /// do registro (HKCU), para os testes usarem uma cópia privada. Devolve false se o Windows recusar.
    /// </summary>
    static class Setup
    {
        public const string StartOption = "iniciar_com_windows", GameBarOption = "silenciar_gamebar";

        // O "não" também fica aqui, porque o config.ini pode sumir, mudar de pasta ou não aceitar gravação.
        const string Refusals = @"Software\ControlePC", Refused = "nao", RefusedAlways = "nao, mesmo com sim no config.ini";
        static readonly string[] Options = { StartOption, GameBarOption };

        /// <param name="setStart">Liga ou desliga o início com o Windows: chave Run ou tarefa do Agendador.</param>
        public static bool Apply(RegistryKey user, Config cfg, Action<bool> setStart, bool gameBarInstalled)
        {
            bool? start = Resolve(user, StartOption, cfg.StartWithWindows);
            bool? silence = Resolve(user, GameBarOption, cfg.SilenceGameBar);
            bool startOk = start == null || Try(delegate { setStart(start.Value); });
            bool gameBarOk = silence == null || Try(delegate { GameBar.Apply(user, silence.Value, gameBarInstalled); });
            return startOk && gameBarOk;
        }

        /// <summary>Escolha feita no menu do ícone. saved = o config.ini aceitou a mudança.</summary>
        public static bool SetStart(RegistryKey user, bool on, bool saved, Action<bool> setStart)
        {
            return Try(delegate
            {
                Save(user, StartOption, on ? null : saved ? Refused : RefusedAlways);
                setStart(on);
            });
        }

        /// <summary>Apaga tudo o que o programa gravou no registro.</summary>
        public static bool Remove(RegistryKey user)
        {
            bool start = Try(delegate { Autostart.Apply(user, false, null); });
            bool gameBar = Try(delegate { GameBar.Apply(user, false, false); });
            bool refusals = Try(delegate { user.DeleteSubKeyTree(Refusals, false); });
            return start && gameBar && refusals;
        }

        /// <summary>Nomes das opções que o usuário recusou.</summary>
        public static List<string> RefusedOptions(RegistryKey user)
        {
            List<string> refused = new List<string>();
            foreach (string option in Options) if (Saved(user, option) != null) refused.Add(option);
            return refused;
        }

        /// <summary>Junta o config.ini com a recusa guardada. null = não dá para saber, então não mexer.</summary>
        static bool? Resolve(RegistryKey user, string option, Choice choice)
        {
            string saved = Saved(user, option);
            if (choice == Choice.No)
            {
                if (saved != Refused) Try(delegate { Save(user, option, Refused); });
                return false;
            }
            if (saved == RefusedAlways) return false;
            if (choice == Choice.Yes)
            {
                if (saved != null) Try(delegate { Save(user, option, null); });
                return true;
            }
            if (saved != null) return false;
            return choice == Choice.Default ? true : (bool?)null;
        }

        static string Saved(RegistryKey user, string option)
        {
            string saved = null;
            Try(delegate
            {
                using (RegistryKey key = user.OpenSubKey(Refusals))
                    if (key != null) saved = key.GetValue(option) as string;
            });
            return saved;
        }

        static void Save(RegistryKey user, string option, string value)
        {
            if (value != null)
            {
                using (RegistryKey key = user.CreateSubKey(Refusals)) key.SetValue(option, value);
                return;
            }
            bool empty;
            using (RegistryKey key = user.OpenSubKey(Refusals, true))
            {
                if (key == null) return;
                key.DeleteValue(option, false);
                empty = key.ValueCount == 0 && key.SubKeyCount == 0;
            }
            if (empty) user.DeleteSubKey(Refusals, false);
        }

        static bool Try(Action action)
        {
            try { action(); return true; }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
            catch (IOException) { return false; }
        }
    }

    /// <summary>Entrada em HKCU\...\Run.</summary>
    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "ControlePC";

        public static bool IsOn(RegistryKey user)
        {
            using (RegistryKey run = user.OpenSubKey(RunKey)) return run != null && run.GetValue(Name) != null;
        }

        /// <summary>Só escreve quando muda, inclusive se o .exe mudou de pasta.</summary>
        public static void Apply(RegistryKey user, bool on, string exe)
        {
            if (!on && !IsOn(user)) return;
            using (RegistryKey run = user.CreateSubKey(RunKey))
            {
                string wanted = "\"" + exe + "\"";
                if (!on) run.DeleteValue(Name, false);
                else if (run.GetValue(Name) as string != wanted) run.SetValue(Name, wanted);
            }
        }
    }
}

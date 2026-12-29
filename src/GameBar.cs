using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>
    /// O botão do meio do controle abre o link ms-gamebar. Sem a Xbox Game Bar instalada, o Windows
    /// mostra "Obter um aplicativo para abrir este link". Aqui o link passa a abrir o systray.exe,
    /// do próprio Windows, que abre e fecha sem mostrar nada.
    /// </summary>
    static class GameBar
    {
        const string Link = @"Software\Classes\ms-gamebar";
        const string Packages = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        public static readonly string Silent = Path.Combine(Environment.SystemDirectory, "systray.exe");

        /// <summary>Com a Game Bar instalada ou a opção desligada, desfaz. Nunca mexe no comando de outro programa.</summary>
        public static void Apply(RegistryKey user, bool silence, bool installed)
        {
            string current = null;
            using (RegistryKey key = user.OpenSubKey(Link + @"\shell\open\command"))
                if (key != null) current = key.GetValue("") as string;
            bool ours = string.Equals(current, Silent, StringComparison.OrdinalIgnoreCase);

            if (silence && !installed && string.IsNullOrEmpty(current))
            {
                using (RegistryKey link = user.CreateSubKey(Link))
                using (RegistryKey open = link.CreateSubKey(@"shell\open\command"))
                {
                    link.SetValue("URL Protocol", "");
                    link.SetValue("NoOpenWith", "");
                    open.SetValue("", Silent);
                }
            }
            else if (ours && (!silence || installed)) Undo(user);
        }

        /// <summary>Tira só o que foi posto aqui, e cada chave só se ficar vazia.</summary>
        static void Undo(RegistryKey user)
        {
            using (RegistryKey link = user.OpenSubKey(Link, true))
            {
                link.DeleteValue("NoOpenWith", false);
                using (RegistryKey command = link.OpenSubKey(@"shell\open\command", true)) command.DeleteValue("", false);
                // "URL Protocol" sem nenhum comando não serve para nada, mas pode ser de outro programa se sobrar algo.
                foreach (string path in new string[] { @"shell\open\command", @"shell\open", "shell" })
                    if (!DeleteIfEmpty(link, path)) return;
                if (link.SubKeyCount != 0 || link.ValueCount != 1 || link.GetValue("URL Protocol") == null) return;
                link.DeleteValue("URL Protocol");
            }
            DeleteIfEmpty(user, Link);
        }

        static bool DeleteIfEmpty(RegistryKey parent, string path)
        {
            using (RegistryKey key = parent.OpenSubKey(path))
                if (key.ValueCount != 0 || key.SubKeyCount != 0) return false;
            parent.DeleteSubKey(path);
            return true;
        }

        // Na dúvida, considera instalada: não mexer é o lado seguro.
        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey packages = Registry.CurrentUser.OpenSubKey(Packages))
                {
                    if (packages == null) return true;
                    foreach (string name in packages.GetSubKeyNames())
                        if (name.StartsWith("Microsoft.XboxGamingOverlay_", StringComparison.OrdinalIgnoreCase)) return true;
                    return false;
                }
            }
            catch (UnauthorizedAccessException) { return true; }
            catch (SecurityException) { return true; }
            catch (IOException) { return true; }
        }
    }
}

using System;
using System.IO;
using Microsoft.Win32;

namespace ControlePC
{
    /// <summary>
    /// O botão do meio do controle abre o link ms-gamebar. Sem a Xbox Game Bar instalada, o Windows
    /// mostra "Obter um aplicativo para abrir este link". Aqui o link passa a abrir o systray.exe,
    /// do próprio Windows, que abre e fecha sem mostrar nada. Só no usuário atual, sem administrador.
    /// </summary>
    static class GameBar
    {
        const string Classes = @"Software\Classes", Link = "ms-gamebar", Command = @"shell\open\command";
        const string Packages = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        public static void Apply(bool silence)
        {
            try
            {
                using (RegistryKey classes = Registry.CurrentUser.CreateSubKey(Classes))
                    Apply(classes, silence, IsInstalled(), Path.Combine(Environment.SystemDirectory, "systray.exe"));
            }
            catch (UnauthorizedAccessException) { }   // política da máquina: o programa funciona igual
            catch (System.Security.SecurityException) { }
            catch (IOException) { }
        }

        /// <summary>Com a Game Bar instalada ou a opção desligada, desfaz. Nunca mexe no comando de outro programa.</summary>
        public static void Apply(RegistryKey classes, bool silence, bool installed, string command)
        {
            string current = null;
            using (RegistryKey key = classes.OpenSubKey(Link + @"\" + Command))
                if (key != null) current = key.GetValue("") as string;
            bool ours = string.Equals(current, command, StringComparison.OrdinalIgnoreCase);

            if (silence && !installed && string.IsNullOrEmpty(current))
            {
                using (RegistryKey link = classes.CreateSubKey(Link))
                using (RegistryKey open = link.CreateSubKey(Command))
                {
                    link.SetValue("URL Protocol", "");
                    link.SetValue("NoOpenWith", "");
                    open.SetValue("", command);
                }
            }
            else if (ours && (!silence || installed))
            {
                using (RegistryKey link = classes.CreateSubKey(Link))
                {
                    link.DeleteValue("NoOpenWith", false);
                    link.DeleteSubKeyTree("shell", false);
                }
            }
        }

        // Na dúvida, considera instalada: não mexer é o lado seguro.
        static bool IsInstalled()
        {
            using (RegistryKey packages = Registry.CurrentUser.OpenSubKey(Packages))
            {
                if (packages == null) return true;
                foreach (string name in packages.GetSubKeyNames())
                    if (name.StartsWith("Microsoft.XboxGamingOverlay_", StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }
    }
}

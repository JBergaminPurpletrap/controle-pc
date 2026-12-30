using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ControlePC
{
    /// <summary>
    /// Abre e fecha o teclado de toque do Windows. O osk.exe não serve: ele roda com
    /// proteção maior e ignora cliques simulados (testado, ver DECISOES.md).
    /// </summary>
    static class Keyboard
    {
        [ComImport, Guid("37c994e7-432b-4834-a2f7-dce1f13b834b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ITipInvocation { void Toggle(IntPtr window); }

        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();

        static readonly Guid TipClass = new Guid("4ce576fa-83dc-4F88-951c-9d0782b4e376");

        /// <summary>Roda fora do laço principal, para o cursor não travar enquanto o teclado abre.</summary>
        public static void Toggle()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                // Um erro nesta thread fecharia o programa. O teclado não abrir é o menor dos males.
                try { Open(); }
                catch (Exception) { }
            });
        }

        static void Open()
        {
            if (TryToggle()) return;
            // O serviço do teclado (TabTip) ainda não está no ar: iniciar e tentar de novo.
            // Caminho fixo, no disco do Windows: nenhuma configuração do PC troca o programa aberto aqui.
            string tabTip = Path.GetPathRoot(Environment.SystemDirectory) + @"Program Files\Common Files\microsoft shared\ink\TabTip.exe";
            try { using (Process.Start(new ProcessStartInfo(tabTip) { UseShellExecute = true })) { } }
            catch (Win32Exception) { return; }   // sem teclado de toque neste Windows
            for (int i = 0; i < 10; i++)
            {
                Thread.Sleep(200);
                if (TryToggle()) return;
            }
        }

        static bool TryToggle()
        {
            object tip = null;
            try
            {
                tip = Activator.CreateInstance(Type.GetTypeFromCLSID(TipClass));
                ((ITipInvocation)tip).Toggle(GetDesktopWindow());
                return true;
            }
            catch (COMException) { return false; }
            catch (InvalidCastException) { return false; }
            finally { if (tip != null) Marshal.ReleaseComObject(tip); }
        }
    }
}

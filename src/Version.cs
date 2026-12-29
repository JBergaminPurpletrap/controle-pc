using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("Controle PC")]
[assembly: AssemblyProduct("Controle PC")]
[assembly: AssemblyDescription("Controle de videogame como mouse e atalhos no Windows")]
[assembly: AssemblyVersion(ControlePC.AppVersion.Number)]

// As DLLs do Windows só vêm da System32. Sem isto, uma xinput1_4.dll falsa ao lado do .exe seria aberta.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace ControlePC
{
    static class AppVersion
    {
        /// <summary>O único lugar da versão: vale para o arquivo, o menu e o diagnóstico.</summary>
        public const string Number = "1.0.3";
    }
}

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ControlePC
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int L, T, R, B;
        public Rect(int l, int t, int r, int b) { L = l; T = t; R = r; B = b; }
    }

    struct AppInfo
    {
        public IntPtr Window;
        public string Process;     // minúsculas, sem .exe; null se o Windows não deixar ver
        public bool IsBrowser;
        public bool Fullscreen;
        public bool CanManage;     // janela que o Y pode minimizar ou fechar
    }

    /// <summary>Descobre qual programa está em primeiro plano e se ele ocupa a tela inteira.</summary>
    class ActiveApp
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
        static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

        const int GWL_STYLE = -16, WS_CAPTION = 0x00C00000;
        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, MONITOR_DEFAULTTONEAREST = 2;

        // Partes do Windows que cobrem a tela sem serem um jogo: área de trabalho
        // (Progman e WorkerW são do explorer), Alt+Tab, menu Iniciar, busca, captura e bloqueio.
        static readonly string[] Shell = {
            "explorer", "searchhost", "startmenuexperiencehost", "shellexperiencehost",
            "textinputhost", "screenclippinghost", "snippingtool", "lockapp"
        };

        // O nome só é consultado quando a janela muda.
        IntPtr lastWindow; uint lastPid; string lastName; bool lastCanManage;

        public AppInfo Get(Config cfg)
        {
            AppInfo app = new AppInfo();
            app.Window = GetForegroundWindow();
            if (app.Window == IntPtr.Zero) return app;

            uint pid;
            GetWindowThreadProcessId(app.Window, out pid);
            if (app.Window != lastWindow || pid != lastPid)
            {
                lastWindow = app.Window; lastPid = pid; lastName = ProcessName(pid);
                StringBuilder name = new StringBuilder(256);
                GetClassName(app.Window, name, name.Capacity);
                lastCanManage = IsManageable(lastName, name.ToString());
            }
            app.Process = lastName;
            app.CanManage = lastCanManage;
            app.IsBrowser = lastName != null && cfg.Browsers.Contains(lastName);
            app.Fullscreen = !IsShell(lastName) && IsFullscreen(app.Window);
            return app;
        }

        public static bool IsShell(string process)
        {
            return process != null && Array.IndexOf(Shell, process.ToLowerInvariant()) >= 0;
        }

        /// <summary>
        /// Janela que o Y pode minimizar ou fechar. Pastas abertas são do mesmo processo da área de
        /// trabalho, mas fechar a área de trabalho abriria a tela de desligar o PC.
        /// </summary>
        public static bool IsManageable(string process, string windowClass)
        {
            return windowClass == "CabinetWClass" || !IsShell(process);
        }

        /// <summary>
        /// Cobrir a tela não basta: com a barra de tarefas escondida, uma janela maximizada
        /// comum também cobre. A diferença é que ela continua com barra de título.
        /// </summary>
        public static bool CoversScreen(Rect window, Rect screen, bool maximized, bool hasCaption)
        {
            if (maximized && hasCaption) return false;
            return window.L <= screen.L && window.T <= screen.T && window.R >= screen.R && window.B >= screen.B;
        }

        static bool IsFullscreen(IntPtr window)
        {
            Rect rect;
            MonitorInfo info = new MonitorInfo();
            info.Size = Marshal.SizeOf(typeof(MonitorInfo));
            if (!GetWindowRect(window, out rect)) return false;
            if (!GetMonitorInfo(MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST), ref info)) return false;
            bool caption = (GetWindowLong(window, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
            return CoversScreen(rect, info.Monitor, IsZoomed(window), caption);
        }

        static string ProcessName(uint pid)
        {
            IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (process == IntPtr.Zero) return null;
            try
            {
                StringBuilder path = new StringBuilder(1024);
                int size = path.Capacity;
                if (!QueryFullProcessImageName(process, 0, path, ref size)) return null;
                return Path.GetFileNameWithoutExtension(path.ToString()).ToLowerInvariant();
            }
            finally { CloseHandle(process); }
        }
    }
}

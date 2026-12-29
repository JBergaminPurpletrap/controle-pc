using System;
using System.Runtime.InteropServices;

namespace ControlePC
{
    enum Act
    {
        LeftDown, LeftUp, MouseBack, Escape, Minimize, CloseWindow, PlayPause, Space,
        Fullscreen, ToggleKeyboard, ScrollUp, ScrollDown, PrevTab, NextTab, VolumeDown, VolumeUp
    }

    /// <summary>Envia mouse e teclado ao Windows com SendInput.</summary>
    static class Actions
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MouseInput { public int X, Y; public int Data; public uint Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)]
        struct KeyInput { public ushort Key, Scan; public uint Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion { [FieldOffset(0)] public MouseInput Mouse; [FieldOffset(0)] public KeyInput Key; }
        [StructLayout(LayoutKind.Sequential)]
        struct Input { public uint Type; public InputUnion Data; }
        [StructLayout(LayoutKind.Sequential)]
        struct Point { public int X, Y; }

        [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, uint which);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window, int command);
        [DllImport("user32.dll", EntryPoint = "PostMessageW")] static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")] static extern uint MapVirtualKey(uint code, uint type);

        const uint MOVE = 0x1, LEFTDOWN = 0x2, LEFTUP = 0x4, XDOWN = 0x80, XUP = 0x100, WHEEL = 0x800, VIRTUALDESK = 0x4000, ABSOLUTE = 0x8000;
        const uint WM_CLOSE = 0x10, GW_OWNER = 4;
        const int SW_MINIMIZE = 6;
        const int SCREENS_LEFT = 76, SCREENS_TOP = 77, SCREENS_WIDTH = 78, SCREENS_HEIGHT = 79;   // todos os monitores juntos
        const uint KEY_EXTENDED = 0x1, KEY_UP = 0x2;
        const ushort CTRL = 0x11, SHIFT = 0x10, TAB = 0x09, ESC = 0x1B, SPACE = 0x20, VOLUME_DOWN = 0xAE, VOLUME_UP = 0xAF, PLAY_PAUSE = 0xB3;
        static readonly int InputSize = Marshal.SizeOf(typeof(Input));

        /// <param name="window">Janela já conferida pelas regras. Só minimizar e fechar usam.</param>
        public static void Send(Act act, IntPtr window)
        {
            switch (act)
            {
                case Act.LeftDown: Mouse(LEFTDOWN, 0); break;
                case Act.LeftUp: Mouse(LEFTUP, 0); break;
                case Act.MouseBack: Mouse(XDOWN, 1); Mouse(XUP, 1); break;
                case Act.ScrollUp: Mouse(WHEEL, 120); break;
                case Act.ScrollDown: Mouse(WHEEL, -120); break;
                case Act.Escape: Keys(ESC); break;
                case Act.Space: Keys(SPACE); break;
                case Act.Fullscreen: Keys('F'); break;
                case Act.Minimize: MinimizeWindow(window); break;
                case Act.CloseWindow: PostMessage(window, WM_CLOSE, IntPtr.Zero, IntPtr.Zero); break;
                case Act.PrevTab: Keys(CTRL, SHIFT, TAB); break;
                case Act.NextTab: Keys(CTRL, TAB); break;
                case Act.PlayPause: Keys(PLAY_PAUSE); break;
                case Act.VolumeDown: Keys(VOLUME_DOWN); break;
                case Act.VolumeUp: Keys(VOLUME_UP); break;
                case Act.ToggleKeyboard: Keyboard.Toggle(); break;
            }
        }

        /// <summary>Com um diálogo em foco, minimiza o programa dono dele, e não só o diálogo.</summary>
        static void MinimizeWindow(IntPtr window)
        {
            IntPtr owner = GetWindow(window, GW_OWNER);
            while (owner != IntPtr.Zero && IsWindowVisible(owner))
            {
                window = owner;
                owner = GetWindow(window, GW_OWNER);
            }
            ShowWindowAsync(window, SW_MINIMIZE);
        }

        /// <summary>
        /// Usa coordenadas absolutas porque o movimento relativo passaria pela
        /// aceleração do mouse do Windows, e as velocidades do config.ini não valeriam.
        /// </summary>
        public static void Move(int dx, int dy)
        {
            Point p;
            if (!GetCursorPos(out p)) return;
            int left = GetSystemMetrics(SCREENS_LEFT), top = GetSystemMetrics(SCREENS_TOP);
            int width = GetSystemMetrics(SCREENS_WIDTH), height = GetSystemMetrics(SCREENS_HEIGHT);
            Input[] input = new Input[1];
            input[0].Data.Mouse.X = Normalize(p.X + dx - left, width);
            input[0].Data.Mouse.Y = Normalize(p.Y + dy - top, height);
            input[0].Data.Mouse.Flags = MOVE | ABSOLUTE | VIRTUALDESK;
            SendInput(1, input, InputSize);
        }

        // Arredonda para cima: o Windows trunca na volta, e assim cai no pixel exato.
        static int Normalize(int pixel, int size)
        {
            pixel = Math.Max(0, Math.Min(size - 1, pixel));
            return (int)(((long)pixel * 65536 + size - 1) / size);
        }

        static void Mouse(uint flags, int data)
        {
            Input[] input = new Input[1];
            input[0].Data.Mouse.Flags = flags;
            input[0].Data.Mouse.Data = data;
            SendInput(1, input, InputSize);
        }

        /// <summary>Aperta na ordem e solta na inversa, em um envio só: nada se intromete e nenhuma tecla fica presa.</summary>
        static void Keys(params ushort[] keys)
        {
            int n = keys.Length;
            Input[] input = new Input[n * 2];
            for (int i = 0; i < n; i++)
            {
                input[i] = Key(keys[i], 0);
                input[2 * n - 1 - i] = Key(keys[i], KEY_UP);
            }
            SendInput((uint)input.Length, input, InputSize);
        }

        static Input Key(ushort key, uint flags)
        {
            Input input = new Input();
            input.Type = 1;
            input.Data.Key.Key = key;
            input.Data.Key.Scan = (ushort)MapVirtualKey(key, 0);
            input.Data.Key.Flags = flags | (key >= VOLUME_DOWN && key <= PLAY_PAUSE ? KEY_EXTENDED : 0);
            return input;
        }
    }
}

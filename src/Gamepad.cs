using System;
using System.Runtime.InteropServices;

namespace ControlePC
{
    [Flags]
    enum Btn
    {
        None = 0, Up = 0x1, Down = 0x2, Left = 0x4, Right = 0x8,
        Menu = 0x10, View = 0x20, L3 = 0x40, R3 = 0x80, LB = 0x100, RB = 0x200,
        A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000,
        // O XInput não tem estes dois: são criados a partir do curso dos gatilhos.
        LT = 0x10000, RT = 0x20000
    }

    struct PadState
    {
        public Btn Down;
        public float LX, LY, RX, RY;   // -1 a 1, Y positivo para cima
    }

    /// <summary>Lê o primeiro controle XInput conectado.</summary>
    class Gamepad
    {
        const float TriggerThreshold = 0.30f;

        [StructLayout(LayoutKind.Sequential)]
        struct XInputState
        {
            public uint Packet;
            public ushort Buttons;
            public byte LT, RT;
            public short LX, LY, RX, RY;
        }

        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetState(uint index, out XInputState state);

        int slot = -1;

        public int Slot { get { return slot; } }

        public bool Read(out PadState pad)
        {
            XInputState raw;
            if (slot >= 0 && XInputGetState((uint)slot, out raw) == 0) { pad = Convert(raw); return true; }

            slot = -1;
            for (uint i = 0; i < 4; i++)
                if (XInputGetState(i, out raw) == 0) { slot = (int)i; pad = Convert(raw); return true; }

            pad = new PadState();
            return false;
        }

        static PadState Convert(XInputState raw)
        {
            PadState pad = new PadState();
            pad.Down = (Btn)raw.Buttons;
            if (raw.LT / 255f > TriggerThreshold) pad.Down |= Btn.LT;
            if (raw.RT / 255f > TriggerThreshold) pad.Down |= Btn.RT;
            pad.LX = Axis(raw.LX); pad.LY = Axis(raw.LY);
            pad.RX = Axis(raw.RX); pad.RY = Axis(raw.RY);
            return pad;
        }

        static float Axis(short v) { return Math.Max(-1f, v / 32767f); }
    }
}

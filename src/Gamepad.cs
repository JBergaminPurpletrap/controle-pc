using System;
using System.Runtime.InteropServices;

namespace ControlePC
{
    [Flags]
    enum Btn
    {
        None = 0, DPadUp = 0x1, DPadDown = 0x2, DPadLeft = 0x4, DPadRight = 0x8,
        Menu = 0x10, View = 0x20, L3 = 0x40, R3 = 0x80, LB = 0x100, RB = 0x200,
        A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000,
        // O XInput não tem estes dois: são criados a partir do curso dos gatilhos.
        LT = 0x10000, RT = 0x20000
    }

    struct PadState
    {
        public Btn Pressed;
        public float LX, LY, RX, RY;   // -1 a 1, Y positivo para cima
        public bool OneLeft;           // um controle acabou de sair e outro ficou: soltar o que estava preso
    }

    /// <summary>Lê todos os controles XInput conectados como se fossem um só.</summary>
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

        [StructLayout(LayoutKind.Sequential)]
        struct XInputVibration { public ushort Low, High; }

        [DllImport("xinput1_4.dll")]
        static extern uint XInputSetState(uint index, ref XInputVibration vibration);

        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetState(uint index, out XInputState state);

        public delegate bool SlotReader(uint slot, out PadState pad);
        public delegate void SlotMotor(uint slot, bool on);

        const int Slots = 4, SearchEvery = 2000;
        const ushort VibrationStrength = 40000;   // de 0 a 65535
        readonly SlotReader readSlot;
        readonly SlotMotor motor;
        readonly bool[] connected = new bool[Slots];
        readonly bool[] vibrating = new bool[Slots];
        long nextSearch, lastRead, vibrateUntil = -1;

        public Gamepad() : this(ReadXInput, SetMotor) { }
        public Gamepad(SlotReader readSlot, SlotMotor motor) { this.readSlot = readSlot; this.motor = motor; }

        /// <summary>Começa a vibrar e volta na hora. Quem para é o Read, quando o tempo acaba.</summary>
        public void Vibrate(int ms)
        {
            vibrateUntil = lastRead + ms;
            Motors(true);
        }

        public void StopVibration()
        {
            if (vibrateUntil < 0) return;
            vibrateUntil = -1;
            Motors(false);
        }

        void Motors(bool on)
        {
            // Para também quem caiu no meio: se voltar, não pode voltar vibrando.
            for (int i = 0; i < Slots; i++)
                if (on ? connected[i] : vibrating[i]) { vibrating[i] = on; motor((uint)i, on); }
        }

        static void SetMotor(uint slot, bool on)
        {
            XInputVibration v = new XInputVibration();
            if (on) v.Low = v.High = VibrationStrength;
            XInputSetState(slot, ref v);
        }

        /// <summary>
        /// Soma todos os conectados, porque o receptor sem fio pode continuar aparecendo parado ao lado
        /// do controle em uso. Devolve false quando não há nenhum.
        /// </summary>
        public bool Read(long now, out PadState pad)
        {
            lastRead = now;
            if (now >= vibrateUntil) StopVibration();

            // Consultar uma posição vazia é caro: só de tempos em tempos, ou quando não há nenhum.
            bool search = now >= nextSearch || Array.IndexOf(connected, true) < 0;
            if (search) nextSearch = now + SearchEvery;

            pad = new PadState();
            bool any = false, lost = false;
            for (int i = 0; i < Slots; i++)
            {
                if (!connected[i] && !search) continue;
                PadState one;
                bool ok = readSlot((uint)i, out one);
                if (connected[i] && !ok) lost = true;
                connected[i] = ok;
                if (!ok) continue;
                any = true;
                pad.Pressed |= one.Pressed;
                KeepFarthest(ref pad.LX, ref pad.LY, one.LX, one.LY);
                KeepFarthest(ref pad.RX, ref pad.RY, one.RX, one.RY);
            }
            pad.OneLeft = any && lost;
            return any;
        }

        static void KeepFarthest(ref float x, ref float y, float otherX, float otherY)
        {
            if (otherX * otherX + otherY * otherY > x * x + y * y) { x = otherX; y = otherY; }
        }

        /// <summary>Números dos controles conectados, para o diagnóstico: "1" ou "1+2".</summary>
        public string Connected
        {
            get
            {
                string text = "";
                for (int i = 0; i < Slots; i++) if (connected[i]) text += (text == "" ? "" : "+") + (i + 1);
                return text;
            }
        }

        static bool ReadXInput(uint slot, out PadState pad)
        {
            XInputState raw;
            bool ok = XInputGetState(slot, out raw) == 0;
            pad = ok ? Convert(raw) : new PadState();
            return ok;
        }

        static PadState Convert(XInputState raw)
        {
            PadState pad = new PadState();
            pad.Pressed = (Btn)raw.Buttons;
            if (raw.LT / 255f > TriggerThreshold) pad.Pressed |= Btn.LT;
            if (raw.RT / 255f > TriggerThreshold) pad.Pressed |= Btn.RT;
            pad.LX = Axis(raw.LX); pad.LY = Axis(raw.LY);
            pad.RX = Axis(raw.RX); pad.RY = Axis(raw.RY);
            return pad;
        }

        static float Axis(short v) { return Math.Max(-1f, v / 32767f); }
    }
}

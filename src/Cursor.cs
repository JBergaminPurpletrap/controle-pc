using System;

namespace ControlePC
{
    /// <summary>Transforma os analógicos em deslocamento do cursor, em pixels inteiros.</summary>
    class CursorMotion
    {
        // Um engasgo do sistema não pode virar um salto do cursor.
        const double MaxStep = 0.05;

        double restX, restY;   // fração de pixel ainda não enviada

        public void Reset() { restX = restY = 0; }

        public static bool Outside(float x, float y, double deadZone)
        {
            return Math.Sqrt(x * x + y * y) > deadZone;
        }

        public void Step(PadState pad, Config cfg, double seconds, out int dx, out int dy)
        {
            dx = dy = 0;
            float x, y; double top;
            float fastX = pad.LX, fastY = pad.LY, slowX = pad.RX, slowY = pad.RY;
            if (cfg.FastOnRight) { fastX = pad.RX; fastY = pad.RY; slowX = pad.LX; slowY = pad.LY; }

            // Os dois juntos: vale o preciso.
            if (Outside(slowX, slowY, cfg.DeadZone)) { x = slowX; y = slowY; top = cfg.SlowSpeed; }
            else if (Outside(fastX, fastY, cfg.DeadZone)) { x = fastX; y = fastY; top = cfg.FastSpeed; }
            else { Reset(); return; }

            double size = Math.Sqrt(x * x + y * y);
            double amount = Math.Min(1, (size - cfg.DeadZone) / (1 - cfg.DeadZone));
            double pixels = top * Math.Pow(amount, cfg.Curve) * Math.Min(seconds, MaxStep);

            restX += x / size * pixels;
            restY -= y / size * pixels;   // no controle, Y cresce para cima; na tela, para baixo
            dx = (int)restX; restX -= dx;
            dy = (int)restY; restY -= dy;
        }
    }
}

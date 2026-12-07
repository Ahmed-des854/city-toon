using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Explicit curve y = f(x): y = baseY + amplitude * sin(2*pi*x / wavelength + phase)
    internal class Hills
    {
        private static readonly Color FarOutline = Color.FromArgb(95, 135, 125);
        private static readonly Color NearOutline = Color.FromArgb(62, 105, 65);

        private const int Step = 4;

        public void DrawHills(int groundY, int panelWidth, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Far hills: misty atmospheric blue-green gradient
            DrawHillLayer(g, 400f, 50f, 900f, 0.6f,
                topColor: Color.FromArgb(158, 204, 184),
                bottomColor: Color.FromArgb(124, 178, 152),
                rimColor: Color.FromArgb(195, 232, 215),
                outlineColor: FarOutline,
                groundY, panelWidth);

            // Near hills: warmer sunlit meadow gradient
            DrawHillLayer(g, 470f, 40f, 600f, 2.2f,
                topColor: Color.FromArgb(124, 194, 112),
                bottomColor: Color.FromArgb(84, 156, 78),
                rimColor: Color.FromArgb(165, 224, 145),
                outlineColor: NearOutline,
                groundY, panelWidth);

            g.SmoothingMode = oldMode;
        }

        private void DrawHillLayer(Graphics g, float baseY, float amplitude, float wavelength,
                                   float phase, Color topColor, Color bottomColor,
                                   Color rimColor, Color outlineColor, int groundY, int panelWidth)
        {
            int count = panelWidth / Step + 2;
            PointF[] curve = new PointF[count];
            PointF[] rimCurve = new PointF[count];

            for (int i = 0; i < count; i++)
            {
                float x = Math.Min(i * Step, panelWidth);
                float y = F(x, baseY, amplitude, wavelength, phase);
                curve[i] = new PointF(x, y);
                rimCurve[i] = new PointF(x, y + 3f);
            }

            PointF[] shape = new PointF[count + 2];
            curve.CopyTo(shape, 0);
            shape[count] = new PointF(panelWidth, groundY);
            shape[count + 1] = new PointF(0, groundY);

            float minY = baseY - amplitude - 5f;
            using (LinearGradientBrush gradBrush = new LinearGradientBrush(
                new PointF(0, minY), new PointF(0, groundY), topColor, bottomColor))
            using (Pen rimPen = new Pen(rimColor, 3f))
            using (Pen pen = new Pen(outlineColor, 2f))
            {
                rimPen.LineJoin = LineJoin.Round;
                pen.LineJoin = LineJoin.Round;

                g.FillPolygon(gradBrush, shape);
                g.DrawLines(rimPen, rimCurve); // Sunlit crest highlight
                g.DrawLines(pen, curve);
            }
        }

        private float F(float x, float baseY, float amplitude, float wavelength, float phase)
        {
            return baseY + amplitude * (float)Math.Sin(2.0 * Math.PI * x / wavelength + phase);
        }
    }
}
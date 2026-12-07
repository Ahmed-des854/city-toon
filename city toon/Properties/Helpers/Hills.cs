using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Class 2 : Hills
    //   Explicit curve  y = f(x):   y = baseY + amplitude * sin( 2*pi*x / wavelength + phase )
    //   For every x there is exactly one y, so the hill line is a list of points (x, f(x)).
    internal class Hills
    {
        private static readonly Color Outline = Color.FromArgb(60, 60, 70);      // same outline color as the buildings
        private static readonly Color FarColor = Color.FromArgb(176, 216, 160);  // back layer (lighter)
        private static readonly Color NearColor = Color.FromArgb(120, 190, 110); // front layer (darker)

        private const int Step = 4;     // distance between two points on the curve (smaller = smoother)

        // Draws two layers of hills behind the buildings.
        // groundY    : Y where the hills end (the buildings and the road start here)
        // panelWidth : width of the drawing area
        public void DrawHills(int groundY, int panelWidth, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            //                 baseY  amplitude wavelength phase  color
            DrawHillLayer(g, 400f, 50f, 800f, 0.6f, FarColor, groundY, panelWidth);    // far hills: tall and wide
            DrawHillLayer(g, 470f, 40f, 520f, 2.2f, NearColor, groundY, panelWidth);   // near hills: lower and shorter

            g.SmoothingMode = oldMode;
        }

        // One layer = one sine curve, filled down to groundY
        private void DrawHillLayer(Graphics g, float baseY, float amplitude, float wavelength,
                                   float phase, Color fill, int groundY, int panelWidth)
        {
            // 1) points of the curve:  y = f(x)
            int count = panelWidth / Step + 2;
            PointF[] curve = new PointF[count];

            for (int i = 0; i < count; i++)
            {
                float x = Math.Min(i * Step, panelWidth);
                curve[i] = new PointF(x, F(x, baseY, amplitude, wavelength, phase));
            }

            // 2) closed shape = the curve + two points on the ground line
            PointF[] shape = new PointF[count + 2];
            curve.CopyTo(shape, 0);
            shape[count] = new PointF(panelWidth, groundY);
            shape[count + 1] = new PointF(0, groundY);

            // 3) fill the hill, then draw only the top line (the curve)
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(Outline, 2.5f))
            {
                pen.LineJoin = LineJoin.Round;
                g.FillPolygon(brush, shape);
                g.DrawLines(pen, curve);
            }
        }

        // The explicit function  y = f(x)
        private float F(float x, float baseY, float amplitude, float wavelength, float phase)
        {
            return baseY + amplitude * (float)Math.Sin(2.0 * Math.PI * x / wavelength + phase);
        }
    }
}

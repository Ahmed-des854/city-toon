using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Trees:
    //   Crown   -> implicit curve: circle equation x^2 + y^2 = r^2 (multi-tone shaded foliage + optional snow caps)
    //   Size    -> Scaling transformation
    //   Shadow  -> Shear transformation (slanted ground shadow)
    internal class Trees
    {
        private static readonly Color Outline = Color.FromArgb(44, 50, 48);
        private static readonly Color Wood = Color.FromArgb(132, 86, 52);
        private static readonly Color WoodDark = Color.FromArgb(94, 58, 34);

        public void DrawTrees(int groundY, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            int[] xs = { 736, 1340 };
            float[] scales = { 0.80f, 0.80f };

            for (int i = 0; i < xs.Length; i++)
                DrawTree(xs[i], groundY, 250, scales[i], light, weather, e);
        }

        public void DrawTree(int x, int groundY, int baseHeight, float scale, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            Color deepBase = LightingState.LerpColor(Color.FromArgb(20, 56, 36), Color.FromArgb(46, 125, 50), light.Daylight);
            Color deepGreen = LightingState.LerpColor(deepBase, Color.FromArgb(52, 102, 46), light.SunsetGlow);

            Color midBase = LightingState.LerpColor(Color.FromArgb(32, 82, 52), Color.FromArgb(76, 175, 80), light.Daylight);
            Color midGreen = LightingState.LerpColor(midBase, Color.FromArgb(88, 148, 62), light.SunsetGlow);

            Color sunBase = LightingState.LerpColor(Color.FromArgb(54, 114, 78), Color.FromArgb(134, 206, 132), light.Daylight);
            Color sunlitGreen = LightingState.LerpColor(sunBase, Color.FromArgb(186, 188, 92), light.SunsetGlow);

            int shadowAlpha = (int)(45 + 20 * light.Daylight);

            // 1. Slanted tree shadow using Shear transformation
            GraphicsState shadowState = g.Save();
            g.TranslateTransform(x, groundY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(light.ShadowShear, 0f);
                g.MultiplyTransform(shear);
            }
            g.ScaleTransform(scale, scale * 0.22f);
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(shadowAlpha, 20, 35, 22)))
            {
                g.FillRectangle(shadowBrush, -12, -70, 24, 70);
                FillCircle(g, shadowBrush, 0, -90, 60);
            }
            g.Restore(shadowState);

            // 2. Tree scaled around its base (x, groundY)
            GraphicsState treeState = g.Save();
            g.TranslateTransform(x, groundY);
            g.ScaleTransform(scale, scale);

            float trunkW = baseHeight * 0.12f;
            float trunkH = baseHeight * 0.42f;
            float crownR = baseHeight * 0.28f;

            float trunkX = -trunkW / 2f;
            float trunkY = -trunkH;

            PointF[] trunkPoly =
            {
                new PointF(trunkX - 4f, 0f),
                new PointF(trunkX + trunkW + 4f, 0f),
                new PointF(trunkX + trunkW * 0.85f, trunkY),
                new PointF(trunkX + trunkW * 0.15f, trunkY)
            };

            using (LinearGradientBrush barkGrad = new LinearGradientBrush(
                new PointF(trunkX - 4f, 0), new PointF(trunkX + trunkW + 4f, 0), Wood, WoodDark))
            using (Pen barkLine = new Pen(WoodDark, 1.5f))
            using (Pen pen = new Pen(Outline, 2.3f))
            {
                g.FillPolygon(barkGrad, trunkPoly);
                g.DrawLine(barkLine, -2f, -6f, -1f, trunkY + 12f);
                g.DrawLine(barkLine, 3f, -4f, 2f, trunkY + 18f);
                g.DrawPolygon(pen, trunkPoly);
            }

            // Crown via implicit circle equation x^2 + y^2 = r^2 with 3-tone shading
            float cy = trunkY - 0.35f * crownR;
            float[,] blobs =
            {
                {  0.00f, 0.00f, 1.00f },
                { -0.75f, 0.30f, 0.70f },
                {  0.75f, 0.30f, 0.70f }
            };
            int count = blobs.GetLength(0);

            using (SolidBrush outlineBrush = new SolidBrush(Outline))
            using (SolidBrush deepBrush = new SolidBrush(deepGreen))
            using (SolidBrush midBrush = new SolidBrush(midGreen))
            using (SolidBrush sunBrush = new SolidBrush(sunlitGreen))
            using (SolidBrush snowBrush = new SolidBrush(Color.FromArgb(235, 242, 250)))
            {
                for (int i = 0; i < count; i++)
                    FillCircle(g, outlineBrush,
                               blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR + 3f);

                for (int i = 0; i < count; i++)
                    FillCircle(g, deepBrush,
                               blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR);

                for (int i = 0; i < count; i++)
                    FillCircle(g, midBrush,
                               blobs[i, 0] * crownR - 3f, cy + blobs[i, 1] * crownR - 5f,
                               blobs[i, 2] * crownR * 0.88f);

                FillCircle(g, sunBrush, -0.25f * crownR, cy - 0.32f * crownR, 0.42f * crownR);
                FillCircle(g, sunBrush, -0.72f * crownR, cy + 0.14f * crownR, 0.25f * crownR);

                // Snow caps on upper tree crown in Snow mode
                if (weather == WeatherMode.Snow)
                {
                    g.FillPie(snowBrush, -crownR * 0.92f, cy - crownR * 0.98f, crownR * 1.84f, crownR * 1.2f, 195, 150);
                    g.FillPie(snowBrush, -1.35f * crownR, cy - 0.35f * crownR, crownR * 1.15f, crownR * 0.85f, 195, 145);
                    g.FillPie(snowBrush, 0.20f * crownR, cy - 0.35f * crownR, crownR * 1.15f, crownR * 0.85f, 200, 145);
                }
            }

            g.Restore(treeState);
        }

        private void FillCircle(Graphics g, Brush brush, float cx, float cy, float r)
        {
            int rows = (int)r;
            for (int y = -rows; y <= rows; y++)
            {
                float half = (float)Math.Sqrt(r * r - (float)y * y);
                g.FillRectangle(brush, cx - half, cy + y, 2f * half, 2f);
            }
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Trees:
    //   Crown   -> implicit curve: circle equation x^2 + y^2 = r^2 (multi-tone shaded foliage)
    //   Size    -> Scaling transformation
    //   Shadow  -> Shear transformation (slanted ground shadow)
    internal class Trees
    {
        private static readonly Color Outline = Color.FromArgb(48, 54, 52);
        private static readonly Color Wood = Color.FromArgb(132, 86, 52);
        private static readonly Color WoodDark = Color.FromArgb(98, 62, 36);
        private static readonly Color DeepGreen = Color.FromArgb(46, 125, 50);
        private static readonly Color MidGreen = Color.FromArgb(76, 175, 80);
        private static readonly Color SunlitGreen = Color.FromArgb(134, 206, 132);

        public void DrawTrees(int groundY, PaintEventArgs e)
        {
            int[] xs = { 726, 1340 };
            float[] scales = { 0.80f, 0.80f };

            for (int i = 0; i < xs.Length; i++)
                DrawTree(xs[i], groundY, 250, scales[i], e);
        }

        public void DrawTree(int x, int groundY, int baseHeight, float scale, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            // 1. Slanted tree shadow using Shear transformation
            GraphicsState shadowState = g.Save();
            g.TranslateTransform(x, groundY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(0.75f, 0f);
                g.MultiplyTransform(shear);
            }
            g.ScaleTransform(scale, scale * 0.22f);
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(55, 28, 46, 28)))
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

            // Tapered trunk with bark shading & grain lines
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
            using (SolidBrush deepBrush = new SolidBrush(DeepGreen))
            using (SolidBrush midBrush = new SolidBrush(MidGreen))
            using (SolidBrush sunBrush = new SolidBrush(SunlitGreen))
            {
                // Outer outline pass
                for (int i = 0; i < count; i++)
                    FillCircle(g, outlineBrush,
                               blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR + 3f);

                // Base shaded foliage pass
                for (int i = 0; i < count; i++)
                    FillCircle(g, deepBrush,
                               blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR);

                // Mid-tone upper foliage pass (shifted slightly up-left toward sun)
                for (int i = 0; i < count; i++)
                    FillCircle(g, midBrush,
                               blobs[i, 0] * crownR - 3f, cy + blobs[i, 1] * crownR - 5f,
                               blobs[i, 2] * crownR * 0.88f);

                // Sunlit top-left highlights
                FillCircle(g, sunBrush, -0.25f * crownR, cy - 0.32f * crownR, 0.42f * crownR);
                FillCircle(g, sunBrush, -0.72f * crownR, cy + 0.14f * crownR, 0.25f * crownR);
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
using System;
using System.Drawing;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Class 2 : Trees
    //   Wood part  (trunk)  -> FillRectangle
    //   Green part (crown)  -> implicit curve: the circle equation  x² + y² = r²
    internal class Trees
    {
        private static readonly Color Outline = Color.FromArgb(60, 60, 70);      // same outline color as the buildings
        private static readonly Color Wood = Color.FromArgb(139, 94, 60);
        private static readonly Color Green = Color.FromArgb(76, 175, 80);
        private static readonly Color LightGreen = Color.FromArgb(129, 199, 132);

        // Draws a row of trees that stand on groundY.
        // The x values are the gaps between the 8 buildings (see Buildings: margin 20, gap 50).
        public void DrawTrees(int groundY, PaintEventArgs e)
        {
            int[] xs = { 230, 695, 1163, 1630 };
            int[] heights = { 240, 270, 230, 260 };

            for (int i = 0; i < xs.Length; i++)
                DrawTree(xs[i], groundY, heights[i], e);
        }

        // One tree
        // x       : center of the trunk
        // groundY : Y where the tree stands (bottom of the trunk)
        // height  : approximate total height of the tree
        public void DrawTree(int x, int groundY, int height, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            float trunkW = height * 0.12f;
            float trunkH = height * 0.42f;
            float crownR = height * 0.28f;

            // ---------- 1) wood part : FillRectangle ----------
            float trunkX = x - trunkW / 2f;
            float trunkY = groundY - trunkH;

            using (SolidBrush woodBrush = new SolidBrush(Wood))
            using (Pen pen = new Pen(Outline, 2.5f))
            {
                g.FillRectangle(woodBrush, trunkX, trunkY, trunkW, trunkH);
                g.DrawRectangle(pen, trunkX, trunkY, trunkW, trunkH);
            }

            // ---------- 2) green part : implicit circles ----------
            // The crown = 3 overlapping circles.  Each row = { dx, dy, radius }, all multiplied by crownR
            float cy = trunkY - 0.35f * crownR;              // center of the main circle
            float[,] blobs =
            {
                {  0.00f, 0.00f, 1.00f },   // middle (big)
                { -0.75f, 0.30f, 0.70f },   // left
                {  0.75f, 0.30f, 0.70f }    // right
            };
            int count = blobs.GetLength(0);

            using (SolidBrush outlineBrush = new SolidBrush(Outline))
            using (SolidBrush greenBrush = new SolidBrush(Green))
            using (SolidBrush lightBrush = new SolidBrush(LightGreen))
            {
                // first pass: all outlines (slightly bigger circles in the outline color)
                for (int i = 0; i < count; i++)
                    FillCircle(g, outlineBrush,
                               x + blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR + 3f);

                // second pass: the green circles on top, so no outline shows between the circles
                for (int i = 0; i < count; i++)
                    FillCircle(g, greenBrush,
                               x + blobs[i, 0] * crownR, cy + blobs[i, 1] * crownR,
                               blobs[i, 2] * crownR);

                // small light circle = highlight
                FillCircle(g, lightBrush, x - 0.30f * crownR, cy - 0.30f * crownR, 0.30f * crownR);
            }
        }

        // Fills a circle using its IMPLICIT equation   x² + y² = r²
        // (center = (cx, cy), radius = r)
        // For every row y between -r and +r:   x = ± sqrt(r² - y²)
        // so the row goes from (cx - x) to (cx + x), drawn as a thin filled rectangle.
        private void FillCircle(Graphics g, Brush brush, float cx, float cy, float r)
        {
            int rows = (int)r;

            for (int y = -rows; y <= rows; y++)
            {
                float x = (float)Math.Sqrt(r * r - (float)y * y);

                // height 2 (not 1) so rows overlap and no gaps appear when the panel is scaled
                g.FillRectangle(brush, cx - x, cy + y, 2f * x, 2f);
            }
        }
    }
}

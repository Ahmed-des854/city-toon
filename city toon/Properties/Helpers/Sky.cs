using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;

namespace city_toon.Properties.Helpers
{
    internal class Road
    {
        public void DrawRoad(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            GraphicsPath path = new GraphicsPath();
            Rectangle rectangle = new Rectangle(
                x1,
                y1,
                x2 - x1 + 100,
                y2 - y1 + 100
            );
            path.AddRectangle(rectangle);
            e.Graphics.FillPath(Brushes.Black, path);
        }

        public void DrawPath(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            GraphicsPath path = new GraphicsPath();
            Rectangle rectangle = new Rectangle(
                x1,
                y1,
                x2 - x1 + 100,
                y2 - y1 + 100
            );
            path.AddRectangle(rectangle);
            e.Graphics.FillPath(Brushes.LightGreen, path);
        }

        public void DrawMarkers(int x, int y, PaintEventArgs e)
        {
            int markerWidth = 200;
            int markerHeight = 22;

            e.Graphics.FillRectangle(
                Brushes.White,
                x,
                y,
                markerWidth,
                markerHeight
            );
        }
    }


    internal class Sky
    {
        public void DrawingSun(int x, int y, int radius, PaintEventArgs e)
        {
            e.Graphics.FillEllipse(
                Brushes.Yellow,
                x - radius,
                y - radius,
                radius * 2,
                radius * 2
            );

            e.Graphics.DrawEllipse(
                Pens.Orange,
                x - radius,
                y - radius,
                radius * 2,
                radius * 2
            );

            for (int angle = 0; angle < 360; angle += 30)
            {
                double rad = angle * Math.PI / 180;  // form andgle to radian


                // drawing the lines
                int x1 = x + (int)(radius * Math.Cos(rad));
                int y1 = y + (int)(radius * Math.Sin(rad));

                int x2 = x + (int)((radius + 30) * Math.Cos(rad));
                int y2 = y + (int)((radius + 30) * Math.Sin(rad));

                e.Graphics.DrawLine(Pens.Orange, x1, y1, x2, y2);
            }
        }

        public void DrawSky(int x, int y, int height, int weight, PaintEventArgs e)
        {
            e.Graphics.FillRectangle(
                Brushes.LightSkyBlue,
                x,
                y,
                weight,
                height
            );
        }

        public void DrawCloud(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            int width = x2 - x1;
            int height = y2 - y1;

            Point p1 = new Point(x1, y1 + height / 2);
            Point p2 = new Point(x1 + width / 3, y1);
            Point p3 = new Point(x1 + 2 * width / 3, y1);
            Point p4 = new Point(x2, y1 + height / 2);

            GraphicsPath path = new GraphicsPath();

            // First curve
            path.AddBezier(
                p1,
                new Point(x1, y1),
                new Point(x1 + width / 4, y1),
                p2
            );

            // Second curve
            path.AddBezier(
                p2,
                new Point(x1 + width / 3, y1 - height),
                new Point(x1 + 2 * width / 3, y1 - height),
                p3
            );

            // Third curve
            path.AddBezier(
                p3,
                new Point(x2 - width / 4, y1),
                new Point(x2, y1),
                p4
            );

            path.AddLine(p4, p1);

            // Fill cloud
            e.Graphics.FillPath(Brushes.White, path);

            //// Draw border
            e.Graphics.DrawPath(Pens.White, path);
        }
    }


    // Class 1 : Buildings  (simple 3D)
    // Every building = 3 faces:
    //   Front face -> rectangle
    //   Side face  -> parallelogram (darker)
    //   Roof face  -> parallelogram (lighter)
    internal class Buildings
    {
        // Height + Color of each building (the width is calculated to fill the panel)
        private static readonly int[] Heights =
        {
            350, 400, 360, 450, 380, 440, 370, 420
        };

        private static readonly Color[] Colors =
        {
            Color.FromArgb(232, 126,  98),
            Color.FromArgb(245, 200, 110),
            Color.FromArgb(150, 120, 190),
            Color.FromArgb(120, 190, 140),
            Color.FromArgb(235, 120, 130),
            Color.FromArgb(255, 170,  90),
            Color.FromArgb( 95, 150, 210),
            Color.FromArgb(200, 160, 120),
        };

        private const int Depth = 40;       // depth of the 3D effect
        private const int Gap = 50;         // space between buildings
        private const int Margin = 20;      // space from the panel edges

        // groundY    : Y where the buildings stand
        // panelWidth : width of the panel
        public void DrawBuildings(int groundY, int panelWidth, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int count = Heights.Length;
            int half = count / 2;           // left half shows its RIGHT side, right half shows its LEFT side

            // width of one building so all buildings fill the panel
            float width = (panelWidth - 2 * Margin - (count - 1) * Gap) / (float)count;

            float dx = Depth * 0.5f;
            float dy = -Depth * 0.3f;       // negative = go up

            for (int i = 0; i < count; i++)
            {
                float x = Margin + i * (width + Gap);
                float ddx = (i < half) ? dx : -dx;

                DrawBox(g, x, groundY, width, Heights[i], ddx, dy, Colors[i]);
                DrawWindows(g, x, groundY, width, Heights[i], ddx, dy);
            }

            g.SmoothingMode = oldMode;
        }

        // 3D box : side + front + roof
        private void DrawBox(Graphics g, float x, float baseY, float w, float h,
                             float dx, float dy, Color front)
        {
            PointF fBL = new PointF(x, baseY);
            PointF fBR = new PointF(x + w, baseY);
            PointF fTL = new PointF(x, baseY - h);
            PointF fTR = new PointF(x + w, baseY - h);

            PointF[] frontFace = { fBL, fBR, fTR, fTL };

            PointF[] sideFace;
            if (dx >= 0)    // right side
                sideFace = new PointF[] { fBR, new PointF(fBR.X + dx, fBR.Y + dy),
                                          new PointF(fTR.X + dx, fTR.Y + dy), fTR };
            else            // left side
                sideFace = new PointF[] { fBL, new PointF(fBL.X + dx, fBL.Y + dy),
                                          new PointF(fTL.X + dx, fTL.Y + dy), fTL };

            PointF[] roofFace =
            {
                fTL, fTR,
                new PointF(fTR.X + dx, fTR.Y + dy),
                new PointF(fTL.X + dx, fTL.Y + dy)
            };

            FillPoly(g, sideFace, Shade(front, 0.70f));
            FillPoly(g, frontFace, front);
            FillPoly(g, roofFace, Tint(front, 0.40f));
        }

        // simple windows : front (rectangles) + side (parallelograms)
        private void DrawWindows(Graphics g, float x, float baseY, float w, float h,
                                 float dx, float dy)
        {
            int cols = 3;
            int rows = (int)((h - 60) / 70);

            float areaTop = baseY - h + 30;
            float areaBottom = baseY - 30;
            float cellH = (areaBottom - areaTop) / rows;
            float cellW = w / cols;
            float ww = cellW * 0.50f;
            float wh = cellH * 0.50f;

            float edgeX = dx >= 0 ? x + w : x;     // front edge that touches the side face

            using (SolidBrush brush = new SolidBrush(Color.FromArgb(200, 230, 250)))
            using (Pen pen = new Pen(Color.FromArgb(60, 60, 70), 2f))
            {
                for (int r = 0; r < rows; r++)
                {
                    float wy = areaTop + r * cellH + (cellH - wh) / 2f;

                    // front windows
                    for (int c = 0; c < cols; c++)
                    {
                        float wx = x + c * cellW + (cellW - ww) / 2f;
                        g.FillRectangle(brush, wx, wy, ww, wh);
                        g.DrawRectangle(pen, wx, wy, ww, wh);
                    }

                    // one side window per row
                    float u0 = 0.25f, u1 = 0.75f;
                    PointF[] poly =
                    {
                        new PointF(edgeX + u0 * dx, wy      + u0 * dy),
                        new PointF(edgeX + u1 * dx, wy      + u1 * dy),
                        new PointF(edgeX + u1 * dx, wy + wh + u1 * dy),
                        new PointF(edgeX + u0 * dx, wy + wh + u0 * dy)
                    };
                    g.FillPolygon(brush, poly);
                    g.DrawPolygon(pen, poly);
                }
            }
        }

        private void FillPoly(Graphics g, PointF[] pts, Color fill)
        {
            using (SolidBrush b = new SolidBrush(fill))
            using (Pen p = new Pen(Color.FromArgb(60, 60, 70), 2.5f))
            {
                p.LineJoin = LineJoin.Round;
                g.FillPolygon(b, pts);
                g.DrawPolygon(p, pts);
            }
        }

        private Color Shade(Color c, float f)       // darker
        {
            return Color.FromArgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        private Color Tint(Color c, float f)        // lighter
        {
            return Color.FromArgb(
                (int)(c.R + (255 - c.R) * f),
                (int)(c.G + (255 - c.G) * f),
                (int)(c.B + (255 - c.B) * f));
        }
    }
}

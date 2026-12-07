using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Road + Sidewalk + Grass + Lane Markers + Zebra Crosswalk (DDA outlines)
    internal class Road
    {
        private static readonly Color Outline = Color.FromArgb(48, 52, 60);

        public void DrawRoad(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = x2 - x1;
            int h = y2 - y1;

            // 1. Concrete sidewalk & curb along the top of the road (y = 782..800)
            using (LinearGradientBrush sidewalkBrush = new LinearGradientBrush(
                new Point(x1, y1 - 18), new Point(x1, y1),
                Color.FromArgb(205, 210, 216), Color.FromArgb(172, 178, 186)))
            using (Pen jointPen = new Pen(Color.FromArgb(145, 152, 160), 1.5f))
            {
                g.FillRectangle(sidewalkBrush, x1, y1 - 18, w, 12);
                for (int sx = x1; sx < x2; sx += 90)
                {
                    g.DrawLine(jointPen, sx, y1 - 18, sx, y1 - 6);
                }
                // Raised concrete curb edge
                g.FillRectangle(Brushes.Silver, x1, y1 - 6, w, 6);
            }

            // 2. Textured dark charcoal asphalt gradient
            using (LinearGradientBrush asphaltBrush = new LinearGradientBrush(
                new Point(x1, y1), new Point(x1, y2),
                Color.FromArgb(52, 56, 64), Color.FromArgb(36, 39, 45)))
            {
                g.FillRectangle(asphaltBrush, x1, y1, w, h);
            }

            // Subtle asphalt grain speckles
            using (SolidBrush grainLight = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
            using (SolidBrush grainDark = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
            {
                for (int gx = x1 + 12; gx < x2; gx += 37)
                {
                    g.FillRectangle(grainLight, gx, y1 + (gx * 13) % (h - 10) + 5, 2, 2);
                    g.FillRectangle(grainDark, gx + 15, y1 + (gx * 29) % (h - 10) + 5, 3, 2);
                }
            }

            // 3. Road edge lines & bottom curb
            using (Pen edgeLinePen = new Pen(Color.FromArgb(220, 225, 230), 2.5f))
            {
                g.DrawLine(edgeLinePen, x1, y1 + 8, x2, y1 + 8);
                g.DrawLine(edgeLinePen, x1, y2 - 8, x2, y2 - 8);
            }
            g.FillRectangle(Brushes.DarkGray, x1, y2, w, 6);

            // DDA top and bottom road borders
            DdaDrawer.DrawLineDDA(g, Outline, x1, y1, x2, y1, 2.5f);
            DdaDrawer.DrawLineDDA(g, Outline, x1, y2, x2, y2, 2.5f);
        }

        public void DrawPath(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = x2 - x1;
            int h = y2 - y1;

            using (LinearGradientBrush grassBrush = new LinearGradientBrush(
                new Point(x1, y1), new Point(x1, y2),
                Color.FromArgb(116, 186, 102), Color.FromArgb(84, 154, 74)))
            {
                g.FillRectangle(grassBrush, x1, y1, w, h);
            }

            // Subtle stylized grass tufts
            using (Pen tuftPen = new Pen(Color.FromArgb(68, 134, 60), 1.8f))
            {
                for (int tx = x1 + 35; tx < x2 - 20; tx += 115)
                {
                    int ty = y1 + 24 + (tx % 45);
                    if (ty < y2 - 12)
                    {
                        g.DrawLine(tuftPen, tx, ty, tx - 4, ty - 7);
                        g.DrawLine(tuftPen, tx, ty, tx + 1, ty - 9);
                        g.DrawLine(tuftPen, tx, ty, tx + 5, ty - 6);
                    }
                }
            }
        }

        public void DrawMarkers(int x, int y, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int markerWidth = 140;
            int markerHeight = 16;

            // Subtle worn road-paint look with top highlight
            using (SolidBrush paintBrush = new SolidBrush(Color.FromArgb(238, 240, 242)))
            using (SolidBrush wearBrush = new SolidBrush(Color.FromArgb(205, 210, 215)))
            {
                g.FillRectangle(wearBrush, x, y + 2, markerWidth, markerHeight);
                g.FillRectangle(paintBrush, x, y, markerWidth, markerHeight - 2);
            }
            DdaDrawer.DrawRectDDA(g, Outline, x, y, markerWidth, markerHeight, 1.8f);
        }

        public void DrawCrosswalk(int x, int roadTopY, int width, int roadHeight, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int stripeCount = 6;
            float gap = 14f;
            float stripeH = (roadHeight - (stripeCount + 1) * gap) / stripeCount;

            // White stop lines before the crosswalk in each lane
            using (SolidBrush stopBrush = new SolidBrush(Color.FromArgb(225, 230, 235)))
            {
                g.FillRectangle(stopBrush, x - 22, roadTopY + roadHeight / 2f + 12, 8, roadHeight / 2f - 24);
                g.FillRectangle(stopBrush, x + width + 14, roadTopY + 12, 8, roadHeight / 2f - 24);
            }

            using (SolidBrush stripeBrush = new SolidBrush(Color.FromArgb(242, 244, 247)))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(185, 190, 198)))
            {
                for (int i = 0; i < stripeCount; i++)
                {
                    float sy = roadTopY + gap + i * (stripeH + gap);
                    g.FillRectangle(shadowBrush, x, sy + 2, width, stripeH);
                    g.FillRectangle(stripeBrush, x, sy, width, stripeH - 2);
                    DdaDrawer.DrawRectDDA(g, Outline, x, sy, width, stripeH, 1.8f);
                }
            }
        }
    }

    // Pedestrian Traffic Signal (Red = Wait) + Stylized Semi-Realistic Pedestrians
    internal class CrosswalkScene
    {
        private static readonly Color Outline = Color.FromArgb(45, 48, 56);

        public void Draw(int crosswalkX, int crosswalkWidth, int sidewalkY, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawPedestrianSignal(g, crosswalkX + crosswalkWidth + 14, sidewalkY);

            // Pedestrian on the left sidewalk facing right
            DrawPedestrian(g, crosswalkX - 18, sidewalkY, facingRight: true, scale: 1.0f,
                shirtColor: Color.FromArgb(62, 130, 205), pantsColor: Color.FromArgb(46, 56, 74),
                hairColor: Color.FromArgb(58, 42, 30), hasBackpack: true);

            // Pedestrians on the right sidewalk facing left (adult + child)
            DrawPedestrian(g, crosswalkX + crosswalkWidth + 36, sidewalkY, facingRight: false, scale: 1.0f,
                shirtColor: Color.FromArgb(220, 92, 82), pantsColor: Color.FromArgb(48, 58, 76),
                hairColor: Color.FromArgb(95, 52, 34), hasBackpack: false);
            DrawPedestrian(g, crosswalkX + crosswalkWidth + 55, sidewalkY, facingRight: false, scale: 0.76f,
                shirtColor: Color.FromArgb(242, 190, 65), pantsColor: Color.FromArgb(58, 88, 128),
                hairColor: Color.FromArgb(52, 38, 28), hasBackpack: true);

            g.SmoothingMode = oldMode;
        }

        private void DrawPedestrianSignal(Graphics g, float x, float groundY)
        {
            float postH = 108f;
            float boxW = 22f;
            float boxH = 44f;
            float boxX = x - boxW / 2f;
            float boxY = groundY - postH;

            using (Pen postPen = new Pen(Color.FromArgb(68, 74, 84), 4.5f))
            using (SolidBrush housingBrush = new SolidBrush(Color.FromArgb(34, 38, 44)))
            using (SolidBrush visorBrush = new SolidBrush(Color.FromArgb(24, 26, 32)))
            using (SolidBrush redOuterGlow = new SolidBrush(Color.FromArgb(55, 255, 65, 65)))
            using (SolidBrush redInnerGlow = new SolidBrush(Color.FromArgb(120, 255, 80, 80)))
            using (SolidBrush redLight = new SolidBrush(Color.FromArgb(250, 62, 62)))
            using (SolidBrush greenOff = new SolidBrush(Color.FromArgb(32, 68, 42)))
            using (Pen borderPen = new Pen(Outline, 1.8f))
            {
                g.FillRectangle(Brushes.Gray, x - 5, groundY - 6, 10, 6);
                g.DrawLine(postPen, x, groundY - 4, x, boxY + boxH);

                g.FillRectangle(housingBrush, boxX, boxY, boxW, boxH);
                g.DrawRectangle(borderPen, boxX, boxY, boxW, boxH);

                // Signal visors (hoods)
                g.FillRectangle(visorBrush, boxX - 2, boxY + 3, boxW + 4, 3);
                g.FillRectangle(visorBrush, boxX - 2, boxY + 21, boxW + 4, 3);

                // Glowing RED wait signal
                g.FillEllipse(redOuterGlow, x - 14f, boxY - 1f, 28f, 28f);
                g.FillEllipse(redInnerGlow, x - 9f, boxY + 4f, 18f, 18f);
                g.FillEllipse(redLight, x - 6f, boxY + 7f, 12f, 12f);

                // Inactive GREEN signal
                g.FillEllipse(greenOff, x - 6f, boxY + 25f, 12f, 12f);
            }
        }

        private void DrawPedestrian(Graphics g, float x, float groundY, bool facingRight, float scale,
                                    Color shirtColor, Color pantsColor, Color hairColor, bool hasBackpack)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, groundY);
            g.ScaleTransform(facingRight ? scale : -scale, scale);

            Color shirtShadow = Color.FromArgb((int)(shirtColor.R * 0.78f), (int)(shirtColor.G * 0.78f), (int)(shirtColor.B * 0.78f));

            using (SolidBrush contactShadow = new SolidBrush(Color.FromArgb(70, 20, 25, 30)))
            using (SolidBrush skinBrush = new SolidBrush(Color.FromArgb(245, 204, 168)))
            using (SolidBrush hairBrush = new SolidBrush(hairColor))
            using (SolidBrush shirtBrush = new SolidBrush(shirtColor))
            using (SolidBrush packBrush = new SolidBrush(shirtShadow))
            using (SolidBrush pantsBrush = new SolidBrush(pantsColor))
            using (SolidBrush shoeBrush = new SolidBrush(Color.FromArgb(40, 42, 48)))
            using (Pen pen = new Pen(Outline, 1.7f))
            {
                // Ground contact shadow
                g.FillEllipse(contactShadow, -10, -3, 20, 6);

                // Optional backpack
                if (hasBackpack)
                {
                    g.FillRectangle(packBrush, -10, -48, 5, 18);
                    g.DrawRectangle(pen, -10, -48, 5, 18);
                }

                // Legs + sneakers
                g.FillRectangle(pantsBrush, -5, -26, 4.5f, 23);
                g.FillRectangle(pantsBrush, 0.5f, -26, 4.5f, 23);
                g.DrawRectangle(pen, -5, -26, 4.5f, 23);
                g.DrawRectangle(pen, 0.5f, -26, 4.5f, 23);

                g.FillRectangle(shoeBrush, -5, -4, 6.5f, 4);
                g.FillRectangle(shoeBrush, 0.5f, -4, 6.5f, 4);

                // Torso + collar
                g.FillRectangle(shirtBrush, -6, -50, 12, 25);
                g.DrawRectangle(pen, -6, -50, 12, 25);

                // Arm + hand
                g.FillRectangle(shirtBrush, -2, -47, 5, 16);
                g.DrawRectangle(pen, -2, -47, 5, 16);
                g.FillEllipse(skinBrush, -2, -32, 5, 5);

                // Head, eye & styled hair
                g.FillEllipse(skinBrush, -6, -64, 13, 13);
                g.DrawEllipse(pen, -6, -64, 13, 13);
                g.FillPie(hairBrush, -6.5f, -65.5f, 14, 11, 175, 190);
                g.FillEllipse(Brushes.Black, 2.5f, -59f, 2.2f, 2.2f);
            }

            g.Restore(saved);
        }
    }
    // Sky (atmospheric gradient) + Sun (implicit circle equation x^2 + y^2 = r^2) + Volumetric Bezier Clouds
    internal class Sky
    {
        public void DrawingSun(int x, int y, int radius, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush outerHalo = new SolidBrush(Color.FromArgb(40, 255, 240, 150)))
            using (SolidBrush innerHalo = new SolidBrush(Color.FromArgb(85, 255, 230, 115)))
            using (SolidBrush rimBrush = new SolidBrush(Color.FromArgb(255, 196, 45)))
            using (SolidBrush coreBrush = new SolidBrush(Color.FromArgb(255, 238, 88)))
            {
                FillCircleImplicit(g, outerHalo, x, y, radius + 34);
                FillCircleImplicit(g, innerHalo, x, y, radius + 16);
                FillCircleImplicit(g, rimBrush, x, y, radius + 3);
                FillCircleImplicit(g, coreBrush, x, y, radius);
            }

            using (SolidBrush rayBrush = new SolidBrush(Color.FromArgb(170, 255, 215, 75)))
            {
                for (int angle = 0; angle < 360; angle += 30)
                {
                    double rad = angle * Math.PI / 180.0;
                    double perp = rad + Math.PI / 2.0;

                    float rIn = radius + 8f;
                    float rOut = radius + (angle % 60 == 0 ? 38f : 26f);

                    PointF p1 = new PointF(x + (float)(rIn * Math.Cos(rad) - 3.5 * Math.Cos(perp)),
                                           y + (float)(rIn * Math.Sin(rad) - 3.5 * Math.Sin(perp)));
                    PointF p2 = new PointF(x + (float)(rIn * Math.Cos(rad) + 3.5 * Math.Cos(perp)),
                                           y + (float)(rIn * Math.Sin(rad) + 3.5 * Math.Sin(perp)));
                    PointF tip = new PointF(x + (float)(rOut * Math.Cos(rad)),
                                            y + (float)(rOut * Math.Sin(rad)));

                    g.FillPolygon(rayBrush, new[] { p1, p2, tip });
                }
            }

            g.SmoothingMode = oldMode;
        }

        private void FillCircleImplicit(Graphics g, Brush brush, float cx, float cy, float r)
        {
            int rows = (int)r;
            for (int dy = -rows; dy <= rows; dy++)
            {
                float dx = (float)Math.Sqrt(r * r - (float)dy * dy);
                g.FillRectangle(brush, cx - dx, cy + dy, 2f * dx, 2f);
            }
        }

        public void DrawSky(int x, int topY, int bottomY, int width, PaintEventArgs e)
        {
            int height = bottomY - topY;
            if (height <= 0) return;

            // Keep pure upper-sky color above y = 0, then transition smoothly to the horizon
            float t0 = Math.Max(0.01f, Math.Min(0.95f, (0f - topY) / height));

            using (LinearGradientBrush skyGrad = new LinearGradientBrush(
                new Point(x, topY), new Point(x, bottomY),
                Color.FromArgb(88, 156, 224), Color.FromArgb(182, 224, 252)))
            {
                skyGrad.WrapMode = WrapMode.TileFlipXY;
                skyGrad.InterpolationColors = new ColorBlend
                {
                    Positions = new[] { 0f, t0, 1f },
                    Colors = new[]
                    {
                        Color.FromArgb(88, 156, 224),
                        Color.FromArgb(88, 156, 224),
                        Color.FromArgb(182, 224, 252)
                    }
                };

                e.Graphics.FillRectangle(skyGrad, x, topY, width, height);
            }
        }

        public void DrawCloud(int x1, int y1, int x2, int y2, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int width = x2 - x1;
            int height = y2 - y1;

            Point p1 = new Point(x1, y1 + height / 2);
            Point p2 = new Point(x1 + width / 3, y1);
            Point p3 = new Point(x1 + 2 * width / 3, y1);
            Point p4 = new Point(x2, y1 + height / 2);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(p1, new Point(x1, y1), new Point(x1 + width / 4, y1), p2);
                path.AddBezier(p2, new Point(x1 + width / 3, y1 - height), new Point(x1 + 2 * width / 3, y1 - height), p3);
                path.AddBezier(p3, new Point(x2 - width / 4, y1), new Point(x2, y1), p4);
                path.AddBezier(p4, new Point(x2 - width / 5, y1 + height / 2 + 12),
                                   new Point(x1 + width / 5, y1 + height / 2 + 12), p1);

                GraphicsState saved = g.Save();
                g.TranslateTransform(0, 7f);
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(115, 195, 218, 240)))
                {
                    g.FillPath(shadowBrush, path);
                }
                g.Restore(saved);

                using (LinearGradientBrush cloudGrad = new LinearGradientBrush(
                    new Point(x1, y1 - height - 4), new Point(x1, y1 + height / 2 + 16),
                    Color.FromArgb(255, 255, 255), Color.FromArgb(228, 239, 250)))
                using (Pen outlinePen = new Pen(Color.FromArgb(185, 212, 236), 1.8f))
                {
                    cloudGrad.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(cloudGrad, path);
                    g.DrawPath(outlinePen, path);
                }
            }

            g.SmoothingMode = oldMode;
        }
    }
    // Complete Street Lamps with parametric Bezier arms and volumetric warm light cones
    internal class StreetLamps
    {
        private static readonly Color PoleColor = Color.FromArgb(52, 58, 68);
        private static readonly Color Outline = Color.FromArgb(38, 42, 48);

        private static readonly int[] LampXs = { 232, 1022, 1624 };

        public void DrawLamps(int groundY, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (int x in LampXs)
            {
                DrawSingleLamp(g, x, groundY);
            }

            g.SmoothingMode = oldMode;
        }

        private void DrawSingleLamp(Graphics g, float x, float groundY)
        {
            float poleH = 148f;
            float topY = groundY - poleH;

            PointF p0 = new PointF(x, topY + 14f);
            PointF p1 = new PointF(x, topY - 22f);
            PointF p2 = new PointF(x + 26f, topY - 26f);
            PointF p3 = new PointF(x + 38f, topY - 6f);

            // 1. Multi-layered warm light cone shining down onto sidewalk & road
            float beamBottomY = groundY + 75f;
            PointF[] outerCone =
            {
                new PointF(p3.X - 7f, p3.Y + 4f),
                new PointF(p3.X + 7f, p3.Y + 4f),
                new PointF(p3.X + 62f, beamBottomY),
                new PointF(p3.X - 50f, beamBottomY)
            };
            PointF[] innerCone =
            {
                new PointF(p3.X - 4f, p3.Y + 4f),
                new PointF(p3.X + 4f, p3.Y + 4f),
                new PointF(p3.X + 32f, beamBottomY - 12f),
                new PointF(p3.X - 24f, beamBottomY - 12f)
            };

            using (LinearGradientBrush outerLight = new LinearGradientBrush(
                new PointF(p3.X, p3.Y), new PointF(p3.X, beamBottomY),
                Color.FromArgb(120, 255, 238, 130), Color.FromArgb(0, 255, 238, 130)))
            using (LinearGradientBrush innerLight = new LinearGradientBrush(
                new PointF(p3.X, p3.Y), new PointF(p3.X, beamBottomY - 12f),
                Color.FromArgb(140, 255, 248, 185), Color.FromArgb(0, 255, 248, 185)))
            {
                g.FillPolygon(outerLight, outerCone);
                g.FillPolygon(innerLight, innerCone);
            }

            // 2. Decorative cast-iron base, metallic pole, Bezier arm, lantern housing, glowing bulb
            using (SolidBrush poleBrush = new SolidBrush(PoleColor))
            using (SolidBrush highlightBrush = new SolidBrush(Color.FromArgb(95, 105, 120)))
            using (Pen outlinePen = new Pen(Outline, 1.8f))
            using (Pen armPen = new Pen(PoleColor, 4.2f))
            using (GraphicsPath armPath = new GraphicsPath())
            using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(145, 255, 246, 165)))
            using (SolidBrush bulbBrush = new SolidBrush(Color.FromArgb(255, 250, 180)))
            {
                armPen.StartCap = LineCap.Round;
                armPen.EndCap = LineCap.Round;

                // Stepped base collar
                g.FillRectangle(poleBrush, x - 9f, groundY - 12f, 18f, 12f);
                g.DrawRectangle(outlinePen, x - 9f, groundY - 12f, 18f, 12f);
                g.FillRectangle(poleBrush, x - 5.5f, groundY - 24f, 11f, 12f);
                g.DrawRectangle(outlinePen, x - 5.5f, groundY - 24f, 11f, 12f);

                // Vertical pole + metallic highlight strip + finial
                g.FillRectangle(poleBrush, x - 3f, topY, 6f, poleH - 24f);
                g.FillRectangle(highlightBrush, x - 1.5f, topY + 2f, 1.8f, poleH - 28f);
                g.DrawRectangle(outlinePen, x - 3f, topY, 6f, poleH - 24f);
                g.FillEllipse(poleBrush, x - 4.5f, topY - 7f, 9f, 9f);
                g.DrawEllipse(outlinePen, x - 4.5f, topY - 7f, 9f, 9f);

                // Curved arm using parametric Bezier curve
                armPath.AddBezier(p0, p1, p2, p3);
                g.DrawPath(armPen, armPath);

                // Bulb halo + warm bulb + lantern hood
                g.FillEllipse(glowBrush, p3.X - 14f, p3.Y - 4f, 28f, 18f);
                g.FillEllipse(bulbBrush, p3.X - 6f, p3.Y - 1f, 12f, 9f);

                PointF[] hood =
                {
                    new PointF(p3.X - 11f, p3.Y + 2f),
                    new PointF(p3.X + 11f, p3.Y + 2f),
                    new PointF(p3.X + 6f,  p3.Y - 6f),
                    new PointF(p3.X - 6f,  p3.Y - 6f)
                };
                g.FillPolygon(poleBrush, hood);
                g.DrawPolygon(outlinePen, hood);
            }
        }
    }

    // Buildings: 4 non-overlapping 3D oblique buildings + gradients + cornices + entrance doors + Shear shadows + DDA outlines
    internal class Buildings
    {
        private static readonly Color Outline = Color.FromArgb(52, 56, 66);

        private struct BuildingSpec
        {
            public float X;
            public float Width;
            public int Height;
            public bool SideOnRight;
            public Color Color;
        }

        private static readonly BuildingSpec[] Specs =
        {
            new BuildingSpec { X = 25f,   Width = 165f, Height = 360, SideOnRight = true,  Color = Color.FromArgb(228, 122,  94) },
            new BuildingSpec { X = 818f,  Width = 165f, Height = 430, SideOnRight = true,  Color = Color.FromArgb(114, 182, 134) },
            new BuildingSpec { X = 1090f, Width = 165f, Height = 385, SideOnRight = false, Color = Color.FromArgb(228, 114, 124) },
            new BuildingSpec { X = 1656f, Width = 130f, Height = 350, SideOnRight = false, Color = Color.FromArgb( 92, 146, 206) }
        };

        private const int Depth = 40;

        public void DrawBuildings(int groundY, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float dx = Depth * 0.5f;
            float dy = -Depth * 0.3f;

            // 1. Slanted shadows using Shear transformation
            foreach (var b in Specs)
            {
                DrawShearedShadow(g, b.X, groundY, b.Width, b.Height * 0.14f);
            }

            // 2. 3D buildings + cornices + entrance doors + reflective windows + DDA outlines
            foreach (var b in Specs)
            {
                float ddx = b.SideOnRight ? dx : -dx;
                DrawBox(g, b.X, groundY, b.Width, b.Height, ddx, dy, b.Color);
                DrawWindowsAndEntrance(g, b.X, groundY, b.Width, b.Height, ddx, dy, b.Color);
            }

            g.SmoothingMode = oldMode;
        }

        private void DrawShearedShadow(Graphics g, float x, float baseY, float w, float shadowLen)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, baseY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(0.65f, 0f);
                g.MultiplyTransform(shear);
            }
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(55, 28, 46, 28)))
            {
                g.FillRectangle(shadowBrush, 0, -8, w, shadowLen);
            }
            g.Restore(saved);
        }

        private void DrawBox(Graphics g, float x, float baseY, float w, float h,
                             float dx, float dy, Color front)
        {
            PointF fBL = new PointF(x, baseY);
            PointF fBR = new PointF(x + w, baseY);
            PointF fTL = new PointF(x, baseY - h);
            PointF fTR = new PointF(x + w, baseY - h);

            PointF[] frontFace = { fBL, fBR, fTR, fTL };

            PointF[] sideFace = dx >= 0
                ? new PointF[] { fBR, new PointF(fBR.X + dx, fBR.Y + dy), new PointF(fTR.X + dx, fTR.Y + dy), fTR }
                : new PointF[] { fBL, new PointF(fBL.X + dx, fBL.Y + dy), new PointF(fTL.X + dx, fTL.Y + dy), fTL };

            PointF[] roofFace =
            {
                fTL, fTR,
                new PointF(fTR.X + dx, fTR.Y + dy),
                new PointF(fTL.X + dx, fTL.Y + dy)
            };

            FillPolyGradientDDA(g, sideFace, baseY - h, baseY, Shade(front, 0.74f), Shade(front, 0.58f));
            FillPolyGradientDDA(g, frontFace, baseY - h, baseY, Tint(front, 0.10f), Shade(front, 0.88f));
            FillPolyGradientDDA(g, roofFace, baseY - h + dy, baseY - h, Tint(front, 0.46f), Tint(front, 0.28f));

            // Rooftop cornice ledge
            using (SolidBrush corniceBrush = new SolidBrush(Tint(front, 0.32f)))
            {
                g.FillRectangle(corniceBrush, x - 3f, baseY - h, w + 6f, 10f);
                DdaDrawer.DrawRectDDA(g, Outline, x - 3f, baseY - h, w + 6f, 10f, 2f);
            }
        }

        private void DrawWindowsAndEntrance(Graphics g, float x, float baseY, float w, float h,
                                            float dx, float dy, Color wallColor)
        {
            int cols = w < 145f ? 2 : 3;
            int rows = (int)((h - 90) / 68);

            float areaTop = baseY - h + 28;
            float areaBottom = baseY - 62;
            float cellH = (areaBottom - areaTop) / rows;
            float cellW = w / cols;
            float ww = cellW * 0.52f;
            float wh = cellH * 0.52f;

            float edgeX = dx >= 0 ? x + w : x;

            using (SolidBrush glassBrush = new SolidBrush(Color.FromArgb(175, 216, 244)))
            using (SolidBrush warmRoomBrush = new SolidBrush(Color.FromArgb(255, 232, 148)))
            using (SolidBrush sillBrush = new SolidBrush(Tint(wallColor, 0.35f)))
            using (Pen glarePen = new Pen(Color.FromArgb(165, 255, 255, 255), 2f))
            {
                for (int r = 0; r < rows; r++)
                {
                    float wy = areaTop + r * cellH + (cellH - wh) / 2f;

                    for (int c = 0; c < cols; c++)
                    {
                        float wx = x + c * cellW + (cellW - ww) / 2f;
                        bool isWarmLit = (r == 1 && c == 1) || (r == rows - 1 && c == 0);

                        g.FillRectangle(isWarmLit ? warmRoomBrush : glassBrush, wx, wy, ww, wh);
                        // Glossy diagonal glass reflection streak
                        g.DrawLine(glarePen, wx + 4f, wy + wh - 5f, wx + ww - 5f, wy + 4f);

                        DdaDrawer.DrawRectDDA(g, Outline, wx, wy, ww, wh, 2f);

                        // Window sill
                        g.FillRectangle(sillBrush, wx - 2f, wy + wh, ww + 4f, 4f);
                    }

                    // Side window
                    float u0 = 0.25f, u1 = 0.75f;
                    PointF[] poly =
                    {
                        new PointF(edgeX + u0 * dx, wy      + u0 * dy),
                        new PointF(edgeX + u1 * dx, wy      + u1 * dy),
                        new PointF(edgeX + u1 * dx, wy + wh + u1 * dy),
                        new PointF(edgeX + u0 * dx, wy + wh + u0 * dy)
                    };
                    g.FillPolygon(glassBrush, poly);
                    DdaDrawer.DrawPolygonDDA(g, Outline, poly, 2f);
                }
            }

            // Ground-floor building entrance door + canopy awning
            float doorW = 34f;
            float doorH = 46f;
            float doorX = x + (w - doorW) / 2f;
            float doorY = baseY - doorH;

            using (SolidBrush doorFrame = new SolidBrush(Color.FromArgb(85, 62, 48)))
            using (SolidBrush doorGlass = new SolidBrush(Color.FromArgb(185, 224, 248)))
            using (SolidBrush awningBrush = new SolidBrush(Shade(wallColor, 0.65f)))
            {
                g.FillRectangle(doorFrame, doorX, doorY, doorW, doorH);
                g.FillRectangle(doorGlass, doorX + 4f, doorY + 4f, doorW / 2f - 5f, doorH - 8f);
                g.FillRectangle(doorGlass, doorX + doorW / 2f + 1f, doorY + 4f, doorW / 2f - 5f, doorH - 8f);
                DdaDrawer.DrawRectDDA(g, Outline, doorX, doorY, doorW, doorH, 2.2f);

                // Entrance awning
                g.FillRectangle(awningBrush, doorX - 6f, doorY - 7f, doorW + 12f, 7f);
                DdaDrawer.DrawRectDDA(g, Outline, doorX - 6f, doorY - 7f, doorW + 12f, 7f, 1.8f);
            }
        }

        private void FillPolyGradientDDA(Graphics g, PointF[] pts, float topY, float bottomY, Color topCol, Color botCol)
        {
            if (Math.Abs(bottomY - topY) < 1f) bottomY = topY + 1f;
            using (LinearGradientBrush b = new LinearGradientBrush(
                new PointF(0, topY), new PointF(0, bottomY), topCol, botCol))
            {
                g.FillPolygon(b, pts);
            }
            DdaDrawer.DrawPolygonDDA(g, Outline, pts, 2.3f);
        }

        private Color Shade(Color c, float f) => Color.FromArgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));

        private Color Tint(Color c, float f) => Color.FromArgb(
            (int)(c.R + (255 - c.R) * f),
            (int)(c.G + (255 - c.G) * f),
            (int)(c.B + (255 - c.B) * f));
    }

    // House: 3D oblique projection + chimney + brick foundation + Shear shadow + DDA outlines
    internal class House
    {
        private static readonly Color Outline = Color.FromArgb(52, 56, 66);
        private static readonly Color Glass = Color.FromArgb(182, 222, 248);
        private static readonly Color Wood = Color.FromArgb(134, 86, 52);

        private const float Depth = 60f;

        public void DrawHouse(float x, float groundY, float width, float height,
                              Color wall, Color roof, bool sideOnRight, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float dx = sideOnRight ? Depth * 0.5f : -Depth * 0.5f;
            float dy = -Depth * 0.3f;
            float roofH = width * 0.35f;

            // Slanted shadow via Shear
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, groundY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(0.65f, 0f);
                g.MultiplyTransform(shear);
            }
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(55, 28, 46, 28)))
            {
                g.FillRectangle(shadowBrush, 0, -12, width, 18);
            }
            g.Restore(saved);

            DrawChimney(g, x, groundY, width, height, roofH, sideOnRight, roof);
            DrawBody(g, x, groundY, width, height, roofH, dx, dy, wall, roof);
            DrawFoundation(g, x, groundY, width);
            DrawDoor(g, x, groundY, width, height);
            DrawWindows(g, x, groundY, width, height, dx, dy);

            g.SmoothingMode = oldMode;
        }

        private void DrawChimney(Graphics g, float x, float baseY, float w, float h, float roofH,
                                 bool sideOnRight, Color roof)
        {
            float cx = sideOnRight ? x + w * 0.22f : x + w * 0.66f;
            float cy = baseY - h - roofH * 0.95f;
            float cw = 18f;
            float ch = roofH * 0.75f;

            using (SolidBrush brickBrush = new SolidBrush(Shade(roof, 0.85f)))
            using (SolidBrush capBrush = new SolidBrush(Color.FromArgb(190, 195, 200)))
            {
                g.FillRectangle(brickBrush, cx, cy, cw, ch);
                DdaDrawer.DrawRectDDA(g, Outline, cx, cy, cw, ch, 2f);
                g.FillRectangle(capBrush, cx - 2f, cy - 4f, cw + 4f, 4f);
                DdaDrawer.DrawRectDDA(g, Outline, cx - 2f, cy - 4f, cw + 4f, 4f, 1.8f);
            }
        }

        private void DrawFoundation(Graphics g, float x, float baseY, float w)
        {
            using (SolidBrush stoneBrush = new SolidBrush(Color.FromArgb(145, 150, 158)))
            {
                g.FillRectangle(stoneBrush, x, baseY - 8f, w, 8f);
                DdaDrawer.DrawRectDDA(g, Outline, x, baseY - 8f, w, 8f, 1.8f);
            }
        }

        private void DrawBody(Graphics g, float x, float baseY, float w, float h, float roofH,
                              float dx, float dy, Color wall, Color roof)
        {
            PointF fBL = new PointF(x, baseY);
            PointF fBR = new PointF(x + w, baseY);
            PointF fTL = new PointF(x, baseY - h);
            PointF fTR = new PointF(x + w, baseY - h);
            PointF apex = new PointF(x + w / 2f, baseY - h - roofH);

            PointF[] frontFace = { fBL, fBR, fTR, fTL };
            PointF[] gable = { fTL, apex, fTR };

            PointF[] sideFace;
            PointF[] roofSlope;
            if (dx >= 0)
            {
                sideFace = new PointF[] { fBR, new PointF(fBR.X + dx, fBR.Y + dy), new PointF(fTR.X + dx, fTR.Y + dy), fTR };
                roofSlope = new PointF[] { fTR, apex, new PointF(apex.X + dx, apex.Y + dy), new PointF(fTR.X + dx, fTR.Y + dy) };
            }
            else
            {
                sideFace = new PointF[] { fBL, new PointF(fBL.X + dx, fBL.Y + dy), new PointF(fTL.X + dx, fTL.Y + dy), fTL };
                roofSlope = new PointF[] { fTL, apex, new PointF(apex.X + dx, apex.Y + dy), new PointF(fTL.X + dx, fTL.Y + dy) };
            }

            FillPolyGradientDDA(g, sideFace, baseY - h, baseY, Shade(wall, 0.74f), Shade(wall, 0.60f));
            FillPolyGradientDDA(g, roofSlope, baseY - h - roofH, baseY - h, Tint(roof, 0.12f), Shade(roof, 0.82f));
            FillPolyGradientDDA(g, frontFace, baseY - h, baseY, Tint(wall, 0.08f), Shade(wall, 0.90f));
            FillPolyGradientDDA(g, gable, baseY - h - roofH, baseY - h, Tint(wall, 0.24f), Tint(wall, 0.10f));
        }

        private void DrawDoor(Graphics g, float x, float baseY, float w, float h)
        {
            float doorW = w * 0.22f;
            float doorH = h * 0.54f;
            float doorX = x + (w - doorW) / 2f;
            float doorY = baseY - doorH - 4f;

            using (SolidBrush brush = new SolidBrush(Wood))
            using (SolidBrush panelBrush = new SolidBrush(Shade(Wood, 0.80f)))
            using (SolidBrush knob = new SolidBrush(Color.FromArgb(245, 200, 95)))
            using (SolidBrush stepBrush = new SolidBrush(Color.FromArgb(185, 190, 196)))
            {
                // Stone doorstep
                g.FillRectangle(stepBrush, doorX - 4f, baseY - 4f, doorW + 8f, 4f);

                g.FillRectangle(brush, doorX, doorY, doorW, doorH);
                g.FillRectangle(panelBrush, doorX + 4f, doorY + 5f, doorW - 8f, doorH * 0.35f);
                g.FillRectangle(panelBrush, doorX + 4f, doorY + doorH * 0.50f, doorW - 8f, doorH * 0.38f);
                DdaDrawer.DrawRectDDA(g, Outline, doorX, doorY, doorW, doorH, 2.3f);
                g.FillEllipse(knob, doorX + doorW * 0.72f, doorY + doorH * 0.52f, 6.5f, 6.5f);
            }
        }

        private void DrawWindows(Graphics g, float x, float baseY, float w, float h,
                                 float dx, float dy)
        {
            float ww = w * 0.20f;
            float wh = h * 0.25f;
            float wy = baseY - h * 0.75f;

            using (SolidBrush brush = new SolidBrush(Glass))
            using (SolidBrush sillBrush = new SolidBrush(Color.FromArgb(235, 238, 242)))
            using (Pen glarePen = new Pen(Color.FromArgb(170, 255, 255, 255), 1.8f))
            using (Pen pen = new Pen(Outline, 1.8f))
            {
                float[] xs = { x + w * 0.12f, x + w * 0.68f };
                foreach (float wx in xs)
                {
                    g.FillRectangle(brush, wx, wy, ww, wh);
                    g.DrawLine(glarePen, wx + 3f, wy + wh - 4f, wx + ww - 4f, wy + 3f);
                    DdaDrawer.DrawRectDDA(g, Outline, wx, wy, ww, wh, 2f);
                    g.DrawLine(pen, wx + ww / 2f, wy, wx + ww / 2f, wy + wh);
                    g.DrawLine(pen, wx, wy + wh / 2f, wx + ww, wy + wh / 2f);
                    g.FillRectangle(sillBrush, wx - 2f, wy + wh, ww + 4f, 3.5f);
                }

                float edgeX = dx >= 0 ? x + w : x;
                float u0 = 0.25f, u1 = 0.75f;
                PointF[] poly =
                {
                    new PointF(edgeX + u0 * dx, wy      + u0 * dy),
                    new PointF(edgeX + u1 * dx, wy      + u1 * dy),
                    new PointF(edgeX + u1 * dx, wy + wh + u1 * dy),
                    new PointF(edgeX + u0 * dx, wy + wh + u0 * dy)
                };
                g.FillPolygon(brush, poly);
                DdaDrawer.DrawPolygonDDA(g, Outline, poly, 2f);
            }
        }

        private void FillPolyGradientDDA(Graphics g, PointF[] pts, float topY, float bottomY, Color topCol, Color botCol)
        {
            if (Math.Abs(bottomY - topY) < 1f) bottomY = topY + 1f;
            using (LinearGradientBrush b = new LinearGradientBrush(
                new PointF(0, topY), new PointF(0, bottomY), topCol, botCol))
            {
                g.FillPolygon(b, pts);
            }
            DdaDrawer.DrawPolygonDDA(g, Outline, pts, 2.3f);
        }

        private Color Shade(Color c, float f) => Color.FromArgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f));

        private Color Tint(Color c, float f) => Color.FromArgb(
            (int)(c.R + (255 - c.R) * f),
            (int)(c.G + (255 - c.G) * f),
            (int)(c.B + (255 - c.B) * f));
    }
}
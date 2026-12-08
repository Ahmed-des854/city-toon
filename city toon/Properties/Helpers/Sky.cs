using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Road + Sidewalk + Wet Asphalt Reflections + Grass + Lane Markers + Zebra Crosswalk (DDA outlines)
    internal class Road
    {
        private static readonly Color Outline = Color.FromArgb(48, 52, 60);

        public void DrawRoad(int x1, int y1, int x2, int y2, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = x2 - x1;
            int h = y2 - y1;

            Color sidewalkTop = LightingState.LerpColor(Color.FromArgb(105, 112, 125), Color.FromArgb(205, 210, 216), light.Daylight);
            Color sidewalkBot = LightingState.LerpColor(Color.FromArgb(82, 88, 100), Color.FromArgb(172, 178, 186), light.Daylight);

            // 1. Concrete sidewalk & curb along the top of the road (y = 782..800)
            using (LinearGradientBrush sidewalkBrush = new LinearGradientBrush(
                new Point(x1, y1 - 18), new Point(x1, y1), sidewalkTop, sidewalkBot))
            using (Pen jointPen = new Pen(Color.FromArgb(120, 128, 138), 1.5f))
            {
                g.FillRectangle(sidewalkBrush, x1, y1 - 18, w, 12);
                for (int sx = x1; sx < x2; sx += 90)
                {
                    g.DrawLine(jointPen, sx, y1 - 18, sx, y1 - 6);
                }
                g.FillRectangle(light.Daylight < 0.4f ? Brushes.DimGray : Brushes.Silver, x1, y1 - 6, w, 6);
            }

            // 2. Dark charcoal asphalt gradient (darker & glossier when wet from rain)
            bool isWet = weather == WeatherMode.Rain;
            Color roadTop = LightingState.LerpColor(Color.FromArgb(24, 28, 36), Color.FromArgb(52, 56, 64), light.Daylight);
            Color roadBot = LightingState.LerpColor(Color.FromArgb(16, 20, 26), Color.FromArgb(36, 39, 45), light.Daylight);

            if (isWet)
            {
                roadTop = Color.FromArgb((int)(roadTop.R * 0.72f), (int)(roadTop.G * 0.76f), (int)(roadTop.B * 0.85f));
                roadBot = Color.FromArgb((int)(roadBot.R * 0.72f), (int)(roadBot.G * 0.76f), (int)(roadBot.B * 0.85f));
            }

            using (LinearGradientBrush asphaltBrush = new LinearGradientBrush(
                new Point(x1, y1), new Point(x1, y2), roadTop, roadBot))
            {
                g.FillRectangle(asphaltBrush, x1, y1, w, h);
            }

            // Subtle asphalt grain speckles
            using (SolidBrush grainLight = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
            using (SolidBrush grainDark = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
            {
                for (int gx = x1 + 12; gx < x2; gx += 37)
                {
                    g.FillRectangle(grainLight, gx, y1 + (gx * 13) % (h - 10) + 5, 2, 2);
                    g.FillRectangle(grainDark, gx + 15, y1 + (gx * 29) % (h - 10) + 5, 3, 2);
                }
            }

            // Snow slush accumulation along road edges in Snow mode
            if (weather == WeatherMode.Snow)
            {
                using (SolidBrush slush = new SolidBrush(Color.FromArgb(195, 232, 240, 248)))
                {
                    g.FillRectangle(slush, x1, y1, w, 7);
                    g.FillRectangle(slush, x1, y2 - 7, w, 7);
                }
            }

            // 3. Road edge lines & bottom curb
            using (Pen edgeLinePen = new Pen(Color.FromArgb(215, 220, 226), 2.5f))
            {
                g.DrawLine(edgeLinePen, x1, y1 + 8, x2, y1 + 8);
                g.DrawLine(edgeLinePen, x1, y2 - 8, x2, y2 - 8);
            }
            g.FillRectangle(light.Daylight < 0.4f ? Brushes.DimGray : Brushes.DarkGray, x1, y2, w, 6);

            // DDA top and bottom road borders
            DdaDrawer.DrawLineDDA(g, Outline, x1, y1, x2, y1, 2.5f);
            DdaDrawer.DrawLineDDA(g, Outline, x1, y2, x2, y2, 2.5f);
        }

        // Vertically inverted, shimmering reflections on wet / night asphalt
        public void DrawWetReflections(int roadTopY, int crosswalkX, bool isPedestrianGreen,
                                       LightingState light, WeatherMode weather, float animTime, PaintEventArgs e)
        {
            float wetness = weather == WeatherMode.Rain ? 1.0f : (light.NightFactor * 0.55f);
            if (wetness <= 0.05f) return;

            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int[] lampXs = { 232, 1022, 1624 };
            int baseAlpha = (int)(75 * wetness);

            foreach (int lx in lampXs)
            {
                float rx = lx + 38f;
                using (LinearGradientBrush lampRef = new LinearGradientBrush(
                    new PointF(rx, roadTopY + 4), new PointF(rx, roadTopY + 135),
                    Color.FromArgb(baseAlpha, 255, 238, 140), Color.FromArgb(0, 255, 238, 140)))
                {
                    // Rippling horizontal reflection bands
                    for (int row = 0; row < 12; row++)
                    {
                        float ry = roadTopY + 8 + row * 10f;
                        float rw = 24f + row * 2.2f;
                        float shift = (float)Math.Sin(animTime * 5.0 + row * 1.3 + lx) * 3.5f;
                        g.FillEllipse(lampRef, rx - rw / 2f + shift, ry, rw, 6f);
                    }
                }
            }

            // Crosswalk signal reflection shimmer
            float sigX = crosswalkX + 104f;
            Color sigCol = isPedestrianGreen ? Color.FromArgb(60, 240, 100) : Color.FromArgb(250, 65, 65);
            using (SolidBrush sigRef = new SolidBrush(Color.FromArgb((int)(85 * wetness), sigCol)))
            {
                for (int row = 0; row < 8; row++)
                {
                    float ry = roadTopY + 6 + row * 8f;
                    float shift = (float)Math.Cos(animTime * 6.0 + row) * 2.5f;
                    g.FillEllipse(sigRef, sigX - 10f + shift, ry, 20f, 5f);
                }
            }

            g.SmoothingMode = oldMode;
        }

        public void DrawPath(int x1, int y1, int x2, int y2, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = x2 - x1;
            int h = y2 - y1;

            Color grassTop = LightingState.LerpColor(Color.FromArgb(28, 62, 42), Color.FromArgb(116, 186, 102), light.Daylight);
            grassTop = LightingState.LerpColor(grassTop, Color.FromArgb(124, 152, 76), light.SunsetGlow);

            Color grassBot = LightingState.LerpColor(Color.FromArgb(18, 44, 30), Color.FromArgb(84, 154, 74), light.Daylight);
            grassBot = LightingState.LerpColor(grassBot, Color.FromArgb(88, 118, 56), light.SunsetGlow);

            if (weather == WeatherMode.Snow)
            {
                grassTop = LightingState.LerpColor(Color.FromArgb(165, 182, 205), Color.FromArgb(232, 240, 248), light.Daylight);
                grassBot = LightingState.LerpColor(Color.FromArgb(145, 165, 190), Color.FromArgb(212, 224, 236), light.Daylight);
            }

            Color tuftCol = LightingState.LerpColor(Color.FromArgb(14, 36, 24), Color.FromArgb(68, 134, 60), light.Daylight);

            using (LinearGradientBrush grassBrush = new LinearGradientBrush(
                new Point(x1, y1), new Point(x1, y2), grassTop, grassBot))
            {
                g.FillRectangle(grassBrush, x1, y1, w, h);
            }

            if (weather != WeatherMode.Snow)
            {
                using (Pen tuftPen = new Pen(tuftCol, 1.8f))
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
        }

        public void DrawMarkers(int x, int y, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int markerWidth = 140;
            int markerHeight = 16;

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

    // Glass-and-Steel Bus Shelter along the sidewalk
    internal class BusStopShelter
    {
        private static readonly Color Outline = Color.FromArgb(44, 48, 56);

        public void Draw(float centerX, float groundY, LightingState light, bool isRequested, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float w = 54f;
            float h = 76f;
            float left = centerX - w / 2f;
            float top = groundY - h;

            using (SolidBrush frameBrush = new SolidBrush(Color.FromArgb(52, 62, 76)))
            using (SolidBrush glassBrush = new SolidBrush(Color.FromArgb(85, 185, 226, 250)))
            using (SolidBrush roofBrush = new SolidBrush(Color.FromArgb(42, 52, 66)))
            using (SolidBrush benchBrush = new SolidBrush(Color.FromArgb(165, 110, 62)))
            using (SolidBrush signBrush = new SolidBrush(isRequested ? Color.FromArgb(245, 175, 45) : Color.FromArgb(48, 128, 210)))
            using (Pen glarePen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.8f))
            using (Pen pen = new Pen(Outline, 1.8f))
            {
                // Back glass wall
                g.FillRectangle(glassBrush, left + 3, top + 6, w - 6, h - 8);
                g.DrawLine(glarePen, left + 8, top + h - 10, left + w - 10, top + 12);

                // Steel support posts
                g.FillRectangle(frameBrush, left, top + 4, 4, h - 4);
                g.FillRectangle(frameBrush, left + w - 4, top + 4, 4, h - 4);
                DdaDrawer.DrawRectDDA(g, Outline, left, top + 4, w, h - 4, 1.8f);

                // Waiting bench inside shelter
                g.FillRectangle(benchBrush, left + 7, groundY - 16, w - 14, 4);
                g.DrawRectangle(pen, left + 7, groundY - 16, w - 14, 4);

                // Sloped shelter canopy roof
                PointF[] roof =
                {
                    new PointF(left - 5, top + 5),
                    new PointF(left + w + 5, top + 5),
                    new PointF(left + w + 1, top - 2),
                    new PointF(left - 1, top - 2)
                };
                g.FillPolygon(roofBrush, roof);
                g.DrawPolygon(pen, roof);

                // Bus Stop Sign Post on the right side
                float postX = left + w + 8;
                g.FillRectangle(frameBrush, postX - 1.5f, groundY - 88, 3, 88);
                g.FillEllipse(signBrush, postX - 8, groundY - 96, 16, 16);
                g.DrawEllipse(pen, postX - 8, groundY - 96, 16, 16);

                if (isRequested)
                {
                    using (SolidBrush pulseGlow = new SolidBrush(Color.FromArgb(95, 255, 200, 60)))
                    {
                        g.FillEllipse(pulseGlow, postX - 13, groundY - 101, 26, 26);
                    }
                }
            }

            g.SmoothingMode = oldMode;
        }
    }

    // Live Pedestrian Traffic Signal + Animated Pedestrians + Bus Stop Boarding Character
    internal class CrosswalkScene
    {
        private static readonly Color Outline = Color.FromArgb(45, 48, 56);

        public void Draw(int crosswalkX, int crosswalkWidth, int topSidewalkY, int bottomGrassY,
                         bool isGreen, float walkT, bool reverseDirection,
                         bool busStopRequested, bool userBoardedBus, float animTime, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawPedestrianSignal(g, crosswalkX + crosswalkWidth + 14, topSidewalkY, isGreen);

            float s = walkT * walkT * (3f - 2f * walkT);
            float limbAngle = isGreen && walkT > 0.01f && walkT < 0.99f
                ? (float)Math.Sin(walkT * Math.PI * 10.0) * 24f
                : 0f;

            // 1. Custom User Pedestrian: either waiting/waving at Bus Stop (x=676) or crossing at crosswalk
            if (!userBoardedBus)
            {
                if (busStopRequested)
                {
                    // Standing at the Bus Stop shelter (x = 676), facing the approaching bus and waving!
                    float waveAngle = -135f + (float)Math.Sin(animTime * 9.0) * 22f;
                    DrawUserPedestrian(g, 676f, topSidewalkY, facingRight: false, scale: 1.06f,
                        limbAngle: 0f, armOverrideAngle: waveAngle);
                }
                else
                {
                    float userLeftX = crosswalkX - 42f;
                    float userRightX = crosswalkX + crosswalkWidth + 12f;
                    float uStartX = reverseDirection ? userRightX : userLeftX;
                    float uEndX = reverseDirection ? userLeftX : userRightX;
                    float uStartY = reverseDirection ? bottomGrassY + 12f : topSidewalkY;
                    float uEndY = reverseDirection ? topSidewalkY : bottomGrassY + 12f;
                    float uX = uStartX + (uEndX - uStartX) * s;
                    float uY = uStartY + (uEndY - uStartY) * s;

                    DrawUserPedestrian(g, uX, uY, facingRight: !reverseDirection, scale: 1.06f,
                        limbAngle: limbAngle, armOverrideAngle: null);
                }
            }

            // 2. Other pedestrians crossing at the crosswalk
            float leftSideX = crosswalkX - 16f;
            float rightSideX = crosswalkX + crosswalkWidth + 36f;

            float p1StartX = reverseDirection ? rightSideX : leftSideX;
            float p1EndX = reverseDirection ? leftSideX : rightSideX;
            float p1StartY = reverseDirection ? bottomGrassY + 12f : topSidewalkY;
            float p1EndY = reverseDirection ? topSidewalkY : bottomGrassY + 12f;
            float p1X = p1StartX + (p1EndX - p1StartX) * s;
            float p1Y = p1StartY + (p1EndY - p1StartY) * s;

            DrawPedestrian(g, p1X, p1Y, !reverseDirection, 1.0f, -limbAngle * 0.9f,
                shirtColor: Color.FromArgb(62, 130, 205), pantsColor: Color.FromArgb(46, 56, 74),
                hairColor: Color.FromArgb(58, 42, 30), hasBackpack: true);

            float p2StartX = reverseDirection ? leftSideX - 16f : rightSideX;
            float p2EndX = reverseDirection ? rightSideX : leftSideX - 16f;
            float p2StartY = reverseDirection ? topSidewalkY : bottomGrassY + 12f;
            float p2EndY = reverseDirection ? bottomGrassY + 12f : topSidewalkY;
            float p2X = p2StartX + (p2EndX - p2StartX) * s;
            float p2Y = p2StartY + (p2EndY - p2StartY) * s;
            bool p2FacingRight = reverseDirection;

            DrawPedestrian(g, p2X, p2Y, p2FacingRight, 1.0f, -limbAngle,
                shirtColor: Color.FromArgb(220, 92, 82), pantsColor: Color.FromArgb(48, 58, 76),
                hairColor: Color.FromArgb(95, 52, 34), hasBackpack: false);

            DrawPedestrian(g, p2X + (p2FacingRight ? -18f : 18f), p2Y, p2FacingRight, 0.76f, limbAngle * 1.15f,
                shirtColor: Color.FromArgb(242, 190, 65), pantsColor: Color.FromArgb(58, 88, 128),
                hairColor: Color.FromArgb(52, 38, 28), hasBackpack: true);

            g.SmoothingMode = oldMode;
        }

        private void DrawPedestrianSignal(Graphics g, float x, float groundY, bool isGreen)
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
            using (SolidBrush redOn = new SolidBrush(Color.FromArgb(250, 62, 62)))
            using (SolidBrush redOff = new SolidBrush(Color.FromArgb(75, 28, 28)))
            using (SolidBrush greenOuterGlow = new SolidBrush(Color.FromArgb(55, 65, 255, 110)))
            using (SolidBrush greenInnerGlow = new SolidBrush(Color.FromArgb(125, 80, 255, 125)))
            using (SolidBrush greenOn = new SolidBrush(Color.FromArgb(55, 235, 95)))
            using (SolidBrush greenOff = new SolidBrush(Color.FromArgb(30, 64, 40)))
            using (Pen borderPen = new Pen(Outline, 1.8f))
            {
                g.FillRectangle(Brushes.Gray, x - 5, groundY - 6, 10, 6);
                g.DrawLine(postPen, x, groundY - 4, x, boxY + boxH);

                g.FillRectangle(housingBrush, boxX, boxY, boxW, boxH);
                g.DrawRectangle(borderPen, boxX, boxY, boxW, boxH);

                g.FillRectangle(visorBrush, boxX - 2, boxY + 3, boxW + 4, 3);
                g.FillRectangle(visorBrush, boxX - 2, boxY + 21, boxW + 4, 3);

                if (!isGreen)
                {
                    g.FillEllipse(redOuterGlow, x - 14f, boxY - 1f, 28f, 28f);
                    g.FillEllipse(redInnerGlow, x - 9f, boxY + 4f, 18f, 18f);
                    g.FillEllipse(redOn, x - 6f, boxY + 7f, 12f, 12f);
                    g.FillEllipse(greenOff, x - 6f, boxY + 25f, 12f, 12f);
                }
                else
                {
                    g.FillEllipse(redOff, x - 6f, boxY + 7f, 12f, 12f);
                    g.FillEllipse(greenOuterGlow, x - 14f, boxY + 17f, 28f, 28f);
                    g.FillEllipse(greenInnerGlow, x - 9f, boxY + 22f, 18f, 18f);
                    g.FillEllipse(greenOn, x - 6f, boxY + 25f, 12f, 12f);
                }
            }
        }

        // Renders your custom character seated inside the bus window
        public static void DrawSeatedUserInBus(Graphics g, float animTime)
        {
            float wave = -125f + (float)Math.Sin(animTime * 8.0) * 18f;
            DrawUserPedestrian(g, 0f, 0f, facingRight: true, scale: 1.0f, limbAngle: 0f,
                armOverrideAngle: wave, drawLegs: false);
        }

        // Custom Pedestrian modeled after user photo (beige 'S' hoodie, tortoiseshell sunglasses, curly hair, black backpack)
        public static void DrawUserPedestrian(Graphics g, float x, float groundY, bool facingRight, float scale,
                                              float limbAngle, float? armOverrideAngle = null, bool drawLegs = true)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, groundY);
            g.ScaleTransform(facingRight ? scale : -scale, scale);

            using (SolidBrush contactShadow = new SolidBrush(Color.FromArgb(75, 20, 25, 30)))
            using (SolidBrush skinBrush = new SolidBrush(Color.FromArgb(238, 194, 158)))
            using (SolidBrush hairBrush = new SolidBrush(Color.FromArgb(30, 28, 34)))
            using (SolidBrush hoodieBrush = new SolidBrush(Color.FromArgb(206, 190, 166)))
            using (SolidBrush hoodShadeBrush = new SolidBrush(Color.FromArgb(182, 166, 142)))
            using (SolidBrush undershirtBrush = new SolidBrush(Color.FromArgb(155, 164, 174)))
            using (SolidBrush packBrush = new SolidBrush(Color.FromArgb(28, 30, 36)))
            using (SolidBrush strapBrush = new SolidBrush(Color.FromArgb(36, 38, 46)))
            using (SolidBrush pantsBrush = new SolidBrush(Color.FromArgb(42, 48, 62)))
            using (SolidBrush shoeBrush = new SolidBrush(Color.FromArgb(34, 36, 42)))
            using (SolidBrush soleBrush = new SolidBrush(Color.FromArgb(235, 238, 242)))
            using (SolidBrush lensBrush = new SolidBrush(Color.FromArgb(52, 26, 22)))
            using (SolidBrush frameBrush = new SolidBrush(Color.FromArgb(84, 42, 30)))
            using (Pen stringPen = new Pen(Color.FromArgb(238, 232, 220), 1.2f))
            using (Pen dRingPen = new Pen(Color.FromArgb(165, 172, 182), 1.1f))
            using (Pen pen = new Pen(Outline, 1.7f))
            {
                if (drawLegs)
                {
                    g.FillEllipse(contactShadow, -11, -3, 22, 6);

                    GraphicsState backLeg = g.Save();
                    g.TranslateTransform(0, -25);
                    g.RotateTransform(-limbAngle);
                    g.FillRectangle(pantsBrush, -2.4f, 0, 4.8f, 22);
                    g.DrawRectangle(pen, -2.4f, 0, 4.8f, 22);
                    g.FillRectangle(shoeBrush, -2.4f, 19.5f, 7f, 4.5f);
                    g.FillRectangle(soleBrush, -2.4f, 22.8f, 7f, 1.4f);
                    g.Restore(backLeg);

                    GraphicsState frontLeg = g.Save();
                    g.TranslateTransform(0, -25);
                    g.RotateTransform(limbAngle);
                    g.FillRectangle(pantsBrush, -2.4f, 0, 4.8f, 22);
                    g.DrawRectangle(pen, -2.4f, 0, 4.8f, 22);
                    g.FillRectangle(shoeBrush, -2.4f, 19.5f, 7f, 4.5f);
                    g.FillRectangle(soleBrush, -2.4f, 22.8f, 7f, 1.4f);
                    g.Restore(frontLeg);
                }

                // Black backpack on back
                g.FillRectangle(packBrush, -11.5f, -50f, 6.5f, 21f);
                g.DrawRectangle(pen, -11.5f, -50f, 6.5f, 21f);

                // Beige hoodie torso
                g.FillRectangle(hoodieBrush, -6.5f, -51f, 13f, 27f);
                g.DrawRectangle(pen, -6.5f, -51f, 13f, 27f);

                // Bunched hood behind neck + grey undershirt peek
                g.FillEllipse(hoodShadeBrush, -8.5f, -54.5f, 10.5f, 6.5f);
                g.DrawEllipse(pen, -8.5f, -54.5f, 10.5f, 6.5f);
                g.FillPie(undershirtBrush, 0.2f, -52.5f, 5.2f, 4.5f, 0, 180);

                // Hoodie drawstrings
                g.DrawLine(stringPen, 2.2f, -49f, 2.0f, -38f);
                g.DrawLine(stringPen, 4.4f, -49f, 4.6f, -39f);

                // White Gothic 'S' chest logo (un-mirrored so it reads cleanly in either direction)
                GraphicsState logoState = g.Save();
                g.TranslateTransform(2.5f, -33.5f);
                if (!facingRight)
                    g.ScaleTransform(-1f, 1f);

                using (Pen logoOutline = new Pen(Color.FromArgb(40, 40, 44), 2.3f))
                using (Pen logoFill = new Pen(Color.FromArgb(248, 248, 246), 1.3f))
                using (Pen arcTextPen = new Pen(Color.FromArgb(45, 45, 50), 1.0f))
                {
                    g.DrawArc(arcTextPen, -3.2f, -6.2f, 6.4f, 3.5f, 195, 150);

                    PointF[] sPts =
                    {
                        new PointF( 2.0f, -3.2f),
                        new PointF(-1.8f, -3.2f),
                        new PointF(-2.0f, -0.4f),
                        new PointF( 2.0f,  0.4f),
                        new PointF( 1.8f,  3.2f),
                        new PointF(-2.0f,  3.2f)
                    };
                    g.DrawLines(logoOutline, sPts);
                    g.DrawLines(logoFill, sPts);
                }
                g.Restore(logoState);

                // Black backpack shoulder strap + D-ring
                g.FillRectangle(strapBrush, -3.8f, -51f, 3.6f, 22f);
                g.DrawRectangle(dRingPen, -3.4f, -43.5f, 2.8f, 2.5f);

                // Swinging or waving beige hoodie arm
                GraphicsState armState = g.Save();
                g.TranslateTransform(-1.5f, -46.5f);
                g.RotateTransform(armOverrideAngle ?? (-limbAngle * 0.85f));
                g.FillRectangle(hoodieBrush, -2.5f, 0, 5.2f, 15.5f);
                g.DrawRectangle(pen, -2.5f, 0, 5.2f, 15.5f);
                g.FillEllipse(skinBrush, -2.4f, 14.5f, 5f, 5f);
                g.Restore(armState);

                // Head
                g.FillEllipse(skinBrush, -6.5f, -65.5f, 14f, 14f);
                g.DrawEllipse(pen, -6.5f, -65.5f, 14f, 14f);

                // Curly dark hair
                g.FillEllipse(hairBrush, -7.8f, -62.5f, 5.2f, 5.5f);
                g.FillEllipse(hairBrush, -6.5f, -66.5f, 6.2f, 5.8f);
                g.FillEllipse(hairBrush, -2.2f, -68.0f, 6.8f, 6.0f);
                g.FillEllipse(hairBrush,  2.2f, -67.0f, 6.2f, 5.5f);
                g.FillEllipse(hairBrush,  5.0f, -64.5f, 4.2f, 4.2f);

                // Tortoiseshell sunglasses + glare
                using (Pen templePen = new Pen(frameBrush, 1.6f))
                using (Pen lensGlare = new Pen(Color.FromArgb(145, 255, 220, 200), 1.0f))
                {
                    g.DrawLine(templePen, -1.5f, -59.8f, 2.2f, -59.8f);
                    g.FillRectangle(frameBrush, 1.8f, -61.8f, 6.4f, 4.5f);
                    g.FillRectangle(lensBrush, 2.4f, -61.2f, 5.2f, 3.3f);
                    g.DrawLine(lensGlare, 3.0f, -58.6f, 5.2f, -60.6f);
                }

                // Bright smile
                using (Pen smileBorder = new Pen(Color.FromArgb(115, 58, 52), 1.0f))
                {
                    g.FillPie(Brushes.White, 1.6f, -57.6f, 5.6f, 4.2f, 0, 180);
                    g.DrawPie(smileBorder, 1.6f, -57.6f, 5.6f, 4.2f, 0, 180);
                }
            }

            g.Restore(saved);
        }

        private void DrawPedestrian(Graphics g, float x, float groundY, bool facingRight, float scale,
                                    float limbAngle, Color shirtColor, Color pantsColor, Color hairColor, bool hasBackpack)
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
                g.FillEllipse(contactShadow, -10, -3, 20, 6);

                GraphicsState backLeg = g.Save();
                g.TranslateTransform(0, -25);
                g.RotateTransform(-limbAngle);
                g.FillRectangle(pantsBrush, -2.2f, 0, 4.5f, 22);
                g.DrawRectangle(pen, -2.2f, 0, 4.5f, 22);
                g.FillRectangle(shoeBrush, -2.2f, 20, 6.5f, 4);
                g.Restore(backLeg);

                GraphicsState frontLeg = g.Save();
                g.TranslateTransform(0, -25);
                g.RotateTransform(limbAngle);
                g.FillRectangle(pantsBrush, -2.2f, 0, 4.5f, 22);
                g.DrawRectangle(pen, -2.2f, 0, 4.5f, 22);
                g.FillRectangle(shoeBrush, -2.2f, 20, 6.5f, 4);
                g.Restore(frontLeg);

                if (hasBackpack)
                {
                    g.FillRectangle(packBrush, -10, -48, 5, 18);
                    g.DrawRectangle(pen, -10, -48, 5, 18);
                }

                g.FillRectangle(shirtBrush, -6, -50, 12, 26);
                g.DrawRectangle(pen, -6, -50, 12, 26);

                GraphicsState armState = g.Save();
                g.TranslateTransform(0, -46);
                g.RotateTransform(-limbAngle * 0.85f);
                g.FillRectangle(shirtBrush, -2.5f, 0, 5, 15);
                g.DrawRectangle(pen, -2.5f, 0, 5, 15);
                g.FillEllipse(skinBrush, -2.5f, 14, 5, 5);
                g.Restore(armState);

                g.FillEllipse(skinBrush, -6, -64, 13, 13);
                g.DrawEllipse(pen, -6, -64, 13, 13);
                g.FillPie(hairBrush, -6.5f, -65.5f, 14, 11, 175, 190);
                g.FillEllipse(Brushes.Black, 2.5f, -59f, 2.2f, 2.2f);
            }

            g.Restore(saved);
        }
    }

    // Sky (24h continuous gradient + overcast weather tint) + Sun/Moon Arc + Lens Flare + Bezier Clouds & Birds
    internal class Sky
    {
        public void DrawSky(int x, int topY, int bottomY, int width, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            int height = bottomY - topY;
            if (height <= 0) return;

            float t0 = Math.Max(0.01f, Math.Min(0.90f, (0f - topY) / height));
            float tMid = t0 + (1f - t0) * 0.55f;

            // Blend smoothly across Night -> Day -> Sunset
            Color dayTop = Color.FromArgb(88, 156, 224);
            Color dayMid = Color.FromArgb(135, 192, 240);
            Color dayBot = Color.FromArgb(182, 224, 252);

            Color sunTop = Color.FromArgb(46, 62, 118);
            Color sunMid = Color.FromArgb(214, 108, 96);
            Color sunBot = Color.FromArgb(255, 192, 108);

            Color ngtTop = Color.FromArgb(12, 20, 44);
            Color ngtMid = Color.FromArgb(22, 36, 68);
            Color ngtBot = Color.FromArgb(34, 54, 94);

            Color cTop = LightingState.LerpColor(LightingState.LerpColor(ngtTop, dayTop, light.Daylight), sunTop, light.SunsetGlow);
            Color cMid = LightingState.LerpColor(LightingState.LerpColor(ngtMid, dayMid, light.Daylight), sunMid, light.SunsetGlow);
            Color cBot = LightingState.LerpColor(LightingState.LerpColor(ngtBot, dayBot, light.Daylight), sunBot, light.SunsetGlow);

            // Overcast atmospheric tint during Rain or Snow
            if (weather != WeatherMode.Clear)
            {
                Color overcast = weather == WeatherMode.Rain
                    ? Color.FromArgb(72, 84, 102)
                    : Color.FromArgb(165, 180, 202);
                cTop = LightingState.LerpColor(cTop, overcast, 0.52f);
                cMid = LightingState.LerpColor(cMid, overcast, 0.48f);
                cBot = LightingState.LerpColor(cBot, overcast, 0.45f);
            }

            using (LinearGradientBrush skyGrad = new LinearGradientBrush(
                new Point(x, topY), new Point(x, bottomY), Color.Black, Color.White))
            {
                skyGrad.WrapMode = WrapMode.TileFlipXY;
                skyGrad.InterpolationColors = new ColorBlend
                {
                    Positions = new[] { 0f, t0, tMid, 1f },
                    Colors = new[] { cTop, cTop, cMid, cBot }
                };

                e.Graphics.FillRectangle(skyGrad, x, topY, width, height);
            }
        }

        public void DrawCelestialBody(RectangleF win, float animTime, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 1. Twinkling stars at night (when clear)
            if (light.NightFactor > 0.15f && weather == WeatherMode.Clear)
            {
                int[,] starOffsets =
                {
                    { 80, 55 }, { 240, 48 }, { 360, 110 }, { 520, 62 }, { 690, 130 },
                    { 840, 45 }, { 990, 95 }, { 1130, 55 }, { 1260, 120 }, { 440, 195 }
                };

                for (int i = 0; i < starOffsets.GetLength(0); i++)
                {
                    float pulse = 0.65f + 0.35f * (float)Math.Sin(animTime * 3.5f + i * 1.4f);
                    int alpha = (int)(light.NightFactor * (140 + 115 * pulse));
                    float r = (i % 3 == 0 ? 3.2f : 2.2f) * (0.85f + 0.15f * pulse);
                    using (SolidBrush starBrush = new SolidBrush(Color.FromArgb(alpha, 255, 252, 225)))
                    {
                        FillCircleImplicit(g, starBrush, win.Left + starOffsets[i, 0], starOffsets[i, 1], r);
                    }
                }
            }

            // 2. Moon traveling along its night sky arc
            if (light.NightFactor > 0.05f)
            {
                float moonX = win.Left + 140f + light.MoonArcT * Math.Max(600f, win.Width - 280f);
                float moonY = 320f - (float)Math.Sin(light.MoonArcT * Math.PI) * 185f;
                int moonR = 60;
                int mAlpha = (int)(255 * Math.Min(1f, light.NightFactor * 1.3f));

                using (SolidBrush outerHalo = new SolidBrush(Color.FromArgb((int)(32 * light.NightFactor), 200, 220, 255)))
                using (SolidBrush innerHalo = new SolidBrush(Color.FromArgb((int)(70 * light.NightFactor), 215, 232, 255)))
                using (SolidBrush moonRim = new SolidBrush(Color.FromArgb(mAlpha, 205, 215, 235)))
                using (SolidBrush moonBody = new SolidBrush(Color.FromArgb(mAlpha, 245, 246, 232)))
                using (SolidBrush craterBrush = new SolidBrush(Color.FromArgb(mAlpha, 215, 218, 208)))
                {
                    FillCircleImplicit(g, outerHalo, moonX, moonY, moonR + 36);
                    FillCircleImplicit(g, innerHalo, moonX, moonY, moonR + 16);
                    FillCircleImplicit(g, moonRim, moonX, moonY, moonR + 2);
                    FillCircleImplicit(g, moonBody, moonX, moonY, moonR);

                    FillCircleImplicit(g, craterBrush, moonX - 18, moonY - 12, 10);
                    FillCircleImplicit(g, craterBrush, moonX + 15, moonY + 13, 13);
                    FillCircleImplicit(g, craterBrush, moonX + 11, moonY - 20, 6.5f);
                }
            }

            // 3. Sun traveling along its daytime parabolic arc + diagonal Lens Flare
            float sunStrength = Math.Max(light.Daylight, light.SunsetGlow);
            if (sunStrength > 0.05f)
            {
                float sunX = win.Left + 140f + light.SunArcT * Math.Max(600f, win.Width - 280f);
                float sunY = 355f - (float)Math.Sin(light.SunArcT * Math.PI) * 205f;
                int radius = (int)(88 + 16 * light.SunsetGlow);

                Color haloOuter = LightingState.LerpColor(Color.FromArgb(40, 255, 240, 150), Color.FromArgb(55, 255, 145, 70), light.SunsetGlow);
                Color haloInner = LightingState.LerpColor(Color.FromArgb(85, 255, 230, 115), Color.FromArgb(100, 255, 175, 80), light.SunsetGlow);
                Color rimCol = LightingState.LerpColor(Color.FromArgb(255, 196, 45), Color.FromArgb(245, 120, 45), light.SunsetGlow);
                Color coreCol = LightingState.LerpColor(Color.FromArgb(255, 238, 88), Color.FromArgb(255, 195, 75), light.SunsetGlow);

                if (weather != WeatherMode.Clear)
                {
                    haloOuter = Color.FromArgb(22, haloOuter);
                    haloInner = Color.FromArgb(42, haloInner);
                }

                using (SolidBrush outerHalo = new SolidBrush(haloOuter))
                using (SolidBrush innerHalo = new SolidBrush(haloInner))
                using (SolidBrush rimBrush = new SolidBrush(rimCol))
                using (SolidBrush coreBrush = new SolidBrush(coreCol))
                using (SolidBrush rayBrush = new SolidBrush(Color.FromArgb(weather == WeatherMode.Clear ? 165 : 65, 255, 210, 75)))
                {
                    FillCircleImplicit(g, outerHalo, sunX, sunY, radius + 38);
                    FillCircleImplicit(g, innerHalo, sunX, sunY, radius + 18);
                    FillCircleImplicit(g, rimBrush, sunX, sunY, radius + 3);
                    FillCircleImplicit(g, coreBrush, sunX, sunY, radius);

                    for (int angle = 0; angle < 360; angle += 30)
                    {
                        double rad = angle * Math.PI / 180.0;
                        double perp = rad + Math.PI / 2.0;

                        float rIn = radius + 8f;
                        float rOut = radius + (angle % 60 == 0 ? 38f : 26f);

                        PointF p1 = new PointF(sunX + (float)(rIn * Math.Cos(rad) - 3.5 * Math.Cos(perp)),
                                               sunY + (float)(rIn * Math.Sin(rad) - 3.5 * Math.Sin(perp)));
                        PointF p2 = new PointF(sunX + (float)(rIn * Math.Cos(rad) + 3.5 * Math.Cos(perp)),
                                               sunY + (float)(rIn * Math.Sin(rad) + 3.5 * Math.Sin(perp)));
                        PointF tip = new PointF(sunX + (float)(rOut * Math.Cos(rad)),
                                                sunY + (float)(rOut * Math.Sin(rad)));

                        g.FillPolygon(rayBrush, new[] { p1, p2, tip });
                    }
                }

                // Translucent diagonal sun lens-flare discs when sky is clear
                if (weather == WeatherMode.Clear)
                {
                    float cx = win.Left + win.Width * 0.52f;
                    float cy = win.Top + win.Height * 0.45f;
                    float[] flareTs = { 0.35f, 0.62f, 0.95f, 1.28f };
                    float[] flareRs = { 18f, 11f, 26f, 15f };
                    Color[] flareCols =
                    {
                        Color.FromArgb(26, 255, 235, 165),
                        Color.FromArgb(32, 185, 235, 255),
                        Color.FromArgb(22, 255, 195, 145),
                        Color.FromArgb(28, 220, 245, 200)
                    };

                    for (int i = 0; i < flareTs.Length; i++)
                    {
                        float fx = sunX + (cx - sunX) * flareTs[i];
                        float fy = sunY + (cy - sunY) * flareTs[i];
                        using (SolidBrush fb = new SolidBrush(flareCols[i]))
                        {
                            FillCircleImplicit(g, fb, fx, fy, flareRs[i]);
                        }
                    }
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

        public void DrawCloud(int x1, int y1, int x2, int y2, LightingState light, WeatherMode weather, PaintEventArgs e)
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

            Color topCol = LightingState.LerpColor(
                LightingState.LerpColor(Color.FromArgb(66, 84, 122), Color.FromArgb(255, 255, 255), light.Daylight),
                Color.FromArgb(255, 224, 195), light.SunsetGlow);
            Color botCol = LightingState.LerpColor(
                LightingState.LerpColor(Color.FromArgb(44, 58, 88), Color.FromArgb(228, 239, 250), light.Daylight),
                Color.FromArgb(215, 160, 172), light.SunsetGlow);
            Color outlineCol = LightingState.LerpColor(Color.FromArgb(52, 68, 102), Color.FromArgb(185, 212, 236), light.Daylight);

            if (weather == WeatherMode.Rain)
            {
                topCol = Color.FromArgb(118, 128, 144);
                botCol = Color.FromArgb(84, 92, 108);
                outlineCol = Color.FromArgb(64, 72, 86);
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(p1, new Point(x1, y1), new Point(x1 + width / 4, y1), p2);
                path.AddBezier(p2, new Point(x1 + width / 3, y1 - height), new Point(x1 + 2 * width / 3, y1 - height), p3);
                path.AddBezier(p3, new Point(x2 - width / 4, y1), new Point(x2, y1), p4);
                path.AddBezier(p4, new Point(x2 - width / 5, y1 + height / 2 + 12),
                                   new Point(x1 + width / 5, y1 + height / 2 + 12), p1);

                GraphicsState saved = g.Save();
                g.TranslateTransform(0, 7f);
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(95, 30, 42, 62)))
                {
                    g.FillPath(shadowBrush, path);
                }
                g.Restore(saved);

                using (LinearGradientBrush cloudGrad = new LinearGradientBrush(
                    new Point(x1, y1 - height - 4), new Point(x1, y1 + height / 2 + 16), topCol, botCol))
                using (Pen outlinePen = new Pen(outlineCol, 1.8f))
                {
                    cloudGrad.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(cloudGrad, path);
                    g.DrawPath(outlinePen, path);
                }
            }

            g.SmoothingMode = oldMode;
        }

        // Flock of distant flying birds drawn with parametric Bezier wing curves
        public void DrawBirds(float baseX, float animTime, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            if (light.NightFactor > 0.55f || weather != WeatherMode.Clear) return;

            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float[,] offsets =
            {
                { 0f, 0f, 1.0f },
                { -32f, -16f, 0.85f },
                { -60f, 12f, 0.80f },
                { 28f, -22f, 0.90f },
                { 54f, -8f, 0.75f }
            };

            Color birdColor = LightingState.LerpColor(Color.FromArgb(52, 68, 92), Color.FromArgb(65, 45, 68), light.SunsetGlow);

            using (Pen wingPen = new Pen(birdColor, 2.2f))
            {
                wingPen.StartCap = LineCap.Round;
                wingPen.EndCap = LineCap.Round;

                for (int i = 0; i < offsets.GetLength(0); i++)
                {
                    float bx = baseX + offsets[i, 0];
                    float by = 115f + offsets[i, 1] + (float)Math.Sin(animTime * 2.2f + i) * 4f;
                    float s = offsets[i, 2];
                    float flap = (float)Math.Sin(animTime * 7.5f + i * 1.1f) * 7f * s;

                    using (GraphicsPath wings = new GraphicsPath())
                    {
                        wings.AddBezier(
                            new PointF(bx, by),
                            new PointF(bx - 5f * s, by - 8f * s - flap * 0.4f),
                            new PointF(bx - 11f * s, by - 7f * s + flap),
                            new PointF(bx - 16f * s, by - 2f * s + flap));

                        wings.AddBezier(
                            new PointF(bx, by),
                            new PointF(bx + 5f * s, by - 8f * s - flap * 0.4f),
                            new PointF(bx + 11f * s, by - 7f * s + flap),
                            new PointF(bx + 16f * s, by - 2f * s + flap));

                        g.DrawPath(wingPen, wings);
                    }
                }
            }

            g.SmoothingMode = oldMode;
        }
    }

    // Weather Overlay: Slanted DDA Rain Streaks + Splash Rings, or Drifting Implicit-Circle Snowflakes
    internal class WeatherEffects
    {
        public void Draw(RectangleF win, WeatherMode weather, float animTime, PaintEventArgs e)
        {
            if (weather == WeatherMode.Clear) return;

            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (weather == WeatherMode.Rain)
            {
                using (Pen rainPen = new Pen(Color.FromArgb(135, 195, 225, 255), 1.4f))
                using (Pen splashPen = new Pen(Color.FromArgb(110, 215, 235, 255), 1.1f))
                {
                    int dropCount = 135;
                    float spanW = win.Width + 180f;
                    float spanH = win.Height + 120f;

                    for (int i = 0; i < dropCount; i++)
                    {
                        float seedX = (i * 197.3f) % spanW;
                        float seedY = (i * 311.7f) % spanH;

                        float fall = (animTime * (680f + (i % 5) * 45f) + seedY) % spanH;
                        float drift = (animTime * 150f) % spanW;

                        float x = win.Left - 80f + ((seedX - drift + spanW) % spanW);
                        float y = win.Top - 40f + fall;

                        // Slanted raindrop streak
                        g.DrawLine(rainPen, x, y, x - 5f, y + 18f);
                    }

                    // Tiny splash rings hitting the road & sidewalk
                    for (int i = 0; i < 28; i++)
                    {
                        float phase = ((animTime * 2.6f) + i * 0.17f) % 1.0f;
                        float sx = win.Left + ((i * 263f) % Math.Max(200f, win.Width));
                        float sy = 795f + ((i * 79f) % 250f);
                        float rx = 2f + phase * 6f;
                        g.DrawEllipse(splashPen, sx - rx, sy - rx * 0.35f, rx * 2f, rx * 0.7f);
                    }
                }
            }
            else if (weather == WeatherMode.Snow)
            {
                using (SolidBrush snowBrush = new SolidBrush(Color.FromArgb(215, 248, 252, 255)))
                {
                    int flakeCount = 110;
                    float spanW = win.Width + 120f;
                    float spanH = win.Height + 80f;

                    for (int i = 0; i < flakeCount; i++)
                    {
                        float seedX = (i * 173.1f) % spanW;
                        float seedY = (i * 257.9f) % spanH;
                        float fall = (animTime * (65f + (i % 4) * 18f) + seedY) % spanH;
                        float sway = (float)Math.Sin(animTime * 2.2f + i) * 18f;

                        float x = win.Left - 40f + ((seedX + sway + spanW) % spanW);
                        float y = win.Top - 30f + fall;
                        float r = (i % 3 == 0) ? 3.5f : 2.3f;

                        FillCircleImplicit(g, snowBrush, x, y, r);
                    }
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
    }

    // Complete Street Lamps with parametric Bezier arms and volumetric warm light cones
    internal class StreetLamps
    {
        private static readonly Color PoleColor = Color.FromArgb(52, 58, 68);
        private static readonly Color Outline = Color.FromArgb(38, 42, 48);

        private static readonly int[] LampXs = { 232, 1022, 1624 };

        public void DrawLamps(int groundY, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (int x in LampXs)
            {
                DrawSingleLamp(g, x, groundY, light, weather);
            }

            g.SmoothingMode = oldMode;
        }

        private void DrawSingleLamp(Graphics g, float x, float groundY, LightingState light, WeatherMode weather)
        {
            float poleH = 148f;
            float topY = groundY - poleH;

            PointF p0 = new PointF(x, topY + 14f);
            PointF p1 = new PointF(x, topY - 22f);
            PointF p2 = new PointF(x + 26f, topY - 26f);
            PointF p3 = new PointF(x + 38f, topY - 6f);

            float lowLight = Math.Max(light.NightFactor, Math.Max(light.SunsetGlow * 0.7f, weather != WeatherMode.Clear ? 0.5f : 0f));
            int outerAlpha = (int)(55 + 140 * lowLight);
            int innerAlpha = (int)(70 + 145 * lowLight);

            float beamBottomY = groundY + 80f;
            PointF[] outerCone =
            {
                new PointF(p3.X - 7f, p3.Y + 4f),
                new PointF(p3.X + 7f, p3.Y + 4f),
                new PointF(p3.X + 64f, beamBottomY),
                new PointF(p3.X - 52f, beamBottomY)
            };
            PointF[] innerCone =
            {
                new PointF(p3.X - 4f, p3.Y + 4f),
                new PointF(p3.X + 4f, p3.Y + 4f),
                new PointF(p3.X + 34f, beamBottomY - 12f),
                new PointF(p3.X - 26f, beamBottomY - 12f)
            };

            using (LinearGradientBrush outerLight = new LinearGradientBrush(
                new PointF(p3.X, p3.Y), new PointF(p3.X, beamBottomY),
                Color.FromArgb(outerAlpha, 255, 238, 130), Color.FromArgb(0, 255, 238, 130)))
            using (LinearGradientBrush innerLight = new LinearGradientBrush(
                new PointF(p3.X, p3.Y), new PointF(p3.X, beamBottomY - 12f),
                Color.FromArgb(innerAlpha, 255, 248, 185), Color.FromArgb(0, 255, 248, 185)))
            {
                g.FillPolygon(outerLight, outerCone);
                g.FillPolygon(innerLight, innerCone);
            }

            using (SolidBrush poleBrush = new SolidBrush(PoleColor))
            using (SolidBrush highlightBrush = new SolidBrush(Color.FromArgb(95, 105, 120)))
            using (Pen outlinePen = new Pen(Outline, 1.8f))
            using (Pen armPen = new Pen(PoleColor, 4.2f))
            using (GraphicsPath armPath = new GraphicsPath())
            using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(outerAlpha, 255, 246, 165)))
            using (SolidBrush bulbBrush = new SolidBrush(Color.FromArgb(255, 250, 180)))
            {
                armPen.StartCap = LineCap.Round;
                armPen.EndCap = LineCap.Round;

                g.FillRectangle(poleBrush, x - 9f, groundY - 12f, 18f, 12f);
                g.DrawRectangle(outlinePen, x - 9f, groundY - 12f, 18f, 12f);
                g.FillRectangle(poleBrush, x - 5.5f, groundY - 24f, 11f, 12f);
                g.DrawRectangle(outlinePen, x - 5.5f, groundY - 24f, 11f, 12f);

                g.FillRectangle(poleBrush, x - 3f, topY, 6f, poleH - 24f);
                g.FillRectangle(highlightBrush, x - 1.5f, topY + 2f, 1.8f, poleH - 28f);
                g.DrawRectangle(outlinePen, x - 3f, topY, 6f, poleH - 24f);
                g.FillEllipse(poleBrush, x - 4.5f, topY - 7f, 9f, 9f);
                g.DrawEllipse(outlinePen, x - 4.5f, topY - 7f, 9f, 9f);

                armPath.AddBezier(p0, p1, p2, p3);
                g.DrawPath(armPen, armPath);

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

    // Foreground Props along the lower grass strip (Bushes via implicit circles, Park Benches, Fire Hydrants)
    internal class ForegroundProps
    {
        private static readonly Color Outline = Color.FromArgb(46, 52, 54);

        public void Draw(int topCurbY, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int[] hydrantXs = { 160, 960, 1590 };
            foreach (int hx in hydrantXs)
                DrawHydrant(g, hx, topCurbY + 34, light);

            int[] benchXs = { 560, 1240 };
            foreach (int bx in benchXs)
                DrawBench(g, bx, topCurbY + 46, light, weather);

            int[] bushXs = { 95, 675, 1145, 1465 };
            foreach (int bux in bushXs)
                DrawBush(g, bux, topCurbY + 42, light, weather);

            g.SmoothingMode = oldMode;
        }

        private void DrawHydrant(Graphics g, float x, float groundY, LightingState light)
        {
            float dim = 0.65f + 0.35f * light.Daylight;
            Color bodyRed = Color.FromArgb((int)(218 * dim), (int)(56 * dim), (int)(48 * dim));
            Color darkRed = Color.FromArgb((int)(168 * dim), (int)(38 * dim), (int)(32 * dim));

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(65, 15, 25, 18)))
            using (SolidBrush body = new SolidBrush(bodyRed))
            using (SolidBrush cap = new SolidBrush(darkRed))
            using (Pen pen = new Pen(Outline, 1.8f))
            {
                g.FillEllipse(shadow, x - 12, groundY - 3, 24, 6);
                g.FillRectangle(cap, x - 11, groundY - 21, 22, 5);
                g.DrawRectangle(pen, x - 11, groundY - 21, 22, 5);

                g.FillRectangle(body, x - 7, groundY - 26, 14, 24);
                g.DrawRectangle(pen, x - 7, groundY - 26, 14, 24);
                g.FillRectangle(cap, x - 9, groundY - 4, 18, 4);

                g.FillPie(body, x - 7, groundY - 33, 14, 14, 180, 180);
                g.DrawArc(pen, x - 7, groundY - 33, 14, 14, 180, 180);
                g.FillRectangle(cap, x - 2.5f, groundY - 36, 5, 3);
            }
        }

        private void DrawBench(Graphics g, float x, float groundY, LightingState light, WeatherMode weather)
        {
            float dim = 0.65f + 0.35f * light.Daylight;
            Color woodLight = Color.FromArgb((int)(178 * dim), (int)(118 * dim), (int)(66 * dim));
            Color woodDark = Color.FromArgb((int)(138 * dim), (int)(88 * dim), (int)(46 * dim));

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(65, 15, 25, 18)))
            using (SolidBrush slat1 = new SolidBrush(woodLight))
            using (SolidBrush slat2 = new SolidBrush(woodDark))
            using (Pen ironPen = new Pen(Color.FromArgb(42, 46, 54), 3.5f))
            using (Pen outlinePen = new Pen(Outline, 1.6f))
            {
                g.FillEllipse(shadow, x - 4, groundY - 4, 96, 8);
                g.DrawLine(ironPen, x + 10, groundY, x + 10, groundY - 32);
                g.DrawLine(ironPen, x + 78, groundY, x + 78, groundY - 32);

                g.FillRectangle(slat1, x, groundY - 32, 88, 6);
                g.DrawRectangle(outlinePen, x, groundY - 32, 88, 6);
                g.FillRectangle(slat2, x, groundY - 24, 88, 6);
                g.DrawRectangle(outlinePen, x, groundY - 24, 88, 6);

                g.FillRectangle(slat1, x - 2, groundY - 15, 92, 6);
                g.DrawRectangle(outlinePen, x - 2, groundY - 15, 92, 6);

                if (weather == WeatherMode.Snow)
                {
                    using (SolidBrush snow = new SolidBrush(Color.FromArgb(235, 244, 252)))
                    {
                        g.FillRectangle(snow, x, groundY - 34, 88, 2.5f);
                        g.FillRectangle(snow, x - 2, groundY - 17, 92, 2.5f);
                    }
                }
            }
        }

        private void DrawBush(Graphics g, float x, float groundY, LightingState light, WeatherMode weather)
        {
            Color deep = LightingState.LerpColor(Color.FromArgb(20, 52, 34), Color.FromArgb(44, 118, 48), light.Daylight);
            Color mid = LightingState.LerpColor(Color.FromArgb(30, 76, 48), Color.FromArgb(74, 168, 76), light.Daylight);
            Color hi = LightingState.LerpColor(Color.FromArgb(48, 104, 68), Color.FromArgb(126, 198, 122), light.Daylight);

            float[,] blobs =
            {
                { -22f, -14f, 16f },
                {   0f, -19f, 21f },
                {  23f, -13f, 15f }
            };

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(65, 15, 25, 18)))
            using (SolidBrush outlineBrush = new SolidBrush(Outline))
            using (SolidBrush deepBrush = new SolidBrush(deep))
            using (SolidBrush midBrush = new SolidBrush(mid))
            using (SolidBrush hiBrush = new SolidBrush(hi))
            using (SolidBrush snowBrush = new SolidBrush(Color.FromArgb(235, 244, 252)))
            {
                g.FillEllipse(shadow, x - 40, groundY - 4, 80, 8);

                for (int i = 0; i < 3; i++)
                    FillCircleImplicit(g, outlineBrush, x + blobs[i, 0], groundY + blobs[i, 1], blobs[i, 2] + 2.2f);
                for (int i = 0; i < 3; i++)
                    FillCircleImplicit(g, deepBrush, x + blobs[i, 0], groundY + blobs[i, 1], blobs[i, 2]);
                for (int i = 0; i < 3; i++)
                    FillCircleImplicit(g, midBrush, x + blobs[i, 0] - 2f, groundY + blobs[i, 1] - 3f, blobs[i, 2] * 0.84f);

                FillCircleImplicit(g, hiBrush, x - 5f, groundY - 25f, 8f);

                if (weather == WeatherMode.Snow)
                {
                    g.FillPie(snowBrush, x - 18f, groundY - 39f, 36f, 22f, 195, 150);
                }
            }
        }

        private void FillCircleImplicit(Graphics g, Brush brush, float cx, float cy, float r)
        {
            int rows = (int)r;
            for (int y = -rows; y <= rows; y++)
            {
                float half = (float)Math.Sqrt(r * r - (float)y * y);
                g.FillRectangle(brush, cx - half, cy + y, 2f * half, 2f);
            }
        }
    }

    // Buildings: 4 non-overlapping 3D oblique buildings + Corner Cafe & Bookstore storefronts + Neon Signs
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
            new BuildingSpec { X = 25f,   Width = 165f, Height = 360, SideOnRight = true,  Color = Color.FromArgb(228, 122,  94) }, // Corner Cafe
            new BuildingSpec { X = 818f,  Width = 165f, Height = 430, SideOnRight = true,  Color = Color.FromArgb(114, 182, 134) },
            new BuildingSpec { X = 1090f, Width = 165f, Height = 385, SideOnRight = false, Color = Color.FromArgb(228, 114, 124) }, // Bookstore
            new BuildingSpec { X = 1656f, Width = 130f, Height = 350, SideOnRight = false, Color = Color.FromArgb( 92, 146, 206) }
        };

        private const int Depth = 40;

        public void DrawBuildings(int groundY, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float dx = Depth * 0.5f;
            float dy = -Depth * 0.3f;
            float dim = 0.56f + 0.44f * light.Daylight;

            // 1. Slanted shadows using Shear transformation
            foreach (var b in Specs)
            {
                DrawShearedShadow(g, b.X, groundY, b.Width, b.Height * 0.14f, light.ShadowShear);
            }

            // 2. 3D buildings + storefronts + neon signs + reflective/lit windows + DDA outlines
            for (int idx = 0; idx < Specs.Length; idx++)
            {
                var b = Specs[idx];
                float ddx = b.SideOnRight ? dx : -dx;
                Color wall = AdjustLight(b.Color, dim, light.SunsetGlow);

                DrawBox(g, b.X, groundY, b.Width, b.Height, ddx, dy, wall, weather);
                DrawWindowsAndStorefront(g, b.X, groundY, b.Width, b.Height, ddx, dy, wall, idx, light);
            }

            g.SmoothingMode = oldMode;
        }

        private Color AdjustLight(Color c, float factor, float warmTint)
        {
            int r = Math.Min(255, (int)(c.R * factor + warmTint * 22f));
            int g = (int)(c.G * factor);
            int b = (int)(c.B * factor * (1f - warmTint * 0.14f));
            return Color.FromArgb(r, g, b);
        }

        private void DrawShearedShadow(Graphics g, float x, float baseY, float w, float shadowLen, float shearX)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, baseY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(shearX, 0f);
                g.MultiplyTransform(shear);
            }
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(55, 28, 46, 28)))
            {
                g.FillRectangle(shadowBrush, 0, -8, w, shadowLen);
            }
            g.Restore(saved);
        }

        private void DrawBox(Graphics g, float x, float baseY, float w, float h,
                             float dx, float dy, Color front, WeatherMode weather)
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

            Color roofTop = weather == WeatherMode.Snow ? Color.FromArgb(236, 244, 252) : Tint(front, 0.46f);
            Color roofBot = weather == WeatherMode.Snow ? Color.FromArgb(215, 228, 242) : Tint(front, 0.28f);
            FillPolyGradientDDA(g, roofFace, baseY - h + dy, baseY - h, roofTop, roofBot);

            using (SolidBrush corniceBrush = new SolidBrush(weather == WeatherMode.Snow ? Color.FromArgb(235, 243, 252) : Tint(front, 0.32f)))
            {
                g.FillRectangle(corniceBrush, x - 3f, baseY - h, w + 6f, 10f);
                DdaDrawer.DrawRectDDA(g, Outline, x - 3f, baseY - h, w + 6f, 10f, 2f);
            }
        }

        private void DrawWindowsAndStorefront(Graphics g, float x, float baseY, float w, float h,
                                              float dx, float dy, Color wallColor, int bIndex, LightingState light)
        {
            int cols = w < 145f ? 2 : 3;
            int rows = (int)((h - 90) / 68);

            float areaTop = baseY - h + 28;
            float areaBottom = baseY - 68;
            float cellH = (areaBottom - areaTop) / rows;
            float cellW = w / cols;
            float ww = cellW * 0.52f;
            float wh = cellH * 0.52f;

            float edgeX = dx >= 0 ? x + w : x;

            Color unlitGlass = LightingState.LerpColor(Color.FromArgb(44, 62, 92), Color.FromArgb(175, 216, 244), light.Daylight);

            using (SolidBrush glassBrush = new SolidBrush(unlitGlass))
            using (SolidBrush warmRoomBrush = new SolidBrush(Color.FromArgb(255, 232, 148)))
            using (SolidBrush sillBrush = new SolidBrush(Tint(wallColor, 0.35f)))
            using (Pen glarePen = new Pen(Color.FromArgb(145, 255, 255, 255), 2f))
            {
                for (int r = 0; r < rows; r++)
                {
                    float wy = areaTop + r * cellH + (cellH - wh) / 2f;

                    for (int c = 0; c < cols; c++)
                    {
                        float wx = x + c * cellW + (cellW - ww) / 2f;
                        int hash = (bIndex * 7 + r * 3 + c * 5) % 5;
                        bool isWarmLit = light.NightFactor > 0.45f
                            ? (hash != 2)
                            : (light.SunsetGlow > 0.4f ? (hash == 0 || hash == 3) : (r == 1 && c == 1));

                        g.FillRectangle(isWarmLit ? warmRoomBrush : glassBrush, wx, wy, ww, wh);
                        if (!isWarmLit)
                            g.DrawLine(glarePen, wx + 4f, wy + wh - 5f, wx + ww - 5f, wy + 4f);

                        DdaDrawer.DrawRectDDA(g, Outline, wx, wy, ww, wh, 2f);
                        g.FillRectangle(sillBrush, wx - 2f, wy + wh, ww + 4f, 4f);
                    }

                    float u0 = 0.25f, u1 = 0.75f;
                    PointF[] poly =
                    {
                        new PointF(edgeX + u0 * dx, wy      + u0 * dy),
                        new PointF(edgeX + u1 * dx, wy      + u1 * dy),
                        new PointF(edgeX + u1 * dx, wy + wh + u1 * dy),
                        new PointF(edgeX + u0 * dx, wy + wh + u0 * dy)
                    };
                    g.FillPolygon(light.NightFactor > 0.45f && r % 2 == 0 ? warmRoomBrush : glassBrush, poly);
                    DdaDrawer.DrawPolygonDDA(g, Outline, poly, 2f);
                }
            }

            // Ground-floor Storefronts (Building 0 = Corner Cafe, Building 2 = Bookstore, others = Apartment Lobby)
            if (bIndex == 0)
            {
                DrawCafeStorefront(g, x, baseY, w, light);
            }
            else if (bIndex == 2)
            {
                DrawBookstoreStorefront(g, x, baseY, w, light);
            }
            else
            {
                float doorW = 34f;
                float doorH = 46f;
                float doorX = x + (w - doorW) / 2f;
                float doorY = baseY - doorH;

                using (SolidBrush doorFrame = new SolidBrush(Color.FromArgb(85, 62, 48)))
                using (SolidBrush doorGlass = new SolidBrush(light.NightFactor > 0.45f ? Color.FromArgb(250, 224, 140) : Color.FromArgb(185, 224, 248)))
                using (SolidBrush awningBrush = new SolidBrush(Shade(wallColor, 0.65f)))
                {
                    g.FillRectangle(doorFrame, doorX, doorY, doorW, doorH);
                    g.FillRectangle(doorGlass, doorX + 4f, doorY + 4f, doorW / 2f - 5f, doorH - 8f);
                    g.FillRectangle(doorGlass, doorX + doorW / 2f + 1f, doorY + 4f, doorW / 2f - 5f, doorH - 8f);
                    DdaDrawer.DrawRectDDA(g, Outline, doorX, doorY, doorW, doorH, 2.2f);

                    g.FillRectangle(awningBrush, doorX - 6f, doorY - 7f, doorW + 12f, 7f);
                    DdaDrawer.DrawRectDDA(g, Outline, doorX - 6f, doorY - 7f, doorW + 12f, 7f, 1.8f);
                }
            }
        }

        private void DrawCafeStorefront(Graphics g, float x, float baseY, float w, LightingState light)
        {
            float frontY = baseY - 52f;
            Color warmInterior = Color.FromArgb(255, 222, 132);

            using (SolidBrush trimBrush = new SolidBrush(Color.FromArgb(72, 46, 34)))
            using (SolidBrush interiorBrush = new SolidBrush(warmInterior))
            using (SolidBrush stripeA = new SolidBrush(Color.FromArgb(215, 72, 62)))
            using (SolidBrush stripeB = new SolidBrush(Color.FromArgb(248, 242, 228)))
            using (Pen glarePen = new Pen(Color.FromArgb(130, 255, 255, 255), 2f))
            {
                // Wood storefront frame
                g.FillRectangle(trimBrush, x + 10, frontY, w - 20, 52);

                // Left cafe window with pendant lamps & table silhouette
                g.FillRectangle(interiorBrush, x + 16, frontY + 8, 78, 36);
                g.FillEllipse(trimBrush, x + 36, frontY + 34, 18, 10);
                g.FillEllipse(trimBrush, x + 66, frontY + 34, 18, 10);
                g.DrawLine(glarePen, x + 22, frontY + 40, x + 46, frontY + 14);
                DdaDrawer.DrawRectDDA(g, Outline, x + 16, frontY + 8, 78, 36, 2f);

                // Right cafe entrance door
                g.FillRectangle(interiorBrush, x + 104, frontY + 6, 36, 46);
                DdaDrawer.DrawRectDDA(g, Outline, x + 104, frontY + 6, 36, 46, 2f);

                // Striped cafe awning
                int stripes = 7;
                float sw = (w - 12f) / stripes;
                for (int i = 0; i < stripes; i++)
                {
                    g.FillRectangle(i % 2 == 0 ? stripeA : stripeB, x + 6f + i * sw, frontY - 10f, sw + 0.5f, 12f);
                }
                DdaDrawer.DrawRectDDA(g, Outline, x + 6f, frontY - 10f, w - 12f, 12f, 2f);

                // Glowing Neon "CAFE" Sign above awning
                float signX = x + 36f;
                float signY = frontY - 28f;
                float glowBoost = 0.45f + 0.55f * Math.Max(light.NightFactor, light.SunsetGlow);
                using (SolidBrush signBack = new SolidBrush(Color.FromArgb(30, 32, 42)))
                using (SolidBrush neonGlow = new SolidBrush(Color.FromArgb((int)(110 * glowBoost), 255, 110, 180)))
                using (Font neonFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush neonText = new SolidBrush(Color.FromArgb(255, 165, 220)))
                {
                    g.FillRectangle(signBack, signX, signY, 92, 16);
                    g.FillEllipse(neonGlow, signX - 4, signY - 3, 100, 22);
                    g.DrawString("★ CAFÉ ★", neonFont, neonText, signX + 14, signY + 1);
                    DdaDrawer.DrawRectDDA(g, Outline, signX, signY, 92, 16, 1.6f);
                }
            }
        }

        private void DrawBookstoreStorefront(Graphics g, float x, float baseY, float w, LightingState light)
        {
            float frontY = baseY - 52f;
            Color warmInterior = Color.FromArgb(250, 228, 152);

            using (SolidBrush trimBrush = new SolidBrush(Color.FromArgb(46, 68, 56)))
            using (SolidBrush interiorBrush = new SolidBrush(warmInterior))
            using (SolidBrush awningBrush = new SolidBrush(Color.FromArgb(42, 112, 86)))
            using (Pen glarePen = new Pen(Color.FromArgb(130, 255, 255, 255), 2f))
            {
                g.FillRectangle(trimBrush, x + 10, frontY, w - 20, 52);

                // Entrance door on left
                g.FillRectangle(interiorBrush, x + 18, frontY + 6, 34, 46);
                DdaDrawer.DrawRectDDA(g, Outline, x + 18, frontY + 6, 34, 46, 2f);

                // Display window with colorful bookshelves on right
                float winX = x + 60f;
                g.FillRectangle(interiorBrush, winX, frontY + 8, 86, 36);
                Color[] bookCols = { Color.Crimson, Color.RoyalBlue, Color.ForestGreen, Color.DarkOrange, Color.Purple };
                for (int row = 0; row < 2; row++)
                {
                    float shelfY = frontY + 22 + row * 15;
                    g.FillRectangle(trimBrush, winX + 4, shelfY, 78, 2.5f);
                    for (int b = 0; b < 9; b++)
                    {
                        using (SolidBrush bk = new SolidBrush(bookCols[(b + row * 2) % bookCols.Length]))
                        {
                            g.FillRectangle(bk, winX + 7 + b * 8, shelfY - 10, 6, 10);
                        }
                    }
                }
                g.DrawLine(glarePen, winX + 6, frontY + 40, winX + 32, frontY + 14);
                DdaDrawer.DrawRectDDA(g, Outline, winX, frontY + 8, 86, 36, 2f);

                // Solid green bookstore canopy
                g.FillRectangle(awningBrush, x + 6f, frontY - 10f, w - 12f, 12f);
                DdaDrawer.DrawRectDDA(g, Outline, x + 6f, frontY - 10f, w - 12f, 12f, 2f);

                // Glowing Cyan Neon "BOOKS" Sign
                float signX = x + 36f;
                float signY = frontY - 28f;
                float glowBoost = 0.45f + 0.55f * Math.Max(light.NightFactor, light.SunsetGlow);
                using (SolidBrush signBack = new SolidBrush(Color.FromArgb(26, 34, 46)))
                using (SolidBrush neonGlow = new SolidBrush(Color.FromArgb((int)(110 * glowBoost), 80, 225, 255)))
                using (Font neonFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush neonText = new SolidBrush(Color.FromArgb(155, 242, 255)))
                {
                    g.FillRectangle(signBack, signX, signY, 92, 16);
                    g.FillEllipse(neonGlow, signX - 4, signY - 3, 100, 22);
                    g.DrawString("◈ BOOKS ◈", neonFont, neonText, signX + 10, signY + 1);
                    DdaDrawer.DrawRectDDA(g, Outline, signX, signY, 92, 16, 1.6f);
                }
            }
        }

        private void FillPolyGradientDDA(Graphics g, PointF[] pts, float topY, float bottomY, Color topCol, Color botCol)
        {
            if (Math.Abs(bottomY - topY) < 1f) bottomY = topY + 1f;
            using (LinearGradientBrush b = new LinearGradientBrush(
                new PointF(0, topY), new PointF(0, bottomY), topCol, botCol))
            {
                b.WrapMode = WrapMode.TileFlipXY;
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

    // House: 3D oblique projection + chimney + rising smoke + Shear shadow + DDA outlines
    internal class House
    {
        private static readonly Color Outline = Color.FromArgb(52, 56, 66);
        private static readonly Color Wood = Color.FromArgb(134, 86, 52);

        private const float Depth = 60f;

        public void DrawHouse(float x, float groundY, float width, float height,
                              Color wall, Color roof, bool sideOnRight, float animTime,
                              LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float dim = 0.58f + 0.42f * light.Daylight;
            Color litWall = Color.FromArgb((int)(wall.R * dim), (int)(wall.G * dim), (int)(wall.B * dim));
            Color litRoof = weather == WeatherMode.Snow
                ? Color.FromArgb(234, 242, 252)
                : Color.FromArgb((int)(roof.R * dim), (int)(roof.G * dim), (int)(roof.B * dim));

            float dx = sideOnRight ? Depth * 0.5f : -Depth * 0.5f;
            float dy = -Depth * 0.3f;
            float roofH = width * 0.35f;

            // Slanted shadow via Shear
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, groundY);
            using (Matrix shear = new Matrix())
            {
                shear.Shear(light.ShadowShear, 0f);
                g.MultiplyTransform(shear);
            }
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(55, 28, 46, 28)))
            {
                g.FillRectangle(shadowBrush, 0, -12, width, 18);
            }
            g.Restore(saved);

            DrawChimneyAndSmoke(g, x, groundY, width, height, roofH, sideOnRight, litRoof, animTime, light);
            DrawBody(g, x, groundY, width, height, roofH, dx, dy, litWall, litRoof);
            DrawFoundation(g, x, groundY, width);
            DrawDoor(g, x, groundY, width, height);
            DrawWindows(g, x, groundY, width, height, dx, dy, light);

            g.SmoothingMode = oldMode;
        }

        private void DrawChimneyAndSmoke(Graphics g, float x, float baseY, float w, float h, float roofH,
                                         bool sideOnRight, Color roof, float animTime, LightingState light)
        {
            float cx = sideOnRight ? x + w * 0.22f : x + w * 0.66f;
            float cy = baseY - h - roofH * 0.95f;
            float cw = 18f;
            float ch = roofH * 0.75f;

            Color smokeBase = LightingState.LerpColor(Color.FromArgb(190, 205, 225), Color.FromArgb(245, 248, 252), light.Daylight);

            for (int i = 0; i < 4; i++)
            {
                float phase = ((animTime * 0.42f) + i * 0.25f) % 1.0f;
                float sy = cy - 10f - phase * 68f;
                float sx = cx + cw / 2f + (float)Math.Sin(phase * Math.PI * 2.0 + x) * (5f + phase * 8f) + phase * 10f;
                float sr = 5f + phase * 9f;
                int alpha = (int)((1f - phase) * 145f);

                using (SolidBrush smokeBrush = new SolidBrush(Color.FromArgb(alpha, smokeBase)))
                {
                    FillCircleImplicit(g, smokeBrush, sx, sy, sr);
                }
            }

            using (SolidBrush brickBrush = new SolidBrush(Shade(roof, 0.85f)))
            using (SolidBrush capBrush = new SolidBrush(Color.FromArgb(190, 195, 200)))
            {
                g.FillRectangle(brickBrush, cx, cy, cw, ch);
                DdaDrawer.DrawRectDDA(g, Outline, cx, cy, cw, ch, 2f);
                g.FillRectangle(capBrush, cx - 2f, cy - 4f, cw + 4f, 4f);
                DdaDrawer.DrawRectDDA(g, Outline, cx - 2f, cy - 4f, cw + 4f, 4f, 1.8f);
            }
        }

        private void FillCircleImplicit(Graphics g, Brush brush, float cx, float cy, float r)
        {
            int rows = (int)r;
            for (int y = -rows; y <= rows; y++)
            {
                float half = (float)Math.Sqrt(r * r - (float)y * y);
                g.FillRectangle(brush, cx - half, cy + y, 2f * half, 2f);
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
                g.FillRectangle(stepBrush, doorX - 4f, baseY - 4f, doorW + 8f, 4f);

                g.FillRectangle(brush, doorX, doorY, doorW, doorH);
                g.FillRectangle(panelBrush, doorX + 4f, doorY + 5f, doorW - 8f, doorH * 0.35f);
                g.FillRectangle(panelBrush, doorX + 4f, doorY + doorH * 0.50f, doorW - 8f, doorH * 0.38f);
                DdaDrawer.DrawRectDDA(g, Outline, doorX, doorY, doorW, doorH, 2.3f);
                g.FillEllipse(knob, doorX + doorW * 0.72f, doorY + doorH * 0.52f, 6.5f, 6.5f);
            }
        }

        private void DrawWindows(Graphics g, float x, float baseY, float w, float h,
                                 float dx, float dy, LightingState light)
        {
            float ww = w * 0.20f;
            float wh = h * 0.25f;
            float wy = baseY - h * 0.75f;

            Color glassCol = LightingState.LerpColor(Color.FromArgb(255, 232, 148), Color.FromArgb(182, 222, 248), light.Daylight);

            using (SolidBrush brush = new SolidBrush(glassCol))
            using (SolidBrush sillBrush = new SolidBrush(Color.FromArgb(235, 238, 242)))
            using (Pen glarePen = new Pen(Color.FromArgb(160, 255, 255, 255), 1.8f))
            using (Pen pen = new Pen(Outline, 1.8f))
            {
                float[] xs = { x + w * 0.12f, x + w * 0.68f };
                foreach (float wx in xs)
                {
                    g.FillRectangle(brush, wx, wy, ww, wh);
                    if (light.Daylight > 0.6f)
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
                b.WrapMode = WrapMode.TileFlipXY;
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

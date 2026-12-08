using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    internal enum VehicleType
    {
        Car,
        Bus
    }

    // Vehicle (Car and Bus):
    //   Translation    : Move() -> slides continuously, brakes at red crosswalks & bus stops
    //   Rotation       : wheels -> RotateTransform
    //   Reflection     : Draw() -> ScaleTransform(-1, 1) when baseSpeed < 0
    //   DDA lines      : bus body/windows & straight car segments
    //   Bezier curve   : curved roof and window of the car
    //   Implicit curve : wheels & exhaust puffs via circle equation x^2 + y^2 = r^2
    internal class Vehicle
    {
        private static readonly Color Outline = Color.FromArgb(46, 50, 58);
        private static readonly Color Glass = Color.FromArgb(182, 222, 246);
        private static readonly Color Tire = Color.FromArgb(38, 40, 46);
        private static readonly Color Rim = Color.FromArgb(205, 210, 218);

        private readonly VehicleType type;
        private readonly Color bodyColor;
        public readonly int groundY;
        private float x;
        private readonly float baseSpeed;
        private float currentSpeed;
        private float wheelAngle;
        private float doorOpenAmount = 0f; // 0 = closed, 1 = open (for Bus boarding)

        public float HalfLength => type == VehicleType.Bus ? 170f : 110f;
        private float WheelRadius => type == VehicleType.Bus ? 30f : 24f;

        public float X => x;
        public float CurrentSpeed => currentSpeed;
        public bool IsBraking => Math.Abs(currentSpeed) < Math.Abs(baseSpeed) - 0.35f;
        public float DoorOpenAmount => doorOpenAmount;

        // World X of the bus's front passenger door
        public float FrontDoorWorldX => x + 115f;

        public Vehicle(VehicleType type, float x, int groundY, float speed, Color bodyColor)
        {
            this.type = type;
            this.x = x;
            this.groundY = groundY;
            this.baseSpeed = speed;
            this.currentSpeed = speed;
            this.bodyColor = bodyColor;
        }

        public void SetX(float newX)
        {
            x = newX;
        }

        public void Move(bool yieldAtCrosswalk, int worldWidth, int crosswalkOffsetInTile,
                         bool stopAtBusStop = false, int busStopOffsetInTile = 676)
        {
            float targetSpeed = baseSpeed;

            if (yieldAtCrosswalk)
            {
                if (baseSpeed > 0f)
                {
                    float frontBumper = x + HalfLength;
                    int tileIdx = (int)Math.Floor((frontBumper - 10f) / worldWidth);
                    float stopLineX = tileIdx * worldWidth + crosswalkOffsetInTile - 22f;
                    if (stopLineX < frontBumper - 10f)
                        stopLineX += worldWidth;

                    float dist = stopLineX - frontBumper;
                    if (dist >= -10f && dist < 240f)
                    {
                        float spd = dist <= 2f ? 0f : Math.Min(baseSpeed, Math.Max(0.4f, dist / 34f));
                        targetSpeed = Math.Min(targetSpeed, spd);
                    }
                }
                else
                {
                    float frontBumper = x - HalfLength;
                    int tileIdx = (int)Math.Floor((frontBumper + 10f) / worldWidth);
                    float stopLineX = tileIdx * worldWidth + crosswalkOffsetInTile + 112f;
                    if (stopLineX > frontBumper + 10f)
                        stopLineX -= worldWidth;

                    float dist = frontBumper - stopLineX;
                    if (dist >= -10f && dist < 240f)
                    {
                        float mag = dist <= 2f ? 0f : Math.Min(Math.Abs(baseSpeed), Math.Max(0.4f, dist / 34f));
                        targetSpeed = Math.Max(targetSpeed, -mag);
                    }
                }
            }

            // Bus pulls over cleanly so its front door aligns with the bus stop shelter
            if (type == VehicleType.Bus && stopAtBusStop)
            {
                float doorX = FrontDoorWorldX;
                int tileIdx = (int)Math.Floor((doorX - 18f) / worldWidth);
                float targetStopX = tileIdx * worldWidth + busStopOffsetInTile;
                if (targetStopX < doorX - 18f)
                    targetStopX += worldWidth;

                float dist = targetStopX - doorX;
                if (dist >= -18f && dist < 280f)
                {
                    float spd = dist <= 2f ? 0f : Math.Min(baseSpeed, Math.Max(0.45f, dist / 36f));
                    targetSpeed = Math.Min(targetSpeed, spd);
                }
            }

            // Smooth acceleration & braking inertia
            if (currentSpeed < targetSpeed)
                currentSpeed = Math.Min(targetSpeed, currentSpeed + 0.45f);
            else if (currentSpeed > targetSpeed)
                currentSpeed = Math.Max(targetSpeed, currentSpeed - 0.55f);

            x += currentSpeed;
            wheelAngle += Math.Abs(currentSpeed) / WheelRadius * 180f / (float)Math.PI;
            wheelAngle %= 360f;

            // Animate bus folding door when stopped at the bus stop
            bool shouldOpenDoor = (type == VehicleType.Bus && stopAtBusStop && Math.Abs(currentSpeed) < 0.15f);
            if (shouldOpenDoor)
                doorOpenAmount = Math.Min(1f, doorOpenAmount + 0.08f);
            else
                doorOpenAmount = Math.Max(0f, doorOpenAmount - 0.08f);
        }

        public void Draw(LightingState light, WeatherMode weather, float animTime,
                         bool userBoardedBus, Action<Graphics>? drawSeatedUserCallback, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TranslateTransform(x, groundY);
            if (baseSpeed < 0)
                g.ScaleTransform(-1f, 1f); // Reflection: mirror car horizontally

            // Ground contact shadow underneath vehicle
            using (SolidBrush groundShadow = new SolidBrush(Color.FromArgb(115, 10, 12, 16)))
            {
                float shadowW = HalfLength * 2.05f;
                g.FillEllipse(groundShadow, -shadowW / 2f, -10f, shadowW, 18f);
            }

            // Animated exhaust puffs behind tailpipe (implicit circles x^2 + y^2 = r^2)
            DrawExhaustPuffs(g, animTime);

            // Subtle suspension bounce on body only (wheels stay firmly on ground)
            float speedRatio = Math.Abs(currentSpeed) / Math.Max(1f, Math.Abs(baseSpeed));
            float bounceY = (float)Math.Sin(wheelAngle * Math.PI / 90.0) * 1.3f * speedRatio;

            if (type == VehicleType.Bus)
            {
                GraphicsState bodyState = g.Save();
                g.TranslateTransform(0, bounceY);
                DrawBusBody(g, light, weather, userBoardedBus, drawSeatedUserCallback);
                g.Restore(bodyState);

                DrawWheel(g, -105, -30, WheelRadius);
                DrawWheel(g, 105, -30, WheelRadius);
            }
            else
            {
                GraphicsState bodyState = g.Save();
                g.TranslateTransform(0, bounceY);
                DrawCarBody(g, light, weather);
                g.Restore(bodyState);

                DrawWheel(g, -62, -24, WheelRadius);
                DrawWheel(g, 62, -24, WheelRadius);
            }

            g.Restore(saved);
        }

        private void DrawExhaustPuffs(Graphics g, float animTime)
        {
            float tailX = type == VehicleType.Bus ? -174f : -114f;
            float tailY = type == VehicleType.Bus ? -36f : -33f;
            float rate = Math.Abs(currentSpeed) > 0.5f ? 1.5f : 0.7f;

            for (int i = 0; i < 3; i++)
            {
                float phase = ((animTime * rate) + i * 0.33f) % 1.0f;
                float px = tailX - 6f - phase * 38f;
                float py = tailY - phase * 14f + (float)Math.Sin(phase * 6.0) * 2.5f;
                float pr = 3.5f + phase * 6.5f;
                int alpha = (int)((1f - phase) * 95f);

                using (SolidBrush puff = new SolidBrush(Color.FromArgb(alpha, 210, 216, 224)))
                {
                    FillCircle(g, puff, px, py, pr);
                }
            }
        }

        private void DrawBusBody(Graphics g, LightingState light, WeatherMode weather,
                                 bool userBoardedBus, Action<Graphics>? drawSeatedUserCallback)
        {
            float shadeFactor = 0.72f + 0.28f * light.Daylight;
            Color topColor = Color.FromArgb(
                Math.Min(255, (int)((bodyColor.R + 24) * shadeFactor)),
                Math.Min(255, (int)((bodyColor.G + 24) * shadeFactor)),
                Math.Min(255, (int)((bodyColor.B + 24) * shadeFactor)));
            Color botColor = Color.FromArgb(
                (int)(bodyColor.R * 0.80f * shadeFactor),
                (int)(bodyColor.G * 0.80f * shadeFactor),
                (int)(bodyColor.B * 0.80f * shadeFactor));

            Color glassCol = LightingState.LerpColor(Color.FromArgb(248, 226, 148), Glass, light.Daylight);
            float lowLight = Math.Max(light.NightFactor, weather != WeatherMode.Clear ? 0.55f : 0f);
            int beamAlpha = (int)(45 + 105 * lowLight);
            float beamLen = 42f + 95f * lowLight;

            using (LinearGradientBrush bodyGrad = new LinearGradientBrush(
                new Point(0, -125), new Point(0, -35), topColor, botColor))
            using (LinearGradientBrush beamGrad = new LinearGradientBrush(
                new PointF(168, -52), new PointF(168 + beamLen, -52),
                Color.FromArgb(beamAlpha, 255, 245, 165), Color.FromArgb(0, 255, 245, 165)))
            using (SolidBrush stripeBrush = new SolidBrush(Color.FromArgb(240, 242, 240)))
            using (SolidBrush glassBrush = new SolidBrush(glassCol))
            using (SolidBrush bumperBrush = new SolidBrush(Color.FromArgb(185, 192, 200)))
            using (SolidBrush headlightBrush = new SolidBrush(Color.FromArgb(255, 250, 190)))
            using (SolidBrush taillightBrush = new SolidBrush(Color.FromArgb(230, 55, 50)))
            using (SolidBrush brakeGlowBrush = new SolidBrush(Color.FromArgb(IsBraking ? 150 : 40, 255, 45, 45)))
            using (Pen glarePen = new Pen(Color.FromArgb(165, 255, 255, 255), 2f))
            {
                // Headlight beam cone
                PointF[] beam =
                {
                    new PointF(168, -58),
                    new PointF(168 + beamLen, -74),
                    new PointF(168 + beamLen, -26),
                    new PointF(168, -48)
                };
                g.FillPolygon(beamGrad, beam);

                // Shaded bus body + DDA outline
                g.FillRectangle(bodyGrad, -170, -125, 340, 90);
                g.FillRectangle(stripeBrush, -168, -68, 336, 10);
                DdaDrawer.DrawRectDDA(g, Outline, -170, -125, 340, 90, 2.5f);

                // Metallic front & rear bumpers
                g.FillRectangle(bumperBrush, -175, -45, 10, 12);
                g.FillRectangle(bumperBrush, 165, -45, 10, 12);

                // Headlight & brake taillight flare
                g.FillRectangle(headlightBrush, 165, -57, 5, 9);
                g.FillEllipse(brakeGlowBrush, -184, -64, 24, 24);
                g.FillRectangle(taillightBrush, -170, -57, 5, 9);

                // 5 passenger windows + 1 folding passenger door bay (index 5)
                for (int i = 0; i < 5; i++)
                {
                    float wx = -155 + i * 48;
                    g.FillRectangle(glassBrush, wx, -112, 36, 34);

                    // Draw your seated character waving inside window #4 when boarded!
                    if (userBoardedBus && i == 4 && drawSeatedUserCallback != null)
                    {
                        GraphicsState seatState = g.Save();
                        g.SetClip(new RectangleF(wx + 1, -111, 34, 32), CombineMode.Intersect);
                        g.TranslateTransform(wx + 18f, -66f);
                        g.ScaleTransform(0.76f, 0.76f);
                        drawSeatedUserCallback(g);
                        g.Restore(seatState);
                    }

                    g.DrawLine(glarePen, wx + 5, -83, wx + 28, -107);
                    DdaDrawer.DrawRectDDA(g, Outline, wx, -112, 36, 34, 2f);
                }

                // Folding front passenger door (x = 85..121, y = -112..-38)
                float doorX = 85f;
                float doorY = -112f;
                float doorW = 34f;
                float doorH = 74f;
                using (SolidBrush cabinDark = new SolidBrush(Color.FromArgb(46, 54, 66)))
                using (SolidBrush stepBrush = new SolidBrush(Color.FromArgb(140, 148, 158)))
                {
                    g.FillRectangle(cabinDark, doorX, doorY, doorW, doorH);
                    g.FillRectangle(stepBrush, doorX + 2, doorY + doorH - 10, doorW - 4, 10);

                    float leafW = (doorW / 2f) * (1f - 0.72f * doorOpenAmount);
                    // Left & right folding door leaves
                    g.FillRectangle(bodyGrad, doorX, doorY, leafW, doorH);
                    g.FillRectangle(glassBrush, doorX + 2, doorY + 4, Math.Max(1f, leafW - 4), 32);
                    DdaDrawer.DrawRectDDA(g, Outline, doorX, doorY, leafW, doorH, 1.8f);

                    float rightX = doorX + doorW - leafW;
                    g.FillRectangle(bodyGrad, rightX, doorY, leafW, doorH);
                    g.FillRectangle(glassBrush, rightX + 2, doorY + 4, Math.Max(1f, leafW - 4), 32);
                    DdaDrawer.DrawRectDDA(g, Outline, rightX, doorY, leafW, doorH, 1.8f);
                }

                // Front windshield + DDA outline
                g.FillRectangle(glassBrush, 128, -112, 30, 52);
                g.DrawLine(glarePen, 133, -66, 152, -106);
                DdaDrawer.DrawRectDDA(g, Outline, 128, -112, 30, 52, 2f);
            }
        }

        private void DrawCarBody(Graphics g, LightingState light, WeatherMode weather)
        {
            float shadeFactor = 0.72f + 0.28f * light.Daylight;
            Color topColor = Color.FromArgb(
                Math.Min(255, (int)((bodyColor.R + 28) * shadeFactor)),
                Math.Min(255, (int)((bodyColor.G + 28) * shadeFactor)),
                Math.Min(255, (int)((bodyColor.B + 28) * shadeFactor)));
            Color botColor = Color.FromArgb(
                (int)(bodyColor.R * 0.76f * shadeFactor),
                (int)(bodyColor.G * 0.76f * shadeFactor),
                (int)(bodyColor.B * 0.76f * shadeFactor));

            Color glassCol = LightingState.LerpColor(Color.FromArgb(248, 226, 148), Glass, light.Daylight);
            float lowLight = Math.Max(light.NightFactor, weather != WeatherMode.Clear ? 0.55f : 0f);
            int beamAlpha = (int)(45 + 105 * lowLight);
            float beamLen = 36f + 85f * lowLight;

            using (LinearGradientBrush bodyGrad = new LinearGradientBrush(
                new Point(0, -100), new Point(0, -30), topColor, botColor))
            using (LinearGradientBrush beamGrad = new LinearGradientBrush(
                new PointF(108, -44), new PointF(108 + beamLen, -44),
                Color.FromArgb(beamAlpha, 255, 245, 165), Color.FromArgb(0, 255, 245, 165)))
            using (SolidBrush glassBrush = new SolidBrush(glassCol))
            using (SolidBrush chromeBrush = new SolidBrush(Color.FromArgb(205, 212, 220)))
            using (SolidBrush headlightBrush = new SolidBrush(Color.FromArgb(255, 250, 190)))
            using (SolidBrush taillightBrush = new SolidBrush(Color.FromArgb(235, 55, 50)))
            using (SolidBrush brakeGlowBrush = new SolidBrush(Color.FromArgb(IsBraking ? 155 : 40, 255, 45, 45)))
            using (Pen glarePen = new Pen(Color.FromArgb(170, 255, 255, 255), 2f))
            using (Pen pen = new Pen(Outline, 2.3f))
            using (GraphicsPath body = new GraphicsPath())
            using (GraphicsPath window = new GraphicsPath())
            {
                pen.LineJoin = LineJoin.Round;

                PointF[] beam =
                {
                    new PointF(108, -49),
                    new PointF(108 + beamLen, -62),
                    new PointF(108 + beamLen, -22),
                    new PointF(108, -40)
                };
                g.FillPolygon(beamGrad, beam);

                body.AddLine(-110, -30, -110, -55);
                body.AddLine(-110, -55, -60, -62);
                body.AddBezier(-60, -62, -45, -112, 25, -112, 55, -62);
                body.AddLine(55, -62, 110, -52);
                body.AddLine(110, -52, 110, -30);
                body.CloseFigure();

                g.FillPath(bodyGrad, body);
                g.DrawPath(pen, body);

                // Chrome trim, door handle, headlight & brake taillight flare
                g.FillRectangle(chromeBrush, -113, -36, 226, 5);
                g.FillRectangle(chromeBrush, -8, -56, 14, 3);
                g.FillRectangle(headlightBrush, 105, -48, 5, 8);
                g.FillEllipse(brakeGlowBrush, -124, -58, 24, 24);
                g.FillRectangle(taillightBrush, -110, -51, 5, 9);

                DdaDrawer.DrawLineDDA(g, Outline, -110, -30, -110, -55, 2.3f);
                DdaDrawer.DrawLineDDA(g, Outline, -110, -55, -60, -62, 2.3f);
                DdaDrawer.DrawLineDDA(g, Outline, 55, -62, 110, -52, 2.3f);
                DdaDrawer.DrawLineDDA(g, Outline, 110, -52, 110, -30, 2.3f);
                DdaDrawer.DrawLineDDA(g, Outline, 110, -30, -110, -30, 2.3f);

                // Bezier window with reflection shine
                window.AddBezier(-48, -65, -38, -100, 18, -100, 40, -65);
                window.CloseFigure();

                g.FillPath(glassBrush, window);
                g.DrawLine(glarePen, -22, -69, -4, -93);
                g.DrawPath(pen, window);
            }
        }

        private void DrawWheel(Graphics g, float cx, float cy, float radius)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(wheelAngle);

            float rim = radius * 0.6f;

            using (SolidBrush outlineBrush = new SolidBrush(Outline))
            using (SolidBrush tireBrush = new SolidBrush(Tire))
            using (SolidBrush sidewallBrush = new SolidBrush(Color.FromArgb(62, 66, 74)))
            using (SolidBrush rimBrush = new SolidBrush(Rim))
            using (SolidBrush boltBrush = new SolidBrush(Color.FromArgb(217, 83, 79)))
            using (Pen spokePen = new Pen(Color.FromArgb(120, 126, 136), 3.2f))
            {
                FillCircle(g, outlineBrush, 0, 0, radius + 2);
                FillCircle(g, tireBrush, 0, 0, radius);
                FillCircle(g, sidewallBrush, 0, 0, radius * 0.82f);
                FillCircle(g, rimBrush, 0, 0, rim);

                g.DrawLine(spokePen, -rim, 0, rim, 0);
                g.DrawLine(spokePen, 0, -rim, 0, rim);

                FillCircle(g, tireBrush, 0, 0, radius * 0.16f);
                FillCircle(g, boltBrush, rim * 0.72f, 0, 4.5f);
            }

            g.Restore(saved);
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

    // Animated Cyclist riding along the curb lane with rotating wheels & pedaling legs
    internal class Cyclist
    {
        private static readonly Color Outline = Color.FromArgb(42, 46, 54);
        private float x;
        private readonly int groundY;
        private readonly float speed;
        private float wheelAngle;

        public float X => x;

        public Cyclist(float startX, int groundY, float speed = 4.2f)
        {
            this.x = startX;
            this.groundY = groundY;
            this.speed = speed;
        }

        public void SetX(float newX) => x = newX;

        public void Move(bool yieldAtCrosswalk, int worldWidth, int crosswalkOffsetInTile)
        {
            float targetSpeed = speed;
            if (yieldAtCrosswalk)
            {
                float frontWheel = x + 26f;
                int tileIdx = (int)Math.Floor((frontWheel - 10f) / worldWidth);
                float stopLineX = tileIdx * worldWidth + crosswalkOffsetInTile - 18f;
                if (stopLineX < frontWheel - 10f)
                    stopLineX += worldWidth;

                float dist = stopLineX - frontWheel;
                if (dist >= -8f && dist < 150f)
                    targetSpeed = dist <= 2f ? 0f : Math.Min(speed, Math.Max(0.3f, dist / 28f));
            }

            x += targetSpeed;
            wheelAngle += Math.Abs(targetSpeed) / 16f * 180f / (float)Math.PI;
            wheelAngle %= 360f;
        }

        public void Draw(LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TranslateTransform(x, groundY);

            // Contact shadow
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(95, 10, 12, 16)))
            {
                g.FillEllipse(shadow, -34, -5, 68, 10);
            }

            // Wheels (radius 16)
            DrawBikeWheel(g, -22, -16, 16);
            DrawBikeWheel(g, 22, -16, 16);

            // Bicycle frame (DDA lines)
            Color frameRed = Color.FromArgb(46, 168, 152);
            DdaDrawer.DrawLineDDA(g, frameRed, -22, -16, -4, -16, 2.6f); // Chainstay
            DdaDrawer.DrawLineDDA(g, frameRed, -22, -16, -8, -34, 2.6f); // Seatstay
            DdaDrawer.DrawLineDDA(g, frameRed, -4, -16, -10, -38, 2.8f); // Seat tube
            DdaDrawer.DrawLineDDA(g, frameRed, -4, -16, 14, -34, 2.8f);  // Down tube
            DdaDrawer.DrawLineDDA(g, frameRed, -9, -35, 14, -35, 2.8f);  // Top tube
            DdaDrawer.DrawLineDDA(g, frameRed, 22, -16, 13, -42, 2.8f);  // Fork & stem

            using (Pen barPen = new Pen(Outline, 2.4f))
            {
                g.DrawLine(barPen, -14, -39, -6, -39); // Saddle
                g.DrawLine(barPen, 10, -43, 17, -43);  // Handlebars
            }

            // Headlight glow at night/rain
            if (light.NightFactor > 0.25f || weather != WeatherMode.Clear)
            {
                using (LinearGradientBrush beam = new LinearGradientBrush(
                    new PointF(18, -38), new PointF(78, -38),
                    Color.FromArgb(120, 255, 248, 175), Color.FromArgb(0, 255, 248, 175)))
                {
                    g.FillPolygon(beam, new[]
                    {
                        new PointF(18, -40), new PointF(78, -50),
                        new PointF(78, -22), new PointF(18, -35)
                    });
                }
            }

            // Pedaling rider
            double rad = wheelAngle * Math.PI / 180.0;
            float pedalX = -4f + (float)Math.Cos(rad) * 6f;
            float pedalY = -16f + (float)Math.Sin(rad) * 6f;

            using (SolidBrush skin = new SolidBrush(Color.FromArgb(242, 200, 165)))
            using (SolidBrush jersey = new SolidBrush(Color.FromArgb(250, 130, 52)))
            using (SolidBrush helmet = new SolidBrush(Color.FromArgb(52, 132, 214)))
            using (Pen limbPen = new Pen(Color.FromArgb(44, 54, 72), 4.2f))
            using (Pen armPen = new Pen(Color.FromArgb(250, 130, 52), 3.8f))
            using (Pen outPen = new Pen(Outline, 1.5f))
            {
                limbPen.StartCap = LineCap.Round;
                limbPen.EndCap = LineCap.Round;
                armPen.StartCap = LineCap.Round;
                armPen.EndCap = LineCap.Round;

                // Leg to pedal
                float kneeX = ( -10f + pedalX ) * 0.5f + 5f;
                float kneeY = ( -39f + pedalY ) * 0.5f - 2f;
                g.DrawLine(limbPen, -10f, -39f, kneeX, kneeY);
                g.DrawLine(limbPen, kneeX, kneeY, pedalX, pedalY);

                // Leaning torso
                PointF[] torso =
                {
                    new PointF(-13, -39), new PointF(-6, -39),
                    new PointF(4, -57), new PointF(-4, -59)
                };
                g.FillPolygon(jersey, torso);
                g.DrawPolygon(outPen, torso);

                // Arm reaching handlebar
                g.DrawLine(armPen, 0, -56, 14, -43);

                // Head & aerodynamic helmet
                g.FillEllipse(skin, -3, -70, 11, 11);
                g.DrawEllipse(outPen, -3, -70, 11, 11);
                g.FillPie(helmet, -4.5f, -72f, 14, 11, 180, 195);
                g.DrawPie(outPen, -4.5f, -72f, 14, 11, 180, 195);
            }

            g.Restore(saved);
        }

        private void DrawBikeWheel(Graphics g, float cx, float cy, float r)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(wheelAngle);

            using (Pen tirePen = new Pen(Outline, 3.0f))
            using (Pen spokePen = new Pen(Color.FromArgb(180, 188, 198), 1.2f))
            {
                g.DrawEllipse(tirePen, -r, -r, r * 2, r * 2);
                for (int a = 0; a < 180; a += 45)
                {
                    double rad = a * Math.PI / 180.0;
                    float dx = (float)Math.Cos(rad) * (r - 1.5f);
                    float dy = (float)Math.Sin(rad) * (r - 1.5f);
                    g.DrawLine(spokePen, -dx, -dy, dx, dy);
                }
            }

            g.Restore(saved);
        }
    }
}

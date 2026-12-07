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
    //   Translation    : Move() -> slides continuously along the road
    //   Rotation       : wheels -> RotateTransform
    //   Reflection     : Draw() -> ScaleTransform(-1, 1) when speed < 0
    //   DDA lines      : bus body/windows & straight car segments
    //   Bezier curve   : curved roof and window of the car
    //   Implicit curve : wheels via circle equation x^2 + y^2 = r^2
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
        private float speed;
        private float wheelAngle;

        public float HalfLength => type == VehicleType.Bus ? 170f : 110f;
        private float WheelRadius => type == VehicleType.Bus ? 30f : 24f;

        public float X => x;

        public Vehicle(VehicleType type, float x, int groundY, float speed, Color bodyColor)
        {
            this.type = type;
            this.x = x;
            this.groundY = groundY;
            this.speed = speed;
            this.bodyColor = bodyColor;
        }

        public void SetX(float newX)
        {
            x = newX;
        }

        public void Move()
        {
            x += speed;
            wheelAngle += Math.Abs(speed) / WheelRadius * 180f / (float)Math.PI;
            wheelAngle %= 360f;
        }

        public void Draw(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TranslateTransform(x, groundY);
            if (speed < 0)
                g.ScaleTransform(-1f, 1f); // Reflection: mirror car horizontally

            // Ground contact shadow underneath vehicle
            using (SolidBrush groundShadow = new SolidBrush(Color.FromArgb(105, 10, 12, 16)))
            {
                float shadowW = HalfLength * 2.05f;
                g.FillEllipse(groundShadow, -shadowW / 2f, -10f, shadowW, 18f);
            }

            if (type == VehicleType.Bus) DrawBus(g);
            else DrawCar(g);

            g.Restore(saved);
        }

        private void DrawBus(Graphics g)
        {
            Color topColor = Color.FromArgb(
                Math.Min(255, bodyColor.R + 24),
                Math.Min(255, bodyColor.G + 24),
                Math.Min(255, bodyColor.B + 24));
            Color botColor = Color.FromArgb(
                (int)(bodyColor.R * 0.80f),
                (int)(bodyColor.G * 0.80f),
                (int)(bodyColor.B * 0.80f));

            using (LinearGradientBrush bodyGrad = new LinearGradientBrush(
                new Point(0, -125), new Point(0, -35), topColor, botColor))
            using (SolidBrush stripeBrush = new SolidBrush(Color.FromArgb(245, 245, 240)))
            using (SolidBrush glassBrush = new SolidBrush(Glass))
            using (SolidBrush bumperBrush = new SolidBrush(Color.FromArgb(185, 192, 200)))
            using (SolidBrush headlightGlow = new SolidBrush(Color.FromArgb(75, 255, 245, 160)))
            using (SolidBrush headlightBrush = new SolidBrush(Color.FromArgb(255, 250, 190)))
            using (SolidBrush taillightBrush = new SolidBrush(Color.FromArgb(225, 55, 50)))
            using (Pen glarePen = new Pen(Color.FromArgb(165, 255, 255, 255), 2f))
            {
                // Shaded bus body + DDA outline
                g.FillRectangle(bodyGrad, -170, -125, 340, 90);
                g.FillRectangle(stripeBrush, -168, -68, 336, 10);
                DdaDrawer.DrawRectDDA(g, Outline, -170, -125, 340, 90, 2.5f);

                // Metallic front & rear bumpers
                g.FillRectangle(bumperBrush, -175, -45, 10, 12);
                g.FillRectangle(bumperBrush, 165, -45, 10, 12);

                // Headlight + soft beam & taillight
                g.FillEllipse(headlightGlow, 162, -62, 34, 18);
                g.FillRectangle(headlightBrush, 165, -57, 5, 9);
                g.FillRectangle(taillightBrush, -170, -57, 5, 9);

                // 6 side windows with reflection streaks + DDA outlines
                for (int i = 0; i < 6; i++)
                {
                    float wx = -155 + i * 48;
                    g.FillRectangle(glassBrush, wx, -112, 36, 34);
                    g.DrawLine(glarePen, wx + 5, -83, wx + 28, -107);
                    DdaDrawer.DrawRectDDA(g, Outline, wx, -112, 36, 34, 2f);
                }

                // Front windshield + DDA outline
                g.FillRectangle(glassBrush, 128, -112, 30, 52);
                g.DrawLine(glarePen, 133, -66, 152, -106);
                DdaDrawer.DrawRectDDA(g, Outline, 128, -112, 30, 52, 2f);
            }

            DrawWheel(g, -105, -30, WheelRadius);
            DrawWheel(g, 105, -30, WheelRadius);
        }

        private void DrawCar(Graphics g)
        {
            Color topColor = Color.FromArgb(
                Math.Min(255, bodyColor.R + 28),
                Math.Min(255, bodyColor.G + 28),
                Math.Min(255, bodyColor.B + 28));
            Color botColor = Color.FromArgb(
                (int)(bodyColor.R * 0.76f),
                (int)(bodyColor.G * 0.76f),
                (int)(bodyColor.B * 0.76f));

            using (LinearGradientBrush bodyGrad = new LinearGradientBrush(
                new Point(0, -100), new Point(0, -30), topColor, botColor))
            using (SolidBrush glassBrush = new SolidBrush(Glass))
            using (SolidBrush chromeBrush = new SolidBrush(Color.FromArgb(205, 212, 220)))
            using (SolidBrush headlightGlow = new SolidBrush(Color.FromArgb(75, 255, 245, 160)))
            using (SolidBrush headlightBrush = new SolidBrush(Color.FromArgb(255, 250, 190)))
            using (SolidBrush taillightBrush = new SolidBrush(Color.FromArgb(235, 55, 50)))
            using (Pen glarePen = new Pen(Color.FromArgb(170, 255, 255, 255), 2f))
            using (Pen pen = new Pen(Outline, 2.3f))
            using (GraphicsPath body = new GraphicsPath())
            using (GraphicsPath window = new GraphicsPath())
            {
                pen.LineJoin = LineJoin.Round;

                body.AddLine(-110, -30, -110, -55);
                body.AddLine(-110, -55, -60, -62);
                body.AddBezier(-60, -62, -45, -112, 25, -112, 55, -62);
                body.AddLine(55, -62, 110, -52);
                body.AddLine(110, -52, 110, -30);
                body.CloseFigure();

                g.FillPath(bodyGrad, body);
                g.DrawPath(pen, body);

                // Chrome trim, door handle, headlight & taillight
                g.FillRectangle(chromeBrush, -113, -36, 226, 5);
                g.FillRectangle(chromeBrush, -8, -56, 14, 3);
                g.FillEllipse(headlightGlow, 102, -52, 30, 16);
                g.FillRectangle(headlightBrush, 105, -48, 5, 8);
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

            DrawWheel(g, -62, -24, WheelRadius);
            DrawWheel(g, 62, -24, WheelRadius);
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
}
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

    // Class 4 : Vehicle  (car and bus)
    //   Translation : Move()   -> the vehicle slides along the road and wraps around
    //   Rotation    : wheels   -> RotateTransform, angle grows with the distance travelled
    //   Reflection  : Draw()   -> ScaleTransform(-1, 1) when the vehicle drives to the left
    //   Bezier curve: the roof and window of the car (GraphicsPath.AddBezier)
    //   Implicit curve: the wheels are circles   x² + y² = r²
    //
    // Every vehicle is drawn in LOCAL coordinates: (0, 0) = center of the vehicle, on the ground.
    // Negative y = up.  The vehicle is designed facing RIGHT.
    internal class Vehicle
    {
        private static readonly Color Outline = Color.FromArgb(60, 60, 70);   // same outline color as the buildings
        private static readonly Color Glass = Color.FromArgb(207, 232, 247);
        private static readonly Color Tire = Color.FromArgb(50, 50, 55);
        private static readonly Color Rim = Color.FromArgb(190, 190, 195);

        private readonly VehicleType type;
        private readonly Color bodyColor;
        private readonly int groundY;       // Y where the wheels touch the road
        private float x;                    // center of the vehicle
        private float speed;                // pixels per tick: > 0 goes right, < 0 goes left (mirrored)
        private float wheelAngle;           // degrees

        // Size of the vehicle (also used for the wheel radius and the wrap-around)
        private float HalfLength { get { return type == VehicleType.Bus ? 170f : 110f; } }
        private float WheelRadius { get { return type == VehicleType.Bus ? 30f : 24f; } }

        public float X { get { return x; } }

        public Vehicle(VehicleType type, float x, int groundY, float speed, Color bodyColor)
        {
            this.type = type;
            this.x = x;
            this.groundY = groundY;
            this.speed = speed;
            this.bodyColor = bodyColor;
        }

        // ---------------------------------------------------------------
        // Update the vehicle (call it from a Timer, then panel1.Invalidate())
        // ---------------------------------------------------------------
        public void Move(int panelWidth)
        {
            // translation
            x += speed;

            // wrap around: leaves on one side, comes back on the other
            if (speed > 0 && x > panelWidth + HalfLength) x = -HalfLength;
            if (speed < 0 && x < -HalfLength) x = panelWidth + HalfLength;

            // rotation: arc length = radius * angle  ->  angle = distance / radius
            // |speed| is used because the mirror (reflection) already flips the turning direction
            wheelAngle += Math.Abs(speed) / WheelRadius * 180f / (float)Math.PI;
            wheelAngle %= 360f;
        }

        // ---------------------------------------------------------------
        // Draw the vehicle
        // ---------------------------------------------------------------
        public void Draw(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState saved = g.Save();             // restores transform + smoothing at the end
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TranslateTransform(x, groundY);           // local (0,0) -> position on the road
            if (speed < 0)
                g.ScaleTransform(-1f, 1f);              // reflection: mirror left <-> right

            if (type == VehicleType.Bus) DrawBus(g);
            else DrawCar(g);

            g.Restore(saved);
        }

        // ---------------------------------------------------------------
        // Bus
        // ---------------------------------------------------------------
        private void DrawBus(Graphics g)
        {
            using (SolidBrush bodyBrush = new SolidBrush(bodyColor))
            using (SolidBrush glassBrush = new SolidBrush(Glass))
            using (Pen pen = new Pen(Outline, 2.5f))
            {
                // body
                g.FillRectangle(bodyBrush, -170, -125, 340, 90);
                g.DrawRectangle(pen, -170, -125, 340, 90);

                // 6 side windows
                for (int i = 0; i < 6; i++)
                {
                    float wx = -155 + i * 48;
                    g.FillRectangle(glassBrush, wx, -112, 36, 34);
                    g.DrawRectangle(pen, wx, -112, 36, 34);
                }

                // front window (the front of the bus is on the right)
                g.FillRectangle(glassBrush, 128, -112, 30, 52);
                g.DrawRectangle(pen, 128, -112, 30, 52);
            }

            DrawWheel(g, -105, -30, WheelRadius);
            DrawWheel(g, 105, -30, WheelRadius);
        }

        // ---------------------------------------------------------------
        // Car
        // ---------------------------------------------------------------
        private void DrawCar(Graphics g)
        {
            using (SolidBrush bodyBrush = new SolidBrush(bodyColor))
            using (SolidBrush glassBrush = new SolidBrush(Glass))
            using (Pen pen = new Pen(Outline, 2.5f))
            using (GraphicsPath body = new GraphicsPath())
            using (GraphicsPath window = new GraphicsPath())
            {
                pen.LineJoin = LineJoin.Round;

                // body = straight lines + one Bezier curve for the roof
                body.AddLine(-110, -30, -110, -55);                                  // back
                body.AddLine(-110, -55, -60, -62);                                   // trunk
                body.AddBezier(-60, -62, -45, -112, 25, -112, 55, -62);              // roof (Bezier)
                body.AddLine(55, -62, 110, -52);                                     // hood
                body.AddLine(110, -52, 110, -30);                                    // front
                body.CloseFigure();

                g.FillPath(bodyBrush, body);
                g.DrawPath(pen, body);

                // window = a smaller Bezier arch under the roof
                window.AddBezier(-48, -65, -38, -100, 18, -100, 40, -65);
                window.CloseFigure();

                g.FillPath(glassBrush, window);
                g.DrawPath(pen, window);
            }

            DrawWheel(g, -62, -24, WheelRadius);
            DrawWheel(g, 62, -24, WheelRadius);
        }

        // ---------------------------------------------------------------
        // Wheel: circles (implicit equation) + spokes turned by RotateTransform
        // (cx, cy) = wheel center in local coordinates
        // ---------------------------------------------------------------
        private void DrawWheel(Graphics g, float cx, float cy, float radius)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(wheelAngle);              // rotation: everything below spins around the wheel center

            float rim = radius * 0.6f;

            using (SolidBrush outlineBrush = new SolidBrush(Outline))
            using (SolidBrush tireBrush = new SolidBrush(Tire))
            using (SolidBrush rimBrush = new SolidBrush(Rim))
            using (SolidBrush boltBrush = new SolidBrush(Color.FromArgb(217, 83, 79)))
            using (Pen spokePen = new Pen(Color.FromArgb(110, 110, 120), 3f))
            {
                FillCircle(g, outlineBrush, 0, 0, radius + 2);   // outline
                FillCircle(g, tireBrush, 0, 0, radius);          // tire
                FillCircle(g, rimBrush, 0, 0, rim);              // rim

                // spokes (cross)
                g.DrawLine(spokePen, -rim, 0, rim, 0);
                g.DrawLine(spokePen, 0, -rim, 0, rim);

                FillCircle(g, tireBrush, 0, 0, radius * 0.15f);  // hub
                FillCircle(g, boltBrush, rim * 0.75f, 0, 5f);    // red bolt: shows that the wheel turns
            }

            g.Restore(saved);
        }

        // Fills a circle using its IMPLICIT equation   x² + y² = r²
        // For every row y between -r and +r:   x = ± sqrt(r² - y²)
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

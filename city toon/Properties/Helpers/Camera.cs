using System;
using System.Collections.Generic;
using System.Drawing;

namespace city_toon.Properties.Helpers
{
    public enum TimeOfDay
    {
        Day,
        Sunset,
        Night,
        Auto
    }

    public enum WeatherMode
    {
        Clear,
        Rain,
        Snow
    }

    // Shared DDA line-drawing helper for outlines (buildings, houses, windows, doors, road, vehicles, rain)
    public static class DdaDrawer
    {
        private static readonly Dictionary<int, SolidBrush> BrushCache = new Dictionary<int, SolidBrush>();

        private static SolidBrush GetBrush(Color color)
        {
            int key = color.ToArgb();
            if (!BrushCache.TryGetValue(key, out SolidBrush? br))
            {
                br = new SolidBrush(color);
                BrushCache[key] = br;
            }
            return br;
        }

        public static void DrawLineDDA(Graphics g, Color color, float x0, float y0, float x1, float y1, float thickness = 2.5f)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
            int steps = (int)(dist / 2f);

            float half = thickness / 2f;
            SolidBrush br = GetBrush(color);

            if (steps <= 0)
            {
                g.FillRectangle(br, x0 - half, y0 - half, thickness, thickness);
                return;
            }

            float xInc = dx / steps;
            float yInc = dy / steps;
            float x = x0;
            float y = y0;

            for (int i = 0; i <= steps; i++)
            {
                g.FillRectangle(br, x - half, y - half, thickness, thickness);
                x += xInc;
                y += yInc;
            }
        }

        public static void DrawRectDDA(Graphics g, Color color, float x, float y, float w, float h, float thickness = 2.5f)
        {
            DrawLineDDA(g, color, x, y, x + w, y, thickness);
            DrawLineDDA(g, color, x + w, y, x + w, y + h, thickness);
            DrawLineDDA(g, color, x + w, y + h, x, y + h, thickness);
            DrawLineDDA(g, color, x, y + h, x, y, thickness);
        }

        public static void DrawPolygonDDA(Graphics g, Color color, PointF[] pts, float thickness = 2.5f)
        {
            if (pts == null || pts.Length < 2) return;
            for (int i = 0; i < pts.Length; i++)
            {
                PointF a = pts[i];
                PointF b = pts[(i + 1) % pts.Length];
                DrawLineDDA(g, color, a.X, a.Y, b.X, b.Y, thickness);
            }
        }
    }

    // Continuous 24-hour lighting state derived from TimeOfDay / Auto arc progress
    public struct LightingState
    {
        public float Daylight;     // 1.0 = full noon day, 0.0 = midnight
        public float SunsetGlow;   // 1.0 = peak golden/pink sunset, 0.0 = none
        public float NightFactor;  // 1.0 = full night, 0.0 = day
        public float SunArcT;      // 0..1 across daytime sky
        public float MoonArcT;     // 0..1 across nighttime sky
        public float ShadowShear;  // Dynamic shadow slant angle driven by sun position

        public static LightingState From(TimeOfDay mode, float autoCycle01)
        {
            // Map fixed modes onto representative positions along the 24h cycle
            float t = mode switch
            {
                TimeOfDay.Day => 0.30f,     // ~11:15 AM
                TimeOfDay.Sunset => 0.52f,  // ~6:30 PM
                TimeOfDay.Night => 0.82f,   // ~11:40 PM
                _ => autoCycle01 - (float)Math.Floor(autoCycle01)
            };

            // Daytime spans t in [0.05, 0.55], Night spans [0.55, 1.05]
            float sunArc = t <= 0.55f
                ? Math.Max(0f, Math.Min(1f, (t - 0.05f) / 0.50f))
                : 0f;

            float moonT = t >= 0.55f ? (t - 0.55f) / 0.50f : (t + 0.45f) / 0.50f;
            float moonArc = Math.Max(0f, Math.Min(1f, moonT));

            float sunElev = t <= 0.55f ? (float)Math.Sin(sunArc * Math.PI) : 0f;
            float sunset = (float)Math.Exp(-Math.Pow((t - 0.51f) / 0.065f, 2.0))
                         + 0.65f * (float)Math.Exp(-Math.Pow((t - 0.08f) / 0.055f, 2.0));
            sunset = Math.Max(0f, Math.Min(1f, sunset));

            float daylight = Math.Max(0f, Math.Min(1f, sunElev * 1.25f));
            float night = Math.Max(0f, Math.Min(1f, 1f - daylight - sunset * 0.45f));

            // Shadow shear sweeps from left (-0.85) in morning to right (+0.95) at sunset
            float shear = t <= 0.55f
                ? -0.75f + 1.70f * sunArc
                : 0.65f;

            return new LightingState
            {
                Daylight = daylight,
                SunsetGlow = sunset,
                NightFactor = night,
                SunArcT = sunArc,
                MoonArcT = moonArc,
                ShadowShear = shear
            };
        }

        public static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    // Camera window: moves across the infinite looping scene (Translation), zooms (Scaling), clips (Cohen-Sutherland)
    public class Camera
    {
        public float X, Y;                 // center of the window, in WORLD coordinates
        public float Zoom = 1f;            // 1 = normal, >1 zoom in, <1 zoom out
        public Rectangle Viewport;         // where the camera image is drawn on screen
        public SizeF World = new SizeF(1800, 1200);

        public const float MinZoom = 0.5f, MaxZoom = 3f;

        public RectangleF Window
        {
            get
            {
                float w = Viewport.Width / Zoom, h = Viewport.Height / Zoom;
                return new RectangleF(X - w / 2, Y - h / 2, w, h);
            }
        }

        // ---- Translation (move camera) ----
        public void Move(float dx, float dy) { X += dx; Y += dy; Clamp(); }

        // ---- Scaling (zoom around the window center) ----
        public void SetZoom(float z)
        {
            Zoom = Math.Max(MinZoom, Math.Min(MaxZoom, z));
            Clamp();
        }

        // ---- Follow a target smoothly (used by btn_follow) ----
        public void Follow(float tx, float ty, float smooth = 0.35f)
        {
            X += (tx - X) * smooth;
            Y += (ty - Y) * smooth;
            Clamp();
        }

        // Clamp Y vertically to keep sky/ground framed; X is unbounded so the city loops seamlessly
        void Clamp()
        {
            RectangleF w = Window;
            float hh = w.Height / 2;
            Y = World.Height <= w.Height ? World.Height / 2 : Math.Max(hh, Math.Min(World.Height - hh, Y));
        }

        // Apply world -> screen transform to Graphics (translate + scale + clip)
        public void Apply(Graphics g)
        {
            RectangleF w = Window;
            g.SetClip(Viewport);
            g.TranslateTransform(Viewport.X, Viewport.Y);
            g.ScaleTransform(Zoom, Zoom);
            g.TranslateTransform(-w.Left, -w.Top);
        }

        public PointF ToScreen(PointF p)
        {
            RectangleF w = Window;
            return new PointF(Viewport.X + (p.X - w.Left) * Zoom, Viewport.Y + (p.Y - w.Top) * Zoom);
        }

        // ---- Cohen-Sutherland line clipping against the camera window ----
        const int INSIDE = 0, LEFT = 1, RIGHT = 2, BOTTOM = 4, TOP = 8;

        static int Code(float x, float y, RectangleF r)
        {
            int c = INSIDE;
            if (x < r.Left) c |= LEFT; else if (x > r.Right) c |= RIGHT;
            if (y < r.Top) c |= TOP; else if (y > r.Bottom) c |= BOTTOM;
            return c;
        }

        public bool ClipLine(ref float x0, ref float y0, ref float x1, ref float y1)
        {
            RectangleF r = Window;
            int c0 = Code(x0, y0, r), c1 = Code(x1, y1, r);
            while (true)
            {
                if ((c0 | c1) == 0) return true;
                if ((c0 & c1) != 0) return false;
                int co = c0 != 0 ? c0 : c1;
                float x = 0, y = 0;
                if ((co & TOP) != 0) { x = x0 + (x1 - x0) * (r.Top - y0) / (y1 - y0); y = r.Top; }
                else if ((co & BOTTOM) != 0) { x = x0 + (x1 - x0) * (r.Bottom - y0) / (y1 - y0); y = r.Bottom; }
                else if ((co & RIGHT) != 0) { y = y0 + (y1 - y0) * (r.Right - x0) / (x1 - x0); x = r.Right; }
                else { y = y0 + (y1 - y0) * (r.Left - x0) / (x1 - x0); x = r.Left; }
                if (co == c0) { x0 = x; y0 = y; c0 = Code(x0, y0, r); }
                else { x1 = x; y1 = y; c1 = Code(x1, y1, r); }
            }
        }

        public void DrawLineDDA(Graphics g, Color col, float x0, float y0, float x1, float y1)
        {
            if (!ClipLine(ref x0, ref y0, ref x1, ref y1)) return;
            PointF a = ToScreen(new PointF(x0, y0)), b = ToScreen(new PointF(x1, y1));
            DdaDrawer.DrawLineDDA(g, col, a.X, a.Y, b.X, b.Y, 2f);
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace city_toon.Properties.Helpers
{
    // Explicit curve y = f(x): y = baseY + amplitude * sin(2*pi*x / wavelength + phase)
    // Supports parallax depth layers, continuous 24h lighting, and atmospheric depth haze
    internal class Hills
    {
        private const int Step = 4;

        public void DrawFarHills(int groundY, int panelWidth, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color dayTop = Color.FromArgb(158, 204, 184);
            Color dayBot = Color.FromArgb(124, 178, 152);
            Color dayRim = Color.FromArgb(195, 232, 215);
            Color dayOut = Color.FromArgb(95, 135, 125);

            Color sunTop = Color.FromArgb(165, 118, 138);
            Color sunBot = Color.FromArgb(124, 86, 112);
            Color sunRim = Color.FromArgb(238, 165, 135);
            Color sunOut = Color.FromArgb(95, 68, 88);

            Color ngtTop = Color.FromArgb(36, 56, 86);
            Color ngtBot = Color.FromArgb(24, 38, 62);
            Color ngtRim = Color.FromArgb(68, 96, 138);
            Color ngtOut = Color.FromArgb(20, 30, 50);

            Color top = Blend3(dayTop, sunTop, ngtTop, light);
            Color bot = Blend3(dayBot, sunBot, ngtBot, light);
            Color rim = Blend3(dayRim, sunRim, ngtRim, light);
            Color outline = Blend3(dayOut, sunOut, ngtOut, light);

            if (weather != WeatherMode.Clear)
            {
                top = Desaturate(top, 0.30f);
                bot = Desaturate(bot, 0.30f);
            }

            DrawHillLayer(g, 395f, 52f, 900f, 0.6f, top, bot, rim, outline, groundY, panelWidth);
            g.SmoothingMode = oldMode;
        }

        public void DrawNearHills(int groundY, int panelWidth, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color dayTop = Color.FromArgb(124, 194, 112);
            Color dayBot = Color.FromArgb(84, 156, 78);
            Color dayRim = Color.FromArgb(165, 224, 145);
            Color dayOut = Color.FromArgb(62, 105, 65);

            Color sunTop = Color.FromArgb(148, 136, 84);
            Color sunBot = Color.FromArgb(98, 96, 62);
            Color sunRim = Color.FromArgb(230, 182, 110);
            Color sunOut = Color.FromArgb(74, 70, 48);

            Color ngtTop = Color.FromArgb(28, 52, 68);
            Color ngtBot = Color.FromArgb(18, 36, 48);
            Color ngtRim = Color.FromArgb(56, 88, 112);
            Color ngtOut = Color.FromArgb(16, 28, 38);

            Color top = Blend3(dayTop, sunTop, ngtTop, light);
            Color bot = Blend3(dayBot, sunBot, ngtBot, light);
            Color rim = Blend3(dayRim, sunRim, ngtRim, light);
            Color outline = Blend3(dayOut, sunOut, ngtOut, light);

            if (weather != WeatherMode.Clear)
            {
                top = Desaturate(top, 0.25f);
                bot = Desaturate(bot, 0.25f);
            }

            DrawHillLayer(g, 470f, 40f, 600f, 2.2f, top, bot, rim, outline, groundY, panelWidth);
            g.SmoothingMode = oldMode;
        }

        // Soft atmospheric mist band between hill ridges and city skyline for depth separation
        public void DrawAtmosphericHaze(int x, int topY, int bottomY, int width, LightingState light, WeatherMode weather, PaintEventArgs e)
        {
            int height = bottomY - topY;
            if (height <= 0) return;

            Color hazeBase = Blend3(
                Color.FromArgb(205, 232, 250),
                Color.FromArgb(255, 196, 145),
                Color.FromArgb(32, 48, 82),
                light);

            int maxAlpha = weather != WeatherMode.Clear ? 115 : 68;

            using (LinearGradientBrush mist = new LinearGradientBrush(
                new Point(x, topY), new Point(x, bottomY),
                Color.FromArgb(0, hazeBase), Color.FromArgb(maxAlpha, hazeBase)))
            {
                mist.WrapMode = WrapMode.TileFlipXY;
                e.Graphics.FillRectangle(mist, x, topY, width, height);
            }
        }

        private void DrawHillLayer(Graphics g, float baseY, float amplitude, float wavelength,
                                   float phase, Color topColor, Color bottomColor,
                                   Color rimColor, Color outlineColor, int groundY, int panelWidth)
        {
            int count = panelWidth / Step + 2;
            PointF[] curve = new PointF[count];
            PointF[] rimCurve = new PointF[count];

            for (int i = 0; i < count; i++)
            {
                float x = Math.Min(i * Step, panelWidth);
                float y = F(x, baseY, amplitude, wavelength, phase);
                curve[i] = new PointF(x, y);
                rimCurve[i] = new PointF(x, y + 3f);
            }

            PointF[] shape = new PointF[count + 2];
            curve.CopyTo(shape, 0);
            shape[count] = new PointF(panelWidth, groundY);
            shape[count + 1] = new PointF(0, groundY);

            float minY = baseY - amplitude - 5f;
            using (LinearGradientBrush gradBrush = new LinearGradientBrush(
                new PointF(0, minY), new PointF(0, groundY), topColor, bottomColor))
            using (Pen rimPen = new Pen(rimColor, 3f))
            using (Pen pen = new Pen(outlineColor, 2f))
            {
                gradBrush.WrapMode = WrapMode.TileFlipXY;
                rimPen.LineJoin = LineJoin.Round;
                pen.LineJoin = LineJoin.Round;

                g.FillPolygon(gradBrush, shape);
                g.DrawLines(rimPen, rimCurve);
                g.DrawLines(pen, curve);
            }
        }

        private float F(float x, float baseY, float amplitude, float wavelength, float phase)
        {
            return baseY + amplitude * (float)Math.Sin(2.0 * Math.PI * x / wavelength + phase);
        }

        private Color Blend3(Color day, Color sunset, Color night, LightingState light)
        {
            Color c = LightingState.LerpColor(night, day, light.Daylight);
            return LightingState.LerpColor(c, sunset, light.SunsetGlow);
        }

        private Color Desaturate(Color c, float amount)
        {
            int gray = (int)(c.R * 0.3 + c.G * 0.59 + c.B * 0.11);
            return Color.FromArgb(
                (int)(c.R + (gray - c.R) * amount),
                (int)(c.G + (gray - c.G) * amount),
                (int)(c.B + (gray - c.B) * amount));
        }
    }
}

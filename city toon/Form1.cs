using System;
using System.Drawing;
using System.Windows.Forms;
using city_toon.Properties.Helpers;

namespace city_toon
{
    public partial class Form1 : Form
    {
        private const int WorldWidth = 1800;
        private const int WorldHeight = 1200;

        Vehicle bus = new Vehicle(VehicleType.Bus, 300, 1030, 6f, Color.FromArgb(242, 169, 59));
        Vehicle car = new Vehicle(VehicleType.Car, 1100, 910, -7f, Color.FromArgb(217, 83, 79));
        System.Windows.Forms.Timer timer1 = new System.Windows.Forms.Timer();

        Camera cam = new Camera();
        float busX = 300, busY = 910;

        public Form1()
        {
            InitializeComponent();
            InitCamera();

            timer1.Interval = 16; // ~60 FPS
            timer1.Tick += (s, ev) =>
            {
                bus.Move();
                car.Move();

                busX = bus.X;
                busY = bus.groundY - 120;

                UpdateCamera();

                // Recycle oncoming car only after it completely exits the left edge of the camera window
                RectangleF win = cam.Window;
                float offscreenMargin = car.HalfLength + 150f;

                if (car.X < win.Left - offscreenMargin || car.X > win.Right + offscreenMargin * 2f)
                {
                    car.SetX(win.Right + offscreenMargin);
                }

                // Periodically rebase coordinates by an exact multiple of WorldWidth
                if (bus.X > WorldWidth * 50f)
                {
                    float rebase = WorldWidth * 50f;
                    bus.SetX(bus.X - rebase);
                    car.SetX(car.X - rebase);
                    cam.X -= rebase;
                    busX = bus.X;
                }
            };
            timer1.Start();

            typeof(Panel).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(panel1, true);
        }

        private void initialMark(int num, Road r, PaintEventArgs e)
        {
            int newX = 40;
            int currY = 920;

            for (int i = 0; i < num; i++)
            {
                if (!(newX < 410 && newX + 140 > 280))
                {
                    r.DrawMarkers(newX, currY, e);
                }
                newX += 225;
            }
        }

        // Draws repeating city elements (clouds, hills, buildings, houses, trees, road, crosswalk, lamps)
        private void DrawCityTile(Graphics g, PaintEventArgs e)
        {
            Sky s = new Sky();
            s.DrawCloud(200, 140, 500, 240, e);
            s.DrawCloud(1000, 130, 1550, 230, e);
            s.DrawCloud(560, 150, 860, 240, e);

            Hills h = new Hills();
            h.DrawHills(700, WorldWidth, e);

            Road r = new Road();
            r.DrawPath(0, 700, WorldWidth, 800, e);
            r.DrawPath(0, 1050, WorldWidth, WorldHeight, e);

            Buildings b = new Buildings();
            b.DrawBuildings(782, e);

            House ho = new House();
            ho.DrawHouse(492, 782, 150, 115,
                Color.FromArgb(245, 200, 110), Color.FromArgb(190, 80, 70), false, e);
            ho.DrawHouse(1430, 782, 150, 115,
                Color.FromArgb(245, 200, 110), Color.FromArgb(190, 80, 70), true, e);

            Trees t = new Trees();
            t.DrawTrees(782, e);

            r.DrawRoad(0, 800, WorldWidth, 1050, e);
            initialMark(8, r, e);
            r.DrawCrosswalk(300, 804, 90, 242, e);

            StreetLamps lamps = new StreetLamps();
            lamps.DrawLamps(794, e);

            CrosswalkScene crosswalkScene = new CrosswalkScene();
            crosswalkScene.Draw(300, 90, 794, e);
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            cam.Viewport = new Rectangle(0, 0, panel1.Width, panel1.Height);

            var state = g.Save();
            cam.Apply(g);

            RectangleF win = cam.Window;
            int skyLeft = (int)Math.Floor(win.Left) - 10;
            int skyWidth = (int)Math.Ceiling(win.Width) + 20;
            int skyTop = Math.Min(-50, (int)Math.Floor(win.Top) - 50);

            // 1. Draw one continuous sky rectangle (no seam at y = 0) & lower grass fill
            Sky sky = new Sky();
            sky.DrawSky(skyLeft, skyTop, 705, skyWidth, e);

            using (SolidBrush lowerGrass = new SolidBrush(Color.FromArgb(84, 154, 74)))
            {
                g.FillRectangle(lowerGrass, skyLeft, 1045, skyWidth, win.Bottom - 1035);
            }

            // 2. Draw the Sun ONCE (outside the tile loop so it never duplicates)
            int sunX = (int)Math.Round(win.Left + 220f);
            sky.DrawingSun(sunX, 180, 90, e);

            // 3. Tile the repeating city scenery in front of the sky and sun
            int firstTile = (int)Math.Floor(win.Left / WorldWidth);
            int lastTile = (int)Math.Floor(win.Right / WorldWidth);

            for (int tile = firstTile; tile <= lastTile; tile++)
            {
                var tileState = g.Save();
                g.TranslateTransform(tile * WorldWidth, 0);
                DrawCityTile(g, e);
                g.Restore(tileState);
            }

            // 4. Draw vehicles
            car.Draw(e);
            bus.Draw(e);

            g.Restore(state);
            g.DrawRectangle(Pens.Black, 0, 0, panel1.Width - 1, panel1.Height - 1);
        }

        void InitCamera()
        {
            cam.Viewport = new Rectangle(0, 0, panel1.Width, panel1.Height);

            trk_zoom.Minimum = 5;
            trk_zoom.Maximum = 30;
            trk_zoom.Value = 10;
            trk_zoom.TabStop = false;
            btn_follow.TabStop = false;

            trk_zoom.Scroll += (s, e) =>
            {
                cam.SetZoom(trk_zoom.Value / 10f);
                panel1.Invalidate();
            };

            cam.World = new SizeF(WorldWidth, WorldHeight);
            cam.X = bus.X;
            cam.Y = bus.groundY - 120;

            MouseWheel += (s, e) =>
            {
                cam.SetZoom(cam.Zoom + (e.Delta > 0 ? 0.1f : -0.1f));
                trk_zoom.Value = (int)Math.Round(cam.Zoom * 10);
                panel1.Invalidate();
            };
        }

        void btn_follow_CheckedChanged(object sender, EventArgs e)
        {
            panel1.Focus();
            UpdateCamera();
        }

        void UpdateCamera()
        {
            if (btn_follow.Checked)
                cam.Follow(busX, busY, 0.35f);
            panel1.Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!btn_follow.Checked)
            {
                float step = 30f / cam.Zoom;
                switch (keyData)
                {
                    case Keys.Left: cam.Move(-step, 0); panel1.Invalidate(); return true;
                    case Keys.Right: cam.Move(step, 0); panel1.Invalidate(); return true;
                    case Keys.Up: cam.Move(0, -step); panel1.Invalidate(); return true;
                    case Keys.Down: cam.Move(0, step); panel1.Invalidate(); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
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
        private const int CrosswalkOffset = 300;
        private const int BusStopOffset = 676;

        Vehicle bus = new Vehicle(VehicleType.Bus, 300, 1030, 6f, Color.FromArgb(242, 169, 59));
        Vehicle car = new Vehicle(VehicleType.Car, 1100, 910, -7f, Color.FromArgb(217, 83, 79));
        Cyclist cyclist = new Cyclist(520, 822, 4.2f);
        System.Windows.Forms.Timer timer1 = new System.Windows.Forms.Timer();

        Camera cam = new Camera();
        float busX = 300, busY = 910;

        // Time of Day & Weather states
        private TimeOfDay currentTime = TimeOfDay.Day;
        private WeatherMode currentWeather = WeatherMode.Clear;
        private float autoCycle01 = 0.28f;
        private bool isPaused = false;
        private float animTime = 0f;
        private float cloudDriftX = 0f;

        // Crosswalk cycle state (14s cycle: 8s Red for pedestrians, 6s Green for pedestrians)
        private bool isPedestrianGreen = false;
        private float pedestrianWalkT = 0f;
        private bool pedestriansReversed = false;

        // Interactive Bus Stop & Boarding Easter Egg state
        private bool busStopRequested = false;
        private bool userBoardedBus = false;
        private float boardingTimer = 0f;

        // Extra HUD controls
        private Label lbl_zoom = new Label();
        private Button btn_time = new Button();
        private Button btn_weather = new Button();
        private Button btn_board = new Button();
        private Button btn_reset = new Button();

        public Form1()
        {
            InitializeComponent();
            InitCamera();

            timer1.Interval = 16; // ~60 FPS
            timer1.Tick += (s, ev) =>
            {
                if (isPaused) return;

                float dt = 0.016f;
                animTime += dt;

                if (currentTime == TimeOfDay.Auto)
                {
                    autoCycle01 = (autoCycle01 + dt / 48f) % 1.0f; // 48s full 24h day-night cycle
                    UpdateTimeButtonLabel();
                }

                // Wind-drifted clouds (faster in rain/snow)
                float windSpeed = currentWeather == WeatherMode.Rain ? 1.05f : 0.45f;
                cloudDriftX = (cloudDriftX + windSpeed) % WorldWidth;

                // Crosswalk signal & pedestrian crossing cycle (14s per full cycle)
                const float cycleLen = 14.0f;
                int cycleIndex = (int)(animTime / cycleLen);
                float phase = animTime % cycleLen;

                pedestriansReversed = (cycleIndex % 2) == 1;
                isPedestrianGreen = phase >= 8.0f;
                pedestrianWalkT = isPedestrianGreen
                    ? Math.Min(1f, Math.Max(0f, (phase - 8.4f) / 4.8f))
                    : 0f;

                // Move vehicles & cyclist (bus also stops at bus stop when requested)
                bus.Move(isPedestrianGreen, WorldWidth, CrosswalkOffset, busStopRequested, BusStopOffset);
                car.Move(isPedestrianGreen, WorldWidth, CrosswalkOffset);
                cyclist.Move(isPedestrianGreen, WorldWidth, CrosswalkOffset);

                // Handle boarding / exiting the bus once its folding door opens at the bus stop
                if (busStopRequested && bus.DoorOpenAmount > 0.85f)
                {
                    boardingTimer += dt;
                    if (boardingTimer >= 0.65f)
                    {
                        userBoardedBus = !userBoardedBus;
                        busStopRequested = false;
                        boardingTimer = 0f;
                        btn_board.Text = userBoardedBus ? "Exit Bus (B)" : "Board Bus (B)";
                    }
                }
                else
                {
                    boardingTimer = 0f;
                }

                busX = bus.X;
                busY = bus.groundY - 120;

                UpdateCamera();

                // Recycle oncoming car & cyclist relative to camera window
                RectangleF win = cam.Window;
                float offscreenMargin = car.HalfLength + 150f;

                if (car.X < win.Left - offscreenMargin || car.X > win.Right + offscreenMargin * 2f)
                {
                    car.SetX(win.Right + offscreenMargin);
                }

                if (cyclist.X < win.Left - 350f || cyclist.X > win.Right + 450f)
                {
                    cyclist.SetX(win.Left - 140f);
                }

                // Periodically rebase coordinates by an exact multiple of WorldWidth
                if (bus.X > WorldWidth * 50f)
                {
                    float rebase = WorldWidth * 50f;
                    bus.SetX(bus.X - rebase);
                    car.SetX(car.X - rebase);
                    cyclist.SetX(cyclist.X - rebase);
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
                if (!(newX < CrosswalkOffset + 110 && newX + 140 > CrosswalkOffset - 20))
                {
                    r.DrawMarkers(newX, currY, e);
                }
                newX += 225;
            }
        }

        private void DrawCityTile(Graphics g, LightingState light, PaintEventArgs e)
        {
            Road r = new Road();
            r.DrawPath(0, 700, WorldWidth, 800, light, currentWeather, e);
            r.DrawPath(0, 1050, WorldWidth, WorldHeight, light, currentWeather, e);

            Buildings b = new Buildings();
            b.DrawBuildings(782, light, currentWeather, e);

            House ho = new House();
            ho.DrawHouse(492, 782, 150, 115,
                Color.FromArgb(245, 200, 110), Color.FromArgb(190, 80, 70), false, animTime, light, currentWeather, e);
            ho.DrawHouse(1430, 782, 150, 115,
                Color.FromArgb(245, 200, 110), Color.FromArgb(190, 80, 70), true, animTime, light, currentWeather, e);

            BusStopShelter shelter = new BusStopShelter();
            shelter.Draw(BusStopOffset, 782, light, busStopRequested, e);

            Trees t = new Trees();
            t.DrawTrees(782, light, currentWeather, e);

            r.DrawRoad(0, 800, WorldWidth, 1050, light, currentWeather, e);
            r.DrawWetReflections(800, CrosswalkOffset, isPedestrianGreen, light, currentWeather, animTime, e);
            initialMark(8, r, e);
            r.DrawCrosswalk(CrosswalkOffset, 804, 90, 242, e);

            StreetLamps lamps = new StreetLamps();
            lamps.DrawLamps(794, light, currentWeather, e);

            CrosswalkScene crosswalkScene = new CrosswalkScene();
            crosswalkScene.Draw(CrosswalkOffset, 90, 794, 1068,
                isPedestrianGreen, pedestrianWalkT, pedestriansReversed,
                busStopRequested, userBoardedBus, animTime, e);
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            cam.Viewport = new Rectangle(0, 0, panel1.Width, panel1.Height);
            LightingState light = LightingState.From(currentTime, autoCycle01);

            var state = g.Save();
            cam.Apply(g);

            RectangleF win = cam.Window;
            int skyLeft = (int)Math.Floor(win.Left) - 10;
            int skyWidth = (int)Math.Ceiling(win.Width) + 20;
            int skyTop = Math.Min(-50, (int)Math.Floor(win.Top) - 50);

            // 1. Continuous sky gradient + lower grass fill
            Sky sky = new Sky();
            sky.DrawSky(skyLeft, skyTop, 705, skyWidth, light, currentWeather, e);

            Color lowerGrassColor = currentWeather == WeatherMode.Snow
                ? LightingState.LerpColor(Color.FromArgb(145, 165, 190), Color.FromArgb(212, 224, 236), light.Daylight)
                : LightingState.LerpColor(
                    LightingState.LerpColor(Color.FromArgb(18, 44, 30), Color.FromArgb(84, 154, 74), light.Daylight),
                    Color.FromArgb(88, 118, 56), light.SunsetGlow);

            using (SolidBrush lowerGrass = new SolidBrush(lowerGrassColor))
            {
                g.FillRectangle(lowerGrass, skyLeft, 1045, skyWidth, win.Bottom - 1035);
            }

            // 2. Single Sun / Moon Arc + Lens Flare + Stars + Bezier Bird Flock
            sky.DrawCelestialBody(win, animTime, light, currentWeather, e);
            sky.DrawBirds(win.Left + 620f, animTime, light, currentWeather, e);

            // 3. Drifting Bezier Clouds
            int firstCloudTile = (int)Math.Floor((win.Left - cloudDriftX) / WorldWidth);
            int lastCloudTile = (int)Math.Floor((win.Right - cloudDriftX) / WorldWidth);
            for (int tile = firstCloudTile; tile <= lastCloudTile; tile++)
            {
                var cState = g.Save();
                g.TranslateTransform(cloudDriftX + tile * WorldWidth, 0);
                sky.DrawCloud(200, 140, 500, 240, light, currentWeather, e);
                sky.DrawCloud(1000, 130, 1550, 230, light, currentWeather, e);
                sky.DrawCloud(560, 150, 860, 240, light, currentWeather, e);
                g.Restore(cState);
            }

            // 4. Parallax Sine Hills + Atmospheric Depth Haze
            Hills hills = new Hills();
            float farShift = cam.X * 0.70f;
            int firstFar = (int)Math.Floor((win.Left - farShift) / WorldWidth);
            int lastFar = (int)Math.Floor((win.Right - farShift) / WorldWidth);
            for (int tile = firstFar; tile <= lastFar; tile++)
            {
                var hState = g.Save();
                g.TranslateTransform(farShift + tile * WorldWidth, 0);
                hills.DrawFarHills(700, WorldWidth, light, currentWeather, e);
                g.Restore(hState);
            }

            hills.DrawAtmosphericHaze(skyLeft, 340, 520, skyWidth, light, currentWeather, e);

            float nearShift = cam.X * 0.45f;
            int firstNear = (int)Math.Floor((win.Left - nearShift) / WorldWidth);
            int lastNear = (int)Math.Floor((win.Right - nearShift) / WorldWidth);
            for (int tile = firstNear; tile <= lastNear; tile++)
            {
                var hState = g.Save();
                g.TranslateTransform(nearShift + tile * WorldWidth, 0);
                hills.DrawNearHills(700, WorldWidth, light, currentWeather, e);
                g.Restore(hState);
            }

            hills.DrawAtmosphericHaze(skyLeft, 440, 705, skyWidth, light, currentWeather, e);

            // 5. Foreground City Tiles
            int firstTile = (int)Math.Floor(win.Left / WorldWidth);
            int lastTile = (int)Math.Floor(win.Right / WorldWidth);

            for (int tile = firstTile; tile <= lastTile; tile++)
            {
                var tileState = g.Save();
                g.TranslateTransform(tile * WorldWidth, 0);
                DrawCityTile(g, light, e);
                g.Restore(tileState);
            }

            // 6. Animated Cyclist, Oncoming Car, and Bus (with seated user character when boarded)
            cyclist.Draw(light, currentWeather, e);
            car.Draw(light, currentWeather, animTime, false, null, e);
            bus.Draw(light, currentWeather, animTime, userBoardedBus,
                gBus => CrosswalkScene.DrawSeatedUserInBus(gBus, animTime), e);

            // 7. Foreground Grass Props (Bushes, Park Benches, Fire Hydrants)
            ForegroundProps props = new ForegroundProps();
            for (int tile = firstTile; tile <= lastTile; tile++)
            {
                var pState = g.Save();
                g.TranslateTransform(tile * WorldWidth, 0);
                props.Draw(1056, light, currentWeather, e);
                g.Restore(pState);
            }

            // 8. Weather Particles (Rain streaks + splashes or Snowflakes)
            WeatherEffects weatherFx = new WeatherEffects();
            weatherFx.Draw(win, currentWeather, animTime, e);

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

            // Live Zoom Percentage Label
            lbl_zoom.AutoSize = true;
            lbl_zoom.Location = new Point(462, 748);
            lbl_zoom.Text = "Zoom: 100%";

            // Time of Day Cycle Button (Day -> Sunset -> Night -> Auto 24h)
            btn_time.Location = new Point(560, 743);
            btn_time.Size = new Size(148, 30);
            btn_time.Text = "Mode: Day";
            btn_time.TabStop = false;
            btn_time.Cursor = Cursors.Hand;
            btn_time.Click += (s, e) => CycleTimeOfDay();

            // Weather Cycle Button (Clear -> Rain -> Snow)
            btn_weather.Location = new Point(716, 743);
            btn_weather.Size = new Size(128, 30);
            btn_weather.Text = "Weather: Clear";
            btn_weather.TabStop = false;
            btn_weather.Cursor = Cursors.Hand;
            btn_weather.Click += (s, e) => CycleWeather();

            // Interactive Bus Stop Boarding Button
            btn_board.Location = new Point(852, 743);
            btn_board.Size = new Size(124, 30);
            btn_board.Text = "Board Bus (B)";
            btn_board.TabStop = false;
            btn_board.Cursor = Cursors.Hand;
            btn_board.Click += (s, e) => ToggleBusStopRequest();

            // Reset Camera Button
            btn_reset.Location = new Point(984, 743);
            btn_reset.Size = new Size(106, 30);
            btn_reset.Text = "Reset (R)";
            btn_reset.TabStop = false;
            btn_reset.Cursor = Cursors.Hand;
            btn_reset.Click += (s, e) => ResetCamera();

            Controls.Add(lbl_zoom);
            Controls.Add(btn_time);
            Controls.Add(btn_weather);
            Controls.Add(btn_board);
            Controls.Add(btn_reset);

            trk_zoom.Scroll += (s, e) =>
            {
                cam.SetZoom(trk_zoom.Value / 10f);
                UpdateZoomLabel();
                panel1.Invalidate();
            };

            cam.World = new SizeF(WorldWidth, WorldHeight);
            cam.X = bus.X;
            cam.Y = bus.groundY - 120;

            MouseWheel += (s, e) =>
            {
                cam.SetZoom(cam.Zoom + (e.Delta > 0 ? 0.1f : -0.1f));
                trk_zoom.Value = (int)Math.Round(cam.Zoom * 10);
                UpdateZoomLabel();
                panel1.Invalidate();
            };
        }

        private void UpdateZoomLabel()
        {
            lbl_zoom.Text = $"Zoom: {(int)Math.Round(cam.Zoom * 100)}%";
        }

        private void UpdateTimeButtonLabel()
        {
            if (currentTime == TimeOfDay.Auto)
            {
                int totalMins = (int)((autoCycle01 * 24f * 60f + 360f) % (24f * 60f));
                int hh = totalMins / 60;
                int mm = totalMins % 60;
                btn_time.Text = $"Auto ({hh:D2}:{mm:D2})";
            }
            else
            {
                btn_time.Text = $"Mode: {currentTime}";
            }
        }

        private void CycleTimeOfDay()
        {
            currentTime = currentTime switch
            {
                TimeOfDay.Day => TimeOfDay.Sunset,
                TimeOfDay.Sunset => TimeOfDay.Night,
                TimeOfDay.Night => TimeOfDay.Auto,
                _ => TimeOfDay.Day
            };
            UpdateTimeButtonLabel();
            panel1.Focus();
            panel1.Invalidate();
        }

        private void CycleWeather()
        {
            currentWeather = currentWeather switch
            {
                WeatherMode.Clear => WeatherMode.Rain,
                WeatherMode.Rain => WeatherMode.Snow,
                _ => WeatherMode.Clear
            };
            btn_weather.Text = $"Weather: {currentWeather}";
            panel1.Focus();
            panel1.Invalidate();
        }

        private void ToggleBusStopRequest()
        {
            busStopRequested = !busStopRequested;
            if (busStopRequested)
                btn_board.Text = userBoardedBus ? "Stopping..." : "Waiting...";
            else
                btn_board.Text = userBoardedBus ? "Exit Bus (B)" : "Board Bus (B)";

            panel1.Focus();
            panel1.Invalidate();
        }

        private void ResetCamera()
        {
            cam.SetZoom(1.0f);
            trk_zoom.Value = 10;
            UpdateZoomLabel();
            btn_follow.Checked = true;
            cam.X = bus.X;
            cam.Y = bus.groundY - 120;
            panel1.Focus();
            panel1.Invalidate();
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
            if (keyData == Keys.Space)
            {
                isPaused = !isPaused;
                return true;
            }
            if (keyData == Keys.T)
            {
                CycleTimeOfDay();
                return true;
            }
            if (keyData == Keys.W)
            {
                CycleWeather();
                return true;
            }
            if (keyData == Keys.B)
            {
                ToggleBusStopRequest();
                return true;
            }
            if (keyData == Keys.R)
            {
                ResetCamera();
                return true;
            }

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

using city_toon.Properties.Helpers;  // To drawing the sky


namespace city_toon
{
    public partial class Form1 : Form
    {
        // fields in Form1
        Vehicle bus = new Vehicle(VehicleType.Bus, 300, 1090, 4f, Color.FromArgb(242, 169, 59));
        Vehicle car = new Vehicle(VehicleType.Car, 1500, 930, -5f, Color.FromArgb(217, 83, 79));
        System.Windows.Forms.Timer timer1 = new System.Windows.Forms.Timer();
        public Form1()
        {
            InitializeComponent();
            typeof(Panel).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(panel1, true);                       // stops flicker
            timer1.Interval = 30;
            timer1.Tick += (s, ev) => { bus.Move(1859); car.Move(1859); panel1.Invalidate(); };
            timer1.Start();
        }

        private void initialMark(int num, Road r, PaintEventArgs e)
        {
            int newX = 0;
            int currY = 940;

            for (int i = 0; i < num; i++)
            {
                r.DrawMarkers(newX, currY, e);

                newX += 250;
            }
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            // Scale the whole drawing (designed for 1859 px width) to fit the panel size
            float k = panel1.Width / 1859f;
            e.Graphics.ScaleTransform(k, k);

            Sky s = new Sky();
            s.DrawSky(0, 0, 700, 1895, e);
            s.DrawingSun(200, 200, 100, e);

            s.DrawCloud(200, 150, 500, 250, e);
            s.DrawCloud(1000, 150, 1600, 250, e);
            s.DrawCloud(550, 150, 850, 250, e);

            Hills h = new Hills();
            h.DrawHills(700, 1859, e);

            Road r = new Road();
            r.DrawPath(0, 700, 2000, 800, e);
            r.DrawPath(0, 1000, 2000, 1859, e);

            Buildings b = new Buildings();
            b.DrawBuildings(780, 1859, e);

            Trees t = new Trees();
            t.DrawTrees(800, e);

            r.DrawRoad(0, 800, 2000, 1000, e);
            initialMark(10, r, e);

            bus.Draw(e);
            car.Draw(e);
        }
    }
}

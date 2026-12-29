using System;

namespace FlyingSwordTrail
{
    public partial class SwordArrayEffect
    {
        public const double MyriadDuration = 46;
        private const double CrownDuration = 7.15;
        private HeavenScene _scene;
        private int _upload;

        public static bool IsDaGeng(ArrayFormation f)
        {
            return f == ArrayFormation.HeavenCrown || f == ArrayFormation.MyriadSwords;
        }

        // The attacking swords leave the actual projected slots, including on high-DPI screens.
        internal void WheelSeat(int slot, double age, out double x, out double y, out double u, out double v)
        {
            SwordDef d = _defs[slot];
            Pose p;
            GetPose(d, age, out p);
            Project(p.Hx, p.Hy, p.Hz, out x, out y);
            Project(p.Hx + p.Ax * d.Len, p.Hy + p.Ay * d.Len, p.Hz + p.Az * d.Len, out u, out v);
        }

        private void SetupMyriad(MonitorInfoData screen)
        {
            Duration = MyriadDuration;
            _upload = 0;
            if (screen != null)
            {
                CenterX = screen.Left + screen.Width * 0.5;
                CenterY = screen.Top + screen.Height * 0.5;
            }
            if (_scene == null) _scene = new HeavenScene(this);
            _scene.Reset(CenterX, CenterY, screen == null ? 1920 : screen.Width,
                screen == null ? 1080 : screen.Height, SwordTrailEngine.DetectRenderedCursorPx());
        }
    }

    internal sealed partial class HeavenScene
    {
        // Scene times in seconds of the whole film. The first 358 frames belong to the original opening.
        internal const double Overlap = 5.70;
        internal const int LeadSlot = 50;
        internal const double Breakout = 5.96;     // the first sword leaves the wheel
        internal const double Cleared = 6.52;      // the camera has passed the wheel
        private const double Ascent = 14.40;       // time origin for the rotation of the storm
        private const double Fall = 33.40;         // the last sword drops
        private const double Pierce = 34.95;       // the star gives way, the world is cut
        private const double Home = 35.578;         // clock of the returning sword


        // Playback seconds, then the corresponding instant in the choreography.
        // The first flight, the pause and the final handoff keep their original speed.
        private static readonly double[] Cues =
        {
            20, 20,  20.95, 20.95,  21.21, 21.21,  22.65, 22.45,
            24.23, 24,  25.6, 25.24,  27.54, 27.26,  28.78, 28.52,
            29.81, 29.44,  31.93, 30.66,  32.35, 30.9,  32.45, 31,
            32.9, 31.45,  33, 31.55,  34.04, 32.34,  35.1, 33.4,
            35.55, 33.755,  36.4, 34.18,  36.95, 34.47,  37.31, 34.756, 37.44, 34.85, 37.55, 34.891, 37.625, 34.907,
            37.7, 34.95,  37.8, 35.05,  38.6, 35.5,  39.55, 35.75,
            40.15, 36.15,  40.55, 36.5,  42.5, 37.5,  43.5, 38.5
        };

        private static double StageTime(double age)
        {
            if (age <= 20.95) return age;
            if (age >= SwordArrayEffect.MyriadDuration - 3.5)
                return age - (SwordArrayEffect.MyriadDuration - 41);
            return Along(Cues, 2, 1, age);
        }

        private readonly SwordArrayEffect _opening;
        internal HeavenScene(SwordArrayEffect opening) { _opening = opening; }
        private V _center;
        private double _scale, _cursorSize, _halfWidth, _halfHeight;
        private double _shakeX, _shakeY, _zoom;

        internal void Reset(double x, double y, double w, double h, double cursorSize)
        {
            _center = new V(x, y);
            _scale = Math.Min(w / 1790, h / 1080);
            _halfWidth = w / (2 * _scale);
            _halfHeight = h / (2 * _scale);
            _cursorSize = cursorSize / _scale;
            _track.Clear();
        }

        internal void ExpandBounds(double age, double px, double py, ref double x0, ref double y0, ref double x1, ref double y1)
        {
            if (age < SwordArrayEffect.MyriadDuration - 4) return;
            double pad = _scale * 520;
            x0 = Math.Min(x0, Math.Min(_center.X, px) - pad);
            y0 = Math.Min(y0, Math.Min(_center.Y, py) - pad);
            x1 = Math.Max(x1, Math.Max(_center.X, px) + pad);
            y1 = Math.Max(y1, Math.Max(_center.Y, py) + pad);
            foreach (PointerStep sample in _track)
            {
                x0 = Math.Min(x0, sample.Position.X - pad); x1 = Math.Max(x1, sample.Position.X + pad);
                y0 = Math.Min(y0, sample.Position.Y - pad); y1 = Math.Max(y1, sample.Position.Y + pad);
            }
        }

        // over: draw on top of what the mesh already holds.
        internal void Draw(StripMesh mesh, bool over, StripMesh lake, ArrayAssets.HeavenArt art, double x, double y, double dx, double dy,
            double w, double h, double age, double cursorX, double cursorY)
        {
            age = StageTime(age);
            V center = new V((_center.X - x) * dx, (_center.Y - y) * dy);
            bool source = center.X >= 0 && center.X < w && center.Y >= 0 && center.Y < h;
            if (art == null || (!source && age < Home + 1.4))
            {
                if (!over) mesh.Clear();
                return;
            }
            _art = art;
            _shakeX = _shakeY = 0;
            _zoom = 1;
            Quake(age);
            _sx = _scale * dx * _zoom;
            _sy = _scale * dy * _zoom;
            _ox = center.X - (960 + _shakeX) * _sx;
            _oy = center.Y - (540 + _shakeY) * _sy;
            Left = -_ox / _sx; Top = -_oy / _sy; RightEdge = (w - _ox) / _sx; Bottom = (h - _oy) / _sy;
            if (!over) mesh.Begin(w, h);
            if (lake != null) lake.Begin(w, h);
            _lampCount = _ringCount = 0;
            if (source)
            {
                if (age < Upwards) Chase(age);
                else if (age < Fall) Omen(age);
                else Cleave(age);
            }
            if (age > Home + 1.4)
            {
                Track(age - Home, new V(cursorX, cursorY));
                Return(age - Home);
            }
            Present(mesh, lake);
            _art = null;
        }

        // Every blow shakes the frame around its own moment. X is the time of a blow, Y its weight.
        // The heaviest one of the film is the last strike with 3.2, everything before it stays below 1.6.
        private void Quake(double age)
        {
            if (age >= 21 && age < Fall) return;
            if (age >= 35.67)
            {
                double dawn = age - Home;
                double drift = Range(.25, 3.64, 3.99, 4.69, dawn);
                _zoom = 1 + .15 * drift;
                _shakeX = 69 * drift;
                _shakeY = -32 * drift;
                return;
            }
            foreach (V[] act in new[] { ChaseBlows, DecreeBlows, CleaveBlows })
                foreach (V blow in act)
                {
                    double dt = age - blow.X;
                    if (dt <= 0 || dt >= 1.4) continue;
                    double force = blow.Y * Step(0, .052, dt) * Math.Exp(-5.6 * dt) * Step(35.67, 35.35, age);
                    double recoil = 1 - 1.68 * Step(.037, .118, dt) + .68 * Step(.12, .24, dt);
                    double bearing = age < Ascent ? 2.1 * blow.X : Pi * .5;
                    V down = D(bearing);
                    V motion = down * (12 * recoil + 13 * (SkyNoise(dt * 12, blow.X) - .5))
                        + down.Perp * (7 * (SkyNoise(dt * 15, blow.X + 17) - .5));
                    _shakeX += motion.X * force;
                    _shakeY += motion.Y * force;
                    _zoom += .008 * force;
                }
        }

        // Hidden cut at Fall: the last moment of silence. Gold veins burn on the blade, the sky has gone dark.
        // t is the time since Fall and may be negative.
        private Colossus HoldPose()
        {
            double c = SceneTime(Fall);
            Vantage(c);
            return LastSword(c);
        }

        private void HoldFrame(double t) { Omen(Fall + t); }

        // A painted plate that always covers the screen. horizon is the picture row (0 to 1) that lands on design row y.
        private void Plate(int layer, System.Windows.Media.Imaging.BitmapSource image, double horizon, double y, double zoom,
            double light, double alpha = 1, double pan = 0)
        {
            if (image == null) return;
            double aspect = image.PixelWidth / (double)image.PixelHeight, h = 1080 * zoom;
            h = Math.Max(h, (2 * _halfWidth + 60 + 2 * Math.Abs(pan)) / aspect);
            // Tall screens need the picture to reach both ends around its horizon.
            h = Math.Max(h, Math.Max((y - Top + 30) / horizon, (Bottom + 30 - y) / (1 - horizon)));
            double top = y - horizon * h, w = h * aspect;
            Quad(layer, image, new V(960 - w / 2 + pan, top), new V(960 + w / 2 + pan, top), new V(960 + w / 2 + pan, top + h), new V(960 - w / 2 + pan, top + h), alpha, light);
        }
    }
}

using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    public partial class ArrayAssets
    {
        internal sealed class HeavenArt
        {
            public BitmapSource Lake, Ceiling, Bank, Relief, Blade, Cursor, Light;
            public BitmapSource[] Upload;
        }

        private readonly System.Collections.Generic.Dictionary<string, HeavenArt> _heaven =
            new System.Collections.Generic.Dictionary<string, HeavenArt>();

        internal HeavenArt Heaven(SwordTheme theme)
        {
            return Cached(_heaven, theme.Key, delegate
            {
                HeavenArt art = new HeavenArt
                {
                    Lake = Picture("skylake"), Ceiling = Picture("ceiling"), Bank = Picture("cloudbank"),
                    Relief = Picture("relief"), Blade = Picture("giant_" + theme.Key),
                    Cursor = Load(Path.Combine("cursors", theme.Key, "cursor_160.png")),
                    Light = Cached(_tinted, "heaven-light", HeavenScene.MakeLight)
                };
                art.Upload = new[] { art.Lake, art.Light, art.Relief, art.Bank, art.Ceiling, art.Blade, art.Cursor };
                return art;
            });
        }
    }

    public partial class SwordArrayEffect
    {
        public const double MyriadDuration = 41;
        private const double CrownDuration = 7.15;
        private HeavenScene _scene;
        private int _upload;

        public static bool IsDaGeng(ArrayFormation f)
        {
            return f == ArrayFormation.HeavenCrown || f == ArrayFormation.MyriadSwords;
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
            if (_scene == null) _scene = new HeavenScene();
            _scene.Reset(CenterX, CenterY, screen == null ? 1920 : screen.Width,
                screen == null ? 1080 : screen.Height, SwordTrailEngine.DetectRenderedCursorPx());
        }
    }

    internal sealed partial class HeavenScene
    {
        // The last 87 frames of the 60 Hz opening overlap the lake. Time zero at the lake is 6.55 s.
        internal const double Overlap = 5.70;
        private const double LakeStart = 6.55, Blessing = 12.95, PullBack = Blessing + 13.6, Core = 19.18;
        private const double CoreExit = Core + .10;
        private V _center;
        private double _scale, _cursorSize, _halfWidth, _halfHeight;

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
            if (age < 37) return;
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

        // Only the lake clock slows for the held pose and the fragments. Lightning keeps its own continuous clock.
        private static double LakeTime(double s)
        {
            if (s < Blessing) return s;
            if (s <= PullBack) return Blessing + (s - Blessing) * 4.2 / 13.6;
            double t = 17.15 + s - PullBack;
            // Hold the tip against the core before the flare. Catch up while fragments drift.
            return t - .174 * Step(18.51, 18.837, t) - .274 * Step(19.385, 20.1, t)
                - .082 * Range(19.315, 19.455, 19.57, 20.02, t);
        }

        internal void Draw(StripMesh mesh, ArrayAssets.HeavenArt art, double x, double y, double dx, double dy,
            double w, double h, double age, double cursorX, double cursorY)
        {
            double s = age - LakeStart, t = LakeTime(s), e = s - Blessing;
            V center = new V((_center.X - x) * dx, (_center.Y - y) * dy);
            bool source = center.X >= 0 && center.X < w && center.Y >= 0 && center.Y < h;
            if (age <= Overlap + .28 || art == null || (!source && t < Core + 1.4))
            {
                mesh.Clear();
                return;
            }

            _art = art; Lake = art.Lake; Bank = art.Bank; Ceiling = art.Ceiling; Relief = art.Relief;
            double first = Range(0, 4.45, 4.57, 6.4, t), reveal = Range(8.17, 9.52, 10.08, 12.88, t);
            double quake = Pulse(4.52, .107, t), impact = Pulse(CoreExit + .06, .055, t) * Step(CoreExit, CoreExit + .05, t);
            double force = quake + .74 * impact + .14 * Pulse(2.58, .073, t) + .18 * Pulse(2.97, .064, t)
                + .24 * Pulse(18.891, .057, t) + .28 * Pulse(19.051, .055, t);
            double gate = Range(-.61, .37, .41, 1.83, t);
            double zoom = 1 + .026 * Step(10.62, 8.46, t) + .076 * first + .027 * force + .10 * reveal
                + .017 * Range(17.17, 17.59, 19.23, 20.29, t) + .39 * gate + .011 * Range(20.17, 21.85, 22.23, 23.87, t);
            zoom *= 1 + .59 * Step(590, 1300, _halfHeight) * Range(7.2, 9.68, 17.2, 18.45, t);
            _sx = _scale * dx * zoom;
            _sy = _scale * dy * zoom;
            double follow = Range(-.12, .44, .45, 1.56, t);
            _ox = center.X - (960 + 38 * first + 115 * follow + Math.Sin(t * 86.7) * 13 * force) * _sx;
            _oy = center.Y - (540 - 54 * reveal - 17 * first - 119 * gate + 59 * follow + Math.Cos(t * 105) * 16 * force) * _sy;
            Left = -_ox / _sx; Top = -_oy / _sy; RightEdge = (w - _ox) / _sx; Bottom = (h - _oy) / _sy;
            mesh.Begin(w, h);
            mesh.Gain = Step(Overlap + .28, Overlap + .75, age);
            if (source)
            {
                Camera(s, t, e);
                DrawSky(t, e);
                if (t < 9.6 || (t > 17.15 && t < 20.73)) DrawLake(t);
                if (t > -.03 && t < 1.19) CatchLight(t);
                if (t >= 9 && t < 20.03)
                {
                    DrawBlade(s, t, e);
                    if (e >= 0 && t < 19.88) DrawSeals(e);
                }
                if (t > CoreExit && t < Core + 1.52) BreakCore(t - CoreExit);
                if (force > 0.003)
                    Glow(77, new V(960, 540), 2850, Pale, .16 * quake + .12 * impact, 2000);
            }
            if (t > Core + 1.4)
            {
                Track(t - Core, new V(cursorX, cursorY));
                Return(t - Core);
            }
            Present(mesh);
            mesh.Gain = 1;
            _art = null;
        }

        // Catch the passing blade on the copper bevel. The reflection descends to the rising jade.
        private void CatchLight(double t)
        {
            LakeArm ring = LakePose(t, false);
            double u = Step(.08, .95, t);
            double a = .29 + 1.15 * u, light = Range(-.03, .17, .71, 1.19, t);
            V point = ring.At(a, .13, 1.02).View;
            for (int i = 0; i < 31; i++)
            {
                double k = i / 31.0;
                V next = ring.At(a - (k + 1.0 / 31) * (.25 + u), .13, 1.02).View;
                double shine = light * (1 - k) * (1 - k);
                Line(29, point, next, 12, Amber, shine * .43);
                Line(29, point, next, 1.51, Pale, shine * 2.17);
                point = next;
            }
            V head = ring.At(a, .13, 1.02).View;
            Glow(29, head, 96, Gold, light);
            Glow(29, head, 143, White, light, 4, -.21);
            Glow(12, new V(head.X, 761), 122, Jade, light * u, 16);
        }

        private double _eyeY, _eyeH, _focus, _lens, _span, Flash;
        private V Right, _across, _principal;

        private void Camera(double s, double t, double e)
        {
            double skyward = Range(4.3, 6.14, 6.76, 8, e), wheel = Range(7.4, 10.08, 10.77, 12.28, e);
            double pull = Step(17.11, 18.42, t), drift = Step(9.03, 12.8, s), settle = Step(11.19, 12.67, e);
            // Follow the brush up to the guard, back off for the lightning, then look down through the fan.
            double ink = Range(-.24, 2.22, 3.02, 5.66, e);
            double gather = Range(10.93, 12.04, 12.7, 14.0, e);
            double portrait = Step(590, 1300, _halfHeight);
            double az = -.235 + .54 * Step(-.43, 3.7, e) + .24 * Step(4, 7.55, e) - 1.04 * Step(7.38, 11.74, e) + .43 * settle;
            az += .28 * Range(4.5, 6.96, 7.06, 8.45, e);
            double el = -.103 - .19 * ink + .04 * Step(3.38, 4.73, e) - .34 * skyward + 1.025 * wheel + .115 * settle;
            az = az * (1 - pull) - .336 * (1 - drift);
            el = el * (1 - pull) - .073 * (1 - drift);
            Right = D(-az);
            _eyeY = Math.Sin(el); _eyeH = Math.Cos(el);
            _lens = 26 - 8 * ink - 3.5 * wheel - 9 * gather;
            double span = 11.57 - 5.13 * ink + .69 * skyward - .57 * wheel - .28 * settle - 5.74 * gather;
            // The outermost seals can cross the sides of a portrait display on the two close passes.
            _span = Mix(span + portrait * (2.48 * ink + 2.59 * wheel), 10800.0 / 456, pull);
            double target = 5.06 + 1.51 * ink + .18 * skyward
                - .48 * Step(7.04, 9.2, e) - 1.99 * wheel + .37 * settle - 3.12 * gather;
            target -= .9 * Range(12.10, 12.96, 13.12, 13.93, e);
            _across = D(.161 * ink - .088 * wheel - .092 * skyward);
            _principal = new V(960 + (68 * wheel - 107 * ink) * (1 - .84 * portrait), 540);
            double dt = t - Core;
            double fall = dt < 0 ? Math.Pow(Clamp((t - 18.51) / .67), 2.2) : 1 + 3.28 * dt + 5.1 * dt * dt;
            // The core resists the point. Recover the original trajectory below the waterline.
            if (dt > 0 && dt < .36)
                fall = Mix(1 + 1.09 * dt + 10.24 * dt * dt, fall, Step(.10, .36, dt));
            _focus = Mix(target, -47 * _span / 1080, pull) + 305 * fall * _span / 1080
                - (1 - drift) * 10.35 - .032 * Math.Sin(e * 1.3) * (1 - pull) * drift;
            // Follow the dive, then brake just above the first scar. Both contacts stay in lake space.
            _focus += (-90 * Range(17.64, 18.19, 18.25, 18.59, t) + 12 * Pulse(18.61, .085, t)) * _span / 1080;
            Flash = 1.1 * Pulse(5.86, .076, e) + 1.61 * Pulse(6.36, .081, e)
                + 1.226 * Pulse(6.96, .066, e) + .55 * Range(5.64, 6.07, 6.89, 7.411, e);
        }

        private double Depth(double x, double y, double z) { return (z * Right.X - x * Right.Y) * _eyeH + y * _eyeY; }
        private double Pen(double width) { return width * 1080 / _span; }
        private V Plane(double x, double y) { return _principal + (_across * x - _across.Perp * y) * (1080.0 / 11); }
        private V Project(double x, double y, double z)
        {
            y -= _focus;
            double scale = Pen(1) / (1 - Depth(x, y, z) / _lens);
            return _principal + (_across * (x * Right.X + z * Right.Y)
                - _across.Perp * (y * _eyeH - (z * Right.X - x * Right.Y) * _eyeY)) * scale;
        }

        private void DrawBlade(double s, double t, double e)
        {
            if (_art.Blade == null) return;
            V tip = Project(0, 0, 0), pommel = Project(0, 10, 0);
            double alpha = Range(9.01, 9.55, 19.62, 20.03, t);
            double power = Range(1, 3.55, 13, 13.75, e), release = Step(18.49, 19.04, t);
            double w = _art.Blade.PixelWidth / (double)(ArrayAssets.GiantFrames * _art.Blade.PixelHeight);
            double turn = Math.Abs(Right.Y) * 3.1;
            int view = (int)turn;
            // Independent rows keep perspective on the spine while looking down at the last seal.
            for (int j = 0; j <= 1; j++)
            {
                double opacity = j == 0 ? alpha : alpha * Frac(turn);
                if (opacity < .02) continue;
                double u0 = (view + j) / (double)ArrayAssets.GiantFrames, u1 = u0 + 1.0 / ArrayAssets.GiantFrames;
                for (int k = 0; k < 26; k++)
                {
                    double a = k / 26.0, b = (k + 1) / 26.0;
                    // All five atlases leave 24 transparent rows above the point.
                    double h0 = (a - .020) * 10.44, h1 = (b - .020) * 10.44;
                    V p = Project(0, h0, 0), q = Project(0, h1, 0);
                    double r0 = Pen(w * 5.15) / (1 - Depth(0, h0 - _focus, 0) / _lens);
                    double r1 = Pen(w * 5.15) / (1 - Depth(0, h1 - _focus, 0) / _lens);
                    V x0 = _across * r0, x1 = _across * r1;
                    Quad(49, _art.Blade, p - x0, p + x0, q + x1, q - x1, opacity, 1, u0, a, u1, b);
                }
            }
            double entry = Range(9.32, 10.27, 11.68, 12.97, s);
            double roll = Math.Atan2(_across.Y, _across.X);
            Glow(48, (tip + pommel) * .5, Pen(1.56), Jade, alpha * (.27 + .19 * power), Pen(8.1), roll);
            Glow(50, tip, Pen(.43), Jade, entry * .86);
            Glow(50, tip, Pen(.13), Pale, entry * .88);
            Glow(50, Project(0, 4.4, 0), Pen(.71), Jade, .33 * entry, Pen(9));
            double on = Step(12.31, 13.28, e);
            double front = SpineFront(e);
            // Each seal drives the same front down the fuller. Light behind it stays in the steel.
            V contact = Project(0, front, 0);
            Glow(50, contact, Pen(1.19), Gold, power * .42);
            Glow(50, contact, Pen(.44), Pale, power * 1.44, Pen(.93));
            Glow(50, Project(0, 7.3, 0), Pen(1.26), Pale, power * .46, Pen(.33), roll);
            // A single strip keeps the bevel continuous even when the camera is inches from the tip.
            V guard = Project(0, 7.23, 0);
            Line(50, tip, guard, Pen(.31), Jade, .091 * alpha + .094 * Flash);
            Line(50, tip, guard, Pen(.143), Jade, .12 * entry);
            Line(50, contact, guard, Pen(.28), Jade, power * .29);
            Line(50, contact, guard, Pen(.077), Gold, power * .061);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                V rim = guard + _across * (sign * BladeEdge(7.23));
                V bevel = Project(0, .87, 0) + _across * (sign * BladeEdge(.87));
                double strength = .49 * entry + .45 * power + .51 * on + .11 * Flash;
                Line(50, rim, bevel, Pen(.016), Jade, strength);
                Line(50, bevel, tip, Pen(.014), Jade, strength);
                V edge = front > .87 ? contact + _across * (sign * BladeEdge(front)) : bevel;
                Line(50, rim, edge, Pen(.028), Gold, power * .76);
                Line(50, rim, edge, Pen(.009), Pale, power);
                if (front < .87)
                    Line(50, bevel, contact + _across * (sign * BladeEdge(front)), Pen(.016), Pale, power);
                double h = 7.23 - 6.44 * Frac(.44 * e + .5 * sign + .17 * Math.Sin(e + sign));
                V spot = Project(0, h, 0) + _across * (sign * BladeEdge(h));
                double shine = power * Range(.86, 1.34, 6.64, 7.2, h) * Step(front, front + .37, h);
                Glow(50, spot, Pen(.069), White, 1.87 * shine, Pen(.62), roll);
            }
            if (e > 12)
            {
                double dive = Range(12.52, 13.91, 14.91, 15.46, e);
                Glow(50, tip, Pen(1.65 - release), Gold, on * (.57 - .24 * dive));
                Glow(50, tip, Pen(2.17), Pale, on * (1 - .91 * release) * (1.74 - 1.42 * dive), Pen(.024));
                if (dive > 0)
                {
                    for (int i = 0; i < 87; i++)
                    {
                        double z = Rnd(4.01 * i), flight = (e - 12.5) * (e - 12.5);
                        double u = Frac(Rnd(i + 53) + flight * (.16 + .37 * z));
                        double x = (i % 2 == 0 ? 1 : -1) * (72 + Rnd(i + 37) * (260 + z * 788));
                        V head = new V(960 + x * (1 + u * .18), 1180 - u * 1340);
                        double energy = (.16 + .48 * z) * dive * Math.Sin(Pi * u);
                        int color = i % 4 == 1 ? Pale : Ice;
                        Line(49, head, head + new V(-x * .021, 135) * (z * z * dive), .65 + 1.47 * z, color, energy);
                        Glow(49, head, 2 + 6 * z, color, energy);
                    }
                }
                for (int sign = -1; sign <= 1; sign += 2)
                    Line(48, tip, pommel + new V(sign * Pen(.39), 0), Pen(.055), Gold, release * .59 * alpha);
            }
            if (entry > 0)
            {
                for (int i = 0; i < 187; i++)
                {
                    double f = Frac(Rnd(i) + s * (.12 + .32 * Rnd(i + 4)));
                    V p = new V(960 + (Rnd(i + 74) - .5) * (121 + f * 954), 125 + f * 970);
                    Glow(50, p, 2 + 5 * Rnd(i + 13), i % 6 == 1 ? Gold : Jade, Math.Sin(f * Pi) * entry * .78);
                }
            }
        }

        private static double SpineFront(double e)
        {
            return 7.23 - 2.86 * Step(2.4, 4.55, e) - 2.63 * Step(6.45, 8.1, e) - 1.75 * Step(10.93, 12.28, e);
        }

        private double BladeEdge(double h)
        {
            return Pen(.178 * Clamp(h / .87)) / (1 - Depth(0, h - _focus, 0) / _lens);
        }

        private void BreakCore(double dt)
        {
            V center = LakePose(Core, false).Center.View;
            double burst = Pulse(.071, .047, dt) * Step(0, .052, dt), light = Range(.012, .125, .34, .82, dt);
            Glow(69, center, 237, Pale, burst * .84, 358);
            Glow(69, center, 98, Gold, burst * 1.29, 166);
            // Trace the blade back through both wounds before opening the whole sky.
            V head = new V(center.X, Mix(center.Y, Top, Step(0, .136, dt)));
            V tail = new V(center.X, Math.Min(Bottom, Project(0, 0, 0).Y));
            Line(69, head, tail, 61, Gold, light * .36);
            Line(69, head, tail, 9 + 10 * burst, Pale, light * 1.39);
            Line(69, head, tail, 3.72, White, light * 2.4);
            Glow(69, head, 84, Pale, burst * 1.4, 121);
            double age = dt - .033;
            if (age < 0) return;
            for (int i = 0; i < 204; i++)
            {
                double speed = 190 + Rnd(i * 2.1) * 1490, wind = 530 * age * age;
                V dir = D(i * 2.39996);
                double speedY = 1.18 + .63 * Rnd(i + 84);
                V p = center + dir * (speed * age) + new V(0, wind - 340 * age * speedY);
                double fade = Step(.3 + Rnd(i) * .99, 0, age);
                double gain = Step(0, .075, age) * fade;
                Glow(69, p, (5 + Rnd(i + 2) * 12) * fade, i % 2 == 0 ? Gold : Pale, gain * 1.58);
                Line(69, p, p - dir * (29 * fade), 1.36, Amber, gain);
            }
            V prev = center;
            for (int i = 0; i <= 112; i++)
            {
                V p = center + D(Tau * i / 112) * (1390 * age);
                if (i > 0)
                {
                    double power = Math.Max(0, 1 - age * 1.25);
                    Line(69, prev, p, 8, Gold, .25 * power);
                    Line(69, prev, p, 1.62, Pale, 1.77 * power);
                }
                prev = p;
            }
        }
    }
}

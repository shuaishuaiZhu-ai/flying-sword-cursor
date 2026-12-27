using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    // The first sword breaks out of the wheel and skims the lake. The others follow, beat both rings back,
    // and are thrown into the sky.
    internal sealed partial class HeavenScene
    {
        internal const double Thrust = 6.21;        // the tip goes through the hub
        private const double Contact = 8.45;       // the first sword strikes the bronze ring
        private const double Charge = 12.50;       // all remaining swords strike together
        private const double Rebound = 12.94;      // the rings throw everything back
        private const double Upwards = 13.628;      // the lake has fallen out of view

        private static readonly V[] ChaseBlows =
        {
            new V(Thrust, .7), new V(Contact, .72), new V(9.60, .82), new V(10.25, .94),
            new V(11.25, 1.06), new V(Charge, 1.35), new V(Rebound, 1.18), new V(Upwards - .23, .36)
        };

        private void Chase(double age)
        {
            _hole = 0;
            if (age < Thrust) Draw(age);
            else if (age < Contact) Pursuit(age);
            else Assault(age);
        }

        // ------------------------------------------------------------------ breaking out of the wheel

        // Size of the wheel while the camera follows the sword into the hub: a short recoil, then ever faster.
        internal static double Dive(double age)
        {
            double u = Clamp((age - Thrust) / (Cleared - Thrust));
            return (1 - .05 * Math.Sin(Pi * Clamp((age - Breakout) / .24))) * Math.Exp(1.85 * Math.Pow(u, 1.6));
        }

        private double _shred;
        private double _hole;   // radius of the torn hole in design pixels, 0 when nothing hides the scene
        private static readonly V Hub = new V(960, 540);
        private double Corner { get { return new V(Math.Max(960 - Left, RightEdge - 960), Math.Max(540 - Top, Bottom - 540)).Length; } }

        private const double SwordLength = 15;

        // Keep the tip inside the wheel while the hilt sweeps under the lens.
        private void Draw(double age)
        {
            Aim(new P3(0, 8, -1200), new P3(0, 8, 0), 50);
            double hx, hy, tx, ty;
            _opening.WheelSeat(LeadSlot, Breakout, out hx, out hy, out tx, out ty);
            V h = FromWindow(hx, hy), p = FromWindow(tx, ty), back = h - p;
            double k = Step(Breakout, Thrust, age), sweep = Math.Sin(Pi * k);
            V tip = Mix(p, Hub, k) - new V(108, 86) * sweep;
            double angle = Mix(Math.Atan2(back.Y, back.X), Pi * .5, k) - .43 * sweep;
            double depth = Mix(SwordLength * _focal / back.Length, 11.75, k);
            P3 aim = Lift(tip, depth);
            P3 axis = ((_camRight * Math.Cos(angle) - _camUp * Math.Sin(angle)) * Math.Cos(1.38 * k)
                - (aim - _eye).Unit * Math.Sin(1.38 * k)).Unit;
            for (int i = 0; i < 6; i++)
            {
                double a = Tau * (i + Rnd(i * 3.1)) / 6 + .4, r = Mix(740, 240, k);
                Bolt(36, Hub + D(a) * r, Hub + D(a + .1) * 40, 86, 2.1, i + 11, age, 1.4 * Step(.16, .74, k), i % 3 == 0 ? Pale : Gold);
            }
            Glow(36, Hub, 150 + 260 * k, Pale, 1.2 * k * k);
            ChaseSword(aim, axis, -.19 * sweep, age);
        }

        private V FromWindow(double x, double y) { return new V((x - _ox) / _sx, (y - _oy) / _sy); }
        private P3 Lift(V p, double depth)
        {
            return _eye + _camAhead * depth + _camRight * ((p.X - 960) * depth / _focal) - _camUp * ((p.Y - 540) * depth / _focal);
        }

        // The thrust cuts a narrow furrow first. The torn edges roll away as the camera passes.
        private V SplitCloud(V d)
        {
            return new V(d.X * (1 - .6 * _shred) - d.Y * .31 * _shred, d.Y * (1 + .89 * _shred));
        }

        // A picture with its corner at x, y. While the hole opens, only the part behind it is drawn. below: nothing above the hub.
        private void Pane(int layer, BitmapSource image, double x, double y, double w, double h, double light, double alpha, bool below, double roll = 0)
        {
            if (_hole <= 0)
            {
                if (below) Quad(layer, image, new V(x, y), new V(x + w, y), new V(x + w, y + h), new V(x, y + h), alpha, light);
                else Sprite(layer, image, new V(x + w / 2, y + h / 2), w, h, roll, alpha, light);
                return;
            }
            const int spokes = 40, circles = 5;
            int g = Grid(layer, image, spokes + 1, circles, alpha);
            V middle = new V(x + w / 2, y + h / 2), across = D(roll);
            for (int j = 0; j < circles; j++)
            for (int i = 0; i <= spokes; i++)
            {
                V p = Hub + SplitCloud(D((below ? Pi : Tau) * i / spokes)) * (_hole * 1.34 * j / (circles - 1)), q = p - middle;
                Node(g + j * (spokes + 1) + i, p, Clamp((q.X * across.X + q.Y * across.Y) / w + .5), Clamp((q.Y * across.X - q.X * across.Y) / h + .5), light);
            }
        }

        // The lips of the hole roll outwards and drag shreds of cloud with them.
        private void Lips(double age)
        {
            double t = age - Thrust, size = _hole * 1100 / 236;
            if (_shred <= 0) Sprite(34, _art.Gust, Hub, size, size, .9 * t, 1, .95);
            else
            {
                V x = SplitCloud(D(.9 * t)) * (size * .5), y = SplitCloud(D(.9 * t).Perp) * (size * .5);
                Quad(34, _art.Gust, Hub - x - y, Hub + x - y, Hub + x + y, Hub - x + y, 1, .95);
            }
            for (int i = 0; i < 9; i++)
            {
                double a = Tau * (i + .7 * Rnd(i + 2.2)) / 9 + 1.2 * t, r = _hole * (1.7 + .9 * Rnd(i * 1.7)), s = _hole * (.55 + .5 * Rnd(i + 31));
                Tile2(35, _art.Shreds, 3, 3, i * 4 % 9, Hub + SplitCloud(D(a)) * r, s * 1.1, s * .85, a + Pi * .5, .8, .9);
            }
        }

        // ------------------------------------------------------------------ over the lake

        private void Pursuit(double age)
        {
            double t = age - Thrust, u = Clamp((age - Thrust) / (Cleared - Thrust));
            _shred = Step(.234, .073, t);
            if (u < 1) _hole = Corner * 1.08 * Math.Pow(u, 1.65) + 4;
            double k = Step(.3, 2.23, t);
            // Low over the water: the camera is left behind while the sword gathers speed, then it catches up.
            double height = 7.5 + 1.2 * Math.Sin(2.1 * t) * Step(.4, 1, t), roll = Step(.4, .9, t) * (.055 * Math.Sin(2.7 * t + .4));
            P3 eye = new P3(-26 * Step(.5, 2.3, t), height, -1180 * Math.Exp(-1.75 * Math.Pow(t / 2.35, 1.35)));
            double close = Step(7.82, Contact, age);
            P3 endEye, endAt;
            Lens(age, out endEye, out endAt);
            P3 forward = Mix(new P3(10 * k, 3.4 * k, 100).Unit, (endAt - endEye).Unit, close);
            eye = Mix(eye, endEye, close);
            Aim(eye, eye + forward * 100, 50 + 6 * close, Mix(roll, -.035 + .02 * Math.Sin(age), close));
            V vp = Afar(0, 0);
            double azimuth = Math.Atan2(forward.X, forward.Z);
            Shore(azimuth, close);
            Seaway(2, vp, t * 3.6, .94, .88 * (1 - close));
            Hoop bronze = Bronze(age), jade = Jadeite(age);
            if (_hole <= 0 || _hole > 160)
            {
                SortHoops(4, bronze.Center, 100);
                DrawHoop(bronze); DrawHoop(jade);
                Star(HoopLayer(bronze.Center), bronze.Center, 6, 1);
                Surf(23, bronze, age);
                Surf(23, jade, age);
            }
            double dash = Mix(Step(8.04, Contact, age), Clamp((age - 8.04) / (Contact - 8.04)), .53);
            double bank = Step(.02, .57, t) * Math.Sin(t * 4.6), dip = Step(.15, .7, t) * Math.Sin(t * 5.1);
            if (_hole == 0) Wings(age, eye, Step(.29, .55, t) * (1 - close), bank, dip);
            Streaks(44, vp, age, (.90 - .46 * Step(.31, .62, t)) * (1 - close));
            for (int i = 1; i < Fleet.Length && age >= Fleet[i].Pass; i++) Fly(i, age, bronze, jade);

            // The rest of the torn curtain, a moment further away than the hole.
            double pass = Clamp((t - .16) / 1.36), size = 1.08 * Math.Exp(1.75 * Math.Pow(pass, 1.5));
            if (pass < 1)
            {
                double tw = Math.Max(2 * _halfWidth, 2 * _halfHeight * 1.777) * size;
                Pane(32, _art.Tear, vp.X - tw / 2, vp.Y - tw * .2815, tw, tw * .563, .95, 1, false, -.10 * pass);
            }

            // The lens loses ground on the straight and catches up in the bank.
            double lag = Range(.31, .94, 1.04, 1.72, t);
            V tip = Hub + new V((74 + 44 * lag) * bank, 46 * dip + 48 * k);
            P3 goal, inward;
            Seat(Fleet[0], Bronze(Contact), out goal, out inward);
            V target = At(goal);
            tip = Mix(tip, target, dash) + new V(-171, 97) * Math.Sin(Pi * dash);
            double near = 11.75 + 1.34 * dip + 5.2 * lag;
            double depth = near * Math.Pow(Far(goal) / near, dash * dash);
            P3 point = Lift(tip, depth);
            P3 axis = ((_eye - point).Unit - _camUp * (.193 + .025 * dip + .20 * dash)
                + _camRight * ((.044 + .078 * lag) * bank - .32 * dash)).Unit;
            axis = Mix(axis, -inward, Step(.59, 1, dash)).Unit;
            ChaseSword(point, axis, -.21 * bank * Step(.43, .1, dash), age);
            if (dash > .25)
            {
                V rear;
                if (See(point + axis * SwordLength, out rear))
                {
                    double run = Step(.25, .63, dash), heat = run * Step(1, .77, dash);
                    Glow(39, rear, 98, Gold, .72 * heat);
                    Slipstream(38, rear, (tip - rear).Unit, 620 * run, 29, Pale, heat);
                }
            }
            if (_hole > 0) Lips(age);
            BreakSeal(t, age);
            double flash = Math.Exp(-17 * t);
            Glow(38, Hub, 420 + 900 * t, Pale, .9 * flash);
            Glow(60, Hub, 1200, Gold, .14 * flash);
        }

        private void BreakSeal(double t, double age)
        {
            if (t <= 0 || t > .31) return;
            V line = new V(-.18, 1).Unit;
            double flare = Range(0, .025, .041, .128, t);
            if (flare > 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    V point = Hub + line * (side * (55 + 830 * Step(0, .065, t)));
                    Glow(49, point, 319, Pale, .94 * flare);
                    Bolt(38, Hub, point, 56, 5, 482 + side, age, 2.65 * flare, Gold);
                    Line(38, Hub, point, 17, Pale, .68 * flare);
                }
            }
            for (int i = 0; i < 72; i++)
            {
                double dt = t - .015 - .057 * Rnd(i + 1.08);
                if (dt < 0) continue;
                V d = D(2.4 * i + 1.1 * Rnd(i + 4.61));
                double speed = 1840 + 5240 * Rnd(i + 1.97), r = 66 + 156 * Rnd(i + 51.5) + dt * speed;
                V start = Hub + d * r;
                double kick = Range(0, .043, .112, .22, dt);
                int color = i % 3 == 0 ? Jade : Gold;
                Line(45, start - d * (speed * (.005 + .026 * Rnd(i + 3.61))), start, 1.5 + 3.9 * Rnd(i + .39), color, 2.0 * kick);
                if (i % 3 == 0) Glow(46, start, 62, Pale, .57 * kick);
            }
        }

        // Keep one horizon through the rise from the surface to the first impact.
        private void Shore(double azimuth, double close, double turn = 0, double sweep = 0)
        {
            double y = Afar(azimuth, 0).Y, pan = 40 - azimuth * _focal * .55;
            double half = Math.Max(960 + pan - Left, RightEdge - 960 - pan);
            double h = Math.Max(1469, (2 * half + 64) * _art.Shore.PixelHeight / _art.Shore.PixelWidth);
            h = Math.Max(h, Math.Max((y - Top + 30) / .746, (Bottom + 30 - y) / .254));
            double w = h * _art.Shore.PixelWidth / _art.Shore.PixelHeight;
            if (turn <= 0)
            {
                Pane(1, _art.Shore, 960 + pan - w / 2, y - .746 * h, w, h, Mix(.96, .83, close), 1, false);
                return;
            }
            // Swing past the ridge before the storm fills the sky.
            const int cols = 21;
            // Feather only the upper edge of the distant shelf as it passes the camera.
            int rows = 19;
            double edge = Mix(Top - .37 * h, Bottom + .04 * h, sweep);
            double fall = Math.Max(0, edge - (y - .746 * h));
            int g = Grid(1, _art.Shore, cols, 2);
            for (int j = 0; j < rows; j++)
            {
                double a = j / (double)rows, z = (j + 1.0) / rows;
                double alpha = Mix(1, Step(0, 1, (a + z) * .5), Step(.05, .32, sweep));
                int band = Grid(1, _art.Shore, cols, 2, alpha);
                for (int i = 0; i < cols; i++)
                {
                    double u = i / (cols - 1.0);
                    double x = 960 + pan + w * (u - .5 - turn * .51 * Step(1, .42, u));
                    double front = .29 + .044 * Math.Cos(12 * u) + .024 * Math.Sin(27 * u);
                    double rim = y - .746 * h + fall;
                    Node(band + i, new V(x, rim + a * front * h), u, a * front, .83);
                    Node(band + cols + i, new V(x, rim + z * front * h), u, z * front, .83);
                }
            }
            for (int i = 0; i < cols; i++)
            {
                double u = i / (cols - 1.0);
                double x = 960 + pan + w * (u - .5 - turn * .51 * Step(1, .42, u));
                double v = .29 + .044 * Math.Cos(12 * u) + .024 * Math.Sin(27 * u);
                Node(g + i, new V(x, y + fall + (v - .746) * h), u, v, .83);
                Node(g + i + cols, new V(x, y + fall + .254 * h), u, 1, .83);
            }
        }

        // Two copies of the racing water grow out of the horizon and take turns.
        private void Seaway(int layer, V vp, double phase, double light, double alpha)
        {
            if (alpha < .01) return;
            const double aspect = 927 / 1672.0;
            double w0 = Math.Max(1960, Math.Max(2.06 * Math.Max(vp.X - Left, RightEdge - vp.X), (Bottom + 20 - vp.Y) / aspect));
            for (int k = 0; k < 2; k++)
            {
                double f = Frac(phase + k * .5), w = w0 * Math.Pow(2, f);
                Pane(layer, _art.Seaway, vp.X - w * .498, vp.Y, w, w * aspect, light, alpha * (k == 0 ? 1 : 1 - Math.Abs(2 * f - 1)), true);
            }
        }

        // A strip of spray standing on the water. foot and top are asked along the strip, texture repeats every length metres.
        private void Curtain(int layer, BitmapSource image, Func<double, P3> foot, Func<double, P3> top, double from, double to,
            double length, double phase, double alpha, Func<double, double> light, int cells = 10)
        {
            for (int n = (int)Math.Floor(from / length + phase); ; n++)
            {
                double a = Math.Max(from, (n - phase) * length), b = Math.Min(to, (n + 1 - phase) * length);
                if (a >= to) break;
                if (b <= a) continue;
                int g = Grid(layer, image, cells + 1, 6, alpha);
                for (int i = 0; i <= cells; i++)
                {
                    double s = Mix(a, b, i / (double)cells);
                    P3 low = foot(s), high = top(s);
                    // The lower edge of the foam folds back into its rippled reflection.
                    double spread = .28 + .08 * Math.Sin(11 * s + phase);
                    for (int j = 0; j < 6; j++)
                    {
                        double v = j <= 3 ? j / 3.0 : 1 - (j - 3) * .48;
                        double d = j <= 3 ? v : 1 + spread * (j - 3) * .5;
                        Spot(g + j * (cells + 1) + i, Mix(high, low, d), Clamp(s / length + phase - n), v,
                            Clamp(light(s)) * (j <= 3 ? 1 : j == 4 ? .48 : .1));
                    }
                }
            }
        }

        // The air torn by the sword throws up the lake on both sides.
        private void Wings(double age, P3 eye, double power, double bank, double dip)
        {
            if (power < .01) return;
            for (int side = -1; side <= 1; side += 2)
            {
                // The older wake trails the turn. The outside crest takes most of the spray.
                double x = side, tip = 33, pressure = 1 + .24 * dip - .29 * x * bank;
                Func<double, P3> foot = delegate(double d)
                {
                    double track = 2.6 * Math.Sin((age - Thrust - d * .012) * 4.6);
                    return new P3(eye.X + track + x * (.5 + .46 * d), 0, eye.Z + tip - d);
                };
                Func<double, P3> top = delegate(double d)
                {
                    double high = 8.3 * pressure * power * (1 - Math.Exp(-d / 5)) * (1 + .16 * Math.Sin(d * .9 + age * 13 + x));
                    return foot(d) + new P3(x * .50 * high, high, 0);
                };
                Curtain(30, _art.Wake, foot, top, .2, 32, 19, -age * 5.7 + side * .37, .82 * power,
                    delegate(double d) { return .15 + .85 * Step(0, 8, d); });
                for (int i = 0; i < 5; i++)
                {
                    double u = Frac(age * 1.85 + i * .20 + x * .03);
                    V p;
                    if (!See(foot(1 + 19 * u), out p)) continue;
                    double w = (154 + 436 * u) * pressure;
                    Tile2(33, _art.Spray, 2, 2, i % 4, p + new V(.29 * x * w, -.22 * w), x * w, .63 * w, x * .08, .38 * power * Math.Sin(Pi * u));
                }
                for (int i = 0; i < 42; i++)
                {
                    double seed = i + x * .39, u = Frac(age * (2.1 + Rnd(seed)) + Rnd(seed + 4.1));
                    double d = 3 + 19 * u, h = (4 + 7 * Rnd(seed + .45)) * pressure;
                    P3 crest = foot(d) + new P3(x * (Rnd(seed + 3) * 3 - 1), 4 * h * u * (1 - u), 0);
                    P3 velocity = new P3(x * 8.74, 4 * h * (1 - 2 * u), -19);
                    V p = At(crest);
                    Line(33, p, At(crest - velocity * .028), Px(crest) * (.012 + .029 * u),
                        i % 4 == 0 ? Ice : White, power * .86 * Math.Sin(Pi * u));
                }
            }
        }

        // Light and water drops streaming past the lens.
        private void Streaks(int layer, V vp, double age, double power)
        {
            for (int i = 0; i < 64; i++)
            {
                double cycle = age * (1.5 + Rnd(i)) + Rnd(i + 5.5);
                double f = Frac(cycle), a = Tau * Rnd(i * 7.7 + Math.Floor(cycle));
                double r = 70 * Math.Exp(3.0 * f);
                if (_hole > 0 && r > _hole) continue;
                V d = D(a);
                Line(layer, vp + d * r, vp + d * (r * 1.16 + 6), 1.0 + 1.9 * f, i % 6 == 0 ? Pale : Ice, power * .55 * f * (1 - .4 * f));
            }
        }

        // The blade and the original atlas hilt share the same axis and physical length.
        private void ChaseSword(P3 point, P3 axis, double roll, double age)
        {
            V tip = At(point);
            double power = Step(Breakout, Thrust, age), w = SwordLength * BladeWidth;
            P3 side = (_eye - point).Cross(axis).Unit;
            Colossus lead = new Colossus
            {
                Tip = point, Axis = axis, Side = side.Turn(axis, roll),
                W = w, Top = BladeEnd, Shine = 1, Edge = .9 * power, Key = new P3(-.45, .8, -.2).Unit
            };
            double arc = .5 + .5 * Math.Sin(age * 11);
            lead.Flash = lead.At(2 + 6 * arc, .42, .66);
            lead.FlashPower = .48 * power;
            lead.FlashReach = w * 3;
            Steel(40, lead);
            Hilt(39, lead, HiltView.Above);
            for (int i = 0; i < 5; i++)
            {
                double t = Frac(age * 1.8 + .39 * i), s = t * BladeEnd, sign = i % 2 == 0 ? 1 : -1;
                P3 a = lead.At(s, sign * HalfWidth(s), 0), b = lead.At(Math.Max(.1, s - 3.1), sign * .39, .1);
                V va, vb;
                if (!See(a, out va) || !See(b, out vb)) continue;
                double e = power * Math.Sin(Pi * t), r = Px(a) * w;
                Bolt(42, va, vb, .33 * r, Math.Min(3.2, .014 * r), 40 + i, age * 1.4, 1.6 * e, Gold);
                Glow(42, va, .44 * r, Gold, .45 * e);
                if (i % 2 == 0) Bolt(42, va, vb, .21 * r, Math.Min(1.2, .009 * r), 40 + i, age * 1.4, e, Pale);
            }
            // Backlight the point during the impact so its silhouette survives the flash.
            double front = Step(Thrust + .04, Thrust + .34, age);
            Glow(39, tip, Px(point) * w * .8, Pale, .85 * power * (1 - front));
            double focus = Mix(.025, 1, front);
            Glow(42, tip, Px(point) * w * .8, Pale, .85 * power * focus);
            Glow(42, tip, Px(point) * w * .25, White, 1.6 * power * focus);
        }

        // The real sword as a card in space, always turned towards the lens. roll chooses the painted view.
        private void Blade3(int layer, P3 tip, P3 dir, double length, double roll, double alpha, double light)
        {
            const double near = 1.3;
            P3 axis = -dir.Unit, p = tip - axis * (.017 * length);
            length *= 1.05;
            double z0 = Far(p), z1 = Far(p + axis * length), from = 0, to = 1;
            if (_art.Blade == null || alpha < .01 || (z0 < near && z1 < near)) return;
            if (z0 < near) from = (near - z0) / (z1 - z0);
            if (z1 < near) to = (near - z0) / (z1 - z0);
            double first = z0 + (z1 - z0) * from, ratio = (z0 + (z1 - z0) * to) / first;
            // Rows follow the depth: a long step towards the lens would bend the picture.
            int rows = 4 + (int)Math.Min(14, 9 * Math.Abs(Math.Log(ratio)));
            double n = ArrayAssets.GiantFrames, f = Math.Floor(3.88 * Math.Abs(Math.Sin(roll)));
            double half = .19 * length / 1.05;
            int g = Grid(layer, _art.Blade, 3, rows, alpha);
            for (int j = 0; j < rows; j++)
            {
                double t = j / (rows - 1.0), v = Math.Abs(ratio - 1) < .02 ? Mix(from, to, t) : from + first * (Math.Pow(ratio, t) - 1) / (z1 - z0);
                P3 q = p + axis * (v * length), side = axis.Cross(_eye - q).Unit * half;
                for (int i = 0; i < 3; i++) Spot(g + 3 * j + i, q + side * (1 - i), (f + i * .5) / n, v, light);
            }
        }

        // ------------------------------------------------------------------ the rings under attack

        private const int Singles = 60;
        private struct Flyer
        {
            public double Pass, Time, Weight, Angle, Rim, Roll, Lift, Spread;
            public int Slot, LaunchFrame;
            public bool Jade, Accent;
        }

        private static readonly double[] FirstSweep = { 0, .75, 1.78, 2.49, 2.96, 1.86, .85, .21 };
        private static readonly Flyer[] Fleet = Muster();

        // Five interlaced arms. A stride of 29 visits every slot once and advances one slot every five swords.
        private static Flyer[] Muster()
        {
            int[] intervals = { 0, 21, 18, 16, 14, 12, 10, 9, 8, 7, 6, 5, 5, 4, 4, 4 };
            double[] firstPass = { Breakout, 7.58, 7.82, 8.04, 8.27, 8.65, 9.02, 9.33 };
            Flyer[] all = new Flyer[SwordArrayEffect.WheelCount];
            int frame = (int)Math.Round(Contact * 60);
            for (int i = 0; i < all.Length; i++)
            {
                bool last = i >= Singles;
                frame += i < intervals.Length ? intervals[i] : i < 23 ? 3 : i < 46 ? 2 : 1;
                int slot = (LeadSlot + 29 * i) % all.Length;
                double hit = last ? Charge : frame / 60.0;
                all[i] = new Flyer {
                    Slot = slot, Time = hit, Jade = last ? i % 2 != 0 : i >= 8 && (i < 17 || i % 2 != 0),
                    Pass = i < firstPass.Length ? firstPass[i] : last ? 11.99 + .017 * (i - Singles) : hit - Mix(.72, .31, Step(8, 59, i)),
                    Weight = last ? 1.48 : .60 + .51 * Math.Sqrt(i / (double)Singles),
                    Accent = i == 0 || i == 4 || i == 8 || i == 24 || i == Singles,
                    Angle = StrikeArc(i),
                    Rim = i == 0 ? .5 : .12 + .76 * Rnd(slot + 2.9), Roll = 6 * Rnd(slot + 12),
                    Lift = Rnd(slot + 21) - .5, Spread = Rnd(slot + 33) - .5
                };
                // Reserve a separate launch frame even when the final swords strike together.
                if (i > 0)
                {
                    int launch = (int)Math.Round(60 * (6.26 + .51 * (all[i].Pass - firstPass[1])));
                    all[i].LaunchFrame = Math.Max(launch, all[i - 1].LaunchFrame + 1);
                }
            }
            return all;
        }

        // The first blow on each ring leaves its only scar. The others skate across the engraving.
        private static double StrikeArc(int i)
        {
            if (i < FirstSweep.Length) return FirstSweep[i];
            if (i < 17) return -.364 * (i - 8);
            if (i >= Singles) return (i % 2 == 0 ? 1 : -1) * ((i - Singles) / 2) * Tau / 6;
            int pair = (i - 17) / 2;
            return i % 2 == 0 ? 1.42 + 1.1 * pair : -3.37 - .92 * pair;
        }

        // The inverse of the stride maps each wheel sword to its own flight.
        internal static double Sally(int slot)
        {
            int i = (slot - LeadSlot + Fleet.Length) * 5 % Fleet.Length;
            return i == 0 ? Breakout : Fleet[i].LaunchFrame / 60.0;
        }

        // How far the blows have pushed a ring: it gives way at once, swings, and keeps a part of every blow.
        private static double Push(double age, bool jade)
        {
            double sum = 0;
            foreach (Flyer hit in Fleet)
            {
                double dt = Math.Min(age, Rebound) - hit.Time;
                if (dt <= 0) break;
                double w = hit.Time == Charge ? .14 : hit.Weight * (hit.Jade == jade ? 1 : .24)
                    * (hit.Accent ? 1.5 : .63 * Step(11.88, 9.42, hit.Time) + .105);
                sum += w * (.115 * (1 - Math.Exp(-9 * dt)) + .42 * Math.Exp(-3.4 * dt) * Math.Sin(8.2 * dt));
            }
            sum += .10 * Step(Charge + .15, Rebound, age);
            double free = age - Rebound;
            return free <= 0 ? sum : sum * Math.Exp(-1.7 * free) * Math.Cos(10.5 * free);
        }

        private static readonly P3 Sunset = new P3(.62, .52, -.58).Unit;

        private Hoop Bronze(double age)
        {
            double p = 1.28 * Math.Tanh(Push(age, false) / 1.28);
            Hoop b = new Hoop
            {
                Center = new P3(3 * p, 51 + 5 * p + 1.2 * Math.Sin(1.1 * age), 17 * p), R = 62, Width = 22, H = 6, Light = 1, Key = Sunset, Phase = Pi + .30, Lake = true
            };
            b.Pose(.42 - .56 * p, .085 + .47 * p, .145 * p);
            b.Wound = Damage(age, false);
            b.Heat = .5 * Strain(age);
            Struck(ref b, age);
            return b;
        }

        private Hoop Jadeite(double age)
        {
            double p = 1.24 * Math.Tanh(Push(age, true) / 1.24);
            Hoop b = new Hoop
            {
                Jade = true, Center = new P3(3 * p, 51 + 4 * p + 1.2 * Math.Sin(1.1 * age), 12 * p), R = 88, Width = 12, H = 4.4, Light = 1, Key = Sunset, Phase = Pi - .24, Lake = true
            };
            // Keep the inner lip above the lake so the intact ring stays readable.
            b.Pose(-.44 + .38 * p, .92 - .125 * p, -.06 - .16 * p);
            b.Wound = Damage(age, true);
            b.Heat = .5 * Strain(age);
            Struck(ref b, age);
            return b;
        }

        private static double Damage(double age, bool jade)
        {
            double sum = 0;
            foreach (Flyer hit in Fleet)
            {
                if (hit.Time > age) break;
                if (hit.Jade != jade) continue;
                // The first strike bites to the centre. Later hits finish the same fissure.
                if (hit.Angle == 0) sum += .56 * Step(hit.Time, hit.Time + .083, age);
                else sum += hit.Weight * .12 * Step(hit.Time, hit.Time + .10, age);
            }
            return Math.Min(1, sum);
        }

        // Before the rebound the light swells out of the scars.
        private static double Strain(double age) { return Step(Charge + .22, Rebound, age) * Step(Rebound + .5, Rebound, age); }

        private void Struck(ref Hoop b, double age)
        {
            double delay = 0, power = 0, angle = 0, rim = .5;
            foreach (Flyer hit in Fleet)
            {
                if (hit.Time > age) break;
                if (hit.Jade != b.Jade) continue;
                if (hit.Angle == 0)
                {
                    b.Hit = age - hit.Time;
                    b.HitPower = .75 * hit.Weight;
                }
                power = hit.Weight;
                delay = age - hit.Time;
                angle = hit.Angle;
                rim = angle == 0 ? .5 : hit.Rim;
                if (hit.Time == Charge) break;
            }
            b.Flash = b.At(b.Phase + angle, rim, 1.1);
            b.FlashPower = power * Math.Exp(-8 * delay) + .9 * Strain(age);
            b.FlashReach = 58;
        }

        private static P3 Scar(Hoop b, double angle) { return b.At(b.Phase + angle, .5, 1.2); }

        // ------------------------------------------------------------------ close to the rings

        private static double Kick(double age)
        {
            double sum = 0;
            foreach (Flyer hit in Fleet)
            {
                double dt = age - hit.Time;
                if (dt <= 0) break;
                if (hit.Accent) sum += hit.Weight * Math.Exp(-3.4 * dt) * (1 - Math.Exp(-22 * dt));
            }
            return sum;
        }

        // The lens follows the sweep of impacts just above the water. Heavy blows throw it back.
        private static void Lens(double age, out P3 eye, out P3 at)
        {
            double k = Step(Contact - .4, Charge + .1, age), angle = Mix(.06, -.38, k);
            double far = Mix(142, 116, k) + 16 * Kick(age) - 7 * Strain(age) - 13 * Pulse(10.19, .32, age);
            double hurled = Step(Rebound + .02, Upwards, age);
            double sweep = Step(Contact, 9.65, age) * (1 - hurled);
            far += 6 * sweep + 10 * hurled;
            angle += .30 * Math.Sin(2.85 * (age - Contact)) * sweep;
            far -= 11 * Pulse(11.8, .34, age) * sweep;
            eye = new P3(Math.Sin(angle) * far, Mix(9.5, 17, k) + 9 * hurled, -Math.Cos(angle) * (far + 26 * hurled));
            at = new P3(0, 40 + 71 * hurled + 6 * sweep, 0)
                - new P3(Math.Cos(angle), 0, Math.Sin(angle)) * (Mix(35, 26, k) - 32 * sweep);
        }

        private void Assault(double age)
        {
            P3 eye, at;
            Lens(age, out eye, out at);
            // Continue the tilt until the bronze rim slips below the lens.
            double follow = Step(13.22, Upwards, age);
            if (follow > 0)
            {
                P3 forward = at - eye;
                double pitch = Mix(Math.Asin(forward.Unit.Y), 1.21, follow);
                at = eye + (new P3(forward.X, 0, forward.Z).Unit * Math.Cos(pitch) + Up * Math.Sin(pitch)) * 100;
            }
            Aim(eye, at, 56 + 15 * follow, (-.035 + .02 * Math.Sin(age) + .03 * Kick(age)) * (1 - follow));
            double azimuth = Math.Atan2(_camAhead.X, _camAhead.Z);
            // On portrait displays the extra rows below the horizon leave the frame last.
            double panDown = Math.Max(0, _halfHeight - 540) * Step(13.36, Upwards, age) * 1.35;
            _oy += panDown * _sy;
            Top -= panDown;
            Shore(azimuth, 1, Step(13.20, 13.49, age), Step(13.335, 13.62, age));

            Hoop bronze = Bronze(age), jade = Jadeite(age);
            Waves(2, age);
            SortHoops(4, bronze.Center, 100);
            DrawHoop(bronze); DrawHoop(jade);
            Star(HoopLayer(bronze.Center), bronze.Center, 6, 1);
            Surf(23, bronze, age);
            Surf(23, jade, age);
            for (int n = 0; n < Fleet.Length; n++)
            {
                Flyer hit = Fleet[n];
                double dt = age - hit.Time;
                if (dt < 0) break;
                Hoop ring = hit.Jade ? jade : bronze;
                if (hit.Accent || n == Singles + 1)
                {
                    Shed(24, ring, dt, hit.Weight, hit.Slot);
                    Erupt(22, ring, dt, hit.Weight, hit.Slot);
                }
                if (dt < .5) Sparks(ring, hit, dt);
            }
            Hoop fixedBronze = age > Rebound ? Bronze(Rebound) : bronze, fixedJade = age > Rebound ? Jadeite(Rebound) : jade;
            for (int i = 0; i < Fleet.Length; i++) Fly(i, age, fixedBronze, fixedJade);
            double strain = Strain(age);
            if (strain > 0)
            {
                Glow(28, At(Scar(bronze, 0)), 230, Gold, .7 * strain);
                Glow(28, At(Scar(jade, 0)), 200, Ice, .6 * strain);
            }
            double tension = Range(-.32, -.08, .0, .28, age - Rebound);
            if (tension > 0) Dim(40, .4 * tension);
            if (age > Rebound) Shock(age, bronze, jade);
            if (panDown > 0)
            {
                // Grid points are already in window space. Quads are projected at presentation.
                _oy -= panDown * _sy;
                Top += panDown;
                for (int j = 1; j <= _count; j++)
                {
                    if (_patches[j].Rows > 0) continue;
                    _patches[j].A.Y += panDown; _patches[j].B.Y += panDown;
                    _patches[j].C.Y += panDown; _patches[j].D.Y += panDown;
                }
            }
            if (follow > 0) Omen(age);
        }

        // The blow drives the ring down and the lake shoots up around its foot.
        private void Erupt(int layer, Hoop b, double dt, double weight, double seed)
        {
            const double life = 1.3;
            if (dt > life) return;
            double high = (16 + 19 * weight) * (1 - Math.Exp(-10 * dt)) - 33 * Math.Max(0, dt - .24) * Math.Max(0, dt - .24);
            double wide = (26 + 14 * weight) * (.7 + .5 * dt);
            if (high < 3) return;
            double flip = Rnd(seed) < .5 ? 0 : 1;
            Card(layer, _art.Crown, new P3(b.Center.X + 56 * (Rnd(seed + 1) - .5), high * .5 - 2, b.Center.Z - 12), _camRight * wide, new P3(0, high * .5 + 1, 0),
                Step(life, .38, dt) * (b.Jade ? .51 : .68), .94, flip, 0, 1 - flip, 1, 3);
        }

        // Only the two arcs cutting the surface break the reflection.
        private void Surf(int layer, Hoop b, double age)
        {
            double low = Math.Sqrt(b.W.Y * b.W.Y + b.U.Y * b.U.Y) * b.R;
            double depth = low - b.Center.Y + .76 * b.N.Y * b.H;
            if (depth <= 0) return;
            double bottom = Math.Atan2(b.W.Y, b.U.Y) + Pi, half = Math.Acos(Clamp(1 - depth / low));
            double force = Step(0, 3, depth) * (.67 + .38 * Math.Min(1.3, Kick(age)));
            for (int side = -1; side <= 1; side += 2)
            {
                double a = bottom + half * side, seed = b.R + 15 * side;
                P3 outside = b.At(a, 0, -.76);
                double inner = Math.Acos(Clamp((b.Center.Y + .64 * b.H * b.N.Y) / (low * (1 - .68 * b.Width / b.R))));
                P3 inside = b.At(bottom + inner * side, .68, .64);
                inside.Y = 0;
                P3 root = Mix(outside, inside, .52);
                V p;
                if (!See(root, out p)) continue;
                double px = Px(root), r = px * (side > 0 ? 17 : 14);
                V line = At(inside) - At(outside);
                Glow(layer, p, line.Length * .80 + .39 * r, Ice, .23 * force, .09 * r, Math.Atan2(line.Y, line.X));
                double phase = .53 + .34 * Math.Sin(age * 7 + seed) + .13 * Math.Sin(age * 17 - seed);
                Sprite(layer, _art.Ripples, p, 3.8 * r, .64 * r, -.02 * side, (.44 + .21 * phase) * force);
                Glow(layer, p, r * 1.46, b.Color, .13 * force, r * .18);
                // Different arcs throw different amounts of spray as the ring rolls.
                V crest = p - new V(.15 * r * side, .11 * r);
                if (side > 0)
                    Foam(layer, crest, (1.26 + phase) * r, (.46 + .36 * phase) * r, -.08, .58 * force);
                else
                    Tile2(layer, _art.Spray, 2, 2, b.Jade ? 1 : 2, crest, -1.44 * r, (.37 + .32 * phase) * r, -.16, .49 * force);
                for (int n = 0; n < 32; n++)
                {
                    double speed = 1.35 + Rnd(n + seed), t = Frac(age * speed + Rnd(seed + n * 3.6));
                    double dx = (Rnd(seed * .1 + n) - .36) * (13 + 14 * phase) * side;
                    double dy = (1 + 5 * Rnd(n * .4 + seed)) * force;
                    V drop = p + line * (Rnd(n + 7.1) - .5) + new V(dx * t, -4 * t * (1 - t) * dy) * px;
                    V tail = new V(dx, (8 * t - 4) * dy) * (px * speed * .015);
                    Line(layer, drop, drop - tail, Math.Max(.75, .10 * px), n % 4 == 0 ? Pale : Ice, .95 * force * (1 - t));
                }
            }
        }

        // Fold the wet base under the breaker so its bottom row cannot cut across the water.
        private void Foam(int layer, V center, double w, double h, double angle, double alpha)
        {
            V x = D(angle), y = x.Perp;
            int g = Grid(layer, _art.Crown, 9, 6, alpha);
            for (int i = 0; i < 9; i++)
            for (int j = 0; j < 6; j++)
            {
                double u = i / 8.0, v = j <= 3 ? j / 3.0 : 1 - (j - 3) * .49;
                double d = j <= 3 ? v : 1 + .17 * (j - 3) * (.6 + .6 * Rnd(i + angle));
                Node(g + j * 9 + i, center + x * ((u - .5) * w) + y * ((d - .5) * h), u, v, j <= 3 ? 1 : j == 4 ? .42 : 0);
            }
        }

        // Rings of water run out from under the rings after every heavy blow.
        private void Waves(int layer, double age)
        {
            foreach (Flyer hit in Fleet)
            {
                double dt = age - hit.Time;
                if (dt < 0) break;
                if (!hit.Accent || dt > 1.9) continue;
                double r = 28 + 147 * (1 - Math.Exp(-1.18 * dt));
                Card(layer, _art.Ripples, new P3(0, .2, 0), new P3(r, 0, 0).Turn(Up, hit.Time * 5), new P3(0, 0, r).Turn(Up, hit.Time * 5),
                    .82 * hit.Weight * Step(1.65, .5, dt), 1, 0, 0, 1, 1, 18);
            }
        }

        // Water drains off the lifted rim. The last drops detach after the initial sheet.
        private void Shed(int layer, Hoop b, double dt, double weight, int seed)
        {
            if (dt <= 0 || dt >= 1.42) return;
            double flow = Step(0, .10, dt) * Step(1.42, .67, dt);
            for (int n = 0; n < 4; n++)
            {
                double a0 = .02 + .81 * n + .19 * Rnd(seed + n * 4.1), span = .55 + .32 * Rnd(seed + n);
                double fall = (25 * dt + 112 * dt * dt) * (.74 + .5 * Rnd(seed + n * 3));
                double loose = 138 * Math.Pow(Math.Max(0, dt - .63), 2);
                double u0 = .42 * Rnd(seed + n * 7);
                int g = Grid(layer, n % 2 == 0 ? _art.Veil : _art.Cascade, 17, 8, Math.Min(.92, .62 * weight + .15) * flow);
                for (int i = 0; i <= 16; i++)
                {
                    double u = i / 16.0, a = a0 + span * u;
                    P3 p = b.At(a, .02, .24);
                    double run = fall * (.78 + .36 * Rnd(i + seed * 3.1));
                    double light = Step(0, .14, u) * Step(1, .86, u);
                    for (int j = 0; j < 8; j++)
                    {
                        double v = j / 7.0, down = Mix(loose, Math.Min(p.Y, run), v);
                        P3 q = p - Up * down + b.Radial(a) * (down * .09) - _camAhead * (v * 1.7);
                        q.Y = Math.Max(0, p.Y - down);
                        Spot(g + j * 17 + i, q, u0 + .56 * u, .13 * (1.42 - dt) + .81 * v,
                            light * Step(0, 5, p.Y - loose) * Step(1, .72, v));
                    }
                }
            }
        }

        private void Sparks(Hoop ring, Flyer hit, double dt)
        {
            P3 at, inward;
            Seat(hit, ring, out at, out inward);
            V p = At(at), back = At(at - inward * 10) - p;
            double px = Px(at), w = hit.Weight, seed = hit.Time * 100 + hit.Slot, turn = Math.Atan2(back.Y, back.X);
            bool volley = hit.Time == Charge;
            double density = volley ? .56 : hit.Accent ? 1 : Mix(.95, .62, Step(10.3, 12.1, hit.Time));
            if (volley) w *= .74;
            if (dt > .15 + .35 * density) return;
            double size = px * (18 + 38 * w) * (.56 + .50 * density) * (.5 + .6 * Math.Min(1, dt * 8));
            int layer = HoopLayer(at) + 1;
            double fade = hit.Angle == 0 ? .12 : hit.Time < 10.25 || volley ? .16 : .21;
            Tile2(layer, _art.Impact, 2, 2, (int)seed % 4, p, size * 1.18, size, turn, .82 * density * Step(fade, .03, dt), .85);
            Glow(layer, p, px * 11 * w, White, 1.35 * density * Math.Exp(-25 * dt));
            Glow(layer, p, px * 39 * w, ring.Color, .42 * density * Math.Exp(-16 * dt));
            if (hit.Accent || hit.Time == Charge)
            {
                double hot = Math.Exp(-8 * dt) * (volley ? .51 : 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    V q = At(Scar(ring, hit.Angle + side * (.20 + 1.8 * dt)));
                    Bolt(layer, p, q, 3 * px, .24 * px, hit.Slot + side, dt * 1.8, 1.1 * hot, ring.Color);
                }
                Glow(layer, p, 51 * px * w, Pale, .52 * hot, 2.4 * px * w, turn);
            }
            if (hit.Angle == 0 && dt < .372) Splinters(hit, dt);
            int count = (int)((13 + 44 * w) * density);
            for (int i = 0; i < count; i++)
            {
                // Most sparks are thrown back along the blade, some run along the ring.
                double a = turn + (Rnd(seed + i * 1.3) + Rnd(seed + i * 3.9) - 1) * (i % 3 == 0 ? 2.8 : 1.25), life = .22 + .38 * Rnd(seed + i * .7);
                if (dt > life) continue;
                V d = D(a) * ((26 + 120 * Rnd(seed + i * 2.1)) * (.6 + .5 * w) * px);
                V q = p + d * (dt * (1 - .7 * dt)) + new V(0, 80 * px * dt * dt), tail = d * (.026 * (1 - 1.2 * dt)) + new V(0, 3.2 * px * dt);
                Line(34, q, q - tail, Math.Max(1, px * .22), i % 4 == 0 ? White : i % 4 == 1 ? Pale : ring.Jade && i % 4 == 2 ? Ice : Gold, 1.7 * (1 - dt / life));
            }
        }

        // Detached chips keep their launch frame while the ring recoils beneath them.
        private void Splinters(Flyer hit, double dt)
        {
            Hoop b = hit.Jade ? Jadeite(hit.Time) : Bronze(hit.Time);
            P3 tangent = b.Radial(b.Phase + Pi * .5);
            double v = b.Jade ? .62 : .12;
            for (int i = 0; i < 18; i++)
            {
                double seed = hit.Slot + 2.37 * i, t = dt - .032 * Rnd(seed);
                if (t <= 0) continue;
                double side = i % 2 == 0 ? 1 : -1;
                P3 velocity = tangent * (side * (24 + 71 * Rnd(seed + .7)))
                    + b.N * (12 + 52 * Rnd(seed + 1)) + b.Radial(b.Phase) * (46 * Rnd(seed + 2) - 18);
                P3 q = b.At(b.Phase, .18 + .45 * Rnd(seed + 3), 1.1) + velocity * t - Up * (86 * t * t);
                if (q.Y < 0 || Far(q) < 4) continue;
                double spin = seed + side * t * (13 + 25 * Rnd(seed + 4));
                double r = Px(q) * (.27 + .68 * Rnd(seed + 5)) * (b.Jade ? .77 : 1);
                double fade = Range(0, .038, .16, .34, t), face = Math.Cos(1.6 * spin);
                V p = At(q), d = D(spin) * r, across = d.Perp * (.18 + .55 * Math.Abs(face));
                int layer = HoopLayer(q) + 1;
                Quad(layer, _art.Relief, p - d, p + across, p + d, p - across * .47, fade,
                    .69 + .29 * face, .24, v, .29, v + .12);
                Line(layer, p - d, p + across, .09 * r, b.Color, fade * (.85 + .6 * face));
            }
        }

        // The blade first slides across the rim, then the force of the impact spins it away.
        private static P3 Carom(Hoop ring, Flyer f, double t)
        {
            double slide = 1 - Math.Exp(-6 * t);
            double angle = ring.Phase + f.Angle + (f.Jade ? -1 : 1) * ((2.03 + 2.02 * f.Spread) * t + .49 * slide);
            double rise = Step(.045, .43, t);
            P3 to = ring.At(angle, f.Rim, 1.05) + (ring.Radial(angle) * (21 + 37 * f.Lift)
                + ring.N * (12 + 20 * f.Spread)) * rise;
            // The pressure wave kicks low flyers off the lake.
            if (to.Y < 2) to.Y = 2 + (2 - to.Y) * .66;
            return to;
        }

        private void Skim(Hoop ring, Flyer f, double t, P3 contact, P3 tip)
        {
            double heat = Step(.49, .1, t);
            int layer = HoopLayer(tip) + 1;
            V[] path = new V[7];
            double[] radius = new double[7];
            double step = Math.Min(.017, t / 6);
            for (int k = 0; k <= 6; k++)
            {
                P3 p = k == 0 ? tip : Carom(ring, f, t - step * k);
                path[k] = At(p);
                radius[k] = Px(p) * (1.44 - .236 * k);
            }
            Ribbon(layer, path, 7, radius, ring.Color, .94 * heat);
            Glow(layer, path[0], Px(tip) * 7, Pale, .81 * heat);
            if (t < .13) Bolt(layer, At(contact), path[0], 12, 1.4, f.Slot * 7, t, 1.14 * Step(.13, .045, t), ring.Color);
        }

        private void Fly(int i, double age, Hoop bronze, Hoop jade)
        {
            Flyer f = Fleet[i];
            if (age < f.Pass) return;
            double dt = age - f.Time;
            Hoop ring = f.Jade ? jade : bronze;
            P3 to, inward;
            Seat(f, ring, out to, out inward);
            if (i > 0 && i < Windward.Length && dt < .09)
            {
                SweepIn(i, f, age, to, inward);
                if (dt < 0) return;
            }
            else if (dt < 0)
            {
                Approach(f, age, to, inward);
                return;
            }
            double ride = Math.Min(age, Rebound) - f.Time;
            if (f.Angle != 0 && f.Time != Charge)
            {
                P3 touching = to;
                to = Carom(ring, f, ride);
                P3 dir = (Carom(ring, f, ride + .006) - to).Unit;
                inward = Mix(inward, dir, 1 - Math.Exp(-15 * ride)).Unit;
                // Lift the hilt of a skimming sword before it turns over.
                to.Y += Step(Rebound - .16, Rebound, age) * Math.Max(0, SwordLength * inward.Y + .65 - to.Y);
                if (ride > .001 && ride < .49) Skim(ring, f, ride, touching, to);
            }
            if (age > Charge - .065 && i < Singles)
            {
                int lane = Array.IndexOf(CounterFlyers, i);
                if (lane >= 0)
                {
                    Counterstroke(i, lane, f, age, to, inward, bronze.Center);
                    return;
                }
            }
            if (age > Rebound) { Flung(i, f, age, to, inward, bronze.Center); return; }
            // The point stays seated while the hilt recoils across the engraving.
            if (f.Angle == 0)
            {
                double kick = .38 * Math.Exp(-10 * dt) * Math.Sin(33 * dt);
                inward = (inward + ring.Radial(ring.Phase + Pi * .5) * kick).Unit;
            }
            double shiver = .084 * Math.Exp(-5 * dt) * Math.Sin(58 * dt) + .028 * Strain(age) * Math.Sin(71 * age + i);
            inward = (inward + new P3(shiver, shiver * .7, 0)).Unit;
            int layer = HoopLayer(to) + 1;
            Blade3(layer, to, inward, SwordLength, f.Roll + ride * 4, 1, .91 + .09 * Strain(age));
            Glow(layer, At(to), Px(to) * 4.5, f.Jade ? Ice : Gold, .46 * Math.Exp(-2 * dt) + .61 * Strain(age));
        }

        // These swords have skated outside the frame. They wheel back in for the core.
        private static readonly int[] CounterFlyers = { 17, 35, 33, 11, 29 };
        private static readonly double[] CounterAngles = { 2.54, -.27, .79, 3.46, 4.56 };
        private static readonly double[] CounterRadii = { 554, 620, 468, 544, 446 };
        private static readonly double[] CounterDepths = { 31, 30, 40, 42, 52 };

        private void Counterstroke(int i, int lane, Flyer f, double age, P3 at, P3 inward, P3 heart)
        {
            double a = CounterAngles[lane];
            V d = D(a);
            double dt = age - Rebound;
            double press = Step(-.384 + lane * .009, -.087 + .008 * lane, dt);
            double t = Math.Max(0, dt - .026 - .007 * lane);
            double swept = Step(.003, .085, t);
            double range = CounterRadii[lane] * .69;
            double reach = Mix(lane == 2 || lane == 4 ? 1120 : 1770, range, press);
            double recoil = (1 - Math.Exp(-9 * t)) * 154;
            double ricochet = recoil + t * (850 + 420 * Rnd(i + 1.7) + t * 960);
            double gust = t * t * (6750 + 3120 * Rnd(i + 6.1));
            V center = Mix(At(heart), new V(910, 510), Step(.02, .25, dt));
            V aim = center + d * (reach + ricochet) - new V(0, gust);
            // Keep the low flyer below the frame until it rolls into its charge.
            if (lane == 2)
            {
                aim.Y += 390 * Step(-.22, -.38, dt);
                aim.X += 127 * Step(0, .16, t);
            }
            double depth = Mix(lane == 2 ? 15 : 38, CounterDepths[lane] * .87, press) - 5 * Step(0, .245, t);
            double pivot = Step(Charge - .065, Charge - .005, age);
            P3 middle = Mix(at - inward * (SwordLength * .5), Lift(aim, depth), pivot);
            if (lane == 2) pivot = Step(Charge - .045, Charge + .02, age);
            double spin = (d.X < 0 ? -1 : 1) * Step(.085, .222 + .027 * Rnd(i + 3.13), t) * (2.14 + .77 * Rnd(i + 2.1));
            V tangent = -D(a + spin + .026 * Math.Sin(age * 87 + i) * press);
            P3 axis = _camRight * tangent.X - _camUp * tangent.Y;
            P3 dir = Mix(inward, (axis + (middle - _eye).Unit * (.61 - .52 * swept)).Unit, pivot).Unit;
            if (lane == 2) dir = (dir - Up * (dir.Y * 4 * pivot * (1 - pivot))).Unit;
            middle.Y = Math.Max(middle.Y, .58 + Math.Abs(dir.Y) * (SwordLength * .5));
            P3 tip = middle + dir * (SwordLength * .5);
            V point = At(tip), hilt = At(tip - dir * (SwordLength * .92));
            int color = lane == 0 || lane == 3 ? Ice : Gold;
            double wind = Range(-.37, -.24, -.17, -.065, dt);
            if (wind > 0) Slipstream(44, hilt, (point - hilt).Unit, 405, 21, color, .64 * wind);
            if (t > 0 && t < .43)
            {
                V arc = d * (ricochet * .65), up = new V(0, gust);
                V[] path = { point, point - arc * .32 + up * .34, point - arc * .69 + up * .61, point - arc + up * .79 };
                double[] width = { 18, 13, 7, .06 };
                Ribbon(44, path, 4, width, color, 1.08 * Range(0, .10, .21, .43, t));
            }
            Blade3(47, tip, dir, SwordLength, f.Roll + 4 * (age - f.Time) + 9 * t, 1, 1);
            double fire = Range(-.30, -.134, .077, .26, dt);
            if (fire <= 0) return;
            Glow(45, point, 165, color, .85 * fire);
            Glow(48, point, 62, Pale, 1.25 * fire);
            double lash = Range(-.070, -.018, .043, .18, dt);
            if (lash > 0)
            {
                V star = At(Bronze(age).Center);
                V end = Mix(point, star, Step(-.07, -.025, dt));
                V lead = Mix(end, point, Step(.045, .17, dt));
                Bolt(43, lead, point, 26, 3.5, 315 + lane, age, 1.52 * lash, lane == 1 ? Pale : Ice);
            }
            double spark = Range(-.03, .02, .13, .285, dt);
            if (spark > 0)
            {
                V mark = Mix(point, hilt, Step(0, .126, t));
                Bolt(48, point, hilt, 27, 2.65, 560 + lane, age, .85 * spark, color);
                Glow(48, mark, 101, color, .95 * spark);
            }
        }

        // The shock clears the space around the rings before the updraft takes the swords.
        private void Flung(int i, Flyer f, double age, P3 at, P3 inward, P3 heart)
        {
            const double length = SwordLength;
            P3 origin = at - inward * (length * .5);
            V from = At(origin), center = At(heart), outwards = (from - center).Unit;
            // The crest reaches the inner ring first and the scattered swords last.
            double delay = .012 + .094 * Clamp((from - center).Length / 750) + .009 * Rnd(i + 3.4);
            double t = Math.Max(0, age - Rebound - delay);
            double z = Far(origin);
            bool near = i == 0 || i == 8 || i == 64 || i == 67 || i == 68 || i == 70;
            double stop = near ? 18 + 10 * Rnd(i + .47) : Math.Min(z, 48 + 47 * Rnd(i + .77));
            double flight = near ? .207 : .24 + .20 * Rnd(i + 12.8);
            double span = (249 + 244 * Rnd(i + 6.1)) * (near ? 1.33 : 1);
            double rise = (1130 + 2210 * Rnd(i + 2.6)) * (near ? 1.13 : 1);
            // A low sword skims off to the side before the camera looks up.
            V lateral = new V(outwards.X, Math.Min(.28, outwards.Y));
            V deflect = lateral + new V(.32 * (Rnd(i + 5.2) - .5), .33 * (Rnd(i + 8.8) - .55));
            double skid = Step(.05, .45, outwards.Y) * Step(.82, .33, Math.Abs(deflect.X));
            deflect.X += (origin.X < heart.X ? -1 : 1) * .73 * skid;
            if (i == 68) deflect.X = 1.22;
            double twist = Rnd(i + 7.7) * Tau;
            V[] path = new V[7];
            int n = 0;
            for (; n < 7; n++)
            {
                double past = Math.Max(0, t - .012 * n);
                double r = (.41 * (1 - Math.Exp(-7.54 * past)) + past * (2.0 + past * 1.54)) * span;
                // A sword already thrown clear has to keep climbing as the camera catches up.
                double wind = Step(13.32, Upwards, age - .012 * n);
                path[n] = from + deflect * r - new V(0, rise * past * past + (1520 + Math.Max(0, _halfHeight - 540) * 2.62) * wind * wind);
                if (past == 0) { n++; break; }
            }
            double depth = Mix(z, stop, 1 - Math.Pow(Clamp(1 - t / flight), 2));
            P3 middle = Lift(path[0], depth);
            // The blade rolls over the guard as the wave reaches it.
            V motion = (path[0] - center).Unit;
            P3 edge = _camRight * motion.X - _camUp * motion.Y;
            double roll = .78 * Math.Sin(twist + t * 21);
            if (near) roll += 1.17 * Step(.1, .47, t) * (Rnd(i + 3.7) - .47);
            P3 outward = (edge.Turn(_camAhead, roll) - (middle - _eye).Unit * .52).Unit;
            P3 axle = inward.Cross(outward).Unit;
            double angle = Math.Acos(Math.Max(-1, Math.Min(1, inward.Dot(outward))));
            P3 dir = inward.Turn(axle, angle * Step(0, .096, t));
            middle.Y = Math.Max(middle.Y, .52 + Math.Abs(dir.Y) * (length * .5));
            double width = Math.Min(22, Px(middle) * 1.38);
            double[] radius = new double[7];
            V back = At(middle - dir * (5.9 * Step(.012, .11, t))) - path[0];
            for (int j = 0; j < n; j++)
            {
                double taper = 1 - j / 7.0;
                path[j] += back * taper;
                radius[j] = width * taper;
            }
            double air = Step(156, 32, Far(middle));
            double hot = Range(0, .053, .17, .54, t) * (.42 + .58 * air);
            Ribbon(30, path, n, radius, f.Jade ? Ice : Gold, 1.16 * hot);
            if (t > 0 && t < .30 && (i >= Singles || i == 0 || i == 8))
            {
                V rear = path[0];
                int color = f.Jade ? Ice : Gold;
                double snap = Range(0, .046, .11, .30, t);
                if (i == 0 || i == 8 || i == 67)
                    Bolt(30, Mix(At(at), rear, Step(.08, .24, t)), rear, 55, 3.1, 671 + i, age, snap * 1.68, color);
                Glow(42, rear, 93, Pale, snap * 1.19);
                Glow(42, rear, 221, color, .68 * snap);
            }
            int layer = 31 + (int)(9 * Step(132, 22, Far(middle)));
            Blade3(layer, middle + dir * (length * .5), dir, length, f.Roll + 4 * (Rebound - f.Time) + 7 * t, 1, .68 + .32 * air);
        }

        // Where a sword ends up, in the frame of the ring it hits.
        private static void Seat(Flyer f, Hoop ring, out P3 at, out P3 inward)
        {
            double a = ring.Phase + f.Angle;
            at = ring.At(a, f.Angle == 0 ? .5 : f.Rim, 1.05);
            if (f.Slot == LeadSlot) { inward = new P3(.76, .52, 1).Unit; return; }
            P3 tangent = ring.Radial(a + (ring.Jade ? -1 : 1) * Pi * .5);
            inward = (-ring.N * .64 + ring.Radial(a) * (-.36 + .85 * f.Spread)
                + tangent * (.51 + 1.22 * f.Lift) + new P3(.15, .16, .65)).Unit;
        }

        private void Slipstream(int layer, V rear, V forward, double span, double width, int color, double energy)
        {
            V bend = forward.Perp * (.048 * span);
            V[] path = { rear, rear - forward * (.25 * span), rear - forward * (.58 * span) + .25 * bend, rear - forward * span + bend };
            double[] radius = { width * .7, width * .5, width * .21, .02 };
            Ribbon(layer, path, 4, radius, Ice, .31 * energy);
            for (int i = 0; i < radius.Length; i++) radius[i] *= .22;
            Ribbon(layer, path, 4, radius, color, .88 * energy);
        }

        // The first arrivals are spaced far enough apart to follow each sword to the rim.
        private static readonly double[] Windward = { 0, 3.13, -.39, -.28, .02, -.40, -2.89, -2.98, 3.86, 3.23, 3.03, 2.96, 1.135, .20, .07, -.22, -.54 };

        private static double Advance(double u)
        {
            return u * (.17 + .83 * u * u * u * u * u);
        }

        private void SweepIn(int i, Flyer f, double age, P3 to, P3 inward)
        {
            double span = f.Time - f.Pass, dt = age - f.Time;
            double u = Clamp(1 + dt / span), s = Advance(u);
            V dir = D(Windward[i]);
            double edge = Math.Min(_halfWidth / Math.Max(.01, Math.Abs(dir.X)), _halfHeight / Math.Max(.01, Math.Abs(dir.Y)));
            V from = Hub + dir * (edge + 58), end = At(to);
            // Match the final tangent to the blade and keep the low arcs above water.
            V entry = At(to - inward * SwordLength) - end;
            V control = end + entry.Unit * Math.Min(420, (from - end).Length * .4);
            if (control.Y > end.Y) control.Y = end.Y + Math.Min(28, (control.Y - end.Y) * .45);
            V tip = Mix(Mix(from, control, s), Mix(control, end, s), s);
            double depth = Mix(32 + 6 * f.Spread, Far(to), s * s);
            P3 point = Lift(tip, depth);
            V travel = Mix(control - from, end - control, s).Unit;
            P3 tangent = _camRight * travel.X - _camUp * travel.Y;
            double thrust = .5 + .59 * u + 2.1 * Step(12, 2, point.Y);
            P3 axis = Mix(((point - _eye).Unit * thrust + tangent).Unit, inward, Step(.68, 1, s)).Unit;
            V tail = At(point - axis * SwordLength);
            double hot = Range(-.22, -.105, 0, .09, dt);
            if (hot > .001)
            {
                // Let the wake run up to the point of contact as the blade turns.
                V offset = (tail - tip) * Step(0, -.064, dt);
                V[] path = new V[9];
                double[] width = new double[9];
                for (int j = 0; j < 9; j++)
                {
                    double q = j * .125;
                    double k = Advance(Clamp(u - q * (.15 - Math.Max(0, dt)) / span));
                    V past = Mix(Mix(from, control, k), Mix(control, end, k), k);
                    path[j] = past + offset * (1 - .25 * q);
                    width[j] = (21 - 20 * q) * hot;
                }
                Ribbon(30, path, 9, width, Ice, .63 * hot);
                for (int j = 0; j < 9; j++) width[j] *= .20;
                Ribbon(30, path, 9, width, Pale, hot * 1.3);
                Glow(32, tip, 62, Gold, .75 * hot);
            }
            if (dt >= 0) return;
            if (hot > .04)
            {
                V grip = At(point - axis * (SwordLength * .76));
                double band = Math.Min(21, .044 * (tip - grip).Length);
                V edgeLight = (tip - grip).Unit.Perp * band * Math.Cos(age * 47 + i);
                V elbow = Mix(tip, grip, .42) + edgeLight;
                Bolt(32, grip, elbow, 3.9 * band, 2.6, i + 21, age, .95 * hot, Gold);
                Bolt(32, elbow, tip, 4.1 * band, 2.1, i + 41, age, .91 * hot, Pale);
                Glow(32, grip, 3.6 * band, Ice, hot * .79);
            }
            Slipstream(30, tail, (tip - tail).Unit, 176 * (1 - hot), 9, Ice, .42 * Step(0, .25, u) * (1 - hot));
            Blade3(31, point, axis, SwordLength, f.Roll + 2.6 * (1 - u), 1, .89 + .11 * hot);
            Glow(32, tip, 14 + 20 * hot, Pale, .37 + .70 * hot);
        }

        // Follow one projected flight across the cut. Its depth keeps the guard outside the lens.
        private void Approach(Flyer f, double age, P3 to, P3 inward)
        {
            double u = (age - f.Pass) / (f.Time - f.Pass), v = 1 - u;
            double angle = 2.68 + Tau * (f.Slot - LeadSlot) / Fleet.Length + .68 * f.Spread;
            V dir = D(angle), hit = At(to);
            double edge = Math.Min(_halfWidth / Math.Max(.01, Math.Abs(dir.X)), _halfHeight / Math.Max(.01, Math.Abs(dir.Y)));
            V from = Hub + dir * (edge + 48);
            V bend = dir.Perp * (280 * f.Lift) - new V(0, 80);
            double step = .69 * u + .31 * u * u * u;
            V tip = Mix(from, hit, step) + bend * (4 * step * (1 - step));
            double depth = Mix(21 + 5 * f.Spread, Far(to), u * (.11 + .89 * u * u));
            P3 point = Lift(tip, depth);
            V travel = (hit - from + bend * (4 - 8 * step)).Unit;
            P3 tangent = _camRight * travel.X - _camUp * travel.Y;
            P3 axis = Mix(((point - _eye).Unit * (.42 + .96 * u) + tangent).Unit, inward, Step(.76, 1, u)).Unit;
            V rear;
            if (See(point - axis * SwordLength, out rear))
            {
                double w = Px(point) * .85, run = Step(0, .12, u);
                Slipstream(30, rear, (tip - rear).Unit, 180 + 310 * v, w, f.Jade ? Ice : Pale, run);
                Glow(30, rear, w * 2.7, Ice, .48 * run);
            }
            Blade3(31, point, axis, SwordLength, f.Roll + 2.6 * v, 1, 1);
            Glow(32, tip, Math.Min(43, Px(point) * 2.2), Pale, .92);
        }

        // ------------------------------------------------------------------ thrown into the sky

        private void Shock(double age, Hoop bronze, Hoop jade)
        {
            double dt = age - Rebound;
            double r = 25 + 254 * dt + 415 * dt * dt;
            V heart = At(bronze.Center);
            Glow(28, heart, 590, Pale, 1.35 * Math.Exp(-15 * dt));
            // A moving crest shows which way the force travels as the core discharges.
            double power = Range(0, .041, .12, .243, dt);
            if (power > 0)
            {
                double reach = 32 + 5280 * dt + 5800 * dt * dt;
                Sprite(28, _art.Ripples, heart, 2.54 * reach, 2.16 * reach, -.4 + .31 * dt, .64 * power);
                Sprite(28, _art.Maw, heart, 3.55 * reach, 3.2 * reach, -2.5 * dt, .16 * power);
                for (int k = 0; k < 5; k++)
                {
                    const int cols = 24;
                    int g = Grid(28, _art.Wake, cols + 1, 6, .78 * power);
                    for (int i = 0; i <= cols; i++)
                    {
                        double u = i / (double)cols, a = Tau * (k + u) / 5 + .18 * dt;
                        V radial = new V(Math.Cos(a), .86 * Math.Sin(a));
                        double width = .32 + .09 * Math.Sin(a * 23) + .08 * Math.Cos(11 * a - 27 * dt);
                        double edge = .95 + .035 * Math.Cos(11 * a) + .077 * Math.Sin(a * 3 + 25 * dt);
                        for (int j = 0; j < 6; j++)
                        {
                            double v = j <= 3 ? j / 3.0 : 1 - (j - 3) * .49;
                            double r1 = reach * (edge + width * (.73 - j / 3.0));
                            V p = heart + radial * r1;
                            Node(g + (cols + 1) * j + i, p, u, v, j <= 3 ? 1 : j == 4 ? .49 : .0);
                        }
                    }
                }
                for (int k = 0; k < 67; k++)
                {
                    V d = D(k * 2.39996 + .21 * Rnd(k + 1.1));
                    double r1 = reach * (.42 + .73 * Rnd(k + .5));
                    double w = .57 + 2.2 * Rnd(k + 1.17);
                    Line(29, heart + d * (r1 * (.55 + .26 * Rnd(k + 7.1))), heart + d * r1, w, k % 3 == 0 ? Gold : Ice, .91 * power);
                }
            }
            // Thunder runs from the core to both scars before the swords tear loose.
            double flare = Range(.003, .045, .09, .23, dt);
            if (flare > 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    V wound = At(Scar(i == 0 ? bronze : jade, 0));
                    V arc = Mix(heart, wound, Step(0, .07, dt));
                    int color = i == 0 ? Gold : Ice;
                    Bolt(27, heart, arc, 84, 4.2, 340 + i, age, 1.54 * flare, color);
                    double pulse = flare * Step(.02, .08, dt);
                    Tile2(29, _art.Impact, 2, 2, i, wound, 540, 351, -1.3 + i * .64, pulse * .78);
                    Glow(29, wound, 403, color, 1.23 * pulse);
                }
            }
            for (int i = 0; i < 22; i++)
            {
                double a = Pi + Pi * (i + .45 * Rnd(i)) / 22;
                P3 foot = new P3(Math.Cos(a) * r, 0, Math.Sin(a) * r + 9);
                V v;
                if (Far(foot) < 12 || !See(foot, out v)) continue;
                double px = Px(foot), h = px * (9 + 118 * dt * (.45 + .55 * Math.Abs(Math.Cos(a)))) * (.55 + .74 * Rnd(i * 2.5));
                Tile2(27, _art.Spray, 2, 2, i % 4, v - new V(0, h * .32),
                    Math.Cos(a) * h * 1.55, h, .15 * Math.Cos(a), .56);
            }
            // The flash escapes the wounds and runs ahead of the breakers.
            for (int i = 0; i < 9; i++)
            {
                V d = D(Tau * (i + .38 * Rnd(i * .6)) / 9);
                Bolt(32, heart + d * (70 + 1300 * dt), heart + d * (180 + 3700 * dt), 65, 1.6, i, age,
                    Step(.24, .06, dt), i % 3 == 0 ? Ice : Gold);
            }
        }

        // Only the trailing spray reaches the sides of the lens.
        private void LensWater(double age)
        {
            double up = Range(13.29, 13.51, 13.55, 13.89, age);
            if (up <= 0) return;
            double wide = RightEdge - Left, span = Bottom - Top;
            for (int i = 0; i < 12; i++)
            {
                double u = i / 11.0, sign = 2 * u - 1;
                double w = (.21 + .12 * Rnd(i * .7)) * wide, h = (.30 + .17 * Rnd(i)) * span;
                double lift = .24 + .43 * sign * sign + .11 * Rnd(i);
                V v = new V(Left + u * wide, Bottom + .27 * span - lift * up * span);
                double mist = up * (.16 + .53 * sign * sign);
                Foam(43, v, w * (sign < 0 ? -1 : 1), h, .18 * sign, .27 * mist);
                Tile2(44, _art.Spray, 2, 2, i % 4, v, w, h, .34 * sign, .25 * mist);
            }
        }

        // Follow the last swords into the cloud.
        private readonly V[] _risingPath = new V[7];
        private readonly double[] _risingRadius = new double[7];

        private void Tumble(int i, double c, P3 target)
        {
            double group = i == 0 ? 1 : .95 * Rnd(i + 2.3);
            double start = Upwards - .15 - .114 * Step(.58, .07, group) + .42 * group + .72 * Step(.54, 1, group);
            double t = (c - start) / (1.06 + .16 * Rnd(i + .86) - .14 * group);
            if (t <= 0 || t >= 1) return;
            double a = i == 0 ? -1.22 : group > .54 ? -.35 - 2.34 * Rnd(i + .29) : Tau * Rnd(i * 3.17);
            double r = i == 0 ? 14 : 16 + 25 * Math.Sqrt(Rnd(i + 1.9));
            double lift = Range(Upwards, 13.84, 14.09, 14.4, c);
            double turn = -1.37 + .56 * Rnd(i + .78);
            V[] path = _risingPath;
            double[] radius = _risingRadius;
            double depth = Far(target);
            P3 middle = _eye;
            int n = 0;
            for (; n < 7; n++)
            {
                double u = t - n * .008;
                if (u <= 0) break;
                double f = u * (.154 + .846 * u * u);
                double z = f * depth;
                if (z < 10) break;
                double away = r * (1 + 2 * u) * (1 - u);
                double angle = a + turn * u - .17 * lift * Math.Sin(Pi * u);
                P3 q = Mix(_eye, target, f) + (_camRight * Math.Cos(angle) + _camUp * Math.Sin(angle)) * away;
                if (n == 0) middle = q;
                path[n] = At(q);
                radius[n] = Math.Min(19, Px(q) * .98 + 1.3) * (1 - n / 7.0);
            }
            if (n == 0) return;
            // The spin slows as the sword recovers its point and follows the wind.
            V velocity = n == 1 ? (At(target) - path[0]).Unit : (path[0] - path[1]).Unit;
            P3 flight = _camRight * velocity.X - _camUp * velocity.Y;
            double damp = Step(.48, .07, t);
            double wobble = (i == 0 ? .14 : .31) * Math.Sin(i * 6 + t * (9 + 9 * Rnd(i + 6))) * damp;
            P3 dir = (flight.Turn(_camAhead, wobble) + (middle - _eye).Unit * (.33 + 1.1 * t + .34 * Math.Sin(3 * i + 9 * t))).Unit;
            double air = Step(32, 184, Far(middle)) * lift;
            double alpha = Step(1, .79, t) * (1 - .46 * air) * Step(13.31, 13.51, c);
            int tint = i == 0 ? Jade : i % 3 == 0 ? Gold : Ice;
            V root = At(middle - dir * (6.8 - 1.2 * damp));
            V back = root - path[0];
            for (int j = 0; j < n; j++) path[j] += back * (1 - .09 * j * lift);
            Ribbon(30, path, n, radius, tint, .90 * alpha);
            Glow(30, path[0], Math.Min(123, 9 + 6 * Px(middle)), i == 0 ? Jade : 0x68ffd3, (.16 + .22 * t) * alpha);
            int layer = 31 + (int)(8 * lift * Step(140, 20, Far(middle)));
            Blade3(layer, middle + dir * (.5 * SwordLength), dir, SwordLength, i + 4 * t, alpha, 1 - .23 * air);
        }
    }
}

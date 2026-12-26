using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        void DrawSky(double t, double e)
        {
            t = Math.Max(0, t);
            double reveal = Step(22.23, 23.87, t);
            if (reveal >= 1) return;

            double climb = Step(6.46, 8.57, t);
            double move = Step(17.12, 18.95, t);
            double pan = (1177.2 + _halfHeight - 540) * (1 - Step(0, .94, move));
            double magic = Range(8.46, 9.46, 17.31, 18.64, t);
            double shade = 1 - .14 * Pulse(4.31, .39, t) - .23 * Pulse(18.4, .43, t);

            // The same sky remains behind the lake throughout the tilt, including portrait headroom.
            if (reveal == 0 && (_halfHeight > 540 || (climb > 0 && move < 1)))
                SkyStorm(t, e, climb, magic, shade);
            if (reveal > 0) SkyRift(t, reveal);
            else if (climb < .942 || move > .04)
            {
                bool returning = move > 0;
                double y = returning ? pan : (975 + _halfHeight - 540) * climb;
                double width = returning ? .88 + .12 * move : 1;
                double opacity = returning ? Step(.04, .44, move) : Step(.942, .63, climb);
                double blend = returning ? 259 * Step(.951, .79, move) : 155 * Step(0, .155, climb);
                double light = returning ? Mix(shade, 1, move) * (1 - magic * .52) : shade;
                SkyLakePlate(y, width, light, opacity, blend);
                if (!returning && climb > 0)
                {
                    double fog = Step(0, .156, climb) * Step(1, .73, climb);
                    for (int j = 0; j < 7; j++)
                    {
                        double z = y + 233 - j * 63;
                        Quad(2, Bank, new V(Left, z), new V(RightEdge, z),
                            new V(RightEdge, z - 63), new V(Left, z - 63), fog * .52 * Step(7, 2, j + .5), .82,
                            .068 + .025 * (t - 7), .12 * j, .93 + .025 * (t - 7), .12 * (j + 1));
                    }
                    Glow(3, new V(960, y + 65), 3360, 0x719acd, fog * .38, 412);
                }
            }
            if (t > 19.474) SkyDawn(t - 19.474, reveal);
        }

        // Extend sky and water separately on portrait displays. Keep the horizon at the reflection plane.
        double SkyV(double y)
        {
            double extra = _halfHeight - 540;
            if (extra > 0)
            {
                if (y < 0) return 0;
                if (y > 842) return 1 - 238.0 / 1080 * Clamp((1080 + extra - y) / (238 + extra));
            }
            if (y < 0) return Math.Min(.18, -y / 5600);
            if (y > 1080) return Math.Max(.76, 1 - (y - 1080) / 5200);
            return y / 1080;
        }

        void SkyStrip(BitmapSource image, double a, double b, double y, double z,
            double scale, double offset, double v0, double v1, double alpha, double light)
        {
            if (alpha <= .001 || z <= Top || y >= Bottom || b <= a) return;
            if (_halfHeight <= 540 && image == Lake && y < 0 && z <= 0)
                Quad(2, Bank, new V(a, y), new V(b, y), new V(b, z), new V(a, z),
                    alpha, .74, Clamp((a - Left) / (RightEdge - Left)), Clamp(-y / (350 - Top)),
                    Clamp((b - Left) / (RightEdge - Left)), Clamp(-z / (350 - Top)));
            if (_halfWidth > 960) scale *= 960 / _halfWidth;
            double lo = 960 - 1920 * offset / scale, hi = lo + 1920 / scale;
            if (a < lo)
            {
                double end = Math.Min(lo, b);
                Quad(1, image, new V(a, y), new V(end, y), new V(end, z), new V(a, z),
                    alpha, light, Math.Min(.21, (lo - a) / 3560), v0, (lo - end) / 3560, v1);
            }
            if (b > hi)
            {
                double start = Math.Max(hi, a);
                Quad(1, image, new V(start, y), new V(b, y), new V(b, z), new V(start, z),
                    alpha, light, 1 - (start - hi) / 3560, v0, Math.Max(.79, 1 - (b - hi) / 3560), v1);
            }
            a = Math.Max(a, lo);
            b = Math.Min(b, hi);
            if (b > a)
                Quad(1, image, new V(a, y), new V(b, y), new V(b, z), new V(a, z),
                    alpha, light, Clamp((a - lo) * scale / 1920), v0, Clamp((b - lo) * scale / 1920), v1);
        }

        void SkyLakePlate(double y, double width, double light, double opacity, double blend)
        {
            if (_halfHeight > 540) blend = Math.Max(126, blend);
            else if (blend < 1 && Top < y)
                SkyStrip(Lake, Left, RightEdge, Top, y, width, .5, SkyV(Top - y), 0, opacity, light);
            if (blend >= 1)
            {
                for (int i = 0; i < 48; i++)
                {
                    double v = blend * i / 48;
                    SkyStrip(Lake, Left, RightEdge, y + v, y + v + blend / 48, width, .5,
                        v / 1080, (v + blend / 48) / 1080, opacity * Step(0, 48, i + .5), light);
                }
            }
            if (_halfHeight > 540)
            {
                SkyStrip(Lake, Left, RightEdge, y + blend, y + 842, width, .5, blend / 1080, SkyV(842), opacity, light);
                SkyStrip(Lake, Left, RightEdge, y + 842, y + _halfHeight + 540, width, .5, SkyV(842), 1, opacity, light);
                return;
            }
            SkyStrip(Lake, Left, RightEdge, y + blend, y + 1080, width, .5, blend / 1080, 1, opacity, light);
            if (Bottom > y + 1080)
                SkyStrip(Lake, Left, RightEdge, y + 1080, Bottom, width, .5, 1, SkyV(Bottom - y), opacity, light);
        }

        void SkyStorm(double t, double e, double climb, double magic, double shade)
        {
            double eyeX = Depth(1, 0, 0), eyeY = _eyeY;
            double overhead = Step(0, .69, eyeY), flash = Clamp(Flash * .7) * magic;
            double storm = Range(7.28, 8.65, 17.44, 18.61, t);
            double dim = 1 - .27 * Step(11.77, 12.25, e) - .37 * Range(5.1, 5.68, 6.55, 7.21, e);
            V axis = Plane(0, 0), across = (Plane(1, 0) - axis).Unit;
            double close = Step(11.5, 6.5, _span);
            double scale = Mix(.835 + .14 * Step(17.31, 18.51, t), .853 - .123 * close, magic);
            double offset = .5 + magic * (eyeX * .046 + (960 - axis.X) / 2180);
            double v0 = Mix(.016 + .658 * (1 - climb), .042 + eyeY * .084, magic);
            double v1 = Mix(.998, 1.014 + eyeY * .044, magic);
            double light = Mix(.93 * shade, .67 * dim, magic);
            double roof = Mix(light, .81 * dim, magic) + flash * .49;
            if (_halfHeight > 540)
            {
                double tilt = climb * Step(18.95, 17.12, t);
                scale = Mix(.88, scale, tilt);
                v0 = Mix(.49, v0 + Step(540, 990, _halfHeight) * .063, tilt);
                roof = Mix(.64 * shade, roof, tilt);
                light = Mix(.64 * shade, light, tilt);
            }
            if (Top < 0)
                SkyStrip(Ceiling, Left, RightEdge, Top, 0, scale, offset, 0, v0, 1, Clamp(roof));
            double width = Math.Max(960, _halfWidth);
            double pressure = Pulse(9.77, .57, t);
            double wind = .24 * e + 1.7 * eyeX;
            // Bend the distant vault down around the opening. Keep the lip mask registered at the centre.
            int cols = storm > 0 ? 32 : 1;
            for (int k = 0; k < cols; k++)
            {
                double x = (Mix(Left, RightEdge, (double)k / cols) - 960) / width;
                double u = (Mix(Left, RightEdge, (k + 1.0) / cols) - 960) / width;
                double bend = SkyVault(x, wind, pressure, across.Y) * storm * (1 - .75 * overhead);
                double next = SkyVault(u, wind, pressure, across.Y) * storm * (1 - .75 * overhead);
                V p = new V(960 + width * x, 0), q = new V(960 + width * u, 0);
                for (int i = 0; i < 17; i++)
                {
                    double a = i * .02, b = i == 16 ? 1 : a + .02;
                    double end = i == 16 && _halfHeight > 540 ? Math.Max(1080, Bottom) : 1080 * b;
                    double f = i == 16 ? 0 : Step(0, .28, b);
                    V r = new V(p.X, end + f * bend), s = new V(q.X, end + f * next);
                    Quad(1, Ceiling, p, q, s, r, 1, Clamp(Mix(roof, light, Step(0, 16, i))),
                        offset + .5 * x * scale, Clamp(Mix(v0, v1, a)), offset + .5 * u * scale, Clamp(Mix(v0, v1, b)));
                    p = r;
                    q = s;
                }
            }
            if (Bottom > 1080 && _halfHeight <= 540)
                SkyStrip(Ceiling, Left, RightEdge, 1080, Bottom, scale, offset, Clamp(v1), .43, 1, light);

            if (t > 6.92 && t < 12.95) SkyLip(t, scale * 960 / width, offset, v0, v1, roof, light);
            if (storm <= 0) return;

            // The far ridge rises into view as the lens tilts down. Nearer shoulders pass in front of its lit edge.
            double lift = 425 * (1 - storm) + 125 * Step(590, 1300, _halfHeight);
            double crest = 612 - 324 * overhead + lift - 128 * eyeY + 78 * close;
            double wake = Step(157, 715, Project(0, 0, 0).Y) * Step(12.64, 10.57, t);
            // Sample the stroke gradient once across the entire ridge so the backlight has no individual spots.
            double haze = storm * (.123 * dim + .364 * flash + .04 * pressure);
            const int band = 7;
            double hu = (band - .5) / Shades, hv = (2 * Hue(0x409ab7) + 1.5) / (2 * Hues.Length);
            double dv = .2325 / Hues.Length;
            for (int j = 0; j < 3; j++)
            {
                double flow = j == 0 ? .50 + .005 * e + .11 * eyeX :
                    j == 1 ? .52 - .007 * e - .16 * eyeX : .45 + .013 * e + .225 * eyeX;
                double span = (j == 0 ? .75 : j == 1 ? -.60 : .48) * (1 - .26 * close);
                flow = Math.Max(.5 * Math.Abs(span), Math.Min(1 - .5 * Math.Abs(span), flow));
                double depth = j == 0 ? 507 : j == 1 ? 709 : 947;
                double opacity = storm * (j == 0 ? .62 : j == 1 ? .84 : .99);
                int layer = j == 0 ? 1 : 2;
                double sun = j == 0 ? .83 : j == 1 ? .65 : .36;
                V last = new V(), drop = new V(0, depth * .39);
                double lean = .18 * Math.Sin(wind + 2 * j) - .15 * eyeX;
                double lit = dim * sun + flash * (.62 - j * .26);
                for (int i = 0; i <= 40; i++)
                {
                    double u = i / 40.0, x = 2 * u - 1;
                    double a = flow + span * (u - .5);
                    double d = x - lean, rise = d * d / (1 + .47 * d * d);
                    double y = crest + 173 * j - (224 + 108 * j) * rise;
                    y += (32 + 7 * j) * Math.Sin(14 * a + 4 * j + .19 * e) + 20 * Math.Cos(29 * a - .15 * e);
                    y += (84 * pressure - 89 * wake) * rise - 30 * j * overhead + x * 886 * across.Y;
                    y += 48 * Math.Sin(6 * x + wind - 3.8 * j) * (j - 1);
                    y += (42 * wake - 32 * pressure) * Pulse(0, .43, x);
                    V p = new V(960 + x * width, y);
                    if (i > 0)
                    {
                        double b = a - span / 40;
                        if (j == 0)
                        {
                            V top = new V(0, -137), foot = new V(0, 321);
                            double glow = .65 + .27 * Math.Cos(10 * a + wind) + .08 * Math.Sin(19 * a - wind);
                            Quad(2, _art.Light, last + top, p + top, p + foot, last + foot,
                                haze * 100 / (band * band), glow, hu - .005, hv - dv, hu + .005, hv + dv);
                        }
                        Quad(layer, Bank, last, p, p + drop, last + drop, opacity, lit, b, 0, a, .39);
                        Quad(layer, Bank, last + drop, p + drop, new V(p.X, Math.Max(Bottom + 1, p.Y + depth)),
                            new V(last.X, Math.Max(Bottom + 1, last.Y + depth)),
                            opacity, lit, b, .39, a, 1);
                    }
                    last = p;
                }
            }
            if (magic <= 0) return;
            double charge = Range(.6, 3, 12.1, 13.9, e);
            Glow(3, axis, 237, 0x4dffce, magic * charge * .19, 1030, Math.Atan2(across.Y, across.X));
            Glow(3, Project(0, 0, 0), 550, 0xffb24e, magic * overhead * .25, 429);
            Glow(3, Plane(-.25, 4.31), 445, 0x6affea, magic * .19, 704);
            for (int i = 0; i < 17; i++)
            {
                double x = (i - 8) * 15 + 7 * Math.Sin(e * .48 + i);
                Glow(3, Plane((x - 18) / 98, 2.57), 8 + Rnd(i + 21) * 31, 0x76fff3,
                    magic * (.035 + .098 * Rnd(i)) * (1 + flash), 595, across.Y - x / 417);
            }
            if (flash < .002) return;
            for (int i = 0; i < 9; i++)
            {
                double x = 90 + i * 219 + Math.Sin(i + e * 6) * 83;
                double f = flash * (.35 + .65 * Pulse(0, .83, Math.Sin(i + e * 12)));
                Glow(3, new V(x, 87 + Math.Abs(x - 960) * .26), 388, 0x9eaaff, f * .48, 209);
            }
        }

        static double SkyVault(double x, double wind, double pressure, double roll)
        {
            double side = Step(.24, 1.15, Math.Abs(x));
            return side * (255 + 106 * Math.Sin(3 * x + wind) + 26 * Math.Sin(9 * x - wind) + 61 * pressure + 715 * x * roll);
        }

        static double SkyNoise(double x, double y)
        {
            double i = Math.Floor(x) + 137 * Math.Floor(y);
            double u = Step(0, 1, Frac(x)), v = Step(0, 1, Frac(y));
            return Mix(Mix(Rnd(i), Rnd(i + 1), u), Mix(Rnd(i + 137), Rnd(i + 138), u), v);
        }

        static double SkyWind(double x, double y)
        {
            double f = 0, w = .52;
            for (int i = 0; i < 5; i++)
            {
                f += w * SkyNoise(x, y);
                double a = x * 1.61 + y * 1.28 + 9;
                y = y * 1.61 - x * 1.28 - 6;
                x = a;
                w *= .48;
            }
            return f;
        }

        readonly V[] skyLipPoints = new V[65];

        void SkyLip(double t, double scale, double offset, double v0, double v1, double roof, double light)
        {
            double cut = Range(6.92, 8.06, 12.08, 12.95, t);
            double mask = cut * Range(8.55, 9, 11.98, 12.94, t);
            double wake = Pulse(8.28, .62, t);
            double tip = Project(0, 0, 0).Y, guard = Project(0, 7.23, 0).Y;
            double load = Step(8.72, 9.73, t) * Step(322, 169, tip);
            double pierce = Step(163, 334, tip), roll = Step(151, 630, tip);
            double shoulder = Pulse(140, 87, guard);
            double drift = .018 * Math.Sin(.31 * t);
            for (int i = -32; i <= 32; i++)
            {
                double x = i * 18, u = x / 319 - .19 * t;
                double m = SkyWind(u, -.085 * t), n = SkyWind(1.72 * u + .3 * t, -.406 * t);
                double f = Math.Abs(x), w = Pulse(0, 182, x);

                // Follow the projected tip. The centre sags first, then rolls up behind the moving crest.
                double front = 55 + roll * (317 + 54 * Math.Sign(x));
                double crest = pierce * Pulse(front, 122, f) * (1 - roll);
                double push = (.77 * pierce - .32 * roll + .28 * shoulder) * Pulse(0, 229, x);
                double y = 154 + (m - .46) * 85 + 16 * Math.Sin(.013 * x + t * 1.57) + 57 * (n - .54);
                y += (89 * load - 35 * pierce) * w + (20 + 44 * n) * crest + shoulder * (22 * Pulse(98, 63, f) - 9 * w);
                V p = new V(960 + x * (1 + push), y);
                skyLipPoints[i + 32] = p;

                double glint = cut * (.31 * load * w + .26 * crest + .15 * shoulder * Pulse(86, 82, f));
                double rim = y + 10 + (n - .5) * 49;
                Glow(98, new V(p.X, rim), 114, 0x409ab7, cut * .058 * Pulse(0, 338, x) * m, 81);
                Glow(98, new V(p.X, rim), 108, 0x94fff1, glint * (.13 + 1.4 * n * n), 34 + 64 * m);
            }

            // The displaced mesh stretches most at the blade. Sample the mask more finely there.
            // Merge equal-opacity spans so each opacity needs only one batch.
            if (mask > .01)
            {
                for (int j = Top < 0 ? -1 : 0; j < 48; j++)
                {
                    double y = j < 0 ? Top : j * 7.2, z = (j + 1) * 7.2;
                    double a = skyLipPoints[14].X;
                    int band = 0;
                    for (int k = 14 * 3; k <= 50 * 3; )
                    {
                        int i = k / 3;
                        V p = skyLipPoints[i], q = skyLipPoints[i + 1];
                        int stride = i >= 25 && i < 39 ? 1 : 3;
                        double u = (k % 3) / 3.0;
                        double x = Mix(p.X, q.X, u);
                        double edge = Mix(p.Y, q.Y, u + stride / 6.0);
                        double veil = Step(324, 128, Math.Abs((p.X + q.X) * .5 - 960));
                        double alpha = veil * Step(edge + 55, edge - 37, .5 * (y + z));
                        int next = i == 50 ? 0 : (int)(alpha * 12 + .5);
                        k += stride;
                        if (next == band) continue;
                        if (band > 0)
                            Quad(69 + band, Ceiling, new V(a, y), new V(x, y), new V(x, z), new V(a, z),
                                mask * band / 12, Mix(roof, light, Step(0, 16, j / 3)),
                                offset + (a - 960) * scale / 1920, j < 0 ? 0 : Mix(v0, v1, y / 1080),
                                offset + (x - 960) * scale / 1920, Mix(v0, v1, z / 1080));
                        a = x;
                        band = next;
                    }
                }
            }
            // The cloud texture travels with the displaced mesh, keeping detail at both shoulders.
            for (int j = 0; j < 10; j++)
            {
                double y = -115 + j * 12, z = j == 9 ? 91 : y + 12;
                for (int i = 0; i < 64; i++)
                {
                    V p = skyLipPoints[i], q = skyLipPoints[i + 1];
                    double b = .495 + drift + .87 * (i - 31) * 18 / 1920;
                    double veil = Step(576, 230, Math.Abs((p.X + q.X) * .5 - 960));
                    int band = (int)(16 * veil * Step(0, 9, j + .5) + .5);
                    Quad(81 + band, Bank, p + new V(0, y), q + new V(0, y), q + new V(0, z), p + new V(0, z),
                        cut * band * .028, .90,
                        b - .87 * 18 / 1920, (91 - y) / 357, b, (91 - z) / 357);
                }
            }
            Glow(98, new V(960, 125), 941, 0x409ab7, cut * (.07 + .32 * wake), 151);
            Glow(98, new V(960, 168), 490, Jade, cut * wake * .64, 386);
            Glow(98, new V(960, 149), 192, 0x94fff1, Pulse(8.61, .32, t) * .64, 317);
            Glow(98, new V(960, skyLipPoints[32].Y), 212, Jade, load * .36, 183);
            Glow(47, new V(960, 192), 372, Jade, cut * (.19 * pierce + .18 * shoulder), 220);
        }

        // The two banks move independently. Preserve the screen-space sampling of the lake behind them.
        void SkyRift(double t, double reveal)
        {
            double reach = Math.Max(960 - Left, RightEdge - 960);
            double extra = Math.Max(0, reach - 960) * Step(.12, .86, reveal);
            double fire = Range(0, .15, .62, 1, reveal);
            int rows = (int)Math.Ceiling((Bottom - Top) / 10);
            if (skyGaps == null || skyGaps.Length <= rows) skyGaps = new V[rows + 1];
            double h = (Bottom - Top) / rows;
            for (int i = 0; i <= rows; i++)
            {
                double y = Top + h * i, v = y / 1080;
                double drift = SkyWind(2 + .18 * t, 7 * v + .33 * t);
                double plume = SkyWind(7 - .26 * t, 16 * v + .17 * t);
                double gap = 1920 * (reveal * 1.01 - .14 + .098 * (1 - Clamp(v))
                    + .101 * (drift - .52) + .029 * (plume - .42)) + extra;
                double x = 960 + 13.44 * Math.Sin(v * 12 + .7 * t) * (.81 - reveal);
                skyGaps[i] = new V(x, gap);
                if (gap <= -110 || gap > reach + 274) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    V p = new V(x + gap * side, y);
                    double hot = fire * (.53 + drift) * Step(-110, -4, gap);
                    Glow(8, p, 248, 0xffbc70, hot * .12, h * 4.8);
                    Glow(8, p, 49, 0xffdf94, hot * .28, h * 4.1);
                    if (i > 0)
                    {
                        V prev = skyGaps[i - 1];
                        Line(8, new V(prev.X + prev.Y * side, y - h), p, 4.3, 0xffedc4, hot * .92);
                    }
                }
            }
            // Adjacent rows share both ends of the torn edge. The intact lake stays in plate space.
            for (int band = 0; band <= 14; band++)
            {
                double alpha = Step(0, 14, band + .5);
                for (int i = 0; i < rows; i++)
                {
                    double y = Top + h * i, z = y + h;
                    double lake = _halfHeight > 540 ? Step(0, 126, (y + z) * .5) : 1;
                    double v0 = RiftSkyV(y), v1 = RiftSkyV(z);
                    V p = skyGaps[i], q = skyGaps[i + 1];
                    double d = -110 + band * 10;
                    double a = Math.Max(0, p.Y + d), b = Math.Max(0, q.Y + d);
                    double c = Math.Max(0, p.Y + d + 10), e = Math.Max(0, q.Y + d + 10);
                    if (band < 14 && c + e <= 0) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double x0 = p.X + side * a, x1 = q.X + side * b;
                        double x2 = p.X + side * c, x3 = q.X + side * e;
                        if (band == 14)
                        {
                            x2 = x3 = side < 0 ? Math.Min(x0, x1) - 6 : Math.Max(x0, x1) + 6;
                            double start = side < 0 ? Left : x2, end = side < 0 ? x2 : RightEdge;
                            if (lake < 1) SkyStrip(Ceiling, start, end, y, z, .88, .5, v0, v1, 1, .64);
                            SkyStrip(Lake, start, end, y, z, 1, .5, SkyV(y), SkyV(z), lake, 1);
                        }
                        if (side < 0 && Math.Max(x0, x1) < Left || side > 0 && Math.Min(x0, x1) > RightEdge) continue;
                        double l = side < 0 ? x2 : x0, r = side < 0 ? x0 : x2;
                        double m = side < 0 ? x3 : x1, n = side < 0 ? x1 : x3;
                        double u = SkyRiftU((l + m) / 2), w = SkyRiftU((r + n) / 2);
                        if (lake < 1) Quad(1, Ceiling, new V(l, y), new V(r, y), new V(n, z), new V(m, z),
                            alpha, .64, .06 + .88 * u, v0, .06 + .88 * w, v1);
                        if (lake > 0) Quad(1, Lake, new V(l, y), new V(r, y), new V(n, z), new V(m, z),
                            alpha * lake, 1, u, SkyV(y), w, SkyV(z));
                    }
                }
            }
        }

        double RiftSkyV(double y)
        {
            return y < 0 ? .49 * (1 - y / Top) : .49 + .508 * y / 1080;
        }

        double SkyRiftU(double x)
        {
            if (_halfWidth > 960) return Clamp(.5 + (x - 960) / (2 * _halfWidth));
            if (x < 0) return Math.Min(.21, -x / 3560);
            if (x > 1920) return Math.Max(.79, 1 - (x - 1920) / 3560);
            return x / 1920;
        }

        V[] skyGaps;

        static double SkyBankEdge(int side, double y, double age, double breath)
        {
            double v = y / 1080;
            double wind = SkyWind(4 + side * (1.4 - breath), 6 * v + age * .073);
            double bend = side < 0 ? Step(.025, .21, v) * .049 : 0;
            return Math.Max(2, 1920 * breath * (.218 - .235 * v + .061 * (wind - .5) - bend));
        }

        readonly double[] dawnEdge = new double[2 * (32 + 36 + 1)], dawnWidth = new double[2 * (32 + 36 + 1)];

        void SkyDawn(double age, double reveal)
        {
            double part = Step(0, .49, age), after = Step(.55, 3.95, age);
            double breath = .60 * part + .40 * (1 - Math.Exp(-1.13 * age));
            double rise = Step(.07, .66, age), flash = Pulse(.46, .36, age);
            double sunY = 1080 * (.144 - .053 * after);
            double open = Step(0, .21, age) * Step(.18, .06, reveal);
            double sky = Step(.17, .04, reveal), day = Step(.18, 1.03, age) * Step(.21, .10, reveal);
            V sun = new V(960, sunY);

            if (open > .001)
            {
                // Use fixed UVs through the whole opening. Moving the UV origin at each row tears the cloud detail.
                int first = Top < 0 ? Math.Max(-32, (int)Math.Floor(Top / 13)) : 0;
                int rows = 36 - first;
                for (int side = -1; side <= 1; side += 2)
                {
                    int start = side < 0 ? 0 : rows + 1;
                    for (int i = 0; i <= rows; i++)
                    {
                        double z = 13 * (first + i), edge = SkyBankEdge(side, Math.Abs(z), age, breath);
                        dawnEdge[start + i] = edge;
                        if (i == 0) continue;
                        double warm = open * Range(-32, -17, 24, 36, first + i - .5)
                            * (.22 + .78 * Step(0, 224, z)) * (.83 + .3 * flash);
                        V lip = new V(960 + side * (edge + 9 * Math.Sin(first + i - 1 + side * age)), z);
                        Glow(6, lip, 168, Pale, warm * .09, 78);
                        Glow(6, lip, 36, White, warm * (.152 + .136 * Rnd(first + i - 1 + side)), 54);
                    }
                }

                // Share one draw call for each opacity on both sides. The contours taper into the valley mist.
                const int bands = 22;
                double scale = (1.43 - .36 * breath) / 1920;
                for (int band = 0; band < bands; band++)
                {
                    double u = (band + 1.0) / bands, alpha = open * Step(1, 0, u - .5 / bands);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int start = side < 0 ? 0 : rows + 1;
                        for (int i = 0; i < rows; i++)
                        {
                            int k = start + i;
                            double y = 13 * (first + i), z = y + 13;
                            double mid = .5 * (dawnEdge[k] + dawnEdge[k + 1]);
                            double w = (mid + (300 * u - 166) * breath)
                                * Step(222 + 250 * u, 80 + 112 * u, Math.Abs(y + 6.5));
                            double a = band == 0 ? 0 : dawnWidth[k], b = Math.Max(0, w);
                            dawnWidth[k] = b;
                            if (b <= a) continue;
                            double l = 960 + side * a, r = 960 + side * b;
                            double v = .015 + Math.Abs(y) * .56 / 1080 + .029 * after;
                            Quad(3, Ceiling, new V(l, y), new V(r, y), new V(r, z), new V(l, z),
                                alpha, .735, .5 + side * a * scale, v,
                                .5 + side * b * scale, v + (y < 0 ? -13 : 13) * .56 / 1080);
                        }
                    }
                }

                // The transparent cloud fringe faces the sun. Fade the shadow before it reaches the mountains.
                double shift = .042 * breath + .009 * age;
                for (int band = 0; band < 8; band++)
                {
                    double a = band / 8.0, b = (band + 1) / 8.0;
                    double alpha = open * .51 * Step(1, .18, (a + b) * .5);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int start = side < 0 ? 0 : rows + 1;
                        double offset = shift + (side < 0 ? .123 : .925), slope = (side < 0 ? 1.42 : -1.26) / 1080;
                        double fade = Range(-32, -14, 15, 36, first);
                        for (int i = 0; i < rows; i++)
                        {
                            int k = start + i;
                            double y = 13 * (first + i), z = y + 13;
                            double next = Range(-32, -14, 15, 36, first + i + 1);
                            V p = new V(960 + side * (dawnEdge[k] - 52 * breath), y);
                            V q = new V(960 + side * (dawnEdge[k + 1] - 52 * breath), z);
                            V x = new V(side * 256 * breath * fade, 0), w = new V(side * 256 * breath * next, 0);
                            double span = .85 * (fade + next) * .5;
                            Quad(4, Bank, p + x * a, q + w * a, q + w * b, p + x * b, alpha, 1,
                                Clamp(offset + slope * Math.Abs(y)), span * a, Clamp(offset + slope * Math.Abs(z)), span * b);
                            fade = next;
                        }
                    }
                }
            }
            if (sky > 0)
            {
                double cut = Step(0, .095, age) * Step(.56, .015, age);
                Glow(6, new V(960, 220), 14 + 230 * part, Pale, cut * 2.1, 816);
                Glow(6, new V(960, 356), 1014, 0xffce66, sky * open * (.546 + flash * .16), 454);
                Glow(6, sun, 752, White, sky * rise * (.41 + .17 * flash), 543);
                Glow(6, sun, 412, White, sky * rise * .25);
                Glow(6, sun, 144, White, sky * rise * .16);
                for (int i = 0; i < 41; i++)
                {
                    double u = (Rnd(i * 7) - .5) * 1.21;
                    double x = 1.778 * u, length = 315 + 188 * Rnd(31 + i);
                    double ray = .33 + .67 * SkyNoise(21 * u + breath, 1.72 + .14 * age);
                    V p = sun + new V(x, 1) * (length * .55);
                    Glow(6, p, 18 + 62 * Rnd(i + 178), Pale, rise * sky * ray * (.126 - .036 * after),
                        length * 1.08 * Math.Sqrt(1 + x * x), -Math.Atan(x));
                }
            }
            if (day > 0)
            {
                for (int side = -1; side <= 1; side += 2)
                    Glow(6, new V(960 + side * 164, 428), 550, 0xffce66, day * .171, 532);
                Glow(6, new V(957, 580), 1590, Pale, day * .234, 376);
                Glow(6, new V(960, 664), 1460, Pale, day * .15, 152);
                for (int i = 0; i < 14; i++)
                    Glow(6, new V(487 + 76 * i, 598 + 42 * Math.Sin(i * 4 + age * .32)),
                        287, 0xffce66, day * .067, 103);
            }
            SkyGlitter(age, Step(.22, .13, reveal) * (1.09 - .24 * after));
        }

        void SkyGlitter(double age, double power)
        {
            if (power <= 0) return;
            double lake = power * Step(.13, .92, age);
            Glow(7, new V(960, 723), 968, 0xffce66, lake * .16, 128);
            Glow(7, new V(960, 819), 683, 0xffce66, lake * .23, 487);
            Glow(7, new V(960, 748), 250, 0xffce66, lake * .29, 314);
            for (int i = 0; i < 1700; i++)
            {
                double depth = Rnd(371 + i);
                double z = .351 * depth * (.57 + .43 * depth);
                double spread = .066 + .195 * z;
                double x = (Rnd(i + 223) - .5) * spread * (i % 6 == 0 ? 5.7 : 2.51);
                double s = 1 + 5.5 * z, u = 132 * x / s, v = 185 * Math.Log(s);
                double swell = SkyNoise(.31 * u + .27 * age, .22 * v - .65 * age);
                double n = SkyNoise(u - .37 * age, v + 2.3 * swell - .93 * age);
                double grain = SkyNoise(2.1 * u + .46 * age, 1.57 * v + 3.5 * n + 1.23 * age);
                double ripple = .52 * n + .29 * grain + .19 * swell;
                double bright = Step(.46, .76, ripple) * Pulse(0, spread, x) + .22 * Pulse(0, .027 + .126 * z, x);
                double k = power * Step(.13, .92, age - .62 * z) * (bright + .28 * Step(.68, .83, ripple));
                if (k < .008) continue;
                double dx = (.016 + .063 * z) * (swell - .5) + .017 * (n - .5);
                V p = new V(960 + 1920 * (x + dx), 710 + z * 1080 + (n - .5) * 3 * s);
                Glow(7, p, s * (8 + 18 * grain), 0xffce66, k * .55, 2.88 * s);
                Glow(7, p, (4 + 12 * n) * s, Pale, k * .79, 1.64 * s);
            }
        }
    }
}

using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        // The light in the sword cut becomes the sun. Only the later fissure uncovers the desktop.
        private void Dawn(double age)
        {
            double t = age - Home + 19.18;
            double reveal = Step(22.23, 23.87, t);
            if (reveal >= 1) return;
            if (reveal > 0) SkyRift(t, reveal);
            else
            {
                if (_halfHeight > 540)
                    SkyStrip(_art.DawnSky, Left, RightEdge, Top, 126, .88, .5, 0, RiftSkyV(126), 1, .64);
                SkyLakePlate(0, 1, 1, 1, 0);
                // The swell subsides before the sky opens back onto the desktop.
                double lakeTime = age - Home;
                double tide = Range(.16, .92, 2.77, 3.05, lakeTime);
                if (tide > 0 && _halfHeight <= 540)
                {
                    const int cols = 54, rows = 108;
                    int g = Grid(2, _art.Lake, cols, rows, tide);
                    for (int j = 0; j < rows; j++)
                    for (int i = 0; i < cols; i++)
                    {
                        double x = Mix(Left, RightEdge, i / (cols - 1.0));
                        double y = j < 40 ? 705 * j / 40 : Mix(705, 1080, (j - 40.0) / (rows - 41));
                        double wave = .006 * x + .135 * y - 3.72 * lakeTime;
                        double swell = Range(705, 850, 1065, 1080, y);
                        double u = x + swell * (5 * Math.Sin(wave) + 2 * Math.Cos(.017 * x - .23 * y + 5 * lakeTime));
                        double v = y + swell * (1.66 * Math.Cos(wave) + 1.15 * Math.Sin(.27 * y + x * .009 - 4 * lakeTime));
                        double cloud = Step(590, 158, y) * Step(480, 690, x);
                        u += cloud * 63 * Math.Sin(.87 * lakeTime + .002 * y);
                        v += cloud * 12 * Math.Sin(.007 * x - 1.64 * lakeTime) * Step(0, 136, y);
                        double shadow = .5 + .5 * Math.Sin(.008 * x + .004 * y - 3.56 * lakeTime);
                        double light = 1 - .19 * shadow * Step(780, 540, y) - .105 * swell * (.5 + .5 * Math.Sin(wave));
                        Node(g++, new V(x, y), SkyRiftU(u), v / 1080, light);
                    }
                }
            }
            double wash = age - Pierce - Rip;
            if (wash > .09 && wash < 1.52) Backwash(wash);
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
            if (_halfHeight <= 540 && image == _art.Lake && y < 0 && z <= 0)
                Quad(2, _art.HighBank, new V(a, y), new V(b, y), new V(b, z), new V(a, z),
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
                SkyStrip(_art.Lake, Left, RightEdge, Top, y, width, .5, SkyV(Top - y), 0, opacity, light);
            if (blend >= 1)
            {
                for (int i = 0; i < 48; i++)
                {
                    double v = blend * i / 48;
                    SkyStrip(_art.Lake, Left, RightEdge, y + v, y + v + blend / 48, width, .5,
                        v / 1080, (v + blend / 48) / 1080, opacity * Step(0, 48, i + .5), light);
                }
            }
            if (_halfHeight > 540)
            {
                SkyStrip(_art.Lake, Left, RightEdge, y + blend, y + 842, width, .5, blend / 1080, SkyV(842), opacity, light);
                SkyStrip(_art.Lake, Left, RightEdge, y + 842, Math.Max(y + _halfHeight + 540, Bottom + 2), width, .5, SkyV(842), 1, opacity, light);
                return;
            }
            SkyStrip(_art.Lake, Left, RightEdge, y + blend, y + 1080, width, .5, blend / 1080, 1, opacity, light);
            if (Bottom > y + 1080)
                SkyStrip(_art.Lake, Left, RightEdge, y + 1080, Bottom, width, .5, 1, SkyV(Bottom - y), opacity, light);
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
                            if (lake < 1) SkyStrip(_art.DawnSky, start, end, y, z, .88, .5, v0, v1, 1, .64);
                            SkyStrip(_art.Lake, start, end, y, z, 1, .5, SkyV(y), SkyV(z), lake, 1);
                        }
                        if (side < 0 && Math.Max(x0, x1) < Left || side > 0 && Math.Min(x0, x1) > RightEdge) continue;
                        double l = side < 0 ? x2 : x0, r = side < 0 ? x0 : x2;
                        double m = side < 0 ? x3 : x1, n = side < 0 ? x1 : x3;
                        double u = SkyRiftU((l + m) / 2), w = SkyRiftU((r + n) / 2);
                        if (lake < 1) Quad(1, _art.DawnSky, new V(l, y), new V(r, y), new V(n, z), new V(m, z),
                            alpha, .64, .06 + .88 * u, v0, .06 + .88 * w, v1);
                        if (lake > 0) Quad(1, _art.Lake, new V(l, y), new V(r, y), new V(n, z), new V(m, z),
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
            double wind = SkyWind(4 + side * (1.4 - breath), 4.3 * v + age * .25);
            double bend = side < 0 ? Step(.025, .21, v) * .049 : 0;
            return Math.Max(2, 1920 * breath * (.218 - .235 * v + .046 * (wind - .5) + .012 * Math.Sin(age * 1.5 + side * 2) - bend));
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
                        Glow(6, lip, 98, Pale, warm * .052, 76);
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
                            Quad(3, _art.DawnSky, new V(l, y), new V(r, y), new V(r, z), new V(l, z),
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
                            Quad(4, _art.HighBank, p + x * a, q + w * a, q + w * b, p + x * b, alpha, 1,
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
                    double x = 1.778 * u + .09 * Math.Sin(age * 1.34 + 4 * u), length = 315 + 188 * Rnd(31 + i);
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
            double wings = Range(.74, 1.14, 2.46, 3.01, age);
            for (int i = 0; i < 7 && wings > .01; i++)
            {
                double size = 5 + 6 * Rnd(i + 5);
                V body = new V(476 + age * 179 + 37 * i, 583 - 54 * age + 47 * Rnd(i + .7) + Math.Abs(i - 3) * 8);
                double flap = Math.Sin(age * (8 + Rnd(i) * 4) + i * 2.3);
                for (int side = -1; side <= 1; side += 2)
                {
                    V shoulder = body + new V(.47 * side, -.18 - .36 * flap) * size;
                    V tip = body + new V(side, -.71 * flap) * size;
                    Quad(7, _art.Relief, body, shoulder, tip, shoulder + new V(0, .23 * size), .62 * wings, .14);
                }
            }
            SkyGlitter(age, Step(.22, .13, reveal) * (1.09 - .24 * after));
        }

        // Broken reflections carry the vertical cut into the first light on the lake.
        private void Backwash(double t)
        {
            double light = Range(.09, .36, .62, 1.26, t);
            for (int i = 0; i < 94; i++)
            {
                double z = Rnd(i + .37), scale = .44 + z;
                double x = (Rnd(i + 17.3) - .5) * (36 + 184 * t) * scale;
                V p = new V(960 + x + 8 * Math.Sin(9 * t + i), 713 + 369 * z * z + 2 * Math.Sin(7 * t + i));
                double k = light * (.57 + .42 * Math.Sin(i * 4.6 + 11 * t)) * Pulse(0, 76 * scale, x);
                Glow(7, p, scale * (18 + 52 * Rnd(i + .81)), Gold, k * .72, 4.7 * scale);
                Glow(7, p, scale * 28, Pale, k, 2.1 * scale);
            }
            for (int j = 0; j < 3; j++)
            {
                double s = t - .09 - .108 * j;
                if (s <= 0 || s >= 1.21) continue;
                double r = 62 + 902 * s / (1 + .46 * s);
                double fade = Range(0, .23, .48, 1.21, s);
                for (int i = 0; i < 116; i++)
                {
                    double id = i + 134 * j;
                    V d = D(Tau * (i + .73 * Rnd(id)) / 116);
                    double crest = r + 21 * (Rnd(id + .6) - .5) + 7 * Math.Sin(14 * d.X + 6 * t);
                    V p = new V(960 + crest * d.X, 861 + .195 * crest * d.Y);
                    double k = fade * (.21 + .74 * Rnd(id + .3)) * (.67 + .3 * Math.Sin(id + t * 9));
                    Glow(7, p, 18 + 59 * Rnd(id + .7), Math.Abs(d.X) < .41 ? Pale : White, k, 2.3 + 2.1 * Rnd(id + .4));
                }
            }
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

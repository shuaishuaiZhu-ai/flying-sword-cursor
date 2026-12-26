using System;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        private const double LakeQuake = 4.52;
        private const int LakeSea = 0x299CAD, LakeFoam = 0xCDFFFA, LakeAqua = 0x3DD6FF;

        private struct LakeP
        {
            public double X, Y, Z;
            public LakeP(double x, double y, double z) { X = x; Y = y; Z = z; }
            public static LakeP operator +(LakeP a, LakeP b) { return new LakeP(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
            public static LakeP operator -(LakeP a, LakeP b) { return new LakeP(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
            public static LakeP operator *(LakeP a, double k) { return new LakeP(a.X * k, a.Y * k, a.Z * k); }
            public double Dot(LakeP b) { return X * b.X + Y * b.Y + Z * b.Z; }
            public LakeP Cross(LakeP b) { return new LakeP(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
            public LakeP Unit { get { return this * (1 / Math.Max(.00001, Math.Sqrt(Dot(this)))); } }
            public double Scale { get { return 3550 / (3550 - Z); } }
            public V View { get { return new V(960 + (X - 960) * Scale, 540 + (Y - 540) * Scale); } }
            public LakeP Lift(double z) { return new LakeP(X, Y, Z + z); }
        }

        private struct LakeArm
        {
            public LakeP Center, U, W, N;
            public double R, Width, H, Start, Mark, Spin, Hit, Split;
            public bool Yin, Late;
            public int Color { get { return Yin ? LakeAqua : Amber; } }
            public int Sign { get { return Yin ? 1 : -1; } }
            public LakeP Radial(double a) { return U * Math.Cos(a) + W * Math.Sin(a); }
            public LakeP At(double a, double r = .5, double h = 1)
            {
                return Center + Radial(a) * (R - Width * r) + N * (H * h);
            }
        }

        private static LakeArm LakePose(double t, bool yin)
        {
            LakeArm b = new LakeArm();
            b.Yin = yin;
            b.Late = t > 8.62;
            b.Hit = yin ? 2.97 : 2.58;
            b.Split = yin ? 18.891 : 19.051;
            double q = Step(.50, 2.16, t), back = Step(4.55, 6.6, t), sky = Step(6.46, 8.57, t);
            double advance = Step(17.18, 18.58, t);
            double scale = b.Late ? .73 + .403 * advance + .05 * Step(18.8, 19.36, t)
                : .952 - .065 * Step(.075, 1.76, t) + .118 * Step(.12, 3.72, t) - .22 * back;
            double x = b.Late ? 960 : 972 + 313 * Step(.035, 1.78, t) + 29 * Step(0, 4.42, t) + 130 * back;
            double y = b.Late ? 1595 - 789 * advance
                : 417 - 29 * Step(.035, 1.78, t) - 11 * Step(.12, 2, t) - 74 * back + 1079 * sky;
            x += 34 * Pulse(4.32, .39, t) - 16 * Pulse(4.6, .12, t);
            double hit = t - b.Hit;
            double recoil = hit > 0 && hit < 1 ? Math.Sin(hit * (yin ? 26 : 14)) * Math.Exp(-(yin ? 6.3 : 4.8) * hit) : 0;
            x += (yin ? 32 : 68) * recoil;
            y += (yin ? -16 : 9) * recoil;
            b.Center = new LakeP(x, y - 7 * Math.Sin(t * .91) + (yin ? 528 * (1 - q) : 0), -20 - 93 * back - 60 * sky);
            b.R = (yin ? 446 : 319) * scale;
            b.Width = (yin ? 62 : 107) * scale;
            b.H = (yin ? 20 : 26) * scale;
            double angle = yin ? -.21 - q * .231 - .118 * Math.Sin(t * .71 + 1.87) + .51 * Step(4.44, 6.24, t)
                : .061 * Math.Cos(t * .91) + .09;
            angle += b.Sign * (yin ? .16 : .083) * recoil;
            if (b.Late) angle = -b.Sign * (.42 - .29 * advance + .026 * Math.Sin(t * 4));
            V d = D(angle);
            double k = b.Late ? (yin ? .427 : .255) : yin ? .14 + .24 * q + .075 * Math.Sin(t * 1.16)
                : .92 + .069 * Math.Cos(t * .78);
            k += (yin ? .069 : -.081) * recoil;
            double z = Math.Sqrt(1 - k * k);
            bool lean = yin || b.Late;
            b.U = lean ? new LakeP(d.X, d.Y, 0) : new LakeP(d.X * k, d.Y * k, z);
            b.W = lean ? new LakeP(-d.Y * k, d.X * k, z) : new LakeP(-d.Y, d.X, 0);
            b.N = b.U.Cross(b.W);
            b.Start = Pi + (yin ? -.29 : .14);
            b.Mark = b.Start + b.Sign * 1.7 * Tau * Step(LakeQuake, 18.84, t);
            if (b.Late)
            {
                // Align the actual bevel under the blade after perspective projection.
                double a = -.5 * Pi;
                for (int i = 0; i < 4; i++)
                {
                    double dx = b.At(a, .52, 1.11).X - x;
                    a -= dx * .01 / (b.At(a + .01, .52, 1.11).X - x - dx);
                }
                b.Mark = -.5 * Pi - b.Sign * 2.97 * (1 - Step(17.31, 18.742, t))
                    + (a + .5 * Pi) * Step(17.28, 18.78, t);
            }
            // Keep the wound on the same engraved panel through the return shot.
            double spin = Math.Min(t, b.Hit);
            b.Spin = b.Mark - b.Start + b.Sign * (.49 * spin - .73 * Step(1.9, 4.55, spin));
            return b;
        }

        private static int LakeDepth(double z, bool late)
        {
            if (late && z >= -52) return z < 120 ? 60 : z < 290 ? 62 : 64;
            return 14 + 2 * (int)(5.999 * Clamp((z + 505) / (late ? 453 : 960)));
        }

        private static V LakeMirror(V p, double t)
        {
            double h = (741 - p.Y) / .888;
            double wave = Math.Sin(.31 * h + t * 5 + .019 * p.X);
            return new V(p.X + (7 + .052 * h) * wave,
                738 + Math.Max(0, h + (4 + .034 * h) * Math.Sin(h * .52 + t * 2 + .027 * p.X + wave)));
        }

        // The two ends of a broken sector share a single rigid transform.
        private struct LakeShard
        {
            public LakeP Origin, U, W, N;
            public double Age, Size;
            public LakeP Radial(double a) { return U * Math.Cos(a) + W * Math.Sin(a); }
            public static LakeP Turn(LakeP p, LakeP axis, double c, double s)
            {
                return p * c + axis.Cross(p) * s + axis * (axis.Dot(p) * (1 - c));
            }
            public LakeShard(LakeArm b, double a, double seed, double age)
            {
                double arc = Math.IEEERemainder(a - b.Mark, Tau);
                Age = Clamp(age - (b.Yin ? .052 : .066) * Math.Max(0, Math.Abs(arc) - .15));
                Origin = b.Center;
                U = b.U; W = b.W; N = b.N;
                Size = 1 - Step(.32, .88, Age);
                if (Age <= 0 || Size <= 0) return;
                LakeP axis = new LakeP(Rnd(seed) - .43, Rnd(seed + 21) - .48, Rnd(seed - 17) - .5).Unit;
                double turn = Age * (1.9 + 8 * Rnd(seed + .57)), c = Math.Cos(turn), s = Math.Sin(turn);
                LakeP radial = b.Radial(a);
                LakeP move = radial * (Age * (340 + Rnd(seed + 11) * 900))
                    + new LakeP(0, Age * Age * 1170, Age * (Rnd(seed - 2) - .4) * 980);
                move.X += Math.Sign(arc) * Age * 530 * Pulse(0, .82, arc);
                U = Turn(U, axis, c, s) * Size;
                W = Turn(W, axis, c, s) * Size;
                N = Turn(N, axis, c, s) * Size;
                Origin += move + (radial - Radial(a)) * (b.R - b.Width * .45);
            }
        }

        private static readonly double[] LakeRim = { 0, .052, .948, 1, 1, 0, 0 };
        private static readonly double[] LakeHeight = { .72, 1.08, 1.08, .69, -.76, -.76, .72 };
        private static readonly double[] LakeTop = { .01, 0, .926, .01, 0, 0 };
        private static readonly double[] LakeBottom = { .071, 1, .99, .5, 1, 1 };
        private static readonly double[] LakeLight = { 1.46, 1.19, 1.3, .62, .72, .82 };
        private readonly LakeP[] lakeEdgeA = new LakeP[7], lakeEdgeB = new LakeP[7];

        private static void LakeEdge(LakeArm b, LakeShard piece, double a, LakeP[] edge)
        {
            LakeP r = piece.Radial(a);
            for (int j = 0; j < 6; j++)
                edge[j] = piece.Origin + r * (b.R - b.Width * LakeRim[j]) + piece.N * (b.H * LakeHeight[j]);
            edge[6] = edge[0];
        }

        private static LakeP LakeClip(LakeP p, LakeP across, LakeP along, double water)
        {
            double dy = p.Y - .038 * p.Z - water;
            if (dy <= 0) return p;
            double a = across.Y - .038 * across.Z - water, b = along.Y - .038 * along.Z - water;
            if (a < 0) return p + (across - p) * (dy / (dy - a));
            if (b < 0) return p + (along - p) * (dy / (dy - b));
            p.Y -= dy;
            return p;
        }

        private void LakeBand(LakeArm b, LakeShard shard, LakeP[] left, LakeP[] right, double angle,
            double u0, double u1, double t, double heat, double water, double reflection)
        {
            LakeP mid = (left[1] + right[2]) * .5;
            if (mid.Y > water + 160 || mid.View.Y > Bottom + 160 || mid.View.Y < Top - 160) return;
            int layer = LakeDepth(mid.Z, b.Late);
            double grain = 1.04 + .219 * Math.Sin(angle * 3.3 - t * .82) + .183 * Math.Cos(angle * 7.62);
            double tex = (b.Yin ? .5 : 0) + .013;
            LakeP eye = (new LakeP(960, 540, 3550) - mid).Unit;
            LakeP sun = new LakeP(.58, -.55, .603);
            LakeP half = (eye + sun).Unit;
            for (int j = 0; j < 6; j++)
            {
                LakeP a = left[j], p = right[j], q = right[j + 1], d = left[j + 1];
                LakeP n = (p - a).Cross(d - a).Unit;
                double facing = n.Dot(eye);
                if (facing <= 0) continue;
                if (mid.Y > water - 140)
                {
                    if (Math.Min(Math.Min(a.Y - .038 * a.Z, p.Y - .038 * p.Z),
                        Math.Min(q.Y - .038 * q.Z, d.Y - .038 * d.Z)) >= water) continue;
                    a = LakeClip(a, d, p, water);
                    p = LakeClip(p, q, left[j], water);
                    q = LakeClip(q, right[j], d, water);
                    d = LakeClip(d, left[j], right[j + 1], water);
                }
                V va = a.View, vp = p.View, vq = q.View, vd = d.View;
                double shade = .45 + .53 * Math.Max(0, n.Dot(sun)) + .28 * (1 - facing) * (1 - facing);
                double spec = Math.Pow(Math.Max(0, n.Dot(half)), 28);
                double light = Clamp(shade * grain * LakeLight[j] + .48 * spec + .24 * heat);
                double v0 = tex + .475 * LakeTop[j], v1 = tex + .475 * LakeBottom[j];
                Quad(layer, Relief, va, vp, vq, vd, 1, light, u0, v0, u1, v1);
                if (j != 1) continue;
                V outer = Mix(va, vd, .079), end = Mix(vp, vq, .079);
                double sheen = .5 + .5 * Math.Cos(angle * 3 - t * .82);
                double power = .83 + .34 * sheen + 1.15 * heat;
                int edge = b.Yin ? Ice : Gold;
                Line(layer + 1, outer, end, b.Yin ? 1.52 : 1.91, edge, power);
                Line(layer + 1, Mix(va, vd, .922), Mix(vp, vq, .922), 1.25, edge, .65 * power);
                // Use the projected arc length to keep the foreshortened ends from flaring out.
                double span = (end - outer).Length;
                double density = Clamp(span / (b.Yin ? 21 : 16));
                double rim = (.10 + .062 * sheen + .12 * spec) * density;
                double hot = Step(.05, .55, heat + spec);
                V highlight = Mix(Mix(outer, end, .5), mid.View, hot);
                double radius = Mix(b.Yin ? 64 : 68, b.Width, hot) * shard.Size;
                Glow(layer + 1, highlight, radius, b.Color, rim * (1 - .61 * hot) + heat * .23 + spec * .18);
                if (reflection > 0 && mid.View.Y > 352 && mid.View.Y < 738)
                {
                    V ra = LakeMirror(va, t), rp = LakeMirror(vp, t);
                    Quad(11, Relief, ra, rp, LakeMirror(vq, t), LakeMirror(vd, t),
                        reflection, light, u0, v0, u1, v1);
                    double glint = .5 + .5 * Math.Sin(ra.Y * .44 + t * 4 + ra.X * .037);
                    Glow(12, ra, 36 + 48 * glint, b.Color, power * (.06 + .36 * glint) * reflection * 8, 2 + 4 * glint);
                }
            }
        }

        private void LakeFracture(LakeArm b, LakeShard shard, LakeP[] edge, bool start, bool wound)
        {
            LakeP n = (edge[3] - edge[0]).Cross(edge[4] - edge[0]);
            if ((start ? 1 : -1) * n.Dot(new LakeP(960, 540, 3550) - edge[0]) <= 0) return;
            int layer = LakeDepth(edge[0].Z, true);
            double v = b.Yin ? .513 : .013;
            Quad(layer, Relief, edge[0].View, edge[3].View, edge[4].View, edge[5].View, 1, .85, .24, v, .41, v + .47);
            V a = ((edge[0] + edge[5]) * .5).View, p = ((edge[3] + edge[4]) * .5).View;
            double k = (1 - shard.Age) * (wound ? 1.26 : .27 + .59 * Pulse(.038, .055, shard.Age));
            if (wound) Glow(layer + 1, (a + p) * .5, 82 * shard.Size, b.Color, .72 * k);
            Line(layer + 1, a, p, b.H * shard.Size * .69, b.Color, 1.47 * k);
            Line(layer + 1, edge[0].View, edge[3].View, 2, Pale, 1.85 * k);
        }

        private void LakeRing(double t, LakeArm b)
        {
            if (b.Yin && t < .32) return;
            double water = b.Late ? 5000 : 735 + (975 + _halfHeight - 540) * Step(6.46, 8.57, t);
            double reflection = .125 * (1 - Step(6.44, 7.12, t));
            double age = t - b.Split, hit = t - b.Hit;
            double flash = Range(b.Hit - .04, b.Hit + .42, 4.56, 5.26, t);
            double charge = flash * .069 + Pulse(LakeQuake, .24, t) * .48;
            int cuts = b.Yin ? 26 : 22, repeats = b.Yin ? 11 : 7;
            double step = Tau / cuts;
            // Sector zero starts on the scar. Keep the relief's original UV phase.
            double origin = b.Late ? b.Mark : b.Spin;
            double phase = .52 + (origin - b.Spin) * repeats / Tau;
            for (int j = 0; j < cuts; j++)
            {
                double seed = 12.813 * j + (b.Yin ? 64 : 118);
                double first = j + (j == 0 ? 0 : .30 * (Rnd(seed) - .5));
                double last = j + 1 + (j == cuts - 1 ? 0 : .30 * (Rnd(seed + 12.813) - .5));
                LakeShard shard = new LakeShard(b, origin + (j + .5) * step, seed, age);
                if (shard.Size < .015) continue;
                LakeP[] left = lakeEdgeA, right = lakeEdgeB;
                LakeEdge(b, shard, origin + first * step, left);
                if (shard.Age > .003) LakeFracture(b, shard, left, true, j == 0);
                // Split exactly at UV seams. The desktop sampler clamps both ends.
                double u = phase + first * repeats / cuts, end = phase + last * repeats / cuts;
                int parts = b.Yin ? 4 : 5;
                double stride = (end - u) / parts;
                while (u < end - .0000001)
                {
                    double next = Math.Min(end, Math.Min(u + stride, Math.Floor(u) + 1));
                    double angle = origin + (next - phase) * Tau / repeats;
                    LakeEdge(b, shard, angle, right);
                    double mid = angle - (next - u) * Pi / repeats;
                    double delta = Math.Abs(Math.IEEERemainder(mid - b.Mark, Tau));
                    double heat = charge;
                    if (hit >= 0 && t < LakeQuake)
                    {
                        double wave = hit * (b.Yin ? 8.6 : 5.8);
                        heat += .21 * flash * Pulse(0, .26, delta)
                            + 1.04 * Pulse(wave, b.Yin ? .22 : .37, delta);
                    }
                    if (age > -.04)
                    {
                        double wave = age - delta * (b.Yin ? .052 : .066);
                        heat += .84 * Step(-.035, .008, wave) * Pulse(.025, .065, wave);
                    }
                    LakeBand(b, shard, left, right, mid, Frac(u), next - Math.Floor(u), t, heat, water, reflection);
                    LakeP[] tmp = left; left = right; right = tmp;
                    u = next;
                }
                if (shard.Age > .003) LakeFracture(b, shard, left, false, j == cuts - 1);
            }
            if (hit >= 0 && age <= 0) LakeScar(t, b);
        }

        private void LakeScar(double t, LakeArm b)
        {
            double age = t - b.Hit, mark = b.Mark;
            int color = b.Color;
            LakeP hit = b.At(mark, .52, 1.11);
            int layer = LakeDepth(hit.Z, b.Late) + 1;
            double cut = Step(0, .115, age);
            double ignite = b.Late ? Step(b.Split - .39, b.Split - .045, t) : Pulse(4.52, .21, t);
            double etch = cut * (.76 + .62 * ignite);
            int core = b.Yin ? LakeFoam : Pale;
            // A sheared notch in bronze and a branching fracture in jade. All offsets follow the engraving.
            double radius = b.R - b.Width * .5;
            double depth = (b.Yin ? 11 : 16) * cut / radius;
            LakeP prev = b.At(mark, 0, 1.1);
            LakeP left = b.At(mark - depth, 0, 1.1), right = b.At(mark + depth, 0, 1.1);
            for (int j = 1; j <= 8; j++)
            {
                double r = j / 8.0;
                double a = mark + depth * (j == 4 || j == 8 ? 0 : (Rnd(j + b.Sign * .73) - .5) * 1.34);
                double width = depth * (.55 + .77 * Rnd(7.63 * j));
                LakeP p = b.At(a, r, 1.1), l = b.At(a - width, r, 1.1), h = b.At(a + width, r, 1.1);
                Quad(layer - 1, Relief, left.View, l.View, h.View, right.View, 1, .06, .21, .54, .29, .69);
                Line(layer, prev.View, p.View, 8, color, .63 * etch);
                Line(layer, prev.View, p.View, b.Yin ? 2.15 : 3.28, core, 1.68 * etch);
                Line(layer, right.View, h.View, 1.24, color, etch);
                if (j == 3 || j == 5 || (b.Yin && j == 6))
                {
                    int side = j == 5 ? 1 : -1;
                    double span = side * (b.Yin ? (j == 6 ? 81 : 151) : (j == 3 ? 98 : 65)) / radius;
                    double reach = Step(.015, b.Yin ? .19 : .32, age);
                    LakeP root = p;
                    for (int n = 1; n <= 9; n++)
                    {
                        double u = n / 9.0, growth = Math.Min(reach, u);
                        double angle = a + span * growth;
                        double bend = (j == 6 ? .14 : .27) * Math.Sin(8 * growth + .21 * j);
                        LakeP tip = b.At(angle, r + bend + .17 * (Rnd(j * 31 + n) - .5), 1.1);
                        int z = LakeDepth(tip.Z, b.Late) + 1;
                        double power = etch * (1.21 - .85 * u) * Step(0, .08, reach);
                        Line(z, root.View, tip.View, 6.3 - u * 3.8, color, power);
                        Line(z, root.View, tip.View, 2.27 - u * 1.36, core, 1.76 * power);
                        if (b.Yin && n == 4)
                            Line(z, tip.View, b.At(angle + span * .22, .12, 1.1).View, 1.59, core, power);
                        root = tip;
                        if (u >= reach) break;
                    }
                }
                left = l; right = h; prev = p;
            }
            // The near wall hides its opposite lip, especially in the low return shot.
            bool outer = b.Radial(mark).Dot(new LakeP(960, 540, 3550) - hit) > 0;
            double rim = outer ? 0 : 1;
            V lip = b.At(mark, rim, -.76).View, top = b.At(mark, rim, 1.1).View;
            V nick = b.At(mark + depth * (b.Yin ? -.81 : .46), rim, .29).View;
            Line(layer, top, nick, 7, color, etch);
            Line(layer, nick, lip, 4, color, etch);
            Line(layer, top, nick, 2.7, core, 1.7 * etch);
            Line(layer, nick, lip, 1.85, core, 1.47 * etch);
            Glow(layer, hit.View, 74, color, .31 * etch);
            Glow(layer, hit.View, 21, White, .57 * etch);
            if (b.Late)
            {
                // Light runs back along each rim before the blade meets the old cut.
                double q = Step(b.Split - .88, b.Split - .095, t);
                double strength = Range(.01, .28, .88, 1, q);
                for (int side = -1; side <= 1 && strength > 0; side += 2)
                {
                    double a = mark + side * (1 - q) * 1.94;
                    LakeP head = b.At(a, .47, 1.1);
                    Glow(LakeDepth(head.Z, true) + 1, head.View, 89, color, .94 * strength);
                    for (int j = 1; j <= 16; j++)
                    {
                        LakeP tail = b.At(a + side * .039 * j, .47, 1.1);
                        int z = LakeDepth(head.Z, true) + 1;
                        double k = strength * (1 - j / 17.0);
                        Line(z, head.View, tail.View, 9, color, .7 * k);
                        Line(z, head.View, tail.View, 2.6, core, 1.59 * k);
                        head = tail;
                    }
                }
                return;
            }
            if (t > 4.85) return;
            // Reflected light breaks into horizontal ripples below the contact point.
            V mirror = LakeMirror(hit.View, t);
            double energy = Range(b.Hit, b.Hit + .1, 4.38, 4.85, t);
            Glow(12, new V(hit.View.X, 764), 168, color, .22 * energy, 18);
            Glow(12, new V(hit.View.X + 17, 793), 97, color, .16 * energy, 8);
            Glow(12, mirror, 158, color, energy * .66, 198);
            for (int i = 0; i < 30; i++)
            {
                double dy = 9 * (i - 15) + 4 * Math.Sin(i + 5 * t);
                double wave = .5 + .5 * Math.Sin(i * 7.73 - 9 * t);
                double x = mirror.X + (17 + .18 * Math.Abs(dy)) * Math.Sin(i * 1.52 + t * 4);
                Glow(12, new V(x, mirror.Y + dy), 40 + 81 * wave, b.Yin ? Ice : Gold,
                    energy * Pulse(0, 85, dy) * (.36 + 1.25 * wave), 3 + 10 * wave);
            }
            if (age < 1.25)
            {
                double d = age;
                double angle = mark + b.Sign * d * 5.13;
                LakeP p = b.At(angle, .11, 1.16);
                double power = 1 - d / 1.25;
                Glow(LakeDepth(p.Z, false) + 1, p.View, 87, color, power);
                for (int i = 1; i <= 16; i++)
                {
                    LakeP q = b.At(angle - b.Sign * i * .0645, .11, 1.16);
                    Line(LakeDepth(p.Z, false) + 1, p.View, q.View, 3.2, color, 3 * power * (1 - i / 17.0));
                    p = q;
                }
            }
        }

        private void LakeCore(double t, LakeArm b)
        {
            if (t >= Core + .34) return;
            V center = b.Center.View;
            double r = 14 * b.R / 319 * b.Center.Scale;
            int layer = LakeDepth(b.Center.Z, b.Late);
            if (b.Late)
            {
                double dt = t - Core;
                r *= 1 + .93 * Step(17.36, 18.84, t) + .26 * Step(18.9, 19.14, t);
                double press = Range(-.036, -.005, .045, .125, dt);
                double split = Step(.068, .28, dt);
                double size = 1 - Step(.104, .34, dt);
                double tip = Project(0, 0, 0).Y;
                center.Y += 6 * press;
                Glow(layer - 1, center, 3.3 * r, Gold, (.48 + .35 * press) * size);
                // Open the cut row by row. The unpierced part stays joined below the point.
                for (int side = -1; side <= 1; side += 2)
                {
                    int color = side < 0 ? Ice : Gold;
                    V axis = D(side * (.82 + side * .21) * Step(.047, .23, dt));
                    V origin = center + new V(side * 104, 14 + side * 46) * split;
                    V rim = new V(), seam = new V();
                    for (int i = 0; i <= 16; i++)
                    {
                        double a = Pi * i / 16;
                        double y = -Math.Cos(a) * r * (1 - .17 * press) * size;
                        double depth = tip - center.Y - y;
                        double gap = Math.Min(21, Math.Max(0, depth * .37));
                        double cut = Step(-3, 8, depth) * size;
                        double nick = Math.Sin(i * 2.34) * 3.2 * Math.Sin(a) * cut;
                        V p = origin + axis.Perp * y + axis * (side * gap + nick);
                        V q = origin + axis.Perp * y + axis * (side * (gap + Math.Sin(a) * r * (1 + .15 * press) * size));
                        if (i > 0)
                        {
                            Quad(layer, Relief, seam, rim, q, p, 1, .035, .23, .62, .24, .63);
                            Line(layer + 1, rim, q, 2.1, Gold, 1.55 * size);
                            Line(layer + 1, rim, q, 5, color, (.16 + .52 * press) * size);
                            Line(layer + 1, seam, p, 4.3, color, .92 * cut);
                            Line(layer + 1, seam, p, 1.5, White, 1.88 * cut);
                            if (i == 5 || i == 10)
                            {
                                V elbow = Mix(p, q, .4) + axis.Perp * (side * 5 * size);
                                Line(layer + 1, p, elbow, 1.5, color, 1.5 * cut);
                                Line(layer + 1, elbow, q - axis.Perp * (6 * size), 1, color, cut);
                            }
                        }
                        rim = q;
                        seam = p;
                    }
                }
                return;
            }
            Glow(layer - 1, center, 4 * r, Gold, .85);
            V edge = center + new V(r, 0);
            for (int i = 1; i <= 24; i++)
            {
                V p = center + D(i * Tau / 24) * r;
                Quad(layer, Relief, center, edge, p, center, 1, .035, .23, .62, .24, .63);
                Line(layer + 1, edge, p, 1.4, Gold, 1.65);
                edge = p;
            }
        }

        private void LakeFlare(int layer, LakeP p, double size, int color, double k)
        {
            if (k < .004) return;
            V v = p.View;
            size *= p.Scale;
            Glow(layer, v, 223 * size, color, .34 * k);
            Glow(layer, v, 64 * size, color, 2.9 * k);
            Glow(layer, v, 252 * size, color, 1.24 * k, 6 * size, -.15);
            Glow(layer, v, 113 * size, Pale, 1.62 * k, 3 * size, .98);
        }

        private void LakeSparks(int layer, LakeP p, double t, double seed, int count, int color, double power, double spread)
        {
            if (t < 0 || t > 1.15) return;
            for (int i = 0; i < count; i++)
            {
                double k = i * 1.731 + seed, r = Rnd(k + 9.28);
                double age = t - (.02 + .16 * spread) * Rnd(11.72 + k), ttl = .12 + .73 * r;
                if (age < 0 || age > ttl) continue;
                V v = D(Rnd(k) * Tau);
                LakeP dir = new LakeP(v.X, v.Y, .46 * (Rnd(k - .31) - .26)) * ((260 + 1270 * Rnd(k + .341)) * spread);
                LakeP at = p + dir * (age * (1 - age * .43));
                at.Y += 410 * age * age;
                double fade = 1 - age / ttl, f = power * fade * fade;
                if (f < (spread > 1.2 ? .045 : .12)) continue;
                LakeP tail = at - dir * ((.003 + .028 * (1 - r) * (1 - r)) * fade);
                Line(layer, tail.View, at.View, .55 + r, color, f * 1.88);
                if (r > .46 || spread > 1.2) Glow(layer, at.View, 3 + 6.25 * r, color, f * 1.17);
            }
        }

        private void LakeCrash(double t, LakeArm b)
        {
            double age = t - b.Split;
            if (age < -.032) return;
            LakeP p = b.At(b.Mark, .52, 1.11);
            double k = Pulse(.027, .051, age) * Step(-.032, .005, age);
            LakeFlare(32, p.Lift(74), .68, b.Color, k * .49);
            double amp = Range(0, .04, .117, .235, age);
            if (amp > .015)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    double wave = age / (b.Yin ? .052 : .066);
                    if (wave >= Pi) break;
                    LakeP v = b.At(b.Mark + side * wave, .49, 1.12);
                    int layer = LakeDepth(v.Z, true) + 1;
                    double power = amp * Step(Pi, 2.28, wave);
                    Glow(layer, v.View, 79, b.Color, power * .84);
                    Bolt(layer, v.View, (v + new LakeP(side, -.39, .5) * 91).View, 32, 1.88, side + 10, t, power * .74, b.Color);
                }
            }
            LakeSparks(67, p.Lift(73), age - .018, b.Yin ? 45 : 98, 153, b.Color, .85, 1.49);
            if (age < .13 && k > .025)
                Bolt(66, Project(0, 0, 0), p.View, 61, 2.02, 57, t, k * .45, b.Color);
        }

        private static LakeP LakeArc(double u, int i, LakeP target, double noise, double s, double e)
        {
            bool yin = i % 2 != 0;
            double y = yin ? 816 + 320 * (noise - .52) : 216 + 320 * (s - .5);
            // Both arcs end at the bevel. Keep the upper and lower volleys apart until contact.
            y = Mix(y, target.Y, u) + Math.Sin(u * Pi) * ((yin ? 143 : -124) + (noise - .5) * 193)
                + 64 * (s - .5) * Math.Sin(3 * Pi * u);
            if (i % 11 == 0) y += (1 - u) * 103;
            return new LakeP(Mix(-406, target.X, u), y, Mix(1090 + 975 * e, target.Z, u));
        }

        private static LakeP LakeAscent(double t, double half, double start, double end)
        {
            double u = Step(start, end, t), turn = half + .59 * (t - 5.87) + 3.8 * u;
            double r = 318 * (1 - u);
            return new LakeP(Mix(622, 960, u) + Math.Cos(turn) * r,
                Mix(541, 78, u) + Math.Sin(turn) * r * (1 - .8 * u),
                (1 - u) * (34 + (25 + 240 * u) * Math.Cos(turn)));
        }

        private void LakeBite(int i, LakeArm b, LakeP at, double age, double seed)
        {
            int color = b.Yin ? LakeAqua : Gold;
            LakeSparks(31, at, age, seed, i < 2 ? 32 : 8, color, .89, b.Yin ? 1.18 : .84);
            double strike = i < 2 ? 1 : .19;
            Glow(31, at.View, 57, color, 1.37 * strike * Pulse(.03, .052, age));
            if (i >= 2) return;
            V tangent = (b.At(b.Mark + .08).View - b.At(b.Mark - .08).View).Unit;
            Glow(31, at.View, b.Yin ? 139 : 209, color, 1.47 * Pulse(.05, .066, age),
                b.Yin ? 8 : 21, Math.Atan2(tangent.Y, tangent.X));
            // Bronze sheds hot filings along the tangent. Jade throws tumbling splinters towards the eye.
            LakeArm pose = LakePose(b.Hit, b.Yin);
            LakeP origin = pose.At(pose.Mark, .52, 1.11);
            LakeP along = pose.Radial(pose.Mark + Pi * .5);
            for (int j = 0; j < 32; j++)
            {
                double id = seed + j * 7.3, r = Rnd(id), u = age - .073 * Rnd(id + 2);
                if (u <= 0) continue;
                double power = Step(.23 + .39 * r, .054, u);
                if (power < .03) continue;
                LakeP speed = along * ((Rnd(id + 5) - .5) * 2030)
                    + new LakeP(-83 - 602 * r, -220 * Rnd(id + 1), (b.Yin ? 1360 : 503) * Rnd(id + 6));
                LakeP p = origin + speed * (u * (1 - .48 * u));
                p.Y += 1440 * u * u;
                if (p.Y >= 738 + .038 * p.Z) continue;
                int layer = LakeDepth(p.Z, false) + 1;
                V tail = (p - (speed * (1 - .96 * u) + new LakeP(0, 2880 * u, 0)) * .036).View;
                if (b.Yin)
                {
                    V tick = D(j + u * (6 + 13 * r)) * ((6 + r * 10) * p.Scale * power);
                    Line(layer, p.View - tick, p.View + tick, 2.45, Ice, power);
                    Line(layer, p.View + tick.Perp * .29, p.View + tick, 1.3, White, power * 1.74);
                }
                else
                {
                    Line(layer, tail, p.View, 2.3, Amber, power * 1.34);
                    Line(layer, Mix(tail, p.View, .5), p.View, 1.13, Pale, power * 1.6);
                }
                Glow(layer, p.View, 13, color, .69 * power);
            }
        }

        private void LakeFlight(double t, int i, LakeArm b)
        {
            int idx = i / 2;
            double ratio = idx / 35.0, id = 27.341 * i + 125.5;
            double hit = Mix(b.Hit, 4.30, ratio) + (b.Yin ? .046 : -.051) * Math.Sin(Tau * 3 * ratio);
            double span = 1.07 + .32 * Rnd(id + .4);
            double impact = t - hit;
            if (impact < -span) return;
            double noise = Rnd(id), s = Rnd(id + .12), e = Rnd(id + 2.274);
            double start = idx == 0 ? b.Start : b.Start + (.5 - s) * .20;
            LakeP target = idx == 0 ? b.At(start, .52, 1.11) : b.At(start, .38 + noise * .31, 1.12);
            double d = Clamp(1 + impact / span);
            d *= .67 + .33 * d;
            LakeP p = LakeArc(d, i, target, noise, s, e);
            LakeP dir = (p - LakeArc(d - .033, i, target, noise, s, e)).Unit;
            double len = (120 + 130 * noise) * (.37 + 1.08 * (1 - d) * (1 - d)) * (i % 9 == 0 ? 1.7 : 1);
            if (impact < .13 && p.View.X > -210)
            {
                V last = p.View, halo = last;
                double fade = 1 - Step(0, .126, impact);
                Glow(30, last, 15 * p.Scale, Jade, 1.04 * fade);
                for (int j = 1; j <= 8; j++)
                {
                    V prev = LakeArc(d - j * (.0275 + .011 * s), i, target, noise, s, e).View;
                    double k = fade * (1 - (j - .5) / 8);
                    Line(27, last, prev, (1.96 + 1.12 * s) * p.Scale, 0x94FFF1, k * 1.58);
                    if (j % 2 == 0)
                    {
                        Line(27, halo, prev, (8 + 4 * s) * p.Scale, Jade, k * .29);
                        halo = prev;
                    }
                    last = prev;
                }
                if (impact < .031 && i % 3 == 0)
                {
                    double sine = Math.Sin(i * 1.4 + t * 9.53);
                    double k = Range(.09, .36, .985, 1.05, d) * (.35 + .65 * sine * sine);
                    LakeP point = p.Lift(13), h = point - dir * (len * .79);
                    if (k > .21) Bolt(30, point.View, h.View, .19 * len, 1.18, i + 13, t, k * .83, Gold);
                }
            }
            if (impact >= 0 && impact < .71) LakeBite(i, b, target, impact, id);
            if (impact > 0)
            {
                double slide = Step(.032, .55, Math.Min(t, LakeQuake) - hit);
                double theta = start + b.Sign * (.45 + .43 * e) * slide;
                LakeP contact = target + (b.At(theta, .4, 1.12) - target) * Step(0, .19, impact);
                double kick = Pulse(.143, .076, impact) * Step(0, .085, impact);
                p = contact + new LakeP((-34 - 69 * noise) * slide - 37 * kick,
                    b.Sign * (16 * kick + (s - .5) * 43 * slide), 67 * slide + 38 * kick);
                dir = (dir * (1 - slide * .69) + (contact - p).Unit * (slide * .69)).Unit;
                if (t < LakeQuake) Glow(30, p.Lift(6).View, 18, Jade, .95);
                if (impact < .66 && t < 4.59)
                {
                    double k = Range(-.04, .084, .33, .66, impact) * (1 - Step(LakeQuake, 4.585, t));
                    if (impact < .105)
                        Line(31, target.View, b.At(start + b.Sign * (.23 + impact * 1.3), .12, 1.14).View,
                            1.7, b.Color, 1.18 * (1 - Step(0, .105, impact)));
                    Line(31, p.View, contact.View, 1.5, b.Color, .7 * k);
                    Line(31, b.At(theta - b.Sign * .13 * slide, .4, 1.14).View, contact.View, 1.8, b.Color, .65 * k);
                    Glow(31, contact.View, 19, Pale, .76 * k);
                }
            }
            if (t >= LakeQuake)
            {
                double dt = t - LakeQuake, seat = 1.48 + .36 * s;
                double back = 1 - Math.Pow(1 - Clamp(dt / .77), 2.6), enter = Step(.24, seat, dt);
                double half = b.Yin ? Pi * (35 - idx) / 36 : -Pi * (36 - idx) / 36;
                double phi = half + .59 * (t - 5.87);
                double fan = -b.Sign * (.24 + .53 * idx / 36 + .16 * (noise - .5));
                V offset = D(Pi + fan) * (back * (304 + 115 * e + 108 * (1 - ratio)));
                LakeP thrown = p + new LakeP(offset.X, offset.Y + back * (85 * (noise - .5) - 22), back * (387 + 122 * s));
                double curve = phi + b.Sign * .46 * (1 - enter);
                LakeP loc = new LakeP(622 + 318 * Math.Cos(curve), 541 + 318 * Math.Sin(curve), 34 + 25 * Math.Cos(curve));
                p = thrown + (loc - thrown) * enter;
                double aim = curve + b.Sign * 1.11 * (1 - enter);
                double scatter = Mix(Math.Atan2(dir.Y, dir.X), aim, Step(0, seat, dt));
                len = Mix(Mix(len, 99 + 105 * e, back), 151, enter);
                double rise = 6.32 + .37 * noise, finish = 8.15 + .37 * s;
                double q = Step(rise, finish, t);
                if (t >= rise)
                {
                    p = LakeAscent(t, half, rise, finish);
                    scatter = Mix(scatter, half > 1.24 ? Pi * 1.5 : -Pi * .5, Step(0, .56, q));
                    len = Mix(151, 69, q) * (1 - Step(.73, 1, q));
                    V shift = D(scatter) * (len * .61);
                    V last = p.View - shift * p.Scale;
                    for (int j = 1; j <= 8 && q < 1; j++)
                    {
                        LakeP past = LakeAscent(t - .0315 * j, half, rise, finish);
                        V next = past.View - shift * past.Scale;
                        double k = Math.Sin(Pi * q) * .85 * (1 - j / 9.0);
                        Line(27, last, next, 1.61, Jade, k);
                        last = next;
                    }
                }
                dir = new LakeP(Math.Cos(scatter), Math.Sin(scatter), 0);
                if (dt < 1.58)
                    Line(27, p.View, p.View - offset * ((1 - enter) * .43 * p.Scale),
                        1.45, Jade, Step(0, .09, dt) * .42);
                if (i % 4 == 1 && t >= 6.12 && t < 8.5)
                {
                    double f = .5 + .5 * Math.Sin(t * (9 + 3 * s) + 18 * i);
                    double power = Range(5.83, 6.23, 7.96, 8.5, t) * (.18 + .82 * f * f * f * f);
                    LakeP source = LakeAscent(t, half, rise, finish).Lift(18);
                    V v = D(Mix(phi, half > 1.24 ? 1.5 * Pi : -.5 * Pi, Step(0, .56, q)));
                    if (power > .045) Bolt(30, source.View, source.View - v * (113 - 42 * q), 28, 1.21, i * 3 + 6, t, power * .84, Pale);
                    if (i % 6 == 1 && t >= 6.15 && t < rise + .26)
                        Bolt(30, source.View, new V(622, 541) + D(phi + .256) * 320, 37, 1.51, i * 137, t,
                            power * Step(rise + .25, rise, t) * .83, Pale);
                }
            }
            if (len < 1 || p.View.X < -280) return;
            V axis = (p.View - (p - dir * len).View).Unit;
            Sword(29, p.View, axis, len * p.Scale, t * 1.29 + i);
            Line(30, p.View, p.View - axis * (len * p.Scale * .78), Math.Max(1.9, .021 * len * p.Scale), Jade, .72);
        }

        private void LakeWheel(double t)
        {
            double k = Range(5.47, 6.18, 6.37, 6.84, t);
            if (k <= 0) return;
            V center = new V(622, 541);
            for (int j = 0; j < 3; j++)
            {
                double r = 181 + j * 6;
                V last = center + new V(r, 0);
                for (int i = 1; i <= 80; i++)
                {
                    V p = center + D(i * Tau / 80) * r;
                    Line(27, last, p, 1.16, j == 1 ? Gold : Jade, k * (j == 1 ? 1.97 : .97));
                    last = p;
                }
            }
            for (int i = 0; i < 8; i++)
                Bolt(30, center + D(i * .785 + t) * 146, center + D(i * .785 + t + .7) * 201, 37, 1.32, i, t, .94 * k, Gold);
        }

        private void LakeFlow(double t, LakeArm sun)
        {
            if (t < 1.54)
            {
                LakeP o = sun.Center.Lift(34);
                Glow(26, o.View, 653, Jade, Range(-.13, .23, .41, .95, t) * .21, 634);
                for (int i = 0; i < 128; i++)
                {
                    double s = Rnd(i * 14.54), k = Clamp((t + .23 - .72 * Rnd(6.84 * i)) / .93);
                    double h = Math.Sin(Pi * k) * Step(-.18, .25, t);
                    if (h < .01) continue;
                    V offset = D(i * 2.399963 + .025 * Math.Sin(3 * t + i)) * (33 + 92 * s + 1074 * k * k);
                    LakeP v = new LakeP(offset.X, offset.Y, 0);
                    V head = (o + v).Lift(1520 * k * k).View;
                    V tail = (o + v * (.787 - .18 * s)).Lift(1520 * k * k * .78).View;
                    Line(26, head, tail, .68 + s * .61, i % 4 == 0 ? Gold : Jade, h * (.19 + .29 * s));
                    Glow(26, head, 2 + 5 * s, i % 4 == 0 ? Pale : Jade, h * .64);
                }
            }
            if (t <= 7.52 || t >= 9.49) return;
            double f = Range(7.52, 8.46, 8.76, 9.49, t);
            for (int d = -1; d <= 1; d += 2)
            for (int j = 0; j < 3; j++)
            {
                double k = Pulse(8.14 + j * .315 + .12 * d, .162, t) * f;
                if (k < .01) continue;
                double x = 986 + d * (217 + 81 * j);
                V elbow = new LakeP(x, 166 + 58 * Rnd(j), 28).View;
                Bolt(28, new V(960, 126), elbow, 80, 2.21, 471 + j, t, k * .76, Jade);
                Bolt(28, elbow, new LakeP(x + d * (380 + 52 * j), 30, 62).View, 97, 1.86, 1155 + j, t, k * .71, LakeAqua);
                Glow(28, elbow, 319, Jade, k * .22, 136);
            }
            for (int i = 0; i < 102; i++)
            {
                double life = Frac(Rnd(i * 4) + .62 * t), a = i * 2.4 + 2 * life, r = (1 - life) * 620 + 8;
                double y = 187 + Math.Sin(a) * r * .25 + 230 * (1 - life) * (1 - life);
                V p = new LakeP(960 + Math.Cos(a) * r, y, 23 + 275 * (1 - life)).View;
                int c = i % 4 == 0 ? Pale : Jade;
                double k = f * Math.Sin(Pi * life);
                Glow(28, p, 3.1 + 4.7 * Rnd(i), c, .83 * k);
                Line(28, p, p + new V(Math.Sin(a), .37) * (31 * (1 - life)), .68, c, .42 * k);
            }
        }

        private static LakeP LakeDrop(double x, double z, double u, double h, double drift, double depth)
        {
            z += depth * u;
            return new LakeP(x + drift * u, 738 + .038 * z - 4 * h * u * (1 - u), z);
        }

        private void LakeJet(double x, double z, double age, double height, double drift, double depth, double id, double k)
        {
            if (age <= 0) return;
            double q = age / Math.Sqrt(height / 330);
            if (q > 1.51) return;
            int layer = z < -125 ? 13 : 32;
            V foot = new LakeP(x, 738 + .038 * z, z).View;
            double wet = Range(0, .09, .37, 1.26, q) * k;
            Glow(layer, foot, 132, LakeSea, wet * .28, 42);
            Glow(layer, foot, 79, Ice, wet * .52, 7);
            for (int j = 0; j < 4; j++)
            {
                double seed = id + j * 1.923, r = Rnd(seed), width = j == 0 ? 83 : 3 + 6 * r;
                double h = height * (j == 0 ? .78 : .38 + .62 * r);
                double v = drift + (j == 0 ? 0 : (Rnd(seed + 1) - .5) * 167);
                double head = q * (1.1 - .17 * r), bottom = Math.Max(0, q - .45 - .12 * r);
                double strength = k * Range(0, .13, .38, .84, q) * (j == 0 ? .42 : .22 + .36 * r);
                if (strength < .003) continue;
                V last = foot;
                for (int l = 0; l <= 5; l++)
                {
                    double f = l * .2, u = Mix(bottom, head, f);
                    LakeP p = LakeDrop(x, z, u, h, v, depth + 58 * (r - .5));
                    p.X += Math.Sin(seed + u * 15 - 4 * q) * (7 + u * 18) + (j == 0 ? 0 : 48 * (r - .5));
                    double size = width * (1 - .86 * f) * (.74 + .45 * Rnd(seed + l));
                    if (l > 0)
                    {
                        double power = strength * (1 - .91 * f * f) * (.22 + .87 * Rnd(seed + l * 4));
                        if (j == 0) Glow(layer, (p.View + last) * .5, size * 1.5, LakeSea, power * 1.35, 51 + 22 * r);
                        else Line(layer, last, p.View, .65 * size, Ice, power);
                    }
                    last = p.View;
                }
            }
            for (int j = 0; j < 12; j++)
            {
                double s = id + j * .791, r = Rnd(s + 4.13), rate = .69 + .43 * Rnd(s + .17);
                double u = (q - .23 * Rnd(s + 1)) / rate;
                if (u <= 0 || u >= 1.14) continue;
                double h = height * rate * rate, v = (drift + (r - .5) * 208) * rate, w = depth + 183 * (Rnd(s + 3) - .5);
                if (u >= 1)
                {
                    Glow(layer, LakeDrop(x, z, 1, h, v, w).View, 18 + 228 * (u - 1), Ice, k * Range(1, 1.02, 1.04, 1.14, u) * .65, 3);
                    continue;
                }
                V p = LakeDrop(x, z, u, h, v, w).View;
                V tail = LakeDrop(x, z, Math.Max(0, u - .008 - .022 * r), h, v, w).View;
                double f = k * Range(0, .09, .76, 1, u) * (.37 + .64 * r);
                Line(layer, tail, p, .68 + r, Ice, f * .72);
                Glow(layer, p, 3 + r * 5, LakeFoam, f * .91, 2.3 + r * 3);
            }
        }

        private void LakeWake(LakeP p, double age, double speed, double gain, int tint = Ice)
        {
            if (age <= 0 || age >= 1.44) return;
            double k = Range(0, .083, .33, 1.44, age) * gain;
            double radius = speed * age * (1 - .23 * age);
            double body = .62 * k * Step(1.2, .42, age);
            V last = new V(), foot = new V();
            // Refract the reflected mountains on the advancing face. The far shore cuts off the back wave.
            for (int i = 0; i <= 86; i++)
            {
                double a = -.32 + (Pi + .64) * i / 86;
                double r = radius * (1 + .037 * Math.Sin(7 * a + age * 4) + .019 * Math.Sin(16 * a - age * 3));
                double z = p.Z + r * Math.Sin(a) * 1.48;
                double chop = .55 + .24 * Math.Sin(a * 13 + 5 * age) + .21 * Math.Cos(a * 31 - 7 * age);
                double f = k * Step(-170, 170, z) * Step(0, 11, i) * Step(86, 75, i);
                LakeP basePoint = new LakeP(p.X + r * Math.Cos(a), 738 + .038 * z, z);
                V bottom = basePoint.View;
                V crest = bottom - new V(0, (4 + 19 * chop) * f * Math.Min(1.36, basePoint.Scale));
                if (i > 0 && f > .015)
                {
                    double v = Math.Min(.99, (bottom.Y + 56 * chop) / 1080);
                    Quad(11, Lake, last, crest, bottom, foot, body, .92 - .28 * chop,
                        Clamp(foot.X / 1920), v, Clamp(bottom.X / 1920), Math.Max(.69, v - .09 * f));
                    Line(12, last, crest, 7 + 6 * chop, LakeSea, .65 * f * chop);
                    Line(12, last, crest, 1.6 + 1.8 * chop, LakeFoam, 1.45 * f * chop * chop);
                    Line(12, foot, bottom, 4.5, tint, .53 * f * chop);
                    if (chop > .46)
                        Glow(12, bottom + new V(0, 8 + 16 * chop), 27 + 32 * chop, tint, .43 * f * chop, 3.1);
                    if (i % 3 != 0)
                    {
                        double jump = Frac(2.6 * age + Rnd(i * 6.71));
                        V tip = crest + new V(34 * Math.Cos(a) * jump, -84 * jump * (1 - jump)) * (chop * f);
                        Glow(12, tip, 6 + 16 * jump, Ice, f * chop * Math.Sin(Pi * jump), 3.2);
                    }
                }
                last = crest; foot = bottom;
            }
        }

        private void LakeImpact(double t, LakeArm b, double fade)
        {
            double age = t - b.Hit;
            if (age < 0 || age > 1.98) return;
            LakeArm at = LakePose(b.Hit, b.Yin);
            LakeP origin = at.At(at.Mark, .52, 1.11);
            // The strike leaves the moving ring. Each streak and its spray share one landing point.
            double flight = (738 + .038 * origin.Z - origin.Y) / 2430;
            double lag = age - flight;
            int color = b.Yin ? Ice : Gold;
            LakeP center = origin + new LakeP(b.Yin ? -85 : 39, 0, b.Yin ? 281 : 212);
            LakeWake(center, lag, b.Yin ? 1080 : 748, fade, color);
            for (int i = 0; i < 11; i++)
            {
                double seed = 7.491 * i + b.Sign * 6, u = i / 5.0 - 1;
                double arrival = flight + Math.Abs(u) * (b.Yin ? .17 : .092) + .031 * Rnd(seed + 17);
                double x = center.X + u * (b.Yin ? 169 : 94), z = center.Z + 263 * Math.Sin(i * 3.55);
                LakeP foot = new LakeP(x, 738 + .038 * z, z);
                double dt = age - arrival;
                if (dt < .11)
                {
                    double q = Clamp(age / arrival), h = q * (.57 + .43 * q);
                    LakeP head = origin + (foot - origin) * h;
                    LakeP tail = origin + (foot - origin) * Math.Max(0, h - .29);
                    double energy = Range(0, .035, arrival, arrival + .043, age);
                    int layer = LakeDepth(head.Z, false) + 1;
                    Line(layer, tail.View, head.View, 4, color, .26 * energy);
                    Line(layer, tail.View, head.View, 1.2, color, 1.26 * energy);
                    Glow(layer, head.View, 12, color, energy);
                    Glow(12, foot.View, 59, color, 1.26 * Pulse(.027, .041, dt), 9);
                }
                double hJet = (b.Yin ? 311 : 129) * (.53 + .69 * Rnd(seed));
                LakeJet(x, z, dt, hJet, u * (b.Yin ? 185 : 374) + (b.Yin ? -168 : 52),
                    247 * Math.Cos(i * 4), seed, .86 * fade);
            }
            // The scar leaves a broken reflection long after the spray has fallen.
            double light = Range(0, .07, .47, 1.73, lag) * fade;
            for (int i = 0; i < 28 && light > 0; i++)
            {
                double v = i / 28.0, z = center.Z + v * 1490;
                double f = .5 + .5 * Math.Sin(i * 5.2 + 9 * age);
                LakeP p = new LakeP(center.X + (23 + 44 * v) * Math.Sin(i * 3.73 + 5 * age), 738 + .038 * z, z);
                Glow(12, p.View, 33 + 99 * f, color, light * (.25 + .86 * f) * (1 - v), 3 + 8 * f);
            }
        }

        private void LakeWaterfall(double t, LakeArm b)
        {
            double fall = Range(.46, 1.49, 2.23, 3.91, t);
            if (fall < .005) return;
            double veil = Range(1.04, 1.68, 1.97, 2.69, t);
            for (int i = 0; i < 495; i++)
            {
                double a = Tau * Rnd(i * 1.007 + 9);
                if (Math.Sin(a) < -.23) continue;
                LakeP p = b.At(a, Rnd(i + 24.35), -1);
                if (p.Y > 737) continue;
                double f = Frac(t * (.78 + .28 * Rnd(i + 72)) + Rnd(i + 176));
                double top = Mix(p.Y + 3, 749, f * f), r = 1.1 * Rnd(i + 50);
                V head = new LakeP(p.X - 7 * f * f, top, p.Z + 2).View;
                V tip = new LakeP(p.X - 11 * f * f, Math.Min(742, top + 98 * r), p.Z + 4).View;
                Line(13, head, tip, .6 + r * .57, LakeAqua, (.27 + r) * fall * .21);
                if (i % 7 == 0) Glow(13, new LakeP(p.X, 740, p.Z).View, 50, LakeAqua, fall * .35, 9);
            }
            if (veil <= 0) return;
            for (int j = 0; j < 84; j++)
            {
                double s = 15.3 * j;
                LakeP p = b.At(.05 + 2.96 * Rnd(s), Rnd(s + 1), -1);
                double drop = 738 + .038 * p.Z - p.Y;
                if (drop < 4) continue;
                double f = Frac(t * 1.56 + Rnd(s + 6)), len = Math.Min(drop, 42 + drop * .65);
                V tip = (p + new LakeP(-16 * f * f, len * f * f, 22 * f)).View;
                double k = veil * Step(0, 53, drop) * (.15 + .36 * Rnd(s + 3));
                Line(13, p.View, tip, 1.2 + 5 * Rnd(s + 2), LakeSea, .55 * k * (1 - f));
                Glow(13, tip, 3.6, Ice, k * Math.Sin(f * Pi) * 1.67, 8);
            }
        }

        private void LakeShock(double t, LakeArm sun)
        {
            double dt = t - LakeQuake, k = Pulse(LakeQuake, .107, t);
            LakeFlare(LakeDepth(sun.Center.Z, false) - 1, sun.Center, k * 2.4, Gold, k);
            if (dt <= 0 || dt >= .65) return;
            // The backlash travels out of the two cuts, along the retreating volleys.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                LakeArm arm = LakePose(LakeQuake, sign > 0);
                LakeP cut = arm.At(arm.Mark, .52, 1.11);
                for (int j = 0; j < 26; j++)
                {
                    double id = j * 7.23 + sign * .72;
                    double q = Clamp((dt - .075 * Rnd(id)) / (.31 + .26 * Rnd(id + 1)));
                    if (q <= 0 || q >= 1) continue;
                    double reach = 1 - (1 - q) * (1 - q);
                    double fan = .19 + .77 * Rnd(id + 3);
                    LakeP velocity = new LakeP(-747 * Math.Cos(fan), sign * 463 * Math.Sin(fan), 1060 * Rnd(id + 5));
                    LakeP head = cut + velocity * reach;
                    LakeP tail = cut + velocity * Math.Max(0, reach - .28 * (1 - q));
                    double power = Range(0, .19, .3, 1, q) * (.29 + .61 * Rnd(id + 2));
                    Line(28, head.View, tail.View, 1.57, arm.Color, power);
                    Line(28, head.View, tail.View, 8, arm.Color, power * .21);
                    Glow(28, head.View, 8, Pale, power);
                }
            }
        }

        private void LakeTide(double t, LakeArm sun, LakeArm moon)
        {
            double fade = Range(.5, .79, 5.66, 6.2, t);
            if (t > .05 && t < 2.4)
            {
                double k = Range(.05, .55, .65, 1.5, t);
                for (int i = -25; i <= 25; i++)
                {
                    double x = 18 * i, h = 44 + 42 * Math.Cos(x * .008 - 4.5 * t);
                    Glow(12, new V(1300 + x, 738 + h), 47, Ice, k * Pulse(0, 343, x) * .54, 14);
                    Glow(12, new V(1300 + x, 748 + 24 * Math.Sin(.004 * x + t * 4)), 45, Ice,
                        Range(0, .65, 1.69, 2.4, t) * Pulse(0, 445, x) * .28, 21);
                }
            }
            if (fade <= 0) return;
            LakeWaterfall(t, moon);
            LakeWake(moon.Center, t - .5, 517, .81 * fade);
            if (t < 3.24)
            {
                for (int i = 0; i < 22; i++)
                {
                    double a = Tau * i / 22, id = 71.1 * i + .33;
                    double lo = .5, hi = 1.72;
                    LakeP p = new LakeP();
                    for (int j = 0; j < 8; j++)
                    {
                        double mid = (lo + hi) * .5;
                        p = LakePose(mid, true).At(a, .42, 0);
                        if (p.Y > 738 + .038 * p.Z) lo = mid;
                        else hi = mid;
                    }
                    LakeJet(p.X, p.Z, t - hi, 107 + 214 * Rnd(id), Math.Cos(a) * (106 + 215 * Rnd(id + 4)),
                        Math.Sin(a) * 212, id, .93 * fade);
                }
            }
            LakeImpact(t, sun, fade);
            LakeImpact(t, moon, fade);
            double dt = t - LakeQuake;
            if (dt <= 0) return;
            LakeWake(LakePose(LakeQuake, false).Center, dt, 1670, 1.18 * fade);
            for (int i = 0; i < 32; i++)
            {
                double a = Tau * i / 32, s = i * 34.72 + 19, x = Math.Cos(a), z = Math.Sin(a);
                double h = (174 + 319 * Rnd(s)) * (1 - .64 * Math.Max(0, z));
                LakeJet(1320 + x * 344, -30 + z * 302, dt - .047 - .12 * Rnd(s + 1) - .078 * Math.Abs(x),
                    h, x * (318 + 209 * Rnd(s + 3)), z * 445, s, .77 * fade);
            }
        }

        private void DrawLake(double t)
        {
            LakeArm sun = LakePose(t, false), moon = LakePose(t, true);
            // Both rings travel past the lower edge before the camera changes direction.
            double shift = (_halfHeight - 540) * (sun.Late ? 1 - Step(17.18, 18.58, t) : Step(6.46, 8.57, t));
            sun.Center.Y += shift;
            moon.Center.Y += shift;
            if (t < 8.56 || (t > 17.17 && t < 20.29))
            {
                LakeRing(t, sun);
                LakeRing(t, moon);
                LakeCore(t, sun);
            }
            if (t < 8.57)
            {
                if (t < 6.2) LakeTide(t, sun, moon);
                if (t > 4.28 && t < 5.42) LakeShock(t, sun);
                for (int i = 0; i < 72; i++) LakeFlight(t, i, i % 2 == 0 ? sun : moon);
                LakeWheel(t);
            }
            if (t < 9.58) LakeFlow(t, sun);
            if (t > 18.4 && t < 20.73)
            {
                LakeCrash(t, moon);
                LakeCrash(t, sun);
            }
        }
    }
}

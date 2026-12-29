using System;

namespace FlyingSwordTrail
{
    // The two sacred rings: one broad bronze ring, one slim jade ring, and the star between them.
    internal sealed partial class HeavenScene
    {
        private struct Hoop
        {
            public P3 Center, U, W, N;    // U and W span the ring, N is its axis
            public double R, Width, H;    // outer radius, radial width, half thickness, metres
            public bool Jade, Lake;
            public double Phase;          // turns the ring in its own plane. The scar sits at this angle.
            public double Wound;          // growth of the scar, 0 to 1
            public double Heat;           // light running through the whole engraving
            public double Hit;            // seconds since the last blow, a wave of light runs away from the scar
            public double HitPower;
            public double Spall;          // the notch opens before the entire rim gives way
            public double Burst;          // the remaining arc shatters when the point passes through
            public double Light;
            public P3 Key;
            public P3 Flash; public double FlashPower, FlashReach;
            public int Color { get { return Jade ? Ice : Gold; } }
            public P3 Radial(double a) { return U * Math.Cos(a) + W * Math.Sin(a); }
            public P3 At(double a, double rim, double h) { return Center + Radial(a) * (R - Width * rim) + N * (H * h); }

            // The crack travels both ways around the rim. The point finishes the unbroken arc.
            public double SinceBreak(double arc)
            {
                double span = Math.Max(0, Math.Abs(arc) - .2);
                return Math.Max(Spall - (Jade ? .176 : .171) * span, Burst - (Jade ? .05 : .065) * span);
            }

            // yaw and pitch of the axis, then a roll inside the plane. All zero: the ring faces the viewer.
            public void Pose(double yaw, double pitch, double roll)
            {
                N = new P3(Math.Sin(yaw) * Math.Cos(pitch), Math.Sin(pitch), -Math.Cos(yaw) * Math.Cos(pitch));
                U = Math.Abs(N.Y) > .999 ? new P3(1, 0, 0) : Up.Cross(N).Unit * -1;
                W = N.Cross(U);
                if (roll == 0) return;
                U = U.Turn(N, roll); W = W.Turn(N, roll);
            }
        }

        // Cross section: across the ring from the outer rim (0) to the inner rim (1), and along the axis.
        private static readonly double[] HoopRim = { 0, .052, .948, 1, 1, 0, 0 };
        private static readonly double[] HoopLift = { .72, 1.08, 1.08, .69, -.76, -.76, .72 };
        private static readonly double[] HoopV0 = { .01, 0, .926, .01, 0, 0 }, HoopV1 = { .071, 1, .99, .5, 1, 1 };
        private readonly P3[] _hoopA = new P3[7], _hoopB = new P3[7];

        // Near parts of both rings must cover far parts of either one. b is the first of 2 x 9 layers.
        private const int HoopSlices = 9;
        private double _hoopFar, _hoopSpan;
        private int _hoopLayer;
        private void SortHoops(int layer, P3 center, double radius)
        {
            _hoopLayer = layer; _hoopFar = Far(center) + radius; _hoopSpan = 2 * radius;
        }
        private int HoopLayer(P3 p)
        {
            return _hoopLayer + 2 * (int)(Clamp((_hoopFar - Far(p)) / _hoopSpan) * (HoopSlices - .001));
        }

        private static readonly int[] BronzeCuts = { 0, 7, 17, 25, 36, 44, 54, 61, 72, 80, 91, 99, 109, 117, 126 };
        private static readonly int[] JadeCuts = { 0, 9, 16, 27, 35, 46, 54, 62, 73, 81, 92, 100, 111, 119, 132 };

        private void DrawHoop(Hoop b)
        {
            int perRepeat = b.Jade ? 12 : 18, steps = b.Jade ? 132 : 126;
            int[] cuts = b.Jade ? JadeCuts : BronzeCuts;
            for (int c = 1; c < cuts.Length; c++)
            {
                double middle = (cuts[c - 1] + cuts[c]) * .5 * Tau / steps + b.Phase, arc = Math.IEEERemainder(middle - b.Phase, Tau);
                double age = b.SinceBreak(arc);
                Hoop piece = b;
                double size = 1;
                if (age > 0) Throw(ref piece, middle, arc, age, c + (b.Jade ? 40 : 0), out size);
                if (size < .02) continue;
                P3[] left = _hoopA, right = _hoopB;
                // Broken ends are slanted. Both sides of one crack share the same slant.
                double slant0 = Slant(b, c - 1), slant1 = Slant(b, c == cuts.Length - 1 ? 0 : c);
                Section(piece, cuts[c - 1] * Tau / steps + b.Phase, slant0, left);
                if (age > 0) Fracture(piece, left, true, age, size);
                for (int n = cuts[c - 1]; n < cuts[c]; n++)
                {
                    double a = (n + 1) * Tau / steps + b.Phase;
                    double end = (n + 1.0 - cuts[c - 1]) / (cuts[c] - cuts[c - 1]);
                    Section(piece, a, Mix(slant0, slant1, end), right);
                    double u0 = n % perRepeat / (double)perRepeat, u1 = u0 + 1.0 / perRepeat;
                    Band(piece, left, right, a - Pi / steps, u0, u1, age);
                    P3[] t = left; left = right; right = t;
                }
                if (age > 0) Fracture(piece, left, false, age, size);
            }
            if (b.Wound > 0 && b.Spall <= 0 && b.Burst <= 0) Scar(b);
        }

        // The two ends of a broken piece share one rigid motion about the middle of the piece.
        private void Throw(ref Hoop piece, double middle, double arc, double age, int seed, out double size)
        {
            P3 radial = piece.Radial(middle), start = piece.Center + radial * (piece.R - piece.Width * .5);
            P3 axis = new P3(Rnd(seed) - .43, Rnd(seed + 21) - .48, Rnd(seed + 57) - .5).Unit;
            double turn = age * (1.4 + 5 * Rnd(seed + .57)), speed = piece.R * (1.1 + 1.9 * Rnd(seed + 11));
            P3 move = radial * (speed * age) + piece.N * (piece.R * (Rnd(seed + 3) - .25) * 1.5 * age)
                + new P3(0, piece.R * (.9 * age * Rnd(seed + 7) - 1.35 * age * age), 0);
            // The two lips of the old scar fly apart before the rest of the hoop breaks.
            double split = Math.Sign(arc) * piece.R * .24 * Step(0, .12, age) * Step(.94, .22, Math.Abs(arc));
            move += piece.N.Cross(radial) * split;
            piece.U = piece.U.Turn(axis, turn); piece.W = piece.W.Turn(axis, turn); piece.N = piece.N.Turn(axis, turn);
            piece.Center = start + move - piece.Radial(middle) * (piece.R - piece.Width * .5);
            size = 1;
        }

        private static double Slant(Hoop b, int crack)
        {
            return b.Spall <= 0 && b.Burst <= 0 ? 0 : (Rnd(crack * 3.7 + (b.Jade ? 9 : 2)) - .5) * (b.Jade ? 1.5 : 1.1) * b.Width / b.R;
        }

        private static void Section(Hoop piece, double a, double slant, P3[] edge)
        {
            for (int j = 0; j < 6; j++) edge[j] = piece.At(a + slant * (HoopRim[j] - .5 + .35 * HoopLift[j]), HoopRim[j], HoopLift[j]);
            edge[6] = edge[0];
        }

        private void Band(Hoop b, P3[] left, P3[] right, double angle, double u0, double u1, double age)
        {
            P3 mid = (left[1] + right[2]) * .5, radial = b.Radial(angle), eye = (_eye - mid).Unit;
            int layer = HoopLayer(mid);
            double tex = (b.Jade ? .5 : 0) + .013, delta = Math.Abs(Math.IEEERemainder(angle - b.Phase, Tau));
            double heat = b.Heat;
            if (b.HitPower > 0) heat += b.HitPower * Pulse(b.Hit * (b.Jade ? 7.4 : 5.2), .30, delta) * Step(1.1, .1, b.Hit);
            if (b.Wound > 0) heat += .30 * b.Wound * Pulse(0, .16, delta);
            for (int j = 0; j < 6; j++)
            {
                double dr = -(HoopRim[j + 1] - HoopRim[j]) * b.Width, dh = (HoopLift[j + 1] - HoopLift[j]) * b.H;
                P3 n = (radial * -dh + b.N * dr).Unit;
                if (j == 1) n = b.N;
                else if (j == 4) n = -b.N;
                else if (n.Dot((left[j] + right[j + 1]) * .5 - (b.Center + radial * (b.R - b.Width * .5))) < 0) n = -n;
                P3 toEye = _eye - left[j];
                if (n.Dot(toEye) <= 0) continue;
                V va, vp, vq, vd;
                P3 a = left[j], p = right[j], q = right[j + 1], d0 = left[j + 1];
                if (b.Lake)
                {
                    // Submerged facets stop at the waterline, including the underside of a tilted rim.
                    if (a.Y <= 0 && p.Y <= 0 && q.Y <= 0 && d0.Y <= 0) continue;
                    a.Y = Math.Max(0, a.Y); p.Y = Math.Max(0, p.Y);
                    q.Y = Math.Max(0, q.Y); d0.Y = Math.Max(0, d0.Y);
                }
                if (!See(a, out va) || !See(p, out vp) || !See(q, out vq) || !See(d0, out vd)) continue;
                P3 half = (eye + b.Key).Unit;
                double rim = 1 - Math.Abs(n.Dot(eye)), spec = Math.Pow(Math.Max(0, n.Dot(half)), 26);
                double light = b.Light * (.24 + .66 * Math.Max(0, n.Dot(b.Key)) + .26 * rim * rim + .55 * spec) + .42 * heat;
                if (b.FlashPower > 0)
                {
                    P3 d = b.Flash - mid;
                    double r = d.Length / b.FlashReach;
                    light += b.FlashPower * (.4 + .6 * Math.Max(0, n.Dot(d.Unit))) / (1 + 7 * r * r);
                }
                Quad(layer, _art.Relief, va, vp, vq, vd, 1, Clamp(light), u0, tex + .475 * HoopV0[j], u1, tex + .475 * HoopV1[j]);
                if (j != 1) continue;
                double w = Px(mid) * b.Width, shine = b.Light * (.20 + .9 * spec + .30 * rim) + .9 * heat;
                Line(layer + 1, Mix(va, vd, .05), Mix(vp, vq, .05), Math.Max(.7, w * .012), b.Jade ? Ice : Gold, shine);
                Line(layer + 1, Mix(va, vd, .95), Mix(vp, vq, .95), Math.Max(.7, w * .010), b.Jade ? Ice : Gold, shine * .7);
                if (heat > .06) Glow(layer + 1, (va + vq) * .5, w * .62, b.Color, heat * .30);
            }
        }

        private void Fracture(Hoop b, P3[] edge, bool start, double age, double size)
        {
            P3 n = (edge[3] - edge[0]).Cross(edge[4] - edge[0]);
            if ((start ? -1 : 1) * n.Dot(_eye - edge[0]) <= 0) { if (Math.Abs(n.Dot((_eye - edge[0]).Unit)) < 1e-6) return; }
            V p, q, r, s;
            if (!See(edge[0], out p) || !See(edge[3], out q) || !See(edge[4], out r) || !See(edge[5], out s)) return;
            int layer = HoopLayer(edge[0]);
            int vein = b.Jade ? Ice : 0xff5721;
            double v = b.Jade ? .513 : .013, hot = Math.Exp(-1.6 * age);
            Quad(layer, _art.Relief, p, q, r, s, 1, b.Jade ? .35 + .3 * hot : .12 + .14 * hot, .24, v, .41, v + .47);
            double w = Px(edge[0]) * b.H;
            // Spray and sparks follow the moving front of the fracture.
            if (start && age < .13 && w < 490)
            {
                V at = (p + r) * .5;
                double fire = Range(0, .027, .053, .13, age);
                double reach = Math.Min(740, w * (3.3 + 64 * age));
                double tilt = Math.Atan2(at.Y - 566, at.X - 960);
                if (b.Jade)
                    Tile2(layer + 1, _art.Spray, 2, 2, 2, at, reach, reach, tilt + Pi / 4, .80 * fire);
                else
                {
                    Glow(layer + 1, at, .52 * reach, vein, .76 * fire);
                    for (int spark = 0; spark < 28; spark++)
                    {
                        V v1 = D(tilt + 2.4 * (Rnd(spark + 3.2) - .5));
                        V v2 = at + v1 * (reach * (age * 5 + .32) * Rnd(spark + 1.6));
                        Line(layer + 1, v2, v2 - v1 * (.12 * reach), 2.4, spark % 3 == 1 ? Pale : Amber, 1.45 * fire);
                    }
                }
            }
            // Molten veins in the broken face.
            V prev = (p + s) * .5;
            for (int i = 1; i <= 5; i++)
            {
                V next = Mix(Mix(p, q, i / 5.0), Mix(s, r, i / 5.0), .5 + (i == 5 ? 0 : .19 * (Rnd(i * 7.3 + b.R + (start ? 0 : 1.72)) - .5)));
                Line(layer + 1, prev, next, w * .29, vein, .84 * hot);
                Line(layer + 1, prev, next, Math.Max(1, w * .073), b.Jade ? White : Gold, 1.35 * hot);
                prev = next;
            }
            Line(layer + 1, p, q, Math.Max(1, w * .06), vein, 1.24 * hot);
            Glow(layer + 1, (p + r) * .5, w * 2.6, vein, .36 * hot);
        }

        // A notch hammered through the relief, with cracks that follow the engraving.
        private void Scar(Hoop b)
        {
            double cut = b.Wound, radius = b.R - b.Width * .5, depth = (b.Jade ? 2.1 : 3.0) * cut * (b.Width / 22) / radius;
            P3 middle = b.At(b.Phase, .5, 1.1);
            int layer = HoopLayer(middle) + 1;
            double px = Px(middle) * b.Width, glow = .55 + .45 * b.Wound + 1.2 * b.HitPower * Step(.5, 0, b.Hit) + b.Heat;
            P3 prev = b.At(b.Phase, 0, 1.1), l0 = b.At(b.Phase - depth, 0, 1.1), r0 = b.At(b.Phase + depth, 0, 1.1);
            for (int j = 1; j <= 9; j++)
            {
                double r = j / 9.0;
                if (r > .15 + cut) break;
                double a = b.Phase + depth * (Rnd(j + (b.Jade ? 7.7 : 1.3)) - .5) * 1.5, width = depth * (.5 + .8 * Rnd(7.63 * j)) * (j == 9 ? .3 : 1);
                P3 p = b.At(a, r, 1.1), l1 = b.At(a - width, r, 1.1), r1 = b.At(a + width, r, 1.1);
                Quad(layer - 1, _art.Relief, At(l0), At(l1), At(r1), At(r0), 1, .04, .21, .54, .29, .69);
                Line(layer, At(prev), At(p), px * .085, b.Color, .60 * glow);
                Line(layer, At(prev), At(p), Math.Max(1.2, px * .026), b.Jade ? White : Pale, 1.7 * glow);
                if (j == 3 || j == 5 || j == 7)
                {
                    int side = j == 5 ? 1 : -1;
                    double span = side * (b.Jade ? 1.7 : 1.15) * b.Width * (j == 5 ? .8 : 1.1) / radius * cut;
                    P3 root = p;
                    for (int n = 1; n <= 8; n++)
                    {
                        double u = n / 8.0;
                        P3 tip = b.At(a + span * u, r + .24 * u * (j == 3 ? -1 : 1) + .07 * (Rnd(j * 31 + n) - .5), 1.1);
                        double k = glow * (1.1 - .9 * u);
                        Line(layer, At(root), At(tip), px * (.05 - .035 * u), b.Color, .7 * k);
                        Line(layer, At(root), At(tip), Math.Max(.8, px * (.015 - .009 * u)), Pale, 1.4 * k);
                        root = tip;
                    }
                }
                prev = p; l0 = l1; r0 = r1;
            }
            Glow(layer, At(middle), px * .55, b.Color, .32 * glow);
        }

        // The star: a black hole in the picture with a burning rim.
        private void Star(int layer, P3 center, double radius, double power)
        {
            V p;
            if (!See(center, out p)) return;
            double r = Px(center) * radius;
            Glow(layer, p, r * 5.2, Gold, .55 * power);
            Glow(layer, p, r * 2.3, Pale, 1.25 * power);
            V prev = p + new V(r, 0);
            for (int i = 1; i <= 64; i++)
            {
                double a = Tau * i / 64, hot = .5 + .5 * Math.Cos(a + .84);
                V next = p + D(a) * r;
                Quad(layer, _art.Relief, p, prev, next, p, 1, 0, .1, .1, .2, .2);
                V near = p + (prev - p) * .76, far = p + (next - p) * .76;
                Quad(layer, _art.Relief, prev, next, far, near, .53, .08 + .23 * hot, .27, .25, .29, .4);
                Line(layer + 1, prev, next, Math.Max(.8, r * (.024 + .06 * hot)), Pale, (.42 + hot) * power);
                Line(layer + 1, prev, next, .22 * r, Amber, (.06 + .29 * hot * hot) * power);
                prev = next;
            }
            for (int i = 0; i < 50; i++)
            {
                double a = Tau * i / 50, b = a + Tau / 50;
                V q = p + new V(Math.Cos(a), .26 * Math.Sin(a) - .23 * Math.Cos(a)) * (1.73 * r);
                V end = p + new V(Math.Cos(b), .26 * Math.Sin(b) - .23 * Math.Cos(b)) * (1.73 * r);
                if (Math.Sin(a) < 0 && (q - p).Length < r) continue;
                Line(layer + 1, q, end, r * .045, Gold, (.25 + .35 * Math.Sin(a)) * power);
                Line(layer + 1, q, end, r * .19, Amber, .14 * power);
            }
        }
    }
}

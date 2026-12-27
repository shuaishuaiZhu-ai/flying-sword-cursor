using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    // The last strike: silence, the fall, the star that holds for a moment, and the world cut in two.
    internal sealed partial class HeavenScene
    {
        private const double Heave = Fall + .04;
        private const double Loose = Fall + .17;
        private const double DiveCut = 33.755;
        private const double JadeContact = 34.40;
        private const double JadeHeight = 74, BronzeHeight = 46;
        private const double BronzeContact = JadeContact + 1.0 / 6;
        private const double JadeSplit = JadeContact - .235, BronzeSplit = BronzeContact - .115;
        private const double JadeBreak = JadeContact + 1.0 / 30, BronzeBreak = BronzeContact + 1.0 / 30;
        private const double Through = Pierce - .10;
        private static readonly V[] CleaveBlows =
        {
            new V(Loose, .42), new V(JadeContact, .58), new V(JadeBreak, .36), new V(BronzeBreak, .46),
            new V(Pierce, 3.2), new V(Pierce + Slip, .78)
        };

        private void Cleave(double age)
        {
            if (age < Heave)
            {
                HoldFrame(age - Fall);
                Colossus b = HoldPose();
                LiveEdge(b, age, 0);
                BeyondHorizon(b, age);
            }
            else if (age < DiveCut) Drop(age);
            // Hand off at the same point on the falling blade at either refresh rate.
            else if (age < Pierce - 1.0 / 120) Strike(age);
            else
            {
                if (age >= Pierce + Slip) Dawn(age);
                if (age < Pierce + 1.28) Split(age);
            }
        }

        // ------------------------------------------------------------------ the fall

        private void Drop(double age)
        {
            Colossus b = HoldPose();
            P3 normal = b.Face;
            if (normal.Dot(_eye - b.Tip) < 0) normal = -normal;
            double fall = Math.Max(0, age - Loose), lift = Step(Heave, Loose - .05, age);
            double run = fall / (DiveCut - Loose), close = Step(.02, .94, run);
            double down = 775 * run * run - 46 * lift;
            P3 eye = _eye - b.Axis * (280 * run * run) + normal * (26 * lift * (1 - close) - 242 * close);
            P3 look = Mix((new P3(0, 500, 0) - _eye).Unit, -normal, close).Unit;
            Aim(eye, eye + look * 100, 66 - 22 * close, .045 * close);
            b.Tip -= b.Axis * down;
            b.Top += Math.Max(0, down) / b.W;
            b.Edge = 1 + .33 * lift;

            // The ring of fire that bursts out of the place where the sword leaves the clouds.
            double open = Math.Max(0, age - Loose + .05), r = 260 + 3600 * (1 - Math.Exp(-5.5 * open)), hot = Step(0, .04, open);
            Dim(0, 1);
            LampRing(300, 420, .30 + 1.1 * hot * Math.Exp(-6 * open));
            LampRing(r, 170 + .20 * r, 1.25 * hot * Math.Exp(-1.3 * open));
            Storm(2, .02 * (age - Ascent), .20 + .5 * hot * Math.Exp(-3 * open), 1);
            if (hot > 0)
            {
                double fire = hot * Math.Exp(-1.1 * open);
                Rift(5, _art.Rift, r, 60 + .17 * r, 0, Tau, age * .9, delegate(double a) { return fire; });
                Rift(5, _art.Thunder, r * .74, 40 + .11 * r, 0, Tau, 2 - age * 1.3, delegate(double a) { return fire * .8; });
            }
            Peaks(20, 150, .5 + .5 * hot * Math.Exp(-2.4 * open), -260);
            Flank(b, age, lift);
            BeyondHorizon(b, age);
        }

        // Tall windows see both the base of the mountains and the opening in the clouds.
        private void BeyondHorizon(Colossus b, double age)
        {
            double y = Afar(0, 0).Y + 50;
            if (y < Bottom)
            {
                double h = Math.Max((RightEdge - Left + 16) * 941 / 1672, (Bottom - y + 8) / .36);
                double w = h * 1672 / 941;
                double light = .26 + .32 * Step(Loose - .04, Loose + .12, age);
                Quad(18, _art.Whole, new V(960 - w / 2, y), new V(960 + w / 2, y),
                    new V(960 + w / 2, y + .36 * h), new V(960 - w / 2, y + .36 * h), 1, light, 0, .64, 1, 1);
            }
            P3 lip = b.At(b.Top, 0, 0);
            V at;
            if (!See(lip, out at) || at.Y < Top - 350) return;
            double size = Px(lip) * b.W;
            for (int i = -1; i <= 1; i++)
            {
                double curl = .04 * Math.Sin(age * 4 + i);
                Tile2(37, _art.Shreds, 3, 3, i == 0 ? 4 : i < 0 ? 0 : 7,
                    at + new V((.72 * i + curl) * size, (-.30 + .08 * i) * size), 2.24 * size, 1.26 * size,
                    curl + .17 * i, 1, .21 + .16 * Step(Loose - .04, Loose + .12, age));
            }
        }

        private void Flank(Colossus b, double age, double heat)
        {
            Steel(30, b);
            for (int k = 0; k < 10; k++)
                Rune(33, b, k, 1.15 + .08 * Math.Sin(9 * (age - Fall) + k) + .23 * heat);
            LiveEdge(b, age, heat);
            double rush = Range(Loose, DiveCut - .11, DiveCut + .085, DiveCut + .25, age);
            if (rush <= 0) return;
            // The outer edges go past both sides of the lens. The discharge follows the spine.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                V last = new V();
                for (int j = 0; j <= 8; j++)
                {
                    double u = 1.2 + .20 * j;
                    SectionAt row = SectionAtBlade(u);
                    double x = row.Center + sign * (row.Spine + .032 * Math.Sin(age * 20 + j * 2 + sign));
                    V p;
                    if (!See(b.At(u, x, row.Height(x) + .008), out p)) break;
                    if (j > 0 && p.Y < Bottom + 100 && last.Y > Top - 100)
                        Bolt(36, last, p, 114, 5.2, j + sign * 22, age, rush * .83, Gold);
                    last = p;
                }
            }
            for (int i = 0; i < 46; i++)
            {
                double a = Frac(Rnd(i + .8) + (age - Loose) * (2 + 2 * Rnd(i + 3.1)));
                double x = 960 + (i % 2 == 0 ? -1 : 1) * (135 + _halfWidth * Rnd(i + 9.7));
                V p = new V(x, Mix(Top - 400, Bottom + 250, a));
                V d = D(Pi * .5 - .045) * (120 + 420 * Rnd(i + .3));
                Line(35, p - d, p, 1 + 3 * Rnd(i), Pale, rush * .6);
                Glow(35, p, 9, Gold, rush);
            }
        }

        private void LiveEdge(Colossus b, double age, double heat)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                V last = new V();
                for (int i = 0; i <= 8; i++)
                {
                    double u = Math.Min(b.Top, 4) * i / 8;
                    double x = Outline(u, side > 0) + side * Step(0, .4, u) * (.036 + .035 * Math.Sin(u * 12 + age * 15 + side));
                    V p;
                    if (!See(b.At(u, x, 0), out p)) break;
                    if (i > 0 && Math.Max(last.Y, p.Y) > Top - 120 && Math.Min(last.Y, p.Y) < Bottom + 120)
                        Bolt(36, last, p, 55 + 35 * heat, 3.8 + 2 * heat, i + side * 17, age, .85 + .36 * heat, Gold);
                    last = p;
                }
            }
        }

        // ------------------------------------------------------------------ the star

        private static readonly P3 Core = new P3(0, 30, 0);

        private void Strike(double age)
        {
            // Cut on the passing blade. The lake camera sees the point come down from above.
            double t = age - JadeContact, open = Step(DiveCut - .04, DiveCut + .218, age);
            double press = Step(JadeContact, Through, age), drive = Step(JadeContact + .17, Pierce + .08, age);
            double after = Math.Max(0, age - Through);
            // Show the two old wounds before the rings turn to face the falling sword.
            double brace = Step(-.045, -.47, t);
            double lean = .68 + .27 * press - .43 * drive;
            P3 axis = new P3(0, Math.Cos(lean), -Math.Sin(lean));
            P3 center = Core + Up * (33 * brace);
            double ward = Step(-.585, -.14, t);
            P3 pivot = center + Up * (40 - 51 * press);
            P3 star = pivot - Up * (41 * ward * (1 - press));
            double outer = Clamp(t / (BronzeContact - JadeContact)), inner = Clamp((age - BronzeContact) / (Through - BronzeContact));
            // Each ring braces the point for one beat. Both planes intersect the same blade axis.
            double gap = JadeHeight - (JadeHeight - BronzeHeight) * outer * (.28 + .72 * outer)
                - BronzeHeight * inner * (.34 + .66 * inner);
            // Leave room to see the target. Start the dive before the rings finish turning.
            double before = Math.Max(0, -t);
            double approach = 80 * (1 - Math.Exp(-600.0 / 80 * before)) + 553 * before * before * before;
            // Start inside the upper edge of the lake shot. The tip must keep descending through the cut.
            double entry = Math.Max(0, before - .4);
            approach -= 1000 * entry * entry;
            // The point meets an upwelling from the jade rim before reaching its plane.
            approach *= 1 - .58 * Step(-.366, -.208, t);
            // At Through the point and the star occupy the same place in space.
            double distance = approach + Mix(13, gap, ward) - after * (345 + 5400 * after);
            const double width = 151;
            P3 tip = star + axis * distance;
            double orbit = .50 - .15 * (1 - open) - .24 * brace - .86 * Step(-.12, .30, t) + .36 * Step(.30, Through - JadeContact, t);
            double radius = 298 + 41 * (1 - open) + 92 * brace - 70 * press - 117 * drive;
            P3 eye = center + new P3(Math.Sin(orbit) * radius, 145 - 72 * brace - 110 * Step(-.12, .40, t) - 43 * drive, -Math.Cos(orbit) * radius);
            P3 ahead = (center + Up * (45 + 14 * brace - 32 * press - 20 * ward * (1 - press) - 35 * Step(0, .103, after)) - eye).Unit;
            Aim(eye, eye + ahead * 100, 44 - 3 * open + 9 * drive, .24 * orbit);

            Water(t, open, orbit, press, drive);
            double crown = Range(.122, .198, .32, .465, t);
            if (crown > 0)
            {
                double reach = 75 + 4630 * (t - .122);
                V seat = At(star);
                for (int side = -1; side <= 1; side += 2)
                {
                    V crest = seat + new V(side * reach * .75, reach * .21);
                    double size = 275 + reach * 1.52;
                    Tile2(5, _art.Spray, 2, 2, side > 0 ? 0 : 2, crest, size, .79 * size,
                        side > 0 ? .09 : -1.62, crown * .82);
                }
                Sprite(5, _art.Ripples, At(star), 2.68 * reach, 1.18 * reach, orbit * .18, .95 * crown);
            }
            Hoop b = new Hoop { R = 100, Width = 33, H = 8, Light = 1, Phase = 2.11 + 1.19 * brace, Wound = 1, Key = new P3(-.5, .7, -.5).Unit, Flash = star, FlashReach = 110 };
            b.Center = Mix(pivot, star + axis * BronzeHeight, ward);
            double braceBronze = Range(-.062, .04, .073, .16, t);
            double braceJade = Range(-.22, -.125, -.094, .018, t);
            b.Pose(.22 + .20 * brace, 1.52 - 1.07 * brace - .32 * ward - .16 * press + .123 * braceBronze, .04 * brace);
            b.Heat = .10 + .12 * press; b.Hit = Math.Max(0, age - BronzeContact); b.HitPower = .62 - .40 * brace; b.FlashPower = .55 + .35 * press;
            Hoop y = b; y.Jade = true; y.R = 137; y.Width = 18; y.H = 6; y.Phase = .30 - 1.24 * brace;
            y.Hit = Math.Max(0, t);
            y.Center = Mix(pivot, star + axis * JadeHeight, ward);
            y.Pose(-.64 + .20 * brace, 1.42 - .36 * brace - .08 * ward + .13 * press - .105 * braceJade, .05 - .11 * brace);
            y.Burst = (age - JadeBreak) * (.57 + .93 * Step(.017, .184, t));
            b.Burst = (age - BronzeBreak) * (.67 + .83 * Step(.016, .18, age - BronzeContact));
            y.Spall = (age - JadeSplit) * 1.14;
            b.Spall = (age - BronzeSplit) * 1.07;
            Resist(ref y, tip, t);
            Resist(ref b, tip, age - BronzeContact);
            double dim = Step(-.074, .053, age - BronzeSplit);
            b.Light *= 1 - .31 * dim;
            b.Heat *= 1 - .62 * dim;
            b.HitPower *= 1 - .65 * dim;
            b.FlashPower *= 1 - .60 * dim;
            SortHoops(8, star, 170);
            DrawHoop(y); DrawHoop(b);
            Flecks(y, JadeCuts);
            Flecks(b, BronzeCuts);

            Colossus s = new Colossus
            {
                Tip = tip, Axis = axis, Side = new P3(1, 0, 0),
                W = width, Top = 4.5, Shine = .8, Edge = 1.33, Key = new P3(-.45, .35, -.82).Unit, Flash = star, FlashPower = .8 * open, FlashReach = 90
            };
            V c = At(star);
            // The same discharge that repelled the first volley now meets the point.
            if (t > -.45 && t < -.09)
            {
                double arc = Range(-.45, -.32, -.21, -.092, t);
                double ice = arc * Step(.047, .005, y.Spall);
                V left = At(b.At(b.Phase, .5, 1.1)), right = At(y.At(y.Phase, .5, 1.1));
                Bolt(27, c, left, 53, 4.0, 17, age, arc, Gold);
                Bolt(27, c, right, 49, 4.2, 8, age, ice, Ice);
                double stop = Range(-.34, -.204, -.152, -.09, t);
                V head = At(tip);
                Bolt(27, c, head, 92, 5.4, 25, age, stop, Pale);
                Glow(28, c, 335, Gold, stop * .64);
                Glow(38, head, 132, Pale, stop);
                Glow(27, left, 135, Gold, arc * 1.47);
                Glow(27, right, 135, Ice, ice * 1.47);
            }
            if (age > JadeSplit - .16)
            {
                BreakScar(y, At(y.Center), age - JadeBreak, age - JadeSplit);
                BreakScar(b, At(b.Center), age - BronzeBreak, age - BronzeSplit);
            }
            double burn = Step(.332, .394, t), power = burn * (.35 + .65 * press);
            double radiusPx = Px(star) * 14 * (1 - .2 * press);
            Glow(28, c, 390 + 340 * drive, Gold, power * .56);
            Glow(28, c, 340 + 1000 * press, Pale, power, 10 + 28 * drive, orbit * .17);
            if (after < .017)
                Star(29, star, 14 * (1 - .2 * press), .88 + .23 * press);
            else
            {
                // The point leaves a widening gap between two solid, incandescent faces.
                double split = Step(.017, .12, after);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    V cut = c + new V(sign * 370 * split, (29 * sign - 65) * split);
                    StarHalf(29, cut, radiusPx, sign, (.28 - .42 * sign) * split, age);
                }
            }
            if (burn > 0)
            {
                if (after < .017)
                {
                    // Hold the branches still in the core as the point drives the fault down.
                    double crack = Step(.335, .455, t);
                    V root = c - new V(0, radiusPx * (1 - Step(.375, .462, t)));
                    for (int i = 0; i < 5; i++)
                    {
                        V d = D(1.32 + Tau * i / 5 + orbit);
                        V end = c + d * radiusPx;
                        V joint = Mix(root, end, .57) + d.Perp * (radiusPx * .12 * (Rnd(i) - .5));
                        double k = Step(.14 * Rnd(i + 8), 1, crack);
                        V front = Mix(root, joint, Clamp(k * 2));
                        Bolt(29, root, front, 11, 2.3, 23 + i, 0, k, Gold);
                        if (k <= .5) continue;
                        V lip = Mix(joint, end, k * 2 - 1);
                        Bolt(29, joint, lip, 9, 1.7, 43 + i, 0, k, Pale);
                        Line(29, joint, lip, 7, Amber, .29 * k);
                        Bolt(29, joint, joint + d.Perp * (.32 * radiusPx * (2 * k - 1)), 6, 1.2, 53 + i, 0, .76 * k, Gold);
                    }
                }
                double breakOut = Step(0, .08, after);
                Tile2(28, _art.Impact, 2, 2, 3, c, 620 + 1300 * press, 440 + 460 * press, orbit, power * .9);
                for (int i = 0; i < 7; i++)
                {
                    V d = D(i * Tau / 7 + .14 * Math.Sin(16 * t + i));
                    V root = c + d * radiusPx;
                    double reach = (75 + 175 * Rnd(i + 7)) * (.32 + drive + breakOut);
                    Bolt(29, root, root + d * reach, .5 * reach, 2.7 + drive, i + 82, age, power, Gold);
                    Glow(29, root, 30 + 40 * drive, Pale, power * .7);
                }
            }
            Flank(s, age, 1);
            Shards(age, y, b);
            Wall(41, -1, Step(.125, .504, t), t, .95);
            Wall(39, 1, Step(.186, .564, t), t, .85);
            if (after > 0)
            {
                double flare = Step(.043, .11, after);
                V point = At(tip);
                Glow(46, point, 110 + 270 * flare, Pale, .81 * flare);
                Glow(46, point, 1280 * flare, Gold, .93 * flare, 9 + 30 * flare);
                Tile2(45, _art.Impact, 2, 2, 1, point, 2050 * flare, 1130 * flare, 0, .63 * flare);
                Glow(46, c, 380 * flare, Gold, .78 * flare, 940 * flare);
            }
        }

        // Each rim casts its own element up against the point. The crest folds in, then races back to the scar.
        private void Resist(ref Hoop rim, P3 tip, double t)
        {
            double start = rim.Jade ? -.328 : -.184;
            double rise = Step(start, start * .60, t);
            double force = rise * Step(.046, -.028, t);
            if (force <= 0) return;
            double back = Step(start * .43, .048, t);
            double radius = Mix(.92, .08, rise) + .74 * back;
            V head = At(tip);
            rim.Heat += force * .41;
            rim.Hit = Mix(rim.Hit, (t - start) * (rim.Jade ? 1.84 : 4.03), Step(.075, .028, t));
            rim.HitPower *= 1 + .75 * force;
            const int cols = 21, rows = 10;
            for (int k = 0; k < 4; k++)
            {
                int g = Grid(26, rim.Jade ? _art.Wake : _art.Thunder, cols + 1, rows + 1, force * (rim.Jade ? .88 : .60));
                for (int i = 0; i <= cols; i++)
                {
                    double u = i / (double)cols, a = Tau * (k + u) / 4 + (rim.Jade ? 4.2 : -6.3) * t;
                    double intact = Step(.079, .001, rim.SinceBreak(Math.IEEERemainder(a - rim.Phase, Tau)));
                    double wave = .084 * Math.Sin(7 * a - t * 18) + .064 * Math.Cos(14 * a + 13 * t);
                    P3 edge = Mix(tip, rim.At(a, .97, 1.02), intact);
                    for (int j = 0; j <= rows; j++)
                    {
                        double r = j / (double)rows;
                        double v = Clamp(.52 + (r - radius - wave) * .76);
                        double arch = Math.Sin(Pi * r) * ((17 - 24 * back) + 37 * wave);
                        P3 p = Mix(tip, edge, r) + rim.N * (arch * intact);
                        double fade = Step(0, .085, r) * Step(1, .89, r) * Step(1, .82, v) * Step(0, .14, v);
                        Node(g + j * (cols + 1) + i, At(p), u, v, fade);
                    }
                }
            }
            double hold = force * rise;
            Glow(28, head, 445, rim.Color, .70 * hold, 95);
            Glow(38, head, 76, White, .68 * hold);
            V fault = At(rim.At(rim.Phase, .5, 1.1));
            Bolt(27, fault, Mix(fault, head, rise), 60, 4.4, rim.Jade ? 38 : 64, t * 1.7, force * 1.32 * Step(.068, .006, rim.Spall), rim.Color);
            for (int i = 0; i < 5; i++)
            {
                double a = rim.Phase + (i + 1 + .53 * (Rnd(i + 3.1) - .5)) * Tau / 6;
                if (rim.SinceBreak(Math.IEEERemainder(a - rim.Phase, Tau)) > 0) continue;
                V lip = At(rim.At(a, .9, 1.12));
                V end = Mix(lip, head, rise);
                Bolt(27, lip, end, 85, 2.6, (rim.Jade ? 278 : 316) + i, 3.6 * t, force * .68, rim.Color);
                Glow(28, lip, 137, rim.Color, .8 * force);
            }
        }

        private void Strain(Hoop rim, V fault)
        {
            // The fracture advances along the relief until the two lips fly apart.
            double crack = Step(-.135, 0, rim.Spall);
            for (int side = -1; side <= 1; side += 2)
            {
                V p = fault;
                for (int j = 1; j <= 18 * crack; j++)
                {
                    double u = j / 18.0, a = rim.Phase + side * u * .94;
                    double seam = .46 + .58 * (Rnd(26 * side + j) - .5);
                    V q = At(rim.At(a, seam, 1.1));
                    double energy = (1 - .69 * u) * Step(u - .13, u + .07, crack);
                    Line(27, p, q, 10, rim.Color, .60 * energy);
                    Line(27, p, q, 3.2, White, 1.63 * energy);
                    if (j % 4 == 1)
                        Bolt(27, q, At(rim.At(a + side * .094, (j / 4) % 2, 1.1)), 16, 2.1, j + side * 38, .32, energy, rim.Color);
                    p = q;
                }
            }
        }

        private void BreakScar(Hoop ring, V center, double shock, double t)
        {
            if (t < -.16 || shock > .13) return;
            V p = At(ring.At(ring.Phase, .5, 1.1));
            if (t <= 0) Strain(ring, p);
            double hot = Range(-.16, -.035, 0, .069, t), flare = Range(-.06, 0, .023, .13, t);
            int seed = ring.Jade ? 8 : 17;
            double hit = Range(-.057, -.034, -.005, .107, shock);
            if (hit > 0)
            {
                Glow(28, center, 547, ring.Color, .92 * hit, 152);
                Glow(28, center, 786, ring.Color, .59 * hit, 36);
                Glow(28, center, 145, White, 1.34 * hit);
                for (int i = 0; i < 7; i++)
                {
                    double a = ring.Phase + .3 + i * Tau / 7 + .51 * (Rnd(i + seed) - .5);
                    if (ring.SinceBreak(Math.IEEERemainder(a - ring.Phase, Tau)) > .018) continue;
                    V rim = At(ring.At(a, 1, .93));
                    V dart = Mix(center, rim, Step(-.054, .004, shock));
                    Bolt(27, center, dart, 68, 4.6, 210 + i + seed, t + 5, 1.62 * hit, ring.Color);
                    Glow(27, dart, 118, ring.Color, .79 * hit);
                }
            }
            if (t > .13) return;
            V d = (p - center).Unit;
            V split = Mix(p, center, Step(-.13, -.036, t));
            Bolt(27, split, p, 54, 4.2, seed, t + 1, hot, ring.Color);
            Glow(28, split, 83, ring.Color, .84 * hot);
            Glow(27, p, 190, ring.Color, hot);
            Glow(27, p, 54 + 110 * flare, White, 1.6 * hot);
            if (flare <= 0) return;
            double w = 170 + 880 * Step(-.06, .14, t);
            if (ring.Jade)
                Tile2(27, _art.Spray, 2, 2, 0, p, w, w, Math.Atan2(d.Y, d.X) + Pi / 4, flare);
            else Tile2(27, _art.Impact, 2, 2, 2, p, w, w, -.42, flare);
            for (int i = 0; i < 27; i++)
            {
                double dt = t + .04 - .05 * Rnd(seed + i);
                if (dt <= 0) continue;
                V v = D(Tau * Rnd(seed + 4.6 * i)) * (460 + 2050 * Rnd(i + .6));
                V q = p + v * dt + new V(0, 740 * dt * dt);
                Line(27, q - v * .012, q, 2.3, ring.Color, 1.45 * flare);
            }
        }

        // One wall of water. rise 1 is as high as it gets. part cuts it along the middle of the screen: -1 left, 1 right, 0 whole.
        private void Wall(int layer, int side, double rise, double t, double light, int part = 0, V move = new V())
        {
            if (rise <= 0) return;
            bool front = side < 0;
            double top = Mix(Math.Max(Bottom + 160, 1240), front ? 40 : 190, rise) + 14 * Math.Sin(t * 21 + side);
            double h = Math.Max(Bottom + 90, 1170) - top;
            if (h <= 0) return;
            double w = Math.Min(h, 1330) * (front ? 1.85 : 1.70);
            double x0 = 960 + side * Mix(_halfWidth + 700, _halfWidth - (front ? 640 : 520), rise) - w * .5;
            double from = part > 0 ? Math.Max(x0, 960) : x0, to = part < 0 ? Math.Min(x0 + w, 960) : x0 + w;
            if (to <= from) return;
            const int cols = 13, rows = 7;
            int g = Grid(layer, _art.Wave, cols, rows);
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                double x = Mix(from, to, i / (cols - 1.0)), u = (x - x0) / w, v = j / (rows - 1.0);
                if (!front) u = 1 - u;
                // The painted tail ends in the middle of the water, so it is bent down below the screen.
                double y = top + v * h + h * .34 * Math.Pow(Math.Max(0, u - .55) / .45, 2) + side * (x - 960) * .10 * (1 - rise);
                Node(g + j * cols + i, new V(x, y) + move, u, v, light);
            }
        }

        // A single sheet keeps the mountains steady as the trough sinks under the star.
        private void Water(double t, double open, double orbit, double press, double drive)
        {
            double light = .78 + .20 * press - .28 * Range(-.32, -.20, .012, .148, t);
            light += .14 * Pulse(.049, .042, t) - .175 * Pulse(.173, .065, t);
            double zoom = 1.14 + .63 * (1 - open) + .49 * drive + .15 * Range(-.08, .145, .18, .39, t);
            double h = Math.Max(1080 * zoom, Math.Max(2 * _halfHeight + 60, (2 * _halfWidth + 60) * .563));
            double w = h * _art.Bowl.PixelWidth / _art.Bowl.PixelHeight;
            double pan = orbit * Math.Min(370, w / 2 - _halfWidth - 22);
            double left = 960 - w / 2 + pan, top = Math.Max(Bottom + 25 - h, 540 - .53 * h - 155 * drive);
            const int cols = 27, rows = 18;
            int g = Grid(1, _art.Bowl, cols, rows);
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                double u = i / (cols - 1.0), v = j / (rows - 1.0);
                double wave = Step(.49, .69, v) * Step(1, .87, v) * Step(0, .15, u) * Step(1, .85, u);
                double depth = wave * (1 - press) * Pulse(.51, .24, u);
                V p = new V(left + u * w, top + v * h - 145 * depth);
                double flow = wave * .18 * Step(-.07, .56, t);
                Node(g + j * cols + i, p, .51 + (u - .51) * (1 - flow), .85 + (v - .85) * (1 - flow), light);
            }
        }

        // Use the same cut and rigid motion as the relief. Dust escapes along the two lips.
        private void Flecks(Hoop ring, int[] cuts)
        {
            if (ring.Spall <= 0) return;
            double step = Tau / cuts[cuts.Length - 1];
            for (int i = 1; i < cuts.Length; i++)
            {
                double arc = Math.IEEERemainder((cuts[i - 1] + cuts[i]) * .5 * step, Tau);
                double dt = ring.SinceBreak(arc);
                if (dt <= 0 || dt >= .19) continue;
                Hoop piece = ring;
                double size;
                int seed = i + (ring.Jade ? 40 : 0);
                Throw(ref piece, arc + ring.Phase, arc, dt, seed, out size);
                double a = ring.Phase + cuts[i - 1] * step;
                P3 radial = piece.Radial(a), tangent = piece.N.Cross(radial);
                for (int j = 0; j < 13; j++)
                {
                    double id = seed * 17 + j, s = dt - .037 * Rnd(id);
                    if (s <= 0) continue;
                    P3 v = tangent * (-40 - 213 * Rnd(id + .2)) + radial * (256 * (Rnd(id + .4) - .43))
                        + piece.N * (187 * Rnd(id + .6) - 42);
                    P3 p = piece.At(a, Rnd(id + .8), .8) + v * s - Up * (374 * s * s);
                    V at, last;
                    if (!See(p, out at) || !See(p - (v - Up * (748 * s)) * .008, out last)) continue;
                    double r = Math.Min(6, Px(p) * (.14 + .51 * Rnd(id + .3)));
                    double k = Range(0, .012, .052, .15, s);
                    Line(27, last, at, r * .68, ring.Jade ? Ice : Amber, .85 * k);
                    Glow(27, at, r * 2.4, j % 4 == 0 ? White : ring.Color, 1.25 * k);
                }
            }
        }

        // Pieces of the rings. The big ones are thrown past the lens.
        private void Shards(double age, Hoop jadeRing, Hoop goldRing)
        {
            for (int i = 0; i < 46; i++)
            {
                bool jade = i % 3 == 0;
                double start = (jade ? JadeBreak : BronzeBreak) + .06 * Rnd(i + 3.3), dt = age - start;
                if (dt <= 0) continue;
                // Leave the near edge of the orbit open so the fragments pass on either side of the lens.
                V dir = D(4.99 + (Tau - 1.04) * Rnd(i + .71));
                Hoop rim = jade ? jadeRing : goldRing;
                P3 r0 = new P3(dir.X, 0, dir.Y);
                r0.Y = -rim.N.Dot(r0) / rim.N.Y;
                P3 from = rim.Center + r0.Unit * (rim.R - .53 * rim.Width);
                P3 v = new P3(dir.X * (120 + 260 * Rnd(i + 5.1)), 90 + 260 * Rnd(i + 8.3), dir.Y * 130 - 210 * Rnd(i + 2.9));
                Shard(26 + (from.Z < 0 ? 12 : 0), _art.Fragments, 4, 4, (jade ? 8 : i % 2 * 4) + i % 4, from, v, 9 + 13 * Rnd(i + 6.6), dt, i, 1);
            }
            Shard(44, _art.Chunks, 2, 2, 2, Core + new P3(-96, 10, -70), new P3(-134, 94, -505), 38, age - JadeBreak - .01, 1.3, 1);
            Shard(44, _art.Chunks, 2, 2, 0, Core + new P3(66, 6, -70), new P3(225, 52, -480), 46, age - BronzeBreak - .02, 2.1, 1);
            Shard(44, _art.Chunks, 2, 2, 1, Core + new P3(-73, 6, -78), new P3(-208, -4, -440), 40, age - BronzeBreak - .08, 3.7, 1);
            Shard(44, _art.Chunks, 2, 2, 3, Core + new P3(110, 12, -40), new P3(-60, 120, -470), 34, age - JadeBreak - .22, 4.9, 1);
        }

        // One flying piece with the smear of its last frames. size is its height in metres.
        private void Shard(int layer, BitmapSource sheet, int nx, int ny, int k, P3 from, P3 speed, double size, double dt, double seed, double light)
        {
            if (dt <= 0) return;
            for (int g = 2; g >= 0; g--)
            {
                double s = dt - g * .012;
                if (s <= 0) continue;
                P3 p = from + speed * s + new P3(0, -260 * s * s, 0);
                if (Far(p) < 6) continue;
                V at = At(p);
                double h = Px(p) * size, spin = (Rnd(seed) - .5) * 9 * s + Tau * Rnd(seed + 3);
                Tile2(layer, sheet, nx, ny, k, at, h * (1 - .25 * Math.Abs(Math.Sin(3 * spin))), h, spin, g == 0 ? 1 : .42 - .14 * g, light);
            }
        }

        // ------------------------------------------------------------------ the cut

        // Seconds after Pierce.
        private const double Marked = .05;   // the camera pulls back from the point
        private const double Slip = .29;     // both halves of the picture slip along it
        private const double Rip = .45;      // the waves recoil from the point of impact

        private void Split(double age)
        {
            double t = age - Pierce;
            if (t < Rip)
            {
                Severed(t);
                FollowThrough(t);
                if (t < .4)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        double reach = 335 + t * (3040 + t * (24800 * t - 2820));
                        double height = 409 + t * (-1290 + 1900 * sign + 7130 * t);
                        V cut = new V(960 + sign * reach, height);
                        StarHalf(46, cut, 105 + t * (192 + 32 * sign), sign, .26 - .39 * sign + t * (2.55 - 5.4 * sign), age);
                    }
                }
            }
            else Recede(t);
        }

        private static V TurnChip(V point, V pivot, V turn, V drift)
        {
            V d = point - pivot;
            return pivot + turn * d.X + turn.Perp * d.Y + drift;
        }

        // The two halves keep their momentum as the blade passes the camera.
        private void StarHalf(int layer, V cut, double radius, int sign, double spin, double age)
        {
            double dt = age - Pierce, shear = Step(.081, .212, dt);
            V n = D(sign * spin), edge = n.Perp * radius, outward = n * (sign * radius);
            Glow(layer - 1, cut, 3.4 * radius, Gold, .63);
            V rim = cut - edge, root = rim, split = cut + outward * .36 + edge * (sign * .18);
            V fault = Mix(split, rim, .35);
            for (int j = 1; j <= 7; j++)
            {
                double seed = 73 * sign + j;
                double a = Pi * (j == 7 ? 7 : j + .7 * (Rnd(seed + .5) - .5)) / 7;
                double x = Math.Sin(a);
                V top = cut - edge * Math.Cos(a);
                V end = top + outward * x;
                V front = top + outward * (x * (.15 * Rnd(seed + .8) - .075));
                V spur = Mix(split, end, .29 + .49 * Rnd(seed + .41)) + (end - rim) * (.55 * Rnd(seed + .82) - .26);
                V drift = (end - split + edge * (1.3 * Rnd(seed + .7) - .65)) * shear * (.15 + 1.55 * Rnd(seed + .91));
                V turn = D((Rnd(seed + .1) - .5) * shear * 8) * (1 - .29 * shear);
                V pivot = (rim + end + split) / 3;
                V tip = TurnChip(split, pivot, turn, drift);
                V from = TurnChip(rim, pivot, turn, drift);
                V to = TurnChip(end, pivot, turn, drift);
                V heel = TurnChip(fault, pivot, turn, drift);
                V chip = TurnChip(spur, pivot, turn, drift);
                Quad(layer, _art.Relief, heel, from, to, chip, 1, 0);
                Quad(layer, _art.Relief, heel, chip, tip, heel, 1, .12, .24, .13, .4, .39);
                V slip = (front - split - outward * Rnd(seed)) * shear * (.32 + .86 * Rnd(seed + .5));
                Quad(layer, _art.Relief, root + slip, front + slip, split + slip, root + slip, 1, 0);
                Line(layer + 1, from, to, radius * .064, Pale, 1.34);
                Line(layer + 1, root + slip, front + slip, radius * .059, Gold, 1.24);
                if (j % 3 == 1)
                {
                    Bolt(layer + 1, tip, chip, 10, 2.2, 132 + 7 * j + sign, age, 1.22, Gold);
                    Line(layer + 1, chip, to, radius * .022, Gold, 1.16);
                }
                Line(layer + 1, heel, chip, radius * .015, Gold, .18 + .91 * shear);
                rim = end; root = front; fault = spur;
            }
            double scatter = Step(-.042, .235, dt);
            if (scatter < .001) return;
            for (int j = 0; j < 29; j++)
            {
                double seed = j * 1.7 + sign * 21;
                V d = D(seed + .45 * scatter);
                V pos = cut + d * (radius * (1.15 + 2.66 * scatter) * (.68 + .49 * Rnd(seed)));
                V e = D(seed + (Rnd(seed + .1) - .5) * 5.4 * scatter) * (radius * (.02 + .15 * Rnd(seed + .5)) * Math.Sqrt(scatter));
                V side = e.Perp * (.11 + .54 * Rnd(seed + 4));
                V point = pos + e * (1.25 + Rnd(seed + 1.2));
                Quad(layer, _art.Relief, pos - e, pos - e * .33 - side, point, pos - e * .64 + side, 1, .034);
                Line(layer + 1, pos - e, pos - side - e * .33, 2.2, Pale, 1.22 * scatter);
                Line(layer - 1, pos - new V(sign, -.2) * (e.Length * 6), pos, 1.9, Gold, .51 * scatter);
            }
        }

        // Pull back along the original blade. The rune, the guard and finally the pommel pass the same cut.
        private void FollowThrough(double t)
        {
            if (t > .36) return;
            double dt = t - Marked, pull = Step(0, .20, dt);
            double width = Mix(930, 338, pull);
            double travel = dt < 0 ? 1.04 + dt * 11 : 1.04 + dt * (19 + dt * (175 + 210 * dt));
            double y = 540 + travel * width;
            double x = 960 + _shakeX * .8;
            double tail = y - width / BladeWidth;
            if (tail > Bottom + 360) return;
            double scale = width / 151;
            Aim(new P3(0, 0, -540 / (Math.Tan(25 * Pi / 180) * scale)), new P3(), 50);
            Colossus sword = new Colossus
            {
                Tip = new P3((x - 960) / scale, (540 - y) / scale, 0), Axis = Up, Side = new P3(1, 0, 0),
                W = 151, Top = BladeEnd, Shine = 1, Edge = 1.5, Key = new P3(-.45, .35, -.82).Unit
            };
            double hot = Range(-.025, .084, .12, .25, t);
            V a = new V(x, Top - 80), b = new V(x, Bottom + 80);
            // Light the two cutting edges without flooding the trough between the waves.
            Line(23, a, b, width * .90, Gold, .44 * hot);
            if (y - width * BladeEnd < Bottom + 80)
            {
                Steel(30, sword);
                for (int i = 0; i < 10; i++)
                    if (Math.Abs(y - RunePlace(i) * width - 540) < _halfHeight + .60 * width)
                        Rune(33, sword, i, 1.45);
            }
            double length = width / BladeWidth, join = BladeEnd * BladeWidth - .003;
            if (tail < Bottom + 100 && y - length * join > Top)
            {
                V bottom = new V(x, y - join * length);
                Hilt(29, sword, HiltView.Side);
                Glow(35, bottom, width * 1.65, Gold, .75);
                Glow(35, bottom, width * 1.8, Pale, .97, width * .20);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                V offset = new V(side * width * Mix(.25, .48, Step(0, .087, t)), 0);
                Line(24, a + offset, b + offset, width * .16, Gold, .25 * hot);
                Bolt(36, a + offset, b + offset, 190, 7, 9 + side, t, hot, Pale);
                for (int i = 0; i < 24; i++)
                {
                    double f = Frac(Rnd(i + side * 2.2) + dt * (3 + 4 * Rnd(i)));
                    V p = Mix(a, b, f) + offset * (1 + 1.3 * Rnd(i + 2));
                    Line(36, p, p + new V(side * 13, 120 + 470 * Rnd(2.3 * i)), 3 + 7 * Rnd(i), Gold, hot * .41);
                }
            }
            double wake = Step(.14, .0, t);
            Glow(37, new V(x, Mix(870, 1240, pull)), 540, Gold, .40 * wake, 765);
            Glow(37, new V(x, y), 1060, Gold, .95 * wake, 52);
            Glow(37, new V(x, tail), 245, Gold, .51);
        }

        // Size and place of the two world plates. They share the horizon.
        private double _plateW, _plateH, _plateX, _plateY;
        private void PlaceWorld(double zoom)
        {
            const double aspect = 1672.0 / 941;
            _plateH = Math.Max(1080 * zoom, Math.Max((2 * _halfWidth + 40) * zoom / aspect, (2 * _halfHeight + 40) * zoom));
            _plateW = _plateH * aspect;
            _plateX = 960 - _plateW * .5; _plateY = 540 - _plateH * .5;
        }

        private void Severed(double t)
        {
            PlaceWorld(1.12 + .42 * Step(.32, Marked, t));
            double dark = .82 + .18 * Step(.32, Marked, t);
            double swell = 1 + .14 * Math.Sin(Pi * Step(Marked, Rip, t));
            for (int side = -1; side <= 1; side += 2)
            {
                double x0 = side < 0 ? _plateX : 960, x1 = side < 0 ? 960 : _plateX + _plateW, dy = 0;
                Quad(9, _art.Whole, new V(x0, _plateY + dy), new V(x1, _plateY + dy), new V(x1, _plateY + _plateH + dy), new V(x0, _plateY + _plateH + dy),
                    Step(.45, .29, t), dark, side < 0 ? 0 : .5, 0, side < 0 ? .5 : 1, 1);
                Wall(10, 1, swell, Pierce - JadeContact + t, dark * .85, side, new V(0, dy));
                Wall(11, -1, swell, Pierce - JadeContact + t, dark * .95, side, new V(0, dy));
            }
            Seam(t, Step(.216, .242, t));
            double surge = Range(.18, .266, .275, .415, t);
            if (surge > 0)
            {
                V focus = new V(960, Mix(Top - 300, Bottom + 260, Step(.22, .285, t)));
                Glow(62, focus, 310, Pale, surge * .68);
                Glow(62, focus, 1280, Gold, .67 * surge, 37);
                Tile2(61, _art.Impact, 2, 2, 2, focus, 1490, 760, 0, .50 * surge);
                Line(60, new V(960, Top - 60), new V(960, Bottom + 60), 166, Gold, .69 * surge);
            }
        }

        // The mark of the blade, drawn from the zenith to the bed of the lake.
        private void Seam(double t, double power)
        {
            double tip = Mix(Top - 40, Bottom + 40, Step(.22, .28, t)), flare = Pulse(Slip + .03, .045, t);
            V a = new V(960, Top - 60), b = new V(960, tip);
            Line(70, a, b, 26 + 90 * flare, Gold, .55 * power);
            Line(70, a, b, 7 + 16 * flare, Pale, 1.3 * power);
            Line(70, a, b, 2.2 + 4 * flare, White, 2.2 * power);
            if (power > 0)
            {
                Bolt(69, a, b, 48 + 50 * flare, 3.6, 68, t, power, Gold);
                Glow(70, b, 150, Pale, 1.2 * power * Step(.33, .25, t));
            }
        }

        // The spray clears the peaks from the centre out. Sunlight takes over from the vertical stroke.
        private void Recede(double t)
        {
            double s = t - Rip;
            double u = Step(0, .61, s);
            double height = 1 - Step(.08, .70, s);
            for (int side = -1; side <= 1; side += 2)
            {
                V fall = new V(side * (360 * u + 570 * u * u), 270 * u * u);
                Wall(10, 1, height, Pierce - JadeContact + t, .70 + .08 * u, side, fall);
                Wall(11, -1, height, Pierce - JadeContact + t, .78 + .08 * u, side, fall);
            }
            Erupt(s);
            Seam(t, Step(.53, .03, s));
            double run = Step(.04, .56, s);
            V p = new V(960, Mix(923, 153, run));
            double heat = Range(0, .095, .43, .71, s);
            Glow(68, p, 381, Gold, heat * .61, 184);
            Glow(69, p, 191, Pale, heat * .79, 64);
            Glow(69, p, 853, Pale, heat * .62, 10);
        }

        private void Erupt(double s)
        {
            for (int i = 0; i < 12; i++)
            {
                double dt = s - .025 * (i / 2), life = .42 + .30 * Rnd(i + 4.2);
                if (dt <= 0 || dt > life) continue;
                int side = i % 2 == 0 ? -1 : 1, k = (i / 2 + (side < 0 ? 1 : 2)) % 4;
                double q = dt / life, size = (430 + 520 * Rnd(i + 2.2)) * (.30 + 1.1 * Math.Pow(q, .5));
                // The jets are painted from the lower left to the upper right.
                V root = new V(960 + side * 60 * q, Mix(660, 1130, (i / 2 + Rnd(i + 9.1)) / 6) + 520 * q * q), x = new V(side * size, 0), up = new V(0, -size * (1.2 - .5 * Rnd(i + 6)));
                double u = k % 2 * .5, v = k / 2 * .5;
                // Spread the jet foot along the lake and let the crest run ahead of the falling foam.
                int g = Grid(34, _art.Spray, 7, 5, .58 * Step(1, .35, q) * Step(0, .055, q));
                for (int row = 0; row <= 4; row++)
                for (int col = 0; col <= 6; col++)
                {
                    double f = col / 6.0, h = 1 - row / 4.0;
                    double bend = Math.Sin(Pi * f) * (.09 + .16 * q);
                    V p = root + x * (f + .23 * q * h) + up * (h + bend - .24 * q * f * f);
                    Node(g + row * 7 + col, p, u + .004 + f * .492, v + .496 - h * .492,
                        .8 * Step(-.04, .34, f + .36 * h));
                }
            }
        }
    }
}

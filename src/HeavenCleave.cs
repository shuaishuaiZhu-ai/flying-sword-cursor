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
        private const double PassTip = DiveCut - .053;
        private const double ClearSky = DiveCut + .025;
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
            else if (age < Pierce)
            {
                // Pass through the base of the storm before looking back up from the lake.
                if (age < ClearSky) Drop(age);
                if (age >= PassTip) Strike(age);
                CloudPass(age - DiveCut);
            }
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
            P3 eye = _eye - b.Axis * (280 * run * run) + normal * (26 * lift * (1 - close) - 89 * close);
            P3 look = Mix((new P3(0, 500, 0) - _eye).Unit, -normal, close).Unit;
            Aim(eye, eye + look * 100, 66 - 11 * close, .045 * close);
            b.Tip -= b.Axis * down;
            b.Top += Math.Max(0, down) / b.W;
            b.Edge = 1 + .33 * lift;

            // The ring of fire that bursts out of the place where the sword leaves the clouds.
            double open = Math.Max(0, age - Loose + .05), r = 260 + 3600 * (1 - Math.Exp(-5.5 * open)), hot = Step(0, .04, open);
            Dim(0, 1);
            LampRing(300, 420, .30 + 1.1 * hot * Math.Exp(-6 * open));
            LampRing(r, 170 + .20 * r, 1.25 * hot * Math.Exp(-1.3 * open));
            Storm(2, .02 * (age - Ascent), StormFloor + .5 * hot * Math.Exp(-3 * open), 1);
            if (hot > 0)
            {
                double fire = hot * Math.Exp(-1.1 * open);
                Rift(5, _art.Rift, r, 60 + .17 * r, 0, Tau, age * .9, delegate(double a) { return fire; });
                Rift(5, _art.Thunder, r * .74, 40 + .11 * r, 0, Tau, 2 - age * 1.3, delegate(double a) { return fire * .8; });
            }
            Peaks(age < PassTip ? 20 : 6, 150, .5 + .5 * hot * Math.Exp(-2.4 * open), -260);
            if (age >= PassTip) return;
            DivePose(ref b, age);
            Flank(b, age, lift);
            BeyondHorizon(b, age);
        }

        // The foreground cloud crosses the lens once. The sword descends on both sides of the cut.
        private void CloudPass(double t)
        {
            double cover = Range(-.087, -.004, .001, .043, t);
            if (cover <= 0) return;
            double depth = Math.Max(1, _halfHeight / 540);
            double width = Math.Max(3460 * depth, _halfWidth * 3.04);
            double y = 540 - 22400 * depth * t;
            Sprite(52, _art.Vault, new V(960 - t * 950, y), width, 2010 * depth, .054, cover, .85);
            Sprite(53, _art.Shelf, new V(960, y + 297 * depth), width, 2190 * depth, -.085, .57 * cover, .89);
            // Keep the blade's reflected light travelling down through the cloud.
            V glint = new V(902 - 370 * t, 487 + t * 8650);
            Glow(54, glint, 670, Gold, .34 * cover, 1210);
            Glow(54, glint, 85, Pale, .52 * cover, 1040);
        }

        private void DivePose(ref Colossus b, double age)
        {
            double t = age - DiveCut;
            if (t <= -.115 || t >= .23) return;
            if (t >= 0)
            {
                // Enter the lake shot as soon as the cloud clears.
                double screen = 31 + 303 * t;
                double correction = (At(b.Tip).Y - screen) * Step(.23, .085, t);
                b.Tip += _camUp * (correction / Px(b.Tip));
                return;
            }
            double follow = Step(-.115, -.06, t);
            double size = 1030 + 120 * Math.Sin(13 * t);
            double z = b.W * _focal / size;
            double y = 1830 + 4200 * (t + .053);
            V point = new V(910 - 560 * (t + .053), y);
            P3 ray = _camAhead + (_camRight * (point.X - 960) + _camUp * (540 - point.Y)) * (1 / _focal);
            b.Tip = Mix(b.Tip, _eye + ray * z, follow);
            b.Axis = Mix(b.Axis, _camUp * Math.Cos(.044) + _camRight * Math.Sin(.044), follow).Unit;
            b.Side = Mix(b.Side, _camRight * Math.Cos(.044) - _camUp * Math.Sin(.044), follow).Unit;
            b.Side = b.Face.Cross(b.Axis).Unit;
            b.Shine = Mix(b.Shine, .89, follow);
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
                        Bolt(36, last, p, 55 + 35 * heat, 3.8 + 2 * heat, i + side * 17, age, (.85 + .36 * heat) * Step(Pierce, Pierce - .065, age), Gold);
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
            double tilt = Step(DiveCut + .125, DiveCut - .072, age);
            Aim(eye, eye + (ahead + Up * (.74 * tilt)) * 100, 44 - 3 * open + 9 * drive, .24 * orbit);

            double handoff = Step(Pierce - .067, Pierce, age);
            Water(t, open, orbit, press, drive, At(star), Px(star) * 14);
            if (handoff > 0) World(1.54, handoff, 1);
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
            int rimStart = _count;
            SortHoops(8, star, 170);
            DrawHoop(y); DrawHoop(b);
            if (handoff > 0)
                for (int i = rimStart + 1; i <= _count; i++)
                    _patches[i].Alpha = (int)(_patches[i].Alpha * (1 - handoff));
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
            double burn = Step(.332, .394, t), power = (1 - handoff) * burn * (.35 + .65 * press);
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
                    double clock = age - Pierce;
                    V end = new V(960 + sign * (335 + clock * 3040), 409 + clock * (-1290 + 1900 * sign));
                    cut = Mix(cut, end, handoff);
                    StarHalf(29, cut, Mix(radiusPx, 105 + 192 * clock, handoff), sign,
                        Mix((.28 - .42 * sign) * split, .26 - .39 * sign + clock * (2.55 - 5.4 * sign), handoff), age);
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
            // Match the outgoing camera in world space before it takes over at Pierce.
            double local = age - Pierce;
            if (handoff > 0)
            {
                double scale = 930.0 / width;
                double goalY = 995.7 + local * 10230 / (1 - 42 * local);
                P3 goal = _eye + _camAhead * (_focal / scale) + _camUp * ((540 - goalY) / scale);
                s.Tip = Mix(tip, goal, handoff);
                s.Axis = Mix(axis, _camUp, handoff).Unit;
                s.Side = Mix(s.Side, _camRight, handoff).Unit;
                s.Top = Mix(s.Top, BladeEnd, handoff);
                s.Shine = Mix(.8, 1, handoff);
                s.FlashPower *= 1 - handoff;
                s.Edge = Mix(s.Edge, 1.5, handoff);
            }
            DivePose(ref s, age);
            Flank(s, age, 1);
            Shards(age, y, b);
            Wall(11, -1, Step(.125, .504, t), t, .95);
            Wall(10, 1, Step(.186, .55, t), t, .85);
            if (after > 0)
            {
                Impact(At(s.Tip), Step(.028, .094, after));
            }
        }

        private void Impact(V point, double flare)
        {
            Glow(46, point, 335, Pale, .54 * flare);
            Glow(46, point, 1190, Gold, .63 * flare, 37);
            Tile2(45, _art.Impact, 2, 2, 1, point, 1680, 965, 0, .39 * flare);
            Glow(46, new V(960, 490), 310, Gold, .36 * flare, 810);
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
            const int cols = 52, rows = 22;
            for (int k = 0; k < 4; k++)
            {
                int g = Grid(26, rim.Jade ? _art.Wake : _art.Thunder, cols + 1, rows + 1, force * (rim.Jade ? .88 : .60));
                for (int i = 0; i <= cols; i++)
                {
                    double u = i / (double)cols, a = Tau * (k + u) / 4 + (rim.Jade ? 4.2 : -6.3) * t;
                    double intact = Step(.079, .001, rim.SinceBreak(Math.IEEERemainder(a - rim.Phase, Tau)));
                    double wave = .084 * Math.Sin(7 * a - t * 18) + .064 * Math.Cos(14 * a + 13 * t);
                    P3 edge = rim.At(a, .97, 1.02);
                    for (int j = 0; j <= rows; j++)
                    {
                        double r = j / (double)rows;
                        double v = Clamp(.52 + (r - radius - wave) * .76);
                        double arch = Math.Sin(Pi * r) * ((17 - 24 * back) + 37 * wave);
                        P3 p = Mix(tip, edge, r) + rim.N * (arch * intact);
                        double fade = Step(0, .085, r) * Step(1, .89, r) * Step(1, .82, v) * Step(0, .14, v);
                        Spot(g + j * (cols + 1) + i, p, u, v, fade * intact * Range(0, .064, .936, 1, u));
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
                    double seam = .45 + .15 * Math.Sin(j * .53 + side) + .18 * (Rnd(26 * side + j) - .5);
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

        // Each wave has an intact tail. Its leading lip rolls away with the spray.
        private void Wall(int layer, int side, double rise, double t, double light, V move = new V())
        {
            if (rise <= 0) return;
            bool left = side < 0;
            double top = Mix(Math.Max(Bottom + 160, 1240), left ? 40 : 190, rise) + 14 * Math.Sin(t * 13 + side);
            double h = Math.Max(Bottom + 90, 1170) - top;
            if (h <= 0) return;
            double w = Math.Min(h, 1330) * (left ? 1.85 : 1.70);
            double center = 960 + side * Mix(_halfWidth + 700, _halfWidth - (left ? 640 : 520), rise);
            double curl = Step(.67, 1, rise);
            const int cols = 28, rows = 29;
            int g = Grid(layer, _art.Wave, cols, rows);
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                double u = i / (cols - 1.0), v = j / (rows - 1.0);
                double fold = Step(.36, .92, u);
                double eddy = Math.Sin(v * 8 + side * 2 + 5 * t) + .42 * Math.Cos(17 * v + 3 * t + side);
                double x = center + side * w * (.5 - u + curl * (.048 * eddy + .118 * (v - .5)) * fold);
                double y = top + v * h + h * (.81 * fold * fold + .033 * Math.Sin(8 * u + 4 * t + side));
                if (!left) y += h * .12 * Math.Sin(3.7 * u + .66) * curl;
                V offset = move * (1 + (.28 * eddy - .36 * v) * fold);
                Node(g + j * cols + i, new V(x, y) + offset, u, v, light * (1 - .27 * fold));
            }
        }

        // A single sheet keeps the mountains steady as the trough sinks under the star.
        private void Water(double t, double open, double orbit, double press, double drive, V core, double radius)
        {
            double light = .78 + .20 * press - .28 * Range(-.32, -.20, .012, .148, t);
            light += .14 * Pulse(.049, .042, t) - .175 * Pulse(.173, .065, t);
            double zoom = 1.14 + .63 * (1 - open) + .49 * drive + .15 * Range(-.08, .145, .18, .39, t);
            double h = Math.Max(1080 * zoom, Math.Max(2 * _halfHeight + 60, (2 * _halfWidth + 60) * .563));
            double w = h * _art.Bowl.PixelWidth / _art.Bowl.PixelHeight;
            double pan = orbit * Math.Min(370, w / 2 - _halfWidth - 22);
            double left = 960 - w / 2 + pan, top = Math.Max(Bottom + 25 - h, 540 - .53 * h - 155 * drive);
            const int cols = 91, rows = 55;
            double enter = Step(PassTip, ClearSky, t + JadeContact);
            int g = Grid(enter < 1 ? 7 : 1, _art.Bowl, cols, rows, enter);
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                double u = i / (cols - 1.0), v = j / (rows - 1.0);
                double wave = Step(.49, .69, v) * Step(1, .87, v) * Step(0, .15, u) * Step(1, .85, u);
                double depth = wave * (1 - press) * Pulse(.51, .24, u);
                V p = new V(left + u * w, top + v * h - 145 * depth);
                V d = p - core;
                double bend = Step(4.8, 1, d.Length / radius) * (1 - press);
                p += (d * .24 + d.Perp * .10) * bend;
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
                if (t < .14) Impact(new V(960, 996 + 710 * t), Step(.14, 0, t));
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

        // Each fault meets the back of the cut, its lip and the outer shell at different angles.
        // Adjacent fragments share the same boundary until the fracture reaches them.
        private static readonly double[] CoreFaults =
        {
            0, 0, 0,       .16, .13, .24,     .27, .33, .31,     .45, .41, .555,
            .608, .51, .60, .67, .695, .71,   .856, .78, .91,    1, 1, 1
        };

        private static double FaultAngle(int j, int surface, int sign)
        {
            int index = 3 * j + surface;
            return Pi * (sign < 0 ? CoreFaults[index] : 1 - CoreFaults[CoreFaults.Length - 1 - index]);
        }

        // The two halves keep their momentum as the blade passes the camera.
        private void StarHalf(int layer, V cut, double radius, int sign, double spin, double age)
        {
            double dt = age - Pierce;
            V n = D(sign * spin), edge = n.Perp * radius, outward = n * (sign * radius);
            Glow(layer - 1, cut, 3.4 * radius, Gold, .63);
            double tilt = Step(-.081, .116, dt);
            double exposed = (.38 + .08 * sign) * Math.Sin(1.74 * tilt);
            int count = CoreFaults.Length / 3 - 1;
            for (int j = 0; j < count; j++)
            {
                double seed = 73 * sign + j;
                double mid = .5 * (FaultAngle(j, 1, sign) + FaultAngle(j + 1, 1, sign));
                V radial = outward * Math.Sin(mid) - edge * Math.Cos(mid);
                V pivot = cut + radial * .56;
                // Stagger the fracture and foreshorten each hot face as it rolls away.
                double delay = .054 + .058 * Rnd(seed + .24);
                double shear = Step(delay, delay + .104 + .047 * Rnd(seed + .43), dt);
                double roll = shear * (1.38 + 2.08 * Rnd(seed + .5));
                double opening = exposed * (.56 + .44 * Math.Cos(roll));
                V drift = (radial + edge * (1.3 * Rnd(seed + .7) - .65)) * shear * (.43 + 1.34 * Rnd(seed + .91));
                V turn = D((Rnd(seed + .1) - .5) * shear * 8) * (1 - .34 * shear);
                V center = TurnChip(cut, pivot, turn, drift);
                V width = turn * outward.X + turn.Perp * outward.Y;
                V along = turn * edge.X + turn.Perp * edge.Y;
                // The newly exposed side catches a band of amber light as the chip turns.
                V depth = D(seed * 3.8 + spin) * (radius * .16 * shear);
                int facet = shear > .01 ? Grid(layer, _art.Chunks, 17, 2) : -1;
                int crust = Grid(layer, _art.Vortex, 9, 6);
                int face = Grid(layer, _art.Chunks, 9, 6);
                V rim = new V(), lip = new V(), back = new V();
                for (int row = 0; row <= 5; row++)
                {
                    double f = row / 5.0;
                    double rear = Mix(FaultAngle(j, 0, sign), FaultAngle(j + 1, 0, sign), f);
                    double seam = Mix(FaultAngle(j, 1, sign), FaultAngle(j + 1, 1, sign), f);
                    double shell = Mix(FaultAngle(j, 2, sign), FaultAngle(j + 1, 2, sign), f);
                    V last = new V(), far = new V(), front = new V();
                    for (int i = 0; i <= 16; i++)
                    {
                        double u = (i - 8) * .125;
                        double angle = Mix(seam, u < 0 ? rear : shell, Math.Abs(u));
                        angle += .052 * Math.Sin(angle) * Math.Sin(5 * angle + sign) * Math.Sin(3 * Pi * u);
                        double x = Math.Sin(angle), y = -Math.Cos(angle);
                        double rough = .018 * Math.Sin(17 * angle + sign) + .012 * Math.Sin(29 * angle);
                        double local = 2 * u + 1;
                        double reach = u < 0 ? opening * local : Mix(opening, 1, u);
                        V p = center + along * y + width * (x * (reach + rough));
                        if (facet >= 0 && row == 5)
                        {
                            double v = .18 + i * .007;
                            Node(facet + i, p, .88, v, .53 - .32 * Math.Abs(u));
                            Node(facet + 17 + i, p + depth, .90, v, .08);
                        }
                        if (i >= 8)
                        {
                            double z = Math.Sqrt(Math.Max(0, 1 - u * u)) * x;
                            double light = .05 + .17 * (1 - z) + .46 * Pulse(.88, .108, u) * (.52 - .44 * y);
                            Node(crust++, p, .29 + .26 * x * u, .45 + .24 * y, light);
                        }
                        if (i <= 8)
                        {
                            double r = Math.Sqrt(y * y + x * x * local * local);
                            double vein = Math.Sin(12 * y + 2.9 * Math.Cos(local * 3)) * Math.Sin(8 * local + 3 * y);
                            double heat = (.15 + (.61 + .27 * vein) * (1 - r) + .24 * Pulse(.78, .066, r)) * (1 - .38 * shear);
                            Node(face++, p, .888 + .022 * local * x - .009 * y, .236 + .081 * y, heat);
                        }
                        if (row == 5 && j < count - 1 && i > 0)
                        {
                            double heat = .06 + .65 * shear + .28 * Rnd(seed + .22);
                            Line(layer + 1, last, p, 1.35, i > 8 ? Amber : Gold, heat);
                        }
                        if (i == 0) far = p;
                        if (i == 8) front = p;
                        last = p;
                    }
                    if (row > 0)
                    {
                        Line(layer + 1, back, far, radius * .031, Pale, .77);
                        Line(layer + 1, lip, front, radius * .068, Amber, .47);
                        Line(layer + 1, lip, front, radius * .018, Gold, .97);
                        Line(layer + 1, rim, last, radius * .029, Pale, .46 + .26 * Math.Cos(shell));
                    }
                    back = far; lip = front; rim = last;
                }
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
            double travel = dt < 0 ? 1.04 + dt * 11 : 1.04 + dt * (11 + dt * (245 + 165 * dt));
            double y = 540 + travel * width;
            double x = 960;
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

        private void World(double zoom, double alpha, double light)
        {
            PlaceWorld(zoom);
            Sprite(7, _art.Whole, new V(960, 540), _plateW, _plateH, 0, alpha, light);
        }

        private void Severed(double t)
        {
            double dark = .82 + .18 * Step(.32, Marked, t);
            double swell = 1 + .14 * Math.Sin(Pi * Step(Marked, Rip, t));
            World(1.12 + .42 * Step(.32, Marked, t), Step(.45, .29, t), dark);
            Wall(10, 1, swell, Pierce - JadeContact + t, dark * .85);
            Wall(11, -1, swell, Pierce - JadeContact + t, dark * .95);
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
            if (t > Rip)
                tip = Mix(tip, Mix(923, 153, Step(.04, .56, t - Rip)), Step(0, .115, t - Rip));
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
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                double u = left ? Step(0, .54, s) : Step(.055, .71, s);
                double height = 1 - (left ? Step(.074, .58, s) : Step(.13, .75, s));
                V fall = new V(side * (360 * u + 570 * u * u), (left ? 365 : 204) * u * u);
                Wall(side < 0 ? 11 : 10, side, height, Pierce - JadeContact + t, (side < 0 ? .78 : .70) + .08 * u, fall);
            }
            Erupt(s);
            Seam(t, Step(.44, .014, s));
            double run = Step(.04, .56, s);
            V p = new V(960, Mix(923, 153, run));
            double heat = Range(0, .095, .43, .71, s);
            Glow(68, p, 381, Gold, heat * .61, 184);
            Glow(69, p, 191, Pale, heat * .79, 64);
            Glow(69, p, 853, Pale, heat * .62, 10);
        }

        private void Erupt(double s)
        {
            // The high left wall sheds a plume first. The low right crest breaks downwind.
            for (int i = 0; i < 11; i++)
            {
                bool plume = i < 5;
                int side = plume ? -1 : 1, index = plume ? i : i - 5;
                double dt = s - (plume ? .025 * i : .065 + .031 * index) - .023 * Rnd(i + 11);
                double life = (plume ? .39 : .38) + .17 * Rnd(i + 4.2);
                if (dt <= 0 || dt >= life) continue;
                double q = dt / life, lift = 4 * q * (1 - q);
                double z = Rnd(i + 9.1), span = .72 + .48 * Rnd(i + 2.2);
                double w = (plume ? 760 : 906) * span * Math.Sqrt(q);
                double h = (plume ? 652 : 545) * span * lift;
                double foot = 72 + 232 * z + 294 * q + (plume ? 18 : 93);
                V origin = new V(960 + side * foot, 772 + 173 * z + 344 * q * q);
                int k = (plume ? 2 * i + i / 2 : 1 + index * 3) % 4;
                double u = k % 2 * .5, v = k / 2 * .5;
                // The sunlit crest already carries white foam under the left jets.
                double spray = plume ? .235 * Range(0, .16, .33, .82, q) : .47 * Range(0, .159, .46, .94, q);
                const int cols = 11, rows = 9;
                int g = Grid(34, _art.Mist, cols, rows, spray);
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    double f = col / (cols - 1.0), a = 1 - row / (rows - 1.0);
                    double drift = (plume ? .21 : .22) + .54 * q - .29 * a;
                    double x = w * (f + drift * a) + 98 * a * lift;
                    double arch = Math.Sin(Pi * f) * (plume ? .14 : .30) * lift;
                    double y = h * (a + arch - .32 * q * f * f);
                    if (plume) y -= 163 * a * Step(.32, .86, q);
                    V p = origin + new V(side * x, -y);
                    Node(g++, p, u + .004 + f * .492, v + .496 - a * .492, .84 * Step(.21, .79, f + a));
                }
            }
            // A moving strip of white water anchors the jets to the surface.
            for (int side = -1; side <= 1; side += 2)
            {
                double t = s - (side < 0 ? 0 : .07);
                double foam = side < 0 ? .68 * Range(.02, .19, .32, .61, t) : Range(.02, .19, .38, .67, t);
                if (foam <= 0) continue;
                double slide = Step(0, .74, t);
                double x = 960 + side * (271 + 687 * slide);
                double y = 870 + 121 * slide + side * 46;
                double height = side < 0 ? 415 * Range(0, .21, .255, .54, t) : 414 * Range(0, .24, .29, .69, t);
                Sprite(32, _art.Ripples, new V(x, y), 570 + 1680 * t, 167 + 339 * t, .049 * side, .63 * foam);
                const int cols = 29, rows = 16;
                // Vertex light fades RGB only. The foam must not mask the lake at its edges.
                int g = Grid(33, _art.Foam, cols, rows, .54 * foam);
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    double u = i / (cols - 1.0), v = j / (rows - 1.0);
                    double ripple = Math.Sin(u * 19 - 8 * t + side) + .57 * Math.Cos(34 * u + t * 13);
                    double lift = (.34 + .56 * Math.Sin(Pi * u) + .11 * ripple) * height;
                    V p = new V(x + side * (1180 * u - 365 + (1 - v) * (132 + 59 * ripple)),
                        y + 148 + 71 * u + 25 * ripple - (1 - v) * (lift + 170));
                    double wet = Range(.035, .34, .71, 1, u) * Range(.01, .19, .74, 1, v);
                    // The receding sheet breaks into streaks that run back down the face.
                    double wash = side < 0 ? Step(.15, .48, t) : 0;
                    wet *= 1 - wash * (.45 + .29 * ripple);
                    Node(g++, p, u * .76 + .23 * (1 - slide), v * (1 - .34 * wash), wet);
                }
            }

            // The first return wave crosses the trough after the walls fall away.
            for (int i = 0; i < 3; i++)
            {
                double t = s - .086 * i;
                double foam = Range(.05, .22, .46, .78, t);
                if (foam <= 0) continue;
                double span = 422 + 2960 * t;
                Sprite(31, _art.Ripples, new V(947 + 44 * i, 830 + 139 * t), span, span * .224,
                    .016 * (i - 1), foam * (.34 - .062 * i));
            }

            // Detached drops keep travelling after the crests fold back into the trough.
            for (int i = 0; i < 154; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                double dt = s - Rnd(i + .31) * .19 - (side < 0 ? 0 : .061);
                if (dt <= 0) continue;
                double span = .72 + .53 * Rnd(i + .12);
                double life = (side < 0 ? .55 : .41) * span;
                if (dt >= life) continue;
                double q = dt / life, h = 1360 * life * life * 4;
                double x = side * (183 + 253 * Rnd(i + .95) + dt * (266 + 1230 * Rnd(i + .84)));
                V p = new V(960 + x, 791 + 149 * Rnd(i + 2.3) - h * q * (1 - q));
                V tail = new V(x * .014, (2 * q - 1) * 16);
                double mist = Range(0, .16, .71, 1, q);
                Line(35, p - tail, p, .55 + 1.42 * Rnd(i), Ice, mist * .44);
                Glow(35, p, 2 + 7 * Rnd(i + .13), side < 0 ? White : Pale, mist * .67);
            }
        }
    }
}

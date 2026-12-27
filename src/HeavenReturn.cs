using System;
using System.Collections.Generic;

namespace FlyingSwordTrail
{
    internal sealed partial class HeavenScene
    {
        private const double Landing = 4.81;
        private struct PointerStep
        {
            public double Time;
            public V Position;
        }
        private readonly List<PointerStep> _track = new List<PointerStep>(96);

        private void Track(double time, V p)
        {
            int n = _track.Count;
            if (n != 0 && _track[n - 1].Time == time) return;
            if (n != 0 && _track[n - 1].Time > time) _track.Clear();
            while (_track.Count > 1 && _track[1].Time < time - 1.21) _track.RemoveAt(0);
            _track.Add(new PointerStep { Time = time, Position = p });
        }

        // Each flick has its own easing interval. A shrinking average would accelerate old samples near landing.
        private V PointerAt(double age)
        {
            int last = _track.Count - 1;
            V p = _track[last].Position;
            for (int i = last; i > 0; i--)
            {
                PointerStep a = _track[i - 1], b = _track[i];
                double left = Math.Max(0, Landing - b.Time);
                double span = Math.Min(.41, left * .73);
                if (age >= b.Time + span) break;
                double blend = age <= b.Time ? 0 : Step(b.Time, b.Time + span, age);
                p -= (b.Position - a.Position) * (1 - blend);
            }
            return (p - _center) / _scale + new V(960, 540);
        }

        private static readonly V[] Flight =
        {
            new V(958,197), new V(944,366), new V(434,324), new V(382,588),
            new V(320,904), new V(1475,1043), new V(1547,558),
            new V(1595,235), new V(1033,312), new V(1070,549),
            new V(1096,717), new V(1276,658), new V(1192,574)
        };
        private static readonly double[] Knots = { 1.52, 2.64, 3.69, 4.31, Landing };

        private V Fly(double age, out V dir, out double length)
        {
            int i = 0;
            while (i < 3 && age > Knots[i + 1]) i++;
            double u = Clamp((age - Knots[i]) / (Knots[i + 1] - Knots[i]));
            if (i == 3) u = 1 - (1 - u) * (1 - u) * (1 + u);
            int j = i * 3;
            V a = Mix(Flight[j], Flight[j + 1], u);
            V b = Mix(Flight[j + 1], Flight[j + 2], u);
            V c = Mix(Flight[j + 2], Flight[j + 3], u);
            a = Mix(a, b, u);
            c = Mix(b, c, u);
            // Ease out of the wide orbit near a screen edge so the turn stays visible.
            V orbit = Mix(a, c, u), target = PointerAt(age);
            double edge = Math.Max(Math.Abs(target.X - 960) / _halfWidth, Math.Abs(target.Y - 540) / _halfHeight);
            double bend = Step(.54, .88, edge);
            double steer = Step(2.64, 4.48 + .32 * bend, age);
            V delta = target - Mix(Flight[12], orbit, bend);
            dir = (c - a + delta * (steer * (1 - steer))).Unit;
            double depth = .69 * Pulse(3.074, .43, age);
            length = Step(1.53, 2.41, age) * (164 - 94 * Step(3.5, Landing, age)) / (1 - depth);
            length = Mix(length, _cursorSize * 1.27, Step(4.36, Landing, age));
            return orbit + delta * steer;
        }

        private void Return(double age)
        {
            V dir;
            double len;
            V tip = Fly(age, out dir, out len);
            double power = Range(1.54, 2.01, 4.62, Landing, age);
            double burst = Pulse(Landing - .05, .060, age), born = Pulse(1.796, .22, age);
            Glow(80, new V(957, 204), 293, White, born, 83);
            Glow(80, new V(957, 204), 477, Gold, born, 16);
            if (age > 2.64 && age < 3.53) SkimLake(age, tip, dir, len);
            if (age < 5.13)
            {
                for (int j = -3; j <= 3; j++)
                {
                    V prev = new V();
                    for (int k = 0; k <= 39; k++)
                    {
                        double f = k / 39.0, earlier = age - .004 - (.393 + (4 - Math.Abs(j)) * .058) * f;
                        V d;
                        double l;
                        V head = Fly(earlier, out d, out l);
                        double side = Math.Sin(f * 5.9 + age * 3.18 + j * .31) * 48 + j * 15;
                        V p = head - d * (l * .81) + d.Perp * (side * Step(0, .55, f));
                        double strength = (1 - f) * (.57 + .24 * Math.Sin(j * 9 + age * 7 + f * 21))
                            * Step(1.57, 1.92, earlier) * Step(Landing, Landing - .075, earlier) * Step(5.12, 4.55, age);
                        if (k > 0)
                        {
                            // Keep the jade wake legible on a light desktop once the lake fades.
                            if (j == 0) Glow(79, p, 76, DeepJade, strength * Step(3.21, 3.73, age) * Math.Min(1.2, (p - prev).Length / 14));
                            Line(80, prev, p, j == 0 ? 3 : 1.29, j == 0 ? White : j % 2 != 0 ? Jade : Gold, strength);
                            if (j == 0) Line(80, prev, p, 24, Jade, strength * .29);
                        }
                        prev = p;
                    }
                }
                for (int i = 0; i < 133; i++)
                {
                    double f = Frac(age * .897 + Rnd(i) * .983), earlier = age - .923 * f;
                    V d;
                    double l;
                    V p = Fly(earlier, out d, out l) + new V(0, 87 * f * f);
                    p += d.Perp * (165 * f * (Rnd(i + 2.14) - .5));
                    double k = Step(1.75, 2.34, earlier) * Step(4.74, 4.14, earlier) * Math.Sin(Pi * f);
                    Glow(80, p, 2 + 6 * Rnd(i + 4.56), i % 5 == 0 ? Pale : Jade, k * 1.21);
                }
            }

            double morph = Step(4.47, 4.76, age);
            Sword(81, tip, dir, len, .53 * Math.Sin(age * 3.7), 1 - morph);
            if (morph > 0)
            {
                // The hot spot is (8,8) on each 160 x 160 cursor image.
                double size = len / 1.27;
                Sprite(81, _art.Cursor, tip - dir * (.45 * Math.Sqrt(2) * size), size, size,
                    Math.Atan2(dir.Y, dir.X) + .75 * Pi, morph * Step(5.422, 5.08, age));
            }
            Glow(82, tip, 48, Jade, power * 1.14);
            if (power > .04)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    V bend = tip - dir * (len * .42) + dir.Perp * (sign * len * (.079 + .051 * Math.Sin(age * 7.3 + sign * 5)));
                    Bolt(82, tip, bend, 32, 1.43, sign + 53, age, power * .75, Gold);
                    Bolt(82, bend, tip - dir * (len * .79), 22, 1.21, sign + 43, age, power * .65, Pale);
                }
            }
            // Leave the flash at impact. Only the cursor should follow subsequent mouse movement.
            V impact = age > Landing ? PointerAt(Landing) : tip;
            Glow(82, impact, 125, Pale, burst * 2.17);
            Glow(82, impact, 320, Gold, burst, 7, -.13);
            if (age > 4.759 && age < 5.40)
            {
                double f = Step(4.759, 5.40, age), r = 6 + 112 * f * (2 - f);
                double shimmer = Range(4.76, 4.86, 4.96, 5.40, age);
                Glow(82, impact, 128, Jade, .28 * shimmer, 87);
                Glow(82, impact, 78, Gold, .47 * shimmer, 26, -.13);
                V a = impact + new V(r, 0);
                for (int i = 1; i <= 66; i++)
                {
                    V outward = D(Tau * i / 66);
                    V b = impact + outward * r;
                    double arc = .58 + .41 * Math.Sin(3 * Tau * i / 66 - f * 5);
                    Line(82, a, b, 1.29, Jade, arc * (1 - f) * (1 - f));
                    V spark = impact + outward * (r * (.46 + .71 * Rnd(i + 77))) - new V(0, 49 * f * f);
                    Glow(82, spark, 3 + 6 * Rnd(i + 6), i % 3 == 0 ? Gold : Jade, arc * shimmer);
                    a = b;
                }
            }
        }

        private void SkimLake(double age, V tip, V dir, double length)
        {
            // The sword passes through its own reflection just before the lake opens.
            double light = Range(2.64, 2.93, 3.17, 3.53, age);
            double depth = Math.Max(0, 820 - tip.Y);
            V mirror = tip + new V(0, 2 * depth + 22);
            Glow(79, mirror, .53 * length, Jade, .69 * light, 28);
            for (int i = 0; i < 44; i++)
            {
                double u = (i + Rnd(i + .37)) / 44, wave = .5 + .5 * Math.Sin(i * 15.9 + age * 18);
                V p = mirror + new V(-u * length * dir.X + 23 * (wave - .5),
                    u * (dir.Y * length + 39) + 16 * (Rnd(i + 4.2) - .5));
                Glow(79, p, 16 + 73 * wave, i % 5 == 0 ? Pale : Jade,
                    light * (.18 + .39 * wave) * (1 - .55 * u), 2 + 5 * wave);
            }
            // The wake spreads from earlier contact points even as the sword banks away.
            for (int i = 0; i < 54; i++)
            {
                double launch = 2.76 + .009 * i, dt = age - launch;
                if (dt <= 0 || dt >= .41) continue;
                V tangent;
                double len;
                V origin = Fly(launch, out tangent, out len);
                double power = light * Range(2.76, 2.94, 3.14, 3.24, launch) * Step(.41, .035, dt) * Step(3.36, 3.21, age);
                double spread = 6 + 265 * dt;
                for (int side = -1; side <= 1; side += 2)
                {
                    V p = new V(origin.X - 116 * dt, Math.Max(820, origin.Y) + 23 + side * spread * (.81 + .35 * Rnd(i + side * .3)));
                    double crest = power * (.34 + .65 * Rnd(i + side * 3.1));
                    Glow(79, p, 51 + 63 * dt, Ice, .46 * crest, 11 + 22 * dt);
                    Glow(79, p, 17 + 28 * Rnd(i + .9), side > 0 ? Pale : White, crest, 3.4);
                }
            }
            for (int i = 0; i < 78; i++)
            {
                double seed = 33.217 * i, launch = 2.77 + .414 * Rnd(seed);
                double dt = age - launch;
                if (dt <= 0 || dt >= .38) continue;
                V tangent;
                double len;
                V origin = Fly(launch, out tangent, out len);
                V velocity = new V(372 * (Rnd(seed + 1) - .8), -140 - 711 * Rnd(seed + 2));
                V p = origin + velocity * dt + new V(0, 27 + 1870 * dt * dt);
                double power = light * Step(.38, .15, dt);
                Line(80, p, p - (velocity + new V(0, 3740 * dt)) * .017, 1.39, Ice, power);
                Glow(80, p, 3 + 6 * Rnd(seed + 3), White, power);
            }
        }
    }
}

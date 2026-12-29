using System;

namespace FlyingSwordTrail
{
    // The turn of the film: silence, the sword out of the clouds, three decrees burnt into the sky,
    // then all of them drawn into the blade.
    internal sealed partial class HeavenScene
    {
        // Spread the hold over the approach and release so the array never stops rotating.
        private const double ChargeStart = 31.0, ChargeEnd = 31.45;
        private static double SceneTime(double age) { return age - (ChargeEnd - ChargeStart) * Step(30.72, 31.74, age); }

        private static readonly V[] DecreeBlows = { new V(Torn, .08) };

        private const double Lean = .40, RestTip = 175, Torn = 16.25;
        private static readonly double[] Stroke = { 21.50, 21.98, 24.35, 24.54, 24.73, 24.92, 28.22, 28.28, 28.34, 28.40 };
        private static readonly double[] Closing = { 22.45, 25.24, 28.52 };
        private static double Arrival(int k) { return 31.50 + .135 * k; }

        private static readonly double[] PointHeight =
        {
            Torn, 332, 16.96, 459, 18.37, 558, 19.20, 658, 20.40, 825,
            20.93, 864, 21.40, 805, 21.98, 609, 22.27, 592, 22.65, 658, 23.46, 671,
            24.30, 683, 24.98, 701, 25.49, 788, 26.40, 810, 27.42, 825,
            28.19, 837, 28.78, 910, 29.54, 922, 30.29, 937, 30.75, 944, 31.0, 954
        };

        // Time, eye height, eye depth, elevation and vertical field of view.
        // The lens closes on the point, then yields to the first decree.
        private static readonly double[] Shots =
        {
            14.40, 60, -1880, 17, 47,
            15.27, 60, -1860, 17.20, 47,
            16.58, 60, -1715, 17.95, 47,
            17.55, 60, -1470, 21.25, 48,
            18.37, 60, -1260, 25, 49,
            19.20, 69, -965, 32, 51,
            20.00, 85, -665, 42, 56,
            20.75, 102, -485, 48, 64,
            21.43, 95, -467, 47, 74,
            21.75, 70, -463, 48, 76,
            22.45, 66, -552, 48, 78,
            23.90, 65, -766, 49, 79,
            25.30, 66, -722, 43, 84,
            26.86, 63, -551, 45, 84,
            27.52, 61, -462, 45, 84,
            28.74, 63, -415, 40, 87,
            29.82, 58, -359, 41, 86,
            31.00, 51, -286, 42, 82,
            31.21, 123, -645, 48, 77,
            31.49, 460, -1490, 50, 47,
            31.68, 571, -1630, 44, 43,
            31.94, 571, -1570, 36, 43,
            32.14, 494, -1430, 29, 46,
            32.35, 414, -1160, 22, 50,
            32.59, 310, -773, 22, 56,
            32.80, 248, -510, 27, 64,
            32.94, 240, -470, 29, 66
        };

        // The sword loads up under each decree and settles lower after the blow.
        private static readonly double[] Descent =
        {
            15.54, 970, Torn, 825, Torn + .71, 650, 18.35, 555, 19.18, 474, 20.00, 395, 20.75, 333,
            21.34, 313, 22.18, 354, 22.51, 273, 22.79, 290, 23.36, 281,
            24.25, 278, 24.98, 305, 25.29, 191, 25.58, 217, 26.18, 210,
            27.46, 207, 28.20, 237, 28.65, 132, 29.10, 154, 29.70, 160,
            30.29, 123, 31, 105, 31.68, RestTip
        };

        // A smooth way through a table of keys that never overshoots. Each row starts with its time.
        private static double Along(double[] keys, int width, int column, double t)
        {
            int n = keys.Length / width, i = 0;
            if (t <= keys[0]) return keys[column];
            if (t >= keys[(n - 1) * width]) return keys[(n - 1) * width + column];
            while (t > keys[(i + 1) * width]) i++;
            double h = keys[(i + 1) * width] - keys[i * width], u = (t - keys[i * width]) / h;
            double a = keys[i * width + column], b = keys[(i + 1) * width + column];
            double m0 = Slope(keys, width, column, i, n) * h, m1 = Slope(keys, width, column, i + 1, n) * h;
            return ((2 * u - 3) * u * u + 1) * a + ((u - 2) * u + 1) * u * m0 + (3 - 2 * u) * u * u * b + (u - 1) * u * u * m1;
        }

        private static double Slope(double[] keys, int width, int column, int i, int n)
        {
            if (i == 0 || i == n - 1) return 0;
            double a = keys[(i - 1) * width + column], b = keys[i * width + column], c = keys[(i + 1) * width + column];
            double before = (b - a) / (keys[i * width] - keys[(i - 1) * width]), after = (c - b) / (keys[(i + 1) * width] - keys[i * width]);
            return before * after <= 0 ? 0 : 2 * before * after / (before + after);
        }

        // A blow that lands at zero and swings out.
        private static double Punch(double x) { return x <= 0 ? 0 : 1 - Math.Exp(-8 * x) * Math.Cos(15 * x); }
        private static double Fade(double x, double rate) { return x < 0 ? 0 : Math.Exp(-rate * x); }

        // How far the blows of the array still press the sky and the viewer down.
        private static double Press(double c)
        {
            if (c >= 32.94) return 0;
            double sum = 0;
            for (int k = 0; k < 10; k++) sum += (k < 2 ? .45 : k < 6 ? .22 : .12) * Fade(c - Stroke[k], 3.6) * Clamp((c - Stroke[k]) * 26);
            for (int n = 0; n < 3; n++) sum += (.8 + .3 * n) * Fade(c - Closing[n], 2.4) * Clamp((c - Closing[n]) * 26);
            for (int n = 0; n < 3; n++)
            {
                double t = c - Discharge(n) - .14;
                sum += (.54 + .30 * n) * Range(0, .059, .064, .33, t) * Step(31, 30.85, c);
            }
            return sum;
        }

        // Follow the second discharge down to the peaks, then rise with the return stroke.
        private static double Dip(double c) { return Range(25.35, 26.16, 26.22, 27.22, c); }
        private static double RecoilLift(double c) { return Range(26.47, 27.20, 27.21, 27.95, c); }

        private static double Skyward(double c) { return Range(28.94, 29.653, 29.663, 30.27, c); }
        private static double Earthward(double c) { return Range(29.765, 30.244, 30.29, 30.924, c); }

        private void Vantage(double c)
        {
            _sag = _maw = _swell = _swellAt = 0;
            _axis = new V(0, -(SkyHigh - RestTip) * Math.Tan(Lean));
            if (c >= 32.94)
            {
                Aim(new P3(0, 240, -470), new P3(0, 500, 0), 66);
                return;
            }
            double press = Press(c), pitch = Along(Shots, 5, 3, c) * Pi / 180 + .023 * press;
            // As the front falls, the camera yields and then catches the weight.
            double give = 0;
            for (int n = 0; n < 3; n++)
            {
                double dt = c - Closing[n];
                if (dt > -.06 && dt < .84)
                    give += (.48 + .27 * n) * Range(-.06, .09, .11, .84, dt);
            }
            pitch += .029 * give;
            P3 eye = new P3(0, Along(Shots, 5, 1, c), Along(Shots, 5, 2, c));
            // Ease out of the rebound in angle so the cloud centre stays on the axis.
            if (c < 15.27)
            {
                double fly = Step(15.27, 13.78, c);
                double high = Math.Atan2(SkyHigh - eye.Y, 171);
                double sky = Mix(Math.Atan2(SkyHigh - eye.Y, _axis.Y - eye.Z), high, fly);
                eye.Y += 105 * Range(13.64, 14.08, 14.09, 15.27, c);
                eye.Z = _axis.Y - (SkyHigh - eye.Y) / Math.Tan(sky);
                pitch = Mix(pitch, high - .18, fly) - .99 * Step(Upwards, 13.315, c);
                Aim(eye, eye + new P3(0, Math.Sin(pitch), Math.Cos(pitch)), 47 + 24 * fly);
                return;
            }
            P3 aim = new P3(0, Math.Sin(pitch), Math.Cos(pitch));
            double fov = Along(Shots, 5, 4, c) + .74 * press - 1.06 * give;
            if (c > Torn && c < 31.36)
            {
                // Keep the point on the axis. Let the storm travel around it.
                P3 tip = WorldTip(c);
                double y = Along(PointHeight, 2, 1, c);
                double elevation = Math.Atan2(tip.Y - eye.Y, tip.Z - eye.Z);
                double angle = elevation + Math.Atan((y - 540) * Math.Tan(fov * Pi / 360) / 540);
                aim = Mix(aim, new P3(0, Math.Sin(angle), Math.Cos(angle)), Range(Torn, 17.55, 31, 31.36, c));
            }
            Aim(eye, eye + aim, fov);
        }

        // Aim needs the world position before the current camera exists.
        private static P3 WorldTip(double c)
        {
            double y = Along(Descent, 2, 1, c);
            return new P3(0, y, -(y - RestTip) * Math.Tan(Lean));
        }

        private Colossus LastSword(double c, double age = Fall)
        {
            Colossus blade = new Colossus
            {
                Tip = WorldTip(c), Axis = new P3(0, Math.Cos(Lean), -Math.Sin(Lean)), Side = new P3(1, 0, 0),
                W = 330, Top = BladeEnd, Shine = .72 + .17 * Step(Torn, 20.1, c), Key = new P3(-.45, .35, -.82).Unit
            };
            // Frame the entire sword at a steady rate in log magnification.
            // Use the stage clock here. The seal clock slows almost to a stop during the charge.
            double track = Range(30.76, 30.93, 33.20, Fall, age);
            if (track > 0)
            {
                double pull = Range(30.76, 31.91, 32.62, Fall, age);
                double returnTrip = Step(32.62, Fall, age);
                double full = BladeWidth * Mix(968, 878, Step(31.77, 32.52, age));
                double near = Mix(748, 722, returnTrip);
                double width = near * Math.Pow(full / near, pull);
                double y = Mix(Mix(954, 1163, returnTrip) - 81 * Range(30.94, 31.51, 31.55, 31.91, age), 540 + .5 * full / BladeWidth, pull);
                double z = _focal * blade.W / width;
                double pitch = Mix(.36, .105, returnTrip) * (1 - pull);
                P3 axis = _camUp * Math.Cos(pitch) + _camAhead * Math.Sin(pitch);
                blade.Tip = Mix(blade.Tip, _eye + (_camAhead + _camUp * ((540 - y) / _focal)) * z, track);
                blade.Axis = Mix(blade.Axis, axis, track).Unit;
            }
            return blade;
        }

        private static double Turn(double c)
        {
            double wind = .071 * (c - Ascent) - .124 * Range(14.40, 17.40, 17.52, 20.8, c)
                + .23 * Step(17, 20.2, c) + 1.32 * Step(21.34, 24.72, c)
                + .75 * Step(24.9, 27.9, c) + 3.48 * Step(27.35, 31.73, c);
            if (c >= 32.77) return .02 * (c + ChargeEnd - ChargeStart - Ascent);
            wind -= .64 * Step(15.12, 13.65, c);
            return Mix(wind, Tau + .02 * (c + ChargeEnd - ChargeStart - Ascent), Step(31.06, 32.77, c));
        }

        private void Omen(double age)
        {
            double c = SceneTime(age), press = Press(c), fire = Range(21.18, 22.36, 31, 32, c);
            Vantage(c);
            Colossus b = LastSword(c, age);
            // The cloud keeps sinking as the point crosses it at y = 825.
            double sink = Range(15.25, Torn + .16, Torn + .18, 19.70, c);
            _sag = 175 * sink / Step(15.25, Torn + .16, Torn) + 52 * press;
            _swell = 139 * Range(Torn, Torn + .92, Torn + 1.08, 20.37, c);
            _swellAt = 275 + 1340 * Step(Torn, 20.25, c);
            for (int n = 0; n < 3; n++)
            {
                double t = c - Closing[n];
                if (t < 0 || t >= 3) continue;
                double shock = Fade(t, 2.6) * Step(0, .090, t);
                _sag += (45 + 31 * n) * shock;
                _swell = (151 + 71 * n) * Fade(t, 1.41) * Step(0, .08, t);
                _swellAt = 365 + (2300 + 290 * n) * t;
            }
            _axis.Y += _sag * Math.Tan(Lean);
            double height = Math.Max(0, (SkyHigh - _sag - b.Tip.Y) / b.Axis.Y);

            Dim(0, 1);
            double turn = Turn(c), dark = Math.Max(StormFloor, Along(Gloom, 2, 1, c));
            // The clouds part above the rising camera. The higher bank keeps its distance from the lens.
            double lift = 1710 * Range(31, 31.48, 31.92, 32.74, c);
            P3 eye = _eye;
            _eye.Y -= lift;
            _axis.Y -= lift * Math.Tan(Lean);
            _lampCount = _ringCount = 0;
            LampAt(1500, 2.35, 620, .54 * Flicker(c - 15.75));
            LampAt(2300, .95, 900, .50 * Flicker(c - 16.11));
            double answer = .65 * Flicker(c - 15.75) + Flicker(c - 16.11);
            LampRing(320, 215, answer);
            LampRing(160 + 310 * Step(Torn, 19.3, c), 390, Range(Torn - .42, Torn + .18, 19.6, 21.3, c) * (.44 + .56 * Flicker(c - Torn)));
            int layer = c < Upwards ? 0 : 2;
            Ceiling(layer, _art.Vortex, 0, FarCircle, turn, dark, 1);
            double horizon = Range(21.15, 22.23, 24.11, 24.60, c);
            Ceiling(layer, _art.VortexFar, FarCircle, Circles, turn, dark, 1, horizon: horizon);
            _lampCount = _ringCount = 0;
            _eye = eye;
            Thunderhead(c, answer);
            Seals(c, b);
            _eye.Y -= lift;
            double settle = Step(32.20, 32.94, c);
            LampRing(300, 420, .30 * settle);
            if (_lampCount + _ringCount > 0) Ceiling(3, _art.VortexGold, 0, Circles, turn, 0, 1, horizon: horizon);
            _eye = eye;
            _axis.Y += lift * Math.Tan(Lean);
            _swell = 0;

            if (c < Upwards) { Premonition(c, answer); return; }
            if (settle < 1)
            {
                Distance(c, press, fire, 1 - settle);
                Ledge(c, press, fire, (1 - settle) * (1 - Range(19.45, 20.23, 21.17, 22.32, c)) * Step(31.35, 31, c));
            }
            else Peaks(20, 150, .5, -260);
            double haze = Range(17.4, 19.1, 20.65, 21.81, c);
            if (haze > 0)
            {
                Sprite(21, _art.Maw, new V(960 + 60 * Math.Sin(c), 1080), 2400, 986, 0, .55 * haze, .74);
                Glow(21, new V(960, 851), 840, 0x718dca, .21 * haze, 294);
            }
            if (c < Torn) Premonition(c, answer);
            if (c < 31.45) Shroud(c, b, height);
            if (c > Torn) Blade(c, b, press);
            StillPoint(c, b, age);
            Embers(age - (ChargeEnd - ChargeStart) * Step(30.47, 32.04, age));
        }

        // Draw the last charge down the bevels. The light then climbs back up as the camera pulls away.
        private void StillPoint(double c, Colossus b, double age)
        {
            if (c <= 30.68 || c >= 31.37) return;
            double calm = Range(30.76, 31, 31, 31.31, c);
            double draw = Step(30.71, 31, c), launch = Step(31, 31.32, c);
            Dim(6, .59 * calm);
            Dim(23, .23 * calm);
            Dim(29, .12 * calm);
            Dim(47, .14 * calm);
            V point = At(b.Tip);
            double pulse = Step(ChargeStart - .12, ChargeEnd + .04, age);
            double heat = calm * (.45 + .55 * draw) * (1 - .46 * Math.Sin(pulse * Pi));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 32; j++)
                {
                    double u = j / 31.0;
                    double h = .01 + 2.21 * u;
                    double x = Outline(h, side > 0);
                    P3 p = b.At(h, x, 0);
                    _path[j] = At(p);
                    double glint = (u - 1.13 + 1.26 * pulse) / .14;
                    double w = Px(p) * b.W * (1 - u) * (1 - u) * (1 + 2.25 * Math.Exp(-glint * glint));
                    _fine[j] = .006 * w;
                    _wide[j] = .069 * w;
                }
                Ribbon(48, _path, 32, _wide, Gold, heat * .97);
                Ribbon(49, _path, 32, _fine, Pale, heat * 1.84);
            }
            Glow(48, point, 398, Gold, .60 * heat);
            Glow(49, point, 122, Pale, heat * 1.22);
            Glow(50, point, 32, White, heat * 1.33);
            Glow(49, point, 736 - 444 * pulse, Pale, .62 * heat, 9);
            if (launch <= 0) return;
            V head = At(b.At(launch * 3.7, 0, .055));
            double flash = Range(31, 31.099, 31.145, 31.33, c);
            Bolt(42, point, head, 35, 3.9, 713, c, flash * 1.33, Gold);
            Glow(43, head, 301, Pale, flash);
        }

        private static readonly double[] Gloom =
        {
            14.4, .78, 16.27, .57, 17.8, .73, 18.4, .82, 20.8, .74, 22.5, .59, 25.2, .58,
            28.4, .54, 31.0, .57, 31.45, .35, 32.1, .29, 32.94, .20
        };

        private static double Flicker(double x)
        {
            return Range(0, .056, .068, .83, x) * Math.Exp(-2.85 * Math.Max(0, x - .066));
        }

        // ------------------------------------------------------------------ land and mist

        private void Distance(double c, double press, double fire, double strength)
        {
            V h = Afar(0, 0);
            double low = Dip(c), height = 150 + 27 * low;
            // Haze takes the hard edge from the far mist, and the fire colours it.
            Glow(4, new V(960, h.Y - 6), 2600, 0x9eaaff, .20 * strength, 120);
            Glow(4, new V(960, h.Y - 10), 2300, Gold, strength * fire * (.10 + .30 * press), 170);
            Peaks(20, height, .50 + .2 * strength + .18 * press, -260, .16 * fire + .30 * press);
            // Below the strip the same mist runs on into the dark.
            double y = h.Y + height * .70 - 1, v = .985;
            if (_halfHeight <= 540 && y < Bottom)
            {
                int g = Grid(20, _art.Horizon, 9, 3);
                for (int j = 0; j < 3; j++)
                for (int i = 0; i < 9; i++)
                    Node(g + j * 9 + i, new V(Mix(Left - 9, RightEdge + 9, i / 8.0), Mix(y, Bottom + 9, j / 2.0)), .1 + .1 * i, v + .012 * (j & 1), strength * (.70 + .18 * press) * (1 - .42 * j));
            }
            if (low > .01)
            {
                // The clouds roll away from the ridge under each return stroke.
                for (int i = 0; i < 3; i++)
                {
                    double t = c - 25.69 - i * .34;
                    if (t < 0 || t > 1.44) continue;
                    double width = (680 + 2100 * t) * (1 + .22 * i);
                    V center = new V(960 + (h.X - 960) * .61, h.Y + 99 + i * 11 + 17 * t);
                    Sprite(21, _art.Maw, center, width, .108 * width, 0, low * Range(0, .27, .76, 1.44, t), .53);
                }
            }
            // The weight of the sword pushes the mist away in rings.
            for (int i = 0; i < 4; i++)
            {
                double x = i == 0 ? c - Torn - .19 : c - 17.81 - .71 * i;
                if (x <= 0 || x > 3) continue;
                double r = 500 + 1500 * Math.Pow(x, .8);
                P3 centre = new P3(0, -14, 0), side = new P3(1, 0, 0);
                double v1 = 1;
                if (_halfHeight > 540)
                {
                    // Tall frames see the near edge of the mist. Clip the last row before projection.
                    side = _camRight;
                    v1 = Clamp(.5 + (Far(centre) - 28) / (2 * r * _camUp.Y));
                }
                P3 away = new P3(-side.Z, 0, side.X) * r;
                Card(21, _art.Maw, centre + away * (1 - v1), side * r, away * v1, .75 * Step(0, .5, x) * Step(3, 1.2, x), .62, 0, 0, 1, v1, 14);
            }
        }

        // Pavilion and pines close to the viewer give the scale. They stay in the corners of any screen.
        private void Ledge(double c, double press, double fire, double strength)
        {
            const double left = 506 / 896.0, right = 514 / 896.0;
            double size = .60 + .31 * Earthward(c), h = 567 * size;
            double sink = .85 * Math.Max(0, Afar(0, 0).Y - 905);
            double y = Bottom + 6 + Math.Min(sink, h * (.62 + .38 * Step(15.14, 14.12, c)));
            double light = .42 + .35 * press + .16 * fire;
            Quad(60, _art.Ledge, new V(Left - 4, y - h), new V(Left - 4 + 506 * size, y - h), new V(Left - 4 + 506 * size, y), new V(Left - 4, y), strength, Clamp(light), 0, 0, left, 1);
            Quad(60, _art.Ledge, new V(RightEdge + 4 - 382 * size, y - h), new V(RightEdge + 4, y - h), new V(RightEdge + 4, y), new V(RightEdge + 4 - 382 * size, y), strength, Clamp(light), right, 0, 1, 1);
        }

        // ------------------------------------------------------------------ the sword

        private void Premonition(double c, double flash)
        {
            V eye = At(Sky(0, 0));
            // The last cold light of the flight travels inside the cloud.
            double caught = Range(14.92, 15.47, 15.58, 16.61, c) + .33 * Range(14.08, 14.58, 14.99, 15.4, c);
            Glow(5, eye, 318, 0x89ffd7, .22 * caught, 202);
            Glow(5, eye, 650, 0x92caff, .32 * flash, 350);
            // Follow all seventy-two swords out of the spray without cutting away from the vortex.
            if (c < 15.80)
            {
                P3 centre = Sky(0, 0);
                for (int i = 0; i < Fleet.Length; i++) Tumble(i, c, centre);
                LensWater(c);
            }
            if (c < 15.22) return;
            for (int i = 0; i < 4; i++)
            {
                double t = c - 15.49 - .23 * i;
                if (t <= 0 || t >= .56) continue;
                V arm = D(i % 2 == 0 ? .38 - i * .29 : 2.64 + .24 * i);
                double charge = Flicker(t) * Step(.56, .37, t) * Step(Torn, Torn - .13, c) * (.57 + .19 * i);
                V cloud = eye + arm * (220 + 541 * Step(0, .19, t));
                Bolt(5, cloud, eye, 162, 2.4, 494 + i, c, charge * 1.08, 0xaed7ff);
                V lead = Mix(cloud, eye, Step(0, .13, t));
                Bolt(10, cloud, lead, 177, 1.7, 589 + i, c, charge * .61, 0xc1eaff);
                Glow(10, lead, 206, 0xbadfff, .32 * charge);
                Glow(5, cloud, 307, 0xbadfff, .23 * charge);
            }
        }

        // Three depth slices of the storm. The two upper banks move behind the point.
        // The base of the nearest cloud stays over the end of the exposed mesh.
        private void Thunderhead(double c, double flash)
        {
            double veil = Step(22.40, 20.03, c);
            if (veil <= 0) return;
            P3 middle = Sky(0, 0);
            V lip = At(middle);
            double gather = Range(14.26, 15.98, 16.24, 18.15, c);
            double lift = Step(Torn, 20.4, c);
            double rush = Step(13.63, 15.25, c);
            double wake = Step(Torn, 18.15, c);
            double open = Step(19.02, 21.56, c);
            double squeeze = Step(14.88, 16.31, c);
            double scale = Math.Max(.38, Math.Min(1.76, Px(middle) / .69));
            double cold = .60 * flash + .48 * Flicker(c - Torn);
            for (int j = 0; j < ForkAt.Length; j++)
                cold += .27 * Flicker(c - ForkAt[j]);
            for (int k = 0; k < 3; k++)
            {
                bool front = k == 2;
                double reveal = front ? Step(14.94, 16.18, c) : 1;
                double alpha = front ? reveal * Step(22.40, 21.57, c) : veil;
                if (alpha < .01) continue;
                const int nx = 43, ny = 25;
                int v = Grid(front ? 35 : c < Upwards ? 0 : 3, front ? _art.Scud : k == 1 ? _art.Shelf : _art.Vault, nx, ny, alpha);
                double span = front ? 2.32 : 2.86;
                double depth = front ? 1.16 : 1.915;
                double unit = front ? 940 * scale : 1100 + k * 80 + (scale - 1) * (245 + 248 * k);
                double t = c - Torn;
                double wind = k == 0 ? .028 : k == 1 ? -.073 : .019;
                double drift = front ? 0 : k == 0 ? .081 : -.012;
                double rise = front ? -.29 * (1 - squeeze) - .078 * lift : .063 - .026 * k;
                double power = (front ? .73 : k == 0 ? .71 : .66) - .20 * gather - .14 * open;
                double arc = front ? 0 : (.41 * (rush - 1) + .24 * lift + .49 * open) * (1 + .67 * k);
                for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    double u = (double)i / (nx - 1), w = (double)j / (ny - 1);
                    double x = (u - .5) * span, y = w * depth - (front ? .64 : .82);
                    double r = x * x + y * y;
                    double centre = 1 / (1 + r * 7);
                    double push = wake * centre;
                    double roll = wind * t * (.42 + centre) + .03 * Math.Sin(4 * x + 1.57 * k + .68 * t);
                    double yaw = arc * (.42 + .58 * centre) + roll;
                    double cs = Math.Cos(yaw), sn = Math.Sin(yaw);
                    double dx = (cs * x - sn * y) * (1 + .52 * push) + drift + wind * t * (front ? .56 : .72);
                    double dy = (cs * y + sn * x) * (1 + .36 * push) + rise + .014 * Math.Cos(7 * x + y * 4.2 + k - 1.12 * t);
                    double light = power + cold * (.31 + .64 * centre) + (front ? .14 * centre * squeeze : 0);
                    if (!front) light *= 1 - .29 * Step(.19, .71, dy);
                    V p = lip + new V(dx, dy) * unit;
                    Node(v++, p, u, w, Clamp(light));
                }
            }
        }

        private void Shroud(double c, Colossus b, double height)
        {
            if (c < 15.24) return;
            V lip = At(Sky(0, 0));
            if (c < Torn + 1.12)
            {
                // The last light of the small swords passes to the point as it pierces the cloud.
                V spark = c <= Torn ? lip : At(b.Tip);
                double gather = Step(15.24, Torn, c), burst = Pulse(Torn, .12, c);
                double cold = Range(15.24, 15.85, Torn + .28, Torn + 1.12, c);
                Glow(37, spark, 231 - 132 * gather + 172 * burst, 0x7bffde, cold * (.76 + burst * .32), 184 - 80 * gather);
                Glow(38, spark, 53 - 33 * gather, 0xd9ffff, cold * (1.51 + burst * .72), 67 - 34 * gather);
            }
            if (c <= Torn) return;

            double rise = Step(30.76, 30.94, c);
            double along = Mix(height / b.W + .48 * Step(Torn + .25, 20.0, c), BladeEnd, rise);
            P3 crown = b.At(along, 0, 0);
            V head;
            if (!See(crown, out head)) return;
            if (c < 21.2) SkyFire(c, b, along);
            const double coverStart = 21.34;
            if (c < coverStart) return;
            double size = Math.Min(1050, b.W * Px(crown));
            if (head.Y < -size * 2 && c > 21.2) return;
            double density = Range(coverStart, 22.45, 30.77, 30.95, c);
            double cover = .79;
            if (density > 0)
            {
                Curtain(35, 0, head - new V(.43 * size, 1.14 * size), new V(.32 * size, 1.68 * size), new V(size * .81, 0), density, .69);
                Curtain(35, 3, head - new V(-.36 * size, .91 * size), new V(-.32 * size, 1.34 * size), new V(size * .70, 0), density, .77);
            }
            // Wrap the bright bevels as well as the centre, especially on the low-angle shot.
            double bank = Range(23.61, 24.38, 29.12, 30.19, c);
            if (bank > 0)
            {
                for (int i = -1; i <= 1; i++)
                {
                    double drift = .077 * Math.Sin(1.83 * c + 2 * i);
                    V p = head + new V(size * (.52 * i + drift), -size * (.05 + .11 * i));
                    Tile2(36, _art.Shreds, 3, 3, i < 0 ? 0 : i == 0 ? 4 : 7,
                        p, size * 1.65, size * .99, .19 * i + drift, bank * .82, .63);
                }
            }
            const double loose = 1;
            for (int flank = -1; flank <= 1; flank += 2)
            {
                double shift = .36 + .09 * Math.Sin(2.72 * c + flank);
                V p = head + new V(flank * size * shift, -size * .34);
                Curtain(35, flank < 0 ? 0 : 3, p, new V(-flank * size * .41, size * (.67 + .36 * loose)),
                    new V(flank * size * .54, -size * .09), density, cover);
            }
            for (int i = -4; i <= 4; i++)
            {
                double f = Frac((c - 18.05) / (2.15 + Rnd(i + 7)) + Rnd(1.7 * i));
                double side = i / 4.0, flare = Math.Abs(side);
                double hang = (.27 + .52 * Rnd(i + .4) + .44 * f) * (1 - .56 * rise);
                hang = Mix(.335 + .51 * flare, hang, Step(18.26, 19.7, c));
                V p = head + new V(side * size * (.76 + .39 * loose), -size * (.28 + .14 * flare));
                V wind = new V(side * (.09 + .46 * loose), 1);
                Curtain(35, (i + 4) % 4, p, wind * (size * hang), new V(size * .38, -side * size * .08),
                    density * (1 - .8 * flare) * Step(0, .13, f) * Step(1, .78, f), cover);
            }
        }

        private static readonly double[] ForkAt = { 17.08, 18.18, 19.37, 20.68 };
        private void SkyFire(double c, Colossus b, double along)
        {
            for (int i = 0; i < ForkAt.Length; i++)
            {
                double dt = c - ForkAt[i];
                if (dt < 0 || dt > .52) continue;
                double side = (i & 1) == 0 ? -1 : 1, charge = Flicker(dt) * Step(.52, .31, dt);
                double h = along * (.15 + .53 * Rnd(i + .15));
                V p = At(b.At(h, Outline(h, side > 0) * .93, 0));
                V q = new V(960 + side * (660 + 640 * Rnd(i + 8.1)), 20 + 410 * Rnd(i + .4));
                double width = 3.21 + 1.24 * Rnd(i + 2.38);
                Forked(10, p, Mix(p, q, .22 + .78 * Step(0, .07, dt)), 301, width, 438 + i, c, charge * 1.58, 0x9eaaff);
                Glow(11, p, 520, 0x9eaaff, charge * .55, 260);
                Glow(32, p, 68, 0xbcdcff, charge * .88, 44);
            }
        }

        private static readonly double[] CurtainX = { 0, 428, 620, 1094, 1528 };
        private void Curtain(int layer, int k, V top, V down, V half, double alpha, double light)
        {
            Quad(layer, _art.Curtain, top - half, top + half, top + down + half, top + down - half, alpha, light, (CurtainX[k] + 1) / 1528, 0, (CurtainX[k + 1] - 1) / 1528, 1);
        }

        private void Blade(double c, Colossus b, double press)
        {
            double exposed = Math.Max(0, (SkyHigh - _sag - b.Tip.Y) / (b.Axis.Y * b.W));
            b.Top = Mix(exposed + .48 * Step(Torn + .25, 20.0, c) + .80 * Step(18.94, 20.02, c), BladeEnd, Step(30.76, 30.94, c));
            if (b.Top < .001) return;
            double charge = 0;
            for (int k = 0; k < 10; k++) charge += Step(0, .06, c - Arrival(k));
            double cold = Range(Torn, Torn + .28, 20.98, 21.61, c);
            b.Edge = .1 * charge + .45 * press * Step(21.4, 21.6, c) + .43 * Range(27.8, 31, 31.4, 32.3, c);
            b.FlashPower = .33 * press;
            foreach (double stroke in ForkAt) b.FlashPower += .75 * cold * Flicker(c - stroke);
            b.Key = new P3(-.38 + .29 * Math.Sin(1.53 * c), .36, -.82).Unit;
            b.Edge += .62 * RecoilLift(c);
            b.Flash = b.At(1.4 + .5 * Math.Sin(3 * c), -.55, .52);
            b.FlashReach = 520;
            if (c > 30.85 && c < 32.84)
                Hilt(29, b, HiltView.Side, Range(30.85, 30.94, 32.66, 32.84, c));
            double mist = Range(18.2, 20.2, 30.76, 30.94, c);
            Steel(30, b, mist * (1.31 + 1.36 * Range(23.61, 24.38, 29.12, 30.19, c)));
            if (c > 18.28 && c < 21.85) CatchSky(b, c);
            for (int k = 0; k < 10; k++)
            {
                double dt = c - Arrival(k);
                if (dt < 0) continue;
                Rune(33, b, k, 1.15 + 1.24 * Fade(dt, 9) * Step(32.94, 32.75, c));
            }
            if (cold > 0) Gleam(32, b, c, cold);
            if (c > 16.57 && c < 21.12) Condensation(c, b);
            if (c > 20.11 && c < 21.43)
            {
                DrawCurrent(c, b);
                SpineFlash(b, c);
            }
            double power = (.58 * Step(21.70, 22.46, c) + .42 * Step(24.8, 28.9, c)) * Step(33.21, 33.13, c);
            power *= 1 - Range(30.86, 31, 31, 31.13, c);
            // The cloud lip obscures the arcs as well as the blade.
            if (power > 0) Crawl(c < 31.45 ? 33 : 38, b, c, power * (.62 + .24 * Range(28.45, 29.2, 31, 31.29, c)));
            if (c > 31.38) BrandStorm(c, b);
        }

        // Vapour caught by the bevel slips towards the tip and tears away into the updraft.
        private void Condensation(double c, Colossus b)
        {
            double light = Range(16.57, 17.83, 20.19, 21.12, c);
            double flash = Flicker(c - 18.09) + Flicker(c - 19.29) + Pulse(20.32, .123, c);
            for (int j = 0; j < 94; j++)
            {
                int side = j % 2 == 0 ? 1 : -1;
                double seed = Rnd(j + 1.73);
                double u = Frac((c - 16) * (.49 + seed * .53) + Rnd(j + .28));
                double drift = Step(.31, 1, u);
                double s = Math.Min(1.89, b.Top) * (.79 - .68 * u + .19 * Rnd(j + .9));
                double air = .01 + drift * (.12 + .57 * Rnd(.85 + j));
                P3 p = b.At(s, Outline(s, side > 0) + side * air, seed * .26 - .07);
                V q;
                if (!See(p, out q)) continue;
                double radius = Px(p) * b.W, r = (.001 + seed * seed * .0023) * radius;
                double glow = light * Range(0, .23, .54, 1, u) * (.52 + .53 * flash);
                V tail = q + new V(.009 - side * drift * .019, -.021 - .024 * seed) * radius;
                Line(34, q, tail, Math.Max(.84, r * .29), 0x94fff1, glow * .78);
                Glow(34, q, .6 + r, White, .45 * glow, 1.8 * r);
            }
        }

        // Light from each impact runs along the spine without changing the blade surface.
        private void SpineFlash(Colossus b, double c)
        {
            double t = c - 20.22, heat = Range(0, .13, .66, .93, t);
            if (heat <= 0) return;
            double head = .112 / BladeWidth * (1 - Step(.07, .92, t));
            int n = 0;
            for (int i = 0; i < 38; i++)
            {
                double u = i / 37.0, s = head + .78 * u - .23;
                if (s < .062) continue;
                SectionAt point = SectionAtBlade(s);
                double a = .21 * Math.Sin(14 * s + 8 * c) + .10 * Math.Sin(32 * s - c * 12);
                double x = point.Center + a * Math.Min(point.Spine, .08);
                P3 p = b.At(s, x, point.Height(x));
                V q = At(p);
                double radius = Px(p) * b.W;
                double pulse = Step(0, .18, u) * Pulse(.315, .27, u) * Step(.91, .44, u);
                _path[n] = q;
                _fine[n++] = radius * (.006 * pulse);
                if (i % 3 == 0) Glow(35, q, radius * .075, Gold, .22 * pulse * heat);
                if (i == 11) Glow(35, q, radius * .21, Gold, .39 * heat);
            }
            Ribbon(35, _path, n, _fine, Pale, .29 * heat);
        }

        // Reflections ride the original bevels. The cloud image turns as the viewpoint passes the first joint.
        private void CatchSky(Colossus b, double c)
        {
            double close = Range(18.28, 19.45, 21.05, 21.85, c);
            double flash = .57 * Flicker(c - 19.29) + .67 * Flicker(c - 19.71)
                + Pulse(20.32, .091, c) + .81 * Pulse(20.56, .12, c) + .43 * Flicker(c - 20.78);
            const int cols = 49;
            const double stride = .016;
            if (close < .01) return;
            int rows = 1 + (int)Math.Ceiling(b.Top / stride);
            double glint = .28 * Flicker(c - 19.71) + .87 * Pulse(20.32, .14, c) + .68 * Pulse(20.57, .16, c);
            int gold = glint * close < .012 ? -1 : Grid(32, _art.VortexGold, cols, rows, .84 * glint * close);
            int sky = Grid(31, _art.Maw, cols, rows, close * (.32 + .14 * flash));
            for (int j = 0; j < rows; j++)
            {
                double s = Math.Min(j * stride, b.Top);
                SectionAt section = SectionAtBlade(s);
                double wave = Pulse(1.56, .37, s);
                for (int i = 0; i < cols; i++)
                {
                    double f = i * 2.0 / (cols - 1) - 1;
                    double x = section.Center + section.Half * (.97 * f);
                    double h = section.Height(x);
                    double slope = (section.Height(x + .050) - section.Height(x - .050)) / .100;
                    P3 p = b.At(s, x, h);
                    P3 n = (b.Face - b.Side * slope).Unit, v = (_eye - p).Unit;
                    P3 ray = n * (2 * n.Dot(v)) - v;
                    double edge = Math.Abs(f);
                    double bevel = Step(.2, .57, edge);
                    double u = .49 + .048 * (20.35 - c) + .081 * ray.X * (.22 + .78 * bevel) + .229 * f;
                    double y = .5 + .128 * ray.Y * (.24 + .76 * bevel) + .224 * (1.27 - s) + .069 * (20.22 - c);
                    double light = (.68 + .30 * edge - .46 * wave * (1 - bevel)) * Step(b.Top, b.Top - .95, s);
                    double warm = (.16 + .55 * wave + .26 * edge) * Step(.97, .75, edge) * (.24 + .76 * bevel);
                    if (gold >= 0)
                        Spot(gold + j * cols + i, p, Clamp(.55 + .116 * ray.X * bevel + .29 * f),
                            Clamp(.42 + .12 * ray.Y * bevel + .23 * (1.56 - s)), warm);
                    Spot(sky + j * cols + i, p, Clamp(u), Clamp(y), light);
                }
            }
        }

        // Keep each fork attached to a point on the moving channel. Return strokes reuse that channel.
        private readonly V[] _channel = new V[129], _branch = new V[33];
        private readonly double[] _coreWidth = new double[129], _spillWidth = new double[129];

        private void Forked(int layer, V start, V end, double spread, double radius, int seed, double time, double power, int tint)
        {
            if (power < .025) return;
            V axis = end - start;
            double length = axis.Length;
            if (length < 2) return;
            V tangent = axis / length, normal = tangent.Perp;
            double tick = 7.72 * time + Rnd(seed) * 3, phase = Math.Floor(tick);
            double shift = Step(.23, .84, tick - phase);
            int segments = spread > 230 ? 128 : spread > 98 ? 64 : spread > 40 ? 32 : 16;
            int branches = length < 121 ? 0 : length < 350 ? 3 : 12;
            for (int arm = 0; arm <= branches; arm++)
            {
                V[] path = arm == 0 ? _channel : _branch;
                int count = segments;
                double id = seed * 71.96 + arm * 123.16;
                double reach = Math.Min(.34 * length, spread), width = radius * .8, energy = power;
                V across = normal;
                if (arm == 0)
                {
                    path[0] = start;
                    path[count] = end;
                }
                else
                {
                    int k = 1 + (int)((segments - 2) * (.03 + .79 * Rnd(id + 8)));
                    double dir = (arm % 2 == 0 ? 1 : -1) * (.32 + .49 * Rnd(id + 5));
                    double distance = length * (.037 + .174 * Rnd(id + 4));
                    count = length > 353 ? 32 : 16;
                    path[0] = _channel[k];
                    path[count] = path[0] + (tangent * (.3 + .76 * Rnd(id + 7)) + normal * dir) * distance;
                    across = (path[count] - path[0]).Unit.Perp;
                    reach = .33 * distance;
                    width *= .22 + .33 * Rnd(33 + id);
                    energy *= 1.43 * (.41 + .59 * Rnd(96 + id));
                }
                for (int gap = count / 2; gap > 0; gap /= 2)
                {
                    for (int i = gap; i < count; i += gap * 2)
                    {
                        double key = id + 714.32 * i + phase;
                        double curve = Mix(Rnd(key), Rnd(key + 1), shift) - .5;
                        path[i] = Mix(path[i - gap], path[i + gap], .42 + .16 * Rnd(i + id)) + across * (reach * curve * 1.26);
                    }
                    reach *= .581;
                }
                V previous = path[0];
                for (int i = 1; i < count; i++)
                {
                    V center = path[i];
                    path[i] = Mix(center, (previous + path[i + 1]) * .5, .46);
                    previous = center;
                }
                for (int i = 0; i <= count; i++)
                {
                    double fade = arm > 0 ? 1.0 - .96 * i / count : 1 - .42 * i / count;
                    double taper = layer == 10 ? 1 + .26 * Math.Sin(i * .14 + id) : 1;
                    double size = width * taper * fade * (.70 + .48 * Rnd(id * 3 + i));
                    _coreWidth[i] = Math.Max((arm > 0 ? .39 : .57) / Math.Max(.5, _sx), size);
                    _spillWidth[i] = size * 6.9;
                }
                if (arm == 0) Ribbon(layer, path, count + 1, _spillWidth, tint, .33 * energy);
                Ribbon(layer, path, count + 1, _coreWidth, arm == 0 ? White : tint, energy * (arm == 0 ? 2.25 : .78));
            }
        }

        // Current gathers at the first joint, crosses the two bevels, then runs down to the point.
        private void DrawCurrent(double c, Colossus b)
        {
            double node = .112 / BladeWidth;
            for (int side = -1; side <= 1; side += 2)
            {
                double dt = c - (side < 0 ? 20.21 : 20.45);
                double life = Range(0, .076, .22, .44, dt) + .63 * Range(.44, .53, .55, .82, dt);
                if (life > 0)
                {
                    int seed = 259 + 59 * side + (dt >= .44 ? 309 : 0);
                    double x = .085 * side;
                    V joint = At(b.At(node, x, Lift(node, x)));
                    V rim = At(b.At(node + .23 * side, Outline(node + .23 * side, side > 0), 0));
                    V knee = rim + new V((246 + 165 * Rnd(seed)) * side, -146 + 213 * side + 92 * Math.Sin(7 * c));
                    V sky = knee + new V(655 * side, -423 * side + 137 * Math.Sin(8.2 * c));
                    double surge = life * (.54 + .58 * Flicker(dt) + .3 * Pulse(.12, .08, dt));
                    Forked(38, joint, rim, 95, 3.48, seed, c, surge, 0xe0fff9);
                    Forked(38, rim, sky, 435, 6.75, seed + 2, c, surge, 0xc1eaff);
                    Glow(36, Mix(rim, sky, .34), 595, 0x9eaaff, .28 * surge);
                    Forked(38, rim, rim + new V(side * 293, 376), 128, 1.92, seed + 7, c, .68 * surge, 0x9eaaff);
                    double spray = Pulse(.12, .072, dt) + .5 * Pulse(.54, .05, dt);
                    if (spray > .01) Tile2(39, _art.Impact, 2, 2, side < 0 ? 1 : 0, joint, 407, 299, side * 1.26, .76 * spray);
                    Glow(39, joint, 264, Pale, life * .76);
                    Glow(39, rim, 236, 0xc1eaff, .81 * surge);
                    Glow(39, rim, 57, White, 1.32 * surge);
                }
                double flow = c - 20.42 - .074 * side;
                double run = Step(0, .68, flow);
                double power = Range(0, .08, .52, .75, flow);
                if (power <= 0) continue;
                V prev = new V();
                for (int k = 0; k <= 7; k++)
                {
                    double u = k / 7.0, s = node * (1 - run) + .72 * u;
                    double edge = Outline(s, side > 0);
                    V p = At(b.At(s, edge + .027 * Math.Sin(42 * c + k * 8.4), 0));
                    double heat = power * (1 - .86 * u);
                    if (k > 0) Forked(38, prev, p, 25, 1.95, 304 + 19 * side + k, c, heat, 0xcffee2);
                    else Glow(38, p, 114, 0x83ffd2, power);
                    prev = p;
                }
            }
        }

        private void BrandStorm(double c, Colossus b)
        {
            for (int k = 0; k < 10; k++)
            {
                double t = c - Arrival(k);
                if (t < 0 || t > .32) continue;
                V anchor = BrandPoint(b, k);
                double heat = Fade(t, 9) * Step(.32, .16, t);
                double burst = 172 + 327 * Step(0, .27, t);
                Tile2(37, _art.Impact, 2, 2, k, anchor, burst, .67 * burst, k * 1.83, .58 * heat);
                for (int side = -1; side <= 1; side += 2)
                {
                    V end = anchor + new V(side * (220 + 480 * Step(0, .19, t)), 286 * (Rnd(43 * k + side) - .5));
                    Bolt(29, anchor, end, 120, 2.6, 97 + k * 3 + side, c, heat * 1.13, Gold);
                }
            }
        }

        private readonly V[] _path = new V[40];
        private readonly double[] _wide = new double[40], _fine = new double[40];

        private void Gleam(int layer, Colossus b, double c, double power)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double head = b.Top * (1.15 - Frac((c - Torn) / 1.9) * 1.4);
                for (int part = 0; part < 9; part++)
                {
                    double from = b.Top * part / 9, to = b.Top * (part + 1) / 9, mid = (from + to) * .5, near = Pulse(head, .28 * b.Top, mid);
                    int n = 0;
                    for (int i = 0; i < 6; i++)
                    {
                        double s = Mix(from, to, i / 5.0);
                        P3 p = b.At(s, Outline(s, side > 0), 0);
                        V v;
                        if (!See(p, out v)) break;
                        _path[n] = v; _wide[n] = Px(p) * b.W * .030; _fine[n++] = Math.Max(1, Px(p) * b.W * .005);
                    }
                    Ribbon(layer, _path, n, _wide, 0x9eaaff, power * (.05 + .28 * near));
                    Ribbon(layer, _path, n, _fine, White, power * (.16 + 1.2 * near));
                }
            }
            V tip = At(b.Tip);
            double r = Px(b.Tip) * b.W;
            Glow(layer, tip, r * .30, 0x9eaaff, .55 * power);
            Glow(layer, tip, r * .06, White, 1.6 * power);
        }

        // Golden thunder that crawls along the blade. Every arc lives for a moment, then another one starts somewhere else.
        private void Crawl(int layer, Colossus b, double c, double power)
        {
            for (int i = 0; i < 13; i++)
            {
                double rate = 3.1 + 3.6 * Rnd(i * 3.7), time = c * rate + 9 * Rnd(i + .4), x = Frac(time), seed = i * 17.3 + Math.Floor(time) * 5.71;
                if (Rnd(seed) > .25 + .6 * power) continue;
                double side = Rnd(seed + 1) < .5 ? -1 : 1, from = Math.Min(b.Top, Mix(BladeEnd, 1.88, Step(32.3, 32.87, c))) * .95 * Math.Pow(Rnd(seed + 2), 1.2), span = (.30 + .95 * Rnd(seed + 3)) * (Rnd(seed + 6) < .5 ? -1 : 1);
                bool over = Rnd(seed + 4) < .30;
                double body = Rnd(seed + 5), thick = .0032 + .011 * body * body * body, beat = Math.Floor(c * 36);
                double energy = power * Math.Pow(1 - x, 1.4) * (.65 + .35 * Rnd(seed + beat)), run = Math.Min(1, .35 + 2.2 * x);
                int n = 0;
                for (int j = 0; j < 15; j++)
                {
                    double t = j / 14.0, s = from + span * run * t;
                    // Across the blade, displace the arc along the spine too.
                    if (over) s += .22 * Math.Sin(Pi * t) * (Rnd(seed + 13 * j) + .47 * Rnd(beat + j + seed) - .735);
                    if (s < .02 || s > b.Top) break;
                    double half = HalfWidth(s), jolt = .5 * (Rnd(seed + 3.1 * j + beat) + Rnd(seed + 3.1 * j)) - .5;
                    double across = over ? side * half * Math.Cos(Pi * t) + .16 * jolt : side * (half + .11 * jolt + .012);
                    P3 p = b.At(s, across + SectionAtBlade(s).Center, .11);
                    V v;
                    if (!See(p, out v)) break;
                    double taper = Math.Sin(Pi * (.12 + .84 * t)), w = Px(p) * b.W;
                    _path[n] = v; _wide[n] = w * thick * 6.5 * taper; _fine[n++] = Math.Max(.9, w * thick * taper);
                }
                if (n < 3) continue;
                Ribbon(layer, _path, n, _wide, Gold, .42 * energy);
                Ribbon(layer + 1, _path, n, _fine, body > .5 ? White : Pale, 2.2 * energy);
                // Some of it leaps off the edge into the air.
                if (!over && Rnd(seed + 7) < .6)
                {
                    V root = _path[n / 2], out_ = (root - At(b.At(from + span * run * .5, 0, 0))).Unit;
                    double reach = Px(b.Tip) * b.W * (.12 + .30 * Rnd(seed + 8));
                    Bolt(layer, root, root + out_ * reach + out_.Perp * (reach * (Rnd(seed + 9) - .5) * 1.4), reach * .5, Math.Max(.7, reach * .010), (int)(seed * 7), c, 1.1 * energy, Gold);
                }
            }
        }

        // ------------------------------------------------------------------ the array

        private SealPainter _seals;

        private void Seals(double c, Colossus b)
        {
            if (c < 20.95 || c > 32.82) return;
            if (_seals == null) _seals = new SealPainter(this);
            _seals.Draw(c, b);
            for (int n = 0; n < 3; n++)
            {
                double t = c - Closing[n], hit = Fade(t, 5) * Step(0, .066, t);
                double r = n == 0 ? 710 : n == 1 ? 1480 : 2900;
                LampRing(r, r * .34, (.12 + .69 * hit) * Step(-.32, .02, t) * Step(.48, 0, c - 31 - .36 * n));
                if (t > 0) LampRing(r + 2700 * t, 310 + 520 * t, 1.26 * Fade(t, 2.8) * Step(0, .052, t));
            }
            Pillars(c, b);
            Reckoning(c, b);
            if (c > 30.38 && c < 31) Convergence(c, b);
            double third = c - Closing[2];
            if (third >= 0 && third < .70)
            {
                V point = At(b.Tip);
                double burn = .48 * Range(0, .114, .15, .70, third) * Fade(third, 2.8);
                double radius = 280 + 960 * Step(0, .53, third);
                Glow(16, point, radius, Gold, .77 * burn, radius * .23);
                Glow(39, point, 181, Pale, 1.4 * burn);
                Tile2(39, _art.Impact, 2, 2, 1, point, radius * .70, radius * .48, 1.46, burn * .82);
                for (int side = -1; side <= 1; side += 2)
                {
                    V far = _seals.Station(side * radius / 100, 1.42);
                    Bolt(13, point, far, 142, 4.3, 891 + side, c, 1.28 * burn, Gold);
                }
            }
            // Charge runs from the eight gates to the blade.
            if (third < 0 || c > 31.16) return;
            for (int m = 0; m < 5; m++)
            {
                double dt = third - .52 * m - .12 * Rnd(m + 8);
                if (dt <= 0 || dt > .56) continue;
                double side = m % 2 == 0 ? -1 : 1, heatArc = Flicker(dt) * Step(.56, .3, dt);
                V source = _seals.Station(side * (3.8 + 1.4 * Rnd(m + .4)), 4.26);
                V edgePoint = At(b.At(1.2 + 1.1 * Rnd(m + 3.2), .28 * side, 0));
                V end = Mix(source, edgePoint, Step(0, .077, dt));
                Bolt(28, source, end, 134, 3.6, m + 472, c, heatArc * 1.56, Gold);
                Glow(27, edgePoint, 323, Gold, .43 * heatArc);
            }
        }

        private static double Discharge(int index) { return 29.44 + .61 * index; }

        // The first flash climbs into the thunderclouds. The second rolls across the mountain passes.
        private void Reckoning(double c, Colossus b)
        {
            double sky = c - Discharge(0);
            if (sky >= 0 && sky < .61)
            {
                double flow = Range(0, .08, .24, .61, sky);
                double on = Step(0, .15, sky);
                V spark = At(b.At(.81 + .69 * on, 0, .078));
                V root = At(b.At(.81, 0, .078));
                double burst = Range(.04, .175, .213, .57, sky);
                Glow(37, spark, 301, Pale, flow * 1.34);
                Glow(37, spark, 630, Gold, flow * .77, 87, -.36);
                Forked(39, root, spark, 62, 3.8, 535, c, 1.14 * flow, Gold);
                LampRing(360 + 3560 * sky, 590, 1.8 * burst);
                for (int side = -1; side <= 1; side += 2)
                {
                    V high = new V(960 + side * 1240, -223 + 217 * side);
                    V end = Mix(spark, high, Step(.067, .281, sky));
                    double flash = burst * (.84 + .24 * Math.Sin(57 * sky + side));
                    Forked(43, spark, end, 316, 5.6, 817 + side, c, 1.55 * flash, Gold);
                    Glow(44, end, 710, Gold, burst, 379);
                }
            }
            double t = c - Discharge(1);
            if (t <= 0 || t >= .84) return;
            double u = 1 - Step(0, .158, t);
            V head = At(b.At(1.01 * u, 0, .078 * u));
            double fire = .77 * Range(0, .046, .16, .31, t);
            Glow(37, head, 238, Pale, fire * 1.23);
            Glow(37, head, 435, Gold, fire, 40, -.07);
            double age = t - .14;
            if (age <= 0) return;

            V tip = At(b.Tip);
            double ridge = Afar(0, 0).Y;
            double beat = Range(0, .055, .069, .31, age) * .77;
            double rush = Step(0, .60, age);
            double front = rush * (2 - rush) * 1890;
            double wave = Range(0, .115, .34, .69, age) * .77;
            double width = 272 + front * 2.70;
            V low = new V(tip.X, ridge + 38);
            Sprite(22, _art.Maw, low, width, width * .20, 0, .97 * wave, .84);
            Glow(16, tip, 1040, Gold, .77 * beat, 438);
            Tile2(39, _art.Impact, 2, 2, 1, tip, 680 + 680 * rush, 439 + 650 * rush, .85, .87 * beat);
            double rumble = Range(0, .104, .277, .70, age);
            Glow(21, new V(960, ridge), 1900, Gold, rumble, 201);
            double run = Step(0, .57, age);
            for (int side = -1; side <= 1; side += 2)
            {
                V foot = new V(tip.X + side * (77 + 1425 * run), ridge + 50 - 228 * run);
                double w = 422 + 948 * run;
                Sprite(23, _art.Maw, foot, w, w * .49, -.21 * side, rumble, .95);
                Forked(23, tip, foot, 144, 3.76, 966 + side, c, rumble, Gold);
                Tile2(25, _art.Impact, 2, 2, side < 0 ? 0 : 1, foot, w, w * .5, -.12 * side, .86 * rumble);
                V edge = new V(low.X + side * (96 + front), ridge - 62 * rush);
                Glow(22, edge, 606, Gold, wave, 217);
                Glow(22, edge, 364, Pale, 1.6 * wave, 75);
                if (front > 1300) continue;
                V peak = new V(tip.X + side * (131 + 1.41 * front), ridge - 60 - 105 * rush);
                double flash = wave * (.88 + .22 * Math.Sin(47 * age + side)) * Step(1300, 810, front);
                Forked(27, tip, peak, 236, 4.81, 200 + side, c, 1.26 * flash, Gold);
                Glow(26, peak, 172, Pale, flash * .71, 112);
            }
        }

        private V FocusOnBlade(double c, Colossus b)
        {
            double f = 1 - Step(30.645, 30.838, c);
            return At(b.At(1.21 * f, 0, .078 * f));
        }

        // The last charge sweeps the wind inward and catches the ridges of the blade.
        private void Convergence(double c, Colossus b)
        {
            double wind = Range(30.38, 30.71, 30.82, 30.95, c);
            double charge = Range(30.56, 30.74, 30.84, 30.94, c);
            Dim(23, .36 * wind);
            Dim(42, .20 * charge);
            V tip = At(b.Tip), focus = FocusOnBlade(c, b);
            Glow(45, focus, 258, Pale, charge);
            Glow(45, focus, 623, Gold, charge * .66, 94);
            double burn = .81 * charge;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 33; i++)
                {
                    double f = i / 32.0, s = 2.56 * f;
                    double taper = Step(1, .65, f);
                    double edge = Outline(s, sign > 0);
                    P3 p = b.At(s, edge, 0);
                    double width = Px(p) * b.W;
                    _path[i] = At(p);
                    _fine[i] = taper * width * (.006 + .009 * Math.Sin(f * Pi));
                    _wide[i] = taper * width * (.061 + .106 * Math.Sin(f * Pi));
                }
                Ribbon(43, _path, 33, _wide, Gold, .86 * burn);
                Ribbon(43, _path, 33, _fine, White, 1.88 * burn);
            }
            Glow(29, tip, 1220, Gold, burn * .84, 740);
            Glow(45, tip, 399, Pale, .75 * burn);
            Glow(45, tip, 950, Gold, burn * .72, 26);
            double rim = Range(30.53, 30.783, 30.823, 30.97, c);
            LampRing(3560 - 3040 * Step(30.53, 30.94, c), 730, 1.39 * rim);
            for (int i = 0; i < 86; i++)
            {
                double time = (c - 30.38 - .282 * Rnd(i + 850)) / (.25 + .26 * Rnd(i + 530));
                if (time <= 0 || time >= 1) continue;
                double a = Tau * Rnd(i + 194);
                double r = (1 - time) * (1640 + 1480 * Rnd(i + 64));
                V dir = new V(Math.Cos(a), .61 * Math.Sin(a));
                V start = Mix(tip, focus, .41) + dir * r;
                V end = start + dir * (33 + 246 * Rnd(i + 133));
                double power = wind * Math.Sin(time * Pi);
                Line(45, end, start, .77 + Rnd(i + 50), Pale, power * 1.22);
                Glow(45, start, 29, Gold, .56 * power);
            }
        }

        // The cut and the new stroke share the same location on the raised spine.
        private V BrandPoint(Colossus b, int k)
        {
            double s = RunePlace(k);
            SectionAt row = SectionAtBlade(s);
            return At(b.At(s, row.Center, row.Height(row.Center) + .005));
        }

        // Keep the leading strokes in the frame until the lens catches their bamboo section.
        private V DrawIn(Colossus b, int k, V p, double dt)
        {
            if (dt <= 0) return p;
            double u = Clamp(dt), gather = u * u * (2 - u);
            V end = BrandPoint(b, k);
            end.Y = Mix(Math.Max(142, Math.Min(875, end.Y)), end.Y, Step(.79, 1, u));
            V q = Mix(p, end, gather);
            double arc = Math.Sin(Pi * u);
            q.X += (p.X - 960) * .11 * arc;
            double lift = k == 2 || k == 5 || k == 6 ? -1.22 : k == 7 || k == 9 ? .54 : k < 2 ? .15 : -.16;
            q.Y += lift * arc * (64 + .18 * Math.Abs(p.X - 960));
            return q;
        }

        private static readonly double[] BoltAt = { 25.25, .62, 25.32, -.95, 25.52, -.28, 25.75, 1.20, 25.78, .20, 26.20, -.62, 26.24, .95, 26.62, .42 };
        private void Pillars(double c, Colossus b)
        {
            for (int i = 0; i < BoltAt.Length; i += 2)
            {
                double x = c - BoltAt[i];
                if (x < 0 || x > .62) continue;
                double a = BoltAt[i + 1], power = Fade(x, 4.2) * (.82 + .18 * Math.Cos(x * 66)) * Step(.62, .40, x);
                double side = Math.Sign(a);
                V p = _seals.Station(a * 4.8, 4.26);
                V q = new V(p.X + side * (120 + 230 * Rnd(i + 4)), Afar(0, 0).Y);
                double strike = Step(0, .055, x);
                V ground = q;
                q = Mix(p, q, strike);
                Bolt(11, p, q, 178, 4, i + 80, c, power * 2, Pale);
                Bolt(11, p, q + new V(side * 160, 0), 196, 2.2, i + 83, c, power, Gold);
                Glow(9, Mix(p, q, .5), 520, Gold, .39 * power, (q.Y - p.Y) * 1.4);
                Glow(22, ground, 650, Gold, .86 * power * strike, 173);
                Glow(22, ground, 298, Pale, 1.6 * power * strike, 72);
                if (i < 10 || x < .08) continue;

                // The last forks climb to different points along the bevel.
                V point = At(b.At(.39 + .1 * (i - 10), .19 * side, .015));
                double climb = Step(.08, .27, x), charge = Step(.08, .14, x) * Step(.61, .30, x);
                V front = Mix(ground, point, climb);
                front.Y -= 91 * Math.Sin(Pi * climb);
                Bolt(26, ground, front, 177, 5.2, 836 + i, c, 1.76 * charge, Gold);
                Bolt(26, ground, front, 118, 2.4, 846 + i, c, .90 * charge, Pale);
                Glow(26, front, 278, Gold, charge * .56);
                double bloom = .35 * Pulse(.29, .094, x);
                double span = 780 * Step(.18, .53, x);
                if (span > 1)
                    Tile2(36, _art.Impact, 2, 2, i / 2, point, span, .52 * span, side > 0 ? .63 : 2.34, .76 * bloom);
                Glow(36, point, 450, Pale, bloom * .60, 107);
            }
        }

        private void Embers(double c)
        {
            double drift = 1 - .47 * Range(30.78, 30.98, 31.09, 31.34, c);
            if (drift <= 0) return;
            for (int i = 0; i < 170; i++)
            {
                int n = i % 3;
                double t = (c - Closing[n]) / (1.17 + 1.34 * Rnd(i + .1)) + Rnd(i);
                double f = Frac(t), seed = i + 97 * Math.Floor(t);
                if (t < 1 || c > 32.68 || c < Closing[n] - .25) continue;
                double x = 2050 * (Rnd(seed + .23) - .5), drop = 510 * f * (.38 + f);
                V p = new V(960 + x + 112 * Math.Sin(3.8 * f + i), 358 + n * 208 - .00051 * x * x + drop);
                double power = drift * Math.Sin(Pi * f) * (.7 + .3 * Math.Sin(19 * c + i)) * Step(32.68, 31.38, c);
                double size = 1 + 6 * Math.Pow(Rnd(seed + .3), 3);
                Line(40, p, p + new V(4 * Math.Cos(3.8 * f + i), 2.3 + size * f), size * .42, Gold, power * 1.4);
                Glow(40, p, size * 2.65, i % 4 == 0 ? Pale : Gold, power);
            }
        }
    }
}

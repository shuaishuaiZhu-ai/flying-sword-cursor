using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    // A real camera, the turning cloud deck, and light that falls on both.
    // Metres, x to the right, y up, z away from the viewer. The lens centre is the middle of the 1920 x 1080 design frame.
    internal sealed partial class HeavenScene
    {
        private struct P3
        {
            public double X, Y, Z;
            public P3(double x, double y, double z) { X = x; Y = y; Z = z; }
            public static P3 operator +(P3 a, P3 b) { return new P3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
            public static P3 operator -(P3 a, P3 b) { return new P3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
            public static P3 operator -(P3 a) { return new P3(-a.X, -a.Y, -a.Z); }
            public static P3 operator *(P3 a, double k) { return new P3(a.X * k, a.Y * k, a.Z * k); }
            public double Dot(P3 b) { return X * b.X + Y * b.Y + Z * b.Z; }
            public P3 Cross(P3 b) { return new P3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
            public double Length { get { return Math.Sqrt(Dot(this)); } }
            public P3 Unit { get { return this * (1 / Math.Max(1e-9, Length)); } }
            // Turn about a unit axis.
            public P3 Turn(P3 axis, double angle)
            {
                double c = Math.Cos(angle), s = Math.Sin(angle);
                return this * c + axis.Cross(this) * s + axis * (axis.Dot(this) * (1 - c));
            }
        }
        private static P3 Mix(P3 a, P3 b, double t) { return a + (b - a) * t; }
        private static readonly P3 Up = new P3(0, 1, 0);

        private P3 _eye, _camRight, _camUp, _camAhead;
        private double _focal, _near = 1;

        // fov is the vertical angle of the 1080 rows of the design frame, in degrees.
        private void Aim(P3 eye, P3 at, double fov, double roll = 0)
        {
            _eye = eye;
            _camAhead = (at - eye).Unit;
            P3 up = Math.Abs(_camAhead.Y) > .9995 ? new P3(0, 0, -Math.Sign(_camAhead.Y)) : Up;
            _camRight = up.Cross(_camAhead).Unit;
            _camUp = _camAhead.Cross(_camRight);
            if (roll != 0)
            {
                _camRight = _camRight.Turn(_camAhead, roll);
                _camUp = _camUp.Turn(_camAhead, roll);
            }
            _focal = 540 / Math.Tan(fov * Pi / 360);
        }

        private double Far(P3 p) { return (p - _eye).Dot(_camAhead); }
        // Design pixels per metre at a point.
        private double Px(P3 p) { return _focal / Math.Max(_near, Far(p)); }

        private bool See(P3 p, out V v)
        {
            P3 d = p - _eye;
            double z = d.Dot(_camAhead);
            if (z < _near) { v = new V(); return false; }
            v = new V(960 + d.Dot(_camRight) * _focal / z, 540 - d.Dot(_camUp) * _focal / z);
            return true;
        }

        private V At(P3 p)
        {
            V v;
            return See(p, out v) ? v : new V(-1e5, -1e5);
        }

        // A direction instead of a place: mountains and stars that never get closer.
        private V Afar(double azimuth, double elevation)
        {
            double c = Math.Cos(elevation);
            return At(_eye + new P3(Math.Sin(azimuth) * c, Math.Sin(elevation), Math.Cos(azimuth) * c) * 1e5);
        }

        private void Spot(int index, P3 p, double u, double v, double light)
        {
            V q;
            if (See(p, out q)) Node(index, q, u, v, light);
            else
            {
                // Clipping a vertex must not retain another sheet's UV from an earlier frame.
                _gridUV[index] = new System.Windows.Point(u, v);
                Hide(index);
            }
        }

        // A flat picture in space. x and y are half its width and height. shade gives the brightness at (u, v).
        private void Card(int layer, BitmapSource image, P3 center, P3 x, P3 y, double alpha, double light,
            double u0 = 0, double v0 = 0, double u1 = 1, double v1 = 1, int cells = 6, Func<double, double, double> shade = null)
        {
            if (image == null || alpha < .01) return;
            int g = Grid(layer, image, cells + 1, cells + 1, alpha);
            for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                double u = i / (double)cells, v = j / (double)cells;
                Spot(g + j * (cells + 1) + i, center + x * (2 * u - 1) - y * (2 * v - 1),
                    Mix(u0, u1, u), Mix(v0, v1, v), shade == null ? light : light * shade(u, v));
            }
        }

        // One tile of a sheet of nx x ny pictures.
        private void Tile3(int layer, BitmapSource image, int nx, int ny, int k, P3 center, P3 x, P3 y, double alpha, double light)
        {
            double w = 1.0 / nx, h = 1.0 / ny, u = k % nx * w, v = k / nx % ny * h;
            Card(layer, image, center, x, y, alpha, light, u + .002, v + .002, u + w - .002, v + h - .002, 1);
        }

        private void Tile2(int layer, BitmapSource image, int nx, int ny, int k, V center, double width, double height,
            double angle, double alpha, double light = 1)
        {
            double w = 1.0 / nx, h = 1.0 / ny, u = k % nx * w, v = k / nx % ny * h;
            Sprite(layer, image, center, width, height, angle, alpha, light, u + .002, v + .002, u + w - .002, v + h - .002);
        }

        // Full-screen helpers: black, and light added evenly to the whole frame.
        private void Dim(int layer, double alpha)
        {
            Quad(layer, _art.Relief, new V(Left - 9, Top - 9), new V(RightEdge + 9, Top - 9), new V(RightEdge + 9, Bottom + 9), new V(Left - 9, Bottom + 9),
                alpha, 0, .1, .1, .2, .2);
        }

        private void Flood(int layer, int rgb, double energy)
        {
            V c = new V(960, 540);
            Glow(layer, c, 9 * Math.Max(_halfWidth, _halfHeight), rgb, energy);
        }

        // ------------------------------------------------------------------ the storm ceiling

        // The ceiling is a shallow dome around the axis of the vortex: 1 km high there, down on the mountains at the horizon.
        private const double SkyHigh = 1000, SkyRim = 11000, SkyFine = 190;
        private static readonly double SkyLog = .495 / Math.Log(1 + SkyRim / SkyFine);
        private V _axis;              // x and z of the vortex axis
        private double _sag, _maw;    // how far the middle hangs down, radius of the hole in it
        private double _swell, _swellAt;    // a blow rolls outwards through the clouds: height and radius of the wave

        private double SkyDrop(double r)
        {
            double w = (r - _swellAt) / (150 + .18 * _swellAt);
            return .87 * SkyHigh * (r / SkyRim) * (r / SkyRim) + _sag * Math.Exp(-r * r / 52000) + _swell * Math.Exp(-w * w);
        }

        // A point of the ceiling, r metres from the axis. Angle 0 is to the right, a quarter turn is away from the viewer.
        private P3 Sky(double r, double angle, double lower = 0)
        {
            V d = D(angle);
            return new P3(_axis.X + d.X * r, SkyHigh - SkyDrop(r) - lower, _axis.Y + d.Y * r);
        }

        // Lamps light the clouds from inside. Clouds only shine where a lamp stands behind them.
        private struct Lamp { public double X, Z, R, E; }
        private readonly Lamp[] _lamps = new Lamp[64], _rings = new Lamp[16];
        private int _lampCount, _ringCount;

        private void LampAt(double r, double angle, double reach, double energy)
        {
            if (energy < .004 || _lampCount == _lamps.Length) return;
            V d = D(angle) * r;
            _lamps[_lampCount++] = new Lamp { X = d.X, Z = d.Y, R = 1 / (reach * reach), E = energy };
        }

        // A lamp bent into a full circle around the axis.
        private void LampRing(double r, double reach, double energy)
        {
            if (energy < .004 || _ringCount == _rings.Length) return;
            _rings[_ringCount++] = new Lamp { X = r, R = 1 / (reach * reach), E = energy };
        }

        private double LampLight(double x, double z)
        {
            double sum = 0;
            for (int i = 0; i < _lampCount; i++)
            {
                double dx = x - _lamps[i].X, dz = z - _lamps[i].Z, d = (dx * dx + dz * dz) * _lamps[i].R;
                if (d < 7) sum += _lamps[i].E * Math.Exp(-d);
            }
            return sum;
        }

        private double RingLight(double r)
        {
            double sum = 0;
            for (int i = 0; i < _ringCount; i++)
            {
                double d = (r - _rings[i].X) * (r - _rings[i].X) * _rings[i].R;
                if (d < 7) sum += _rings[i].E * Math.Exp(-d);
            }
            return sum;
        }

        private const int Spokes = 96, Circles = 36, FarCircle = 21;

        private static readonly V[] SkyDirections = Directions();

        private static V[] Directions()
        {
            V[] dirs = new V[Spokes + 1];
            for (int i = 0; i <= Spokes; i++) dirs[i] = D(Tau * i / Spokes);
            return dirs;
        }

        // The storm seen from below: the cold clouds, then the gold light inside them.
        // The picture is stretched logarithmically, so close clouds keep their detail and far ones run to the horizon.
        private void Storm(int layer, double spin, double dark, double glow)
        {
            Ceiling(layer, _art.Vortex, 0, FarCircle, spin, dark, 0);
            Ceiling(layer, _art.VortexFar, FarCircle, Circles, spin, dark, 0);
            if (glow > 0) Ceiling(layer + 1, _art.VortexGold, 0, Circles, spin, 0, glow);
        }

        private void Ceiling(int layer, BitmapSource image, int from, int to, double spin, double dark, double glow, int first = 0, int last = Spokes, double horizon = 0)
        {
            if (dark == 0 && _lampCount == 0 && _ringCount == 0 && image == _art.VortexGold) return;
            int cols = last - first + 1, g = Grid(layer, image, cols, to - from + 1);
            V turn = D(spin);
            for (int j = from; j <= to; j++)
            {
                double u = SkyFine * (Math.Exp(j / (double)Circles * Math.Log(1 + SkyRim / SkyFine)) - 1);
                double r = _maw + u, rho = SkyLog * Math.Log(1 + u / SkyFine);
                // The far rim sinks into the haze.
                double haze = 1 - .62 * Step(2600, 9000, r);
                // Lose the last two rows in the mist before the ridge crosses the lens.
                if (horizon > 0) haze *= 1 - horizon * Step(8130, SkyRim, r);
                // Height and ring light are constant along a latitude.
                double height = SkyHigh - SkyDrop(r), ring = glow > 0 ? RingLight(r) : 0;
                for (int i = first; i <= last; i++)
                {
                    V dir = SkyDirections[i], d = dir * r;
                    V q = (dir * turn.X + dir.Perp * turn.Y) * rho;
                    P3 point = new P3(_axis.X + d.X, height, _axis.Y + d.Y);
                    Spot(g + (j - from) * cols + i - first, point, .5 + q.X, .5 + q.Y,
                        j == 0 && _maw > 0 ? 0 : Clamp((dark + (glow > 0 ? glow * (LampLight(d.X, d.Y) + ring) : 0)) * haze));
                }
            }
        }

        // A picture lying on the ceiling, readable for someone below who looks outwards. bend moves its points, called with (point, u, v).
        // twist turns it on the spot.
        private void Carve(int layer, BitmapSource image, double r, double angle, double halfWidth, double halfHeight,
            double alpha, double light, double u0, double v0, double u1, double v1, double lower = 0, int cells = 8, Func<double, double, double> shade = null, Func<P3, double, double, P3> bend = null, double twist = 0)
        {
            if (image == null || alpha < .01 || (light <= .004 && shade == null)) return;
            V outward = D(angle + twist), right = new V(outward.Y, -outward.X), centre = D(angle) * r;
            int g = Grid(layer, image, cells + 1, cells + 1, alpha);
            for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                double u = i / (double)cells, v = j / (double)cells;
                V p = centre + outward * ((2 * v - 1) * halfHeight) + right * ((2 * u - 1) * halfWidth);
                P3 q = new P3(_axis.X + p.X, SkyHigh - SkyDrop(p.Length) - lower, _axis.Y + p.Y);
                Spot(g + j * (cells + 1) + i, bend == null ? q : bend(q, u, v),
                    Mix(u0, u1, u), Mix(v0, v1, v), shade == null ? light : light * shade(u, v));
            }
        }

        // A burning rift around the axis. The strip repeats, its middle row runs along radius r. light is asked per angle, bend moves its points, called with (point, angle, v).
        private void Rift(int layer, BitmapSource strip, double r, double halfWidth, double from, double to, double phase,
            Func<double, double> light, double lower = 0, Func<P3, double, double, P3> bend = null)
        {
            if (strip == null || to <= from) return;
            const int rows = 5;
            double repeat = Math.Max(1, Math.Round(Tau * r / (2 * halfWidth * strip.PixelWidth / strip.PixelHeight)));
            // One grid per repeat: a texture coordinate never wraps inside a cell.
            for (int n = (int)Math.Floor((from + phase) / Tau * repeat); ; n++)
            {
                double a0 = Math.Max(from, n * Tau / repeat - phase), a1 = Math.Min(to, (n + 1) * Tau / repeat - phase);
                if (a0 >= to) break;
                if (a1 <= a0) continue;
                int c = Math.Max(2, (int)Math.Ceiling((a1 - a0) / Tau * 120) + 1);
                int g = Grid(layer, strip, c, rows);
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < c; i++)
                {
                    double a = Mix(a0, a1, i / (c - 1.0)), v = j / (rows - 1.0);
                    P3 q = Sky(Math.Max(1, r + (2 * v - 1) * halfWidth), a, lower);
                    Spot(g + j * c + i, bend == null ? q : bend(q, a, v),
                        (a + phase) / Tau * repeat - n, v, Clamp(light(a)));
                }
            }
        }

        // ------------------------------------------------------------------ backgrounds

        // A taller frame includes more of the unlit horizon. Keep the cloud relief visible during the descent.
        private double StormFloor { get { return .20 + .32 * Step(540, 675, _halfHeight); } }

        // The far mountains: two strips side by side, mirrored beyond them. height is that of the strip in design pixels, fire is gold light from above.
        private void Peaks(int layer, double height, double light, double pan = 0, double fire = 0)
        {
            if (_art.Horizon == null) return;
            V h = Afar(0, 0);
            double w = height * _art.Horizon.PixelWidth / _art.Horizon.PixelHeight, x0 = h.X - w * .5 + pan;
            for (int n = (int)Math.Floor((Left - x0) / w); x0 + n * w < RightEdge; n++)
            {
                double u = (n & 1) == 0 ? 0 : 1;
                Quad(layer, _art.Horizon, new V(x0 + n * w, h.Y - height * .30), new V(x0 + (n + 1) * w, h.Y - height * .30),
                    new V(x0 + (n + 1) * w, h.Y + height * .70), new V(x0 + n * w, h.Y + height * .70), 1, light, u, 0, 1 - u, 1);
                // Taller displays expose the bottom of the strip. Continue its last texels into the lake mist.
                double y = h.Y + height * .70;
                if (_halfHeight > 540 && y < Bottom)
                {
                    int g = Grid(layer, _art.Horizon, 2, 3);
                    for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 2; i++)
                        Node(g + j * 2 + i, new V(x0 + (n + i) * w, Mix(y - 1, Bottom + 9, j * .5)),
                            i == 0 ? u : 1 - u, .997 - .012 * j, light * (1 - .42 * j));
                }
                if (fire > .01) Quad(layer, _art.HorizonGold, new V(x0 + n * w, h.Y - height * .30), new V(x0 + (n + 1) * w, h.Y - height * .30),
                    new V(x0 + (n + 1) * w, h.Y + height * .70), new V(x0 + n * w, h.Y + height * .70), 1, Clamp(fire), u, 0, 1 - u, 1);
            }
        }
    }
}

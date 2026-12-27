using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    // The lake, the seals and the returning sword use one camera and the same batched mesh on both platforms.
    internal sealed partial class HeavenScene
    {
        private const double Pi = Math.PI, Tau = 2 * Math.PI;
        private const int Gold = 0xffb63d, Amber = 0xff7321, Jade = 0x48ffd0, Ice = 0x50ceff, Pale = 0xffebaa, White = 0xfffdf4;

        private struct V
        {
            public double X, Y;
            public V(double x, double y) { X = x; Y = y; }
            public static V operator +(V a, V b) { return new V(a.X + b.X, a.Y + b.Y); }
            public static V operator -(V a, V b) { return new V(a.X - b.X, a.Y - b.Y); }
            public static V operator -(V a) { return new V(-a.X, -a.Y); }
            public static V operator *(V a, double k) { return new V(a.X * k, a.Y * k); }
            public static V operator *(double k, V a) { return a * k; }
            public static V operator /(V a, double k) { return a * (1 / k); }
            public double Length { get { return Math.Sqrt(X * X + Y * Y); } }
            public V Unit { get { double h = Length; return h > 1e-9 ? this / h : new V(); } }
            public V Perp { get { return new V(-Y, X); } }
        }

        private static V D(double angle) { return new V(Math.Cos(angle), Math.Sin(angle)); }
        private static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
        private static double Mix(double a, double b, double t) { return a + (b - a) * t; }
        private static V Mix(V a, V b, double t) { return a + (b - a) * t; }
        private static double Step(double a, double b, double t)
        {
            double x = Clamp((t - a) / (b - a));
            return x * x * (3 - 2 * x);
        }
        private static double Range(double a, double b, double c, double d, double t) { return Step(a, b, t) * Step(d, c, t); }
        private static double Pulse(double t0, double width, double t)
        {
            double x = (t - t0) / width;
            return Math.Exp(-x * x);
        }
        private static double Frac(double x) { return x - Math.Floor(x); }
        private static double Rnd(double seed) { return Frac(Math.Sin(seed * 129.419 + 35.1107) * 17351.6322); }

        private struct Patch
        {
            public V A, B, C, D;
            public double U0, V0, U1, V1, Light;
            public BitmapSource Image;
            public int Alpha, Next;
            public int First, Cols, Rows; // a lit grid when Rows > 0
        }

        // Preserve painter's order within each layer, including front and back halves of an inscription.
        private Patch[] _patches = new Patch[2048];
        private readonly int[] _head = new int[100], _tail = new int[100];
        private int _count;
        private double Left, Top, RightEdge, Bottom;
        private double _ox, _oy, _sx, _sy;
        private ArrayAssets.HeavenArt _art;

        private void Quad(int layer, BitmapSource image, V a, V b, V c, V d, double alpha = 1, double light = 1,
            double u0 = 0, double v0 = 0, double u1 = 1, double v1 = 1)
        {
            if (image == null || alpha < 0.01) return;
            if ((a.X < Left && b.X < Left && c.X < Left && d.X < Left) ||
                (a.X > RightEdge && b.X > RightEdge && c.X > RightEdge && d.X > RightEdge) ||
                (a.Y < Top && b.Y < Top && c.Y < Top && d.Y < Top) ||
                (a.Y > Bottom && b.Y > Bottom && c.Y > Bottom && d.Y > Bottom)) return;
            Append(layer, new Patch
            {
                A = a, B = b, C = c, D = d, Image = image, Alpha = (int)(Clamp(alpha) * 48 + 0.5),
                Light = light, U0 = u0, V0 = v0, U1 = u1, V1 = v1
            });
        }

        private void Append(int layer, Patch patch)
        {
            if (++_count == _patches.Length) Array.Resize(ref _patches, _count * 2);
            int last = _tail[layer];
            if (last == 0) _head[layer] = _count;
            else _patches[last].Next = _count;
            _tail[layer] = _count;
            _patches[_count] = patch;
        }

        private Point[] _gridXY = new Point[8192], _gridUV = new Point[8192];
        private double[] _gridLight = new double[8192];
        private int _gridCount;

        // Reserve a grid of vertices. Fill all of them with Node before the frame is presented.
        private int Grid(int layer, BitmapSource image, int cols, int rows, double alpha = 1)
        {
            int first = _gridCount;
            _gridCount += cols * rows;
            if (_gridCount > _gridLight.Length)
            {
                int size = _gridCount * 2;
                Array.Resize(ref _gridXY, size); Array.Resize(ref _gridUV, size); Array.Resize(ref _gridLight, size);
            }
            if (image != null && alpha >= .01)
                Append(layer, new Patch { Image = image, Alpha = (int)(Clamp(alpha) * 48 + .5), First = first, Cols = cols, Rows = rows });
            return first;
        }

        private void Node(int index, V p, double u, double v, double light)
        {
            _gridXY[index] = ToWindow(p);
            _gridUV[index] = new Point(u, v);
            _gridLight[index] = light;
        }

        private void Hide(int index) { _gridLight[index] = double.NaN; }

        private void Sprite(int layer, BitmapSource image, V center, double width, double height,
            double angle = 0, double alpha = 1, double light = 1, double u0 = 0, double v0 = 0, double u1 = 1, double v1 = 1)
        {
            V d = D(angle), x = d * (width * 0.5), y = d.Perp * (height * 0.5);
            Quad(layer, image, center - x - y, center + x - y, center + x + y, center - x + y, alpha, light, u0, v0, u1, v1);
        }

        private readonly Point[] _xy = new Point[4], _uv = new Point[4];
        private Point ToWindow(V p) { return new Point(_ox + p.X * _sx, _oy + p.Y * _sy); }

        private void Present(StripMesh foreground, StripMesh lake)
        {
            StripMesh mesh = lake ?? foreground;
            BitmapSource image = null;
            int alpha = 0, size = 0;
            for (int layer = 0; layer < _head.Length; layer++)
            {
                // The first three layers hold the lake and the rushing surface.
                if (lake != null && layer == 3)
                {
                    if (image != null) mesh.EndBatch();
                    image = null;
                    mesh = foreground;
                }
                for (int i = _head[layer]; i != 0; i = _patches[i].Next)
                {
                    Patch p = _patches[i];
                    // Skia indexes the vertices with unsigned shorts.
                    if (image != p.Image || alpha != p.Alpha || size >= 15000)
                    {
                        if (image != null) mesh.EndBatch();
                        image = p.Image; alpha = p.Alpha;
                        mesh.BeginBatch(image, alpha / 48.0);
                        size = 0;
                    }
                    if (p.Rows > 0)
                    {
                        mesh.AddSheet(_gridXY, _gridUV, _gridLight, p.First, p.Cols, p.Rows);
                        _patches[i].Image = null;
                        size += p.Cols * p.Rows / 4 + 1;
                        continue;
                    }
                    _xy[0] = ToWindow(p.A); _xy[1] = ToWindow(p.B); _xy[2] = ToWindow(p.C); _xy[3] = ToWindow(p.D);
                    _uv[0] = new Point(p.U0, p.V0); _uv[1] = new Point(p.U1, p.V0);
                    _uv[2] = new Point(p.U1, p.V1); _uv[3] = new Point(p.U0, p.V1);
                    mesh.AddPolygon(_xy, _uv, 4, p.Light);
                    _patches[i].Image = null;
                    size++;
                }
                _head[layer] = _tail[layer] = 0;
            }
            if (image != null) mesh.EndBatch();
            _count = _gridCount = 0;
        }

        // Intensity and hue share one texture, so every spark in a shower can share a draw call.
        private const int Shades = 16, Tile = 64;
        private const int DeepJade = 0x032630;
        private static readonly int[] Hues =
        {
            Gold, Amber, Jade, Ice, Pale, White, 0xffce66, 0x94fff1,
            0x409ab7, 0xff5721, 0x9eaaff, 0xcffee2, DeepJade
        };

        private static int Hue(int color)
        {
            int best = 0, min = int.MaxValue;
            for (int i = 0; i < Hues.Length; i++)
            {
                int c = Hues[i];
                if (c == color) return i;
                int r = (color >> 16) - (c >> 16), g = ((color >> 8) & 255) - ((c >> 8) & 255), b = (color & 255) - (c & 255);
                int d = r * r + g * g + b * b;
                if (d < min) { best = i; min = d; }
            }
            return best;
        }

        internal static BitmapSource MakeLight()
        {
            int w = Tile * Shades, h = Tile * Hues.Length * 2;
            uint[] pixels = new uint[w * h];
            for (int y = 0; y < Tile; y++)
            for (int x = 0; x < Tile; x++)
            {
                double dx = (x - 31.5) / 30.0, dy = (y - 31.5) / 30.0;
                double r = dx * dx + dy * dy;
                double spot = r >= 1 ? 0 : Math.Exp(-5 * r) * 0.5 + Math.Exp(-24 * r) * 0.5;
                double edge = Math.Max(0, 1 - Math.Abs(dy));
                double stroke = edge * (0.31 + 0.69 * Math.Exp(-7 * dy * dy));
                for (int level = 1; level <= Shades; level++)
                for (int j = 0; j < Hues.Length * 2; j++)
                {
                    int c = Hues[j / 2];
                    double e = level * level / 100.0 * ((j & 1) == 0 ? spot : stroke);
                    uint a = (uint)(Clamp(e * 0.27) * 255);
                    uint red = (uint)Math.Min(255, e * (c >> 16));
                    uint green = (uint)Math.Min(255, e * (c >> 8 & 255));
                    uint blue = (uint)Math.Min(255, e * (c & 255));
                    pixels[(j * Tile + y) * w + Tile * (level - 1) + x] = a << 24 | red << 16 | green << 8 | blue;
                }
            }
            BitmapSource map = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
            map.Freeze();
            return map;
        }

        private void PaintLight(int layer, V center, V x, V y, int rgb, double e, bool line)
        {
            if (e < 0.003) return;
            int j = 2 * Hue(rgb) + (line ? 1 : 0);
            int k = Math.Min(Shades, Math.Max(1, (int)(Math.Sqrt(e) * 10 + 0.5)));
            double w = 1.0 / Shades, h = 0.5 / Hues.Length;
            double u = (k - 0.5) * w, v = (j + 0.5) * h;
            double du = line ? w * 0.10 : w * 0.465, dv = h * 0.465;
            Quad(layer, _art.Light, center - x - y, center + x - y, center + x + y, center - x + y,
                1, 1, u - du, v - dv, u + du, v + dv);
        }

        private void Glow(int layer, V center, double radius, int rgb, double energy, double ry = 0, double angle = 0)
        {
            if (radius <= 0 || energy < 0.003) return;
            V unit = D(angle);
            PaintLight(layer, center, unit * radius, unit.Perp * (ry <= 0 ? radius : ry), rgb, energy, false);
        }

        private void Line(int layer, V a, V b, double radius, int rgb, double energy)
        {
            if (radius <= 0 || energy < 0.003) return;
            V ab = b - a;
            double len = ab.Length;
            if (len < 0.04) return;
            double w = Math.Max(0.9 / _sx, radius * 1.55);
            V unit = ab / len;
            PaintLight(layer, (a + b) * 0.5, unit * (len * 0.5 + Math.Min(0.36 * w, 0.6)),
                unit.Perp * w, rgb, energy * Math.Min(1, radius * 1.55 / w), true);
        }

        // A smooth band of light along a path. Separate lines would show a bright tick wherever two of them overlap.
        private void Ribbon(int layer, V[] path, int count, double[] radius, int rgb, double energy)
        {
            if (count < 2 || energy < .003) return;
            int j = 2 * Hue(rgb) + 1, k = Math.Min(Shades, Math.Max(1, (int)(Math.Sqrt(energy) * 10 + .5)));
            double u = (k - .5) / Shades, v = (j + .5) * .5 / Hues.Length, dv = .465 * .5 / Hues.Length;
            int g = Grid(layer, _art.Light, 3, count);
            for (int i = 0; i < count; i++)
            {
                V side = (path[Math.Min(count - 1, i + 1)] - path[Math.Max(0, i - 1)]).Unit.Perp * (radius[i] * 1.55);
                // Skia drops triangles without any area in the picture, so u has to move a little.
                for (int n = 0; n < 3; n++) Node(g + 3 * i + n, path[i] + side * (n - 1), u + ((i & 1) == 0 ? -.1 : .1) / Shades, v + dv * (n - 1), 1);
            }
        }

        private void Bolt(int layer, V a, V b, double spread, double radius, int seed, double time, double energy, int rgb)
        {
            if (energy < 0.018 || radius < 0.01) return;
            double cycle = time * 8.9 + seed, phase = Math.Floor(cycle);
            V ab = b - a;
            double len = ab.Length;
            if (len < 1) return;
            V side = ab.Perp / len;
            Arc(layer, a, b, side, Math.Min(len * 0.43, spread), radius, seed * 71.96, phase,
                Step(0.08, 0.84, cycle - phase), energy, rgb, len > 220 ? 5 : len > 73 ? 4 : 3);
        }

        private void Arc(int layer, V a, V b, V side, double spread, double width, double seed,
            double phase, double blend, double energy, int rgb, int levels)
        {
            if (levels == 0)
            {
                Line(layer, a, b, width * 4.7, rgb, energy * 0.19);
                Line(layer, a, b, width, rgb, energy * 1.93);
                return;
            }
            double noise = Mix(Rnd(seed + phase), Rnd(seed + phase + 1), blend) - 0.5;
            V mid = Mix(a, b, 0.42 + Rnd(seed + 7) * 0.16) + side * (spread * noise * 1.58);
            Arc(layer, a, mid, side, spread * 0.59, width, seed + levels * 97, phase, blend, energy, rgb, levels - 1);
            if (levels == 3 && Math.Abs(noise) > 0.18)
            {
                V fork = mid + side * (noise * spread * 2.4) + (b - a) * 0.3;
                Arc(layer, mid, fork, side, spread * 0.37, width * 0.58, seed + 577, phase, blend,
                    energy * (Math.Abs(noise) - 0.18) * 1.85, rgb, 2);
            }
            Arc(layer, mid, b, side, spread * 0.59, width * 0.86, seed - levels * 61, phase, blend, energy * 0.96, rgb, levels - 1);
        }

        private void Sword(int layer, V tip, V dir, double length, double roll, double alpha = 1)
        {
            if (length < 1 || alpha < 0.01 || _art.Blade == null) return;
            V axis = -dir.Unit;
            double n = ArrayAssets.GiantFrames;
            double f = Math.Floor(3.88 * Math.Abs(Math.Sin(roll)));
            double w = _art.Blade.PixelWidth / (n * _art.Blade.PixelHeight);
            V side = axis.Perp * (w * length * 0.595);
            V p = tip - axis * (0.017 * length), q = p + axis * length;
            Quad(layer, _art.Blade, p + side, p - side, q - side, q + side, alpha, 1, f / n, 0, (f + 1) / n, 1);
        }
    }
}

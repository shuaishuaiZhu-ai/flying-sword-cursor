using System;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    // The heaven sword is the original sword model seen up close: its own blade picture on its own cross section.
    // The gold veins, the light on the edges and the thunder are effects on top of it.
    internal sealed partial class HeavenScene
    {
        // Lengths along the blade are in blade widths, measured from the point.
        private struct Colossus
        {
            public P3 Tip, Axis, Side;   // Axis runs from the point to the hilt, Side along the width.
            public double W;             // blade width in metres
            public double Top;           // the blade is drawn up to here, BladeEnd at most
            public double Shine;         // brightness of the blade
            public double Edge;          // light on the cutting edges
            public P3 Key;               // direction towards the main light
            public P3 Flash; public double FlashPower, FlashReach;   // a point light, reach in metres
            public P3 Face { get { return Axis.Cross(Side); } }
            public P3 At(double along, double across, double lift)
            {
                return Tip + Axis * (along * W) + Side * (across * W) + Face * (lift * W);
            }
        }

        // One blade width in sword lengths. Same as in array_models.py.
        private const double BladeWidth = .072;
        private bool Bamboo { get { return _art.Theme == "qingming"; } }
        private double BladeEnd { get { return (Bamboo ? .728 : .655) / BladeWidth; } }

        // The original Blender mesh provides the centre, half width, spine and 33 heights across half a blade.
        private struct SectionAt
        {
            private const int Stride = 36;
            private readonly float[] _table;
            private readonly int _i;
            private readonly double _t;
            public readonly double Center, Half, Spine;

            public SectionAt(float[] table, double along)
            {
                _table = table;
                double row = Math.Max(0, Math.Min(1535.9999, along * (2048 * BladeWidth)));
                _i = (int)row * Stride;
                _t = row - (int)row;
                Center = Mix(table[_i], table[_i + Stride], _t) / BladeWidth;
                Half = Mix(table[_i + 1], table[_i + 1 + Stride], _t) / BladeWidth;
                Spine = Mix(table[_i + 2], table[_i + 2 + Stride], _t) / BladeWidth;
            }

            public double Height(double x)
            {
                double col = Math.Abs(x - Center) * 32 / Math.Max(1e-6, Half);
                if (col >= 32) return 0;
                int i = _i + 3 + (int)col;
                double t = col - (int)col;
                return Mix(Mix(_table[i], _table[i + 1], t), Mix(_table[i + Stride], _table[i + Stride + 1], t), _t) / BladeWidth;
            }
        }

        private SectionAt SectionAtBlade(double along) { return new SectionAt(_art.Sections, along); }
        private double HalfWidth(double along) { return SectionAtBlade(along).Half; }
        private double Lift(double along, double x) { return SectionAtBlade(along).Height(x); }
        private double Outline(double along, bool right)
        {
            SectionAt row = SectionAtBlade(along);
            return row.Center + (right ? row.Half : -row.Half);
        }

        // More samples along the spine keep the gold rings sharp at grazing angles.
        private static readonly double[] Facets = { 0, .14, .25, .33, .45, .60, .68, .84, .965, 1 };

        private void Steel(int layer, Colossus b, double mist = 0)
        {
            if (b.Face.Dot(_eye - b.Tip) < 0) b.Side = -b.Side;
            P3 face = b.Face;
            int count = Facets.Length, cols = 2 * count + 1;
            double margin = _art.BladeHalf / BladeWidth, top = Math.Min(b.Top, BladeEnd);
            double column = _art.BladeRows / _art.BladeScale / BladeWidth;
            double facing = 1 / (.60 + .40 * Math.Max(.15, face.Dot(b.Key)));
            // Project the relief back through the lens of the baked view. The bamboo sword was shot at 22 degrees.
            double lens = Bamboo ? 2.035153323 : 5, origin = Bamboo ? 1.369539956 : .505;
            for (int fold = 0; fold < 3 && fold * column < top; fold++)
            {
                // The vertices stay put while the lip of the cloud exposes more of the blade.
                double edge = Math.Min(top, (fold + 1) * column);
                for (int part = 0; part < 3; part++)
                {
                    double from = (fold + part / 3.0) * column, to = Math.Min(edge, from + column / 3);
                    if (to <= from) break;
                    double size = Px(b.At((from + to) * .5, 0, 0)) * b.W;
                    double stride = column / (size < 60 ? 27 : size < 260 ? 51 : size < 550 ? 108 : 234);
                    int rows = (int)Math.Ceiling((to - from) / stride - 1e-8);
                    if (rows < 1) continue;
                    BitmapSource surface = size < 260 ? _art.BladeFar : _art.BladeNear;
                    int g = Grid(layer, surface, cols, rows + 1, mist > .01 ? 0 : 1);
                    for (int j = 0; j <= rows; j++)
                    {
                        double s = j == rows ? to : from + j * stride;
                        if (mist > .01 && j > 0)
                        {
                            // Adjacent strips share their last row. Fade the blade into the bank.
                            double visibility = Step(top, top - mist, s - .5 * stride);
                            if (visibility > .01)
                                Append(layer, new Patch { Image = surface, Alpha = (int)(visibility * 48 + .5),
                                    First = g + (j - 1) * cols, Cols = cols, Rows = 2 });
                        }
                        SectionAt section = SectionAtBlade(s);
                        for (int i = 0; i < cols; i++)
                        {
                            int k = Math.Abs(i - count);
                            double r = k == count ? margin : section.Half * Facets[k];
                            if (section.Spine > 0 && (k == 1 || k == 2)) r = section.Spine * (k == 1 ? .78 : 1);
                            if (k >= 3 && k < count) r = Math.Max(r, section.Spine);
                            double x = (i < count ? -r : r) + (k == count ? 0 : section.Center);
                            double lift = section.Height(x), slope = (section.Height(x + .012) - section.Height(x - .012)) / .024;
                            P3 p = b.At(s, x, lift), n = (face - b.Side * slope).Unit;
                            double light = b.Shine * (.60 + .40 * Math.Max(0, n.Dot(b.Key))) * facing;
                            double specular = Math.Max(0, n.Dot((b.Key + (_eye - p).Unit).Unit));
                            light += .23 * Math.Pow(specular, 22) + .11 * Math.Pow(specular, 5);
                            if (b.FlashPower > 0)
                            {
                                P3 d = b.Flash - p;
                                double r2 = d.Dot(d) / (b.FlashReach * b.FlashReach);
                                light += b.FlashPower * (.35 + .65 * Math.Max(0, n.Dot(d.Unit))) / (1 + 6 * r2);
                            }
                            double zoom = 1 / (1 - lift * BladeWidth / lens);
                            double row = (s - lift * origin / lens) * zoom * BladeWidth * _art.BladeScale;
                            double v = (_art.BladePad + row - fold * _art.BladeRows) / _art.BladeNear.PixelHeight;
                            Spot(g + j * cols + i, p, (fold + .5 + .5 * x * zoom / margin) / 3, v, light);
                        }
                    }
                }
            }
            if (b.Edge > 0) Edges(layer + 1, b, mist);
        }

        private readonly V[] _rim = new V[28];
        private readonly double[] _rimWide = new double[28], _rimFine = new double[28];

        private void Edges(int layer, Colossus b, double mist)
        {
            double top = Math.Min(b.Top, BladeEnd);
            for (int side = 0; side < 2; side++)
            {
                int n = 0;
                for (int i = 0; i < 28; i++)
                {
                    double s = top * Math.Pow(i / 27.0, 1.48);
                    P3 p = b.At(s, Outline(s, side == 1), 0);
                    V v;
                    if (!See(p, out v)) break;
                    double w = Px(p) * b.W;
                    if (mist > .01) w *= Step(top, top - mist, s);
                    _rim[n] = v; _rimWide[n] = w * .042; _rimFine[n++] = Math.Max(1.1, w * .0065) * (mist > .01 ? Step(top, top - mist, s) : 1);
                }
                if (n > 1)
                {
                    Glow(layer, _rim[0], 18, Pale, b.Edge * .35);
                    Line(layer, _rim[0], _rim[1], _rimFine[0], Pale, b.Edge * .79);
                }
                Ribbon(layer, _rim, n, _rimWide, Gold, b.Edge * .34);
                Ribbon(layer, _rim, n, _rimFine, Pale, b.Edge * 1.25);
            }
        }

        private enum HiltView { Side, Below, Above }

        // The guard and handle come from the same model as the blade. Account for the source
        // camera's pitch at the joint, especially when looking up at the underside of the guard.
        private void Hilt(int layer, Colossus b, HiltView view, double alpha = 1)
        {
            if (alpha < .01) return;
            double u0 = BladeEnd * BladeWidth - .045, length = b.W / BladeWidth;
            if (Far(b.Tip + b.Axis * (length * u0)) < _near && Far(b.Tip + b.Axis * length) < _near) return;
            double x = 0, yScale = 1, span = 1.0 / ArrayAssets.GiantFrames;
            double half = .19, top = -.02, bottom = 1.03, pitch = 0;
            if (Bamboo)
            {
                double offset, density;
                if (view == HiltView.Above)
                {
                    offset = 2064; density = 3600; top = .58; bottom = 1.05; half = .106; pitch = 22;
                }
                else if (view == HiltView.Below)
                {
                    offset = 1120; density = 3400; top = .62; bottom = 1.08; half = .138; pitch = -44;
                }
                else
                {
                    offset = 0; density = 6050; top = .65; bottom = 1.045; half = .092;
                }
                x = offset / _art.Grip.PixelWidth;
                span = Math.Round(2 * half * density) / _art.Grip.PixelWidth;
                yScale = Math.Round((bottom - top) * density) / _art.Grip.PixelHeight;
            }
            double tilt = Math.Sin(pitch * Pi / 180) / 2.4;
            double wide = Math.Cos(pitch * Pi / 180) / (1 - .495 * tilt);
            int g = Grid(layer, _art.Grip, 3, 19, alpha);
            for (int j = 0; j <= 18; j++)
            {
                double u = Mix(u0, 1.025, j / 18.0), z = 1 - u * tilt;
                double v = (u * (1 - tilt) / z - top) / (bottom - top);
                P3 q = b.Tip + b.Axis * (length * u);
                P3 side = b.Side * (length * half * wide * z);
                for (int i = 0; i < 3; i++)
                    Spot(g + j * 3 + i, q + side * (i - 1), x + .5 * i * span, v * yScale, b.Shine);
            }
        }

        // Golden veins follow the ten original bamboo sections.
        private static readonly double[] RuneAt = { 9.57, 8.50, 7.43, 6.36, 5.29, 4.22, 3.15, 2.09, 1.17, .60 };
        private double RunePlace(int k) { return RuneAt[k] * (Bamboo ? 1 : .91); }

        // heat: 0 plain blade, 1 molten gold. Above 1 the metal around the inlay glows as well.
        private void Rune(int layer, Colossus b, int k, double heat)
        {
            double s = RunePlace(k);
            if (heat <= .01 || s > Math.Min(b.Top, BladeEnd)) return;
            if (b.Face.Dot(_eye - b.Tip) < 0) b.Side = -b.Side;
            double size = Math.Min(.302, HalfWidth(s) * .65);
            Brand(layer, _art.FiligreeCut, k, b, s - .006, .004, size * 1.05, Clamp(heat * 1.6) * .84, 1);
            Brand(layer, _art.Filigree, k, b, s, 0, size, Clamp(heat * 1.8), Clamp(heat));
            P3 center = b.At(s, 0, Lift(s, 0));
            V p;
            if (heat <= .05 || !See(center, out p)) return;
            double r = Px(center) * b.W;
            Glow(layer + 1, p, r * .57, Gold, .17 * heat);
            if (heat > 1) Glow(layer + 1, p, r * .95, Pale, .55 * (heat - 1));
        }

        // Each vein follows the spine and the facets, so it stays on the metal from any side.
        private void Brand(int layer, BitmapSource image, int k, Colossus b, double along, double across, double size, double alpha, double light)
        {
            const int cells = 6;
            double u0 = k % 5 * .2 + .001, v0 = k / 5 * .5 + .002;
            int g = Grid(layer, image, cells + 1, cells + 1, alpha);
            for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                double u = i / (double)cells, v = j / (double)cells, s = along - (2 * v - 1) * (k < 8 ? .443 : k == 8 ? .296 : .236);
                SectionAt row = SectionAtBlade(s);
                double x = row.Center + across + (2 * u - 1) * Math.Min(size, row.Half * .78);
                Spot(g + j * (cells + 1) + i, b.At(s, x, row.Height(x) + .005), u0 + .198 * u, v0 + .496 * v, light);
            }
        }
    }
}

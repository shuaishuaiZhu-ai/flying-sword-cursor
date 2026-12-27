#if !MAC
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace FlyingSwordTrail
{
    // WPF tier 0 can spend multiple display intervals on one rotating translucent plane.
    // Composite the same projected triangles in horizontal bands on the CPU.
    internal sealed class HeavenRaster
    {
        // Smaller bands spread dense regions over more cores. Each band repeats triangle setup.
        private static readonly int Band = Environment.ProcessorCount >= 16 ? 8 : 32;
        // A driver can report a high tier even when the user disabled WPF acceleration.
        private static readonly bool Disabled = AccelerationDisabled();

        internal static bool SoftwareOnly
        {
            get { return Disabled || RenderOptions.ProcessRenderMode == RenderMode.SoftwareOnly || (RenderCapability.Tier >> 16) == 0; }
        }

        private static bool AccelerationDisabled()
        {
            try
            {
                return object.Equals(1, Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Avalon.Graphics", "DisableHWAcceleration", 0));
            }
            catch (System.Security.SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (System.IO.IOException) { return false; }
        }

        private sealed class Texture
        {
            internal readonly int W, H;
            internal readonly uint[] Pixels;

            internal Texture(BitmapSource b)
            {
                W = b.PixelWidth; H = b.PixelHeight;
                Pixels = new uint[W * H];
                if (b.Format != PixelFormats.Pbgra32) b = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
                b.CopyPixels(Pixels, W * 4, 0);
            }
        }
        private static readonly ConditionalWeakTable<BitmapSource, Texture> Cache = new ConditionalWeakTable<BitmapSource, Texture>();
        private static Texture Copy(BitmapSource b) { return new Texture(b); }
        private struct Vertex
        {
            internal double X, Y, U, V, Light;
        }
        private struct Triangle
        {
            internal Vertex A, B, C;
            internal Texture Tex;
            internal int Alpha;
        }

        private readonly List<Triangle> _tris = new List<Triangle>(12000);
        private readonly List<int>[] _bands;
        private readonly uint[] _pixels;
        private readonly WriteableBitmap _frame;
        private readonly int Width, Height;
        private BitmapSource _veil;
        private Color _veilColor;
        private double _sx, _sy;
        private Vertex[] _v = new Vertex[4096];

        private HeavenRaster(int w, int h)
        {
            Width = w; Height = h;
            _frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
            _pixels = new uint[w * h];
            _bands = new List<int>[(h + Band - 1) / Band];
            for (int i = 0; i < _bands.Length; i++) _bands[i] = new List<int>(1200);
        }
        internal static HeavenRaster Begin(HeavenRaster prior, double w, double h, double sx, double sy)
        {
            int x = (int)Math.Round(w / sx), y = (int)Math.Round(h / sy);
            if (x <= 0 || y <= 0) return null;
            if (prior == null || prior.Width != x || prior.Height != y) prior = new HeavenRaster(x, y);
            prior._sx = x / w; prior._sy = y / h;
            foreach (List<int> b in prior._bands) b.Clear();
            return prior;
        }

        // The gradient needs to sit between the lake and the original sword wheel.
        internal BitmapSource Veil(Color color)
        {
            if (_veil != null && _veilColor == color) return _veil;
            const int size = 256;
            byte[] pixels = new byte[size * size * 4];
            for (int i = 0; i < size * size; i++)
            {
                double x = (i % size + .5) * 2 / size - 1, y = (i / size + .5) * 2 / size - 1;
                double r = Math.Sqrt(x * x + y * y);
                int a = (int)(r < .55 ? 238 - 6 * r / .55 : r < .8 ? 232 - 42 * (r - .55) / .25
                    : Math.Max(0, 190 * (1 - r) / .2));
                pixels[i * 4] = (byte)(color.B * a / 255);
                pixels[i * 4 + 1] = (byte)(color.G * a / 255);
                pixels[i * 4 + 2] = (byte)(color.R * a / 255);
                pixels[i * 4 + 3] = (byte)a;
            }
            _veilColor = color;
            _veil = BitmapSource.Create(size, size, 96, 96, PixelFormats.Pbgra32, null, pixels, size * 4);
            _veil.Freeze();
            return _veil;
        }

        internal void Append(BitmapSource image, double opacity, List<Point3D> pos, List<Point> uv, List<Vector3D> light, List<int> indices)
        {
            Texture tex = Cache.GetValue(image, Copy);
            if (_v.Length < pos.Count) _v = new Vertex[pos.Count * 2];
            for (int i = 0; i < pos.Count; i++)
            {
                _v[i].X = pos[i].X * _sx - .5; _v[i].Y = -pos[i].Y * _sy - .5;
                _v[i].U = uv[i].X * tex.W - .5; _v[i].V = uv[i].Y * tex.H - .5;
                _v[i].Light = light[i].Z * 256;
            }
            int alpha = (int)(opacity * 256 + .5);
            for (int i = 0; i < indices.Count; i += 3)
            {
                Vertex a = _v[indices[i]], b = _v[indices[i + 1]], c = _v[indices[i + 2]], tmp;
                if (b.Y < a.Y) { tmp = a; a = b; b = tmp; }
                if (c.Y < b.Y) { tmp = b; b = c; c = tmp; }
                if (b.Y < a.Y) { tmp = a; a = b; b = tmp; }
                int y0 = Math.Max(0, (int)Math.Ceiling(a.Y)), y1 = Math.Min(Height, (int)Math.Ceiling(c.Y));
                if (y0 >= y1 || (a.X < 0 && b.X < 0 && c.X < 0) || (a.X >= Width && b.X >= Width && c.X >= Width)) continue;
                int id = _tris.Count;
                _tris.Add(new Triangle { A = a, B = b, C = c, Tex = tex, Alpha = alpha });
                for (int band = y0 / Band; band <= (y1 - 1) / Band; band++) _bands[band].Add(id);
            }
        }

        // Only an integer-aligned 1:1 copy can bypass WPF's second bilinear pass.
        private bool PixelAligned(DrawLayer layer, double w, double h)
        {
            PresentationSource source = PresentationSource.FromVisual(layer);
            if (source == null || !(source.RootVisual is TrailOverlayWindow)) return false;
            Transform transform = layer.TransformToAncestor(source.RootVisual) as Transform;
            if (transform == null) return false;
            Matrix m = transform.Value * source.CompositionTarget.TransformToDevice;
            return m.M12 == 0 && m.M21 == 0 && w * m.M11 == Width && h * m.M22 == Height
                && m.OffsetX == Math.Round(m.OffsetX) && m.OffsetY == Math.Round(m.OffsetY);
        }

        internal void Present(DrawLayer layer, double w, double h)
        {
            if (_tris.Count == 0) return;
            Parallel.For(0, _bands.Length, Paint);
            _frame.WritePixels(new Int32Rect(0, 0, Width, Height), _pixels, Width * 4, 0);
            Rect bounds = new Rect(0, 0, w, h);
            using (DrawingContext dc = layer.Open())
            {
                if (PixelAligned(layer, w, h))
                {
                    // Keep the sampling mode local to this frame. Other effects reuse the layer.
                    DrawingGroup copy = new DrawingGroup();
                    RenderOptions.SetBitmapScalingMode(copy, BitmapScalingMode.NearestNeighbor);
                    copy.Children.Add(new ImageDrawing(_frame, bounds));
                    dc.DrawDrawing(copy);
                }
                else dc.DrawImage(_frame, bounds);
            }
            _tris.Clear();
        }

        private void Paint(int band)
        {
            int top = band * Band, end = Math.Min(Height, top + Band);
            Array.Clear(_pixels, top * Width, (end - top) * Width);
            foreach (int id in _bands[band])
            {
                Triangle t = _tris[id];
                Vertex a = t.A, b = t.B, c = t.C;
                int y0 = Math.Max(top, (int)Math.Ceiling(a.Y)), y1 = Math.Min(end, (int)Math.Ceiling(c.Y));
                double dx = (c.X - a.X) / (c.Y - a.Y);
                double du = (c.U - a.U) / (c.Y - a.Y), dv = (c.V - a.V) / (c.Y - a.Y);
                double dl = (c.Light - a.Light) / (c.Y - a.Y);
                double inv = 1 / ((b.X - a.X) - dx * (b.Y - a.Y));
                double ux = ((b.U - a.U) - du * (b.Y - a.Y)) * inv;
                double vx = ((b.V - a.V) - dv * (b.Y - a.Y)) * inv;
                double lx = ((b.Light - a.Light) - dl * (b.Y - a.Y)) * inv;
                for (int y = y0; y < y1; y++)
                {
                    double x = a.X + dx * (y - a.Y);
                    double other = y < b.Y ? a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y)
                                           : b.X + (c.X - b.X) * (y - b.Y) / (c.Y - b.Y);
                    int left = Math.Max(0, (int)Math.Ceiling(Math.Min(x, other)));
                    int right = Math.Min(Width, (int)Math.Ceiling(Math.Max(x, other)));
                    if (left >= right) continue;
                    double u = a.U + du * (y - a.Y) + ux * (left - x);
                    double v = a.V + dv * (y - a.Y) + vx * (left - x);
                    double light = a.Light + dl * (y - a.Y) + lx * (left - x);
                    Span(_pixels, y * Width + left, y * Width + right, t.Tex, t.Alpha, u, v, light, ux, vx, lx);
                }
            }
        }

        // Four 16-bit lanes leave room for the products in bilinear filtering.
        private const ulong Mask = 0x00ff00ff00ff00ffUL, Half = 0x0080008000800080UL, One = 0x0001000100010001UL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Expand(uint c) { return ((ulong)c | ((ulong)c << 24)) & Mask; }

        private static void Span(uint[] dst, int start, int end, Texture tex, int alpha,
            double u, double v, double light, double du, double dv, double dl)
        {
            uint[] src = tex.Pixels;
            int w = tex.W, h = tex.H;
            int U = (int)(u * 65536), V = (int)(v * 65536), L = (int)(light * 65536);
            int xstep = (int)(du * 65536), ystep = (int)(dv * 65536), lstep = (int)(dl * 65536);
            for (int i = start; i < end; i++, U += xstep, V += ystep, L += lstep)
            {
                int x = U >> 16, y = V >> 16;
                uint fx = (uint)(U >> 8) & 255, fy = (uint)(V >> 8) & 255;
                if ((uint)x >= w - 1) { fx = x < 0 ? 0u : 256u; x = x < 0 ? 0 : w - 2; }
                if ((uint)y >= h - 1) { fy = y < 0 ? 0u : 256u; y = y < 0 ? 0 : h - 2; }
                int p = x + y * w;
                uint a = src[p], b = src[p + 1], c = src[p + w], d = src[p + w + 1];
                if ((a | b | c | d) == 0) continue;
                ulong ab = ((Expand(a) * (256 - fx) + Expand(b) * fx + Half) >> 8) & Mask;
                ulong cd = ((Expand(c) * (256 - fx) + Expand(d) * fx + Half) >> 8) & Mask;
                ulong s = ((ab * (256 - fy) + cd * fy + Half) >> 8) & Mask;
                uint opacity = ((uint)(s >> 48) * (uint)alpha + 128) >> 8;
                uint gain = (uint)(alpha * ((L + 32768) >> 16) + 128) >> 8;
                uint remain = 256 - opacity - (opacity >> 7);
                ulong dest = Expand(dst[i]);
                // The glow atlas stores additive colour above alpha. Saturate each lane independently.
                ulong result = (((s * gain + Half) >> 8) & 0x00ff00ff00ffUL)
                    + (((dest * remain + Half) >> 8) & Mask) + ((ulong)opacity << 48);
                result |= ((result >> 8) & One) * 255;
                dst[i] = ((uint)result & 0xff00ff) | ((uint)(result >> 24) & 0xff00ff00);
            }
        }
    }
}
#endif

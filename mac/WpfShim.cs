// The part of the WPF drawing API that FlyingSwordTrail.cs uses, drawn with Skia.
// The names and namespaces must match WPF, so the effect code compiles unchanged on macOS.
// Only what the effects need is here. Unsupported combinations are not detected.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using SkiaSharp;

namespace System.Windows
{
    public struct Point
    {
        public double X, Y;
        public Point(double x, double y) { X = x; Y = y; }
        public static Vector operator -(Point a, Point b) { return new Vector(a.X - b.X, a.Y - b.Y); }
    }

    public struct Vector
    {
        public double X, Y;
        public Vector(double x, double y) { X = x; Y = y; }
        public double Length { get { return Math.Sqrt(X * X + Y * Y); } }
    }

    public struct Rect
    {
        public double X, Y, Width, Height;
        public Rect(double x, double y, double w, double h) { X = x; Y = y; Width = w; Height = h; }
        internal SKRect Sk { get { return SKRect.Create((float)X, (float)Y, (float)Width, (float)Height); } }
    }

    public struct Int32Rect
    {
        public int X, Y, Width, Height;
        public Int32Rect(int x, int y, int w, int h) { X = x; Y = y; Width = w; Height = h; }
    }

    public class Freezable
    {
        public void Freeze() { }
    }
}

namespace System.Windows.Media
{
    public struct Color : IEquatable<Color>
    {
        public byte A, R, G, B;
        public static Color FromArgb(byte a, byte r, byte g, byte b) { return new Color { A = a, R = r, G = g, B = b }; }
        public static Color FromRgb(byte r, byte g, byte b) { return FromArgb(255, r, g, b); }
        internal SKColor Sk { get { return new SKColor(R, G, B, A); } }
        public bool Equals(Color c) { return A == c.A && R == c.R && G == c.G && B == c.B; }
        public override bool Equals(object o) { return o is Color && Equals((Color)o); }
        public override int GetHashCode() { return (A << 24) | (R << 16) | (G << 8) | B; }
        // Used as part of cache keys.
        public override string ToString() { return GetHashCode().ToString("X8"); }
    }

    public static class Colors
    {
        public static readonly Color White = Color.FromRgb(255, 255, 255), Black = Color.FromRgb(0, 0, 0);
    }

    public struct Matrix
    {
        internal SKMatrix Sk;
        public Matrix(double m11, double m12, double m21, double m22, double x, double y)
        {
            Sk = new SKMatrix((float)m11, (float)m21, (float)x, (float)m12, (float)m22, (float)y, 0, 0, 1);
        }
    }

    public class MatrixTransform
    {
        internal readonly Matrix Value;
        public MatrixTransform(Matrix m) { Value = m; }
    }

    public enum PixelFormat { Bgra32, Pbgra32, Gray8 }

    public static class PixelFormats
    {
        public const PixelFormat Bgra32 = PixelFormat.Bgra32, Pbgra32 = PixelFormat.Pbgra32, Gray8 = PixelFormat.Gray8;
    }

    public enum BrushMappingMode { Absolute }
    public enum PenLineCap { Flat, Round }
    public enum BitmapScalingMode { HighQuality }

    public static class RenderOptions
    {
        public static void SetBitmapScalingMode(DrawingVisual v, BitmapScalingMode mode) { v.HighQuality = true; }
    }

    public abstract class Brush : Freezable
    {
        public double Opacity = 1.0;
        internal byte Alpha { get { return (byte)Math.Round(Math.Clamp(Opacity, 0.0, 1.0) * 255.0); } }
        internal abstract void Apply(SKPaint paint, SKRect bounds);
    }

    public class SolidColorBrush : Brush
    {
        public readonly Color Color;
        public SolidColorBrush(Color c) { Color = c; }
        internal override void Apply(SKPaint paint, SKRect bounds)
        {
            byte a = (byte)Math.Round(Color.A * Math.Clamp(Opacity, 0.0, 1.0));
            paint.Color = new SKColor(Color.R, Color.G, Color.B, a);
        }
    }

    public class GradientStop
    {
        public readonly Color Color;
        public readonly double Offset;
        public GradientStop(Color c, double offset) { Color = c; Offset = offset; }
    }

    public class RadialGradientBrush : Brush
    {
        public readonly List<GradientStop> GradientStops = new List<GradientStop>();
        public RadialGradientBrush() { }
        public RadialGradientBrush(Color inner, Color outer)
        {
            GradientStops.Add(new GradientStop(inner, 0.0));
            GradientStops.Add(new GradientStop(outer, 1.0));
        }

        internal override void Apply(SKPaint paint, SKRect r)
        {
            List<GradientStop> stops = new List<GradientStop>(GradientStops);
            stops.Sort(delegate(GradientStop a, GradientStop b) { return a.Offset.CompareTo(b.Offset); });
            SKColor[] colors = stops.ConvertAll(delegate(GradientStop s) { return s.Color.Sk; }).ToArray();
            float[] pos = stops.ConvertAll(delegate(GradientStop s) { return (float)s.Offset; }).ToArray();
            // A unit circle stretched over the shape, like the relative mapping of WPF.
            SKMatrix map = new SKMatrix(r.Width * 0.5f, 0, r.MidX, 0, r.Height * 0.5f, r.MidY, 0, 0, 1);
            paint.Shader = SKShader.CreateRadialGradient(new SKPoint(0, 0), 1f, colors, pos, SKShaderTileMode.Clamp, map);
            paint.Color = SKColors.White.WithAlpha(Alpha);
        }
    }

    public class ImageBrush : Brush
    {
        public readonly Imaging.BitmapSource ImageSource;
        public BrushMappingMode ViewportUnits;
        private SKShader _shader;
        public ImageBrush(Imaging.BitmapSource src) { ImageSource = src; }

        /// <summary>The bitmap in its own pixel coordinates, for meshes.</summary>
        internal override void Apply(SKPaint paint, SKRect bounds)
        {
            if (_shader == null) _shader = ImageSource.Image.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, DrawingContext.Mipmapped);
            paint.Shader = _shader;
            paint.Color = SKColors.White.WithAlpha(Alpha);
        }
    }

    public class Pen : Freezable
    {
        public readonly Brush Brush;
        public readonly double Thickness;
        public PenLineCap StartLineCap, EndLineCap;
        public Pen(Brush b, double thickness) { Brush = b; Thickness = thickness; }
    }

    public class StreamGeometry : Freezable
    {
        internal SKPath Path;
        public StreamGeometryContext Open() { return new StreamGeometryContext(this); }
    }

    public class StreamGeometryContext : IDisposable
    {
        private readonly StreamGeometry _target;
        private readonly SKPath _path = new SKPath { FillType = SKPathFillType.EvenOdd };
        private bool _close;
        internal StreamGeometryContext(StreamGeometry g) { _target = g; }
        public void BeginFigure(Point p, bool isFilled, bool isClosed)
        {
            if (_close) _path.Close();
            _path.MoveTo((float)p.X, (float)p.Y);
            _close = isClosed;
        }
        public void LineTo(Point p, bool isStroked, bool isSmoothJoin) { _path.LineTo((float)p.X, (float)p.Y); }
        public void Dispose()
        {
            if (_close) _path.Close();
            _target.Path = _path;
        }
    }

    /// <summary>Records drawing commands. Dispose hands them to the visual.</summary>
    public class DrawingContext : IDisposable
    {
        internal static readonly SKSamplingOptions Linear = new SKSamplingOptions(SKFilterMode.Linear);
        internal static readonly SKSamplingOptions Mipmapped = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

        private readonly DrawingVisual _target;
        private readonly SKPictureRecorder _recorder = new SKPictureRecorder();
        private readonly SKCanvas _canvas;

        internal DrawingContext(DrawingVisual target)
        {
            _target = target;
            _canvas = _recorder.BeginRecording(Visual.Everything);
        }

        public void PushTransform(MatrixTransform t) { _canvas.Save(); _canvas.Concat(t.Value.Sk); }
        public void Pop() { _canvas.Restore(); }

        public void DrawImage(Imaging.BitmapSource bmp, Rect r) { DrawImage(bmp, r, 255); }

        private void DrawImage(Imaging.BitmapSource bmp, Rect r, byte alpha)
        {
            using (SKPaint p = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(alpha) })
                _canvas.DrawImage(bmp.Image, r.Sk, _target.HighQuality ? Mipmapped : Linear, p);
        }

        public void DrawRectangle(Brush b, Pen pen, Rect r)
        {
            ImageBrush image = b as ImageBrush;
            if (image != null) { DrawImage(image.ImageSource, r, image.Alpha); return; }
            using (SKPaint p = Fill(b, r.Sk)) _canvas.DrawRect(r.Sk, p);
        }

        public void DrawEllipse(Brush b, Pen pen, Point c, double rx, double ry)
        {
            SKRect box = new SKRect((float)(c.X - rx), (float)(c.Y - ry), (float)(c.X + rx), (float)(c.Y + ry));
            if (b != null) using (SKPaint p = Fill(b, box)) _canvas.DrawOval(box, p);
            if (pen != null) using (SKPaint p = Stroke(pen, box)) _canvas.DrawOval(box, p);
        }

        public void DrawGeometry(Brush b, Pen pen, StreamGeometry g)
        {
            if (b != null) using (SKPaint p = Fill(b, g.Path.Bounds)) _canvas.DrawPath(g.Path, p);
            if (pen != null) using (SKPaint p = Stroke(pen, g.Path.Bounds)) _canvas.DrawPath(g.Path, p);
        }

        private static SKPaint Fill(Brush b, SKRect bounds)
        {
            SKPaint p = new SKPaint { IsAntialias = true };
            b.Apply(p, bounds);
            return p;
        }

        private static SKPaint Stroke(Pen pen, SKRect bounds)
        {
            SKPaint p = Fill(pen.Brush, bounds);
            p.IsStroke = true;
            p.StrokeWidth = (float)pen.Thickness;
            p.StrokeCap = pen.StartLineCap == PenLineCap.Round ? SKStrokeCap.Round : SKStrokeCap.Butt;
            p.StrokeJoin = SKStrokeJoin.Round;
            return p;
        }

        public void Dispose()
        {
            _target.SetContent(_recorder.EndRecording());
            _recorder.Dispose();
        }
    }

    public abstract class Visual
    {
        internal static readonly SKRect Everything = new SKRect(-1e5f, -1e5f, 1e5f, 1e5f);
        internal abstract void Render(SKCanvas canvas);

        /// <summary>A copy of the current content that another thread can draw.</summary>
        internal SKPicture Snapshot()
        {
            using (SKPictureRecorder rec = new SKPictureRecorder())
            {
                Render(rec.BeginRecording(Everything));
                return rec.EndRecording();
            }
        }
    }

    public class ContainerVisual : Visual
    {
        public readonly List<Visual> Children = new List<Visual>();
        internal override void Render(SKCanvas canvas) { foreach (Visual v in Children) v.Render(canvas); }
    }

    public class DrawingVisual : Visual
    {
        internal bool HighQuality;
        private SKPicture _content;
        public DrawingContext RenderOpen() { return new DrawingContext(this); }
        internal void SetContent(SKPicture p)
        {
            if (_content != null) _content.Dispose();
            _content = p;
        }
        internal override void Render(SKCanvas canvas) { if (_content != null) canvas.DrawPicture(_content); }
    }
}

namespace System.Windows.Media.Imaging
{
    public class BitmapSource : Freezable
    {
        internal SKImage Image;
        public PixelFormat Format { get; internal set; }
        public int PixelWidth { get { return Image.Width; } }
        public int PixelHeight { get { return Image.Height; } }

        internal static SKImageInfo Info(int w, int h, PixelFormat f)
        {
            if (f == PixelFormat.Gray8) return new SKImageInfo(w, h, SKColorType.Gray8, SKAlphaType.Opaque);
            return new SKImageInfo(w, h, SKColorType.Bgra8888, f == PixelFormat.Bgra32 ? SKAlphaType.Unpremul : SKAlphaType.Premul);
        }

        // A private mapping returns the pages to the OS instead of retaining several themes in the native heap.
        protected static SKData Raster(int bytes)
        {
            if (bytes < 262144) return SKData.Create(bytes);
            using (var file = MemoryMappedFile.CreateNew(null, bytes))
            {
                var view = file.CreateViewAccessor(0, bytes);
                return SKData.Create(view.SafeMemoryMappedViewHandle.DangerousGetHandle(), bytes,
                    delegate(IntPtr data, object owner) { ((MemoryMappedViewAccessor)owner).Dispose(); }, view);
            }
        }

        public static unsafe BitmapSource Create(int w, int h, double dpiX, double dpiY, PixelFormat format, object palette, Array pixels, int stride)
        {
            System.Runtime.InteropServices.GCHandle pin = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                // Release large rasters with their last Skia reference, even when a picture outlives a theme.
                var info = Info(w, h, format == PixelFormat.Bgra32 ? PixelFormat.Pbgra32 : format);
                using (var storage = Raster(stride * h))
                {
                    if (format == PixelFormat.Bgra32)
                    {
                        using (var source = new SKPixmap(Info(w, h, format), pin.AddrOfPinnedObject(), stride))
                            if (!source.ReadPixels(info, storage.Data, stride)) throw new InvalidOperationException();
                    }
                    else Buffer.MemoryCopy((void*)pin.AddrOfPinnedObject(), (void*)storage.Data, storage.Size, storage.Size);
                    return new BitmapSource { Image = SKImage.FromPixels(info, storage, stride), Format = format };
                }
            }
            finally { pin.Free(); }
        }

        public void CopyPixels(byte[] dst, int stride, int offset) { CopyPixels(new Int32Rect(0, 0, PixelWidth, PixelHeight), dst, stride, offset); }

        public unsafe void CopyPixels(Int32Rect r, byte[] dst, int stride, int offset)
        {
            fixed (byte* p = &dst[offset])
            {
                if (!Image.ReadPixels(Info(r.Width, r.Height, Format), (IntPtr)p, stride, r.X, r.Y)) throw new InvalidOperationException("ReadPixels failed");
            }
        }
    }

    public enum BitmapCacheOption { OnLoad }

    // Keep monochrome masks in a single channel until tinting.
    public class BitmapImage : BitmapSource
    {
        public Uri UriSource;
        internal bool Mask;
        public BitmapCacheOption CacheOption;
        public void BeginInit() { }
        public void EndInit()
        {
            using (SKCodec codec = SKCodec.Create(UriSource.LocalPath))
            {
                if (codec == null) throw new InvalidDataException(UriSource.LocalPath);
                Format = Mask && codec.Info.ColorType == SKColorType.Gray8 ? PixelFormat.Gray8 : PixelFormat.Bgra32;
                var info = Info(codec.Info.Width, codec.Info.Height, Format);
                using (var storage = Raster(info.BytesSize))
                {
                    if (codec.GetPixels(info, storage.Data) != SKCodecResult.Success)
                        throw new InvalidDataException(UriSource.LocalPath);
                    Image = SKImage.FromPixels(info, storage, info.RowBytes);
                }
            }
        }
    }

    public class FormatConvertedBitmap : BitmapSource
    {
        public FormatConvertedBitmap(BitmapSource src, PixelFormat format, object palette, double alphaThreshold)
        {
            if (format == src.Format) { Image = src.Image; Format = format; return; }
            if (format != PixelFormat.Gray8 || src.Format != PixelFormat.Bgra32) throw new NotSupportedException();
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] px = new byte[w * h * 4], gray = new byte[w * h];
            src.CopyPixels(px, w * 4, 0);
            // The weights add up to 256, so gray pixels keep their exact value.
            for (int i = 0; i < gray.Length; i++) gray[i] = (byte)((px[i * 4] * 29 + px[i * 4 + 1] * 150 + px[i * 4 + 2] * 77) >> 8);
            Image = Create(w, h, 96, 96, format, null, gray, w).Image;
            Format = format;
        }
    }

    public class RenderTargetBitmap : BitmapSource
    {
        public RenderTargetBitmap(int w, int h, double dpiX, double dpiY, PixelFormat format)
        {
            Format = format;
            _info = Info(w, h, format);
        }
        private readonly SKImageInfo _info;
        public void Render(Visual v)
        {
            using (SKSurface s = SKSurface.Create(_info))
            {
                s.Canvas.Clear();
                v.Render(s.Canvas);
                Image = s.Snapshot();
            }
        }
    }

    public static class BitmapFrame
    {
        public static BitmapSource Create(BitmapSource src) { return src; }
    }

    public class PngBitmapEncoder
    {
        public readonly List<BitmapSource> Frames = new List<BitmapSource>();
        public void Save(Stream s)
        {
            using (SKData d = Frames[0].Image.Encode(SKEncodedImageFormat.Png, 100)) d.SaveTo(s);
        }
    }
}

namespace System.Windows.Media.Media3D
{
    public struct Point3D
    {
        public double X, Y, Z;
        public Point3D(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    public struct Vector3D
    {
        public double X, Y, Z;
        public Vector3D(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    public class Point3DCollection : List<Point3D>
    {
        public Point3DCollection(int capacity) : base(capacity) { }
        public Point3DCollection(IEnumerable<Point3D> items) : base(items) { }
    }

    public class Vector3DCollection : List<Vector3D>
    {
        public Vector3DCollection(IEnumerable<Vector3D> items) : base(items) { }
    }

    public class MeshGeometry3D : Freezable
    {
        public Point3DCollection Positions;
        public PointCollection TextureCoordinates;
        public Vector3DCollection Normals;
        public Int32Collection TriangleIndices;
    }

    public class Material : Freezable
    {
        internal readonly Brush Brush;
        internal Material(Brush b) { Brush = b; }
    }

    public class DiffuseMaterial : Material
    {
        public DiffuseMaterial(Brush b) : base(b) { }
    }

    public abstract class Model3D : Freezable
    {
        internal virtual void Render(SKCanvas canvas) { }
    }

    public class Model3DGroup : Model3D
    {
        public readonly List<Model3D> Children = new List<Model3D>();
        internal override void Render(SKCanvas canvas) { foreach (Model3D m in Children) m.Render(canvas); }
    }

    // Lights have no effect of their own. Meshes read the brightness from their normals, or are fully lit without normals.
    public class AmbientLight : Model3D
    {
        public AmbientLight(Color c) { }
    }

    public class DirectionalLight : Model3D
    {
        public DirectionalLight(Color c, Vector3D direction) { }
    }

    /// <summary>
    /// Triangles are drawn in index order without a depth test, so later ones must be closer to the camera.
    /// Skia indices have 16 bits: at most 65536 vertices per mesh.
    /// </summary>
    public class GeometryModel3D : Model3D
    {
        public MeshGeometry3D Geometry;
        public Material Material, BackMaterial;
        // Mesh batches share a recording thread. Only the shader and colour change.
        [ThreadStatic] private static SKPaint _meshPaint;
        // CreateCopy owns its copy. Reuse exact lengths for the many small strips in one frame.
        [ThreadStatic] private static (SKPoint[] xy, SKPoint[] uv, SKColor[] light)[] _small;
        [ThreadStatic] private static ushort[][] _triangles;
        public GeometryModel3D() { }
        public GeometryModel3D(MeshGeometry3D g, Material m) { Geometry = g; Material = m; }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        internal override void Render(SKCanvas canvas)
        {
            if (Geometry == null) return;
            ImageBrush brush = (ImageBrush)Material.Brush;
            int n = Geometry.Positions.Count, w = brush.ImageSource.PixelWidth, h = brush.ImageSource.PixelHeight;
            byte a = brush.Alpha;
            _small ??= new (SKPoint[], SKPoint[], SKColor[])[257];
            var temp = n < _small.Length ? _small[n] : default;
            if (temp.xy == null)
            {
                temp = (new SKPoint[n], new SKPoint[n], new SKColor[n]);
                if (n < _small.Length) _small[n] = temp;
            }
            SKPoint[] pos = temp.xy, uv = temp.uv;
            SKColor[] light = (Geometry.Normals != null || a < 255) ? temp.light : null;
            for (int i = 0; i < n; i++)
            {
                Point3D p = Geometry.Positions[i];
                Point t = Geometry.TextureCoordinates[i];
                pos[i] = new SKPoint((float)p.X, (float)-p.Y);
                uv[i] = new SKPoint((float)(t.X * w), (float)(t.Y * h));
                if (light == null) continue;
                byte v = Geometry.Normals == null ? (byte)255 : (byte)Math.Round(Math.Abs(Geometry.Normals[i].Z) * 255.0);
                light[i] = new SKColor(v, v, v, a);
            }
            _triangles ??= new ushort[769][];
            int count = Geometry.TriangleIndices.Count;
            ushort[] idx = count >= _triangles.Length ? new ushort[count] : (_triangles[count] ??= new ushort[count]);
            for (int i = 0; i < idx.Length; i++) idx[i] = checked((ushort)Geometry.TriangleIndices[i]);
            SKPaint paint = _meshPaint ??= new SKPaint();
            using (SKVertices mesh = SKVertices.CreateCopy(SKVertexMode.Triangles, pos, uv, light, idx))
            {
                brush.Apply(paint, default(SKRect));
                // Vertex colors already carry brush.Alpha; keep paint opaque for deterministic alpha across Skia backends.
                if (light != null) paint.Color = SKColors.White;
                canvas.DrawVertices(mesh, SKBlendMode.Modulate, paint);
            }
        }
    }

    public class ModelVisual3D
    {
        public Model3D Content;
    }

    public class OrthographicCamera : Freezable
    {
        public double NearPlaneDistance, FarPlaneDistance;
        public OrthographicCamera(Point3D position, Vector3D look, Vector3D up, double width) { }
    }

    /// <summary>The effects always set up the camera so that a world point (x, y) lands on the window point (x, -y).</summary>
    public class Viewport3DVisual : Visual
    {
        public readonly List<ModelVisual3D> Children = new List<ModelVisual3D>();
        public OrthographicCamera Camera;
        public Rect Viewport;
        internal override void Render(SKCanvas canvas) { foreach (ModelVisual3D v in Children) v.Content.Render(canvas); }
    }
}

namespace System.Windows.Media
{
    public class PointCollection : List<Point>
    {
        public PointCollection(int capacity) : base(capacity) { }
        public PointCollection(IEnumerable<Point> items) : base(items) { }
    }

    public class Int32Collection : List<int>
    {
        public Int32Collection(int capacity) : base(capacity) { }
        public Int32Collection(IEnumerable<int> items) : base(items) { }
    }
}

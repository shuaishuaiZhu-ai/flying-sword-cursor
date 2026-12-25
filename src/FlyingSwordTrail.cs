using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
// MAC is defined by mac/FlyingSwordTrail.Mac.csproj. That build shares the effects and replaces the desktop integration.
#if !MAC
using System.Windows.Interop;
using System.IO.Compression;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

[assembly: AssemblyFileVersion("1.0.6.0")]
[assembly: AssemblyInformationalVersion("1.0.6")]
#endif

namespace FlyingSwordTrail
{
    public enum TrailMode
    {
        Smart = 0,
        Turbo = 1,
        DragOnly = 2
    }

    public enum TrailLengthPreset
    {
        Short = 0,
        Medium = 1,
        Long = 2
    }

    public enum ArrayFormation
    {
        BaguaTiangang = 0, // 八卦天罡剑阵 (Current equipped sword, 28 swords + Bagua & Taiji)
        FiveElements = 1,  // 五行圣剑大阵 (All 5 legendary swords together + Pentagram!)
        HeavenCrown = 2,   // 大庚剑阵
        MyriadSwords = 3   // 万剑归宗: three wheels, a giant sword and the parting sky
    }

    public class SwordTheme
    {
        public string Key;
        public string DisplayName;
        public Color HazeStart, HazeEnd;
        public Color BloomStart, BloomEnd;
        public Color DepthStart, DepthEnd;
        public Color BodyStart, BodyMid, BodyEnd;
        public Color CoreStart, CoreEnd;
        public Color FilamentAStart, FilamentAEnd;
        public Color FilamentBStart, FilamentBEnd;
        public Color SparkCore, SparkGlow;
        public Color GoldCore, GoldGlow;
        public Color RunePrimary, RuneSecondary;

        public static readonly string[] AllKeys = new string[]
        {
            "qingming", "chixiao", "zidian", "shuanghua", "xuanyuan"
        };

        public static Dictionary<string, SwordTheme> CreateAll()
        {
            Dictionary<string, SwordTheme> d = new Dictionary<string, SwordTheme>();

            SwordTheme qm = new SwordTheme();
            qm.Key = "qingming"; qm.DisplayName = "青冥绝影剑 (翡翠)";
            qm.HazeStart = Color.FromRgb(0, 155, 95); qm.HazeEnd = Color.FromRgb(12, 245, 168);
            qm.BloomStart = Color.FromRgb(0, 185, 112); qm.BloomEnd = Color.FromRgb(26, 255, 182);
            qm.DepthStart = Color.FromRgb(0, 148, 92); qm.DepthEnd = Color.FromRgb(0, 228, 145);
            qm.BodyStart = Color.FromRgb(0, 210, 128); qm.BodyMid = Color.FromRgb(38, 255, 195); qm.BodyEnd = Color.FromRgb(192, 255, 232);
            qm.CoreStart = Color.FromRgb(145, 255, 218); qm.CoreEnd = Color.FromRgb(252, 255, 254);
            qm.FilamentAStart = Color.FromRgb(0, 238, 180); qm.FilamentAEnd = Color.FromRgb(218, 255, 245);
            qm.FilamentBStart = Color.FromRgb(255, 198, 52); qm.FilamentBEnd = Color.FromRgb(255, 250, 195);
            qm.SparkCore = Color.FromRgb(238, 255, 248); qm.SparkGlow = Color.FromRgb(12, 255, 168);
            qm.GoldCore = Color.FromRgb(255, 252, 220); qm.GoldGlow = Color.FromRgb(255, 216, 72);
            qm.RunePrimary = Color.FromRgb(24, 255, 175); qm.RuneSecondary = Color.FromRgb(255, 224, 98);
            d[qm.Key] = qm;

            SwordTheme cx = new SwordTheme();
            cx.Key = "chixiao"; cx.DisplayName = "焚天赤霄剑 (烈焰)";
            cx.HazeStart = Color.FromRgb(195, 28, 14); cx.HazeEnd = Color.FromRgb(255, 108, 28);
            cx.BloomStart = Color.FromRgb(225, 42, 18); cx.BloomEnd = Color.FromRgb(255, 142, 36);
            cx.DepthStart = Color.FromRgb(178, 22, 14); cx.DepthEnd = Color.FromRgb(248, 86, 24);
            cx.BodyStart = Color.FromRgb(245, 58, 22); cx.BodyMid = Color.FromRgb(255, 148, 36); cx.BodyEnd = Color.FromRgb(255, 238, 165);
            cx.CoreStart = Color.FromRgb(255, 212, 128); cx.CoreEnd = Color.FromRgb(255, 254, 242);
            cx.FilamentAStart = Color.FromRgb(255, 92, 28); cx.FilamentAEnd = Color.FromRgb(255, 235, 160);
            cx.FilamentBStart = Color.FromRgb(255, 206, 48); cx.FilamentBEnd = Color.FromRgb(255, 252, 210);
            cx.SparkCore = Color.FromRgb(255, 248, 218); cx.SparkGlow = Color.FromRgb(255, 96, 28);
            cx.GoldCore = Color.FromRgb(255, 252, 225); cx.GoldGlow = Color.FromRgb(255, 205, 52);
            cx.RunePrimary = Color.FromRgb(255, 112, 36); cx.RuneSecondary = Color.FromRgb(255, 222, 82);
            d[cx.Key] = cx;

            SwordTheme zd = new SwordTheme();
            zd.Key = "zidian"; zd.DisplayName = "紫电雷鸣剑 (神雷)";
            zd.HazeStart = Color.FromRgb(95, 24, 195); zd.HazeEnd = Color.FromRgb(172, 72, 255);
            zd.BloomStart = Color.FromRgb(122, 36, 228); zd.BloomEnd = Color.FromRgb(192, 108, 255);
            zd.DepthStart = Color.FromRgb(98, 26, 188); zd.DepthEnd = Color.FromRgb(162, 68, 255);
            zd.BodyStart = Color.FromRgb(148, 52, 255); zd.BodyMid = Color.FromRgb(186, 118, 255); zd.BodyEnd = Color.FromRgb(220, 246, 255);
            zd.CoreStart = Color.FromRgb(185, 236, 255); zd.CoreEnd = Color.FromRgb(252, 254, 255);
            zd.FilamentAStart = Color.FromRgb(95, 232, 255); zd.FilamentAEnd = Color.FromRgb(236, 252, 255);
            zd.FilamentBStart = Color.FromRgb(198, 92, 255); zd.FilamentBEnd = Color.FromRgb(245, 220, 255);
            zd.SparkCore = Color.FromRgb(242, 248, 255); zd.SparkGlow = Color.FromRgb(172, 78, 255);
            zd.GoldCore = Color.FromRgb(238, 252, 255); zd.GoldGlow = Color.FromRgb(92, 236, 255);
            zd.RunePrimary = Color.FromRgb(178, 92, 255); zd.RuneSecondary = Color.FromRgb(108, 238, 255);
            d[zd.Key] = zd;

            SwordTheme sh = new SwordTheme();
            sh.Key = "shuanghua"; sh.DisplayName = "霜华寒冰剑 (极冰)";
            sh.HazeStart = Color.FromRgb(12, 128, 212); sh.HazeEnd = Color.FromRgb(68, 224, 255);
            sh.BloomStart = Color.FromRgb(24, 158, 238); sh.BloomEnd = Color.FromRgb(115, 238, 255);
            sh.DepthStart = Color.FromRgb(14, 118, 198); sh.DepthEnd = Color.FromRgb(42, 206, 252);
            sh.BodyStart = Color.FromRgb(28, 182, 252); sh.BodyMid = Color.FromRgb(112, 235, 255); sh.BodyEnd = Color.FromRgb(235, 252, 255);
            sh.CoreStart = Color.FromRgb(196, 246, 255); sh.CoreEnd = Color.FromRgb(255, 255, 255);
            sh.FilamentAStart = Color.FromRgb(65, 222, 255); sh.FilamentAEnd = Color.FromRgb(240, 253, 255);
            sh.FilamentBStart = Color.FromRgb(185, 238, 255); sh.FilamentBEnd = Color.FromRgb(255, 255, 255);
            sh.SparkCore = Color.FromRgb(248, 254, 255); sh.SparkGlow = Color.FromRgb(58, 220, 255);
            sh.GoldCore = Color.FromRgb(255, 255, 255); sh.GoldGlow = Color.FromRgb(155, 240, 255);
            sh.RunePrimary = Color.FromRgb(78, 228, 255); sh.RuneSecondary = Color.FromRgb(225, 248, 255);
            d[sh.Key] = sh;

            SwordTheme xy = new SwordTheme();
            xy.Key = "xuanyuan"; xy.DisplayName = "轩辕金龙剑 (圣金)";
            xy.HazeStart = Color.FromRgb(198, 128, 14); xy.HazeEnd = Color.FromRgb(255, 212, 58);
            xy.BloomStart = Color.FromRgb(228, 158, 22); xy.BloomEnd = Color.FromRgb(255, 228, 86);
            xy.DepthStart = Color.FromRgb(184, 118, 12); xy.DepthEnd = Color.FromRgb(242, 188, 36);
            xy.BodyStart = Color.FromRgb(242, 178, 28); xy.BodyMid = Color.FromRgb(255, 226, 98); xy.BodyEnd = Color.FromRgb(255, 252, 215);
            xy.CoreStart = Color.FromRgb(255, 246, 185); xy.CoreEnd = Color.FromRgb(255, 255, 248);
            xy.FilamentAStart = Color.FromRgb(255, 206, 48); xy.FilamentAEnd = Color.FromRgb(255, 252, 215);
            xy.FilamentBStart = Color.FromRgb(255, 118, 42); xy.FilamentBEnd = Color.FromRgb(255, 238, 148);
            xy.SparkCore = Color.FromRgb(255, 254, 236); xy.SparkGlow = Color.FromRgb(255, 210, 52);
            xy.GoldCore = Color.FromRgb(255, 255, 245); xy.GoldGlow = Color.FromRgb(255, 142, 48);
            xy.RunePrimary = Color.FromRgb(255, 214, 62); xy.RuneSecondary = Color.FromRgb(255, 248, 198);
            d[xy.Key] = xy;

            return d;
        }
    }

    public struct TrailSample
    {
        public double X, Y, Time, Intensity, Speed;
        public bool IsDrag;
    }

    public struct SplinePoint
    {
        public double X, Y, AgeFrac, Intensity, ArcLen, Nx, Ny;
        public bool IsDrag;
    }

    public class SparkParticle
    {
        public double X, Y, Vx, Vy, Born, Life, Size, Angle, Spin;
        public int Kind;
        public Color CoreColor, GlowColor;
    }

    public class ClickRipple
    {
        public double X, Y, Born, Life, MaxRadius;
        public bool RightClick;
    }

    public class MonitorInfoData
    {
        public int Left, Top, Right, Bottom;
        public double DpiX, DpiY;   // DPI of the overlay window, converts physical pixels to DIPs
        public double PointerDpi;   // Windows scales the system pointer with this DPI
        public double PixelScale = 1.0;
        public bool IsPrimary;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    /// <summary>
    /// Accurate, rotation- and scale-invariant 3-Circles-within-3-Seconds Gesture Recognizer!
    /// Uses cumulative signed turning angle with winding-consistency & bounding-box guards
    /// so natural circling triggers reliably while normal cursor work never false-triggers.
    /// </summary>
    public class CircleGestureDetector
    {
        private struct GSample
        {
            public double X, Y, Time, DTheta, SegLen;
        }

        private readonly List<GSample> _pts = new List<GSample>(256);
        private double _lastX = double.NaN;
        private double _lastY = double.NaN;
        private double _prevVx = double.NaN;
        private double _prevVy = double.NaN;
        private double _lastPointTime = double.NaN;
        private double _cooldownUntil;

        public bool Enabled = true;
        public bool RequireCtrl = false; // Optional extra guard: require holding Ctrl while circling
        public double ChargeProgress; // 0..1 live visual charge feedback once >= 1.65 circles spun
        public double ChargeCenterX;
        public double ChargeCenterY;
        public double ChargeRadius;
        public double LastUpdateTime;

        private const double WindowSeconds = 3.0;
        private const double MaxPauseSeconds = 0.38; // Break gesture if pointer pauses > 380ms
        private const double MinDurationSeconds = 0.45; // Reject sub-450ms optical sensor bursts
        private const double MaxStepLength = 380.0; // Reject cursor warps / cross-screen jumps
        private const double TriggerTurns = 2.90; // Require ~3 full deliberate turns within 3.0s
        private const double ChargeStartTurns = 1.65;
        private const double TriggerRadians = TriggerTurns * 2.0 * Math.PI;
        private const double CooldownSeconds = 10.0; // Covers full 7.15s Da Geng array + cooldown

        public void Reset()
        {
            _pts.Clear();
            _lastX = double.NaN;
            _lastY = double.NaN;
            _prevVx = double.NaN;
            _prevVy = double.NaN;
            _lastPointTime = double.NaN;
            ChargeProgress = 0.0;
        }

        public bool AddPoint(double x, double y, double now, out double triggerX, out double triggerY)
        {
            triggerX = x;
            triggerY = y;
            LastUpdateTime = now;

            if (!Enabled || now < _cooldownUntil)
            {
                ChargeProgress = 0.0;
                return false;
            }

            // Continuous spin required: a pause > 380ms breaks any prior partial loop.
            if (!double.IsNaN(_lastPointTime) && now - _lastPointTime > MaxPauseSeconds)
            {
                Reset();
            }

            if (double.IsNaN(_lastX))
            {
                _lastX = x; _lastY = y; _lastPointTime = now;
                return false;
            }

            double vx = x - _lastX;
            double vy = y - _lastY;
            double len = Math.Sqrt(vx * vx + vy * vy);
            if (len < 9.0) return false; // ignore micro-jitter without refreshing pause timer
            if (len > MaxStepLength)
            {
                // Sudden jump / FPS cursor recenter -> reset gesture
                Reset();
                _lastX = x; _lastY = y; _lastPointTime = now;
                return false;
            }

            double dTheta = 0.0;
            if (!double.IsNaN(_prevVx))
            {
                double cross = _prevVx * vy - _prevVy * vx;
                double dot = _prevVx * vx + _prevVy * vy;
                dTheta = Math.Atan2(cross, dot);
                // Guard against single-step sharp reversals inflating cumulative angle
                if (dTheta > 1.55) dTheta = 1.55;
                if (dTheta < -1.55) dTheta = -1.55;
            }

            GSample s = new GSample();
            s.X = x; s.Y = y; s.Time = now; s.DTheta = dTheta; s.SegLen = len;
            _pts.Add(s);

            _lastX = x; _lastY = y;
            _prevVx = vx; _prevVy = vy;
            _lastPointTime = now;

            // Prune samples older than 3.0s
            double cutoff = now - WindowSeconds;
            int rm = 0;
            while (rm < _pts.Count && _pts[rm].Time < cutoff) rm++;
            if (rm > 0) _pts.RemoveRange(0, rm);

            if (_pts.Count < 18)
            {
                ChargeProgress = 0.0;
                return false;
            }

            // Scan backward inside the 3.0s window to find consistent, compact circular winding.
            double net = 0.0;
            double absSum = 0.0;
            double pathLen = 0.0;
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            double sumX = 0.0, sumY = 0.0;
            int cnt = 0;

            double bestCharge = 0.0;
            double bestCx = x, bestCy = y, bestR = 90.0;

            for (int i = _pts.Count - 1; i >= 0; i--)
            {
                GSample p = _pts[i];
                net += p.DTheta;
                absSum += Math.Abs(p.DTheta);
                pathLen += p.SegLen;
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
                sumX += p.X; sumY += p.Y;
                cnt++;

                if (cnt >= 14 && absSum > 0.1)
                {
                    double consistency = Math.Abs(net) / absSum;
                    double bw = maxX - minX;
                    double bh = maxY - minY;
                    double minSide = Math.Min(bw, bh);
                    double maxSide = Math.Max(1.0, Math.Max(bw, bh));
                    double aspect = minSide / maxSide;

                    if (consistency >= 0.82 && minSide >= 90.0 && maxSide <= 950.0 && aspect >= 0.52)
                    {
                        double circles = Math.Abs(net) / (2.0 * Math.PI);
                        double ch = (circles - ChargeStartTurns) / (TriggerTurns - ChargeStartTurns);
                        if (ch > bestCharge)
                        {
                            bestCharge = ch;
                            bestCx = sumX / cnt;
                            bestCy = sumY / cnt;
                            bestR = Math.Max(60.0, Math.Min(210.0, (bw + bh) * 0.28));
                        }

                        if (Math.Abs(net) >= TriggerRadians)
                        {
                            double duration = now - p.Time;
                            if (duration < MinDurationSeconds || duration > WindowSeconds) continue;

                            // Radial compactness check: points must orbit a stable center (rejects spirals/UI wandering).
                            double cx = sumX / cnt;
                            double cy = sumY / cnt;
                            double sumR = 0.0;
                            for (int j = i; j < _pts.Count; j++)
                            {
                                double dx = _pts[j].X - cx, dy = _pts[j].Y - cy;
                                sumR += Math.Sqrt(dx * dx + dy * dy);
                            }
                            double meanR = sumR / cnt;
                            if (meanR < 44.0) continue;

                            double varR = 0.0;
                            for (int j = i; j < _pts.Count; j++)
                            {
                                double dx = _pts[j].X - cx, dy = _pts[j].Y - cy;
                                double dr = Math.Sqrt(dx * dx + dy * dy) - meanR;
                                varR += dr * dr;
                            }
                            double relStdR = Math.Sqrt(varR / cnt) / meanR;
                            double minArcLen = Math.Max(820.0, 2.35 * 2.0 * Math.PI * meanR);

                            if (relStdR <= 0.38 && pathLen >= minArcLen)
                            {
                                triggerX = cx;
                                triggerY = cy;
                                _cooldownUntil = now + CooldownSeconds;
                                Reset();
                                return true;
                            }
                        }
                    }
                }
            }

            ChargeProgress = bestCharge < 0.0 ? 0.0 : (bestCharge > 1.0 ? 1.0 : bestCharge);
            ChargeCenterX = bestCx;
            ChargeCenterY = bestCy;
            ChargeRadius = bestR;
            return false;
        }

        public void DecayIfStale(double now)
        {
            if (now - LastUpdateTime > 0.38)
            {
                ChargeProgress *= 0.80;
                if (ChargeProgress < 0.02) ChargeProgress = 0.0;
            }
        }
    }

    /// <summary>
    /// Frozen render resources shared between frames. UI thread only.
    /// </summary>
    internal static class FxCache
    {
        private static readonly Dictionary<int, SolidColorBrush> _solid = new Dictionary<int, SolidColorBrush>();
        private static readonly ConditionalWeakTable<BitmapSource, Dictionary<Tuple<int, int>, ImageBrush[]>> _images =
            new ConditionalWeakTable<BitmapSource, Dictionary<Tuple<int, int>, ImageBrush[]>>();

        // Size is bounded: a few theme colors x 256 alpha levels.
        public static SolidColorBrush Solid(Color c)
        {
            int key = (c.A << 24) | (c.R << 16) | (c.G << 8) | c.B;
            SolidColorBrush b;
            if (!_solid.TryGetValue(key, out b))
            {
                b = new SolidColorBrush(c);
                b.Freeze();
                _solid[key] = b;
            }
            return b;
        }

        /// <summary>
        /// Draws an upright bitmap with opacity. The opacity lives in the brush.
        /// Do not use PushOpacity here: it allocates one offscreen layer per sword and dominated the frame time.
        /// nominalW/nominalH: resting size in device pixels, used to pick the prescaled bitmap.
        /// </summary>
        public static void DrawImage(DrawingContext dc, BitmapSource bmp, Rect rect, double opacity, double nominalW, double nominalH)
        {
            // 1.5x keeps rotated edges sharp. Never upscale the source.
            double k = Math.Min(1.5, bmp.PixelWidth / Math.Max(1.0, nominalW));
            var images = _images.GetOrCreateValue(bmp);
            Tuple<int, int> key = Tuple.Create(Math.Max(1, (int)Math.Ceiling(nominalW * k)), Math.Max(1, (int)Math.Ceiling(nominalH * k)));
            ImageBrush[] levels;
            if (!images.TryGetValue(key, out levels))
            {
                levels = new ImageBrush[256];
                images[key] = levels;
            }
            int a = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, opacity)) * 255.0);
            if (levels[a] == null)
            {
                if (levels[255] == null)
                {
                    // Small reductions look the same without a resampled copy, and making one costs a visible hitch.
                    bool shrink = key.Item2 < bmp.PixelHeight * 0.75;
                    levels[255] = new ImageBrush(shrink ? Prescale(bmp, key.Item1, key.Item2) : bmp);
                    levels[255].Freeze();
                }
                if (a < 255)
                {
                    levels[a] = new ImageBrush(levels[255].ImageSource);
                    levels[a].Opacity = a / 255.0;
                    levels[a].Freeze();
                }
            }
            dc.DrawRectangle(levels[a], null, rect);
        }

        // Bilinear sampling skips texels below 50% size and makes the blades shimmer. Resample once in high quality.
        private static BitmapSource Prescale(BitmapSource bmp, int w, int h)
        {
            DrawingVisual dv = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
            using (DrawingContext dc = dv.RenderOpen()) dc.DrawImage(bmp, new Rect(0, 0, w, h));
            RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }
    }

    /// <summary>
    /// Images for the sword arrays. Only the selected formation and theme are loaded.
    /// Loading takes long enough to swallow the opening animation, so WarmUp does it in the background.
    /// All images are frozen and can be used from any thread.
    /// </summary>
    public partial class ArrayAssets
    {
        // Must match ROLL_FRAMES, LEVELS, HALF_WIDTH, GIANT_FRAMES, PETAL_FRAMES, BOLT_ROWS and DISC_FILL in generate_array_assets.py.
        public const int RollFrames = 16;
        private static readonly int[] SwordLevels = { 720, 540, 400, 300, 220, 160 }; // heights of the size copies of a sword
        public const double SwordHalfWidth = 0.105; // in sword lengths
        public const int GiantFrames = 9;       // views of the giant sword, rolled from 0 to 90 degrees
        public const int PetalFrames = 8;
        public const int BoltRows = 8;
        public const double DiscFill = 0.94;

        private readonly string _baseDir;
        private readonly object _sync = new object();
        private readonly Dictionary<string, BitmapSource[]> _swords = new Dictionary<string, BitmapSource[]>();
        private readonly Dictionary<string, BitmapSource[]> _tiles = new Dictionary<string, BitmapSource[]>();
        private readonly Dictionary<string, BitmapSource> _tinted = new Dictionary<string, BitmapSource>();
        private readonly Dictionary<string, GiantSlot[]> _slots = new Dictionary<string, GiantSlot[]>();

        public ArrayAssets(string baseDir) { _baseDir = baseDir; }

        // A frame keeps its entire formation live, including art used only in later shots.
        private sealed class Use
        {
            public int Last, Pending;
            public readonly HashSet<object> Items = new HashSet<object>();
        }

        private readonly Dictionary<string, Use> _uses = new Dictionary<string, Use>();
        private int _generation;
        private Use _playing, _preparing;
        private bool _opening;
        private Thread _worker;
        private Task _queue;

        private Use Touch(ArrayFormation formation, SwordTheme theme)
        {
            string key = theme.Key + (int)formation;
            Use use;
            if (!_uses.TryGetValue(key, out use)) _uses[key] = use = new Use();
            use.Last = _generation;
            return use;
        }

        internal void Playing(ArrayFormation formation, SwordTheme theme, bool opening)
        {
            lock (_sync)
            {
                _playing = Touch(formation, theme);
                _opening = opening;
            }
        }

        private T Remember<T>(T value)
        {
            Use use = Thread.CurrentThread == _worker ? _preparing : _playing;
            if (use != null && value != null) use.Items.Add(value);
            return value;
        }

        // Concurrent requests for the same image share one build. Other lookups never wait for it.
        private readonly Dictionary<Tuple<object, object>, object> _building = new Dictionary<Tuple<object, object>, object>();

        private T Cached<K, T>(Dictionary<K, T> cache, K key, Func<T> build)
        {
            Tuple<object, object> id;
            object job;
            lock (_sync)
            {
                T found;
                if (cache.TryGetValue(key, out found)) return Remember(found);
                // A cold opening can draw each layer as it arrives.
                if (_opening && _playing != null && _playing.Pending > 0 && Thread.CurrentThread != _worker) return default(T);
                id = Tuple.Create<object, object>(cache, key);
                if (!_building.TryGetValue(id, out job)) _building[id] = job = new Lazy<T>(build);
            }
            T value = ((Lazy<T>)job).Value;
            lock (_sync)
            {
                cache[key] = value;
                _building.Remove(id);
                return Remember(value);
            }
        }

        private static void Trim<K, T>(Dictionary<K, T> cache, HashSet<object> keep)
        {
            foreach (K key in new List<K>(cache.Keys))
                if (cache[key] != null && !keep.Contains(cache[key])) cache.Remove(key);
        }

        private void Trim()
        {
            HashSet<object> keep = new HashSet<object>();
            foreach (string key in new List<string>(_uses.Keys))
            {
                Use use = _uses[key];
                if (use.Pending > 0 || _generation - use.Last < 2) keep.UnionWith(use.Items);
                else
                {
                    if (use == _playing) _playing = null;
                    _uses.Remove(key);
                }
            }
            Trim(_swords, keep);
            Trim(_tiles, keep);
            Trim(_tinted, keep);
            Trim(_slots, keep);
            Trim(_levels, keep);
            Trim(_heaven, keep);
        }

        // Serialize requests in selection order. Painting never joins the warm-up queue.
        public void WarmUp(ArrayFormation formation, SwordTheme theme)
        {
            Action work = delegate
            {
                lock (_sync)
                {
                    _generation++;
                    _worker = Thread.CurrentThread;
                    _preparing = Touch(formation, theme);
                }
                try { Prepare(formation, theme); }
                finally
                {
                    lock (_sync)
                    {
                        _worker = null;
                        _preparing.Pending--;
                        _preparing = null;
                        Trim();
                    }
                }
            };
            // Compile alongside image preparation for an immediate first trigger.
            if (formation == ArrayFormation.MyriadSwords && Interlocked.Exchange(ref _compileStarted, 1) == 0)
                Task.Factory.StartNew(CompileRenderer, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
            lock (_sync)
            {
                Touch(formation, theme).Pending++;
                _queue = _queue == null
                    ? Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default)
                    : _queue.ContinueWith(delegate(Task prior) { work(); }, TaskScheduler.Default);
            }
        }

        private static int _compileStarted;

        // Run once, off the image queue so the next theme can start immediately.
        private static void CompileRenderer()
        {
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static |
                BindingFlags.Public | BindingFlags.NonPublic;
            foreach (Type type in new Type[] { typeof(SwordArrayEffect), typeof(StripMesh) })
                foreach (MethodInfo method in type.GetMethods(flags))
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }

        private void Prepare(ArrayFormation formation, SwordTheme theme)
        {
            Color gold = SwordArrayEffect.GoldFor(formation, theme), prim = theme.RunePrimary;
            bool lotus = SwordArrayEffect.IsDaGeng(formation);
            if (formation == ArrayFormation.MyriadSwords)
            {
                Picture("valley");
                Picture("cliffs");
                Sword(theme.Key, 0);
                Tinted("corona", prim, SwordArrayEffect.White);
                Tinted("corona", gold, SwordArrayEffect.White);
                Giant(theme.Key);
                GiantSlots(theme.Key);
                Sword(SwordArrayEffect.PartnerKey(theme), 0.0);
                Tinted("giant_" + theme.Key + "_halo", prim, SwordArrayEffect.White);
            }
            GroundDisc(formation, true, theme);
            if (!lotus) GroundDisc(formation, false, theme);
            SwordArrayEffect.Clouds(this, theme);
            Seal(formation, theme);
            Bolts(lotus ? gold : prim);
            Tinted("mist", prim, prim);
            Tinted("shock", prim, prim);
            Tinted("shock", gold, gold);
            foreach (string name in new string[] { "rays", "core", "streak", "spark" })
            {
                Tinted(name, prim, SwordArrayEffect.White);
                Tinted(name, gold, SwordArrayEffect.White);
            }
            if (lotus)
            {
                Petals();
                Tinted("mist", gold, gold);
                Tinted("streak", SwordArrayEffect.Pale(prim), SwordArrayEffect.Pale(prim));
                Tinted("dageng_arcs", prim, SwordArrayEffect.White);
                Tinted("dageng_arcs", gold, SwordArrayEffect.White);
                Tinted("needle", gold, gold);
            }
            Solid("dageng_rim", SwordArrayEffect.Deep(prim));
            Solid("dageng_ring", gold);
            foreach (string key in SwordTheme.AllKeys)
            {
                if (key == theme.Key || formation == ArrayFormation.FiveElements) Sword(key, 0.0);
            }
            if (formation == ArrayFormation.MyriadSwords) Heaven(theme);
            if (formation == ArrayFormation.FiveElements)
            {
                foreach (SwordTheme th in SwordTheme.CreateAll().Values)
                {
                    Tinted("core", th.RunePrimary, th.RunePrimary);
                    Tinted("streak", th.RunePrimary, SwordArrayEffect.White);
                    Tinted("spark", th.RunePrimary, SwordArrayEffect.White);
                }
            }
        }

        public BitmapSource GroundDisc(ArrayFormation formation, bool outer, SwordTheme theme)
        {
            string name = SwordArrayEffect.IsDaGeng(formation) ? "dageng" : (formation == ArrayFormation.FiveElements ? "five" : "bagua");
            if (!outer) return Tinted(name + "_inner", theme.RunePrimary, SwordArrayEffect.White);
            return GoldDisc(name + "_outer", formation, theme);
        }

        /// <summary>The small disc in front of the hilts.</summary>
        public BitmapSource Seal(ArrayFormation formation, SwordTheme theme)
        {
            return GoldDisc(formation == ArrayFormation.BaguaTiangang ? "taiji" : SwordArrayEffect.IsDaGeng(formation) ? "dageng_wheel" : "dageng_inner", formation, theme);
        }

        private BitmapSource GoldDisc(string name, ArrayFormation formation, SwordTheme theme)
        {
            Color gold = SwordArrayEffect.GoldFor(formation, theme);
            return Tinted(name, gold, SwordTrailEngine.LerpColor(gold, SwordArrayEffect.White, 0.7));
        }

        /// <summary>One row of views of a sword, rolled about its axis in steps of 180 / RollFrames degrees. Null if missing.
        /// height is the size on screen. The smallest copy that is still large enough is used, because WPF has no mipmaps.</summary>
        public BitmapSource Sword(string key, double height)
        {
            BitmapSource[] levels = Cached(_swords, key, delegate
            {
                BitmapSource[] images = new BitmapSource[SwordLevels.Length];
                BitmapSource sheet = Load(Path.Combine("cursors", key, "array_swords.png"));
                for (int i = 0, y = 0; sheet != null && i < images.Length; i++)
                {
                    int h = SwordLevels[i], w = sheet.PixelWidth / RollFrames * h / SwordLevels[0] * RollFrames;
                    byte[] px = new byte[w * h * 4];
                    sheet.CopyPixels(new Int32Rect(0, y, w, h), px, w * 4, 0);
                    images[i] = BitmapSource.Create(w, h, 96, 96, sheet.Format, null, px, w * 4);
                    images[i].Freeze();
                    y += h;
                }
                return images;
            });
            if (levels == null) return null;
            int level = 0;
            while (level + 1 < levels.Length && SwordLevels[level + 1] >= height * 0.85) level++;
            return levels[level];
        }

        // The merge rolls only 0.19 radians. Just the first two views are visible.
        public BitmapSource[] Giant(string key) { return Cut("giant_" + key, delegate { return Load(Path.Combine("effects", "giant_" + key + ".png")); }, GiantFrames, 1, 2); }

        public BitmapSource Picture(string id)
        {
            return Cached(_tinted, id, delegate
            {
                BitmapSource image = Load(EffectPath(id));
#if !MAC
                // Convert opaque backgrounds before the first 3D upload.
                if (image != null && (id == "valley" || id == "heaven.jpg"))
                {
                    int w = image.PixelWidth, h = image.PixelHeight;
                    byte[] px = new byte[w * h * 4];
                    new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0).CopyPixels(px, w * 4, 0);
                    image = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
                    image.Freeze();
                }
#endif
                return image;
            });
        }

        // Positions in lengths of the finished sword. Each slot names the centre of one whole flying sword.
        public struct GiantSlot
        {
            public double FromTip, Side, Angle, Length;
            public GiantSlot(double d, double side, double angle, double length)
            {
                FromTip = d; Side = side; Angle = angle; Length = length;
            }
        }

        public GiantSlot[] GiantSlots(string key)
        {
            return Cached(_slots, key, delegate
            {
                GiantSlot[] slots = new GiantSlot[SwordArrayEffect.WheelCount];
                int n = 0;
                // The angled view of the bamboo sword puts its guard slightly nearer the tip.
                bool bamboo = key == "qingming";
                double guard = bamboo ? 0.733 : 0.765;
                for (int col = -4; col <= 4; col++)
                {
                    double edge = Math.Abs(col) / 4.0;
                    double step = (guard - 0.025 - 0.128 * Math.Pow(edge, 1.45)) / 6.0;
                    for (int row = 0; row < 6; row++)
                        slots[n++] = new GiantSlot(guard - 0.025 - (row + 0.5) * step, col * (bamboo ? 0.0095 : 0.014), 0, step * 0.995);
                }
                // Six swords face outwards on either side of the guard. Two rows of three form the grip.
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int i = 0; i < 6; i++)
                    {
                        double f = (i - 2.5) / 2.5;
                        double len = bamboo ? 0.101 - 0.032 * f * f : 0.16 - 0.024 * f * f;
                        double angle = Math.PI / 2 + (bamboo ? 0.14 * f : 0.57 * f - 0.31);
                        slots[n++] = new GiantSlot(guard + 0.024 * f - 0.5 * len * Math.Cos(angle),
                            sign * (0.002 + 0.5 * len * Math.Sin(angle)), sign * angle, len);
                    }
                double half = (1.0 - guard - 0.024) * 0.5;
                for (int col = -1; col <= 1; col++)
                    for (int row = 0; row < 2; row++)
                        slots[n++] = new GiantSlot(1 - (row + 0.5) * half, col * 0.012, 0, half * 0.99);

                // Keep neighbours on the wheel together as they peel off into their ranks.
                Array.Sort(slots, delegate(GiantSlot a, GiantSlot b) {
                    return Math.Atan2(a.Side, 0.5 - a.FromTip).CompareTo(Math.Atan2(b.Side, 0.5 - b.FromTip));
                });
                return slots;
            });
        }

        /// <summary>Shaded solid in one colour: gray runs from black over the colour to white. Null if missing.</summary>
        public BitmapSource Solid(string name, Color color)
        {
            string id = "solid" + name + color;
            return Cached(_tinted, id, delegate
            {
                BitmapSource result = null;
                BitmapSource src = Load(Path.Combine("effects", name + ".png"));
                if (src != null)
                {
                    src = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
                    int w = src.PixelWidth, h = src.PixelHeight;
                    byte[] px = new byte[w * h * 4];
                    src.CopyPixels(px, w * 4, 0);
                    Color[] ramp = new Color[256];
                    for (int i = 0; i < ramp.Length; i++)
                    {
                        double v = i / 127.5;
                        ramp[i] = v < 1.0 ? SwordTrailEngine.LerpColor(Colors.Black, color, v) : SwordTrailEngine.LerpColor(color, SwordArrayEffect.White, v - 1.0);
                    }
                    for (int i = 0; i < px.Length; i += 4)
                    {
                        Color c = ramp[px[i]];
                        px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R;
                    }
                    result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
                    result.Freeze();
                }
                return result;
            });
        }

        public BitmapSource[] Petals() { return Cut("petals", delegate { return Load(Path.Combine("effects", "petals.png")); }, PetalFrames, 1); }

        public BitmapSource[] Bolts(Color glow) { return Cut("bolts" + glow, delegate { return ColorMask("bolts", glow, SwordArrayEffect.White, false); }, 1, BoltRows); }

        /// <summary>Grayscale mask coloured from glow (dim) to core (bright). Null if missing.
        /// Alpha is lower than the colour, so overlapping lights add up instead of covering each other.</summary>
        public BitmapSource Tinted(string name, Color glow, Color core)
        {
            string id = name + glow + core;
            return Cached(_tinted, id, delegate { return ColorMask(name, glow, core, false); });
        }

        // Keep the final light layer. The monochrome mask is only needed during warm-up.
        private BitmapSource ColorMask(string name, Color glow, Color core, bool half)
        {
            BitmapSource src = Load(EffectPath(name), true);
            if (src == null) return null;
            uint[] ramp = new uint[256];
            for (int i = 0; i < 256; i++)
            {
                double a = i / 255.0;
                Color c = SwordTrailEngine.LerpColor(glow, core, a * a);
                ramp[i] = ((uint)(i * 0.55) << 24) | ((uint)(c.R * a) << 16) | ((uint)(c.G * a) << 8) | (uint)(c.B * a);
            }
            FormatConvertedBitmap gray = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);
            int w = gray.PixelWidth, h = gray.PixelHeight;
            byte[] v = new byte[w * h];
            gray.CopyPixels(v, w, 0);
            if (half)
            {
                int p = 0;
                for (int y = 0; y < h - 1; y += 2)
                    for (int x = y * w; x < (y + 1) * w - 1; x += 2)
                        v[p++] = (byte)((v[x] + v[x + 1] + v[x + w] + v[x + w + 1] + 2) >> 2);
                w /= 2; h /= 2;
            }
            uint[] px = new uint[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = ramp[v[i]];
            BitmapSource result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            result.Freeze();
            return result;
        }

        private BitmapSource[] Cut(string id, Func<BitmapSource> load, int cols, int rows, int count = 0)
        {
            return Cached(_tiles, id, delegate
            {
                BitmapSource[] tiles = null;
                BitmapSource src = load();
                if (src != null)
                {
                    int w = src.PixelWidth / cols, h = src.PixelHeight / rows;
                    byte[] px = new byte[w * h * 4];
                    tiles = new BitmapSource[count == 0 ? cols * rows : count];
                    for (int i = 0; i < tiles.Length; i++)
                    {
                        src.CopyPixels(new Int32Rect(i % cols * w, i / cols * h, w, h), px, w * 4, 0);
                        tiles[i] = BitmapSource.Create(w, h, 96, 96, src.Format, null, px, w * 4);
                        tiles[i].Freeze();
                    }
                }
                return tiles;
            });
        }

        private static string EffectPath(string id)
        {
            return Path.Combine("effects", id.EndsWith(".jpg", StringComparison.Ordinal) ? id : id + ".png");
        }

        private BitmapSource Load(string relPath, bool mask = false)
        {
            string path = Path.Combine(_baseDir, relPath);
            if (!File.Exists(path)) return null;
            try
            {
                BitmapImage bi = new BitmapImage();
                bi.BeginInit();
#if MAC
                bi.Mask = mask;
#endif
                bi.UriSource = new Uri(path, UriKind.Absolute);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }
    }

    /// <summary>
    /// Textured strips for the sword array: swords and their light trails.
    /// A strip can get wider along its length, so swords flying at the viewer show real perspective.
    /// Coordinates are window DIPs with Y pointing down. Later strips cover earlier ones.
    /// </summary>
    public class StripMesh
    {
        private const int OpacityLevels = 48;
        private static readonly ConditionalWeakTable<BitmapSource, Material[]> _materials = new ConditionalWeakTable<BitmapSource, Material[]>();

        public readonly Viewport3DVisual Visual = new Viewport3DVisual();
        private readonly Model3DGroup _batches = new Model3DGroup();
        private Material _material;
#if MAC
        // Snapshot copies the vertices into Skia before the next frame reuses the lists.
        private readonly List<MeshGeometry3D> _buffers = new List<MeshGeometry3D>();
        private List<Point3D> _pos;
        private List<Point> _uv;
        private List<Vector3D> _light;
        private List<int> _idx;
#else
        // Plain lists, turned into WPF collections once per batch. Adding to those one by one is several times slower.
        private readonly List<Point3D> _pos = new List<Point3D>(4096);
        private readonly List<Point> _uv = new List<Point>(4096);
        private readonly List<Vector3D> _light = new List<Vector3D>(4096);
        private readonly List<int> _idx = new List<int>(16384);
#endif
        private int _rows;
        private bool _isEmpty = true;

        public StripMesh()
        {
            Model3DGroup g = new Model3DGroup();
            // The z part of a vertex normal is the brightness of that vertex. Two lights, because back faces flip their normals.
            g.Children.Add(new DirectionalLight(Colors.White, new Vector3D(0, 0, -1)));
            g.Children.Add(new DirectionalLight(Colors.White, new Vector3D(0, 0, 1)));
            g.Children.Add(_batches);
            ModelVisual3D mv = new ModelVisual3D();
            mv.Content = g;
            Visual.Children.Add(mv);
            // Set a camera before the first layout. WPF throws a TypeInitializationException if it has to create the default one mid-render.
            SetView(1.0, 1.0);
        }

        private void SetView(double w, double h)
        {
            OrthographicCamera cam = new OrthographicCamera(new Point3D(w * 0.5, -h * 0.5, 50.0), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), w);
            cam.NearPlaneDistance = 1.0;
            cam.FarPlaneDistance = 100.0;
            cam.Freeze();
            Visual.Camera = cam;
            Visual.Viewport = new Rect(0, 0, w, h);
        }

        public void Begin(double width, double height)
        {
            if (Visual.Viewport.Width != width || Visual.Viewport.Height != height) SetView(width, height);
            _batches.Children.Clear();
            _rows = 0;
            _isEmpty = false;
            Roll = 0;
        }

        internal double Roll;
        internal Point Pivot;
        public double Gain = 1;

        /// <summary>All strips added until EndBatch share one bitmap and one opacity.</summary>
        public void BeginBatch(BitmapSource bmp, double opacity)
        {
            opacity *= Gain;
            int level = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, opacity)) * OpacityLevels);
            _material = null;
            if (bmp == null || level == 0) return;
            var levels = _materials.GetValue(bmp, delegate { return new Material[OpacityLevels + 1]; });
            _material = levels[level];
            if (_material == null)
            {
                ImageBrush brush = new ImageBrush(bmp);
                brush.ViewportUnits = BrushMappingMode.Absolute; // default units would rescale UVs to the mesh bounds
                brush.Opacity = level / (double)OpacityLevels;
                brush.Freeze();
                _material = new DiffuseMaterial(brush);
                _material.Freeze();
                levels[level] = _material;
            }
#if MAC
            int b = _batches.Children.Count;
            if (b == _buffers.Count)
            {
                MeshGeometry3D buffer = new MeshGeometry3D();
                buffer.Positions = new Point3DCollection(16);
                buffer.TextureCoordinates = new PointCollection(16);
                buffer.Normals = new Vector3DCollection(Array.Empty<Vector3D>());
                buffer.TriangleIndices = new Int32Collection(24);
                _buffers.Add(buffer);
            }
            MeshGeometry3D geometry = _buffers[b];
            _pos = geometry.Positions;
            _uv = geometry.TextureCoordinates;
            _light = geometry.Normals;
            _idx = geometry.TriangleIndices;
#endif
            _pos.Clear(); _uv.Clear(); _light.Clear(); _idx.Clear();
        }

        /// <summary>One cross-section of a strip: centre, half-width vector, and the texture coordinates of both ends.
        /// light 1 shows the texture unchanged, 0 is black.</summary>
#if MAC
        // A tier change in a long mesh loop can stall the render thread.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        public void AddRow(bool first, double x, double y, double hx, double hy, Point uvA, Point uvB, double light = 1.0)
        {
            if (_material == null) return;
            int b = _pos.Count;
            // Later rows sit slightly closer to the camera, so the depth test keeps draw order.
            double z = Math.Min(45.0, _rows++ * 0.004);
            // The middle vertex keeps the centre line straight. Two triangles per tapered row would bend it.
            _pos.Add(new Point3D(x - hx, -(y - hy), z));
            _pos.Add(new Point3D(x, -y, z));
            _pos.Add(new Point3D(x + hx, -(y + hy), z));
            _uv.Add(uvA);
            _uv.Add(new Point((uvA.X + uvB.X) * 0.5, (uvA.Y + uvB.Y) * 0.5));
            _uv.Add(uvB);
            Vector3D n = LightNormal(light);
            _light.Add(n); _light.Add(n); _light.Add(n);
            if (first) return;
            _idx.Add(b - 3); _idx.Add(b); _idx.Add(b - 2);
            _idx.Add(b - 2); _idx.Add(b); _idx.Add(b + 1);
            _idx.Add(b - 2); _idx.Add(b + 1); _idx.Add(b - 1);
            _idx.Add(b - 1); _idx.Add(b + 1); _idx.Add(b + 2);
        }

        private static Vector3D LightNormal(double light)
        {
            light = Math.Max(0.0, Math.Min(1.0, light));
#if MAC
            // Skia takes the brightness directly from Z.
            return new Vector3D(0, 0, light);
#else
            return new Vector3D(Math.Sqrt(1.0 - light * light), 0.0, light);
#endif
        }

        /// <summary>A whole texture on a grid of (n + 1) x (n + 1) window points, row by row.</summary>
        public void AddGrid(Point[] points, int n)
        {
            if (_material == null) return;
            int b = _pos.Count;
            double z = Math.Min(45.0, _rows++ * 0.004);
            for (int i = 0; i < points.Length; i++)
            {
                _pos.Add(new Point3D(points[i].X, -points[i].Y, z));
                _uv.Add(new Point(i % (n + 1) / (double)n, i / (n + 1) / (double)n));
                _light.Add(new Vector3D(0, 0, 1));
            }
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int k = b + y * (n + 1) + x;
                    _idx.Add(k); _idx.Add(k + n + 1); _idx.Add(k + 1);
                    _idx.Add(k + 1); _idx.Add(k + n + 1); _idx.Add(k + n + 2);
                }
            }
        }

        // Short arc segments only need their two edges. Keep the extra vertices for wide swords.
        public void Pair(bool first, Point p, Point q, Point u, Point v, double a, double b)
        {
            if (_material == null) return;
            int j = _pos.Count;
            double z = Math.Min(45.0, _rows++ * 0.004);
            _pos.Add(new Point3D(p.X, -p.Y, z)); _pos.Add(new Point3D(q.X, -q.Y, z));
            _uv.Add(u); _uv.Add(v);
            _light.Add(LightNormal(a)); _light.Add(LightNormal(b));
            if (first) return;
            _idx.Add(j - 2); _idx.Add(j); _idx.Add(j - 1);
            _idx.Add(j - 1); _idx.Add(j); _idx.Add(j + 1);
        }

        // Subdivide across very wide surfaces. Affine UV interpolation bends longitudinal grooves.
        public void AddWideRow(bool first, Point centre, Point side, double v, int columns, double light)
        {
            if (_material == null) return;
            int b = _pos.Count;
            double z = Math.Min(45.0, _rows++ * 0.004);
            Vector3D n = LightNormal(light);
            for (int i = 0; i <= columns; i++)
            {
                double u = i / (double)columns, s = u * 2 - 1;
                _pos.Add(new Point3D(centre.X + side.X * s, -(centre.Y + side.Y * s), z));
                _uv.Add(new Point(0.0005 + u * 0.999, v));
                _light.Add(n);
                if (first || i == 0) continue;
                int j = b + i, k = j - columns - 1;
                _idx.Add(k - 1); _idx.Add(j - 1); _idx.Add(k);
                _idx.Add(k); _idx.Add(j - 1); _idx.Add(j);
            }
        }

        // A convex cutout needs shared vertices along the cut to avoid hairline gaps.
        public void AddPolygon(Point[] points, Point[] uv, int count, double light)
        {
            if (_material == null || count < 3) return;
            int b = _pos.Count;
            double z = Math.Min(45.0, _rows++ * 0.004);
            Vector3D n = LightNormal(light);
            for (int i = 0; i < count; i++)
            {
                _pos.Add(new Point3D(points[i].X, -points[i].Y, z));
                _uv.Add(uv[i]);
                _light.Add(n);
                if (i < 2) continue;
                _idx.Add(b); _idx.Add(b + i - 1); _idx.Add(b + i);
            }
        }

        // During the slash, split triangles before moving either piece of sky.
        internal Point CutNormal, CutOrigin, CutX, CutY, CutOffset;
        private readonly int[] _piece = new int[4];
        private readonly List<int> _cutIndices = new List<int>(4096);

        private double Distance(int index)
        {
            Point3D p = _pos[index];
            return (p.X - CutOrigin.X) * CutNormal.X - (p.Y + CutOrigin.Y) * CutNormal.Y;
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void Split()
        {
            _cutIndices.Clear();
            for (int i = 0; i < _idx.Count; i += 3)
            {
                int count = 0, prev = _idx[i + 2];
                double a = Distance(prev);
                for (int j = 0; j < 3; j++)
                {
                    int next = _idx[i + j];
                    double b = Distance(next);
                    if ((a < 0) != (b < 0))
                    {
                        double t = a / (a - b);
                        Point3D p = _pos[prev], q = _pos[next];
                        Point u = _uv[prev], v = _uv[next];
                        _piece[count++] = _pos.Count;
                        _pos.Add(new Point3D(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t, p.Z + (q.Z - p.Z) * t));
                        _uv.Add(new Point(u.X + (v.X - u.X) * t, u.Y + (v.Y - u.Y) * t));
                        _light.Add(LightNormal(_light[prev].Z * (1 - t) + _light[next].Z * t));
                    }
                    if (b >= 0) _piece[count++] = next;
                    prev = next;
                    a = b;
                }
                for (int k = 2; k < count; k++)
                {
                    _cutIndices.Add(_piece[0]);
                    _cutIndices.Add(_piece[k - 1]);
                    _cutIndices.Add(_piece[k]);
                }
            }
            _idx.Clear();
            _idx.AddRange(_cutIndices);
            for (int i = 0; i < _pos.Count; i++)
            {
                Point3D p = _pos[i];
                double x = p.X - CutOrigin.X, y = -p.Y - CutOrigin.Y;
                _pos[i] = new Point3D(CutOrigin.X + CutOffset.X + x * CutX.X + y * CutY.X,
                    -CutOrigin.Y - CutOffset.Y - x * CutX.Y - y * CutY.Y, p.Z);
            }
        }

        // Near-zero screen heights can stall software texture sampling for seconds.
#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void DropSlivers()
        {
            int kept = 0;
            for (int i = 0; i < _idx.Count; i += 3)
            {
                int ia = _idx[i], ib = _idx[i + 1], ic = _idx[i + 2];
                Point3D a = _pos[ia], b = _pos[ib], c = _pos[ic];
                double ux = b.X - a.X, uy = b.Y - a.Y, vx = c.X - a.X, vy = c.Y - a.Y;
                double area = ux * vy - uy * vx;
                double wx = vx - ux, wy = vy - uy;
                double longest = Math.Max(ux * ux + uy * uy, Math.Max(vx * vx + vy * vy, wx * wx + wy * wy));
                // Twice the area divided by the longest edge gives the shortest altitude.
                if (area == 0 || area * area < 1e-12 * longest) continue;
                if (kept != i)
                {
                    _idx[kept] = ia;
                    _idx[kept + 1] = ib;
                    _idx[kept + 2] = ic;
                }
                kept += 3;
            }
            if (kept < _idx.Count) _idx.RemoveRange(kept, _idx.Count - kept);
        }

        public void EndBatch()
        {
            if (_material == null || _idx.Count == 0) return;
            if (Roll != 0)
            {
                double c = Math.Cos(Roll), s = Math.Sin(Roll);
                for (int i = 0; i < _pos.Count; i++)
                {
                    Point3D p = _pos[i];
                    double x = p.X - Pivot.X, y = -p.Y - Pivot.Y;
                    _pos[i] = new Point3D(Pivot.X + c * x - s * y, -Pivot.Y - s * x - c * y, p.Z);
                }
            }
            if (CutNormal.X != 0 || CutNormal.Y != 0) Split();
            DropSlivers();
            if (_idx.Count == 0) return;
#if MAC
            MeshGeometry3D mesh = _buffers[_batches.Children.Count];
#else
            MeshGeometry3D mesh = new MeshGeometry3D();
            mesh.Positions = new Point3DCollection(_pos);
            mesh.TextureCoordinates = new PointCollection(_uv);
            mesh.Normals = new Vector3DCollection(_light);
            mesh.TriangleIndices = new Int32Collection(_idx);
            mesh.Freeze();
#endif
            GeometryModel3D m = new GeometryModel3D(mesh, _material);
            m.BackMaterial = _material; // the winding depends on where a sword points
            m.Freeze();
            _batches.Children.Add(m);
        }

        // Keep the upload triangle between sample points in the first pixel.
        private static readonly Point[] _upload = { new Point(0.02, 0.02), new Point(0.04, 0.02), new Point(0.02, 0.04) };
        private static readonly Point[] _uploadUV = { new Point(0, 0), new Point(1, 0), new Point(0, 1) };

        internal void Preload(BitmapSource image)
        {
            BeginBatch(image, 1);
            AddPolygon(_upload, _uploadUV, 3, 1);
            EndBatch();
        }

        public void Clear()
        {
            if (_isEmpty) return;
            _batches.Children.Clear();
            _isEmpty = true;
        }
    }

    /// <summary>
    /// Sword arrays seen from the front, as if they opened towards the viewer:
    ///   1. BaguaTiangang (八卦天罡剑阵): 8 gate swords, 12 circling swords, 8 swords around the taiji, 32 far swords.
    ///   2. FiveElements (五行圣剑大阵): one trio per element on a pentagram, 10 circling swords, 25 far swords.
    ///   3. HeavenCrown (大庚剑阵): 72 swords stream in and close into a wheel, loose swords around it.
    ///   4. MyriadSwords (万剑归宗): three wheels, a giant sword and the parting sky.
    /// World axes: x right, y down, z towards the viewer. Units are DIPs before FitScale.
    /// </summary>
    public partial class SwordArrayEffect
    {
        private class SwordDef
        {
            public SwordTheme Theme;
            public int Layer;             // 0 = far swords behind the discs, then back to front
            public double Angle, Radius, Z, Elevation, Len, Spin, Birth, LaunchDelay;
            public bool Circling;         // points along the circle instead of outwards
            public bool Streams;          // flies in with a stream of swords and through the centre
            public bool Wheel;            // part of the closed 72-sword wheel
            public double StreamAngle, StreamShift; // where the stream comes from, and this sword's place across it
            // 万剑归宗 only.
            public bool Outer;            // part of the second or third wheel
            public double BreakAt, Travel, Arch; // leaves the wheel for the vortex
            public bool Cached;           // Home holds the pose at BreakAt
            public Pose Home;
            public double HomeLen;
        }

        private struct Pose
        {
            public double Hx, Hy, Hz;     // pommel
            public double Ax, Ay, Az;     // unit vector, pommel to tip
            public double Bx, By, Bz;     // unit vector along the guard
        }

        private struct Drawn
        {
            public SwordDef Def;
            public Pose P;                // in view space
            public double Depth, TipX, TipY, HiltX, HiltY, Scale, Len;
            public int Order;             // 万剑归宗 only: draw group
        }

        private class Mote { public double Angle, Speed, Phase, Slope, Size; public bool Gold; }

        /// <summary>A streak of sword light. Out = false flies in with a stream, true flies out from the wheel.</summary>
        private class Dart { public bool Out, Gold; public double Angle, Birth, Life, Radius, Ox, Oy, Oz, Size; }

        private class Petal { public double X, Y, Z, Vx, Vy, Size, Angle, Spin, FlipPhase, FlipSpeed; }

        public bool IsActive;
        public double StartTime;
        public double CenterX; // physical screen px
        public double CenterY; // physical screen px
        public double PointerX, PointerY; // same coordinates as the trigger, before centring
        public double FitScale = 1.0;
        public double Duration = 5.5;
        public ArrayFormation Formation;
        public SwordTheme Theme;

        public static readonly Color White = Color.FromRgb(252, 255, 250);

        private const double CameraDistance = 1050.0;
        private const double NearLimit = CameraDistance * 0.86; // geometry closer to the camera is cut off
        private const double WindUp = 0.75;

        // 72-sword wheel: the grips form a closed ring around an opening of WheelRadius.
        public const int WheelCount = 72;
        private const double WheelRadius = 200.0, WheelZ = -60.0, WheelElevation = 13.0, WheelSwordLen = 490.0;
        private const double WindUpPull = 0.10; // how far the wheel contracts before the launch
        private const double GuardAt = 0.235; // guard position from the pommel, in sword lengths
        private const double InnerDiscRadius = 330.0; // Bagua and five elements

        private readonly List<SwordDef> _defs = new List<SwordDef>(128);
        private readonly List<Drawn> _drawn = new List<Drawn>(128);
        private readonly List<Mote> _motes = new List<Mote>(96);
        private readonly List<Dart> _darts = new List<Dart>(512);
        private readonly List<Petal> _petals = new List<Petal>(48);
        private readonly Random _rng = new Random();
        private double _lock, _launch;

        // View of the current frame
        private double _cx, _cy, _sc, _base, _pan, _st, _ct, _sy, _cyaw, _pixelScale = 1.0;

        /// <summary>Theme colour of polished stone and metal: darker and less neon than the glow.</summary>
        public static Color Deep(Color c)
        {
            double gray = 0.7 * Math.Min(c.R, Math.Min(c.G, c.B));
            return Color.FromRgb((byte)((c.R - gray) * 0.66), (byte)((c.G - gray) * 0.66), (byte)((c.B - gray) * 0.66));
        }

        /// <summary>Light around flying swords. The pure theme colour looks like neon there.</summary>
        public static Color Pale(Color c) { return SwordTrailEngine.LerpColor(c, White, 0.45); }

        /// <summary>Clouds in a colour opposite to the swords, so the swords stand out.</summary>
        public static BitmapSource Clouds(ArrayAssets assets, SwordTheme theme)
        {
            bool warm = theme.RunePrimary.R > theme.RunePrimary.B;
            return warm ? assets.Tinted("clouds", Color.FromRgb(78, 98, 138), Color.FromRgb(205, 222, 250))
                        : assets.Tinted("clouds", Color.FromRgb(150, 102, 76), Color.FromRgb(255, 214, 174));
        }

        public static Color GoldFor(ArrayFormation formation, SwordTheme theme)
        {
            return IsDaGeng(formation) ? Color.FromRgb(255, 196, 64) : theme.RuneSecondary;
        }

        public void Trigger(double cx, double cy, double now, ArrayFormation formation, SwordTheme theme, Dictionary<string, SwordTheme> allThemes, List<MonitorInfoData> monitors)
        {
            _history.Clear();
            PointerX = cx; PointerY = cy;
            if (formation == ArrayFormation.MyriadSwords) _pointerSize = SwordTrailEngine.DetectRenderedCursorPx();
            MonitorInfoData targetMon = null;
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfoData m = monitors[i];
                if (cx >= m.Left && cx <= m.Right && cy >= m.Top && cy <= m.Bottom)
                {
                    targetMon = m;
                    break;
                }
            }
            if (targetMon == null && monitors.Count > 0) targetMon = monitors[0];
            FitScale = 1.0;
            if (targetMon != null)
            {
                double monHdip = targetMon.Height * (96.0 / targetMon.DpiY);
                double monWdip = targetMon.Width * (96.0 / targetMon.DpiX);
                // The nearest sword tips reach past the screen edge on purpose.
                FitScale = Clamp(Math.Min(monHdip / 1080.0, monWdip / 1500.0), 0.5, 2.0);

                double marginX = targetMon.Width * 0.38, marginY = targetMon.Height * 0.44;
                cx = Clamp(cx, targetMon.Left + marginX, targetMon.Right - marginX);
                cy = Clamp(cy, targetMon.Top + marginY, targetMon.Bottom - marginY);
            }

            IsActive = true;
            StartTime = now;
            CenterX = cx;
            CenterY = cy;
            Formation = formation;
            Theme = theme;
            bool lotus = IsDaGeng(formation);
            Duration = lotus ? 7.15 : 5.3;
            _lock = lotus ? 2.35 : 1.45;
            _launch = lotus ? 5.95 : 3.95;

            _defs.Clear();
            if (lotus)
            {
                List<SwordDef> wheel = AddRing(theme, 2, WheelCount, 0.0, WheelRadius, WheelZ, WheelElevation, WheelSwordLen, 0.17);
                for (int i = 0; i < wheel.Count; i++) { wheel[i].Wheel = true; JoinStream(wheel[i], i / 12, 6, 0.05 + 0.088 * (i % 12) + 0.03 * (i / 12), 0.40 * (i / 36.0 % 1.0) + 0.16 * _rng.NextDouble()); }
                // Loose swords hang around the wheel: small ones behind it, large ones in front.
                List<SwordDef> loose = AddRing(theme, 1, 34, 0.5, 700, -260, 4, 430, 0.07);
                loose.AddRange(AddRing(theme, 3, 18, 0.3, 860, 130, 8, 500, 0.05));
                for (int i = 0; i < loose.Count; i++)
                {
                    SwordDef d = loose[i];
                    d.Radius += _rng.NextDouble() * 330.0;
                    d.Z += (_rng.NextDouble() - 0.5) * 220.0;
                    d.Angle += (_rng.NextDouble() - 0.5) * 0.18;
                    d.Len *= 0.8 + 0.4 * _rng.NextDouble();
                    JoinStream(d, i % 6, 6, 0.80 + 0.75 * _rng.NextDouble(), 0.25 * _rng.NextDouble());
                }
            }
            else if (formation == ArrayFormation.BaguaTiangang)
            {
                AddRing(theme, 1, 12, 0.0, 452, -60, 6, 330, -0.42).ForEach(delegate(SwordDef d) { d.Circling = true; });
                AddRing(theme, 2, 8, 0.0, 215, 0, 27, 455, 0.16);
                AddRing(theme, 3, 8, 0.5, 112, 40, 36, 330, 0.16);
                AddRing(theme, 0, 32, 0.5, 450, -420, 0, 900, 0.08);
            }
            else
            {
                for (int e = 0; e < 5; e++)
                {
                    SwordTheme th = allThemes[SwordTheme.AllKeys[e]];
                    double a = e / 5.0 - 0.25;
                    AddRing(th, 2, 1, a - 0.036, 285, 0, 13, 390, 0.16);
                    AddRing(th, 2, 1, a + 0.036, 285, 0, 13, 390, 0.16);
                    AddRing(th, 3, 1, a, 290, 20, 25, 480, 0.16);
                    AddRing(th, 1, 1, a + 0.05, 470, -60, 6, 310, -0.42)[0].Circling = true;
                    AddRing(th, 1, 1, a + 0.15, 470, -60, 6, 310, -0.42)[0].Circling = true;
                    for (int j = 0; j < 5; j++) AddRing(th, 0, 1, a + (j - 2) / 25.0, 450, -420, 0, 900, 0.08);
                }
            }

            _motes.Clear();
            for (int i = 0; i < 84; i++)
            {
                Mote m = new Mote();
                m.Angle = _rng.NextDouble() * Math.PI * 2.0;
                m.Speed = 0.45 + _rng.NextDouble() * 0.75;
                m.Phase = _rng.NextDouble();
                m.Slope = -0.1 + _rng.NextDouble() * 0.9;
                m.Size = 0.5 + _rng.NextDouble();
                m.Gold = _rng.NextDouble() < 0.55;
                _motes.Add(m);
            }

            _darts.Clear();
            for (int i = 0; lotus && i < 620; i++)
            {
                Dart d = new Dart();
                d.Out = i >= 340;
                d.Gold = _rng.NextDouble() < 0.35;
                d.Angle = d.Out ? _rng.NextDouble() * 2.0 * Math.PI : StreamAngle(i % 6, 6) + (_rng.NextDouble() - 0.5) * 0.16;
                d.Birth = d.Out ? _launch + 0.70 * _rng.NextDouble() : 1.75 * _rng.NextDouble() - 0.15;
                d.Life = (d.Out ? 0.50 : 0.75) + 0.35 * _rng.NextDouble();
                d.Radius = 200.0 + 420.0 * _rng.NextDouble();
                // The streams are tubes: dense in the middle, loose outside.
                double a = _rng.NextDouble() * 2.0 * Math.PI, r = 150.0 * _rng.NextDouble();
                d.Ox = Math.Cos(a) * r; d.Oy = Math.Sin(a) * r; d.Oz = (_rng.NextDouble() - 0.5) * 220.0;
                d.Size = (d.Out ? 1.5 : 1.0) * (0.6 + 0.8 * _rng.NextDouble());
                _darts.Add(d);
            }

            _petals.Clear();
            for (int i = 0; lotus && i < 10; i++)
            {
                Petal p = new Petal();
                double a = _rng.NextDouble() * Math.PI * 2.0, r = 200.0 + _rng.NextDouble() * 760.0;
                p.X = Math.Cos(a) * r;
                p.Y = Math.Sin(a) * r * 0.7;
                p.Z = -350.0 + _rng.NextDouble() * 650.0;
                p.Vx = -45.0 + _rng.NextDouble() * 60.0;
                p.Vy = 22.0 + _rng.NextDouble() * 50.0;
                p.Size = 20.0 + _rng.NextDouble() * 18.0;
                p.Angle = _rng.NextDouble() * 360.0;
                p.Spin = (_rng.NextDouble() - 0.5) * 120.0;
                p.FlipPhase = _rng.NextDouble();
                p.FlipSpeed = 0.35 + _rng.NextDouble() * 0.6;
                _petals.Add(p);
            }

            if (formation == ArrayFormation.MyriadSwords) SetupMyriad(targetMon, allThemes);
        }

        /// <summary>offset is a fraction of a turn for single swords, and of a step for full rings.</summary>
        private List<SwordDef> AddRing(SwordTheme theme, int layer, int count, double offset, double radius, double z, double elevation, double len, double spin)
        {
            List<SwordDef> ring = new List<SwordDef>(count);
            for (int k = 0; k < count; k++)
            {
                SwordDef d = new SwordDef();
                d.Theme = theme; d.Layer = layer; d.Radius = radius; d.Z = z; d.Len = len; d.Spin = spin;
                d.Elevation = elevation * Math.PI / 180.0;
                d.Angle = (k + offset) * 2.0 * Math.PI / count;
                double turn = d.Angle / (2.0 * Math.PI);
                turn -= Math.Floor(turn);
                // The vortex releases three arms at once.
                d.Birth = 0.22 + 0.10 * layer + 0.40 * ((turn * 3.0) % 1.0);
                d.LaunchDelay = 0.09 * (3 - layer) + 0.10 * ((turn * 5.0) % 1.0);
                ring.Add(d);
            }
            _defs.AddRange(ring);
            return ring;
        }

        private static double StreamAngle(int stream, int streams)
        {
            return (stream + 0.35 + 0.42 * Math.Sin(stream * 2.7)) * 2.0 * Math.PI / streams;
        }

        private static void JoinStream(SwordDef d, int stream, int streams, double birth, double launchDelay)
        {
            d.Streams = true;
            d.StreamAngle = StreamAngle(stream, streams);
            d.StreamShift = ((d.Angle * 37.0) % 1.0 - 0.5) * 0.16;
            d.Birth = birth;
            d.LaunchDelay = launchDelay;
        }

        public void Update(double now)
        {
            if (!IsActive) return;
            if (now - StartTime >= Duration) IsActive = false;
        }

        public void ExpandBounds(double now, ref double minX, ref double minY, ref double maxX, ref double maxY)
        {
            if (!IsActive) return;
            if (Formation == ArrayFormation.MyriadSwords)
            {
                // The veil also reaches monitors separated from the trigger by a gap.
                if (now - StartTime > ChaseAt && now - StartTime < 23.90)
                {
                    minX = minY = double.NegativeInfinity;
                    maxX = maxY = double.PositiveInfinity;
                    return;
                }
                double pad = 0.32 * Math.Min(_monW, _monH);
                minX = Math.Min(minX, Math.Min(CenterX - _monW * 0.5, PointerX) - pad);
                maxX = Math.Max(maxX, Math.Max(CenterX + _monW * 0.5, PointerX) + pad);
                minY = Math.Min(minY, Math.Min(CenterY - _monH * 0.5, PointerY) - pad);
                maxY = Math.Max(maxY, Math.Max(CenterY + _monH * 0.5, PointerY) + pad);
                // A delayed wake can still be on the monitor the pointer just left.
                if (now - StartTime >= 24.25)
                    foreach (PointerSample sample in _history)
                    {
                        minX = Math.Min(minX, sample.Position.X - pad);
                        maxX = Math.Max(maxX, sample.Position.X + pad);
                        minY = Math.Min(minY, sample.Position.Y - pad);
                        maxY = Math.Max(maxY, sample.Position.Y + pad);
                    }
            }
            const double R = 1900.0;
            if (CenterX - R < minX) minX = CenterX - R;
            if (CenterY - R < minY) minY = CenterY - R;
            if (CenterX + R > maxX) maxX = CenterX + R;
            if (CenterY + R > maxY) maxY = CenterY + R;
        }

        public void Draw(EffectLayers layers, double originX, double originY, double scaleX, double scaleY, double width, double height, double now, ArrayAssets assets, double pixelScale = 1.0)
        {
            double age = now - StartTime;
            if (!IsActive || age < 0.0 || age >= Duration)
            {
                layers.Back.Clear(); layers.Swords.Clear(); layers.ArrayFront.Clear();
                return;
            }
            assets.Playing(Formation, Theme, age <= ChaseAt);
            _pixelScale = pixelScale > 1.0 ? pixelScale : 1.0;
            if (Formation == ArrayFormation.MyriadSwords)
            {
                DrawMyriad(layers, originX, originY, scaleX, scaleY, width, height, age, assets);
                return;
            }

            double windUp = Clamp((age - (_launch - WindUp)) / WindUp, 0.0, 1.0);
            double sinceLaunch = age - _launch;
            double open = EaseOut(age / 0.9);
            bool heaven = Formation == ArrayFormation.HeavenCrown;
            double linger = heaven ? 0.50 : 0.12; // the wheel comes apart sword by sword, so its light stays longer
            double fade = Clamp(age / 0.25, 0.0, 1.0) * Clamp(1.0 - (sinceLaunch - linger) / 0.65, 0.0, 1.0);
            // Energy drives every glow: it peaks at ignition, at lock and at launch, and dips while the swords wind up.
            double energy = 0.75 + 0.7 * Pulse(age, 0.15, 0.5) + 0.45 * Pulse(age, _lock, 0.45) + 1.0 * Pulse(age, _launch, 0.5)
                + 0.35 * windUp * windUp * (sinceLaunch < 0.0 ? 1.0 : 0.0) + 0.06 * Math.Sin(age * 5.0);

            // Camera: swings in from a steep angle, then keeps drifting. Impacts shake it.
            double tilt = (13.0 + 10.0 * (1.0 - EaseOut(age / 1.7)) + 4.0 * Math.Sin(age * 0.9)) * Math.PI / 180.0;
            double yaw = (-10.0 * Math.Sin(age * 0.8 - 0.6)) * Math.PI / 180.0;
            double shiftX = 0.0;
            double push = 1.0 + 0.07 * Smooth((age - _lock) / 2.5) - 0.10 * Smooth(windUp) + 0.16 * EaseOut(sinceLaunch / 0.5);
            if (heaven)
            {
                // Far shot while the wheel forms, then a push-in that passes the side of the wheel and ends in front of it.
                double near = Smooth((age - 2.45) / 1.9), side = Math.Sin(Math.PI * Clamp((age - 2.15) / 2.5, 0.0, 1.0));
                side *= side;
                tilt = (9.0 + 17.0 * (1.0 - Smooth((age - 2.6) / 1.8)) + 2.5 * Math.Sin(age * 0.9)) * Math.PI / 180.0;
                yaw = (-20.0 * (1.0 - Smooth((age - 2.9) / 1.7)) - 24.0 * side + 5.0 * Math.Sin(age * 0.8)) * Math.PI / 180.0;
                push = 0.50 + 0.66 * near + 0.10 * Smooth((age - 4.0) / 1.9) + 0.22 * EaseOut(sinceLaunch / 0.9);
                shiftX = -300.0 * side;
            }
            _st = Math.Sin(tilt); _ct = Math.Cos(tilt); _sy = Math.Sin(yaw); _cyaw = Math.Cos(yaw);
            double shake = 9.0 * Pulse(age, _lock, 0.35) + (heaven ? 9.0 : 24.0) * Pulse(age, _launch, 0.55);
            _sc = scaleX * FitScale * push;
            _base = scaleX * FitScale;
            _pan = shiftX * _base;
            _cx = (CenterX - originX) * scaleX + _pan + shake * Math.Sin(age * 71.0) * scaleX;
            _cy = (CenterY - originY) * scaleY + shake * Math.Cos(age * 83.0) * scaleX;

            using (DrawingContext dc = layers.Back.Open()) DrawBackdrop(dc, assets, age, open, fade, energy, windUp);
            DrawSwords(layers.Swords, assets, age, fade, energy, windUp, width, height);
            using (DrawingContext dc = layers.ArrayFront.Open()) DrawForeground(dc, assets, age, open, fade, energy, windUp, width, height);
        }

        // ------------------------------------------------------------------------- swords

        /// <summary>World-space pose of one sword at any time. Trails sample it in the past.</summary>
        private bool GetPose(SwordDef d, double t, out Pose p)
        {
            p = new Pose();
            double born = Clamp((t - d.Birth) / (d.Streams ? 1.15 : 0.85), 0.0, 1.0);
            if (born <= 0.0) return false;
            double inv = 1.0 - born;
            double e = 1.0 - inv * inv * inv * inv;
            double w = Clamp((t - (_launch - WindUp)) / WindUp, 0.0, 1.0);
            double fly = Math.Max(0.0, t - _launch - d.LaunchDelay);
            double dir = Math.Sign(d.Spin);

            // Fast swirl on entry, slow turn while locked, fast spin before the launch.
            double ang = d.Angle + d.Spin * t - dir * 2.6 * (1.0 - e) + dir * 1.5 * w * w * w;
            double relax = 1.0 - Smooth(fly / 0.14);
            double radius = d.Radius * (e + 0.55 * Math.Sin(Math.PI * Math.Min(1.0, e * 1.02)) * inv) * (1.0 - 0.30 * w * w * relax)
                + (d.Wheel ? 0.0 : 8.0 * Math.Sin(t * 2.2 + d.Angle * 3.0) * e);
            double z = d.Z - 1700.0 * (1.0 - e) - 90.0 * w * w * relax;
            double elev = d.Elevation + (1.0 - e) * 0.9 + 0.62 * w * w * relax * (1.2 - d.Elevation) + (d.Wheel ? 0.0 : 0.035 * Math.Sin(t * 1.9 + d.Angle * 2.0));

            if (d.Streams)
            {
                // The flight path below replaces the spiral entry.
                ang = d.Angle + d.Spin * t + dir * (d.Wheel ? 0.7 : 0.2) * w * w * w;
                radius = d.Radius * (1.0 - WindUpPull * w * w * relax);
                z = d.Z;
                elev = d.Elevation;
            }

            double ca = Math.Cos(ang), sa = Math.Sin(ang), ce = Math.Cos(elev), se = Math.Sin(elev);
            double tx = -sa * dir, ty = ca * dir;
            // Entering swords follow their spiral. Circling swords keep doing so until the launch turns them outwards.
            double along = d.Streams ? 0.0 : d.Circling ? Math.Max(1.0 - e, 1.0 - Smooth(w * 1.4)) : 1.0 - e;
            p.Ax = ca * ce * (1.0 - along) + tx * along;
            p.Ay = sa * ce * (1.0 - along) + ty * along;
            p.Az = se;
            Normalize(ref p.Ax, ref p.Ay, ref p.Az);

            double back = d.Circling ? along * d.Len * 0.5 : 0.0;
            double dist = 700.0 * fly + 5200.0 * fly * fly;
            p.Hx = ca * radius + p.Ax * (dist - back);
            p.Hy = sa * radius + p.Ay * (dist - back);
            p.Hz = z + p.Az * (dist - back);

            if (d.Streams && born < 1.0)
            {
                // From beside the camera into the depth behind the centre, then out towards the slot.
                double u = 1.0 - Math.Pow(1.0 - born, 2.1), v = 1.0 - u;
                double s0 = d.StreamAngle + d.StreamShift, s1 = s0 + 1.0, fx = p.Ax, fy = p.Ay, fz = p.Az;
                // The start is fixed relative to the camera, so that no sword appears inside the picture.
                double wx = Math.Cos(s0) * 1650.0, wy = Math.Sin(s0) * 1300.0, wz = 560.0;
                Unrotate(ref wx, ref wy, ref wz);
                double[] px = { wx, Math.Cos(s1) * 700.0, ca * 40.0, ca * radius };
                double[] py = { wy, Math.Sin(s1) * 700.0, sa * 40.0, sa * radius };
                double[] pz = { wz, 40.0, z - 220.0, z };
                double b0 = v * v * v, b1 = 3.0 * v * v * u, b2 = 3.0 * v * u * u, b3 = u * u * u;
                p.Hx = b0 * px[0] + b1 * px[1] + b2 * px[2] + b3 * px[3];
                p.Hy = b0 * py[0] + b1 * py[1] + b2 * py[2] + b3 * py[3];
                p.Hz = b0 * pz[0] + b1 * pz[1] + b2 * pz[2] + b3 * pz[3];
                double t0 = v * v, t1 = 2.0 * u * v, t2 = u * u;
                p.Ax = t0 * (px[1] - px[0]) + t1 * (px[2] - px[1]) + t2 * (px[3] - px[2]);
                p.Ay = t0 * (py[1] - py[0]) + t1 * (py[2] - py[1]) + t2 * (py[3] - py[2]);
                p.Az = t0 * (pz[1] - pz[0]) + t1 * (pz[2] - pz[1]) + t2 * (pz[3] - pz[2]);
                Normalize(ref p.Ax, ref p.Ay, ref p.Az);
                double settle = Smooth((u - 0.70) / 0.30);
                p.Ax += (fx - p.Ax) * settle; p.Ay += (fy - p.Ay) * settle; p.Az += (fz - p.Az) * settle;
                Normalize(ref p.Ax, ref p.Ay, ref p.Az);
            }

            if (d.Streams && fly > 0.0)
            {
                // Out of the slot along the blade, then sideways and past the camera. The sword points where it flies.
                double a1 = 260.0 * fly + 700.0 * fly * fly, s = 620.0 * fly * fly * dir, c = 1500.0 * fly * fly, ax0 = p.Ax, ay0 = p.Ay, az0 = p.Az;
                p.Hx = ca * radius + ax0 * a1 + tx * s;
                p.Hy = sa * radius + ay0 * a1 + ty * s;
                p.Hz = z + az0 * a1 + c;
                double va = 260.0 + 1400.0 * fly, vs = 1240.0 * fly * dir, vc = 3000.0 * fly;
                p.Ax = ax0 * va + tx * vs;
                p.Ay = ay0 * va + ty * vs;
                p.Az = az0 * va + vc;
                Normalize(ref p.Ax, ref p.Ay, ref p.Az);
            }

            // Guard direction: tangent, rolled about the blade. Two half-turns run around the ring like a wave.
            double turn = d.Angle / (2.0 * Math.PI);
            turn -= Math.Floor(turn);
            double roll = (d.Wheel ? 0.0 : 0.25) * Math.Sin(t * 1.3 + d.Angle * 2.0) + (d.Streams ? 0.0 : (1.0 - e) * 7.0)
                + (d.Wheel ? (1.0 - born) * 5.0 : 0.0) + (d.Streams ? 0.0 : Math.PI) * (Smooth((t - _lock - 0.30 - 0.8 * turn) / 0.45) + Smooth((t - _lock - 1.50 - 0.6 * turn) / 0.45)) + (d.Streams ? 2.0 * fly * fly : 2.0 * Math.PI * Smooth(fly / 0.5));
            // Side vector perpendicular to the blade, as close to the tangent as possible.
            double sx, sy2, sz;
            if (d.Circling && along > 0.5) { sx = ca; sy2 = sa; sz = 0.0; } else { sx = tx; sy2 = ty; sz = 0.0; }
            double dot = sx * p.Ax + sy2 * p.Ay + sz * p.Az;
            sx -= p.Ax * dot; sy2 -= p.Ay * dot; sz -= p.Az * dot;
            Normalize(ref sx, ref sy2, ref sz);
            double ux = p.Ay * sz - p.Az * sy2, uy = p.Az * sx - p.Ax * sz, uz = p.Ax * sy2 - p.Ay * sx;
            double cr = Math.Cos(roll), sr = Math.Sin(roll);
            p.Bx = sx * cr + ux * sr; p.By = sy2 * cr + uy * sr; p.Bz = sz * cr + uz * sr;

            Rotate(ref p.Hx, ref p.Hy, ref p.Hz);
            Rotate(ref p.Ax, ref p.Ay, ref p.Az);
            Rotate(ref p.Bx, ref p.By, ref p.Bz);
            return true;
        }

        private void DrawSwords(StripMesh mesh, ArrayAssets assets, double age, double fade, double energy, double windUp, double width, double height)
        {
            _drawn.Clear();
            for (int i = 0; i < _defs.Count; i++)
            {
                Drawn s = new Drawn();
                s.Def = _defs[i];
                if (!GetPose(s.Def, age, out s.P) || s.P.Hz > NearLimit) continue;
                s.Len = s.Def.Len;
                double tz = Math.Min(NearLimit, s.P.Hz + s.P.Az * s.Def.Len);
                s.Depth = s.P.Hz + tz;
                s.Scale = Project(s.P.Hx, s.P.Hy, s.P.Hz, out s.HiltX, out s.HiltY);
                double len = s.P.Az > 1e-4 ? Math.Min(s.Def.Len, (NearLimit - s.P.Hz) / s.P.Az) : s.Def.Len;
                Project(s.P.Hx + s.P.Ax * len, s.P.Hy + s.P.Ay * len, s.P.Hz + s.P.Az * len, out s.TipX, out s.TipY);
                _drawn.Add(s);
            }
            _drawn.Sort(CompareDrawOrder);

            bool heaven = Formation == ArrayFormation.HeavenCrown;
            mesh.Begin(width, height);
            if (heaven) DrawWheelLight(mesh, assets, age, fade, energy);
            bool heartDone = !heaven, discsDone = heaven;
            int from = 0;
            while (from < _drawn.Count)
            {
                int layer = _drawn[from].Def.Layer;
                int to = from;
                while (to < _drawn.Count && _drawn[to].Def.Layer == layer) to++;
                double gone = heaven ? (age - _launch - 0.95) / 0.45 : (age - _launch - 0.42 - 0.09 * (3 - layer)) / 0.55;
                double alpha = Clamp(1.0 - gone, 0.0, 1.0);
                if (layer > 0 && !discsDone) { DrawDiscs(mesh, assets, age, fade, windUp); discsDone = true; }
                if (layer > 2 && !heartDone) { DrawWheelHeart(mesh, assets, age, fade, energy, windUp); heartDone = true; }

                if (_drawn[from].Def.Wheel) DrawNeedles(mesh, assets, age, alpha);

                // Trails lie below the swords of their own layer. One batch per texture.
                for (int k = 0; !heaven && k < SwordTheme.AllKeys.Length; k++)
                {
                    bool open = false;
                    for (int i = from; i < to; i++)
                    {
                        if (_drawn[i].Def.Theme.Key != SwordTheme.AllKeys[k]) continue;
                        if (!open) { mesh.BeginBatch(assets.Tinted("streak", _drawn[i].Def.Theme.RunePrimary, White), alpha); open = true; }
                        AddTrail(mesh, _drawn[i], age);
                    }
                    if (open) mesh.EndBatch();
                }
                BitmapSource sheet = null;
                for (int i = from; i < to; i++)
                {
                    Drawn s = _drawn[i];
                    double mid = Clamp(s.P.Hz + s.P.Az * s.Def.Len * 0.5, -5000.0, NearLimit);
                    BitmapSource b = assets.Sword(s.Def.Theme.Key, 1.05 * s.Def.Len * _sc * CameraDistance / (CameraDistance - mid) * _pixelScale);
                    if (b != sheet)
                    {
                        if (sheet != null) mesh.EndBatch();
                        sheet = b;
                        mesh.BeginBatch(sheet, alpha);
                    }
                    if (sheet != null) AddSword(mesh, s, age);
                }
                if (sheet != null) mesh.EndBatch();
                // Streaming swords are wrapped in light until they reach their place. The wheel at rest needs none of this work.
                if (heaven && (age < _lock + 0.40 || age > _launch))
                {
                    mesh.BeginBatch(assets.Tinted("streak", Pale(Theme.RunePrimary), Pale(Theme.RunePrimary)), alpha * 0.55);
                    for (int i = from; i < to; i++) AddTrail(mesh, _drawn[i], age);
                    mesh.EndBatch();
                }
                from = to;
            }
            if (!discsDone) DrawDiscs(mesh, assets, age, fade, windUp);
            if (!heartDone) DrawWheelHeart(mesh, assets, age, fade, energy, windUp);
            if (heaven) DrawDarts(mesh, assets, age);
        }

        private void DrawDarts(StripMesh mesh, ArrayAssets assets, double age)
        {
            const int Rows = 5;
            double[] px = new double[Rows], py = new double[Rows], pw = new double[Rows];
            Color gold = GoldFor(Formation, Theme);
            for (int c = 0; c < 2; c++)
            {
                mesh.BeginBatch(assets.Tinted("streak", c == 0 ? Theme.RunePrimary : gold, White), 1.0);
                for (int i = 0; i < _darts.Count; i++)
                {
                    Dart d = _darts[i];
                    double u = (age - d.Birth) / d.Life;
                    if (d.Gold != (c == 1) || u <= 0.0 || u >= 1.0) continue;
                    int n = 0;
                    for (; n < Rows; n++)
                    {
                        double x, y, z;
                        DartPoint(d, Math.Max(0.0, u - 0.045 * n), out x, out y, out z);
                        if (z > NearLimit) break;
                        pw[n] = Project(x, y, z, out px[n], out py[n]);
                    }
                    if (n < Rows) continue;
                    double w = 5.0 * d.Size * Math.Min(1.0, 6.0 * Math.Min(u, 1.0 - u));
                    AddStreak(mesh, px, py, pw, n, w * _sc);
                }
                mesh.EndBatch();
            }
        }

        /// <summary>Position in view space, u runs from 0 to 1.</summary>
        private void DartPoint(Dart d, double u, out double x, out double y, out double z)
        {
            if (d.Out)
            {
                double r = d.Radius + 350.0 * u + 1500.0 * u * u, a = d.Angle + 0.45 * u;
                x = Math.Cos(a) * r; y = Math.Sin(a) * r; z = WheelZ + 700.0 * u * u;
                Rotate(ref x, ref y, ref z);
                return;
            }
            // The same way in as the swords, see GetPose. Each dart keeps its place inside the tube until the end.
            double wx = Math.Cos(d.Angle) * 1650.0, wy = Math.Sin(d.Angle) * 1300.0, wz = 560.0, v = 1.0 - u;
            Unrotate(ref wx, ref wy, ref wz);
            double b0 = v * v * v, b1 = 3.0 * v * v * u, b2 = 3.0 * v * u * u + u * u * u;
            x = b0 * wx + b1 * Math.Cos(d.Angle + 1.0) * 700.0 + v * d.Ox;
            y = b0 * wy + b1 * Math.Sin(d.Angle + 1.0) * 700.0 + v * d.Oy;
            z = b0 * wz + b1 * 40.0 + b2 * (WheelZ - 120.0) + v * d.Oz;
            Rotate(ref x, ref y, ref z);
        }

        /// <summary>A light strip along n points in window DIPs, the head first.</summary>
        private static void AddStreak(StripMesh mesh, double[] px, double[] py, double[] pw, int n, double width)
        {
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1);
                double dx = px[a] - px[b], dy = py[a] - py[b];
                double l = Math.Max(1e-3, Math.Sqrt(dx * dx + dy * dy));
                double u = 0.995 - 0.99 * i / (n - 1), w = width * pw[i];
                mesh.AddRow(i == 0, px[i], py[i], -dy / l * w, dx / l * w, new Point(u, 0.02), new Point(u, 0.98));
            }
        }

        /// <summary>The two discs of the Bagua and five-element arrays. They lie between the far swords and the others.</summary>
        private void DrawDiscs(StripMesh mesh, ArrayAssets assets, double age, double fade, double windUp)
        {
            double open = EaseOut(age / 0.9), outerR = Formation == ArrayFormation.BaguaTiangang ? 560.0 : 590.0, fill = ArrayAssets.DiscFill;
            double spin = (1.0 - open) * 2.2 + 0.8 * windUp * windUp * windUp;
            MeshPlane(mesh, assets.GroundDisc(Formation, true, Theme), outerR * open / fill, -age * 0.12 - spin, -210.0, fade * 0.60);
            MeshPlane(mesh, assets.Solid("dageng_ring", GoldFor(Formation, Theme)), 1.03 * outerR * open / fill, 0.0, -205.0, fade);
            MeshPlane(mesh, assets.GroundDisc(Formation, false, Theme), InnerDiscRadius * open / fill, InnerDiscAngle(age, windUp), -40.0, fade * 0.65);
        }

        /// <summary>Gold light lines between the blades of the wheel, starting at the guard ring.</summary>
        private void DrawNeedles(StripMesh mesh, ArrayAssets assets, double age, double alpha)
        {
            double grow = EaseOut((age - _lock + 0.15) / 0.5);
            if (grow <= 0.0) return;
            Color gold = GoldFor(Formation, Theme);
            mesh.BeginBatch(assets.Tinted("needle", gold, gold), alpha * (1.0 - Smooth((age - _launch) / 0.3)));
            for (int i = 0; i < _drawn.Count; i++)
            {
                if (!_drawn[i].Def.Wheel) continue;
                Pose a = _drawn[i].P;
                // Half a slot aside. The guard vector turns with the blade, so take the side from the wheel axis instead.
                double ox = 0.0, oy = 0.0, oz = WheelZ;
                Rotate(ref ox, ref oy, ref oz);
                double ux = a.Hx - ox, uy = a.Hy - oy, uz = a.Hz - oz, nx = 0.0, ny = 0.0, nz = 1.0;
                Rotate(ref nx, ref ny, ref nz);
                double sx = ny * uz - nz * uy, sy = nz * ux - nx * uz, sz = nx * uy - ny * ux;
                double half = Math.PI / WheelCount;
                for (int k = 0; k < 6; k++)
                {
                    double f = k / 5.0, d = a.Hz > NearLimit ? 0.0 : WheelSwordLen * (GuardAt + 0.028 + (0.44 * f) * grow);
                    double side = half * (1.0 + d / WheelRadius);
                    double x, y;
                    double p = Project(a.Hx + a.Ax * d + sx * side, a.Hy + a.Ay * d + sy * side, Math.Min(NearLimit, a.Hz + a.Az * d + sz * side), out x, out y);
                    double dx = a.Ax, dy = a.Ay, l = Math.Max(1e-3, Math.Sqrt(dx * dx + dy * dy)), w = 7.5 * p * _sc;
                    mesh.AddRow(k == 0, x, y, -dy / l * w, dx / l * w, new Point(f, 0.02), new Point(f, 0.98));
                }
            }
            mesh.EndBatch();
        }

        /// <summary>Draws a square texture lying in the plane of the formation with true perspective.</summary>
        private void MeshPlane(StripMesh mesh, BitmapSource bmp, double radius, double angle, double z, double opacity)
        {
            if (bmp == null || opacity <= 0.01 || radius <= 1.0) return;
            const int N = 14;
            Point[] points = new Point[(N + 1) * (N + 1)];
            double c = Math.Cos(angle) * radius, s = Math.Sin(angle) * radius;
            for (int i = 0; i < points.Length; i++)
            {
                double u = i % (N + 1) * 2.0 / N - 1.0, v = i / (N + 1) * 2.0 / N - 1.0;
                double x = u * c - v * s, y = u * s + v * c, pz = z, sx, sy;
                Rotate(ref x, ref y, ref pz);
                Project(x, y, Math.Min(pz, NearLimit), out sx, out sy);
                points[i] = new Point(sx, sy);
            }
            mesh.BeginBatch(bmp, opacity);
            mesh.AddGrid(points, N);
            mesh.EndBatch();
        }

        /// <summary>Glow behind the 72-sword wheel. The grips stand out against it.</summary>
        private void DrawWheelLight(StripMesh mesh, ArrayAssets assets, double age, double fade, double energy)
        {
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            double lit = fade * Smooth((age - 0.5) / 1.6);
            MeshPlane(mesh, assets.Tinted("mist", cPrim, cPrim), 950.0, age * 0.18, -330.0, lit * 0.26);
            MeshPlane(mesh, assets.Tinted("core", cPrim, White), 760.0, 0.0, -160.0, lit * Clamp(0.30 * energy * energy, 0.0, 0.40));
            MeshPlane(mesh, assets.Tinted("core", cGold, White), 400.0, 0.0, -120.0, lit * Clamp(0.36 * energy * energy, 0.0, 0.40));
        }

        /// <summary>Jade rim, vajra wheel, gold guard ring and rune band of the 72-sword wheel.</summary>
        private void DrawWheelHeart(StripMesh mesh, ArrayAssets assets, double age, double fade, double energy, double windUp)
        {
            double radius = WheelRadius * (1.0 - WindUpPull * windUp * windUp), z = WheelZ;
            double elev = WheelElevation * Math.PI / 180.0, guard = GuardAt * WheelSwordLen;
            // Rings of light run outwards while the swords gather. They cover the crossing paths.
            BitmapSource goldArcs = assets.Tinted("dageng_arcs", GoldFor(Formation, Theme), White), arcs = assets.Tinted("dageng_arcs", Theme.RunePrimary, White);
            for (int i = 0; i < 6; i++)
            {
                double t = (age - 0.55 - 0.32 * i) / 1.0;
                if (t > 0.0 && t < 1.0) MeshPlane(mesh, i % 2 == 0 ? arcs : goldArcs, 120.0 + 700.0 * EaseOut(t), (i % 2 == 0 ? 1.6 : -1.3) * age + i, z + 20.0, fade * 0.9 * Math.Sin(Math.PI * t));
            }
            double gather = Smooth((age - 0.7) / 0.6) * (1.0 - Smooth((age - _lock + 0.35) / 0.5));
            MeshPlane(mesh, assets.Tinted("core", Theme.RunePrimary, White), 520.0, 0.0, z, fade * 0.62 * gather);

            double shown = fade * Smooth((age - _lock + 0.55) / 0.55) * (1.0 - Smooth((age - _launch - 0.15) / 0.45));
            if (shown <= 0.01) return;
            double grow = 0.55 + 0.45 * EaseOut((age - _lock + 0.55) / 0.6), fill = ArrayAssets.DiscFill;
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            double turn = age * 0.13 + 0.7 * windUp * windUp * windUp;

            // Inside the opening, slightly deeper than the grips.
            MeshPlane(mesh, assets.Tinted("mist", cGold, cGold), radius * 1.15 * grow, age * 0.9, z - 50.0, shown * 0.55);
            MeshPlane(mesh, arcs, radius * 0.90 * grow / fill, age * 1.3, z - 35.0, shown * 0.55);
            MeshPlane(mesh, assets.Seal(Formation, Theme), radius * 0.80 * grow / fill, -age * 0.35 - 1.6 * windUp * windUp * windUp, z - 30.0, shown * Clamp(energy, 0.0, 1.0));

            // Solid rings do not turn, so their highlights stay on the side of the light.
            MeshPlane(mesh, assets.Solid("dageng_rim", Deep(cPrim)), radius * 1.10 * grow / fill, 0.0, z + 8.0, shown);
            double ringR = (radius + guard * Math.Cos(elev)) / 0.965, ringZ = z + guard * Math.Sin(elev) + 6.0;
            MeshPlane(mesh, assets.Solid("dageng_ring", cGold), ringR * grow / fill, 0.0, ringZ, shown);

            // Light sweeping over grips and blades, and the rune band across the blades.
            MeshPlane(mesh, arcs, ringR * 1.06 * grow / fill, -age * 0.7, ringZ + 4.0, shown * 0.28);
            MeshPlane(mesh, arcs, ringR * 1.95 * grow / fill, age * 0.45 + 2.0, ringZ + 30.0, shown * 0.32);
            MeshPlane(mesh, assets.GroundDisc(Formation, true, Theme), 620.0 * grow / fill, -age * 0.10, ringZ + 34.0, shown * 0.30);
        }

        private static int CompareDrawOrder(Drawn a, Drawn b)
        {
            int c = a.Def.Layer.CompareTo(b.Def.Layer);
            return c != 0 ? c : a.Depth.CompareTo(b.Depth);
        }

        private void AddSword(StripMesh mesh, Drawn s, double age)
        {
            // The last incoming swords share the vertex budget with the orrery.
            int rows = Formation == ArrayFormation.MyriadSwords && age > ChaseAt ? 8 : 14;
            double len = s.Len;
            // The views start 0.02 above the tip and end 0.03 below the pommel. d runs from the pommel towards the tip.
            double dMin = -0.03 * len, dMax = 1.02 * len;
            if (s.P.Az > 1e-4) dMax = Math.Min(dMax, (NearLimit - s.P.Hz) / s.P.Az);
            if (dMax <= dMin) return;

            double dx = s.TipX - s.HiltX, dy = s.TipY - s.HiltY;
            double dl = Math.Sqrt(dx * dx + dy * dy);
            if (dl < 1e-3) return;
            dx /= dl; dy /= dl;

            // Direction from the sword to the camera decides which rolled view faces the viewer.
            double vx = -(s.P.Hx + s.P.Ax * len * 0.5), vy = -(s.P.Hy + s.P.Ay * len * 0.5), vz = CameraDistance - (s.P.Hz + s.P.Az * len * 0.5);
            Normalize(ref vx, ref vy, ref vz);
            double rx = vy * s.P.Az - vz * s.P.Ay, ry = vz * s.P.Ax - vx * s.P.Az, rz = vx * s.P.Ay - vy * s.P.Ax;
            Normalize(ref rx, ref ry, ref rz);
            double roll = Math.Atan2(vx * s.P.Bx + vy * s.P.By + vz * s.P.Bz, rx * s.P.Bx + ry * s.P.By + rz * s.P.Bz);
            int view = (int)Math.Round(roll / Math.PI * ArrayAssets.RollFrames) % ArrayAssets.RollFrames;
            if (view < 0) view += ArrayAssets.RollFrames;
            // One light for the whole array, from the upper left. The views carry their bright edge on the left,
            // so swords whose right edge faces the light use the mirrored view. Only symmetric swords can do that.
            double facing = 0.80 * dx - 0.60 * dy;
            bool mirror = facing < 0.0 && (s.Def.Theme.Key == "qingming" || s.Def.Theme.Key == "xuanyuan");
            if (mirror) view = (ArrayAssets.RollFrames - view) % ArrayAssets.RollFrames;
            double depth = Clamp(1.0 + (s.P.Hz + s.P.Az * len * 0.5) / 1600.0, 0.45, 1.0);
            double shade = depth * (0.40 + 0.50 * Math.Pow(Math.Abs(facing), 0.7));
            // A glint runs along the blade.
            double glint = (age * 0.55 + s.Def.Angle * 0.95) % 1.6;
            // On the wheel the glints line up, so a wave of light runs from the centre to the tips.
            if (s.Def.Wheel) glint = Math.Max(0.0, age - _lock) * 0.95 % 1.35;
            // The small inset keeps filtering away from the neighbouring view.
            double u0 = (view + 0.004) / ArrayAssets.RollFrames, u1 = (view + 0.996) / ArrayAssets.RollFrames;
            if (mirror) { double swap = u0; u0 = u1; u1 = swap; }

            for (int i = 0; i < rows; i++)
            {
                double d = dMax + (dMin - dMax) * i / (rows - 1);
                double x, y;
                double hw = ArrayAssets.SwordHalfWidth * len * Project(s.P.Hx + s.P.Ax * d, s.P.Hy + s.P.Ay * d, s.P.Hz + s.P.Az * d, out x, out y) * _sc;
                double v = (1.02 - d / len) / 1.05;
                double g = (d / len - glint) / 0.13;
                double sink = s.Def.Wheel ? 0.85 + 0.15 * Clamp(d / (GuardAt * len), 0.0, 1.0) : 1.0; // grips recede into the opening
                mesh.AddRow(i == 0, x, y, -dy * hw, dx * hw, new Point(u0, v), new Point(u1, v), sink * (shade + 0.45 * depth * Math.Exp(-g * g)));
            }
        }

        /// <summary>Light left behind by the middle of the blade over the last moments.</summary>
        private void AddTrail(StripMesh mesh, Drawn s, double age)
        {
            const int Rows = 9;
            double[] px = new double[Rows], py = new double[Rows], pw = new double[Rows];
            int n = 0;
            double path = 0.0;
            for (int i = 0; i < Rows; i++)
            {
                Pose p;
                if (!GetPose(s.Def, age - i * 0.030, out p)) break;
                double m = s.Def.Len * 0.45;
                double z = p.Hz + p.Az * m;
                if (z > NearLimit) { if (n == 0) continue; break; }
                pw[n] = Project(p.Hx + p.Ax * m, p.Hy + p.Ay * m, z, out px[n], out py[n]);
                if (n > 0) path += Math.Sqrt((px[n] - px[n - 1]) * (px[n] - px[n - 1]) + (py[n] - py[n - 1]) * (py[n] - py[n - 1]));
                n++;
            }
            // Slow swords leave no trail. The width grows with the speed, so trails never pop in.
            double strength = Clamp((path / _sc - 60.0) / 260.0, 0.0, 1.0);
            if (n < 3 || strength <= 0.0) return;
            if (s.Def.Streams) { px[0] = s.TipX; py[0] = s.TipY; } // the light starts at the tip and covers the sword
            AddStreak(mesh, px, py, pw, n, (s.Def.Streams ? 1.7 : 1.0) * (7.0 + 15.0 * strength) * strength * s.Def.Len / 400.0 * _sc);
        }

        // ------------------------------------------------------------------------- view

        private void Rotate(ref double x, ref double y, ref double z)
        {
            double y1 = y * _ct - z * _st, z1 = y * _st + z * _ct;
            double x2 = x * _cyaw + z1 * _sy;
            z = -x * _sy + z1 * _cyaw;
            x = x2;
            y = y1;
        }

        private void Unrotate(ref double x, ref double y, ref double z)
        {
            double x1 = x * _cyaw - z * _sy, z1 = x * _sy + z * _cyaw;
            z = -y * _st + z1 * _ct;
            y = y * _ct + z1 * _st;
            x = x1;
        }

        /// <summary>View space to window DIPs. Returns the perspective scale.</summary>
        private double Project(double x, double y, double z, out double sx, out double sy)
        {
            double p = CameraDistance / Math.Max(1.0, CameraDistance - z);
            sx = _cx + x * p * _sc;
            sy = _cy + y * p * _sc;
            return p;
        }

        private static void Normalize(ref double x, ref double y, ref double z)
        {
            double l = Math.Max(1e-9, Math.Sqrt(x * x + y * y + z * z));
            x /= l; y /= l; z /= l;
        }

        // ------------------------------------------------------------------------- light and rings

        /// <summary>Draws a square texture lying in the plane of the formation, spanning [-radius, radius].</summary>
        private void DrawPlane(DrawingContext dc, BitmapSource bmp, double radius, double angle, double z, double opacity)
        {
            if (bmp == null || opacity <= 0.01 || radius <= 1.0) return;
            double ox = 0.0, oy = 0.0, oz = z;
            Rotate(ref ox, ref oy, ref oz);
            double sx, sy;
            double p = Project(ox, oy, oz, out sx, out sy) * radius * _sc;
            double ax = Math.Cos(angle), ay = Math.Sin(angle), az = 0.0, bx = -ay, by = ax, bz = 0.0;
            Rotate(ref ax, ref ay, ref az);
            Rotate(ref bx, ref by, ref bz);
            DrawSprite(dc, bmp, new Matrix(ax * p, ay * p, bx * p, by * p, sx, sy), opacity);
        }

        /// <summary>The matrix maps the unit square [-1, 1] to the window.</summary>
        private static void DrawSprite(DrawingContext dc, BitmapSource bmp, Matrix m, double opacity)
        {
            if (bmp == null || opacity <= 0.01) return;
            dc.PushTransform(new MatrixTransform(m));
            FxCache.DrawImage(dc, bmp, new Rect(-1.0, -1.0, 2.0, 2.0), opacity, bmp.PixelWidth, bmp.PixelHeight);
            dc.Pop();
        }

        private void DrawFlare(DrawingContext dc, BitmapSource bmp, double x, double y, double radius, double angle, double opacity)
        {
            double r = radius * _sc, c = Math.Cos(angle) * r, s = Math.Sin(angle) * r;
            DrawSprite(dc, bmp, new Matrix(c, s, -s, c, x, y), opacity);
        }

        private void DrawBackdrop(DrawingContext dc, ArrayAssets assets, double age, double open, double fade, double energy, double windUp)
        {
            bool heaven = Formation == ArrayFormation.HeavenCrown;
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);

            // Dim the desktop so that light reads as light, also over white windows.
            double veil = Clamp(age / 0.35, 0.0, 1.0) * Clamp(1.0 - (age - _launch - (heaven ? 0.65 : 0.55)) / 0.55, 0.0, 1.0);
            BitmapSource clouds = Clouds(assets, Theme);
            bool warm = Theme.RunePrimary.R > Theme.RunePrimary.B;
            Color deep = warm ? Color.FromRgb(8, 10, 17) : Color.FromRgb(20, 17, 19);
            RadialGradientBrush dark = new RadialGradientBrush();
            dark.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(veil * 238), deep.R, deep.G, deep.B), 0.0));
            dark.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(veil * 232), deep.R, deep.G, deep.B), 0.55));
            dark.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(veil * 190), deep.R, deep.G, deep.B), 0.80));
            dark.GradientStops.Add(new GradientStop(Color.FromArgb(0, deep.R, deep.G, deep.B), 1.0));
            dark.Freeze();
            dc.DrawEllipse(dark, null, new Point(_cx - _pan, _cy), 1500.0 * _base, 1300.0 * _base);
            // The clouds drift and grow a little with the camera, much less than the array.
            double cloud = _base * (1.16 + 0.16 * _sc / _base);
            DrawSprite(dc, clouds, new Matrix(1080.0 * cloud, 0, 0, 607.0 * cloud, _cx - 0.85 * _pan - (40.0 - 12.0 * age) * _base, _cy - 20.0 * _base), veil * (heaven ? 0.95 : 0.70));
            if (fade <= 0.01) return;

            BitmapSource mist = assets.Tinted("mist", cPrim, cPrim), rays = assets.Tinted("rays", cPrim, White), goldRays = assets.Tinted("rays", cGold, White);
            if (heaven)
            {
                // Rays only flare up when the wheel ignites and when it comes apart. The rest of its light is part of the mesh.
                double burst = Pulse(age, 0.25, 0.7) * 0.7 + Pulse(age, _lock - 0.15, 1.1) + Pulse(age, _launch, 0.8);
                DrawPlane(dc, rays, 1250.0, age * 0.10, WheelZ, fade * Clamp(0.5 * burst, 0.0, 0.6));
                DrawPlane(dc, goldRays, 1050.0, -age * 0.17 + 0.5, WheelZ, fade * Clamp(0.6 * burst, 0.0, 0.7));
                DrawShock(dc, assets, (age - _lock + 0.05) / 0.9, 1100.0, cGold, 0.9);
                DrawShock(dc, assets, (age - _launch) / 0.8, 1500.0, cGold, 0.7);
                return;
            }
            double pull = 1.0 - 0.18 * windUp * windUp;
            DrawPlane(dc, mist, 1500.0 * (0.4 + 0.6 * open) * pull, age * 0.16 + 1.3, -520.0, fade * 0.22);
            DrawPlane(dc, mist, 930.0 * (0.3 + 0.7 * open) * pull, age * 0.34, -250.0, fade * 0.20);
            DrawPlane(dc, rays, 1150.0 * (0.5 + 0.5 * open), age * 0.10, -250.0, fade * Clamp(0.26 * energy * energy, 0.0, 0.9));
            DrawPlane(dc, goldRays, 900.0 * (0.5 + 0.5 * open), -age * 0.17 + 0.5, -250.0, fade * Clamp(0.26 * energy * energy, 0.0, 0.9));

            DrawPlane(dc, assets.Tinted("core", cPrim, White), 760.0 * (0.8 + 0.25 * energy), 0.0, -60.0, fade * Clamp(0.26 * energy, 0.0, 0.7));
            if (Formation == ArrayFormation.FiveElements) DrawElementLights(dc, assets, InnerDiscAngle(age, windUp), 0.8 * InnerDiscRadius * open, fade);
            DrawShock(dc, assets, (age - 0.10) / 0.8, 900.0, cPrim, 0.9);
            DrawShock(dc, assets, (age - _lock + 0.08) / 0.7, 1050.0, cGold, 0.8);
            DrawShock(dc, assets, (age - _launch) / 0.7, 1700.0, cGold, 1.0);
            DrawShock(dc, assets, (age - _launch - 0.12) / 0.8, 1500.0, cPrim, 0.9);
        }

        // The element trios turn with the pentagram, so both use the same speed.
        private static double InnerDiscAngle(double age, double windUp) { return age * 0.16 + 1.5 * windUp * windUp * windUp; }

        private void DrawElementLights(DrawingContext dc, ArrayAssets assets, double angle, double radius, double fade)
        {
            for (int i = 0; i < _defs.Count; i++)
            {
                if (_defs[i].Layer != 3) continue;
                double a = _defs[i].Angle + angle;
                double x = Math.Cos(a) * radius, y = Math.Sin(a) * radius, z = -40.0, sx, sy;
                Rotate(ref x, ref y, ref z);
                double p = Project(x, y, z, out sx, out sy);
                DrawFlare(dc, assets.Tinted("core", _defs[i].Theme.RunePrimary, _defs[i].Theme.RunePrimary), sx, sy, 150.0 * p, 0.0, fade * 0.85);
            }
        }

        private void DrawShock(DrawingContext dc, ArrayAssets assets, double t, double radius, Color c, double strength)
        {
            if (t <= 0.0 || t >= 1.0) return;
            DrawPlane(dc, assets.Tinted("shock", c, c), 40.0 + radius * EaseOut(t), t, 0.0, strength * Math.Pow(1.0 - t, 1.3));
        }

        private void DrawSeal(DrawingContext dc, ArrayAssets assets, double age, double open, double fade, double energy, double windUp, BitmapSource core, BitmapSource goldCore)
        {
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            // The seal covers the hilts and holds the whole array together.
            double sealR = 118.0 * open * (1.0 - 0.22 * windUp * windUp);
            RadialGradientBrush pit = new RadialGradientBrush(Color.FromArgb((byte)(fade * 225), (byte)(cPrim.R * 0.10), (byte)(cPrim.G * 0.12), (byte)(cPrim.B * 0.10)), Color.FromArgb(0, 0, 0, 0));
            pit.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(fade * 205), (byte)(cPrim.R * 0.07), (byte)(cPrim.G * 0.09), (byte)(cPrim.B * 0.07)), 0.80));
            pit.Freeze();
            double ox = 0.0, oy = 0.0, oz = 40.0, sx, sy;
            Rotate(ref ox, ref oy, ref oz);
            double p = Project(ox, oy, oz, out sx, out sy) * _sc;
            dc.DrawEllipse(pit, null, new Point(sx, sy), sealR * p, sealR * p * _ct);
            // Light from the core spills over the hilts and up the blades.
            DrawPlane(dc, assets.Tinted("rays", cGold, White), 640.0 * open, age * 0.23, 30.0, fade * Clamp(0.24 * energy * energy, 0.0, 0.9));
            DrawPlane(dc, goldCore, 430.0 * open, 0.0, 30.0, fade * (Formation == ArrayFormation.BaguaTiangang ? 0.5 : 1.0) * Clamp(0.22 * energy, 0.0, 1.0));
            DrawPlane(dc, assets.Seal(Formation, Theme), sealR / ArrayAssets.DiscFill, age * 0.30 + 3.0 * windUp * windUp * windUp, 40.0, fade);
            DrawPlane(dc, assets.Solid("dageng_rim", Deep(cPrim)), 1.24 * sealR / ArrayAssets.DiscFill, 0.0, 44.0, fade);
            // The taiji must stay readable, so its core is much weaker.
            double coreFade = fade * (Formation == ArrayFormation.BaguaTiangang ? 0.30 : 1.0);
            DrawFlare(dc, core, sx, sy, 210.0 * (0.55 + 0.45 * energy), 0.0, coreFade * Clamp(0.45 * energy, 0.0, 1.0));
            DrawFlare(dc, goldCore, sx, sy, 90.0 * (0.6 + 0.4 * energy), 0.0, coreFade * Clamp(0.50 * energy, 0.0, 1.0));

            DrawMotes(dc, assets, age, fade, windUp, cPrim, cGold);
        }

        private void DrawForeground(DrawingContext dc, ArrayAssets assets, double age, double open, double fade, double energy, double windUp, double width, double height)
        {
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            BitmapSource core = assets.Tinted("core", cPrim, White), goldCore = assets.Tinted("core", cGold, White);
            if (fade > 0.01)
            {
                if (Formation == ArrayFormation.HeavenCrown)
                {
                    double hx = 0.0, hy = 0.0, hz = WheelZ, px, py;
                    Rotate(ref hx, ref hy, ref hz);
                    Project(hx, hy, hz, out px, out py);
                    double star = fade * (1.0 - 0.65 * Smooth((age - _lock - 0.2) / 1.0));
                    DrawFlare(dc, core, px, py, 130.0 * (0.6 + 0.4 * energy), 0.0, star * 0.60);
                    DrawFlare(dc, assets.Tinted("spark", cGold, White), px, py, 110.0 * (0.6 + 0.4 * energy), age * 0.3, star);
                    DrawMotes(dc, assets, age, fade, windUp, cPrim, cGold);
                }
                else DrawSeal(dc, assets, age, open, fade, energy, windUp, core, goldCore);
            }
            double sparkFade = Clamp((age - _lock + 0.1) / 0.3, 0.0, 1.0) * Clamp(1.0 - (age - _launch) / 0.2, 0.0, 1.0);
            if (sparkFade > 0.02)
            {
                DrawLightning(dc, assets, age, sparkFade, windUp, Formation == ArrayFormation.HeavenCrown ? cGold : cPrim);
                if (Formation != ArrayFormation.HeavenCrown) DrawTipGlints(dc, assets, age, sparkFade);
            }
            DrawPetals(dc, assets, age, Clamp(age / 0.5, 0.0, 1.0) * Clamp((Duration - age) / 0.8, 0.0, 1.0));

            // Impact flashes
            double flash = Formation == ArrayFormation.HeavenCrown ? 0.30 * Pulse(age, 0.12, 0.35) + 0.38 * Pulse(age, _lock - 0.05, 0.50) + 0.30 * Pulse(age, _launch, 0.50)
                : 0.40 * Pulse(age, 0.12, 0.35) + 0.25 * Pulse(age, _lock, 0.30) + 0.55 * Pulse(age, _launch, 0.42);
            if (flash > 0.02)
            {
                DrawFlare(dc, core, _cx, _cy, 1250.0, 0.0, Clamp(flash, 0.0, 1.0));
                DrawFlare(dc, goldCore, _cx, _cy, 800.0, 0.0, Clamp(flash * 0.8, 0.0, 1.0));
            }
        }

        /// <summary>Sparks thrown outwards from the core and stretched along their path. The wind-up sucks them back in.</summary>
        private void DrawMotes(DrawingContext dc, ArrayAssets assets, double age, double fade, double windUp, Color cPrim, Color cGold)
        {
            BitmapSource prim = assets.Tinted("streak", cPrim, White), gold = assets.Tinted("streak", cGold, White);
            for (int i = 0; i < _motes.Count; i++)
            {
                Mote m = _motes[i];
                double t = age * m.Speed * 0.55 + m.Phase;
                t -= Math.Floor(t);
                double alpha = fade * Math.Sin(Math.PI * t) * 0.9;
                if (windUp > 0.0 && age < _launch) t = 1.0 - t;
                double a = m.Angle + 0.5 * t + age * 0.12;
                double r0 = 120.0 + 760.0 * t * t, r1 = r0 + (26.0 + 90.0 * t) * m.Size;
                double x0, y0, x1, y1;
                double ax = Math.Cos(a) * r0, ay = Math.Sin(a) * r0, az = r0 * m.Slope * 0.6;
                Rotate(ref ax, ref ay, ref az);
                Project(ax, ay, Math.Min(az, NearLimit), out x0, out y0);
                ax = Math.Cos(a + 0.03) * r1; ay = Math.Sin(a + 0.03) * r1; az = r1 * m.Slope * 0.6;
                Rotate(ref ax, ref ay, ref az);
                double p = Project(ax, ay, Math.Min(az, NearLimit), out x1, out y1);
                DrawBeam(dc, m.Gold ? gold : prim, x0, y0, x1, y1, 4.2 * m.Size * p * _sc, alpha);
            }
        }

        /// <summary>Stretches a texture from A (left edge) to B (right edge).</summary>
        private static void DrawBeam(DrawingContext dc, BitmapSource bmp, double x0, double y0, double x1, double y1, double halfWidth, double opacity)
        {
            double dx = (x1 - x0) * 0.5, dy = (y1 - y0) * 0.5;
            double l = Math.Sqrt(dx * dx + dy * dy);
            if (l < 0.5) return;
            DrawSprite(dc, bmp, new Matrix(dx, dy, -dy / l * halfWidth, dx / l * halfWidth, (x0 + x1) * 0.5, (y0 + y1) * 0.5), opacity);
        }

        /// <summary>Bolts run from the seal along the blades and jump between neighbouring tips.</summary>
        private void DrawLightning(DrawingContext dc, ArrayAssets assets, double age, double alpha, double windUp, Color glow)
        {
            BitmapSource[] bolts = assets.Bolts(glow);
            int first = 0;
            while (first < _drawn.Count && _drawn[first].Def.Layer == 0) first++;
            int n = _drawn.Count - first;
            if (bolts == null || n < 4) return;
            int count = (Formation == ArrayFormation.HeavenCrown ? 3 : 9) + (int)(9.0 * windUp);
            for (int b = 0; b < count; b++)
            {
                double phase = age / 0.26 + b * 0.617;
                int seed = HashInt((int)Math.Floor(phase) * 97 + b * 7919);
                double t = phase - Math.Floor(phase);
                // Flicker: strike, short gap, weaker re-strike.
                double a = alpha * (t < 0.45 ? 1.0 - t : (t < 0.55 ? 0.15 : 0.75 * (1.0 - t) / 0.45));
                Drawn s = _drawn[first + seed % n];
                double x0 = s.TipX, y0 = s.TipY, x1, y1;
                if (b % 3 == 0) { x1 = s.HiltX; y1 = s.HiltY; }
                else
                {
                    double best = double.MaxValue;
                    x1 = x0; y1 = y0;
                    for (int i = first; i < _drawn.Count; i++)
                    {
                        double ex = _drawn[i].TipX - x0, ey = _drawn[i].TipY - y0;
                        double d = Math.Sqrt(ex * ex + ey * ey) / _sc;
                        if (d > 150.0 && d < best) { best = d; x1 = _drawn[i].TipX; y1 = _drawn[i].TipY; }
                    }
                }
                double len = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                double thick = Clamp(len * 0.20, 34.0 * _sc, 74.0 * _sc) * (Formation == ArrayFormation.HeavenCrown ? 0.6 : 1.0);
                DrawBeam(dc, bolts[(seed / 7) % bolts.Length], x0, y0, x1, y1, (seed & 1) == 0 ? thick : -thick, a);
            }
        }

        /// <summary>A sweep of light runs around the array and flashes on each tip it passes.</summary>
        private void DrawTipGlints(DrawingContext dc, ArrayAssets assets, double age, double alpha)
        {
            for (int i = 0; i < _drawn.Count; i++)
            {
                Drawn s = _drawn[i];
                if (s.Def.Layer < 2) continue;
                double ang = Math.Atan2(s.TipY - _cy, s.TipX - _cx);
                double g = Math.Pow(Math.Max(0.0, Math.Cos((ang - age * 4.2) * 0.5)), 22.0);
                if (g > 0.05) DrawFlare(dc, assets.Tinted("spark", s.Def.Theme.RunePrimary, White), s.TipX, s.TipY, 70.0 * s.Scale, 0.0, alpha * g);
            }
        }

        private void DrawPetals(DrawingContext dc, ArrayAssets assets, double age, double fade)
        {
            if (_petals.Count == 0 || fade <= 0.02) return;
            BitmapSource[] views = assets.Petals();
            if (views == null) return;
            // The launch blows the petals away from the centre.
            double blast = 1.0 + 1.6 * EaseOut((age - _launch) / 0.9);
            for (int i = 0; i < _petals.Count; i++)
            {
                Petal p = _petals[i];
                double x, y;
                double s = Project((p.X + p.Vx * age + 22.0 * Math.Sin(age * 1.6 + p.FlipPhase * 6.28)) * blast, (p.Y + p.Vy * age) * blast, p.Z, out x, out y);
                double flip = p.FlipPhase + age * p.FlipSpeed;
                int view = (int)((flip - Math.Floor(flip)) * views.Length) % views.Length;
                DrawFlare(dc, views[view], x, y, p.Size * s * 0.5, (p.Angle + p.Spin * age) * Math.PI / 180.0, fade * Clamp(1.25 - s * 0.35, 0.45, 0.95));
            }
        }

        // ------------------------------------------------------------------------- helpers

        private static double EaseOut(double t) { t = 1.0 - Clamp(t, 0.0, 1.0); return 1.0 - t * t * t; }

        private static double Smooth(double t) { t = Clamp(t, 0.0, 1.0); return t * t * (3.0 - 2.0 * t); }

        /// <summary>Jumps to 1 at the given time and decays to 0.</summary>
        private static double Pulse(double t, double at, double length)
        {
            double u = (t - at) / length;
            return (u < 0.0 || u > 1.0) ? 0.0 : (1.0 - u) * (1.0 - u);
        }

        private static int HashInt(int x)
        {
            unchecked
            {
                x = ((x >> 16) ^ x) * 0x45d9f3b;
                x = ((x >> 16) ^ x) * 0x45d9f3b;
                x = (x >> 16) ^ x;
                return x & 0x7fffffff;
            }
        }

        private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }

    /// <summary>万剑归宗, from the first wheel through the forging of the giant sword.</summary>
    public partial class SwordArrayEffect
    {
        private const double Ring2At = 5.65, Ring3At = 6.85, GatherAt = 9.45, ForgeAt = 11.6;
        private const double ChaseAt = 11.1, RingAt = 15.15, FuseAt = 16.96;
        private const double FuseDuration = 0.81, ImpactAt = 21.0, BurstAt = 22.30;
        private const double RecallRadius = 0.19, RecallLength = 0.205;
        public const double MyriadDuration = 26.2;
        private const double GatherY = -60.0; // where the swords meet, in world units

        private class Rise { public double Angle, Radius, Y, Birth, Life, Size; public bool Gold; }
        private readonly List<Rise> _rises = new List<Rise>(420);
        private double _monW = 1920.0, _monH = 1080.0; // physical px of the monitor the array is on

        private double _screenW, _screenH, _targetX, _targetY;
        private double _axis, _length, _tipX, _tipY, _recallSize, _ringX, _ringY;

        public static string PartnerKey(SwordTheme theme) { return theme.Key == "xuanyuan" ? "qingming" : "xuanyuan"; }
        public static bool IsDaGeng(ArrayFormation f) { return f == ArrayFormation.HeavenCrown || f == ArrayFormation.MyriadSwords; }

        private void SetupMyriad(MonitorInfoData mon, Dictionary<string, SwordTheme> allThemes)
        {
            Duration = MyriadDuration;
            _launch = BurstAt; // The first wheel breaks up before the normal radial launch.
            if (mon != null)
            {
                _monW = mon.Width; _monH = mon.Height;
                // The chase uses the width of the display containing the gesture.
                CenterX = mon.Left + mon.Width * 0.5;
                CenterY = mon.Top + mon.Height * 0.5;
            }

            List<SwordDef> second = AddRing(allThemes[PartnerKey(Theme)], -1, 96, 0.0, 850, -140, 9, 410, 0.13);
            List<SwordDef> third = AddRing(Theme, -2, 132, 0.5, 1430, -300, 5, 540, -0.08);
            second.ForEach(delegate(SwordDef d) { d.Outer = true; d.Birth = Ring2At + 0.75 * ((d.Angle / Math.PI) % 1.0); });
            third.ForEach(delegate(SwordDef d) { d.Outer = true; d.Birth = Ring3At + 0.85 * ((d.Angle * 1.5 / Math.PI) % 1.0); });
            for (int i = 0; i < _defs.Count; i++)
            {
                SwordDef d = _defs[i];
                double turn = d.Angle / (2.0 * Math.PI);
                turn -= Math.Floor(turn);
                // The outer wheels leave first, so the sky empties from the outside in.
                d.BreakAt = d.Layer == -2 ? GatherAt + 0.7 * turn : d.Layer == -1 ? GatherAt + 0.35 + 0.7 * turn
                    : d.Wheel ? GatherAt + 0.95 + 0.6 * turn : GatherAt + 1.2 * _rng.NextDouble();
                d.Travel = 1.70 + 0.48 * _rng.NextDouble();
                d.Arch = 150.0 + 90.0 * _rng.NextDouble();
                d.Cached = false;
            }

            _rises.Clear();
            for (int i = 0; i < 420; i++)
            {
                Rise r = new Rise();
                r.Angle = _rng.NextDouble() * 2.0 * Math.PI;
                r.Radius = 650.0 + 1100.0 * _rng.NextDouble();
                r.Y = 250.0 + 900.0 * _rng.NextDouble();
                r.Birth = GatherAt + 0.1 + 2.0 * _rng.NextDouble();
                r.Life = 0.8 + 0.45 * _rng.NextDouble();
                r.Size = 0.7 + 0.9 * _rng.NextDouble();
                r.Gold = _rng.NextDouble() < 0.35;
                _rises.Add(r);
            }
        }

        // ------------------------------------------------------------------------- frame

        private void DrawMyriad(EffectLayers layers, double originX, double originY, double scaleX, double scaleY, double width, double height, double age, ArrayAssets assets)
        {
            // Skim the valley, bank along the rim and let the array recede as it fires.
            double approach = Smooth((age - 0.65) / 2.15);
            double close = Smooth((age - 2.70) / 1.15) * (1.0 - Smooth((age - 4.30) / 1.60));
            double sweep = Smooth((age - 3.40) / 2.25);
            double reveal = Smooth((age - 5.30) / 2.70);
            double chase = Smooth((age - GatherAt + 0.55) / 1.65) * (1.0 - Smooth((age - ForgeAt + 0.40) / 1.15));
            double tilt = (5.0 + 19.0 * (1.0 - approach) - 12.0 * chase) * Math.PI / 180.0;
            double yaw = (-29.0 * (1.0 - approach) + 25.0 * close * (2.0 * sweep - 1.0)
                + 27.0 * Math.Sin(Math.PI * reveal) - 17.0 * chase) * Math.PI / 180.0;
            double push = 0.15 + 0.55 * approach + 1.37 * close - 0.36 * reveal + 0.16 * chase;
            double shake = 9.0 * Pulse(age, _lock, 0.35) + 10.0 * Pulse(age, Ring2At + 0.5, 0.45) + 14.0 * Pulse(age, Ring3At + 0.6, 0.55)
                + 12.0 * Pulse(age, ImpactAt, 0.48) + 23.0 * Pulse(age, BurstAt, 0.57);
            _st = Math.Sin(tilt); _ct = Math.Cos(tilt); _sy = Math.Sin(yaw); _cyaw = Math.Cos(yaw);
            _sc = scaleX * FitScale * push;
            _base = scaleX * FitScale;
            _pan = _monW * scaleX * (0.18 * (1.0 - approach) + 0.32 * (1.0 - 2.3 * sweep) * close
                - 0.24 * Math.Sin(Math.PI * reveal) - 0.23 * chase);
            _cx = (CenterX - originX) * scaleX + _pan + shake * Math.Sin(age * 71.0) * _base;
            _cy = (CenterY - originY) * scaleY + shake * Math.Cos(age * 83.0) * _base;
            _screenW = _monW * scaleX;
            _screenH = _monH * scaleY;
            // Keep the original framing and aim through the last frame of assembly.
            double catchUp = Smooth((age - 11.45) / 2.80);
            double aside = Smooth((age - 13.92) / 1.71);
            double H = Math.Min(_screenW, _screenH);
            // Leave room for the orrery at the top right on narrow screens.
            _recallSize = Math.Min(H, 0.72 * H + 0.50 * (_screenW - H) + 0.24 * (_screenH - H));
            _ringX = _cx - _pan - Math.Min(0.16 * H, 0.5 * _screenW - 0.43 * _recallSize);
            _ringY = _cy + 0.035 * H + 0.32 * (H - _recallSize);
            double across = Math.Min(0.79 * _screenW, 1.88 * H);
            across = Math.Min(across, (0.5 * _screenW - 0.205 * H) / 0.44);
            double up = Math.Min(0.60 * _screenH, 1.50 * H);
            _targetX = _cx - _pan + _screenW * (0.34 - 0.41 * catchUp) * (1 - aside) + across * (0.44 * aside);
            _targetY = _cy + _screenH * (-0.15 + 0.22 * catchUp) * (1 - aside) - up * (0.43 * aside);
            _axis = Math.Atan2(-up, across) - 0.12 * (1 - Smooth((age - RingAt) / 2.25));
            _length = (Math.Sqrt(across * across + up * up) - 0.30 * H) * (0.84 + 0.16 * Smooth((age - 15.85) / 2.36));
            double gap = 0.26 * H;
            _tipX = _targetX - Math.Cos(_axis) * gap;
            _tipY = _targetY - Math.Sin(_axis) * gap;

            double energy = 0.75 + 0.7 * Pulse(age, 0.15, 0.5) + 0.45 * Pulse(age, _lock, 0.45) + 0.8 * Pulse(age, Ring2At + 0.4, 0.6)
                + 0.9 * Pulse(age, Ring3At + 0.5, 0.7) + 0.06 * Math.Sin(age * 5.0);
            double wheel = Clamp(age / 0.25, 0.0, 1.0) * (1.0 - Smooth((age - GatherAt - 0.7) / 0.8));

            if (age > ChaseAt)
            {
                _art = assets.Heaven(Theme);
                if (_art != null)
                {
                    HeavenFrame(layers, assets, age, originX, originY, scaleX, scaleY, width, height);
                    _art = null;
                    return;
                }
                // An incomplete installation can still close on the gathering swords.
                Duration = ChaseAt + 1.2;
                layers.Swords.Begin(width, height);
                layers.Swords.Gain = 1 - Step(age, ChaseAt, Duration);
            }
            using (DrawingContext dc = layers.Back.Open()) MyriadBackdrop(dc, assets, age, wheel);
            MyriadSwordsMesh(layers.Swords, assets, age, wheel, energy, width, height);
            layers.Swords.Gain = 1;
            if (age >= 4.5 && age <= ChaseAt) PreloadValley(layers.Swords, assets.ReadyHeaven(Theme), age);
            using (DrawingContext dc = layers.ArrayFront.Open()) MyriadForeground(dc, assets, age, wheel, energy);
        }

        // ------------------------------------------------------------------------- swords

        /// <summary>Place of a sword in its wheel, in world space.</summary>
        private bool HomePose(SwordDef d, double t, out Pose p, out double len)
        {
            len = d.Len;
            if (!d.Outer)
            {
                if (!GetPose(d, t, out p)) return false;
                Unrotate(ref p.Hx, ref p.Hy, ref p.Hz);
                Unrotate(ref p.Ax, ref p.Ay, ref p.Az);
                Unrotate(ref p.Bx, ref p.By, ref p.Bz);
                return true;
            }
            p = new Pose();
            double born = Clamp((t - d.Birth) / 1.0, 0.0, 1.0);
            if (born <= 0.0) return false;
            double e = EaseOut(born), dir = Math.Sign(d.Spin), inner = WheelRadius + 90.0;
            double ang = d.Angle + d.Spin * t - dir * 0.9 * (1.0 - e);
            double radius = inner + (d.Radius - inner) * (e + 0.09 * Math.Sin(Math.PI * born));
            double ca = Math.Cos(ang), sa = Math.Sin(ang), ce = Math.Cos(d.Elevation), along = 1.0 - e;
            double tx = -sa * dir, ty = ca * dir;
            p.Ax = ca * ce * (1.0 - along) + tx * along;
            p.Ay = sa * ce * (1.0 - along) + ty * along;
            p.Az = Math.Sin(d.Elevation);
            Normalize(ref p.Ax, ref p.Ay, ref p.Az);
            p.Hx = ca * radius; p.Hy = sa * radius; p.Hz = WheelZ + (d.Z - WheelZ) * e;
            len = d.Len * (0.35 + 0.65 * e);
            double sx = tx, sy2 = ty, sz = 0.0, dot = sx * p.Ax + sy2 * p.Ay;
            sx -= p.Ax * dot; sy2 -= p.Ay * dot; sz -= p.Az * dot;
            Normalize(ref sx, ref sy2, ref sz);
            double ux = p.Ay * sz - p.Az * sy2, uy = p.Az * sx - p.Ax * sz, uz = p.Ax * sy2 - p.Ay * sx;
            // A flourish once the sword has arrived: it turns once about its own blade.
            double roll = 0.3 * Math.Sin(t * 1.6 + d.Angle * 4.0) + (1.0 - e) * 6.0 + 2.0 * Math.PI * Smooth((t - d.Birth - 0.95) / 0.55);
            double cr = Math.Cos(roll), sr = Math.Sin(roll);
            p.Bx = sx * cr + ux * sr; p.By = sy2 * cr + uy * sr; p.Bz = sz * cr + uz * sr;
            return true;
        }

        private static void VortexPoint(double x0, double y0, double z0, double arch, double u, out double x, out double y, out double z)
        {
            // Separate the ranks into three twisting wakes. The outer bend comes towards the viewer.
            double e = EaseOut(u / 0.52), v = 1.0 - u;
            double phase = Math.Floor((Math.Atan2(y0, x0) + Math.PI) * 1.5 / Math.PI) * 2.0944;
            double a = phase - 3.6 * u + 0.008 * (arch - 190.0), r = v * (245.0 + arch);
            double bend = Math.Sin(Math.PI * u);
            x = x0 * (1.0 - e) + e * (r * Math.Cos(a) + 920.0 * bend);
            y = y0 * (1.0 - e) + e * (r * Math.Sin(a) + 290.0 * Math.Sin(6.28 * u) + GatherY);
            z = z0 * (1.0 - e) + e * (215.0 * Math.Cos(a) * v + 290.0 * bend);
        }

        /// <summary>Pose in view space. u is 0 in the wheel and runs to 1 at the meeting point.</summary>
        private bool MyriadPose(SwordDef d, double t, out Pose p, out double len, out double u)
        {
            u = Clamp((t - d.BreakAt) / d.Travel, 0.0, 1.0);
            if (u <= 0.0)
            {
                if (!HomePose(d, t, out p, out len)) return false;
            }
            else
            {
                if (u >= 1.0) { p = new Pose(); len = 0.0; return false; }
                if (!d.Cached)
                {
                    if (!HomePose(d, d.BreakAt, out d.Home, out d.HomeLen)) { p = new Pose(); len = 0.0; return false; }
                    d.Cached = true;
                }
                p = d.Home;
                double x, y, z, nx, ny, nz;
                VortexPoint(d.Home.Hx, d.Home.Hy, d.Home.Hz, d.Arch, u, out x, out y, out z);
                VortexPoint(d.Home.Hx, d.Home.Hy, d.Home.Hz, d.Arch, u + 0.012, out nx, out ny, out nz);
                nx -= x; ny -= y; nz -= z;
                Normalize(ref nx, ref ny, ref nz);
                // Turn into the direction of flight.
                double k = Smooth(u * 3.5);
                p.Ax += (nx - p.Ax) * k; p.Ay += (ny - p.Ay) * k; p.Az += (nz - p.Az) * k;
                Normalize(ref p.Ax, ref p.Ay, ref p.Az);
                double dot = p.Bx * p.Ax + p.By * p.Ay + p.Bz * p.Az;
                p.Bx -= p.Ax * dot; p.By -= p.Ay * dot; p.Bz -= p.Az * dot;
                Normalize(ref p.Bx, ref p.By, ref p.Bz);
                p.Hx = x; p.Hy = y; p.Hz = z;
                len = d.HomeLen * (1.0 - 0.64 * Smooth(u / 0.37)) * (1.0 - Smooth((u - 0.68) / 0.32));
            }
            Rotate(ref p.Hx, ref p.Hy, ref p.Hz);
            Rotate(ref p.Ax, ref p.Ay, ref p.Az);
            Rotate(ref p.Bx, ref p.By, ref p.Bz);
            return true;
        }

        private static int CompareMyriadOrder(Drawn a, Drawn b)
        {
            int c = a.Order.CompareTo(b.Order);
            return c != 0 ? c : a.Depth.CompareTo(b.Depth);
        }

        private void ProjectMyriad(double age)
        {
            _drawn.Clear();
            for (int i = 0; i < _defs.Count; i++)
            {
                Drawn s = new Drawn();
                s.Def = _defs[i];
                double u;
                if (!MyriadPose(s.Def, age, out s.P, out s.Len, out u) || s.P.Hz > NearLimit) continue;
                s.Order = u > 0.0 ? 4 : s.Def.Layer;
                s.Depth = s.P.Hz + Math.Min(NearLimit, s.P.Hz + s.P.Az * s.Len);
                s.Scale = Project(s.P.Hx, s.P.Hy, s.P.Hz, out s.HiltX, out s.HiltY);
                double len = s.P.Az > 1e-4 ? Math.Min(s.Len, (NearLimit - s.P.Hz) / s.P.Az) : s.Len;
                Project(s.P.Hx + s.P.Ax * len, s.P.Hy + s.P.Ay * len, s.P.Hz + s.P.Az * len, out s.TipX, out s.TipY);
                _drawn.Add(s);
            }
            _drawn.Sort(CompareMyriadOrder);
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void MyriadSwordsMesh(StripMesh mesh, ArrayAssets assets, double age, double wheel, double energy, double width, double height)
        {
            ProjectMyriad(age);
            if (age <= ChaseAt) mesh.Begin(width, height);
            if (wheel > 0.01)
            {
                DrawWheelLight(mesh, assets, age, wheel, energy);
                double seal = Smooth((age - Ring2At - 0.5) / 0.9) * (1.0 - Smooth((age - GatherAt) / 0.7));
                if (seal > 0.0)
                {
                    MeshPlane(mesh, assets.GroundDisc(Formation, true, Theme), 865.0, -0.22 * age, -155.0, seal * 0.88);
                    MeshPlane(mesh, assets.Tinted("dageng_arcs", Theme.RunePrimary, White), 1430.0, 0.34 * age, -330.0,
                        seal * Smooth((age - Ring3At) / 1.1));
                }
            }
            bool heartDone = wheel <= 0.01;
            BitmapSource streak = assets.Tinted("streak", Pale(Theme.RunePrimary), Pale(Theme.RunePrimary));
            int from = 0;
            while (from < _drawn.Count)
            {
                int order = _drawn[from].Order;
                int to = from;
                while (to < _drawn.Count && _drawn[to].Order == order) to++;
                if (order > 2 && !heartDone) { DrawWheelHeart(mesh, assets, age, wheel, energy, 0.0); heartDone = true; }
                if (order == 2) DrawNeedles(mesh, assets, age, 1.0 - Smooth((age - GatherAt - 0.5) / 0.45));

                // Light behind swords in flight.
                bool entering = order >= 1 && order <= 3 && age < _lock + 0.40;
                if (order == 4 || entering)
                {
                    mesh.BeginBatch(order == 4 ? assets.Tinted("streak", Theme.RunePrimary, White) : streak, 0.72);
                    for (int i = from; i < to; i++)
                    {
                        if (order == 4) AddVortexTrail(mesh, _drawn[i], age);
                        else AddTrail(mesh, _drawn[i], age);
                    }
                    mesh.EndBatch();
                }
                BitmapSource sheet = null;
                // The far wheel picks up some sky through the blades.
                double alpha = order == -2 ? 0.94 : 1.0;
                for (int i = from; i < to; i++)
                {
                    Drawn s = _drawn[i];
                    double mid = Clamp(s.P.Hz + s.P.Az * s.Len * 0.5, -5000.0, NearLimit);
                    BitmapSource b = assets.Sword(s.Def.Theme.Key, 1.05 * s.Len * _sc * CameraDistance / (CameraDistance - mid) * _pixelScale);
                    if (b != sheet)
                    {
                        if (sheet != null) mesh.EndBatch();
                        sheet = b;
                        mesh.BeginBatch(sheet, alpha);
                    }
                    if (sheet != null) AddSword(mesh, s, age);
                }
                if (sheet != null) mesh.EndBatch();
                from = to;
            }
            if (!heartDone) DrawWheelHeart(mesh, assets, age, wheel, energy, 0.0);
            if (age < 3.0) DrawDarts(mesh, assets, age);
            DrawFlyBy(mesh, assets, age);
            DrawRises(mesh, assets, age);

            if (age <= ChaseAt) DrawEmbers(mesh, assets, age);
        }

        private void AddVortexTrail(StripMesh mesh, Drawn s, double age)
        {
            const int Rows = 9;
            double[] px = _wakeX, py = _wakeY, pw = _wakeW;
            int n = 0;
            for (int i = 0; i < Rows; i++)
            {
                double u = (age - i * 0.030 - s.Def.BreakAt) / s.Def.Travel;
                if (u < 0.0) break;
                double x, y, z;
                VortexPoint(s.Def.Home.Hx, s.Def.Home.Hy, s.Def.Home.Hz, s.Def.Arch, u, out x, out y, out z);
                Rotate(ref x, ref y, ref z);
                if (z > NearLimit) break;
                pw[n] = Project(x, y, z, out px[n], out py[n]);
                n++;
            }
            if (n >= 3) AddStreak(mesh, px, py, pw, n, 0.090 * s.Len * _sc);
        }

        /// <summary>Streaks of sword light rising from below into the vortex.</summary>
#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void DrawRises(StripMesh mesh, ArrayAssets assets, double age)
        {
            const int Rows = 6;
            if (age < GatherAt || age > ForgeAt + 1.2) return;
            double[] px = _wakeX, py = _wakeY, pw = _wakeW;
            Color gold = GoldFor(Formation, Theme);
            for (int c = 0; c < 2; c++)
            {
                mesh.BeginBatch(assets.Tinted("streak", c == 0 ? Theme.RunePrimary : gold, White), 1.0);
                for (int i = 0; i < _rises.Count; i++)
                {
                    Rise r = _rises[i];
                    double u = (age - r.Birth) / r.Life;
                    if (r.Gold != (c == 1) || u <= 0.0 || u >= 1.0) continue;
                    int n = 0;
                    for (; n < Rows; n++)
                    {
                        double x, y, z;
                        VortexPoint(Math.Cos(r.Angle) * r.Radius, r.Y, Math.Sin(r.Angle) * r.Radius * 0.5, 0.0, Math.Max(0.0, u - 0.035 * n), out x, out y, out z);
                        Rotate(ref x, ref y, ref z);
                        if (z > NearLimit) break;
                        pw[n] = Project(x, y, z, out px[n], out py[n]);
                    }
                    if (n < Rows) continue;
                    AddStreak(mesh, px, py, pw, n, 6.0 * r.Size * Math.Min(1.0, 6.0 * Math.Min(u, 1.0 - u)) * _sc);
                }
                mesh.EndBatch();
            }
        }

        private readonly double[] _wakeX = new double[9], _wakeY = new double[9], _wakeW = new double[9];

        private void AddFlyingBlade(StripMesh mesh, BitmapSource sheet, double length, double roll)
        {
            double dx = _wakeX[0] - _wakeX[1], dy = _wakeY[0] - _wakeY[1];
            double d = Math.Max(0.001, Math.Sqrt(dx * dx + dy * dy));
            double len = length * _wakeW[0];
            AddFlatSword(mesh, sheet, _wakeX[0], _wakeY[0], dx / d, dy / d, len, ViewOf(roll), 1.0, len * 1.02);
        }

        // The first flights overtake the viewer. The second salvo flies out from the moving array.
        private void DrawFlyBy(StripMesh mesh, ArrayAssets assets, double age)
        {
            bool inbound = age < 3.1;
            double time = inbound ? age : age - 4.10;
            if (time < 0.0 || time > 3.30) return;
            double H = _screenH, bank = 0.63 * Math.Sin(time * 2.5);
            double[] x = _wakeX, y = _wakeY, w = _wakeW;
            BitmapSource blade = assets.Sword(Theme.Key, 0.54 * H * _pixelScale);
            for (int pass = 0; pass < 2; pass++)
            {
                mesh.BeginBatch(pass == 0 ? assets.Tinted("streak", Theme.RunePrimary, White) : blade, pass == 0 ? 0.82 : 1.0);
                // Paint from back to front. Each rank has its own bank and small offsets in the slipstream.
                for (int j = 0; j < 108; j++)
                {
                    int i = inbound ? j : 107 - j, rank = i % 3;
                    double phase = rank * 2.0944, side = Math.Cos(i * 3.72), lift = Math.Sin(i * 1.93);
                    double u = (time - 0.016 * i - 0.065 * lift) / (inbound ? 1.24 : 1.51);
                    if (u <= 0.0 || u >= 1.0) continue;
                    int rows = pass == 0 ? x.Length : 2;
                    for (int n = 0; n < rows; n++)
                    {
                        double t = Math.Max(0.0, u - n * (pass == 0 ? 0.031 : 0.006));
                        double q = inbound ? 1.0 - t : t;
                        double a = phase + 3.85 * t + bank;
                        double z = 1.0 / (1.0 - 0.82 * q), r = q * (0.185 + side * 0.045);
                        double bend = Math.Sin(q * Math.PI);
                        x[n] = _cx + H * z * (r * Math.Cos(a) + (inbound ? -0.33 : 0.48) * q + 0.11 * bend);
                        y[n] = _cy + H * z * (r * Math.Sin(a) + (inbound ? 0.19 : -0.085) * q + 0.04 * lift * q - 0.115 * bend);
                        w[n] = z * (0.94 + 0.23 * side);
                    }
                    double grow = Smooth(u * 10.0) * Smooth((1.0 - u) * 8.0);
                    if (pass == 0) AddStreak(mesh, x, y, w, rows, 0.010 * H * grow);
                    else AddFlyingBlade(mesh, blade, H * 0.113 * grow, 0.85 * Math.Sin(5.0 * u + i));
                }
                mesh.EndBatch();
            }
        }

        /// <summary>The pommel is at (x, y). The tail cut is in sword lengths and dMax is in screen units.</summary>
        private void AddFlatSword(StripMesh mesh, BitmapSource sheet, double x, double y, double dx, double dy, double len,
            int view, double light, double dMax, double tail = -0.03)
        {
            const int Rows = 8;
            double dMin = tail * len;
            dMax = Math.Min(dMax, 1.02 * len);
            if (sheet == null || dMax <= dMin) return;
            double u0 = (view + 0.004) / ArrayAssets.RollFrames, u1 = (view + 0.996) / ArrayAssets.RollFrames, hw = ArrayAssets.SwordHalfWidth * len;
            for (int i = 0; i < Rows; i++)
            {
                double d = dMax + (dMin - dMax) * i / (Rows - 1), v = (1.02 - d / len) / 1.05;
                mesh.AddRow(i == 0, x + dx * d, y + dy * d, dy * hw, -dx * hw, new Point(u0, v), new Point(u1, v), light);
            }
        }

        private static int ViewOf(double roll)
        {
            int view = (int)Math.Round(roll / Math.PI * ArrayAssets.RollFrames) % ArrayAssets.RollFrames;
            return view < 0 ? view + ArrayAssets.RollFrames : view;
        }

        private double RingAngle(int i, double t)
        {
            return _axis + (i / (double)WheelCount - 0.5) * 2 * Math.PI + 1.3 * (t - RingAt - 0.58);
        }

        private static void FlatSprite(StripMesh mesh, BitmapSource bmp, double x, double y, double radius, double angle, double opacity)
        {
            double c = Math.Cos(angle) * radius, s = Math.Sin(angle) * radius;
            mesh.BeginBatch(bmp, opacity);
            mesh.AddRow(true, x + s, y - c, c, s, new Point(0, 0), new Point(1, 0));
            mesh.AddRow(false, x - s, y + c, c, s, new Point(0, 1), new Point(1, 1));
            mesh.EndBatch();
        }

        // The giant texture spans -0.02 to 1.03 sword lengths, measured back from the tip.
        private static double FusionDistance(double front) { return 1.03 - 1.05 * front; }

        // Return the bank angle while each sword moves from the wheel to its slot.
        private double AssemblyPose(int i, ArrayAssets.GiantSlot slot, double t, double front,
            out double x, out double y, out double angle, out double len)
        {
            double lockIn = Smooth((t - RingAt - 0.20 - 0.39 * (1 - slot.FromTip)) / 0.91);
            double lift = Math.Sin(Math.PI * lockIn);
            // Use the same side of the wheel for the whole turn, even across the angle wrap.
            double start = RingAngle(i, t), mid = RingAngle(i, RingAt + 0.58);
            double turn = _axis + slot.Angle - mid;
            angle = start + lockIn * (mid + Math.Atan2(Math.Sin(turn), Math.Cos(turn)) - start);
            double compress = Smooth((front - (1 - slot.FromTip) + 0.21) / 0.21);
            double side = _length * slot.Side * (1 - (slot.Angle == 0 ? 0.35 : 0.08) * compress);
            double dx = Math.Cos(_axis), dy = Math.Sin(_axis), along = _length * slot.FromTip;
            double wheel = RecallLength * _recallSize;
            double bank = Math.Sin(mid - _axis);
            len = (wheel + (_length * slot.Length - wheel) * lockIn) * (1 + 0.1 * lift * Math.Cos(mid - _axis));
            // Pivot around each blade's centre so its hilt does not swing through the next rank.
            double r = _recallSize * RecallRadius + 0.5 * wheel;
            x = _ringX + r * Math.Cos(start);
            y = _ringY + r * Math.Sin(start);
            x += (_tipX - dx * along - dy * side - x) * lockIn;
            y += (_tipY - dy * along + dx * side - y) * lockIn;
            // Leave room for the tips of the guard swords on wide screens.
            double room = Math.Min(Math.Min(x, _screenW - x), Math.Min(y, _screenH - y)) - 0.54 * len;
            double arc = 0.11 * _recallSize * bank * lift * Smooth(room / (0.19 * _recallSize));
            x -= dy * arc + Math.Cos(angle) * len * 0.5;
            y += dx * arc - Math.Sin(angle) * len * 0.5;
            return 1.29 * lift * bank;
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void DrawAssembly(StripMesh mesh, ArrayAssets assets, double age, double front)
        {
            double H = Math.Min(_screenH, _screenW);
            ArrayAssets.GiantSlot[] slots = assets.GiantSlots(Theme.Key);
            BitmapSource sheet = assets.Sword(Theme.Key, 0.22 * H * _pixelScale);
            BitmapSource current = Theme.Key == "qingming" ? assets.Tinted("streak", GoldFor(Formation, Theme), White) : null;
            double seam = FusionDistance(front);
            for (int pass = 0; pass < (current == null ? 2 : 3); pass++)
            {
                if (pass == 0) mesh.BeginBatch(assets.Tinted("streak", Theme.RunePrimary, White), 0.76);
                else if (pass == 1) mesh.BeginBatch(sheet, 1);
                else mesh.BeginBatch(current, 0.98 * Smooth((age - RingAt) / 0.25));
                for (int i = 0; i < slots.Length; i++)
                {
                    ArrayAssets.GiantSlot slot = slots[i];
                    // Cut the lengthwise swords at the moving seam. The guard folds in from both sides.
                    double cut = seam + 0.68 * Math.Abs(slot.Side);
                    double tail = slot.Angle == 0 ? Math.Max(-0.03, 0.5 + (slot.FromTip - cut) / slot.Length) : -0.03;
                    double keep = slot.Angle == 0 ? 1 : Smooth((seam - slot.FromTip + 0.044) / 0.076);
                    if (tail >= 1.02 || keep <= 0) continue;
                    double angle, len;
                    double roll = AssemblyPose(i, slot, age, front, out _wakeX[0], out _wakeY[0], out angle, out len);
                    len *= keep;
                    double dx = Math.Cos(angle), dy = Math.Sin(angle);
                    if (pass == 0)
                    {
                        double x = _wakeX[0], y = _wakeY[0], w = len * 0.12 * Smooth((age - RingAt) / 0.35);
                        mesh.AddRow(true, x + dx * len, y + dy * len, -dy * w, dx * w, new Point(0.97, 0), new Point(0.97, 1));
                        double back = front == 0 ? -0.22 : tail;
                        mesh.AddRow(false, x + dx * len * back, y + dy * len * back, -dy * w, dx * w, new Point(0.01, 0), new Point(0.01, 1));
                        if (age >= FuseAt) continue;
                        for (int j = 1; j < _wakeX.Length; j++)
                        {
                            double a, l;
                            AssemblyPose(i, slot, Math.Max(RingAt, age - j * 0.024), front, out _wakeX[j], out _wakeY[j], out a, out l);
                        }
                        for (int j = 0; j < _wakeW.Length; j++) _wakeW[j] = 1;
                        AddStreak(mesh, _wakeX, _wakeY, _wakeW, _wakeX.Length, 0.15 * len);
                    }
                    else if (pass == 1)
                        AddFlatSword(mesh, sheet, _wakeX[0], _wakeY[0], dx, dy, len, ViewOf(roll), 1, len * 1.02, tail);
                    else
                    {
                        // A pulse crosses each rank before it joins the giant.
                        double phase = (age - RingAt) * 1.54 + slot.FromTip + 2.6 * Math.Abs(slot.Side);
                        double pulse = 1 - 2.7 * Math.Abs(phase - Math.Round(phase));
                        double w = Math.Max(pulse, 1 - Math.Abs(seam - slot.FromTip) / 0.20);
                        double start = Math.Max(tail, 0.245), span = len * (0.99 - start);
                        if (w > 0 && span > 2)
                            GoldArc(mesh, _wakeX[0] + dx * len * start, _wakeY[0] + dy * len * start,
                                dx * span, dy * span, len * 0.052 * w, (int)(age * 12) + i * 307, false, false);
                    }
                }
                mesh.EndBatch();
            }
        }

        // Project the nine bamboo nodes through the same pitched camera as the baked giant.
        private static double BambooDistance(int node)
        {
            double u = 0.728 - node * 0.077;
            double tilt = Math.Sin(22 * Math.PI / 180);
            return u * (2.4 - tilt) / (2.4 - u * tilt);
        }

        // Both passes use the same path so the broad glow follows the narrow core.
        private static void GoldArc(StripMesh mesh, double x0, double y0, double dx, double dy,
            double width, int seed, bool fork, bool glow)
        {
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1.0) return;
            double nx = -dy / len, ny = dx / len;
            double bend = (HashInt(seed) % 2001 - 1000) * 0.00081;
            int steps = Math.Max(4, Math.Min(18, (int)(len / 4)));
            for (int i = 0; i <= steps; i++)
            {
                double t = i / (double)steps;
                int h = HashInt(seed + 79 * i);
                double ripple = 0.38 * Math.Sin(11 * t + seed % 53) + (h % 2001 - 1000) * 0.00043;
                double offset = (fork ? Math.Max(len * 0.10, width) : width) * (bend + ripple) * Math.Sin(Math.PI * t);
                double x = x0 + dx * t + nx * offset, y = y0 + dy * t + ny * offset;
                double w = width * (glow ? 4.1 : 1) * (fork ? 1 - t : 1) * (0.79 + 0.003 * (h % 139));
                double u = (glow ? 0.66 : 0.90) + 0.046 * (i % 2) + 0.038 * (h / 2048 % 97) / 96;
                mesh.AddRow(i == 0, x, y, nx * w, ny * w, new Point(u, 0), new Point(u, 1));
            }
        }

        // Keep both contacts on the moving swords. Most of the bend persists for the
        // lifetime of the channel, while the smaller kinks change with each flash.
        private static void ArcBridge(StripMesh mesh, double x, double y, double dx, double dy,
            double bow, double width, int seed, int tick, bool glow)
        {
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 3 || width < 0.35) return;
            double nx = -dy / len, ny = dx / len;
            double branchX = 0, branchY = 0;
            // Keep the bend indices stable while the endpoints move.
            const int steps = 48;
            double prevX = x, prevY = y, oldX = x, oldY = y;
            int split = steps * (3 + seed % 5) / 10;
            for (int k = 0; k <= steps + 1; k++)
            {
                double u = Math.Min(1, k / (double)steps);
                int h = HashInt(seed + 197 * k);
                double broad = 0.145 * Math.Sin(u * 13 + seed % 47) + 0.115 * Math.Sin(u * 29 + seed % 19);
                double fine = (h % 139 - 69) * 0.00121 + (HashInt(h + tick) % 113 - 56) * 0.00067;
                double offset = bow * Math.Sin(Math.PI * u) * (1 + broad + fine);
                double f = u + 0.087 * (h / 153 % 9 - 4) / steps * Math.Sin(Math.PI * u);
                double px = x + dx * f + nx * offset, py = y + dy * f + ny * offset;
                if (k == split) { branchX = px; branchY = py; }
                if (k == 0) continue;
                // Rotate the bright core with the local tangent so steep bends stay connected.
                double tx = px - oldX, ty = py - oldY, norm = Math.Sqrt(tx * tx + ty * ty);
                double w = width * (0.70 + 0.0054 * (h % 131)) * (glow ? 4.9 : 1);
                // A constant U collapses the UV triangle and Skia drops it.
                double at = (glow ? 0.73 : 0.94) + 0.04 * (k % 2);
                double hx = glow ? nx : -ty / norm, hy = glow ? ny : tx / norm;
                mesh.AddRow(k == 1, prevX, prevY, hx * w, hy * w, new Point(at, 0), new Point(at, 1));
                oldX = prevX; oldY = prevY; prevX = px; prevY = py;
            }
            double reach = bow * (0.29 + 0.003 * (seed / 7 % 119));
            double fx = dx * 0.34 + nx * reach, fy = dy * 0.34 + ny * reach;
            GoldArc(mesh, branchX, branchY, fx, fy, width * 0.72, seed + tick, true, glow);
            GoldArc(mesh, branchX, branchY, fx * 0.17 + nx * reach, fy * 0.17 + ny * reach,
                width * 0.51, seed + 27, true, glow);
        }

        private void DrawConvergence(StripMesh mesh, ArrayAssets assets, double age)
        {
            double lockIn = Smooth((age - 16.06) / 0.58);
            double power = Smooth((age - RingAt) / 0.33) * (1 - Smooth((age - ImpactAt) / 0.40));
            if (power <= 0) return;

            ArrayAssets.GiantSlot[] slots = assets.GiantSlots(Theme.Key);
            BitmapSource light = assets.Tinted("streak", GoldFor(Formation, Theme), White);
            int tick = (int)(age * 15);
            double dx = _length * Math.Cos(_axis), dy = _length * Math.Sin(_axis);
            double strike = Smooth((age - 18.23) / 0.42);
            double crest = FuseAt + FuseDuration;
            double surge = 1.17 - 0.48 * Smooth((age - crest) / 0.30)
                + 0.64 * Pulse(age, crest, 0.31) + 0.92 * strike;
            for (int pass = 0; pass < 2; pass++)
            {
                bool glow = pass == 0;
                mesh.BeginBatch(light, power * (glow ? 0.74 : 1));
                // Connect adjacent groups as they leave the wheel.
                if (lockIn < 1)
                {
                    for (int j = 0; j < 12; j++)
                    {
                        double phase = (age - RingAt) * 3.2 + j * 0.62;
                        int seed = HashInt((int)phase * 479 + j * 173);
                        int a = (j * 6 + seed % 6) % slots.Length, b = (a + 3 + seed % 4) % slots.Length;
                        double x, y, bx, by, angle, len;
                        AssemblyPose(a, slots[a], age, 0, out x, out y, out angle, out len);
                        x += len * Math.Cos(angle); y += len * Math.Sin(angle);
                        AssemblyPose(b, slots[b], age, 0, out bx, out by, out angle, out len);
                        bx += len * Math.Cos(angle); by += len * Math.Sin(angle);
                        double width = (1 - lockIn) * _recallSize * 0.0073 * Math.Sin(Math.PI * (phase % 1));
                        ArcBridge(mesh, x, y, bx - x, by - y, -0.054 * _recallSize, width, seed, tick, glow);
                    }
                }
                // Once the ranks line up, leap between the projected bamboo nodes.
                if (lockIn > 0)
                {
                    for (int j = 0; j < 8; j++)
                    {
                        double phase = (age - 16.06) * 2.58 + j * 0.371;
                        int seed = HashInt(j * 379 + (int)phase * 613);
                        int node = (j / 2) * 2 + seed / 29 % 2;
                        double start = node == 0 ? 0.733 : BambooDistance(node - 1);
                        double end = node >= 6 ? 0.016 : BambooDistance(Math.Min(8, node + 2 + seed % 4));
                        double flash = Math.Sin(Math.PI * (phase % 1));
                        double bow = (j % 2 == 0 ? 1 : -1) * _length * (0.048 + 0.00069 * (seed % 123));
                        if (_age > 17.77) bow *= 1 - 0.72 * Step(_age, 17.77, 17.902);
                        double width = 0.0066 * _length * flash * lockIn * surge;
                        ArcBridge(mesh, _tipX - dx * start, _tipY - dy * start, dx * (start - end), dy * (start - end),
                            bow * (0.76 + 0.33 * flash + 0.23 * strike), width, seed, tick, glow);
                    }
                }
                // Two currents feed the guard until the hilt has finished forming.
                double feed = lockIn * (1 - Smooth((age - FuseAt - 0.17) / 0.31));
                if (feed > 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double phase = age * 3.6 + side * 0.13;
                        double width = 0.0069 * _length * feed * Math.Sin(Math.PI * (phase % 1));
                        ArcBridge(mesh, _tipX - dx * 0.98, _tipY - dy * 0.98, dx * 0.247, dy * 0.247,
                            side * _length * 0.051, width, HashInt((int)phase + 57 * side), tick, glow);
                    }
                }
                // The join sends two leaders forward through the remaining blade.
                double front = (age - FuseAt) / FuseDuration;
                if (front > 0 && front < 1)
                {
                    double seam = FusionDistance(front);
                    double width = 0.010 * _length * Math.Sin(Math.PI * front);
                    double reach = Math.Min(0.42, Math.Max(0, seam));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int seed = HashInt(167 + side * 117);
                        ArcBridge(mesh, _tipX - dx * seam, _tipY - dy * seam, dx * reach, dy * reach,
                            side * _length * Math.Min(0.48 * reach, 0.119 + 0.032 * Math.Sin(age * 19 + side)), width, seed, tick, glow);
                    }
                }
                mesh.EndBatch();
            }

            if (lockIn > 0 && age < crest + 0.21)
                DrawFusionLight(mesh, assets, light, age, lockIn, dx, dy);
        }

        private void DrawFusionLight(StripMesh mesh, ArrayAssets assets, BitmapSource light,
            double age, double lockIn, double dx, double dy)
        {
            double crest = FuseAt + FuseDuration, fuse = (age - FuseAt) / FuseDuration;
            double flow = lockIn * (1 - Smooth((age - crest) / 0.14));
            BitmapSource core = assets.Tinted("core", GoldFor(Formation, Theme), White);
            double guard = flow * (0.38 + 0.48 * Pulse(age, FuseAt + 0.22, 0.24));
            FlatSprite(mesh, core, _tipX - dx * 0.733, _tipY - dy * 0.733, 0.120 * _length, _axis, guard);
            double flare = Smooth((age - crest + 0.135) / 0.12) * (1 - Smooth((age - crest) / 0.21));
            if (flare > 0) FlatSprite(mesh, core, _tipX, _tipY, 0.19 * _length, _axis, 0.76 * flare);

            // Keep the inner strands ahead of the join and close to the narrowing tip.
            double from = Math.Min(0.99, FusionDistance(Clamp(fuse, 0, 1)) + 0.04);
            mesh.BeginBatch(light, flow);
            for (int i = 0; flow > 0 && i < 42; i++)
            {
                int h = HashInt(i * 819 + 97);
                double life = ((age - RingAt) * (1.17 + 0.004 * (h % 219)) + i * 0.618) % 1;
                double point = from * (1 - life);
                double side = (h / 251 % 199 - 99) * 0.00051 * Math.Min(1, point / 0.14);
                double tail = Math.Min(from - point, 0.118 + (h % 119) * 0.0018);
                double w = (0.0036 + 0.000064 * (h % 103)) * Math.Sin(life * Math.PI);
                double x = _tipX - dx * point - dy * side, y = _tipY - dy * point + dx * side;
                mesh.AddRow(true, x, y, -dy * w, dx * w, new Point(0.97, 0), new Point(0.97, 1));
                mesh.AddRow(false, x - dx * tail, y - dy * tail, 0, 0, new Point(0.12, 0), new Point(0.12, 1));
            }
            mesh.EndBatch();

            // Each spark follows its own launch point as the join moves on.
            if (fuse < 0 || fuse > 1.25) return;
            mesh.BeginBatch(light, 0.98);
            for (int i = 0; i < 80; i++)
            {
                int h = HashInt(i * 911 + 157);
                double life = (i * 0.618 + fuse * 4.0) % 1;
                double birth = fuse - life * 0.25;
                if (birth < 0 || birth >= 1) continue;
                double side = (h % 257 - 128) * 0.0012;
                double back = 0.017 + (h / 271 % 133) * 0.00089;
                double vx = -dx * back - dy * side, vy = -dy * back + dx * side;
                double at = FusionDistance(birth);
                double x = _tipX - dx * at + vx * life, y = _tipY - dy * at + vy * life;
                double r = (0.0012 + 0.000031 * (h % 125)) * Math.Sin(life * Math.PI);
                double stretch = 0.05 + (h % 99) * 0.0016;
                mesh.AddRow(true, x, y, -dy * r, dx * r, new Point(0.97, 0), new Point(0.97, 1));
                mesh.AddRow(false, x - vx * stretch, y - vy * stretch, 0, 0, new Point(0.22, 0), new Point(0.22, 1));
            }
            mesh.EndBatch();
        }

        private void DrawGoldenThunder(StripMesh mesh, ArrayAssets assets, double age, double front)
        {
            double power = Smooth((front - 0.14) / 0.19) * (1 - Smooth((age - BurstAt) / 0.14));
            if (power <= 0) return;
            // Follow the fusion seam, then send brighter pulses from the guard to the point.
            double head = Math.Max(0, FusionDistance(front));
            double dx = _length * Math.Cos(_axis), dy = _length * Math.Sin(_axis);
            // Two pulses cross the finished blade. The second reaches the tip at contact.
            double flight = (age - FuseAt - FuseDuration) / (ImpactAt - FuseAt - FuseDuration);
            double wave = front < 1 ? head : flight < 1 ? 0.75 * (1 - (2 * flight) % 1) : 0;
            double strike = Smooth((age - ImpactAt + 0.37) / 0.37);
            int tick = (int)(age * 12);
            Color gold = GoldFor(Formation, Theme);
            BitmapSource light = assets.Tinted("streak", gold, White);
            for (int pass = 0; pass < 2; pass++)
            {
                bool glow = pass == 0;
                mesh.BeginBatch(light, power * (glow ? 0.55 + 0.26 * strike : 1.0));
                if (head < 0.77)
                    GoldArc(mesh, _tipX - 0.77 * dx, _tipY - 0.77 * dy, -0.185 * dx, -0.185 * dy,
                        0.0046 * _length, tick * 2017, true, glow);
                double start = 0.713;
                for (int j = 0; j <= 9 && start > head; j++)
                {
                    double end = j == 9 ? 0.012 : BambooDistance(j);
                    double charge = Math.Max(0, 1 - Math.Abs(wave - end) / 0.14);
                    int seed = tick * 307 + j * 977;
                    double w = _length * (0.0067 + 0.0045 * charge + 0.0027 * strike + 0.0015 * Math.Sin(age * 31 + j * 5));
                    double span = start - Math.Max(head, end);
                    GoldArc(mesh, _tipX - dx * start, _tipY - dy * start, dx * span, dy * span, w, seed, false, glow);
                    // Keep the root fixed while the branch grows, splits and fades.
                    double phase = age * 3.6 + j * 0.618;
                    double life = phase % 1;
                    int h = HashInt((int)phase * 487 + j * 361);
                    if (j < 9 && end > head + 0.015 && (h % 3 != 0 || charge > 0.42))
                    {
                        double grow = EaseOut(life / 0.42);
                        double side = ((h & 16) == 0 ? 1 : -1) * grow * (0.048 + 0.00065 * (h / 97 % 119));
                        double reach = Math.Min(end - head, 0.044 + (h / 271 % 83) * 0.00095) * grow;
                        double fx = dx * reach - dy * side, fy = dy * reach + dx * side;
                        double x = _tipX - dx * end, y = _tipY - dy * end;
                        double radius = w * (0.55 + 0.4 * charge) * (1 - Smooth((life - 0.52) / 0.48));
                        GoldArc(mesh, x, y, fx * 0.49, fy * 0.49, radius, h, false, glow);
                        x += fx * 0.49; y += fy * 0.49;
                        GoldArc(mesh, x, y, fx * 0.51, fy * 0.51, radius * 0.87, h + tick, true, glow);
                        GoldArc(mesh, x, y, 0.14 * fx + 0.27 * fy, 0.14 * fy - 0.27 * fx, radius * 0.56, h + 11, true, glow);
                    }
                    // The leading edge of the pulse curls over the raised joint.
                    if (charge > 0.45 && j < 9 && end > head)
                    {
                        for (int i = -6; i <= 6; i++)
                        {
                            double side = i * 0.0026, crown = Math.Cos(i * 0.245);
                            double at = end - 0.004 * crown, r = 0.0041 * crown * charge * (glow ? 3 : 1);
                            double u = (glow ? 0.64 : 0.94) + 0.04 * (i & 1);
                            mesh.AddRow(i == -6, _tipX - dx * at - dy * side, _tipY - dy * at + dx * side,
                                dx * r, dy * r, new Point(u, 0), new Point(u, 1));
                        }
                    }
                    start = end;
                }
                mesh.EndBatch();
            }
            double d = Math.Max(head, wave);
            if (d > 0.71 || age > BurstAt) return;
            // Sparks drift away from the passing wave, on the already formed side of the blade.
            mesh.BeginBatch(light, power * 0.93);
            for (int i = 0; i < 28; i++)
            {
                double life = (age * 4.8 + i * 0.618) % 1;
                double side = life * (0.006 + (0.049 + 0.024 * strike) * Math.Sin(i * 2.4 + 0.8));
                double at = d + (0.07 + 0.048 * Math.Cos(i * 2.1)) * life;
                if (at > 0.71) continue;
                double x = _tipX - dx * at - dy * side, y = _tipY - dy * at + dx * side;
                double r = 0.0042 * Math.Sin(Math.PI * life);
                mesh.AddRow(true, x, y, -dy * r, dx * r, new Point(0.97, 0), new Point(0.97, 1));
                mesh.AddRow(false, x - dx * r, y - dy * r, 0, 0, new Point(0.35, 0), new Point(0.35, 1));
            }
            mesh.EndBatch();
            FlatSprite(mesh, assets.Tinted("core", gold, White), _tipX - dx * d, _tipY - dy * d,
                0.045 * _length, _axis, power * 0.74);
        }

        private void DrawPiercer(StripMesh mesh, ArrayAssets assets, double age)
        {
            double H = Math.Min(_screenW, _screenH), dx = Math.Cos(_axis), dy = Math.Sin(_axis);
            double front = Clamp((age - FuseAt) / FuseDuration, 0, 1);
            if (front < 1) DrawAssembly(mesh, assets, age, front);
            double remnant = 1 - Smooth((age - 17.77) / 0.156);
            if (Theme.Key == "qingming" && remnant > 0)
            {
                mesh.Gain = remnant;
                DrawConvergence(mesh, assets, Math.Min(age, 17.77));
                mesh.Gain = 1;
            }
            if (age <= FuseAt) return;
            BitmapSource[] views = assets.Giant(Theme.Key);
            if (views == null) return;
            double roll = 0.19 * (1 - Smooth((age - 17.62) / 0.60));
            double broad = Math.Cos(roll);
            BitmapSource sword = views[(int)Math.Round(roll * 2 / Math.PI * (ArrayAssets.GiantFrames - 1))];
            for (int pass = 0; pass < 2; pass++)
            {
                bool solid = pass == 1;
                BitmapSource img = solid ? sword : assets.Tinted("giant_" + Theme.Key + "_halo", Theme.RunePrimary, White);
                if (img == null) continue;
                double span = 1.05 * _length * img.PixelHeight * (solid ? 1.0 : 2.0) / sword.PixelHeight;
                double hw = 0.5 * span * img.PixelWidth / img.PixelHeight * (solid ? 1.0 : broad);
                // The halo has extra padding. Cutting it at the blade UV would leave a hard band.
                double first = solid ? 1 - front : 0;
                mesh.BeginBatch(img, solid ? 1 : 0.74 * Smooth(front));
                // Reveal the spine first and the bevels just behind it, without stretching the texture.
                double slope = first > 0 ? Math.Min(0.15, 2 * first) : 0;
                int rows = slope > 0 && front > slope ? 3 : 2;
                for (int j = 0; j < rows; j++)
                {
                    double v = j == 0 ? first : j == rows - 1 ? 1.0 : first + slope;
                    double width = slope > 0 ? Math.Min(1, (v - first) / slope) : 1;
                    double u = 0.5 * width;
                    double dist = (v - 0.5) * span + 0.505 * _length;
                    mesh.AddRow(j == 0, _tipX - dx * dist, _tipY - dy * dist, -dy * hw * width, dx * hw * width,
                        new Point(0.5 - u, v), new Point(0.5 + u, v));
                }
                mesh.EndBatch();
            }
            if (Theme.Key == "qingming" && remnant > 0)
            {
                // Let the last discharge fade on the blade without starting a fresh arc.
                double time = Math.Min(age, 17.77);
                mesh.Gain = remnant;
                DrawGoldenThunder(mesh, assets, time, front);
                mesh.Gain = 1;
            }
            if (front < 1)
            {
                double dist = _length * FusionDistance(front);
                double x = _tipX - dx * dist, y = _tipY - dy * dist;
                double light = Smooth(front / 0.10) * Smooth((1 - front) / 0.08);
                FlatSprite(mesh, assets.Tinted("core", Theme.RunePrimary, White), x, y, 0.14 * H, _axis, 0.42 * light);
                FlatSprite(mesh, assets.Tinted("spark", GoldFor(Formation, Theme), White), x, y, 0.173 * H, _axis, 0.91 * light);
            }
        }

        // Keep the same sparks in view as the hot air rises, then drive them out with the pressure wave.
        private void DrawEmbers(StripMesh mesh, ArrayAssets assets, double age)
        {
            double H = _screenH, W = _screenW, t = age - 13.45;
            double flare = Pulse(t, 0, 0.57);
            double fade = Smooth(age / 0.5) * Smooth((Duration - age) / 0.9);
            mesh.BeginBatch(assets.Tinted("streak", GoldFor(Formation, Theme), White), fade);
            for (int i = 0; i < 540; i++)
            {
                int h = HashInt(i * 739 + 325);
                double speed = 0.12 + (h % 997) * 0.00035;
                double phase = age * speed * 0.55 + (h / 997 % 991) / 991.0;
                double life = phase - Math.Floor(phase);
                double x = (h / 7 % 1009) / 1009.0 - 0.5, y = 0.50 - life;
                x += 0.045 * Math.Cos(6.0 * life + i);
                double gust = Math.Max(0.0, t) * speed * 4.0 * (1 - Smooth((t - 0.16) / 1.3));
                double px = _cx + x * W * (1.0 + gust), py = _cy + H * (y + (y + 0.11) * gust);
                double size = H * (0.002 + speed * speed * 0.025) * Math.Sin(life * Math.PI);
                double dx = H * speed * (0.014 * Math.Sin(6.0 * life + i) - 0.28 * x * flare);
                double dy = H * speed * (0.025 - 0.23 * y * flare);
                mesh.AddRow(true, px, py, size, 0, new Point(0.99, 0), new Point(0.99, 1));
                mesh.AddRow(false, px + dx * 0.33, py + dy * 0.33, size, 0, new Point(0.66, 0), new Point(0.66, 1));
                mesh.AddRow(false, px + dx, py + dy, size, 0, new Point(0, 0), new Point(0, 1));
            }
            mesh.EndBatch();
        }

        // ------------------------------------------------------------------------- light

        /// <summary>A texture lying on the ground: a circle seen at a flat angle.</summary>
        private static void DrawGround(DrawingContext dc, BitmapSource bmp, double x, double y, double radius, double angle, double flat, double opacity)
        {
            if (radius <= 1.0) return;
            double c = Math.Cos(angle) * radius, s = Math.Sin(angle) * radius;
            DrawSprite(dc, bmp, new Matrix(c, s * flat, -s, c * flat, x, y), opacity);
        }

        /// <summary>A texture stretched to an upright ellipse.</summary>
        private static void DrawGlow(DrawingContext dc, BitmapSource bmp, double x, double y, double rx, double ry, double opacity)
        {
            DrawSprite(dc, bmp, new Matrix(rx, 0, 0, ry, x, y), opacity);
        }

        /// <summary>Night blue that hides the desktop and thins out beyond the edge of the screen.</summary>
        private static Brush Veil(double strength, double floor = 0, double extent = 1)
        {
            RadialGradientBrush dark = new RadialGradientBrush();
            foreach (double[] stop in new double[][] { new double[] { 0.0, 240 }, new double[] { 0.62, 236 }, new double[] { 0.85, 205 }, new double[] { 1.0, 0 } })
                dark.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(floor + strength * stop[1]), 9, 12, 20), stop[0] / extent));
            dark.Freeze();
            return dark;
        }

        private void MyriadBackdrop(DrawingContext dc, ArrayAssets assets, double age, double wheel)
        {
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            double H = _screenH, W = _screenW;
            double veil = Clamp(age / 0.35, 0.0, 1.0) * Clamp((Duration - age) / 1.1, 0.0, 1.0);
            dc.DrawEllipse(Veil(veil), null, new Point(_cx - _pan, _cy), 1.05 * W, 1.15 * H);
            double pass = Smooth(age / 2.8), arc = Math.Sin(Math.PI * Smooth((age - 3.5) / 4.4));
            double turn = Math.Sin(Math.PI * Smooth((age - 9.25) / 3.10));
            double bank = 0.17 * (1.0 - pass) - 0.12 * arc + 0.21 * turn;
            double bankCos = Math.Cos(bank), bankSin = Math.Sin(bank), px = _cx - _pan;
            double drift = 0.76 * (1.0 - pass) - 0.70 * arc + 0.85 * turn + 0.11 * Math.Sin(age);
            double altitude = H * (-0.08 * (1.0 - pass) + 0.04 * arc - 0.07 * turn);
            // Reserve the projected height of both corners while the camera banks.
            double size = Math.Max(1.12 * H + Math.Abs(bankSin) * W + 2.0 * Math.Abs(altitude), 0.68 * W);
            DrawSprite(dc, assets.Picture("valley"), new Matrix(size * bankCos, size * bankSin, -0.5 * size * bankSin, 0.5 * size * bankCos,
                px - size * 0.11 * drift, _cy + altitude), veil);
            double ridge = size * (1.13 + 0.40 * pass + 0.13 * turn);
            DrawSprite(dc, assets.Picture("cliffs"), new Matrix(ridge * bankCos, ridge * bankSin, -0.5 * ridge * bankSin, 0.5 * ridge * bankCos,
                px - ridge * 0.26 * drift, _cy + altitude - 0.03 * H), veil);
            DrawSprite(dc, Clouds(assets, Theme), new Matrix(size * bankCos, size * bankSin, -0.5 * size * bankSin, 0.5 * size * bankCos,
                px + size * (0.012 * age - 0.14), _cy + altitude), veil * (0.19 + 0.12 * turn));

            BitmapSource rays = assets.Tinted("rays", cPrim, White), goldRays = assets.Tinted("rays", cGold, White);
            if (wheel > 0.01)
            {
                // A new rank lights from its inner rim out to the tips.
                for (int k = 0; k < 3; k++)
                {
                    double begin = k == 0 ? _lock : (k == 1 ? Ring2At : Ring3At);
                    double t = age - begin;
                    if (t < 0.0) continue;
                    double inner = k == 0 ? 335 : (k == 1 ? 860 : 1430);
                    double depth = k == 0 ? -45 : (k == 1 ? -160 : -320);
                    double dir = k == 1 ? 1.0 : -1.0;
                    double r0 = inner + (k == 0 ? 260 : (k == 1 ? 350 : 420)) * EaseOut(t / 1.15);
                    double glow = Smooth(t / 0.4) * (1.0 - Smooth((age - GatherAt) / 0.66));
                    DrawPlane(dc, assets.Tinted("corona", k == 1 ? cGold : cPrim, White), r0 / 0.76,
                        dir * (age * 0.23 + k), depth, glow * (0.50 + 0.40 * Pulse(t, 0.6, 1.0)));
                    DrawPlane(dc, assets.GroundDisc(Formation, true, Theme), (inner - 35.0) / ArrayAssets.DiscFill,
                        -dir * 0.19 * t, depth, glow * 0.65);
                }
                double burst = Pulse(age, 0.25, 0.7) * 0.7 + Pulse(age, _lock - 0.15, 1.1) + Pulse(age, Ring2At, 1.3) + Pulse(age, Ring3At, 1.5);
                double reveal = Smooth((age - Ring2At) / 2.1) * (1.0 - Smooth((age - GatherAt) / 0.8));
                DrawGlow(dc, assets.Tinted("mist", cGold, cGold), _cx - _pan + 0.2 * W, _cy + 0.15 * H, 0.81 * W, 0.42 * H, wheel * 0.15);
                DrawGround(dc, goldRays, _cx, _cy, 0.96 * H, -age * 0.12, 1.0, reveal * 0.46);
                DrawPlane(dc, rays, 1400.0, age * 0.10, WheelZ, wheel * Clamp(0.5 * burst, 0.0, 0.6));
                DrawPlane(dc, goldRays, 1150.0, -age * 0.17 + 0.5, WheelZ, wheel * Clamp(0.6 * burst, 0.0, 0.7));
            }
            DrawShock(dc, assets, (age - _lock + 0.05) / 0.9, 1100.0, cGold, 0.9);
            DrawShock(dc, assets, (age - Ring2At - 0.35) / 0.9, 1700.0, cGold, 0.8);
            DrawShock(dc, assets, (age - Ring3At - 0.45) / 1.0, 2500.0, cPrim, 0.9);

            // Rings of light spin faster as the vortex closes.
            double pull = Smooth((age - GatherAt) / 0.8) * (1.0 - Smooth((age - ForgeAt - 0.45) / 0.5)) * veil;
            if (pull > 0.01)
            {
                double shrink = 1.0 - 0.6 * Smooth((age - GatherAt) / 2.8), s = age - GatherAt;
                BitmapSource arcs = assets.Tinted("dageng_arcs", cPrim, White), goldArcs = assets.Tinted("dageng_arcs", cGold, White);
                DrawGround(dc, arcs, _cx, _cy, 0.90 * H * shrink, s * (1.5 + s), 1.0, pull * 0.55);
                DrawGround(dc, goldArcs, _cx, _cy, 0.62 * H * shrink, -s * (2.0 + 1.2 * s), 1.0, pull * 0.65);
                DrawGlow(dc, assets.Tinted("mist", cPrim, cPrim), _cx, _cy, 0.75 * H * shrink, 0.75 * H * shrink, pull * 0.5);
            }
        }

        private void MyriadForeground(DrawingContext dc, ArrayAssets assets, double age, double wheel, double energy)
        {
            Color cPrim = Theme.RunePrimary, cGold = GoldFor(Formation, Theme);
            double H = _screenH;
            BitmapSource core = assets.Tinted("core", cPrim, White), goldCore = assets.Tinted("core", cGold, White);

            if (wheel > 0.01)
            {
                double hx = 0.0, hy = 0.0, hz = WheelZ, px, py;
                Rotate(ref hx, ref hy, ref hz);
                Project(hx, hy, hz, out px, out py);
                double star = wheel * (1.0 - 0.84 * Smooth((age - _lock - 0.2) / 1.0));
                DrawFlare(dc, core, px, py, 130.0 * (0.6 + 0.4 * energy), 0.0, star * 0.60);
                DrawFlare(dc, assets.Tinted("spark", cGold, White), px, py, 110.0 * (0.6 + 0.4 * energy), age * 0.3, star);
                DrawMotes(dc, assets, age, wheel, 0.0, cPrim, cGold);
            }
            double sparks = Clamp((age - _lock + 0.1) / 0.3, 0.0, 1.0) * (1.0 - Smooth((age - GatherAt) / 0.5));
            if (sparks > 0.02) DrawLightning(dc, assets, age, sparks, 0.0, cGold);

            // The swords melt into one point of light.
            double gather = Smooth((age - GatherAt - 0.7) / 1.8) * (1.0 - Smooth((age - ForgeAt - 0.1) / 0.6));
            if (gather > 0.01)
            {
                double r = (0.08 + 0.18 * gather) * H * (1.0 + 0.06 * Math.Sin(age * 31.0));
                DrawGlow(dc, core, _cx, _cy - 0.02 * H, r, r, gather);
                DrawGlow(dc, goldCore, _cx, _cy - 0.02 * H, r * 0.5, r * 0.5, gather);
                DrawGround(dc, assets.Tinted("spark", cGold, White), _cx, _cy - 0.02 * H, r * 1.4, age * 0.7, 1.0, gather * 0.9);
            }
            DrawPetals(dc, assets, age, Clamp(age / 0.5, 0.0, 1.0) * Clamp((Duration - age) / 1.2, 0.0, 1.0));

            // Flashes of the earlier acts.
            double flash = 0.30 * Pulse(age, 0.12, 0.35) + 0.38 * Pulse(age, _lock - 0.05, 0.50) + 0.22 * Pulse(age, Ring2At + 0.3, 0.45)
                + 0.28 * Pulse(age, Ring3At + 0.4, 0.55);
            if (flash > 0.02)
            {
                DrawFlare(dc, core, _cx, _cy, 1250.0, 0.0, Clamp(flash, 0.0, 1.0));
                DrawGlow(dc, goldCore, _cx, _cy, 0.7 * H, 0.7 * H, Clamp(flash * 0.8, 0.0, 1.0));
            }
        }

    }

#if !MAC
    internal static class NativeMethods
    {
        public const int WH_MOUSE_LL = 14;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOPMOST = 0x00000008;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int VK_CONTROL = 0x11;
        public const int VK_ESCAPE = 0x1B;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor, rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }

        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        public const uint SPI_SETCURSORS = 0x0057;
        // Undocumented. The size slider in Windows Settings uses it. pvParam is the size in pixels, 32 to 256.
        public const uint SPI_SETCURSORSIZE = 0x2029;

        public static List<MonitorInfoData> GetMonitors()
        {
            List<MonitorInfoData> list = new List<MonitorInfoData>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data)
            {
                MONITORINFOEX mi = new MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                if (GetMonitorInfo(hMon, ref mi))
                {
                    uint dx = 96, dy = 96;
                    try { GetDpiForMonitor(hMon, 0, out dx, out dy); } catch { }
                    if (dx == 0) dx = 96; if (dy == 0) dy = 96;
                    MonitorInfoData md = new MonitorInfoData();
                    md.Left = mi.rcMonitor.Left; md.Top = mi.rcMonitor.Top;
                    md.Right = mi.rcMonitor.Right; md.Bottom = mi.rcMonitor.Bottom;
                    // WPF draws every window of this program at the system DPI, also on monitors with a different scale.
                    // Converting with the DPI of the monitor would put the effects in the wrong place there.
                    DpiScale window = VisualTreeHelper.GetDpi(new DrawingVisual());
                    md.DpiX = window.PixelsPerInchX; md.DpiY = window.PixelsPerInchY;
                    md.PointerDpi = dx; md.IsPrimary = (mi.dwFlags & 1) != 0;
                    list.Add(md);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }
    }
#endif

    /// <summary>
    /// DrawingVisual that skips redundant clears.
    /// </summary>
    public class DrawLayer : DrawingVisual
    {
        private bool _isEmpty = true;
        public DrawingContext Open() { _isEmpty = false; return RenderOpen(); }
        public void Clear()
        {
            if (_isEmpty) return;
            using (RenderOpen()) { }
            _isEmpty = true;
        }
    }

    /// <summary>
    /// Cursor trail drawn as one textured triangle strip.
    /// Neighboring rows share vertices, so there are no anti-aliasing seams, and the glow falloff comes from the texture.
    /// Coordinates are window DIPs with Y pointing down.
    /// </summary>
    public class TrailRibbon
    {
        public const int Body = 0, FilamentA = 1, FilamentB = 2;
        // Body half-width including glow, in units of the blade half-width.
        public const double BodyExtent = 3.9;

        // Texture: U = tail to head, V = center line to edge. One horizontal band per strip kind.
        private const int TexW = 256, TexH = 192;
        private static readonly int[] BandTop = new int[] { 0, 128, 160 };
        // The remaining rows of each band stay transparent, so filtering never reads the neighboring band.
        private static readonly int[] BandRows = new int[] { 120, 24, 24 };
        // Vertex columns on each side of the center line, as fractions of the half-width.
        // Extra body columns hide affine texture distortion where the ribbon tapers fast.
        private static readonly double[][] Columns = new double[][] { new double[] { 0.12, 0.35, 1.0 }, new double[] { 1.0 }, new double[] { 1.0 } };
        private static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        public readonly Viewport3DVisual Visual = new Viewport3DVisual();
        private readonly GeometryModel3D _model = new GeometryModel3D();
        private Point3DCollection _pos;
        private PointCollection _uv;
        private Int32Collection _idx;
        private double _minX, _minY, _maxX, _maxY;

        public TrailRibbon()
        {
            Model3DGroup g = new Model3DGroup();
            g.Children.Add(new AmbientLight(Colors.White)); // white ambient light shows the texture colors unchanged
            g.Children.Add(_model);
            ModelVisual3D mv = new ModelVisual3D();
            mv.Content = g;
            Visual.Children.Add(mv);
            // Set a camera before the first layout. WPF throws a TypeInitializationException if it has to create the default one mid-render.
            SetView(0, 0, 1, 1);
        }

        private void SetView(double x, double y, double w, double h)
        {
            OrthographicCamera cam = new OrthographicCamera(new Point3D(x + w * 0.5, -(y + h * 0.5), 50.0), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), w);
            cam.NearPlaneDistance = 1.0;
            cam.FarPlaneDistance = 100.0;
            cam.Freeze();
            Visual.Camera = cam;
            Visual.Viewport = new Rect(x, y, w, h);
        }

        public void Begin(SwordTheme th, bool drag, bool useFilamentB)
        {
            string key = th.Key + (drag ? "/drag" : "/move") + (useFilamentB ? "/b" : "");
            Material mat;
            if (!_materials.TryGetValue(key, out mat))
            {
                mat = CreateMaterial(th, drag, useFilamentB);
                _materials[key] = mat;
            }
            if (_model.Material != mat) _model.Material = mat;
            _pos = new Point3DCollection(2048);
            _uv = new PointCollection(2048);
            _idx = new Int32Collection(8192);
            _minX = _minY = double.MaxValue;
            _maxX = _maxY = double.MinValue;
        }

        /// <summary>
        /// Adds one cross-section and joins it to the previous one unless "first" is set.
        /// centerV: 0 = full brightness, 1 = invisible.
        /// </summary>
        public void AddRow(int band, bool first, double x, double y, double nx, double ny, double left, double right, double u, double centerV)
        {
            double tu = (0.5 + u * (TexW - 1)) / TexW;
            double tvC = (BandTop[band] + 0.5 + centerV * (BandRows[band] - 1)) / TexH;
            double tvE = (BandTop[band] + BandRows[band] - 0.5) / TexH;
            int b = _pos.Count;
            // Later rows sit slightly closer to the camera, so self-crossing trails blend in draw order.
            double z = b * 0.0001;
            double[] cols = Columns[band];
            int stride = cols.Length * 2 + 1;
            for (int c = -cols.Length; c <= cols.Length; c++)
            {
                double f = (c == 0) ? 0.0 : cols[Math.Abs(c) - 1];
                double off = (c < 0) ? left * f : -right * f;
                AddVertex(x + nx * off, y + ny * off, z, tu, tvC + (tvE - tvC) * f);
            }
            if (first) return;
            for (int c = 0; c < stride - 1; c++)
            {
                int p0 = b - stride + c, p1 = b + c;
                // Mirror the diagonal around the center line to keep both halves symmetric.
                if (c < cols.Length) { AddTriangle(p0, p0 + 1, p1); AddTriangle(p0 + 1, p1 + 1, p1); }
                else { AddTriangle(p0, p0 + 1, p1 + 1); AddTriangle(p0, p1 + 1, p1); }
            }
        }

        private void AddVertex(double x, double y, double z, double u, double v)
        {
            _pos.Add(new Point3D(x, -y, z));
            _uv.Add(new Point(u, v));
            if (x < _minX) _minX = x;
            if (x > _maxX) _maxX = x;
            if (y < _minY) _minY = y;
            if (y > _maxY) _maxY = y;
        }

        // Sharp turns flip the winding. Back faces are culled, so always emit front faces.
        private void AddTriangle(int a, int b, int c)
        {
            Point3D pa = _pos[a], pb = _pos[b], pc = _pos[c];
            bool ccw = (pb.X - pa.X) * (pc.Y - pa.Y) - (pb.Y - pa.Y) * (pc.X - pa.X) >= 0.0;
            _idx.Add(a); _idx.Add(ccw ? b : c); _idx.Add(ccw ? c : b);
        }

        public void Commit()
        {
            MeshGeometry3D mesh = new MeshGeometry3D();
            mesh.Positions = _pos;
            mesh.TextureCoordinates = _uv;
            mesh.TriangleIndices = _idx;
            mesh.Freeze();
            _model.Geometry = mesh;

            // The viewport covers only the trail, which keeps the repainted area small.
            double x0 = Math.Floor(_minX) - 1.0, y0 = Math.Floor(_minY) - 1.0;
            SetView(x0, y0, Math.Ceiling(_maxX) + 1.0 - x0, Math.Ceiling(_maxY) + 1.0 - y0);
        }

        public void Clear()
        {
            if (_model.Geometry != null) _model.Geometry = null;
        }

        private static double Fall(double d, double edge)
        {
            double t = Math.Max(0.0, Math.Min(1.0, (d - edge * 0.55) / (edge * 0.65)));
            return 1.0 - t * t * (3.0 - 2.0 * t);
        }

        // Source-over blend onto a premultiplied pixel (B, G, R, A in 0..1).
        private static void Over(double[] px, Color c, double a)
        {
            px[0] = px[0] * (1.0 - a) + c.B / 255.0 * a;
            px[1] = px[1] * (1.0 - a) + c.G / 255.0 * a;
            px[2] = px[2] * (1.0 - a) + c.R / 255.0 * a;
            px[3] = px[3] * (1.0 - a) + a;
        }

        private static Material CreateMaterial(SwordTheme th, bool drag, bool useFilamentB)
        {
            byte[] data = new byte[TexW * TexH * 4];
            double[] px = new double[4];
            for (int x = 0; x < TexW; x++)
            {
                double u = x / (double)(TexW - 1);
                double a = Math.Pow(u, 1.12);
                Color haze = SwordTrailEngine.LerpColor(th.HazeStart, th.HazeEnd, u);
                Color bloom = SwordTrailEngine.LerpColor(th.BloomStart, th.BloomEnd, u);
                Color depth = SwordTrailEngine.LerpColor(th.DepthStart, th.DepthEnd, u);
                Color body = (u < 0.62) ? SwordTrailEngine.LerpColor(th.BodyStart, th.BodyMid, u / 0.62) : SwordTrailEngine.LerpColor(th.BodyMid, th.BodyEnd, (u - 0.62) / 0.38);
                Color core = SwordTrailEngine.LerpColor(th.CoreStart, th.CoreEnd, Math.Pow(u, 0.65));
                Color filA = SwordTrailEngine.LerpColor(th.FilamentAStart, th.FilamentAEnd, u);
                Color filB = useFilamentB ? SwordTrailEngine.LerpColor(th.FilamentBStart, th.FilamentBEnd, u) : filA;
                for (int y = 0; y < TexH; y++)
                {
                    int band = (y < BandTop[1]) ? Body : ((y < BandTop[2]) ? FilamentA : FilamentB);
                    double d = (y - BandTop[band]) / (double)(BandRows[band] - 1);
                    px[0] = px[1] = px[2] = px[3] = 0.0;
                    if (d > 1.0) continue;
                    if (band == Body)
                    {
                        d *= BodyExtent;
                        Over(px, haze, a * (drag ? 34.0 : 26.0) / 255.0 * Fall(d, 3.25));
                        Over(px, bloom, a * (drag ? 62.0 : 48.0) / 255.0 * Fall(d, 2.20));
                        Over(px, depth, a * (drag ? 128.0 : 108.0) / 255.0 * Fall(d, 1.42));
                        Over(px, body, a * (drag ? 222.0 : 195.0) / 255.0 * Fall(d, 0.92));
                        Over(px, core, Math.Pow(a, 0.82) * (drag ? 250.0 : 230.0) / 255.0 * Fall(d, 0.34));
                    }
                    else
                    {
                        Color f = (band == FilamentA) ? filA : filB;
                        Over(px, f, 92.0 / 255.0 * Fall(d, 0.80));
                        Over(px, f, 235.0 / 255.0 * Fall(d, 0.28));
                    }
                    int o = (y * TexW + x) * 4;
                    for (int k = 0; k < 4; k++) data[o + k] = (byte)Math.Round(px[k] * 255.0);
                }
            }
            BitmapSource bmp = BitmapSource.Create(TexW, TexH, 96, 96, PixelFormats.Pbgra32, null, data, TexW * 4);
            bmp.Freeze();
            ImageBrush brush = new ImageBrush(bmp);
            brush.ViewportUnits = BrushMappingMode.Absolute; // default units would rescale UVs to the mesh bounds
            brush.Freeze();
            DiffuseMaterial mat = new DiffuseMaterial(brush);
            mat.Freeze();
            return mat;
        }
    }

    /// <summary>
    /// Layers of one overlay, back to front: sword array (3 layers), trail, particles.
    /// </summary>
    public class EffectLayers : ContainerVisual
    {
        public readonly DrawLayer Back = new DrawLayer();
        public readonly StripMesh Swords = new StripMesh();
        public readonly DrawLayer ArrayFront = new DrawLayer();
        public readonly TrailRibbon Ribbon = new TrailRibbon();
        public readonly DrawLayer Front = new DrawLayer();
        public EffectLayers()
        {
            Children.Add(Back);
            Children.Add(Swords.Visual);
            Children.Add(ArrayFront);
            Children.Add(Ribbon.Visual);
            Children.Add(Front);
        }
        public void Clear() { Back.Clear(); Swords.Clear(); ArrayFront.Clear(); Ribbon.Clear(); Front.Clear(); }
    }

#if !MAC
    public class VisualHost : FrameworkElement
    {
        public readonly EffectLayers Layers = new EffectLayers();
        public VisualHost()
        {
            AddVisualChild(Layers);
            AddLogicalChild(Layers);
            IsHitTestVisible = false;
        }
        protected override int VisualChildrenCount { get { return 1; } }
        protected override Visual GetVisualChild(int index) { return Layers; }
    }

    public class TrailOverlayWindow : Window
    {
        public readonly MonitorInfoData Monitor;
        private readonly VisualHost _host;

        public TrailOverlayWindow(MonitorInfoData monitor)
        {
            Monitor = monitor;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;
            Title = "FlyingSwordTrailOverlay";

            double scaleX = 96.0 / monitor.DpiX;
            double scaleY = 96.0 / monitor.DpiY;
            Left = monitor.Left * scaleX;
            Top = monitor.Top * scaleY;
            Width = monitor.Width * scaleX;
            Height = monitor.Height * scaleY;

            _host = new VisualHost();
            Content = _host;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            exStyle |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
            NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, Monitor.Left, Monitor.Top, Monitor.Width, Monitor.Height, NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        public void RenderFrame(SwordTrailEngine engine, double now)
        {
            if (!engine.IntersectsMonitor(Monitor))
            {
                _host.Layers.Clear();
                // A queued WPF frame can keep the array on screen after Esc.
                if (engine.DismissedByEscape) Hide();
                return;
            }
            engine.RenderTo(_host.Layers, Monitor.Left, Monitor.Top, 96.0 / Monitor.DpiX, 96.0 / Monitor.DpiY, Monitor.Width * 96.0 / Monitor.DpiX, Monitor.Height * 96.0 / Monitor.DpiY, now);
            if (!IsVisible) Show();
        }

        public void ClearNow() { _host.Layers.Clear(); }
    }
#endif

    public class SwordTrailEngine
    {
        private readonly object _sync = new object();
        private readonly List<TrailSample> _samples = new List<TrailSample>(256);
        private readonly List<SparkParticle> _particles = new List<SparkParticle>(256);
        private readonly List<ClickRipple> _ripples = new List<ClickRipple>(32);
        private readonly Random _rng = new Random();

        public readonly Dictionary<string, SwordTheme> Themes = SwordTheme.CreateAll();
        public readonly ArrayAssets Assets;
        public readonly CircleGestureDetector CircleDetector = new CircleGestureDetector();
        public readonly SwordArrayEffect ArrayEffect = new SwordArrayEffect();

        public SwordTheme ActiveTheme;
        private ArrayFormation _selectedFormation = ArrayFormation.HeavenCrown;
        public ArrayFormation SelectedFormation
        {
            get { return _selectedFormation; }
            set { _selectedFormation = value; Assets.WarmUp(value, ActiveTheme); }
        }
        public bool Enabled = true;
        public TrailMode Mode = TrailMode.Smart;
        public TrailLengthPreset LengthPreset = TrailLengthPreset.Medium;
        public bool ClickRippleEnabled = true;

        private bool _leftDown, _rightDown;
        private double _lastSampleX = double.NaN, _lastSampleY = double.NaN;
        private double _lastSampleTime, _lastFrameTime, _lastSparkEmitDist, _smoothedSpeed;
        private double _minX, _minY, _maxX, _maxY;
        private bool _hasActiveContent;
        private double _tailOffsetX, _tailOffsetY, _widthScale;

        public bool HasActiveContent { get { return _hasActiveContent; } }

        public SwordTrailEngine(string baseDir)
        {
            ActiveTheme = Themes[DetectCurrentStyleKey()];
            Assets = new ArrayAssets(baseDir);
            Assets.WarmUp(_selectedFormation, ActiveTheme);
            RefreshTailOffset();
        }

        public void SetStyle(string key)
        {
            if (Themes.ContainsKey(key))
            {
                lock (_sync) { ActiveTheme = Themes[key]; }
                Assets.WarmUp(_selectedFormation, ActiveTheme);
            }
        }

        public void RefreshTailOffset()
        {
            double cursorPx = DetectRenderedCursorPx();
            _tailOffsetX = cursorPx * 0.62;
            _tailOffsetY = cursorPx * 0.60;
            // Proportionally thicken the sword-qi ribbon for larger 2x flying swords!
            _widthScale = Clamp(cursorPx / 80.0, 0.85, 1.55);
        }

#if MAC
        public static string DetectCurrentStyleKey() { return Settings.Style; }
        public static int ReadCursorBaseSize() { return Settings.Size; }
        public static double DetectRenderedCursorPx()
        {
            // SwordPointer renders at Settings.Size * 1.25 points; fall back to standard macOS pointer size when disabled.
            return Settings.SwordPointer ? Settings.Size * 1.25 : 28.0;
        }
#else
        public static string DetectCurrentStyleKey()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("Arrow");
                        if (v != null)
                        {
                            string s = v.ToString().ToLowerInvariant();
                            for (int i = 0; i < SwordTheme.AllKeys.Length; i++)
                            {
                                if (s.Contains("\\" + SwordTheme.AllKeys[i] + "\\")) return SwordTheme.AllKeys[i];
                            }
                        }
                    }
                }
            }
            catch { }
            return "qingming";
        }

        public static int ReadCursorBaseSize()
        {
            int baseSize = 32; // Windows default when the value is missing
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("CursorBaseSize");
                        if (v != null)
                        {
                            int sz = Convert.ToInt32(v);
                            if (sz >= 24 && sz <= 256) baseSize = sz;
                        }
                    }
                }
            }
            catch { }
            return baseSize;
        }

        public static double DetectRenderedCursorPx() { return ReadCursorBaseSize() * PointerScale(); }

        /// <summary>Display scale of the primary monitor, 1.25 = 125%. Windows enlarges the pointer by it.</summary>
        public static double PointerScale()
        {
            double dpiScale = 1.0;
            try
            {
                List<MonitorInfoData> mons = NativeMethods.GetMonitors();
                for (int i = 0; i < mons.Count; i++)
                {
                    if (mons[i].IsPrimary) { dpiScale = mons[i].PointerDpi / 96.0; break; }
                }
            }
            catch { }
            return dpiScale;
        }
#endif

        private double GetMaxTrailLife(bool boosted)
        {
            double baseLife = 0.34;
            if (LengthPreset == TrailLengthPreset.Short) baseLife = 0.22;
            else if (LengthPreset == TrailLengthPreset.Long) baseLife = 0.48;
            if (Mode == TrailMode.Turbo) return baseLife * (boosted ? 1.45 : 1.30);
            return boosted ? baseLife * 1.42 : baseLife;
        }

#if !MAC
        // A short Esc press can fit entirely between two slow WPF frames.
        // Only the physics step dismisses an array, so drawing never sees a partial update.
        private Timer _escapeTimer;
        private volatile bool _escapePending;
        internal bool EscapePending { get { return _escapePending; } }
        internal bool DismissedByEscape { get; private set; }

        private void SampleEscape(object state)
        {
            lock (_sync)
            {
                if (ArrayEffect.IsActive && EscapeDown()) _escapePending = true;
            }
        }

        private void StopEscapeSampling()
        {
            if (_escapeTimer != null) _escapeTimer.Dispose();
            _escapeTimer = null;
            _escapePending = false;
        }
#endif

        private static bool EscapeDown()
        {
            return (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0;
        }

        public void TriggerSwordArrayAt(double cx, double cy, double now)
        {
            List<MonitorInfoData> mons = NativeMethods.GetMonitors();
            lock (_sync)
            {
                ArrayEffect.Trigger(cx, cy, now, SelectedFormation, ActiveTheme, Themes, mons);
                NativeMethods.POINT cursor;
                if (SelectedFormation == ArrayFormation.MyriadSwords && NativeMethods.GetCursorPos(out cursor))
                {
                    ArrayEffect.PointerX = cursor.X;
                    ArrayEffect.PointerY = cursor.Y;
                }
#if !MAC
                _escapePending = false;
                if (_escapeTimer == null) _escapeTimer = new Timer(SampleEscape, null, 0, 12);
#endif
            }
        }

        public void OnMouseMove(int x, int y, double now)
        {
            bool triggerArray = false;
            double trigX = x, trigY = y;

            lock (_sync)
            {
                ArrayEffect.PointerX = x; ArrayEffect.PointerY = y;
                // Feed the 3-circles-in-3s gesture detector only during freehand (no mouse buttons held) motion,
                // and honor the optional RequireCtrl modifier guard to prevent accidental triggers while working/drawing/gaming.
                if (CircleDetector.Enabled && !ArrayEffect.IsActive)
                {
                    bool blocked = _leftDown || _rightDown;
                    if (!blocked && CircleDetector.RequireCtrl)
                    {
                        blocked = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) == 0;
                    }
                    if (blocked) CircleDetector.Reset();
                    else triggerArray = CircleDetector.AddPoint(x, y, now, out trigX, out trigY);
                }
            }

            if (triggerArray)
            {
                TriggerSwordArrayAt(trigX, trigY, now);
            }

            if (!Enabled) return;

            lock (_sync)
            {
                bool isDrag = _leftDown || _rightDown;
                if (Mode == TrailMode.DragOnly && !isDrag)
                {
                    _lastSampleX = x; _lastSampleY = y; _lastSampleTime = now;
                    return;
                }
                if (double.IsNaN(_lastSampleX))
                {
                    _lastSampleX = x; _lastSampleY = y; _lastSampleTime = now;
                    return;
                }

                double dx = x - _lastSampleX;
                double dy = y - _lastSampleY;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 2.2) return;

                double dt = Math.Max(0.001, now - _lastSampleTime);
                if (dt > 0.22 && _samples.Count > 0 && dist > 450 && dt > 0.35) _samples.Clear();

                double instSpeed = Math.Min(7500.0, dist / dt);
                _smoothedSpeed = _smoothedSpeed * 0.65 + instSpeed * 0.35;
                double speedFactor = Clamp((_smoothedSpeed - 450.0) / 2200.0, 0.0, 1.0);

                double intensity;
                if (Mode == TrailMode.Turbo)
                    intensity = isDrag ? (1.95 + 0.35 * speedFactor) : (1.55 + 0.45 * speedFactor);
                else if (Mode == TrailMode.DragOnly)
                    intensity = 1.85 + 0.40 * speedFactor;
                else
                    intensity = isDrag ? (1.75 + 0.45 * speedFactor) : (0.85 + 0.80 * speedFactor);

                double emitX = x + _tailOffsetX;
                double emitY = y + _tailOffsetY;

                TrailSample s = new TrailSample();
                s.X = emitX; s.Y = emitY; s.Time = now;
                s.Intensity = intensity; s.Speed = _smoothedSpeed;
                s.IsDrag = isDrag || (Mode == TrailMode.Turbo);
                _samples.Add(s);
                // 1000 Hz mice add up to ~700 samples within the longest trail life. A lower cap cuts their trail short.
                if (_samples.Count > 700) _samples.RemoveRange(0, _samples.Count - 700);

                _lastSparkEmitDist += dist;
                double sparkThreshold = isDrag ? 11.0 : (Mode == TrailMode.Turbo ? 14.0 : (24.0 - 10.0 * speedFactor));
                if (_lastSparkEmitDist >= sparkThreshold && _particles.Count < 160)
                {
                    _lastSparkEmitDist = 0.0;
                    double dirX = dx / dist, dirY = dy / dist;
                    double perpX = -dirY, perpY = dirX;
                    SwordTheme th = ActiveTheme;

                    int count = (isDrag || Mode == TrailMode.Turbo) ? (_rng.NextDouble() < 0.55 ? 2 : 1) : 1;
                    for (int k = 0; k < count; k++)
                    {
                        SparkParticle p = new SparkParticle();
                        double spread = (_rng.NextDouble() - 0.5) * (isDrag ? 22.0 : 12.0) * _widthScale;
                        p.X = emitX + perpX * spread - dirX * (_rng.NextDouble() * 8.0);
                        p.Y = emitY + perpY * spread - dirY * (_rng.NextDouble() * 8.0);
                        p.Born = now;

                        bool makeShard = (isDrag || speedFactor > 0.45 || Mode == TrailMode.Turbo) && _rng.NextDouble() < 0.36;
                        bool accent = isDrag && _rng.NextDouble() < 0.30;
                        p.CoreColor = accent ? th.GoldCore : th.SparkCore;
                        p.GlowColor = accent ? th.GoldGlow : th.SparkGlow;

                        if (makeShard)
                        {
                            p.Kind = 1;
                            double spd = 55.0 + _rng.NextDouble() * 145.0;
                            double side = (_rng.NextDouble() - 0.5) * 95.0;
                            p.Vx = -dirX * spd * 0.55 + perpX * side;
                            p.Vy = -dirY * spd * 0.55 + perpY * side;
                            p.Life = 0.22 + _rng.NextDouble() * 0.22;
                            p.Size = ((isDrag ? 10.0 : 7.5) + _rng.NextDouble() * 7.0) * Math.Sqrt(_widthScale);
                            p.Angle = Math.Atan2(dirY, dirX) + (_rng.NextDouble() - 0.5) * 0.35;
                            p.Spin = 0.0;
                        }
                        else
                        {
                            p.Kind = (_rng.NextDouble() < 0.72) ? 0 : 2;
                            double side = (_rng.NextDouble() - 0.5) * (isDrag ? 115.0 : 72.0);
                            double back = 18.0 + _rng.NextDouble() * 55.0;
                            p.Vx = -dirX * back + perpX * side;
                            p.Vy = -dirY * back + perpY * side - 18.0;
                            p.Life = 0.34 + _rng.NextDouble() * 0.38;
                            p.Size = ((isDrag ? 4.4 : 3.4) + _rng.NextDouble() * 3.8) * Math.Sqrt(_widthScale);
                            p.Angle = _rng.NextDouble() * Math.PI;
                            p.Spin = (_rng.NextDouble() - 0.5) * 4.5;
                        }
                        _particles.Add(p);
                    }
                }

                _lastSampleX = x; _lastSampleY = y; _lastSampleTime = now;
            }
        }

        public void OnMouseButton(bool isLeft, bool isDown, int x, int y, double now)
        {
            lock (_sync)
            {
                if (isLeft) _leftDown = isDown;
                else _rightDown = isDown;
                // Clicking or starting a drag immediately clears any partial circling to prevent UI click-loop mis-triggers.
                if (isDown) CircleDetector.Reset();
                if (!Enabled) return;

                if (isDown && ClickRippleEnabled)
                {
                    SwordTheme th = ActiveTheme;
                    ClickRipple r = new ClickRipple();
                    r.X = x; r.Y = y; r.Born = now;
                    r.Life = isLeft ? 0.32 : 0.28;
                    r.MaxRadius = (isLeft ? 50.0 : 40.0) * Math.Sqrt(_widthScale);
                    r.RightClick = !isLeft;
                    _ripples.Add(r);

                    int n = isLeft ? 8 : 6;
                    for (int i = 0; i < n && _particles.Count < 180; i++)
                    {
                        double ang = (i / (double)n) * Math.PI * 2.0 + (_rng.NextDouble() - 0.5) * 0.45;
                        double spd = 75.0 + _rng.NextDouble() * 115.0;
                        SparkParticle p = new SparkParticle();
                        p.X = x + Math.Cos(ang) * 4.0;
                        p.Y = y + Math.Sin(ang) * 4.0;
                        p.Vx = Math.Cos(ang) * spd; p.Vy = Math.Sin(ang) * spd;
                        p.Born = now; p.Life = 0.24 + _rng.NextDouble() * 0.20;
                        p.Size = (3.6 + _rng.NextDouble() * 3.0) * Math.Sqrt(_widthScale);
                        p.Angle = ang; p.Spin = (_rng.NextDouble() - 0.5) * 6.0;
                        p.Kind = (i % 3 == 0) ? 1 : 0;
                        bool accent = (!isLeft) || (i % 3 == 0);
                        p.CoreColor = accent ? th.GoldCore : th.SparkCore;
                        p.GlowColor = accent ? th.GoldGlow : th.SparkGlow;
                        _particles.Add(p);
                    }
                }
            }
        }

        public void SyncFallbackCursor(double now)
        {
            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                bool lDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
                bool rDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
                lock (_sync)
                {
                    _leftDown = lDown; _rightDown = rDown;
                    ArrayEffect.PointerX = pt.X; ArrayEffect.PointerY = pt.Y;
                }
                if (double.IsNaN(_lastSampleX) || Math.Abs(pt.X - _lastSampleX) > 2.5 || Math.Abs(pt.Y - _lastSampleY) > 2.5)
                {
                    OnMouseMove(pt.X, pt.Y, now);
                }
            }
        }

        public void ClearAll()
        {
            lock (_sync)
            {
                _samples.Clear();
                _particles.Clear();
                _ripples.Clear();
                CircleDetector.Reset();
                ArrayEffect.IsActive = false;
#if !MAC
                StopEscapeSampling();
#endif
                _hasActiveContent = false;
            }
        }

        public void StepPhysics(double now)
        {
            lock (_sync)
            {
                double dt = (_lastFrameTime <= 0.0) ? 0.016 : Clamp(now - _lastFrameTime, 0.001, 0.05);
                _lastFrameTime = now;
                if (now - _lastSampleTime > 0.06) _smoothedSpeed *= Math.Exp(-dt * 10.0);

                CircleDetector.DecayIfStale(now);
                ArrayEffect.Update(now);
                // The overlay never takes focus. Check Esc only while a formation is playing.
                bool escape = ArrayEffect.IsActive && EscapeDown();
#if !MAC
                escape |= _escapePending;
                DismissedByEscape = ArrayEffect.IsActive && escape;
                if (escape || !ArrayEffect.IsActive) StopEscapeSampling();
#endif
                if (ArrayEffect.IsActive && escape)
                {
                    ArrayEffect.IsActive = false;
                    CircleDetector.Reset();
                }

                int removeCount = 0;
                for (int i = 0; i < _samples.Count; i++)
                {
                    if (now - _samples[i].Time > GetMaxTrailLife(_samples[i].IsDrag)) removeCount = i + 1;
                    else break;
                }
                if (removeCount > 0) _samples.RemoveRange(0, removeCount);

                double drag = Math.Exp(-dt * 3.4);
                for (int i = _particles.Count - 1; i >= 0; i--)
                {
                    SparkParticle p = _particles[i];
                    if (now - p.Born >= p.Life) { _particles.RemoveAt(i); continue; }
                    p.X += p.Vx * dt; p.Y += p.Vy * dt;
                    p.Vx *= drag; p.Vy = p.Vy * drag - 14.0 * dt;
                    p.Angle += p.Spin * dt;
                }

                for (int i = _ripples.Count - 1; i >= 0; i--)
                {
                    if (now - _ripples[i].Born >= _ripples[i].Life) _ripples.RemoveAt(i);
                }

                bool hasCharge = CircleDetector.Enabled && CircleDetector.ChargeProgress > 0.04 && !ArrayEffect.IsActive;
                _hasActiveContent = (_samples.Count >= 2 || _particles.Count > 0 || _ripples.Count > 0 || ArrayEffect.IsActive || hasCharge);

                if (_hasActiveContent)
                {
                    _minX = double.MaxValue; _minY = double.MaxValue;
                    _maxX = double.MinValue; _maxY = double.MinValue;
                    double pad = 95.0 * _widthScale;

                    for (int i = 0; i < _samples.Count; i++)
                    {
                        double x = _samples[i].X, y = _samples[i].Y;
                        if (x - pad < _minX) _minX = x - pad;
                        if (y - pad < _minY) _minY = y - pad;
                        if (x + pad > _maxX) _maxX = x + pad;
                        if (y + pad > _maxY) _maxY = y + pad;
                    }
                    for (int i = 0; i < _particles.Count; i++)
                    {
                        double x = _particles[i].X, y = _particles[i].Y;
                        if (x - 45 < _minX) _minX = x - 45;
                        if (y - 45 < _minY) _minY = y - 45;
                        if (x + 45 > _maxX) _maxX = x + 45;
                        if (y + 45 > _maxY) _maxY = y + 45;
                    }
                    for (int i = 0; i < _ripples.Count; i++)
                    {
                        double x = _ripples[i].X, y = _ripples[i].Y, r = _ripples[i].MaxRadius + 28;
                        if (x - r < _minX) _minX = x - r;
                        if (y - r < _minY) _minY = y - r;
                        if (x + r > _maxX) _maxX = x + r;
                        if (y + r > _maxY) _maxY = y + r;
                    }
                    if (hasCharge)
                    {
                        double cr = CircleDetector.ChargeRadius + 60.0;
                        if (CircleDetector.ChargeCenterX - cr < _minX) _minX = CircleDetector.ChargeCenterX - cr;
                        if (CircleDetector.ChargeCenterY - cr < _minY) _minY = CircleDetector.ChargeCenterY - cr;
                        if (CircleDetector.ChargeCenterX + cr > _maxX) _maxX = CircleDetector.ChargeCenterX + cr;
                        if (CircleDetector.ChargeCenterY + cr > _maxY) _maxY = CircleDetector.ChargeCenterY + cr;
                    }
                    if (ArrayEffect.IsActive)
                    {
                        ArrayEffect.ExpandBounds(now, ref _minX, ref _minY, ref _maxX, ref _maxY);
                    }
                }
            }
        }

        public bool IntersectsMonitor(MonitorInfoData mon)
        {
            lock (_sync)
            {
                if (!_hasActiveContent) return false;
                return !(_maxX < mon.Left || _minX > mon.Right || _maxY < mon.Top || _minY > mon.Bottom);
            }
        }

        /// <summary>
        /// Renders one monitor. Layers without content are cleared once and then left untouched.
        /// </summary>
        /// <summary>width and height are the size of the window in DIPs.</summary>
        public void RenderTo(EffectLayers layers, double originX, double originY, double scaleX, double scaleY, double width, double height, double now, double pixelScale = 1.0)
        {
            List<TrailSample> samplesCopy;
            List<SparkParticle> particlesCopy;
            List<ClickRipple> ripplesCopy;
            SwordTheme th;
            bool drawCharge;
            double chProg, chCx, chCy, chRad;

            lock (_sync)
            {
                samplesCopy = new List<TrailSample>(_samples);
                particlesCopy = new List<SparkParticle>(_particles);
                ripplesCopy = new List<ClickRipple>(_ripples);
                th = ActiveTheme;
                drawCharge = CircleDetector.Enabled && CircleDetector.ChargeProgress > 0.04 && !ArrayEffect.IsActive;
                chProg = CircleDetector.ChargeProgress;
                chCx = CircleDetector.ChargeCenterX;
                chCy = CircleDetector.ChargeCenterY;
                chRad = CircleDetector.ChargeRadius;
            }

            // 0. Epic Screen-Wide Sword Array (rendered cleanly beneath the cursor trail!)
            //    plus the subtle Gesture Charge Ring while spinning circles #2 -> #3!
            //    The charge ring only shows while no array is running, so both can use the same layer.
            ArrayEffect.Draw(layers, originX, originY, scaleX, scaleY, width, height, now, Assets, pixelScale);
            if (drawCharge)
            {
                using (DrawingContext dc = layers.Back.Open())
                    DrawChargeRing(dc, (chCx - originX) * scaleX, (chCy - originY) * scaleY, chRad * scaleX, chProg, th, now);
            }

            // 1. Multi-Layer Volumetric Sword-Qi Ribbon
            List<SplinePoint> spine = (samplesCopy.Count >= 2) ? BuildSmoothedSpline(samplesCopy, originX, originY, scaleX, scaleY, now) : null;
            bool hasRibbon = spine != null && spine.Count >= 2;
            if (hasRibbon)
            {
                BuildRibbon(layers.Ribbon, spine, th, now);
                layers.Ribbon.Commit();
            }
            else layers.Ribbon.Clear();

            if (!hasRibbon && ripplesCopy.Count == 0 && particlesCopy.Count == 0)
            {
                layers.Front.Clear();
                return;
            }
            using (DrawingContext dc = layers.Front.Open())
            {
                if (hasRibbon) DrawHeadOrb(dc, spine[spine.Count - 1], th);
                DrawRipplesAndParticles(dc, ripplesCopy, particlesCopy, th, originX, originY, scaleX, scaleY, now);
            }
        }

        private static void DrawRipplesAndParticles(DrawingContext dc, List<ClickRipple> ripplesCopy, List<SparkParticle> particlesCopy, SwordTheme th, double originX, double originY, double scaleX, double scaleY, double now)
        {
            // 2. Click Ripples
            for (int i = 0; i < ripplesCopy.Count; i++)
            {
                ClickRipple rp = ripplesCopy[i];
                double t = Clamp((now - rp.Born) / rp.Life, 0.0, 1.0);
                double easeOut = 1.0 - Math.Pow(1.0 - t, 3.0);
                double fade = Math.Pow(1.0 - t, 1.45);
                double cx = (rp.X - originX) * scaleX;
                double cy = (rp.Y - originY) * scaleY;
                double rad = (6.0 + rp.MaxRadius * easeOut) * scaleX;

                Color outerCol = rp.RightClick ? th.GoldGlow : th.SparkGlow;
                Color innerCol = th.CoreEnd;

                Pen pOuter = new Pen(FxCache.Solid(Color.FromArgb((byte)(fade * 95), outerCol.R, outerCol.G, outerCol.B)), Math.Max(1.0, (7.0 * (1.0 - 0.55 * t)) * scaleX));
                pOuter.Freeze();
                dc.DrawEllipse(null, pOuter, new Point(cx, cy), rad, rad);

                Pen pCore = new Pen(FxCache.Solid(Color.FromArgb((byte)(fade * 215), innerCol.R, innerCol.G, innerCol.B)), Math.Max(0.8, (2.2 * (1.0 - 0.5 * t)) * scaleX));
                pCore.Freeze();
                dc.DrawEllipse(null, pCore, new Point(cx, cy), rad * 0.96, rad * 0.96);

                if (t < 0.45)
                {
                    double st = 1.0 - (t / 0.45);
                    DrawFourPointStar(dc, cx, cy, (14.0 * st + 4.0) * scaleX, (3.2 * st + 0.8) * scaleX, t * 2.2,
                        Color.FromArgb((byte)(st * 225), innerCol.R, innerCol.G, innerCol.B),
                        Color.FromArgb((byte)(st * 125), outerCol.R, outerCol.G, outerCol.B));
                }
            }

            // 3. Spirit Motes & Sword-Qi Slash Shards
            for (int i = 0; i < particlesCopy.Count; i++)
            {
                SparkParticle p = particlesCopy[i];
                double t = Clamp((now - p.Born) / p.Life, 0.0, 1.0);
                double fade = Math.Sin(Math.Min(1.0, t * 5.0) * Math.PI * 0.5) * Math.Pow(1.0 - t, 1.35);
                if (fade <= 0.02) continue;

                double px = (p.X - originX) * scaleX;
                double py = (p.Y - originY) * scaleY;
                double sz = p.Size * (1.0 - 0.45 * t) * scaleX;

                if (p.Kind == 1)
                {
                    DrawSwordShard(dc, px, py, sz * 1.85, sz * 0.28, p.Angle,
                        Color.FromArgb((byte)(fade * 235), p.CoreColor.R, p.CoreColor.G, p.CoreColor.B),
                        Color.FromArgb((byte)(fade * 120), p.GlowColor.R, p.GlowColor.G, p.GlowColor.B));
                }
                else if (p.Kind == 0)
                {
                    double twinkle = 0.72 + 0.28 * Math.Sin((now - p.Born) * 28.0 + i);
                    double a = fade * twinkle;
                    DrawFourPointStar(dc, px, py, sz * 1.45, sz * 0.34, p.Angle,
                        Color.FromArgb((byte)(a * 245), p.CoreColor.R, p.CoreColor.G, p.CoreColor.B),
                        Color.FromArgb((byte)(a * 115), p.GlowColor.R, p.GlowColor.G, p.GlowColor.B));
                }
                else
                {
                    SolidColorBrush bg = FxCache.Solid(Color.FromArgb((byte)(fade * 95), p.GlowColor.R, p.GlowColor.G, p.GlowColor.B));
                    dc.DrawEllipse(bg, null, new Point(px, py), sz * 1.45, sz * 1.45);
                    SolidColorBrush bc = FxCache.Solid(Color.FromArgb((byte)(fade * 235), p.CoreColor.R, p.CoreColor.G, p.CoreColor.B));
                    dc.DrawEllipse(bc, null, new Point(px, py), sz * 0.55, sz * 0.55);
                }
            }
        }

        private static void DrawChargeRing(DrawingContext dc, double cx, double cy, double r, double prog, SwordTheme th, double now)
        {
            double a = Clamp(prog * 1.2, 0.15, 0.92);
            // Faint guide circle + bright growing progress arc
            Pen bgPen = new Pen(FxCache.Solid(Color.FromArgb((byte)(a * 55), th.RunePrimary.R, th.RunePrimary.G, th.RunePrimary.B)), 2.5);
            bgPen.Freeze();
            dc.DrawEllipse(null, bgPen, new Point(cx, cy), r, r);

            double sweep = Math.Max(0.15, prog * Math.PI * 1.98);
            double startA = -Math.PI * 0.5 + now * 2.5;
            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext sgc = sg.Open())
            {
                const int segs = 28;
                for (int i = 0; i <= segs; i++)
                {
                    double ang = startA + sweep * (i / (double)segs);
                    Point pt = new Point(cx + Math.Cos(ang) * r, cy + Math.Sin(ang) * r);
                    if (i == 0) sgc.BeginFigure(pt, false, false);
                    else sgc.LineTo(pt, true, true);
                }
            }
            sg.Freeze();
            Pen pg = new Pen(FxCache.Solid(Color.FromArgb((byte)(a * 145), th.RunePrimary.R, th.RunePrimary.G, th.RunePrimary.B)), 7.5);
            pg.StartLineCap = PenLineCap.Round; pg.EndLineCap = PenLineCap.Round; pg.Freeze();
            dc.DrawGeometry(null, pg, sg);

            Pen pc = new Pen(FxCache.Solid(Color.FromArgb((byte)(a * 235), 248, 255, 252)), 2.4);
            pc.StartLineCap = PenLineCap.Round; pc.EndLineCap = PenLineCap.Round; pc.Freeze();
            dc.DrawGeometry(null, pc, sg);

            // Pulsing lead star at the charge head
            double endA = startA + sweep;
            DrawFourPointStar(dc, cx + Math.Cos(endA) * r, cy + Math.Sin(endA) * r, 10.0 + 6.0 * prog, 2.5, now * 5.0,
                Color.FromArgb((byte)(a * 245), 255, 255, 255),
                Color.FromArgb((byte)(a * 140), th.RuneSecondary.R, th.RuneSecondary.G, th.RuneSecondary.B));
        }

        private List<SplinePoint> BuildSmoothedSpline(List<TrailSample> samples, double originX, double originY, double scaleX, double scaleY, double now)
        {
            List<SplinePoint> pts = new List<SplinePoint>(samples.Count * 3);
            int n = samples.Count;
            for (int i = 0; i < n - 1; i++)
            {
                TrailSample p0 = samples[Math.Max(0, i - 1)];
                TrailSample p1 = samples[i];
                TrailSample p2 = samples[i + 1];
                TrailSample p3 = samples[Math.Min(n - 1, i + 2)];
                double segLen = Math.Sqrt((p2.X - p1.X) * (p2.X - p1.X) + (p2.Y - p1.Y) * (p2.Y - p1.Y));
                int steps = Math.Max(1, Math.Min(8, (int)(segLen / 7.5)));
                for (int s = 0; s < steps; s++)
                {
                    double t = s / (double)steps;
                    double rx = CatmullRom(p0.X, p1.X, p2.X, p3.X, t);
                    double ry = CatmullRom(p0.Y, p1.Y, p2.Y, p3.Y, t);
                    double tm = Lerp(p1.Time, p2.Time, t);
                    bool drag = (t < 0.5) ? p1.IsDrag : p2.IsDrag;
                    SplinePoint sp = new SplinePoint();
                    sp.X = (rx - originX) * scaleX; sp.Y = (ry - originY) * scaleY;
                    sp.AgeFrac = Clamp(1.0 - (now - tm) / GetMaxTrailLife(drag), 0.0, 1.0);
                    sp.Intensity = Lerp(p1.Intensity, p2.Intensity, t);
                    sp.IsDrag = drag;
                    pts.Add(sp);
                }
            }
            TrailSample last = samples[n - 1];
            SplinePoint head = new SplinePoint();
            head.X = (last.X - originX) * scaleX; head.Y = (last.Y - originY) * scaleY;
            head.AgeFrac = Clamp(1.0 - (now - last.Time) / GetMaxTrailLife(last.IsDrag), 0.0, 1.0);
            head.Intensity = last.Intensity; head.IsDrag = last.IsDrag;
            pts.Add(head);

            List<SplinePoint> clean = new List<SplinePoint>(pts.Count);
            double arc = 0.0;
            for (int i = 0; i < pts.Count; i++)
            {
                if (clean.Count == 0) { SplinePoint p = pts[i]; p.ArcLen = 0.0; clean.Add(p); }
                else
                {
                    SplinePoint prev = clean[clean.Count - 1];
                    double d = Math.Sqrt((pts[i].X - prev.X) * (pts[i].X - prev.X) + (pts[i].Y - prev.Y) * (pts[i].Y - prev.Y));
                    if (d >= 3.0 || i == pts.Count - 1) { arc += d; SplinePoint p = pts[i]; p.ArcLen = arc; clean.Add(p); }
                }
            }
            int m = clean.Count;
            if (m < 2) return clean;
            for (int i = 0; i < m; i++)
            {
                SplinePoint a = clean[Math.Max(0, i - 1)];
                SplinePoint b = clean[Math.Min(m - 1, i + 1)];
                double tx = b.X - a.X, ty = b.Y - a.Y;
                double len = Math.Sqrt(tx * tx + ty * ty);
                SplinePoint sp = clean[i];
                if (len < 0.001) { sp.Nx = (i > 0) ? clean[i - 1].Nx : 0.0; sp.Ny = (i > 0) ? clean[i - 1].Ny : 1.0; }
                else { sp.Nx = -ty / len; sp.Ny = tx / len; }
                clean[i] = sp;
            }
            return clean;
        }

        /// <summary>
        /// Fills the mesh with the ribbon body first, then the two intertwined filaments on top.
        /// </summary>
        private void BuildRibbon(TrailRibbon ribbon, List<SplinePoint> spine, SwordTheme th, double now)
        {
            int n = spine.Count;
            double totalArc = Math.Max(1.0, spine[n - 1].ArcLen);
            double maxIntensity = 0.0;
            bool anyDrag = false;
            for (int i = 0; i < n; i++)
            {
                if (spine[i].Intensity > maxIntensity) maxIntensity = spine[i].Intensity;
                if (spine[i].IsDrag) anyDrag = true;
            }

            ribbon.Begin(th, anyDrag, anyDrag || Mode == TrailMode.Turbo);
            double[] halfWidths = new double[n];
            double[] fades = new double[n];
            for (int i = 0; i < n; i++)
            {
                SplinePoint sp = spine[i];
                double uArc = sp.ArcLen / totalArc;
                double u = Clamp(Math.Min(uArc, sp.AgeFrac * 1.15), 0.0, 1.0);
                double headCap = (uArc > 0.88) ? Math.Cos(((uArc - 0.88) / 0.12) * Math.PI * 0.48) : 1.0;
                double baseW = (6.6 + 4.5 * Clamp(sp.Intensity - 0.8, 0.0, 1.4)) * _widthScale;
                halfWidths[i] = Math.Max(0.18, baseW * Math.Pow(u, 0.82) * headCap);
                fades[i] = u;

                double half = halfWidths[i] * TrailRibbon.BodyExtent;
                double left = half, right = half;
                // On the inside of a tight turn the glow must not reach past the turn center, or it folds over itself.
                if (i > 0 && i < n - 1)
                {
                    double ds = spine[i + 1].ArcLen - spine[i - 1].ArcLen;
                    double turn = spine[i - 1].Nx * spine[i + 1].Ny - spine[i - 1].Ny * spine[i + 1].Nx;
                    if (ds > 0.01 && Math.Abs(turn) > 0.001)
                    {
                        double limit = Math.Max(halfWidths[i], ds / Math.Abs(turn));
                        if (turn > 0.0) left = Math.Min(left, limit);
                        else right = Math.Min(right, limit);
                    }
                }
                ribbon.AddRow(TrailRibbon.Body, i == 0, sp.X, sp.Y, sp.Nx, sp.Ny, left, right, u, 0.0);
            }

            if (maxIntensity <= 1.15 || totalArc <= 18.0) return;
            double strength = Clamp((maxIntensity - 1.15) / 0.60, 0.0, 1.0);
            for (int strand = 0; strand < 2; strand++)
            {
                int m = (n - 1) * 2 + 1; // half steps keep the wave round
                Point[] pts = new Point[m];
                for (int k = 0; k < m; k++)
                {
                    int i0 = k / 2, i1 = Math.Min(n - 1, i0 + (k & 1));
                    double arc = (spine[i0].ArcLen + spine[i1].ArcLen) * 0.5;
                    double hw = (halfWidths[i0] + halfWidths[i1]) * 0.5;
                    double lat = Math.Sin(arc * 0.044 - now * 16.0 + strand * Math.PI) * (hw * 1.55 + 3.6 * _widthScale * Math.Sin(arc / totalArc * Math.PI));
                    pts[k] = new Point(
                        (spine[i0].X + spine[i1].X + (spine[i0].Nx + spine[i1].Nx) * lat) * 0.5,
                        (spine[i0].Y + spine[i1].Y + (spine[i0].Ny + spine[i1].Ny) * lat) * 0.5);
                }
                for (int k = 0; k < m; k++)
                {
                    Vector d = pts[Math.Min(m - 1, k + 1)] - pts[Math.Max(0, k - 1)];
                    double len = Math.Max(0.001, d.Length);
                    double u = spine[k / 2].ArcLen / totalArc;
                    double env = Math.Sin(u * Math.PI) * Math.Pow(fades[k / 2], 1.12) * strength;
                    double half = 3.0 * _widthScale;
                    ribbon.AddRow(strand == 0 ? TrailRibbon.FilamentA : TrailRibbon.FilamentB, k == 0,
                        pts[k].X, pts[k].Y, -d.Y / len, d.X / len, half, half, u, (1.0 - env) * (1.0 - env));
                }
            }
        }

        private void DrawHeadOrb(DrawingContext dc, SplinePoint head, SwordTheme th)
        {
            double ha = Math.Pow(Clamp(head.AgeFrac * 1.15, 0.0, 1.0), 1.12);
            if (ha <= 0.12) return;
            double hr = (6.0 + 3.5 * Clamp(head.Intensity - 0.8, 0.0, 1.2)) * _widthScale;
            RadialGradientBrush orb = new RadialGradientBrush(
                Color.FromArgb((byte)(ha * 230), th.CoreEnd.R, th.CoreEnd.G, th.CoreEnd.B),
                Color.FromArgb(0, th.BloomEnd.R, th.BloomEnd.G, th.BloomEnd.B));
            orb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(ha * 165), th.BodyMid.R, th.BodyMid.G, th.BodyMid.B), 0.38));
            orb.Freeze();
            dc.DrawEllipse(orb, null, new Point(head.X, head.Y), hr * 1.9, hr * 1.9);
        }

        private static void DrawFourPointStar(DrawingContext dc, double cx, double cy, double rOuter, double rInner, double angle, Color coreColor, Color glowColor)
        {
            if (rOuter < 0.8) return;
            SolidColorBrush gb = FxCache.Solid(glowColor);
            dc.DrawEllipse(gb, null, new Point(cx, cy), rOuter * 0.95, rOuter * 0.95);
            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext sgc = sg.Open())
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = angle + i * Math.PI * 0.25;
                    double r = (i % 2 == 0) ? rOuter : rInner;
                    Point p = new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                    if (i == 0) sgc.BeginFigure(p, true, true);
                    else sgc.LineTo(p, false, false);
                }
            }
            sg.Freeze();
            SolidColorBrush cb = FxCache.Solid(coreColor);
            dc.DrawGeometry(cb, null, sg);
        }

        private static void DrawSwordShard(DrawingContext dc, double cx, double cy, double halfLen, double halfW, double angle, Color coreColor, Color glowColor)
        {
            double ux = Math.Cos(angle), uy = Math.Sin(angle);
            double vx = -uy, vy = ux;
            StreamGeometry gOuter = new StreamGeometry();
            using (StreamGeometryContext sgc = gOuter.Open())
            {
                sgc.BeginFigure(new Point(cx + ux * halfLen * 1.25, cy + uy * halfLen * 1.25), true, true);
                sgc.LineTo(new Point(cx + vx * halfW * 2.2, cy + vy * halfW * 2.2), false, false);
                sgc.LineTo(new Point(cx - ux * halfLen * 1.25, cy - uy * halfLen * 1.25), false, false);
                sgc.LineTo(new Point(cx - vx * halfW * 2.2, cy - vy * halfW * 2.2), false, false);
            }
            gOuter.Freeze();
            SolidColorBrush gb = FxCache.Solid(glowColor);
            dc.DrawGeometry(gb, null, gOuter);

            StreamGeometry gCore = new StreamGeometry();
            using (StreamGeometryContext sgc = gCore.Open())
            {
                sgc.BeginFigure(new Point(cx + ux * halfLen, cy + uy * halfLen), true, true);
                sgc.LineTo(new Point(cx + vx * halfW, cy + vy * halfW), false, false);
                sgc.LineTo(new Point(cx - ux * halfLen, cy - uy * halfLen), false, false);
                sgc.LineTo(new Point(cx - vx * halfW, cy - vy * halfW), false, false);
            }
            gCore.Freeze();
            SolidColorBrush cb = FxCache.Solid(coreColor);
            dc.DrawGeometry(cb, null, gCore);
        }

        private static double CatmullRom(double p0, double p1, double p2, double p3, double t)
        {
            double t2 = t * t, t3 = t2 * t;
            return 0.5 * ((2.0 * p1) + (-p0 + p2) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2 + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3);
        }
        private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
        internal static Color LerpColor(Color a, Color b, double t)
        {
            t = Clamp(t, 0.0, 1.0);
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
    }

#if MAC
    public static class FlyingSwordApp
    {
#else
    public class FlyingSwordApp : Application
    {
        private readonly string _baseDir;
        private readonly bool _applyCursors;
        private readonly SwordTrailEngine _engine;
        private readonly List<TrailOverlayWindow> _overlays = new List<TrailOverlayWindow>();
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private IntPtr _mouseHook = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _hookProc;
        private Forms.NotifyIcon _trayIcon;

        private Forms.ToolStripMenuItem _miEnabled;
        private Forms.ToolStripMenuItem _miModeSmart, _miModeTurbo, _miModeDragOnly;
        private Forms.ToolStripMenuItem _miClickRipple;
        private Forms.ToolStripMenuItem _miLenShort, _miLenMed, _miLenLong;
        private Forms.ToolStripMenuItem _miSize48, _miSize64, _miSize96, _miSize128;
        private Forms.ToolStripMenuItem _miCircleEnable;
        private Forms.ToolStripMenuItem _miCircleRequireCtrl;
        private Forms.ToolStripMenuItem _miArrBagua, _miArrFive, _miArrCrown, _miArrMyriad;
        private readonly Dictionary<string, Forms.ToolStripMenuItem> _styleItems = new Dictionary<string, Forms.ToolStripMenuItem>();
        private Forms.ToolStripMenuItem _miStartup;

        private TimeSpan _lastFrameTime;
        private double _lastActivityTime;
        private volatile bool _renderLoopActive;
        private System.Windows.Threading.Dispatcher _hookDispatcher;
        private System.Windows.Threading.DispatcherTimer _fallbackTimer;

        public FlyingSwordApp(string baseDir, bool applyCursors)
        {
            _baseDir = baseDir;
            _applyCursors = applyCursors;
            _engine = new SwordTrailEngine(baseDir);
            LoadSettings();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            SetupOverlays();
            SetupMouseHook();
            SetupTrayIcon();
            if (_applyCursors) ApplyCursorsOnLaunch();
            if (RefreshSwordFiles()) ReloadCursors();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            // Keep gesture sampling and Esc responsive when WPF presents frames slowly.
            _fallbackTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send);
            _fallbackTimer.Interval = TimeSpan.FromMilliseconds(120);
            _fallbackTimer.Tick += delegate
            {
                double now = _clock.Elapsed.TotalSeconds;
                if (_engine.Enabled || _engine.CircleDetector.Enabled) _engine.SyncFallbackCursor(now);
                if (_renderLoopActive && !_engine.EscapePending) return;
                _engine.StepPhysics(now);
                if (_engine.DismissedByEscape)
                    for (int i = 0; i < _overlays.Count; i++) _overlays[i].RenderFrame(_engine, now);
                if (!_renderLoopActive && _engine.HasActiveContent) WakeRenderLoop(now);
            };
            _fallbackTimer.Start();
        }

        private const string SettingsKey = @"Software\FlyingSwordTrail";

        /// <summary>Restores the menu choices. The sword and its size are not here, Windows keeps them with the pointers.</summary>
        private void LoadSettings()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsKey, false))
                {
                    if (key == null) return;
                    _engine.Mode = (TrailMode)ReadSetting(key, "TrailMode", 2, (int)_engine.Mode);
                    _engine.LengthPreset = (TrailLengthPreset)ReadSetting(key, "TrailLength", 2, (int)_engine.LengthPreset);
                    ArrayFormation formation = (ArrayFormation)ReadSetting(key, "ArrayFormation", 3, (int)_engine.SelectedFormation);
                    if (formation != _engine.SelectedFormation) _engine.SelectedFormation = formation;
                    _engine.ClickRippleEnabled = ReadSetting(key, "ClickRipple", 1, 1) == 1;
                    _engine.CircleDetector.Enabled = ReadSetting(key, "CircleGesture", 1, 1) == 1;
                    _engine.CircleDetector.RequireCtrl = ReadSetting(key, "CircleNeedsCtrl", 1, 0) == 1;
                }
            }
            catch { } // unreadable: keep the defaults
        }

        private static int ReadSetting(RegistryKey key, string name, int max, int fallback)
        {
            object v = key.GetValue(name);
            return v is int && (int)v >= 0 && (int)v <= max ? (int)v : fallback;
        }

        private void SaveSettings()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKey))
                {
                    key.SetValue("TrailMode", (int)_engine.Mode);
                    key.SetValue("TrailLength", (int)_engine.LengthPreset);
                    key.SetValue("ArrayFormation", (int)_engine.SelectedFormation);
                    key.SetValue("ClickRipple", _engine.ClickRippleEnabled ? 1 : 0);
                    key.SetValue("CircleGesture", _engine.CircleDetector.Enabled ? 1 : 0);
                    key.SetValue("CircleNeedsCtrl", _engine.CircleDetector.RequireCtrl ? 1 : 0);
                }
            }
            catch { }
        }

        private void WakeRenderLoop(double now)
        {
            _lastActivityTime = now;
            if (!_renderLoopActive)
            {
                _renderLoopActive = true;
                _fallbackTimer.Interval = TimeSpan.FromMilliseconds(16);
                CompositionTarget.Rendering += OnRenderFrame;
            }
        }

        private void SleepRenderLoop()
        {
            if (_renderLoopActive)
            {
                _renderLoopActive = false;
                _fallbackTimer.Interval = TimeSpan.FromMilliseconds(120);
                CompositionTarget.Rendering -= OnRenderFrame;
            }
        }

        private void SetupOverlays()
        {
            // Replacing a transparent window blanks the trail until WPF presents its first frame.
            // A pointer scale change can leave the overlay bounds and WPF DPI unchanged.
            List<MonitorInfoData> monitors = NativeMethods.GetMonitors();
            bool sameLayout = monitors.Count == _overlays.Count;
            for (int i = 0; sameLayout && i < monitors.Count; i++)
            {
                MonitorInfoData current = _overlays[i].Monitor, next = monitors[i];
                sameLayout = current.Left == next.Left && current.Top == next.Top &&
                    current.Right == next.Right && current.Bottom == next.Bottom &&
                    current.DpiX == next.DpiX && current.DpiY == next.DpiY;
                current.PointerDpi = next.PointerDpi;
                current.IsPrimary = next.IsPrimary;
            }
            if (sameLayout) return;

            for (int i = 0; i < _overlays.Count; i++) { try { _overlays[i].Close(); } catch { } }
            _overlays.Clear();
            for (int i = 0; i < monitors.Count; i++)
            {
                TrailOverlayWindow win = new TrailOverlayWindow(monitors[i]);
                win.Show();
                _overlays.Add(win);
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                SetupOverlays();
                _engine.RefreshTailOffset();
                if (RefreshSwordFiles()) ReloadCursors();
            }));
        }

        // Windows blocks all mouse input until a low-level hook returns.
        // The hook gets its own thread, so a slow frame on the UI thread cannot make the system cursor lag.
        private void SetupMouseHook()
        {
            _hookProc = MouseHookCallback;
            ManualResetEvent ready = new ManualResetEvent(false);
            Thread t = new Thread(delegate()
            {
                _hookDispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    _mouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
                }
                ready.Set();
                System.Windows.Threading.Dispatcher.Run();
                if (_mouseHook != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
            });
            t.IsBackground = true;
            t.Priority = ThreadPriority.AboveNormal;
            t.Start();
            ready.WaitOne();
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_MOUSEMOVE ||
                    msg == NativeMethods.WM_LBUTTONDOWN || msg == NativeMethods.WM_LBUTTONUP ||
                    msg == NativeMethods.WM_RBUTTONDOWN || msg == NativeMethods.WM_RBUTTONUP)
                {
                    NativeMethods.MSLLHOOKSTRUCT hs = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    double now = _clock.Elapsed.TotalSeconds;
                    if (msg == NativeMethods.WM_MOUSEMOVE) _engine.OnMouseMove(hs.pt.X, hs.pt.Y, now);
                    else if (msg == NativeMethods.WM_LBUTTONDOWN) _engine.OnMouseButton(true, true, hs.pt.X, hs.pt.Y, now);
                    else if (msg == NativeMethods.WM_LBUTTONUP) _engine.OnMouseButton(true, false, hs.pt.X, hs.pt.Y, now);
                    else if (msg == NativeMethods.WM_RBUTTONDOWN) _engine.OnMouseButton(false, true, hs.pt.X, hs.pt.Y, now);
                    else if (msg == NativeMethods.WM_RBUTTONUP) _engine.OnMouseButton(false, false, hs.pt.X, hs.pt.Y, now);

                    if (_engine.Enabled || _engine.CircleDetector.Enabled)
                    {
                        Interlocked.Exchange(ref _lastActivityTime, now);
                        if (!_renderLoopActive) Dispatcher.BeginInvoke(new Action(delegate { WakeRenderLoop(now); }));
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            // WPF can raise Rendering several times for the same frame.
            TimeSpan frameTime = ((RenderingEventArgs)e).RenderingTime;
            if (frameTime == _lastFrameTime) return;
            _lastFrameTime = frameTime;

            double now = _clock.Elapsed.TotalSeconds;
            _engine.StepPhysics(now);
            for (int i = 0; i < _overlays.Count; i++) _overlays[i].RenderFrame(_engine, now);

            if (!_engine.HasActiveContent && (now - _lastActivityTime > 0.30))
            {
                SleepRenderLoop();
            }
        }

        private void UpdateTrayIconImage(string styleKey)
        {
            string icoPath = Path.Combine(_baseDir, "cursors", styleKey, "sword.ico");
            if (File.Exists(icoPath))
            {
                try
                {
                    Drawing.Icon old = _trayIcon.Icon;
                    _trayIcon.Icon = new Drawing.Icon(icoPath);
                    if (old != null && old != Drawing.SystemIcons.Application) old.Dispose();
                }
                catch { }
            }
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon();
            UpdateTrayIconImage(_engine.ActiveTheme.Key);
            if (_trayIcon.Icon == null) _trayIcon.Icon = Drawing.SystemIcons.Application;
            _trayIcon.Text = "仙侠飞剑鼠标 · 剑尾 & 画三圈剑阵 (左键开关 / 右键设置)";
            _trayIcon.Visible = true;

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();

            _miEnabled = new Forms.ToolStripMenuItem("剑尾特效：已开启");
            _miEnabled.Click += delegate { ToggleTrailEnabled(); };
            menu.Items.Add(_miEnabled);

            // 1. Switch among 5 Legendary Flying Swords!
            Forms.ToolStripMenuItem miStyle = new Forms.ToolStripMenuItem("切换飞剑类型 (5把神剑)");
            for (int i = 0; i < SwordTheme.AllKeys.Length; i++)
            {
                string k = SwordTheme.AllKeys[i];
                SwordTheme th = _engine.Themes[k];
                Forms.ToolStripMenuItem item = new Forms.ToolStripMenuItem(th.DisplayName);
                string capturedKey = k;
                item.Click += delegate { ApplySwordStyle(capturedKey); };
                _styleItems[k] = item;
                miStyle.DropDownItems.Add(item);
            }
            menu.Items.Add(miStyle);

            // 2. Sword Size presets (up to 2x 160px native!)
            Forms.ToolStripMenuItem miSize = new Forms.ToolStripMenuItem("飞剑大小");
            _miSize48 = new Forms.ToolStripMenuItem();
            _miSize64 = new Forms.ToolStripMenuItem();
            _miSize96 = new Forms.ToolStripMenuItem();
            _miSize128 = new Forms.ToolStripMenuItem();
            UpdateSizeTexts();
            miSize.DropDownOpening += delegate { UpdateSizeTexts(); }; // the display scale can change while running
            _miSize48.Click += delegate { ApplySwordSize(48); };
            _miSize64.Click += delegate { ApplySwordSize(64); };
            _miSize96.Click += delegate { ApplySwordSize(96); };
            _miSize128.Click += delegate { ApplySwordSize(128); };
            miSize.DropDownItems.Add(_miSize48);
            miSize.DropDownItems.Add(_miSize64);
            miSize.DropDownItems.Add(_miSize96);
            miSize.DropDownItems.Add(_miSize128);
            menu.Items.Add(miSize);

            // 3. Epic Sword Array & 3-Circle Gesture Trigger!
            Forms.ToolStripMenuItem miArray = new Forms.ToolStripMenuItem("霸气剑阵 (3秒画3圈触发)");
            _miCircleEnable = new Forms.ToolStripMenuItem("开启「3秒内画三圈」自动触发剑阵");
            _miCircleEnable.Click += delegate
            {
                _engine.CircleDetector.Enabled = !_engine.CircleDetector.Enabled;
                if (!_engine.CircleDetector.Enabled) _engine.CircleDetector.Reset();
                SaveSettings();
                UpdateMenuChecks();
            };
            miArray.DropDownItems.Add(_miCircleEnable);

            _miCircleRequireCtrl = new Forms.ToolStripMenuItem("仅按住 Ctrl 键画圈时触发 (防误触)");
            _miCircleRequireCtrl.Click += delegate
            {
                _engine.CircleDetector.RequireCtrl = !_engine.CircleDetector.RequireCtrl;
                _engine.CircleDetector.Reset();
                SaveSettings();
                UpdateMenuChecks();
            };
            miArray.DropDownItems.Add(_miCircleRequireCtrl);

            Forms.ToolStripMenuItem miTriggerNow = new Forms.ToolStripMenuItem("立即在屏幕中央释放剑阵（Esc 收阵）");
            miTriggerNow.Click += delegate { TriggerSwordArrayCenter(); };
            miArray.DropDownItems.Add(miTriggerNow);
            miArray.DropDownItems.Add(new Forms.ToolStripSeparator());

            _miArrBagua = new Forms.ToolStripMenuItem("八卦天罡剑阵 (60剑 · 精雕星盘八卦太极)");
            _miArrFive = new Forms.ToolStripMenuItem("五行圣剑大阵 (50剑 · 五芒阵盘五剑齐聚)");
            _miArrCrown = new Forms.ToolStripMenuItem("大庚剑阵 · 凡人72剑 (青竹蜂云剑+辟邪金雷+落花)");
            _miArrMyriad = new Forms.ToolStripMenuItem("万剑归宗 · 长版 26 秒（三重剑轮 · 天剑破阵）");
            _miArrBagua.Click += delegate { _engine.SelectedFormation = ArrayFormation.BaguaTiangang; SaveSettings(); UpdateMenuChecks(); };
            _miArrFive.Click += delegate { _engine.SelectedFormation = ArrayFormation.FiveElements; SaveSettings(); UpdateMenuChecks(); };
            _miArrCrown.Click += delegate { _engine.SelectedFormation = ArrayFormation.HeavenCrown; SaveSettings(); UpdateMenuChecks(); };
            miArray.DropDownItems.Add(_miArrBagua);
            miArray.DropDownItems.Add(_miArrFive);
            miArray.DropDownItems.Add(_miArrCrown);
            _miArrMyriad.Click += delegate { _engine.SelectedFormation = ArrayFormation.MyriadSwords; SaveSettings(); UpdateMenuChecks(); };
            miArray.DropDownItems.Add(_miArrMyriad);
            menu.Items.Add(miArray);

            menu.Items.Add(new Forms.ToolStripSeparator());

            // 4. Trail Mode & Length & Click Ripple
            Forms.ToolStripMenuItem miModes = new Forms.ToolStripMenuItem("剑尾模式");
            _miModeSmart = new Forms.ToolStripMenuItem("灵动御剑 (移动轻尾 + 拖动爆发)");
            _miModeTurbo = new Forms.ToolStripMenuItem("狂飙剑仙 (全程高能炫酷双丝剑尾)");
            _miModeDragOnly = new Forms.ToolStripMenuItem("仅拖动显示 (按住拖动时触发)");
            _miModeSmart.Click += delegate { _engine.Mode = TrailMode.Smart; SaveSettings(); UpdateMenuChecks(); };
            _miModeTurbo.Click += delegate { _engine.Mode = TrailMode.Turbo; SaveSettings(); UpdateMenuChecks(); };
            _miModeDragOnly.Click += delegate { _engine.Mode = TrailMode.DragOnly; SaveSettings(); UpdateMenuChecks(); };
            miModes.DropDownItems.Add(_miModeSmart);
            miModes.DropDownItems.Add(_miModeTurbo);
            miModes.DropDownItems.Add(_miModeDragOnly);
            menu.Items.Add(miModes);

            Forms.ToolStripMenuItem miLen = new Forms.ToolStripMenuItem("剑尾长度");
            _miLenShort = new Forms.ToolStripMenuItem("短 (轻盈干练)");
            _miLenMed = new Forms.ToolStripMenuItem("中 (平衡推荐)");
            _miLenLong = new Forms.ToolStripMenuItem("长 (飘逸拉风)");
            _miLenShort.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Short; SaveSettings(); UpdateMenuChecks(); };
            _miLenMed.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Medium; SaveSettings(); UpdateMenuChecks(); };
            _miLenLong.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Long; SaveSettings(); UpdateMenuChecks(); };
            miLen.DropDownItems.Add(_miLenShort);
            miLen.DropDownItems.Add(_miLenMed);
            miLen.DropDownItems.Add(_miLenLong);
            menu.Items.Add(miLen);

            _miClickRipple = new Forms.ToolStripMenuItem("点击剑气涟漪");
            _miClickRipple.Checked = _engine.ClickRippleEnabled;
            _miClickRipple.Click += delegate
            {
                _engine.ClickRippleEnabled = !_engine.ClickRippleEnabled;
                _miClickRipple.Checked = _engine.ClickRippleEnabled;
                SaveSettings();
            };
            menu.Items.Add(_miClickRipple);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem miRestoreCursor = new Forms.ToolStripMenuItem("一键恢复系统默认鼠标");
            miRestoreCursor.Click += delegate
            {
                bool ok = RestoreCursors();
                _trayIcon.ShowBalloonTip(2200, "仙侠飞剑鼠标", ok ? "已恢复为您原来的 Windows 默认鼠标。" : "没有找到鼠标备份，未做改动。", ok ? Forms.ToolTipIcon.Info : Forms.ToolTipIcon.Warning);
            };
            menu.Items.Add(miRestoreCursor);

            _miStartup = new Forms.ToolStripMenuItem("开机自动启动飞剑特效");
            RepairStartupPath();
            _miStartup.Checked = IsStartupEnabled();
            _miStartup.Click += delegate { ToggleStartup(); };
            menu.Items.Add(_miStartup);

            Forms.ToolStripMenuItem miExit = new Forms.ToolStripMenuItem("退出特效");
            miExit.Click += delegate { Shutdown(); };
            menu.Items.Add(miExit);

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += delegate(object s, Forms.MouseEventArgs args)
            {
                if (args.Button == Forms.MouseButtons.Left) ToggleTrailEnabled();
            };

            UpdateMenuChecks();
        }

        private void UpdateSizeTexts()
        {
            double scale = SwordTrailEngine.PointerScale();
            _miSize48.Text = string.Format("精巧 (48 · 约{0:0}px)", 48 * scale);
            _miSize64.Text = string.Format("经典 (64 · 约{0:0}px)", 64 * scale);
            _miSize96.Text = string.Format("威武 (96 · 约{0:0}px)", 96 * scale);
            _miSize128.Text = string.Format("至尊2倍 (128 · 约{0:0}px 推荐)", 128 * scale);
        }

        private void TriggerSwordArrayCenter()
        {
            List<MonitorInfoData> mons = NativeMethods.GetMonitors();
            MonitorInfoData prim = mons.Count > 0 ? mons[0] : null;
            for (int i = 0; i < mons.Count; i++) { if (mons[i].IsPrimary) { prim = mons[i]; break; } }
            double cx = (prim != null) ? (prim.Left + prim.Width * 0.5) : 960.0;
            double cy = (prim != null) ? (prim.Top + prim.Height * 0.5) : 540.0;
            double now = _clock.Elapsed.TotalSeconds;
            _engine.TriggerSwordArrayAt(cx, cy, now);
            WakeRenderLoop(now);
        }

        /// <summary>
        /// The animated pointers come in 160 px and 256 px. Windows blurs the small ones when it has to enlarge them.
        /// The path must end with \cursors\style\file: BackupCursors and older versions recognize the swords by it.
        /// </summary>
        private string SwordAnimation(string styleKey, string file)
        {
            string large = Path.Combine(_baseDir, "large", "cursors", styleKey, file);
            return SwordTrailEngine.DetectRenderedCursorPx() > 160.0 && File.Exists(large) ? large : Path.Combine(_baseDir, "cursors", styleKey, file);
        }

        private void WriteSwordFiles(string styleKey)
        {
            string dir = Path.Combine(_baseDir, "cursors", styleKey);
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
            {
                if (key != null)
                {
                    key.SetValue("Arrow", SwordAnimation(styleKey, "normal.ani"));
                    key.SetValue("Hand", SwordAnimation(styleKey, "link.ani"));
                    key.SetValue("Wait", SwordAnimation(styleKey, "busy.ani"));
                    key.SetValue("AppStarting", SwordAnimation(styleKey, "working.ani"));
                    key.SetValue("Help", SwordAnimation(styleKey, "help.ani"));
                    key.SetValue("IBeam", Path.Combine(dir, "ibeam.cur"));
                    key.SetValue("Crosshair", Path.Combine(dir, "cross.cur"));
                    key.SetValue("SizeNS", Path.Combine(dir, "ns.cur"));
                    key.SetValue("SizeWE", Path.Combine(dir, "we.cur"));
                    key.SetValue("SizeNWSE", Path.Combine(dir, "nwse.cur"));
                    key.SetValue("SizeNESW", Path.Combine(dir, "nesw.cur"));
                    key.SetValue("SizeAll", Path.Combine(dir, "move.cur"));
                    key.SetValue("UpArrow", Path.Combine(dir, "up.cur"));
                    key.SetValue("No", Path.Combine(dir, "no.cur"));
                    key.SetValue("NWPen", SwordAnimation(styleKey, "normal.ani"));
                    key.SetValue("Person", SwordAnimation(styleKey, "link.ani"));
                    key.SetValue("Pin", SwordAnimation(styleKey, "link.ani"));
                    key.SetValue("", _engine.Themes[styleKey].DisplayName + " (Flying Sword)");
                    key.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                }
            }
        }

        /// <summary>
        /// Switches between the 160 px and 256 px files after the size or the display scale has changed.
        /// Returns true when Windows has to reload the pointers.
        /// </summary>
        private bool RefreshSwordFiles()
        {
            try
            {
                string arrow;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false)) arrow = key == null ? null : key.GetValue("Arrow") as string;
                string style = SwordTrailEngine.DetectCurrentStyleKey();
                // Leave the user's own pointers alone.
                if (arrow == null || !arrow.StartsWith(_baseDir + "\\", StringComparison.OrdinalIgnoreCase)) return false;
                if (string.Equals(arrow, SwordAnimation(style, "normal.ani"), StringComparison.OrdinalIgnoreCase)) return false;
                WriteSwordFiles(style);
                return true;
            }
            catch { return false; }
        }

        private void ApplySwordStyle(string styleKey)
        {
            try
            {
                string dir = Path.Combine(_baseDir, "cursors", styleKey);
                if (!Directory.Exists(dir)) return;
                if (!File.Exists(CursorBackupPath)) BackupCursors();
                WriteSwordFiles(styleKey);
                ReloadCursors();
                _engine.SetStyle(styleKey);
                UpdateTrayIconImage(styleKey);
                UpdateMenuChecks();
            }
            catch { }
        }

        /// <summary>Makes Windows use the pointers and the size stored in the registry.</summary>
        private static void ReloadCursors()
        {
            NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETCURSORS, 0, IntPtr.Zero, 0x02);
            // SPI_SETCURSORS reloads the files only. The size needs its own call, or it changes at the next login.
            int size = SwordTrailEngine.ReadCursorBaseSize();
            NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETCURSORSIZE, 0, new IntPtr(size), 0x01);
            // The size slider in Windows Settings: 1 = 32 px, 16 px per step. A stale value can override the size.
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility"))
            {
                key.SetValue("CursorSize", Math.Max(1, Math.Min(15, (size - 16) / 16)), RegistryValueKind.DWord);
            }
        }

        private void ApplySwordSize(int baseSize)
        {
            try
            {
                if (!File.Exists(CursorBackupPath)) BackupCursors();
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (key != null) key.SetValue("CursorBaseSize", baseSize, RegistryValueKind.DWord);
                }
                RefreshSwordFiles();
                ReloadCursors();
                _engine.RefreshTailOffset();
                UpdateMenuChecks();
            }
            catch { }
        }

        private void ToggleTrailEnabled()
        {
            _engine.Enabled = !_engine.Enabled;
            if (!_engine.Enabled)
            {
                _engine.ClearAll();
                for (int i = 0; i < _overlays.Count; i++) _overlays[i].ClearNow();
            }
            UpdateMenuChecks();
        }

        private void UpdateMenuChecks()
        {
            _miEnabled.Checked = _engine.Enabled;
            _miEnabled.Text = _engine.Enabled ? "剑尾特效：已开启" : "剑尾特效：已暂停";
            _miModeSmart.Checked = (_engine.Mode == TrailMode.Smart);
            _miModeTurbo.Checked = (_engine.Mode == TrailMode.Turbo);
            _miModeDragOnly.Checked = (_engine.Mode == TrailMode.DragOnly);
            _miLenShort.Checked = (_engine.LengthPreset == TrailLengthPreset.Short);
            _miLenMed.Checked = (_engine.LengthPreset == TrailLengthPreset.Medium);
            _miLenLong.Checked = (_engine.LengthPreset == TrailLengthPreset.Long);

            int curSize = SwordTrailEngine.ReadCursorBaseSize();
            _miSize48.Checked = (curSize <= 54);
            _miSize64.Checked = (curSize > 54 && curSize <= 78);
            _miSize96.Checked = (curSize > 78 && curSize <= 112);
            _miSize128.Checked = (curSize > 112);

            _miCircleEnable.Checked = _engine.CircleDetector.Enabled;
            _miCircleRequireCtrl.Checked = _engine.CircleDetector.RequireCtrl;
            _miArrBagua.Checked = (_engine.SelectedFormation == ArrayFormation.BaguaTiangang);
            _miArrFive.Checked = (_engine.SelectedFormation == ArrayFormation.FiveElements);
            _miArrCrown.Checked = (_engine.SelectedFormation == ArrayFormation.HeavenCrown);
            _miArrMyriad.Checked = (_engine.SelectedFormation == ArrayFormation.MyriadSwords);

            foreach (KeyValuePair<string, Forms.ToolStripMenuItem> kv in _styleItems)
            {
                kv.Value.Checked = (kv.Key == _engine.ActiveTheme.Key);
            }
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("FlyingSwordTrail");
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        private static string StartupCommand { get { return "\"" + Process.GetCurrentProcess().MainModule.FileName + "\" --startup"; } }

        /// <summary>The start entry holds a full path. Correct it after the user has moved the program.</summary>
        private void RepairStartupPath()
        {
            if (!IsStartupEnabled()) return;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key.GetValue("FlyingSwordTrail") as string != StartupCommand) key.SetValue("FlyingSwordTrail", StartupCommand);
                }
            }
            catch { }
        }

        private void ToggleStartup()
        {
            try
            {
                // A new Windows account may not have the Run key yet.
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (IsStartupEnabled()) { key.DeleteValue("FlyingSwordTrail", false); _miStartup.Checked = false; }
                    else { key.SetValue("FlyingSwordTrail", StartupCommand); _miStartup.Checked = true; }
                }
            }
            catch { }
        }

        // Every value under Control Panel\Cursors that this program writes. "" is the scheme name.
        private static readonly string[] CursorValueNames =
        {
            "Arrow", "Hand", "Wait", "AppStarting", "Help", "IBeam", "Crosshair", "SizeNS", "SizeWE", "SizeNWSE",
            "SizeNESW", "SizeAll", "UpArrow", "No", "NWPen", "Person", "Pin", "", "Scheme Source", "CursorBaseSize"
        };

        private string CursorBackupPath { get { return Path.Combine(_baseDir, "original_cursors_backup.json"); } }

        private void ApplyCursorsOnLaunch()
        {
            try
            {
                bool alreadySword = BackupCursors();
                if (!alreadySword) ApplySwordSize(128);
                ApplySwordStyle(_engine.ActiveTheme.Key);
            }
            catch (Exception ex)
            {
                // Without a backup the user could not get the old pointers back, so they stay unchanged.
                _trayIcon.ShowBalloonTip(4000, "仙侠飞剑鼠标", "鼠标指针备份失败，未更换指针：" + ex.Message, Forms.ToolTipIcon.Warning);
            }
        }

        /// <summary>
        /// Saves the user's pointers. Returns true when the sword pointers are already in use; those are never saved as the original.
        /// The file format matches apply_cursor.ps1.
        /// </summary>
        private bool BackupCursors()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            {
                string arrow = key.GetValue("Arrow") as string ?? "";
                if (arrow.EndsWith(@"\cursors\" + SwordTrailEngine.DetectCurrentStyleKey() + @"\normal.ani", StringComparison.OrdinalIgnoreCase))
                {
                    if (!File.Exists(CursorBackupPath))
                    {
                        // The pointers came from the folder version. Its backup holds the user's real pointers.
                        // An empty backup restores the Windows defaults.
                        string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(arrow), @"..\.."));
                        if (Path.GetFileName(root) == "large") root = Path.GetDirectoryName(root);
                        string old = Path.Combine(root, "original_cursors_backup.json");
                        if (File.Exists(old)) File.Copy(old, CursorBackupPath);
                        else File.WriteAllText(CursorBackupPath, "{}");
                    }
                    return true;
                }

                Dictionary<string, object> values = new Dictionary<string, object>();
                foreach (string name in key.GetValueNames())
                {
                    object v = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (v is string || v is int) values[name.Length == 0 ? "(default)" : name] = v;
                }
                File.WriteAllText(CursorBackupPath, new JavaScriptSerializer().Serialize(values));
                return false;
            }
        }

        private bool RestoreCursors()
        {
            try
            {
                if (!File.Exists(CursorBackupPath)) return false;
                Dictionary<string, object> values = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(CursorBackupPath));
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
                {
                    foreach (string name in CursorValueNames) key.DeleteValue(name, false);
                    foreach (KeyValuePair<string, object> kv in values)
                    {
                        string name = kv.Key == "(default)" ? "" : kv.Key;
                        if (kv.Value is int) key.SetValue(name, kv.Value, RegistryValueKind.DWord);
                        else
                        {
                            string text = kv.Value as string ?? "";
                            key.SetValue(name, text, text.Contains("%") ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                        }
                    }
                }
                ReloadCursors();
                _engine.RefreshTailOffset();
                UpdateMenuChecks();
                return true;
            }
            catch { return false; }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SleepRenderLoop();
            if (_fallbackTimer != null) { _fallbackTimer.Stop(); _fallbackTimer = null; }
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (_hookDispatcher != null) { _hookDispatcher.InvokeShutdown(); _hookDispatcher = null; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            for (int i = 0; i < _overlays.Count; i++) { try { _overlays[i].Close(); } catch { } }
            base.OnExit(e);
        }
#endif

        /// <summary>
        /// Renders a 1600x900 16:9 cinema-frame preview of the Mortal Cultivation Da Geng 72-Sword Array!
        /// </summary>
        public static void RenderArrayPreview(string outPngPath, string baseDir)
        {
            const int W = 1600;
            const int H = 900;
            SwordTrailEngine eng = new SwordTrailEngine(baseDir);

            List<MonitorInfoData> fakeMons = new List<MonitorInfoData>();
            MonitorInfoData m = new MonitorInfoData();
            m.Left = 0; m.Top = 0; m.Right = W; m.Bottom = H; m.DpiX = 96; m.DpiY = 96; m.IsPrimary = true;
            fakeMons.Add(m);

            ContainerVisual scene = new ContainerVisual();
            DrawingVisual sky = new DrawingVisual();
            using (DrawingContext dc = sky.RenderOpen()) dc.DrawRectangle(FxCache.Solid(Color.FromRgb(8, 14, 16)), null, new Rect(0, 0, W, H));
            EffectLayers layers = new EffectLayers();
            scene.Children.Add(sky);
            scene.Children.Add(layers);
            SwordArrayEffect arr = new SwordArrayEffect();
            arr.Trigger(W * 0.5, H * 0.5, 0.0, ArrayFormation.HeavenCrown, eng.Themes["qingming"], eng.Themes, fakeMons);
            arr.Draw(layers, 0, 0, 1.0, 1.0, W, H, 4.0, eng.Assets);

            RenderTargetBitmap rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(scene);
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            Directory.CreateDirectory(Path.GetDirectoryName(outPngPath));
            using (FileStream fs = File.Create(outPngPath)) enc.Save(fs);
        }

        /// <summary>
        /// Also supports automated unit test of the 3-circles-in-3s gesture recognizer!
        /// </summary>
        public static int RunSelfTest(string baseDir)
        {
            CircleGestureDetector det = new CircleGestureDetector();
            double tx, ty;
            // 1. Ensure normal zig-zag does NOT trigger
            bool falseTrig = false;
            double t = 0.0;
            for (int i = 0; i < 60; i++)
            {
                t += 0.02;
                double x = 400 + (i % 2 == 0 ? 120 : -120);
                double y = 300 + i * 3;
                if (det.AddPoint(x, y, t, out tx, out ty)) falseTrig = true;
            }
            if (falseTrig) { Console.WriteLine("FAIL: Zig-zag falsely triggered!"); return 1; }

            // 2. Ensure flat 3:1 mouse shake ellipse does NOT trigger
            det.Reset();
            t = 2.0;
            for (int i = 0; i <= 100; i++)
            {
                t += 0.02;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 140.0;
                double y = 540.0 + Math.Sin(ang) * 42.0; // aspect 0.30 < 0.52
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Flat shake ellipse falsely triggered!"); return 4; }
            }

            // 3. Ensure tiny micro-circles (diameter 60px) do NOT trigger
            det.Reset();
            t = 5.0;
            for (int i = 0; i <= 100; i++)
            {
                t += 0.02;
                double ang = (i / 25.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 30.0;
                double y = 540.0 + Math.Sin(ang) * 30.0;
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Tiny micro-circle falsely triggered!"); return 5; }
            }

            // 4. Ensure drifting spiral / UI wandering loop does NOT trigger
            det.Reset();
            t = 8.0;
            for (int i = 0; i <= 100; i++)
            {
                t += 0.02;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double r = 40.0 + i * 2.8;
                double x = 500.0 + i * 5.0 + Math.Cos(ang) * r;
                double y = 400.0 + Math.Sin(ang) * r;
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Drifting spiral falsely triggered!"); return 6; }
            }

            // 5. Ensure paused / fragmented circles (0.55s pause mid-way) do NOT trigger
            det.Reset();
            t = 12.0;
            for (int i = 0; i <= 95; i++)
            {
                t += (i == 45) ? 0.55 : 0.02;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 105.0;
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Paused fragmented circles falsely triggered!"); return 7; }
            }

            // 6. Ensure ultra-fast sensor burst (3 circles in 0.25s) does NOT trigger
            det.Reset();
            t = 15.0;
            for (int i = 0; i <= 95; i++)
            {
                t += 0.0025;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 105.0;
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Ultra-fast sensor burst falsely triggered!"); return 9; }
            }

            // 7. Ensure 3 deliberate circles within 1.8s DO trigger cleanly
            det.Reset();
            bool triggered = false;
            double trigAt = 0.0;
            t = 18.0;
            for (int i = 0; i <= 95; i++)
            {
                t += 0.02;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 105.0;
                if (det.AddPoint(x, y, t, out tx, out ty))
                {
                    triggered = true;
                    trigAt = t - 18.0;
                    Console.WriteLine(string.Format("PASS: 3-circle gesture triggered at t={0:F2}s center=({1:F0},{2:F0})", trigAt, tx, ty));
                    break;
                }
            }
            if (!triggered) { Console.WriteLine("FAIL: 3 circles did not trigger!"); return 2; }

            // 8. Ensure cooldown blocks immediate re-trigger within 10s
            t += 0.5;
            for (int i = 0; i <= 95; i++)
            {
                t += 0.02;
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 105.0;
                if (det.AddPoint(x, y, t, out tx, out ty)) { Console.WriteLine("FAIL: Triggered during cooldown!"); return 8; }
            }

            // 9. Ensure 3 slow circles taking 4.5s (> 3.0s) do NOT trigger!
            det.Reset();
            bool slowTrig = false;
            t = 35.0;
            for (int i = 0; i <= 95; i++)
            {
                t += 0.05; // 4.75 seconds total -> should NOT trigger within 3.0s window!
                double ang = -(i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 110.0;
                if (det.AddPoint(x, y, t, out tx, out ty)) slowTrig = true;
            }
            if (slowTrig) { Console.WriteLine("FAIL: Slow 4.5s circles falsely triggered!"); return 3; }

            Console.WriteLine("ALL GESTURE SELF-TESTS PASSED!");
            return 0;
        }
    }

#if !MAC
    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        // Only the single-file build embeds this resource. See build.ps1.
        private const string AssetsResource = "assets.zip";

        /// <summary>
        /// Unpacks the embedded assets and returns their folder.
        /// Windows loads pointers from file paths at every login, so the folder must be permanent, not a temp folder.
        /// </summary>
        private static string ExtractAssets()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlyingSwordTrail");
            Directory.CreateDirectory(dir);
            string marker = Path.Combine(dir, "assets.version");
            string version = typeof(Program).Module.ModuleVersionId.ToString();
            bool sameVersion = File.Exists(marker) && File.ReadAllText(marker) == version;
            using (ZipArchive zip = new ZipArchive(typeof(Program).Assembly.GetManifestResourceStream(AssetsResource), ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    FileInfo file = new FileInfo(Path.Combine(dir, entry.FullName.Replace('/', '\\')));
                    if (sameVersion && file.Exists && file.Length == entry.Length) continue;
                    file.Directory.Create();
                    using (Stream src = entry.Open())
                    using (FileStream dst = file.Create()) src.CopyTo(dst);
                }
            }
            // Written last, so an interrupted unpack is repeated on the next start.
            File.WriteAllText(marker, version);
            return dir;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            bool standalone = typeof(Program).Assembly.GetManifestResourceInfo(AssetsResource) != null;
            bool atLogin = args != null && args.Length >= 1 && args[0] == "--startup";

            if (standalone && args != null && args.Length >= 1 && !atLogin) baseDir = ExtractAssets();
            if (args != null && args.Length >= 2 && args[0] == "--preview-array")
            {
                FlyingSwordApp.RenderArrayPreview(args[1], baseDir);
                return;
            }
            if (args != null && args.Length >= 1 && args[0] == "--self-test")
            {
                int rc = FlyingSwordApp.RunSelfTest(baseDir);
                Environment.Exit(rc);
                return;
            }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\FlyingSwordTrailOverlay_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                if (standalone && !atLogin) MessageBox.Show("飞剑鼠标已经在运行，请在屏幕右下角的托盘里找飞剑图标。\n如果运行的是旧版本，请先右键图标退出，再打开本程序。", "仙侠飞剑鼠标");
                return;
            }

            try
            {
                if (standalone)
                {
                    try { baseDir = ExtractAssets(); }
                    catch (Exception ex)
                    {
                        MessageBox.Show("释放素材失败，程序无法启动：\n" + ex.Message, "仙侠飞剑鼠标");
                        return;
                    }
                }
                // At login the pointers stay as the user left them, including restored defaults.
                FlyingSwordApp app = new FlyingSwordApp(baseDir, standalone && !atLogin);
                app.Run();
            }
            finally
            {
                try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                try { _singleInstanceMutex.Dispose(); } catch { }
            }
        }
    }
#endif
}

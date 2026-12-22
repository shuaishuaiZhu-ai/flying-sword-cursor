using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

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
        BaguaTiangang = 0, // 八卦天罡剑阵 (Current equipped sword, 26 swords + Bagua & Taiji)
        FiveElements = 1,  // 五行圣剑大阵 (All 5 legendary swords together + Pentagram!)
        HeavenCrown = 2    // 万剑降临 · 剑域天幕 (30 giant swords in majestic celestial crown!)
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
        public double DpiX, DpiY;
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
        private double _cooldownUntil;

        public bool Enabled = true;
        public double ChargeProgress; // 0..1 live visual charge feedback once >= 1.2 circles spun!
        public double ChargeCenterX;
        public double ChargeCenterY;
        public double ChargeRadius;
        public double LastUpdateTime;

        private const double WindowSeconds = 3.0;
        private const double TriggerRadians = 2.72 * 2.0 * Math.PI; // ~2.72-3.0 natural circles within 3.0s

        public void Reset()
        {
            _pts.Clear();
            _lastX = double.NaN;
            _prevVx = double.NaN;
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

            if (double.IsNaN(_lastX))
            {
                _lastX = x; _lastY = y;
                return false;
            }

            double vx = x - _lastX;
            double vy = y - _lastY;
            double len = Math.Sqrt(vx * vx + vy * vy);
            if (len < 9.0) return false; // ignore micro-jitter

            double dTheta = 0.0;
            if (!double.IsNaN(_prevVx))
            {
                double cross = _prevVx * vy - _prevVy * vx;
                double dot = _prevVx * vx + _prevVy * vy;
                dTheta = Math.Atan2(cross, dot);
                // Guard against single-step sharp teleport reversals
                if (dTheta > 1.75) dTheta = 1.75;
                if (dTheta < -1.75) dTheta = -1.75;
            }

            GSample s = new GSample();
            s.X = x; s.Y = y; s.Time = now; s.DTheta = dTheta; s.SegLen = len;
            _pts.Add(s);

            _lastX = x; _lastY = y;
            _prevVx = vx; _prevVy = vy;

            // Prune samples older than 3.0s
            double cutoff = now - WindowSeconds;
            int rm = 0;
            while (rm < _pts.Count && _pts[rm].Time < cutoff) rm++;
            if (rm > 0) _pts.RemoveRange(0, rm);

            if (_pts.Count < 14)
            {
                ChargeProgress = 0.0;
                return false;
            }

            // Scan backward inside the 3.0s window to find maximum consistent circular winding!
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

                if (cnt >= 10 && absSum > 0.1)
                {
                    double consistency = Math.Abs(net) / absSum;
                    double bw = maxX - minX;
                    double bh = maxY - minY;
                    double minSide = Math.Min(bw, bh);
                    double maxSide = Math.Max(1.0, Math.Max(bw, bh));
                    double aspect = minSide / maxSide;

                    if (consistency >= 0.65 && minSide >= 52.0 && aspect >= 0.34)
                    {
                        double circles = Math.Abs(net) / (2.0 * Math.PI);
                        double ch = (circles - 1.15) / (2.72 - 1.15);
                        if (ch > bestCharge)
                        {
                            bestCharge = ch;
                            bestCx = sumX / cnt;
                            bestCy = sumY / cnt;
                            bestR = Math.Max(60.0, Math.Min(210.0, (bw + bh) * 0.28));
                        }

                        if (Math.Abs(net) >= TriggerRadians && pathLen >= 560.0)
                        {
                            triggerX = sumX / cnt;
                            triggerY = sumY / cnt;
                            _cooldownUntil = now + 4.8;
                            Reset();
                            return true;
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
            if (now - LastUpdateTime > 0.45)
            {
                ChargeProgress *= 0.84;
                if (ChargeProgress < 0.02) ChargeProgress = 0.0;
            }
        }
    }

    /// <summary>
    /// Epic Screen-Wide Xianxia Sword Array VFX Renderer (霸气高精剑阵):
    ///   1. BaguaTiangang (八卦天罡剑阵): Intricate 72-tick bronze/jade celestial astrolabe, 8 framed Bagua
    ///      plaques, double-bezel octagram, sculpted filled Taiji Yin-Yang core, 26 orbiting/sentinel swords!
    ///   2. FiveElements (五行圣剑大阵): 10-petal glowing Celestial Lotus Crown, fractal dual pentagrams,
    ///      5 bespoke elemental medallion crests (Wood/Fire/Thunder/Ice/Gold), 25 all-5-element legendary swords!
    ///   3. HeavenCrown (万剑降临 · 72剑诛仙大阵): COMPLETELY UNIQUE sky-opening Celestial Sword Gate &
    ///      12-point Lock-On Seal + EXACTLY 72 HIGH-RES FLYING SWORDS (36 outer dome + 24 mid converging
    ///      phalanx + 12 inner phantom vortex) with staggered domino summoning & 72-comet volley finale!
    /// </summary>
    public class SwordArrayEffect
    {
        private class ArrayMote
        {
            public double Angle, Radius, SpeedR, SpeedA, Size, Phase;
            public Color Col;
        }

        private class FloatingPetal
        {
            public double StartX, StartY, Vx, Vy, Size, Angle, Spin, FlipPhase, FlipSpeed, Depth;
            public Color ColBase, ColTip;
        }

        public bool IsActive;
        public double StartTime;
        public double CenterX; // physical screen px
        public double CenterY; // physical screen px
        public double FitScale = 1.0; // auto-fits grand 72-sword array cleanly inside any screen height!
        public double Duration = 5.5;
        public ArrayFormation Formation;
        public SwordTheme Theme;

        private readonly List<ArrayMote> _motes = new List<ArrayMote>(80);
        private readonly List<FloatingPetal> _petals = new List<FloatingPetal>(48);
        private readonly Random _rng = new Random();

        // Standard 8 Bagua trigram binary masks (3 bits: 1=solid Yang bar, 0=broken Yin bar)
        private static readonly int[] BaguaMasks = new int[] { 7, 3, 5, 1, 6, 2, 4, 0 };

        public void Trigger(double cx, double cy, double now, ArrayFormation formation, SwordTheme theme, List<MonitorInfoData> monitors)
        {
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
            if (targetMon != null)
            {
                double monHdip = targetMon.Height * (96.0 / targetMon.DpiY);
                double monWdip = targetMon.Width * (96.0 / targetMon.DpiX);
                double neededH = (formation == ArrayFormation.HeavenCrown) ? 1060.0 : 880.0;
                double neededW = (formation == ArrayFormation.HeavenCrown) ? 1060.0 : 880.0;
                FitScale = Clamp(Math.Min(monHdip * 0.96 / neededH, monWdip * 0.96 / neededW), 0.58, 1.25);

                double marginX = Math.Min(neededW * 0.44 * FitScale * (targetMon.DpiX / 96.0), targetMon.Width * 0.46);
                double marginY = Math.Min(neededH * 0.44 * FitScale * (targetMon.DpiY / 96.0), targetMon.Height * 0.46);
                cx = Clamp(cx, targetMon.Left + marginX, targetMon.Right - marginX);
                cy = Clamp(cy, targetMon.Top + marginY, targetMon.Bottom - marginY);
            }
            else
            {
                FitScale = 1.0;
            }

            IsActive = true;
            StartTime = now;
            CenterX = cx;
            CenterY = cy;
            Formation = formation;
            Theme = theme;
            Duration = (formation == ArrayFormation.HeavenCrown) ? 6.2 : 5.3;

            _motes.Clear();
            int moteCount = (formation == ArrayFormation.HeavenCrown) ? 78 : 56;
            for (int i = 0; i < moteCount; i++)
            {
                ArrayMote m = new ArrayMote();
                m.Angle = _rng.NextDouble() * Math.PI * 2.0;
                m.Radius = 45.0 + _rng.NextDouble() * (formation == ArrayFormation.HeavenCrown ? 520.0 : 350.0);
                m.SpeedR = 14.0 + _rng.NextDouble() * 62.0;
                m.SpeedA = (_rng.NextDouble() < 0.5 ? 1.0 : -1.0) * (0.28 + _rng.NextDouble() * 0.95);
                m.Size = 2.4 + _rng.NextDouble() * 4.5;
                m.Phase = _rng.NextDouble() * Math.PI * 2.0;
                m.Col = (_rng.NextDouble() < 0.45) ? theme.RuneSecondary : theme.RunePrimary;
                _motes.Add(m);
            }

            // Drifting, tumbling purple-violet spirit petals (凡人修仙传大庚剑阵名场面紫色落花!)
            _petals.Clear();
            if (formation == ArrayFormation.HeavenCrown)
            {
                for (int i = 0; i < 36; i++)
                {
                    FloatingPetal p = new FloatingPetal();
                    double a = _rng.NextDouble() * Math.PI * 2.0;
                    double r = 55.0 + _rng.NextDouble() * 520.0;
                    p.StartX = Math.Cos(a) * r;
                    p.StartY = Math.Sin(a) * r;
                    double driftA = a + (_rng.NextDouble() - 0.5) * 1.1;
                    double spd = 22.0 + _rng.NextDouble() * 58.0;
                    p.Vx = Math.Cos(driftA) * spd;
                    p.Vy = Math.Sin(driftA) * spd + 14.0;
                    p.Depth = 0.45 + _rng.NextDouble() * 0.95;
                    p.Size = (7.5 + _rng.NextDouble() * 14.5) * p.Depth;
                    p.Angle = _rng.NextDouble() * Math.PI * 2.0;
                    p.Spin = (_rng.NextDouble() - 0.5) * 2.8;
                    p.FlipPhase = _rng.NextDouble() * Math.PI * 2.0;
                    p.FlipSpeed = 1.6 + _rng.NextDouble() * 2.6;
                    bool bright = _rng.NextDouble() < 0.55;
                    p.ColBase = bright ? Color.FromRgb(186, 86, 245) : Color.FromRgb(142, 56, 212);
                    p.ColTip = bright ? Color.FromRgb(236, 185, 255) : Color.FromRgb(204, 128, 252);
                    _petals.Add(p);
                }
            }
        }

        public void Update(double now)
        {
            if (!IsActive) return;
            if (now - StartTime >= Duration) IsActive = false;
        }

        public void ExpandBounds(ref double minX, ref double minY, ref double maxX, ref double maxY)
        {
            if (!IsActive) return;
            const double R = 1350.0;
            if (CenterX - R < minX) minX = CenterX - R;
            if (CenterY - R < minY) minY = CenterY - R;
            if (CenterX + R > maxX) maxX = CenterX + R;
            if (CenterY + R > maxY) maxY = CenterY + R;
        }

        public void Draw(
            DrawingContext dc,
            double originX,
            double originY,
            double scaleX,
            double scaleY,
            double now,
            Dictionary<string, BitmapSource> sprites,
            Dictionary<string, BitmapSource> arrayBlades,
            Dictionary<string, SwordTheme> allThemes)
        {
            if (!IsActive) return;
            double age = now - StartTime;
            if (age < 0.0 || age >= Duration) return;

            double cx = (CenterX - originX) * scaleX;
            double cy = (CenterY - originY) * scaleY;
            double sc = scaleX * FitScale;

            if (Formation == ArrayFormation.HeavenCrown)
            {
                DrawDaGeng72SwordsArray(dc, cx, cy, sc, age, arrayBlades, sprites, allThemes);
                return;
            }

            // BaguaTiangang & FiveElements shared 3-act timing with distinct ultra-detailed architectures!
            double openT = Clamp(age / 0.65, 0.0, 1.0);
            double openEase = 1.0 - Math.Pow(1.0 - openT, 3.0);
            double launchStart = 3.70;
            double launchT = Clamp((age - launchStart) / (Duration - launchStart), 0.0, 1.0);
            double chargeFlash = 0.0;
            if (age >= launchStart - 0.25 && age <= launchStart + 0.22)
            {
                chargeFlash = Math.Sin(((age - (launchStart - 0.25)) / 0.47) * Math.PI);
            }
            double ringFade = (age < 0.26) ? (age / 0.26) : ((age > launchStart + 0.45) ? Clamp(1.0 - (age - (launchStart + 0.45)) / 1.15, 0.0, 1.0) : 1.0);
            double arrayScale = openEase * (1.0 + 0.14 * Math.Pow(launchT, 2.0));

            Color cPrim = Theme.RunePrimary;
            Color cSec = Theme.RuneSecondary;
            Color cWhite = Color.FromRgb(250, 255, 253);

            // 1. Rich Multi-Stop Ambient Celestial Sanctuary Aura
            if (ringFade > 0.02)
            {
                double haloR = 420.0 * arrayScale * sc;
                RadialGradientBrush halo = new RadialGradientBrush(
                    Color.FromArgb((byte)(ringFade * (82 + 60 * chargeFlash)), cPrim.R, cPrim.G, cPrim.B),
                    Color.FromArgb(0, cPrim.R, cPrim.G, cPrim.B));
                halo.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(ringFade * 48), cSec.R, cSec.G, cSec.B), 0.46));
                halo.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(ringFade * 18), cPrim.R, cPrim.G, cPrim.B), 0.78));
                halo.Freeze();
                dc.DrawEllipse(halo, null, new Point(cx, cy), haloR, haloR);
            }

            // 2. Ignition & Finale Shockwaves
            if (age < 0.92)
            {
                double st = age / 0.92;
                double se = 1.0 - Math.Pow(1.0 - st, 3.0);
                double sf = Math.Pow(1.0 - st, 1.6);
                DrawGlowRing(dc, cx, cy, (18.0 + 490.0 * se) * sc, cPrim, cWhite, sf, 10.5 * (1.0 - 0.6 * st) * sc);
                DrawGlowRing(dc, cx, cy, (10.0 + 360.0 * se) * sc, cSec, cWhite, sf * 0.85, 5.5 * (1.0 - 0.5 * st) * sc);
            }
            if (age > launchStart - 0.04 && age < launchStart + 0.92)
            {
                double st = (age - (launchStart - 0.04)) / 0.96;
                double se = 1.0 - Math.Pow(1.0 - st, 2.8);
                double sf = Math.Pow(1.0 - st, 1.5);
                DrawGlowRing(dc, cx, cy, (60.0 + 640.0 * se) * sc, cSec, cWhite, sf, 13.0 * (1.0 - 0.6 * st) * sc);
            }

            // 3. Ultra-Detailed Formation Sacred Geometry
            if (ringFade > 0.02)
            {
                if (Formation == ArrayFormation.FiveElements)
                {
                    DrawMasterFiveElementsArchitecture(dc, cx, cy, arrayScale, age, ringFade, chargeFlash, allThemes, sc);
                }
                else
                {
                    DrawMasterBaguaArchitecture(dc, cx, cy, arrayScale, age, ringFade, chargeFlash, cPrim, cSec, cWhite, sc);
                }
            }

            // 4. Swirling Spirit Motes
            DrawArrayMotes(dc, cx, cy, sc, age, openEase, launchT, ringFade);

            // 5. High-Res Summoned Flying Swords
            DrawBaguaOrFiveSwords(dc, cx, cy, sc, age, openEase, launchT, chargeFlash, sprites, allThemes);
        }

        // =========================================================================================
        // FORMATION 1: MASTERWORK BAGUA TIANGANG ASTROLABE (高精八卦天罡剑阵)
        // =========================================================================================
        private void DrawMasterBaguaArchitecture(
            DrawingContext dc, double cx, double cy, double arrayScale, double age,
            double fade, double flash, Color cPrim, Color cSec, Color cWhite, double sc)
        {
            double rOuter = 348.0 * arrayScale * sc;
            double rPlaque = 290.0 * arrayScale * sc;
            double rMid = 234.0 * arrayScale * sc;
            double rCorridor = 178.0 * arrayScale * sc;
            double rInner = 118.0 * arrayScale * sc;

            // Subtle translucent dark-jade sanctum disc inside outer ring so fine filigree pops even on pure white screens!
            RadialGradientBrush disc = new RadialGradientBrush(
                Color.FromArgb((byte)(fade * 58), 4, 18, 22),
                Color.FromArgb((byte)(fade * 12), 4, 18, 22));
            disc.Freeze();
            dc.DrawEllipse(disc, null, new Point(cx, cy), rOuter, rOuter);

            // Triple-Bezel Outer Celestial Astrolabe Ring with 72 Fine Degree Graduations!
            DrawGlowRing(dc, cx, cy, rOuter, cPrim, cWhite, fade * 0.94, 3.0 * sc);
            DrawGlowRing(dc, cx, cy, rOuter * 0.962, cSec, cWhite, fade * 0.78, 1.5 * sc);
            DrawGlowRing(dc, cx, cy, rOuter * 0.918, cPrim, cWhite, fade * 0.65, 1.2 * sc);
            DrawAstrolabeGraduations(dc, cx, cy, rOuter * 0.918, rOuter * 0.962, 72, age * 0.25, cSec, cWhite, fade * 0.85, sc);

            // 8 Radial Celestial Meridian Spokes + Ornate Corner Cloud-Jewel Nodes
            double baguaRot = age * 0.28;
            Pen spokePen = new Pen(new SolidColorBrush(Color.FromArgb((byte)(fade * 88), cSec.R, cSec.G, cSec.B)), 1.3 * sc);
            spokePen.Freeze();
            for (int k = 0; k < 8; k++)
            {
                double a = baguaRot + k * Math.PI * 0.25 + Math.PI * 0.125;
                dc.DrawLine(spokePen,
                    new Point(cx + Math.Cos(a) * rMid, cy + Math.Sin(a) * rMid),
                    new Point(cx + Math.Cos(a) * rOuter * 0.918, cy + Math.Sin(a) * rOuter * 0.918));
                // Glowing meridian pearl at outer rim!
                double px = cx + Math.Cos(a) * rOuter * 0.962;
                double py = cy + Math.Sin(a) * rOuter * 0.962;
                DrawMiniStar(dc, px, py, 9.0 * sc, 2.8 * sc, a, Color.FromArgb((byte)(fade * 245), cWhite.R, cWhite.G, cWhite.B), Color.FromArgb((byte)(fade * 130), cSec.R, cSec.G, cSec.B));
            }

            // 8 Sculpted Hexagonal Bagua Medallion Plaques framing each crisp Bagua Trigram (☰☱☲☳☴☵☶☷)!
            DrawFramedBaguaPlaques(dc, cx, cy, rPlaque, baguaRot, cPrim, cSec, cWhite, fade * 0.95, sc);

            // Mid Celestial Ring + Double-Bezel Counter-Rotating Sacred Octagram (双线精雕八芒星阵!)
            DrawGlowRing(dc, cx, cy, rMid, cPrim, cWhite, fade * 0.92, 2.6 * sc);
            DrawGlowRing(dc, cx, cy, rMid * 0.955, cSec, cWhite, fade * 0.55, 1.1 * sc);
            double octRot = -age * 0.46;
            DrawDoubleBezelPolygon(dc, cx, cy, rMid * 0.95, rMid * 0.895, 4, octRot, cPrim, cWhite, fade * 0.86, sc);
            DrawDoubleBezelPolygon(dc, cx, cy, rMid * 0.95, rMid * 0.895, 4, octRot + Math.PI * 0.25, cSec, cWhite, fade * 0.86, sc);

            // Glowing Star-Jewel Beacons at all 8 Octagram Tips!
            for (int k = 0; k < 8; k++)
            {
                double a = octRot + k * Math.PI * 0.25;
                double vx = cx + Math.Cos(a) * rMid * 0.95;
                double vy = cy + Math.Sin(a) * rMid * 0.95;
                DrawMiniStar(dc, vx, vy, 11.5 * sc, 3.2 * sc, a, Color.FromArgb((byte)(fade * 248), cWhite.R, cWhite.G, cWhite.B), Color.FromArgb((byte)(fade * 145), cSec.R, cSec.G, cSec.B));
            }

            // Inner Dotted Corridor Ring with 16 Orbiting Spirit Pearls + Ancient Seal Talisman Bars!
            DrawGlowRing(dc, cx, cy, rCorridor, cSec, cWhite, fade * 0.45, 1.0 * sc);
            DrawOrbitingPearlChain(dc, cx, cy, (rInner + rCorridor) * 0.5, 16, age * 0.72, cPrim, cSec, cWhite, fade * 0.82, sc);

            // Inner Sanctum Double Ring + Sculpted Filled Luminous Yin-Yang Taiji Core (精细太极阴阳鱼!)
            DrawGlowRing(dc, cx, cy, rInner, cSec, cWhite, fade * 0.92, 2.4 * sc);
            DrawGlowRing(dc, cx, cy, rInner * 0.88, cPrim, cWhite, fade * 0.65, 1.2 * sc);
            DrawSculptedTaijiCore(dc, cx, cy, rInner * 0.76, age * 1.10, cPrim, cSec, cWhite, fade * (0.90 + 0.10 * flash), sc);
        }

        // =========================================================================================
        // FORMATION 2: MASTERWORK FIVE-ELEMENTS LOTUS SANCTUARY (高精五行圣剑大阵)
        // =========================================================================================
        private void DrawMasterFiveElementsArchitecture(
            DrawingContext dc, double cx, double cy, double arrayScale, double age,
            double fade, double flash, Dictionary<string, SwordTheme> allThemes, double sc)
        {
            double rCrown = 352.0 * arrayScale * sc;
            double rOuter = 315.0 * arrayScale * sc;
            double rMid = 224.0 * arrayScale * sc;
            double rInner = 114.0 * arrayScale * sc;

            Color cGold = Color.FromRgb(255, 224, 96);
            Color cWhite = Color.FromRgb(252, 255, 250);

            Color[] elemCols = new Color[5];
            for (int i = 0; i < 5; i++)
            {
                string k = SwordTheme.AllKeys[i];
                elemCols[i] = allThemes.ContainsKey(k) ? allThemes[k].RunePrimary : cGold;
            }

            // Subtle dark sanctuary disc for vivid contrast on white backgrounds
            RadialGradientBrush disc = new RadialGradientBrush(
                Color.FromArgb((byte)(fade * 56), 12, 14, 24),
                Color.FromArgb((byte)(fade * 10), 12, 14, 24));
            disc.Freeze();
            dc.DrawEllipse(disc, null, new Point(cx, cy), rCrown, rCrown);

            // 1. Ornate 10-Petal Geometric Celestial Lotus Crown (十瓣五行神莲外环)!
            double lotusRot = -age * 0.24;
            DrawCelestialLotusCrown(dc, cx, cy, rOuter * 0.92, rCrown, 10, lotusRot, elemCols, cWhite, fade * 0.88, sc);

            // 2. Triple-Ring Golden Celestial Perimeter with 60 fine ticks
            DrawGlowRing(dc, cx, cy, rOuter, cGold, cWhite, fade * 0.90, 2.6 * sc);
            DrawGlowRing(dc, cx, cy, rOuter * 0.945, cGold, cWhite, fade * 0.55, 1.2 * sc);
            DrawAstrolabeGraduations(dc, cx, cy, rOuter * 0.945, rOuter, 60, -age * 0.30, cGold, cWhite, fade * 0.72, sc);

            // 3. Fractal Dual Pentagrams (Outer 5-Element Star + Outer Pentagon + Inner Inverted Miniature Pentagram!)
            double pRot = age * 0.36;
            Point[] verts = new Point[5];
            Point[] innerVerts = new Point[5];
            for (int i = 0; i < 5; i++)
            {
                double a = pRot - Math.PI * 0.5 + i * (2.0 * Math.PI / 5.0);
                verts[i] = new Point(cx + Math.Cos(a) * rOuter * 0.92, cy + Math.Sin(a) * rOuter * 0.92);
                double ai = a + Math.PI * 0.2;
                innerVerts[i] = new Point(cx + Math.Cos(ai) * rMid * 0.68, cy + Math.Sin(ai) * rMid * 0.68);
            }

            // Outer glowing elemental pentagon rim
            for (int i = 0; i < 5; i++)
            {
                int next = (i + 1) % 5;
                DrawGradientGlowBeam(dc, verts[i], verts[next], elemCols[i], elemCols[next], cWhite, fade * 0.65, 2.0 * sc);
            }
            // Main 5-Element Sacred Star (double-bezel beams!)
            for (int i = 0; i < 5; i++)
            {
                int j = (i + 2) % 5;
                DrawGradientGlowBeam(dc, verts[i], verts[j], elemCols[i], elemCols[j], cWhite, fade * 0.94, 4.2 * sc);
            }
            // Inner counter-phase miniature golden pentagram
            for (int i = 0; i < 5; i++)
            {
                int j = (i + 2) % 5;
                DrawGradientGlowBeam(dc, innerVerts[i], innerVerts[j], elemCols[i], elemCols[j], cWhite, fade * 0.62, 1.8 * sc);
            }

            // 4. 5 Bespoke Intricate Elemental Medallion Crests at the 5 Vertices (木/火/雷/冰/金 专属纹章!)
            for (int i = 0; i < 5; i++)
            {
                DrawElementalMedallion(dc, verts[i].X, verts[i].Y, 32.0 * arrayScale * sc, i, elemCols[i], cWhite, age, fade * 0.96, sc);
            }

            // 5. Mid & Inner Golden Sanctum Rings + Sculpted Golden-White Taiji Core
            DrawGlowRing(dc, cx, cy, rMid, cGold, cWhite, fade * 0.78, 2.0 * sc);
            DrawOrbitingPearlChain(dc, cx, cy, (rInner + rMid * 0.72) * 0.5, 15, -age * 0.85, cGold, cGold, cWhite, fade * 0.75, sc);
            DrawGlowRing(dc, cx, cy, rInner, cGold, cWhite, fade * 0.90, 2.2 * sc);
            DrawSculptedTaijiCore(dc, cx, cy, rInner * 0.72, age * 1.15, cGold, Color.FromRgb(120, 255, 225), cWhite, fade * (0.90 + 0.10 * flash), sc);
        }

        // =========================================================================================
        // FORMATION 3: 《凡人修仙传》大庚剑阵 · 七十二口青竹蜂云剑 + 辟邪金雷 + 紫色落花瓣!
        //   Faithfully crafted from the iconic Han Li Da Geng Sword Array reference:
        //   - 72 elongated crystalline Qingzhu blades fanning radially outward in 3 3D depth layers (24+24+24=72!)
        //   - Dynamic crackling golden Bixie Divine Lightning webs bridging adjacent blades across the corona
        //   - Sweeping golden Gengjin sword-qi filaments & billowing emerald spirit mist
        //   - Iconic concentric DOUBLE GOLDEN ANCIENT SEAL-SCRIPT RUNE RINGS (金色上古篆文阵环)
        //   - Dense 72-spoke GOLDEN NEEDLE SUN-IRIS (72道密集金丝剑轮) around emerald central sanctum
        //   - Tumbling luminous purple-violet flower petals drifting across the entire screen!
        // =========================================================================================
        private void DrawDaGeng72SwordsArray(
            DrawingContext dc, double cx, double cy, double sc, double age,
            Dictionary<string, BitmapSource> arrayBlades, Dictionary<string, BitmapSource> sprites, Dictionary<string, SwordTheme> allThemes)
        {
            BitmapSource bladeBmp = null;
            if (!arrayBlades.TryGetValue(Theme.Key, out bladeBmp))
            {
                if (!sprites.TryGetValue(Theme.Key, out bladeBmp) && sprites.Count > 0)
                {
                    foreach (BitmapSource v in sprites.Values) { bladeBmp = v; break; }
                }
            }
            if (bladeBmp == null) return;

            double openT = Clamp(age / 0.85, 0.0, 1.0);
            double openEase = 1.0 - Math.Pow(1.0 - openT, 3.0);
            double launchStart = 4.35;
            double launchT = Clamp((age - launchStart) / (Duration - launchStart), 0.0, 1.0);
            double chargeFlash = 0.0;
            if (age >= launchStart - 0.35 && age <= launchStart + 0.28)
            {
                chargeFlash = Math.Sin(((age - (launchStart - 0.35)) / 0.63) * Math.PI);
            }
            double masterFade = (age < 0.28) ? (age / 0.28) : ((age > launchStart + 0.65) ? Clamp(1.0 - (age - (launchStart + 0.65)) / 1.20, 0.0, 1.0) : 1.0);

            Color cJade = Theme.RunePrimary;
            Color cGold = Color.FromRgb(255, 218, 86);
            Color cGoldHot = Color.FromRgb(255, 248, 195);
            Color cGoldDeep = Color.FromRgb(235, 165, 28);
            Color cWhite = Color.FromRgb(250, 255, 253);

            // 1. DEEP ATMOSPHERIC EMERALD-GOLD CORONA HALO (gives authentic cinematic depth!)
            if (masterFade > 0.02)
            {
                double rAmb = 580.0 * openEase * sc;
                RadialGradientBrush amb = new RadialGradientBrush(
                    Color.FromArgb((byte)(masterFade * (95 + 65 * chargeFlash)), cJade.R, cJade.G, cJade.B),
                    Color.FromArgb(0, cJade.R, cJade.G, cJade.B));
                amb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(masterFade * 62), 6, 42, 32), 0.34));
                amb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(masterFade * 36), cJade.R, cJade.G, cJade.B), 0.62));
                amb.Freeze();
                dc.DrawEllipse(amb, null, new Point(cx, cy), rAmb, rAmb);
            }

            // 2. IGNITION & FINALE SHOCKWAVES
            if (age < 0.95)
            {
                double st = age / 0.95;
                double se = 1.0 - Math.Pow(1.0 - st, 3.0);
                double sf = Math.Pow(1.0 - st, 1.6);
                DrawGlowRing(dc, cx, cy, (30.0 + 590.0 * se) * sc, cGold, cGoldHot, sf * 0.92, 9.0 * (1.0 - 0.6 * st) * sc);
                DrawGlowRing(dc, cx, cy, (18.0 + 460.0 * se) * sc, cJade, cWhite, sf * 0.85, 11.0 * (1.0 - 0.6 * st) * sc);
            }
            if (age > launchStart - 0.05 && age < launchStart + 1.05)
            {
                double st = (age - (launchStart - 0.05)) / 1.10;
                double se = 1.0 - Math.Pow(1.0 - st, 2.6);
                double sf = Math.Pow(1.0 - st, 1.4);
                DrawGlowRing(dc, cx, cy, (50.0 + 780.0 * se) * sc, cGold, cGoldHot, sf, 14.0 * (1.0 - 0.6 * st) * sc);
            }

            // 3. 72 口青竹蜂云剑 — THREE 3D DEPTH CORONAS OF LONG RADIANT CRYSTAL BLADES (24 + 24 + 24 = 72!)
            //    Drawn back-to-front for breathtaking anime 3D depth parallax!
            //    Tier 3 (Deep Background, 24 blades): offset +3.75 deg, L=285, W=40, baseR=86 -> tip=371, alpha=0.52
            //    Tier 2 (Mid Depth,       24 blades): offset +7.50 deg, L=368, W=48, baseR=98 -> tip=466, alpha=0.76
            //    Tier 1 (Foreground Hero, 24 blades): offset  0.00 deg, L=455, W=58, baseR=112-> tip=567, alpha=1.00
            DrawDaGengBladeLayer(dc, bladeBmp, cx, cy, sc, age, launchStart, 24, 3.75, 0.035, 86.0, 285.0, 40.0, 0.54, 0.06, 0.00, 920.0, chargeFlash, cJade, cGoldHot);
            DrawDaGengBladeLayer(dc, bladeBmp, cx, cy, sc, age, launchStart, 24, 7.50, -0.048, 98.0, 368.0, 48.0, 0.78, 0.14, 0.08, 1080.0, chargeFlash, cJade, cGoldHot);

            // Crackling Golden Bixie Lightning Web #1 (behind foreground hero blades, weaving mid-corona!)
            if (masterFade > 0.05 && launchT < 0.45)
            {
                double lFade = masterFade * openEase * (1.0 - launchT / 0.45);
                DrawGoldenLightningWeb(dc, cx, cy, 255.0 * openEase * sc, 24, age * 0.04 - 0.1, age, lFade * (0.85 + 0.35 * chargeFlash), cGold, cGoldHot, sc, 11);
            }

            // Foreground Towering 24 Hero 青竹蜂云剑!
            DrawDaGengBladeLayer(dc, bladeBmp, cx, cy, sc, age, launchStart, 24, 0.00, 0.058, 112.0, 458.0, 58.0, 1.00, 0.22, 0.16, 1260.0, chargeFlash, cJade, cGoldHot);

            // Crackling Golden Bixie Lightning Web #2 & Sweeping Golden Gengjin Sword-Qi Arcs across foreground blades!
            if (masterFade > 0.05 && launchT < 0.50)
            {
                double lFade = masterFade * openEase * (1.0 - launchT / 0.50);
                DrawGoldenLightningWeb(dc, cx, cy, 378.0 * openEase * sc, 24, age * 0.058, age, lFade * (0.95 + 0.40 * chargeFlash), cGold, cGoldHot, sc, 37);
                DrawSweepingGoldenFilaments(dc, cx, cy, 430.0 * openEase * sc, age, lFade * 0.88, cGoldDeep, cGoldHot, sc);
            }

            // 4. ICONIC CENTRAL GOLDEN RUNE RING + BILLOWING EMERALD SPIRIT MIST + 72-SPOKE GOLDEN SUN-IRIS CORE!
            //    Drawn cleanly ON TOP of the 72 blade hilts (exact layering of the reference frame!)
            if (masterFade > 0.02)
            {
                double coreScale = openEase * (1.0 + 0.12 * Math.Pow(launchT, 2.0));
                double rGoldOut = 172.0 * coreScale * sc;
                double rGoldMid = 152.0 * coreScale * sc;
                double rGoldIn  = 106.0 * coreScale * sc;
                double rIrisIn  = 42.0 * coreScale * sc;

                // 4a. Billowing Translucent Emerald Spirit-Mist Clouds (青冥灵雾) swirling inside the golden ring!
                DrawEmeraldSpiritMist(dc, cx, cy, rGoldIn * 0.92, rGoldOut * 1.02, age, masterFade * 0.92, cJade, sc);

                // 4b. Dark Translucent Inner Sanctuary Backdrop behind the 72 golden sun-iris spokes for blazing contrast!
                RadialGradientBrush centerBg = new RadialGradientBrush(
                    Color.FromArgb((byte)(masterFade * 195), 4, 20, 14),
                    Color.FromArgb((byte)(masterFade * 115), 6, 32, 22));
                centerBg.Freeze();
                dc.DrawEllipse(centerBg, null, new Point(cx, cy), rGoldIn * 1.02, rGoldIn * 1.02);

                // 4c. DENSE 72-SPOKE GOLDEN NEEDLE SUN-IRIS (72道密集金丝太阳剑轮 — exact centerpiece of the reference!)
                DrawDenseGoldenSunIris(dc, cx, cy, rIrisIn, rGoldIn * 0.96, 72, age * 0.20, cGold, cGoldHot, masterFade * (0.94 + 0.06 * chargeFlash), sc);

                // 4d. DOUBLE GOLDEN ANCIENT SEAL-SCRIPT RUNE RINGS (金色上古篆文双阵环!)
                DrawGlowRing(dc, cx, cy, rGoldOut, cGold, cGoldHot, masterFade * 0.98, 2.8 * sc);
                DrawGlowRing(dc, cx, cy, rGoldMid, cGoldDeep, cGoldHot, masterFade * 0.84, 1.5 * sc);
                DrawGlowRing(dc, cx, cy, rGoldIn,  cGold, cGoldHot, masterFade * 0.92, 2.2 * sc);

                // 32 Glowing Ancient Golden Seal-Script Runes etched around the golden outer track!
                DrawAncientGoldenSealRunes(dc, cx, cy, (rGoldMid + rGoldOut) * 0.5, 32, -age * 0.24, cGold, cGoldHot, masterFade * 0.95, sc);

                // 12 Glowing Golden Inner Talisman Pillars bridging inner gold ring & middle gold ring!
                DrawGoldenBridgePillars(dc, cx, cy, rGoldIn, rGoldMid, 12, age * 0.30, cGold, cGoldHot, masterFade * 0.90, sc);

                // 4e. Central Glowing Emerald Double Sanctum Core (中心青玉光环!)
                SolidColorBrush coreDisc = new SolidColorBrush(Color.FromArgb((byte)(masterFade * 215), 3, 24, 17));
                coreDisc.Freeze();
                dc.DrawEllipse(coreDisc, null, new Point(cx, cy), rIrisIn, rIrisIn);
                DrawGlowRing(dc, cx, cy, rIrisIn, cJade, cWhite, masterFade * 0.98, 2.6 * sc);
                DrawGlowRing(dc, cx, cy, rIrisIn * 0.72, cJade, cWhite, masterFade * 0.78, 1.4 * sc);

                // Subtle vertical golden-emerald spirit aura pillar at very heart
                RadialGradientBrush heartGlow = new RadialGradientBrush(
                    Color.FromArgb((byte)(masterFade * (195 + 55 * chargeFlash)), cWhite.R, cWhite.G, cWhite.B),
                    Color.FromArgb(0, cJade.R, cJade.G, cJade.B));
                heartGlow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(masterFade * 155), cJade.R, cJade.G, cJade.B), 0.45));
                heartGlow.Freeze();
                dc.DrawEllipse(heartGlow, null, new Point(cx, cy), rIrisIn * 0.62, rIrisIn * 0.62);
            }

            // 5. SWIRLING SPIRIT EMBERS + FLOATING TUMBLING PURPLE-VIOLET FLOWER PETALS (紫色落花瓣与灵尘!)
            DrawArrayMotes(dc, cx, cy, sc, age, openEase, launchT, masterFade);
            DrawFloatingPetals(dc, cx, cy, sc, age, masterFade);
        }

        private void DrawDaGengBladeLayer(
            DrawingContext dc, BitmapSource bladeBmp, double cx, double cy, double sc,
            double age, double launchStart, int count, double angleOffsetDeg, double rotSpeed,
            double baseHiltR, double bladeLen, double bladeW, double baseOpacity,
            double appearDelay, double launchDelay, double launchMaxDist, double chargeFlash,
            Color cJade, Color cGoldHot)
        {
            double lT = Clamp((age - (launchStart + launchDelay)) / (Duration - launchStart), 0.0, 1.0);
            double lDist = ComputeStaggeredLaunch(lT, launchMaxDist);
            double launchFade = (lT > 0.65) ? Clamp(1.0 - (lT - 0.65) / 0.35, 0.0, 1.0) : 1.0;
            if (launchFade <= 0.02) return;

            for (int k = 0; k < count; k++)
            {
                // Staggered blossoming domino burst from the central golden ring!
                double appearAt = appearDelay + (k % 12) * 0.032 + (k / 12) * 0.04;
                if (age < appearAt) continue;
                double aT = Clamp((age - appearAt) / 0.36, 0.0, 1.0);
                double aEase = 1.0 - Math.Pow(1.0 - aT, 3.0);

                double ang = (angleOffsetDeg * Math.PI / 180.0) + age * rotSpeed + k * (2.0 * Math.PI / count);
                double breathe = (lT <= 0.0) ? Math.Sin(age * 3.2 + k * 0.85) * 9.0 : 0.0;

                // During Act I blossoming, blades shoot outward radially from the golden ring!
                double curLen = bladeLen * (0.32 + 0.68 * aEase) * (1.0 + 0.08 * chargeFlash) * sc;
                double curW = bladeW * (0.75 + 0.25 * aEase) * (1.0 + 0.10 * chargeFlash) * sc;
                double hiltR = (baseHiltR * (0.45 + 0.55 * aEase) + breathe + lDist) * sc;
                double centerR = hiltR + curLen * 0.46;

                double ux = Math.Cos(ang), uy = Math.Sin(ang);
                double sx = cx + ux * centerR;
                double sy = cy + uy * centerR;
                double opacity = baseOpacity * aEase * launchFade;

                // During Act III launch finale, add blazing comet tail behind each launching Qingzhu blade!
                if (lT > 0.12)
                {
                    double tLen = Math.Min(380.0, 80.0 + lDist * 0.55) * sc;
                    double hx = cx + ux * hiltR;
                    double hy = cy + uy * hiltR;
                    DrawLaunchComet(dc, hx, hy, ux, uy, tLen, cJade, cGoldHot, opacity * 0.90, curW * 0.26);
                }

                // Draw elongated crystalline blade pointing radially OUTWARD (tip at top of sprite -> rot = angDeg + 90!)
                if (opacity < 0.98) dc.PushOpacity(opacity);
                dc.PushTransform(new RotateTransform(ang * 180.0 / Math.PI + 90.0, sx, sy));
                dc.DrawImage(bladeBmp, new Rect(sx - curW * 0.5, sy - curLen * 0.5, curW, curLen));
                dc.Pop();
                if (opacity < 0.98) dc.Pop();
            }
        }

        private static void DrawEmeraldSpiritMist(DrawingContext dc, double cx, double cy, double rIn, double rOut, double age, double alpha, Color cJade, double sc)
        {
            if (alpha <= 0.02) return;
            // Continuous soft emerald cloud ring softly veiling the sword hilts so the golden runes glow cinematically!
            Pen pCloud = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 86), cJade.R, cJade.G, cJade.B)), (rOut - rIn) * 1.15);
            pCloud.Freeze();
            dc.DrawEllipse(null, pCloud, new Point(cx, cy), (rIn + rOut) * 0.5, (rIn + rOut) * 0.5);

            const int puffs = 18;
            double rMid = (rIn + rOut) * 0.5;
            double puffR = (rOut - rIn) * 1.05;
            for (int i = 0; i < puffs; i++)
            {
                double dir = (i % 2 == 0) ? 1.0 : -1.0;
                double a = age * 0.34 * dir + i * (2.0 * Math.PI / puffs);
                double wobble = Math.Sin(age * 2.1 + i * 1.3) * 16.0 * sc;
                double px = cx + Math.Cos(a) * (rMid + wobble);
                double py = cy + Math.Sin(a) * (rMid + wobble);
                double pr = puffR * (0.82 + 0.32 * Math.Sin(age * 2.7 + i));
                byte peakA = (byte)(alpha * ((i % 2 == 0) ? 115 : 82));
                Color mc = (i % 3 == 0) ? Color.FromRgb(115, 255, 205) : cJade;
                RadialGradientBrush mist = new RadialGradientBrush(
                    Color.FromArgb(peakA, mc.R, mc.G, mc.B),
                    Color.FromArgb(0, mc.R, mc.G, mc.B));
                mist.Freeze();
                dc.DrawEllipse(mist, null, new Point(px, py), pr, pr);
            }
        }

        private static void DrawDenseGoldenSunIris(DrawingContext dc, double cx, double cy, double rIn, double rOut, int spokes, double rotRad, Color cGold, Color cGoldHot, double alpha, double sc)
        {
            if (alpha <= 0.02) return;
            // Subtle warm golden backing glow under the 72 spokes
            RadialGradientBrush bg = new RadialGradientBrush(
                Color.FromArgb((byte)(alpha * 95), cGold.R, cGold.G, cGold.B),
                Color.FromArgb(0, cGold.R, cGold.G, cGold.B));
            bg.Freeze();
            dc.DrawEllipse(bg, null, new Point(cx, cy), rOut * 1.05, rOut * 1.05);

            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 145), cGold.R, cGold.G, cGold.B)), 2.4 * sc); pGlow.Freeze();
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 238), cGoldHot.R, cGoldHot.G, cGoldHot.B)), 1.0 * sc); pCore.Freeze();
            for (int i = 0; i < spokes; i++)
            {
                double a = rotRad + i * (2.0 * Math.PI / spokes);
                double ca = Math.Cos(a), sa = Math.Sin(a);
                double ro = (i % 2 == 0) ? rOut : (rOut * 0.92);
                Point p0 = new Point(cx + ca * rIn, cy + sa * rIn);
                Point p1 = new Point(cx + ca * ro, cy + sa * ro);
                dc.DrawLine(pGlow, p0, p1);
                dc.DrawLine(pCore, p0, p1);
            }
        }

        private static void DrawAncientGoldenSealRunes(DrawingContext dc, double cx, double cy, double radius, int count, double rotRad, Color cGold, Color cGoldHot, double alpha, double sc)
        {
            if (alpha <= 0.02) return;
            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 135), cGold.R, cGold.G, cGold.B)), 3.2 * sc);
            pGlow.StartLineCap = PenLineCap.Round; pGlow.EndLineCap = PenLineCap.Round; pGlow.Freeze();
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 242), cGoldHot.R, cGoldHot.G, cGoldHot.B)), 1.25 * sc);
            pCore.StartLineCap = PenLineCap.Round; pCore.EndLineCap = PenLineCap.Round; pCore.Freeze();

            double s = 6.2 * sc;
            for (int i = 0; i < count; i++)
            {
                double a = rotRad + i * (2.0 * Math.PI / count);
                double rx = Math.Cos(a), ry = Math.Sin(a);
                double tx = -ry, ty = rx;
                double bx = cx + rx * radius;
                double by = cy + ry * radius;

                // 6 distinct geometric Xianxia Seal-Script Talisman patterns (上古篆文阵符!)
                int kind = i % 6;
                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext sgc = sg.Open())
                {
                    if (kind == 0)
                    {
                        sgc.BeginFigure(new Point(bx - tx * s - rx * s, by - ty * s - ry * s), false, false);
                        sgc.LineTo(new Point(bx + tx * s - rx * s, by + ty * s - ry * s), true, true);
                        sgc.BeginFigure(new Point(bx - rx * s, by - ry * s), false, false);
                        sgc.LineTo(new Point(bx + rx * s, by + ry * s), true, true);
                        sgc.BeginFigure(new Point(bx - tx * s * 0.7 + rx * s * 0.5, by - ty * s * 0.7 + ry * s * 0.5), false, false);
                        sgc.LineTo(new Point(bx + tx * s * 0.7 + rx * s * 0.5, by + ty * s * 0.7 + ry * s * 0.5), true, true);
                    }
                    else if (kind == 1)
                    {
                        sgc.BeginFigure(new Point(bx - tx * s + rx * s, by - ty * s + ry * s), false, false);
                        sgc.LineTo(new Point(bx - tx * s - rx * s, by - ty * s - ry * s), true, true);
                        sgc.LineTo(new Point(bx + tx * s - rx * s, by + ty * s - ry * s), true, true);
                        sgc.LineTo(new Point(bx + tx * s + rx * s, by + ty * s + ry * s), true, true);
                        sgc.BeginFigure(new Point(bx - tx * s * 0.6, by - ty * s * 0.6), false, false);
                        sgc.LineTo(new Point(bx + tx * s * 0.6, by + ty * s * 0.6), true, true);
                    }
                    else if (kind == 2)
                    {
                        sgc.BeginFigure(new Point(bx + rx * s, by + ry * s), false, false);
                        sgc.LineTo(new Point(bx - tx * s, by - ty * s), true, true);
                        sgc.LineTo(new Point(bx + tx * s, by + ty * s), true, true);
                        sgc.LineTo(new Point(bx - rx * s, by - ry * s), true, true);
                    }
                    else if (kind == 3)
                    {
                        sgc.BeginFigure(new Point(bx - tx * s * 0.8 - rx * s, by - ty * s * 0.8 - ry * s), false, false);
                        sgc.LineTo(new Point(bx - tx * s * 0.8 + rx * s, by - ty * s * 0.8 + ry * s), true, true);
                        sgc.BeginFigure(new Point(bx + tx * s * 0.8 - rx * s, by + ty * s * 0.8 - ry * s), false, false);
                        sgc.LineTo(new Point(bx + tx * s * 0.8 + rx * s, by + ty * s * 0.8 + ry * s), true, true);
                        sgc.BeginFigure(new Point(bx - tx * s * 0.8, by - ty * s * 0.8), false, false);
                        sgc.LineTo(new Point(bx + tx * s * 0.8, by + ty * s * 0.8), true, true);
                    }
                    else if (kind == 4)
                    {
                        sgc.BeginFigure(new Point(bx - tx * s, by - ty * s), false, false);
                        sgc.LineTo(new Point(bx + rx * s, by + ry * s), true, true);
                        sgc.LineTo(new Point(bx + tx * s, by + ty * s), true, true);
                        sgc.BeginFigure(new Point(bx - rx * s, by - ry * s), false, false);
                        sgc.LineTo(new Point(bx + rx * s * 0.7, by + ry * s * 0.7), true, true);
                    }
                    else
                    {
                        sgc.BeginFigure(new Point(bx - tx * s + rx * s * 0.7, by - ty * s + ry * s * 0.7), false, false);
                        sgc.LineTo(new Point(bx + tx * s + rx * s * 0.7, by + ty * s + ry * s * 0.7), true, true);
                        sgc.BeginFigure(new Point(bx - tx * s - rx * s * 0.7, by - ty * s - ry * s * 0.7), false, false);
                        sgc.LineTo(new Point(bx + tx * s - rx * s * 0.7, by + ty * s - ry * s * 0.7), true, true);
                        sgc.BeginFigure(new Point(bx - tx * s * 0.5 + rx * s * 0.7, by - ty * s * 0.5 + ry * s * 0.7), false, false);
                        sgc.LineTo(new Point(bx + tx * s * 0.5 - rx * s * 0.7, by + ty * s * 0.5 - ry * s * 0.7), true, true);
                    }
                }
                sg.Freeze();
                dc.DrawGeometry(null, pGlow, sg);
                dc.DrawGeometry(null, pCore, sg);
            }
        }

        private static void DrawGoldenBridgePillars(DrawingContext dc, double cx, double cy, double rIn, double rOut, int count, double rotRad, Color cGold, Color cGoldHot, double alpha, double sc)
        {
            if (alpha <= 0.02) return;
            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 145), cGold.R, cGold.G, cGold.B)), 4.6 * sc); pGlow.Freeze();
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 242), cGoldHot.R, cGoldHot.G, cGoldHot.B)), 1.6 * sc); pCore.Freeze();
            for (int i = 0; i < count; i++)
            {
                double a = rotRad + i * (2.0 * Math.PI / count);
                double ca = Math.Cos(a), sa = Math.Sin(a);
                Point p0 = new Point(cx + ca * rIn, cy + sa * rIn);
                Point p1 = new Point(cx + ca * rOut, cy + sa * rOut);
                dc.DrawLine(pGlow, p0, p1);
                dc.DrawLine(pCore, p0, p1);
                DrawMiniStar(dc, p1.X, p1.Y, 6.5 * sc, 2.0 * sc, a,
                    Color.FromArgb((byte)(alpha * 248), cGoldHot.R, cGoldHot.G, cGoldHot.B),
                    Color.FromArgb((byte)(alpha * 145), cGold.R, cGold.G, cGold.B));
            }
        }

        private static void DrawGoldenLightningWeb(DrawingContext dc, double cx, double cy, double radius, int nodes, double rotRad, double age, double alpha, Color cGold, Color cGoldHot, double sc, int seedSalt)
        {
            if (alpha <= 0.03 || radius < 20.0) return;
            // Flicker crisp ultra-fine branched golden lightning ~13 times/sec (辟邪神雷细密金雷网!)
            int tick = (int)(age * 13.0) + seedSalt * 17;

            Pen pHaze = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 52), cGold.R, cGold.G, cGold.B)), 8.5 * sc);
            pHaze.StartLineCap = PenLineCap.Round; pHaze.EndLineCap = PenLineCap.Round; pHaze.Freeze();
            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 128), cGold.R, cGold.G, cGold.B)), 3.0 * sc);
            pGlow.StartLineCap = PenLineCap.Round; pGlow.EndLineCap = PenLineCap.Round; pGlow.Freeze();
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 238), cGoldHot.R, cGoldHot.G, cGoldHot.B)), 0.95 * sc);
            pCore.StartLineCap = PenLineCap.Round; pCore.EndLineCap = PenLineCap.Round; pCore.Freeze();
            Pen pBranch = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 155), cGoldHot.R, cGoldHot.G, cGoldHot.B)), 0.75 * sc);
            pBranch.StartLineCap = PenLineCap.Round; pBranch.EndLineCap = PenLineCap.Round; pBranch.Freeze();

            StreamGeometry sgMain = new StreamGeometry();
            StreamGeometry sgFork = new StreamGeometry();
            List<Point> sparkHits = new List<Point>(16);

            using (StreamGeometryContext sgc = sgMain.Open())
            using (StreamGeometryContext fgc = sgFork.Open())
            {
                for (int i = 0; i < nodes; i++)
                {
                    int h = HashInt(i * 31 + tick * 13 + seedSalt);
                    if ((h & 7) < 2) continue;

                    double a0 = rotRad + i * (2.0 * Math.PI / nodes);
                    double a1 = rotRad + ((i + 1) % nodes) * (2.0 * Math.PI / nodes);
                    double r0 = radius * (0.86 + ((h >> 3) & 15) * 0.020);
                    double r1 = radius * (0.86 + ((h >> 7) & 15) * 0.020);
                    Point p0 = new Point(cx + Math.Cos(a0) * r0, cy + Math.Sin(a0) * r0);
                    Point p1 = new Point(cx + Math.Cos(a1) * r1, cy + Math.Sin(a1) * r1);
                    double dx = p1.X - p0.X, dy = p1.Y - p0.Y;
                    double nx = -dy, ny = dx;

                    if ((h & 15) == 3) sparkHits.Add(p0);

                    sgc.BeginFigure(p0, false, false);
                    const int segs = 9; // fine realistic lightning micro-jags!
                    for (int s = 1; s < segs; s++)
                    {
                        double t = s / (double)segs;
                        int hs = HashInt(h + s * 97);
                        double env = Math.Sin(t * Math.PI);
                        double jitter = (((hs & 255) / 255.0) - 0.5) * 0.42 * env;
                        Point pm = new Point(p0.X + dx * t + nx * jitter, p0.Y + dy * t + ny * jitter);
                        sgc.LineTo(pm, true, true);

                        // Occasional delicate forked micro-tendril branching off the golden arc!
                        if ((s == 4 || s == 6) && ((hs >> 8) & 3) == 0)
                        {
                            double bDir = (((hs >> 10) & 1) == 0) ? 1.0 : -1.0;
                            double bx1 = pm.X + nx * bDir * 0.14 + dx * 0.08;
                            double by1 = pm.Y + ny * bDir * 0.14 + dy * 0.08;
                            double bx2 = bx1 + nx * bDir * 0.12 - dy * 0.06;
                            double by2 = by1 + ny * bDir * 0.12 + dx * 0.06;
                            fgc.BeginFigure(pm, false, false);
                            fgc.LineTo(new Point(bx1, by1), true, true);
                            fgc.LineTo(new Point(bx2, by2), true, true);
                        }
                    }
                    sgc.LineTo(p1, true, true);
                }
            }
            sgMain.Freeze();
            sgFork.Freeze();
            dc.DrawGeometry(null, pHaze, sgMain);
            dc.DrawGeometry(null, pGlow, sgMain);
            dc.DrawGeometry(null, pCore, sgMain);
            dc.DrawGeometry(null, pBranch, sgFork);

            // Bright electric golden-white contact sparks where lightning arcs strike the blades!
            for (int i = 0; i < sparkHits.Count; i++)
            {
                DrawMiniStar(dc, sparkHits[i].X, sparkHits[i].Y, 7.5 * sc, 2.0 * sc, age * 6.0 + i,
                    Color.FromArgb((byte)(alpha * 245), cGoldHot.R, cGoldHot.G, cGoldHot.B),
                    Color.FromArgb((byte)(alpha * 140), cGold.R, cGold.G, cGold.B));
            }
        }

        private static void DrawSweepingGoldenFilaments(DrawingContext dc, double cx, double cy, double maxR, double age, double alpha, Color cGoldDeep, Color cGoldHot, double sc)
        {
            if (alpha <= 0.03) return;
            // 6 feathered luminous golden Gengjin qi streaks sweeping dramatically across the outer blade corona!
            for (int i = 0; i < 6; i++)
            {
                double baseA = age * 0.24 + i * (Math.PI / 3.0);
                const int steps = 18;
                Point[] pts = new Point[steps + 1];
                for (int s = 0; s <= steps; s++)
                {
                    double t = s / (double)steps;
                    double r = maxR * (0.45 + 0.62 * t);
                    double a = baseA + t * 0.68 + Math.Sin(t * Math.PI * 1.6 - age * 4.0 + i) * 0.06;
                    pts[s] = new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                }
                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext sgc = sg.Open())
                {
                    sgc.BeginFigure(pts[0], false, false);
                    for (int s = 1; s <= steps; s++) sgc.LineTo(pts[s], true, true);
                }
                sg.Freeze();

                // Fade gracefully at both ends using absolute LinearGradientBrush!
                LinearGradientBrush hazeBr = new LinearGradientBrush(Color.FromArgb(0, cGoldDeep.R, cGoldDeep.G, cGoldDeep.B), Color.FromArgb(0, cGoldDeep.R, cGoldDeep.G, cGoldDeep.B), pts[0], pts[steps]);
                hazeBr.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha * 68), cGoldDeep.R, cGoldDeep.G, cGoldDeep.B), 0.45));
                hazeBr.MappingMode = BrushMappingMode.Absolute; hazeBr.Freeze();

                LinearGradientBrush coreBr = new LinearGradientBrush(Color.FromArgb(0, cGoldHot.R, cGoldHot.G, cGoldHot.B), Color.FromArgb(0, cGoldHot.R, cGoldHot.G, cGoldHot.B), pts[0], pts[steps]);
                coreBr.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha * 195), cGoldHot.R, cGoldHot.G, cGoldHot.B), 0.45));
                coreBr.MappingMode = BrushMappingMode.Absolute; coreBr.Freeze();

                Pen pHaze = new Pen(hazeBr, 14.0 * sc); pHaze.StartLineCap = PenLineCap.Round; pHaze.EndLineCap = PenLineCap.Round; pHaze.Freeze();
                Pen pMid  = new Pen(hazeBr, 5.2 * sc);  pMid.StartLineCap = PenLineCap.Round;  pMid.EndLineCap = PenLineCap.Round;  pMid.Freeze();
                Pen pCore = new Pen(coreBr, 1.4 * sc);  pCore.StartLineCap = PenLineCap.Round; pCore.EndLineCap = PenLineCap.Round; pCore.Freeze();
                dc.DrawGeometry(null, pHaze, sg);
                dc.DrawGeometry(null, pMid, sg);
                dc.DrawGeometry(null, pCore, sg);
            }
        }

        private void DrawFloatingPetals(DrawingContext dc, double cx, double cy, double sc, double age, double masterFade)
        {
            if (masterFade <= 0.02 || _petals.Count == 0) return;
            for (int i = 0; i < _petals.Count; i++)
            {
                FloatingPetal p = _petals[i];
                double px = cx + (p.StartX + p.Vx * age + Math.Sin(age * 2.2 + p.FlipPhase) * 18.0) * sc;
                double py = cy + (p.StartY + p.Vy * age + Math.Cos(age * 1.9 + p.FlipPhase) * 14.0) * sc;
                double rotDeg = (p.Angle + p.Spin * age) * 180.0 / Math.PI;
                double flipScale = 0.42 + 0.58 * Math.Abs(Math.Cos(p.FlipPhase + p.FlipSpeed * age));
                double w = p.Size * sc;
                double h = p.Size * 0.68 * flipScale * sc;
                double a = masterFade * Clamp(0.58 + 0.42 * p.Depth, 0.38, 0.96);

                // Asymmetric real flower petal silhouette (full rounded petal tip + delicate tapered stem base!)
                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext sgc = sg.Open())
                {
                    sgc.BeginFigure(new Point(-w * 0.95, 0), true, true);
                    sgc.BezierTo(new Point(-w * 0.35, -h * 1.25), new Point(w * 0.85, -h * 1.15), new Point(w * 0.95, 0), true, true);
                    sgc.BezierTo(new Point(w * 0.85, h * 1.15), new Point(-w * 0.35, h * 1.25), new Point(-w * 0.95, 0), true, true);
                }
                sg.Freeze();

                LinearGradientBrush br = new LinearGradientBrush(
                    Color.FromArgb((byte)(a * 205), p.ColBase.R, p.ColBase.G, p.ColBase.B),
                    Color.FromArgb((byte)(a * 245), p.ColTip.R, p.ColTip.G, p.ColTip.B),
                    new Point(-w, -h * 0.4), new Point(w, h * 0.4));
                br.MappingMode = BrushMappingMode.Absolute; br.Freeze();

                SolidColorBrush glow = new SolidColorBrush(Color.FromArgb((byte)(a * 52), p.ColTip.R, p.ColTip.G, p.ColTip.B));
                glow.Freeze();

                dc.PushTransform(new TranslateTransform(px, py));
                dc.PushTransform(new RotateTransform(rotDeg));
                dc.DrawEllipse(glow, null, new Point(0, 0), w * 1.35, Math.Max(3.0, h * 1.55));
                dc.DrawGeometry(br, null, sg);
                dc.Pop();
                dc.Pop();
            }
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

        private static double ComputeStaggeredLaunch(double launchT, double maxDist)
        {
            if (launchT <= 0.0) return 0.0;
            if (launchT < 0.12) return -28.0 * Math.Sin((launchT / 0.12) * Math.PI);
            double ft = (launchT - 0.12) / 0.88;
            return maxDist * Math.Pow(ft, 2.15);
        }

        private void DrawArrayMotes(DrawingContext dc, double cx, double cy, double sc, double age, double openEase, double launchT, double fade)
        {
            for (int i = 0; i < _motes.Count; i++)
            {
                ArrayMote m = _motes[i];
                double mr = (m.Radius * openEase + age * m.SpeedR * (1.0 + 3.5 * launchT)) * sc;
                double ma = m.Angle + age * m.SpeedA;
                double mx = cx + Math.Cos(ma) * mr;
                double my = cy + Math.Sin(ma) * mr;
                double tw = 0.58 + 0.42 * Math.Sin(age * 9.0 + m.Phase);
                double mf = fade * tw;
                if (mf < 0.04) continue;
                double msz = m.Size * sc;
                DrawMiniStar(dc, mx, my, msz * 1.45, msz * 0.34, ma,
                    Color.FromArgb((byte)(mf * 240), 250, 255, 252),
                    Color.FromArgb((byte)(mf * 112), m.Col.R, m.Col.G, m.Col.B));
            }
        }

        private void DrawBaguaOrFiveSwords(
            DrawingContext dc, double cx, double cy, double sc, double age,
            double openEase, double launchT, double chargeFlash,
            Dictionary<string, BitmapSource> sprites, Dictionary<string, SwordTheme> allThemes)
        {
            BitmapSource mainSprite = null;
            if (!sprites.TryGetValue(Theme.Key, out mainSprite) && sprites.Count > 0)
            {
                foreach (BitmapSource v in sprites.Values) { mainSprite = v; break; }
            }
            if (mainSprite == null) return;

            double swordAlpha = Clamp((age - 0.12) / 0.35, 0.0, 1.0);
            if (launchT > 0.65) swordAlpha *= Clamp(1.0 - (launchT - 0.65) / 0.35, 0.0, 1.0);
            if (swordAlpha <= 0.02) return;

            double launchDist = ComputeStaggeredLaunch(launchT, 940.0);

            if (Formation == ArrayFormation.FiveElements)
            {
                DrawOrbitTier(dc, cx, cy, sc, 10, 165.0 * openEase, 100.0, age * 2.15, true, launchT, launchDist, swordAlpha, chargeFlash, true, mainSprite, sprites, allThemes);
                DrawSentinelTier(dc, cx, cy, sc, 15, 345.0 * openEase, 138.0, -age * 0.42, age, launchT, launchDist * 1.15, swordAlpha, chargeFlash, true, mainSprite, sprites, allThemes);
            }
            else
            {
                DrawOrbitTier(dc, cx, cy, sc, 6, 152.0 * openEase, 94.0, age * 2.35, true, launchT, launchDist * 0.90, swordAlpha, chargeFlash, false, mainSprite, sprites, allThemes);
                DrawOrbitTier(dc, cx, cy, sc, 8, 258.0 * openEase, 116.0, -age * 1.48, false, launchT, launchDist * 1.05, swordAlpha, chargeFlash, false, mainSprite, sprites, allThemes);
                DrawSentinelTier(dc, cx, cy, sc, 12, 376.0 * openEase, 144.0, age * 0.26, age, launchT, launchDist * 1.22, swordAlpha, chargeFlash, false, mainSprite, sprites, allThemes);
            }
        }

        private void DrawOrbitTier(
            DrawingContext dc, double cx, double cy, double sc, int count, double baseRadius, double swordSize,
            double baseAngle, bool clockwise, double launchT, double launchDist, double alpha, double chargeFlash,
            bool multiElement, BitmapSource defaultSprite, Dictionary<string, BitmapSource> sprites, Dictionary<string, SwordTheme> allThemes)
        {
            double dirSign = clockwise ? 1.0 : -1.0;
            for (int k = 0; k < count; k++)
            {
                string key = multiElement ? SwordTheme.AllKeys[k % SwordTheme.AllKeys.Length] : Theme.Key;
                SwordTheme st = allThemes.ContainsKey(key) ? allThemes[key] : Theme;
                BitmapSource bmp = sprites.ContainsKey(key) ? sprites[key] : defaultSprite;

                double ang = baseAngle + k * (2.0 * Math.PI / count);
                double r = (baseRadius + launchDist) * sc;
                double sx = cx + Math.Cos(ang) * r;
                double sy = cy + Math.Sin(ang) * r;

                double snap = Clamp(launchT * 5.0, 0.0, 1.0);
                double tangentDeg = (ang * 180.0 / Math.PI) + (clockwise ? 90.0 : -90.0);
                double radialDeg = ang * 180.0 / Math.PI;
                double diff = ((radialDeg - tangentDeg + 540.0) % 360.0) - 180.0;
                double aimDeg = tangentDeg + diff * snap;

                if (launchT < 0.18)
                {
                    DrawSmoothOrbitalArc(dc, cx, cy, r, ang, -dirSign * 0.72, st.RunePrimary, Color.FromRgb(250, 255, 253), alpha * (1.0 - launchT / 0.18), 8.2 * sc);
                }
                else
                {
                    double trailLen = Math.Min(270.0, launchDist * 0.55) * sc;
                    if (trailLen > 8.0) DrawLaunchComet(dc, sx, sy, Math.Cos(ang), Math.Sin(ang), trailLen, st.RunePrimary, Color.FromRgb(250, 255, 253), alpha, 11.5 * sc);
                }
                DrawSpriteRotated(dc, bmp, sx, sy, swordSize * (1.0 + 0.15 * chargeFlash) * sc, aimDeg + 90.0, alpha);
            }
        }

        private void DrawSentinelTier(
            DrawingContext dc, double cx, double cy, double sc, int count, double baseRadius, double swordSize,
            double baseAngle, double age, double launchT, double launchDist, double alpha, double chargeFlash,
            bool multiElement, BitmapSource defaultSprite, Dictionary<string, BitmapSource> sprites, Dictionary<string, SwordTheme> allThemes)
        {
            for (int k = 0; k < count; k++)
            {
                string key = multiElement ? SwordTheme.AllKeys[k % SwordTheme.AllKeys.Length] : Theme.Key;
                SwordTheme st = allThemes.ContainsKey(key) ? allThemes[key] : Theme;
                BitmapSource bmp = sprites.ContainsKey(key) ? sprites[key] : defaultSprite;

                double ang = baseAngle + k * (2.0 * Math.PI / count);
                double hover = (launchT <= 0.0) ? Math.Sin(age * 4.2 + k * 0.9) * 14.0 : 0.0;
                double r = (baseRadius + hover + launchDist) * sc;
                double ux = Math.Cos(ang), uy = Math.Sin(ang);
                double sx = cx + ux * r;
                double sy = cy + uy * r;
                double radialDeg = ang * 180.0 / Math.PI;

                // Subtle individual summoning rune halo behind every hovering sentinel sword!
                if (launchT < 0.20)
                {
                    double sf = alpha * (1.0 - launchT / 0.20);
                    DrawGlowRing(dc, sx - ux * 38.0 * sc, sy - uy * 38.0 * sc, 22.0 * sc, st.RuneSecondary, Color.FromRgb(252, 255, 254), sf * 0.55, 1.3 * sc);
                }

                double beamLen = (launchT > 0.12) ? Math.Min(330.0, 75.0 + launchDist * 0.62) * sc : (72.0 + 30.0 * chargeFlash) * sc;
                DrawLaunchComet(dc, sx, sy, ux, uy, beamLen, st.RunePrimary, Color.FromRgb(250, 255, 253), alpha * (launchT > 0.12 ? 0.95 : 0.55), (launchT > 0.12 ? 14.5 : 8.8) * sc);
                DrawSpriteRotated(dc, bmp, sx, sy, swordSize * (1.0 + 0.16 * chargeFlash) * sc, radialDeg + 90.0, alpha);
            }
        }

        // =========================================================================================
        // HIGH-PRECISION SACRED GEOMETRY DRAWING PRIMITIVES
        // =========================================================================================
        private static void DrawSpriteRotated(DrawingContext dc, BitmapSource bmp, double cx, double cy, double size, double rotDeg, double opacity)
        {
            if (opacity <= 0.02) return;
            if (opacity < 0.98) dc.PushOpacity(opacity);
            dc.PushTransform(new RotateTransform(rotDeg, cx, cy));
            dc.DrawImage(bmp, new Rect(cx - size * 0.5, cy - size * 0.5, size, size));
            dc.Pop();
            if (opacity < 0.98) dc.Pop();
        }

        private static void DrawSmoothOrbitalArc(DrawingContext dc, double cx, double cy, double r, double headAng, double spanRad, Color glowCol, Color coreCol, double alpha, double width)
        {
            if (alpha <= 0.02 || r < 5.0) return;
            const int segs = 10;
            double tailAng = headAng + spanRad;
            Point pHead = new Point(cx + Math.Cos(headAng) * r, cy + Math.Sin(headAng) * r);
            Point pTail = new Point(cx + Math.Cos(tailAng) * r, cy + Math.Sin(tailAng) * r);

            // Build smooth tapered crescent ribbon polygon (2 GPU draw calls instead of 24!)
            StreamGeometry sgGlow = new StreamGeometry();
            StreamGeometry sgCore = new StreamGeometry();
            using (StreamGeometryContext gCtx = sgGlow.Open())
            using (StreamGeometryContext cCtx = sgCore.Open())
            {
                Point[] oOut = new Point[segs + 1], oIn = new Point[segs + 1];
                Point[] cOut = new Point[segs + 1], cIn = new Point[segs + 1];
                for (int i = 0; i <= segs; i++)
                {
                    double t = i / (double)segs; // 0=tail, 1=head
                    double a = tailAng - spanRad * t;
                    double w = width * Math.Pow(t, 0.85);
                    double wc = width * 0.30 * Math.Pow(t, 0.75);
                    double ca = Math.Cos(a), sa = Math.Sin(a);
                    oOut[i] = new Point(cx + ca * (r + w), cy + sa * (r + w));
                    oIn[i] = new Point(cx + ca * (r - w), cy + sa * (r - w));
                    cOut[i] = new Point(cx + ca * (r + wc), cy + sa * (r + wc));
                    cIn[i] = new Point(cx + ca * (r - wc), cy + sa * (r - wc));
                }
                gCtx.BeginFigure(oOut[0], true, true);
                for (int i = 1; i <= segs; i++) gCtx.LineTo(oOut[i], false, false);
                for (int i = segs; i >= 0; i--) gCtx.LineTo(oIn[i], false, false);

                cCtx.BeginFigure(cOut[0], true, true);
                for (int i = 1; i <= segs; i++) cCtx.LineTo(cOut[i], false, false);
                for (int i = segs; i >= 0; i--) cCtx.LineTo(cIn[i], false, false);
            }
            sgGlow.Freeze(); sgCore.Freeze();

            LinearGradientBrush brG = new LinearGradientBrush(Color.FromArgb(0, glowCol.R, glowCol.G, glowCol.B), Color.FromArgb((byte)(alpha * 175), glowCol.R, glowCol.G, glowCol.B), pTail, pHead);
            brG.MappingMode = BrushMappingMode.Absolute; brG.Freeze();
            dc.DrawGeometry(brG, null, sgGlow);

            LinearGradientBrush brC = new LinearGradientBrush(Color.FromArgb(0, coreCol.R, coreCol.G, coreCol.B), Color.FromArgb((byte)(alpha * 238), coreCol.R, coreCol.G, coreCol.B), pTail, pHead);
            brC.MappingMode = BrushMappingMode.Absolute; brC.Freeze();
            dc.DrawGeometry(brC, null, sgCore);
        }

        private static void DrawLaunchComet(DrawingContext dc, double hx, double hy, double ux, double uy, double len, Color glowCol, Color coreCol, double alpha, double width)
        {
            if (alpha <= 0.02 || len < 4.0) return;
            Point head = new Point(hx, hy);
            Point tail = new Point(hx - ux * len, hy - uy * len);
            double nx = -uy, ny = ux;

            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext sgc = sg.Open())
            {
                sgc.BeginFigure(new Point(hx + nx * width * 0.72, hy + ny * width * 0.72), true, true);
                sgc.LineTo(tail, false, false);
                sgc.LineTo(new Point(hx - nx * width * 0.72, hy - ny * width * 0.72), false, false);
            }
            sg.Freeze();
            LinearGradientBrush lg = new LinearGradientBrush(Color.FromArgb((byte)(alpha * 185), glowCol.R, glowCol.G, glowCol.B), Color.FromArgb(0, glowCol.R, glowCol.G, glowCol.B), head, tail);
            lg.MappingMode = BrushMappingMode.Absolute; lg.Freeze();
            dc.DrawGeometry(lg, null, sg);

            LinearGradientBrush coreBr = new LinearGradientBrush(Color.FromArgb((byte)(alpha * 240), coreCol.R, coreCol.G, coreCol.B), Color.FromArgb(0, coreCol.R, coreCol.G, coreCol.B), head, tail);
            coreBr.MappingMode = BrushMappingMode.Absolute; coreBr.Freeze();
            Pen corePen = new Pen(coreBr, Math.Max(1.0, width * 0.24));
            corePen.StartLineCap = PenLineCap.Round; corePen.EndLineCap = PenLineCap.Round; corePen.Freeze();
            dc.DrawLine(corePen, head, tail);
        }

        private static void DrawGlowRing(DrawingContext dc, double cx, double cy, double r, Color glowCol, Color coreCol, double alpha, double thickness)
        {
            DrawGlowEllipse(dc, cx, cy, r, r, glowCol, coreCol, alpha, thickness);
        }

        private static void DrawGlowEllipse(DrawingContext dc, double cx, double cy, double rx, double ry, Color glowCol, Color coreCol, double alpha, double thickness)
        {
            if (alpha <= 0.02 || rx < 2.0 || ry < 2.0) return;
            Pen pWide = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 64), glowCol.R, glowCol.G, glowCol.B)), thickness * 4.2); pWide.Freeze();
            dc.DrawEllipse(null, pWide, new Point(cx, cy), rx, ry);
            Pen pMid = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 172), glowCol.R, glowCol.G, glowCol.B)), thickness * 1.55); pMid.Freeze();
            dc.DrawEllipse(null, pMid, new Point(cx, cy), rx, ry);
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 238), coreCol.R, coreCol.G, coreCol.B)), Math.Max(0.8, thickness * 0.52)); pCore.Freeze();
            dc.DrawEllipse(null, pCore, new Point(cx, cy), rx, ry);
        }

        private static void DrawAstrolabeGraduations(DrawingContext dc, double cx, double cy, double rIn, double rOut, int count, double angleOff, Color col, Color core, double alpha, double sc)
        {
            if (alpha <= 0.02) return;
            Pen pMinor = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 140), col.R, col.G, col.B)), Math.Max(0.9, 1.2 * sc)); pMinor.Freeze();
            Pen pMajor = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 235), core.R, core.G, core.B)), Math.Max(1.3, 2.2 * sc)); pMajor.Freeze();
            int majorMod = Math.Max(3, count / 12);
            for (int i = 0; i < count; i++)
            {
                double a = angleOff + i * (2.0 * Math.PI / count);
                bool major = (i % majorMod == 0);
                double ri = major ? (rIn - 5.5 * sc) : rIn;
                double ro = major ? (rOut + 2.5 * sc) : rOut;
                dc.DrawLine(major ? pMajor : pMinor, new Point(cx + Math.Cos(a) * ri, cy + Math.Sin(a) * ri), new Point(cx + Math.Cos(a) * ro, cy + Math.Sin(a) * ro));
            }
        }

        private static void DrawFramedBaguaPlaques(DrawingContext dc, double cx, double cy, double radius, double rotRad, Color cPrim, Color cSec, Color cWhite, double alpha, double sc)
        {
            if (alpha <= 0.02) return;
            double barHalfW = 20.0 * sc;
            double barGap = 8.2 * sc;
            double breakHalf = 4.2 * sc;

            Pen pPlaqueRim = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 165), cPrim.R, cPrim.G, cPrim.B)), 1.6 * sc); pPlaqueRim.Freeze();
            SolidColorBrush pPlaqueBg = new SolidColorBrush(Color.FromArgb((byte)(alpha * 95), 4, 24, 22)); pPlaqueBg.Freeze();
            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 135), cSec.R, cSec.G, cSec.B)), 5.8 * sc);
            pGlow.StartLineCap = PenLineCap.Round; pGlow.EndLineCap = PenLineCap.Round; pGlow.Freeze();
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 245), cWhite.R, cWhite.G, cWhite.B)), 2.4 * sc);
            pCore.StartLineCap = PenLineCap.Round; pCore.EndLineCap = PenLineCap.Round; pCore.Freeze();

            for (int k = 0; k < 8; k++)
            {
                double a = rotRad + k * Math.PI * 0.25;
                double rx = Math.Cos(a), ry = Math.Sin(a);
                double tx = -ry, ty = rx;
                double px = cx + rx * radius;
                double py = cy + ry * radius;

                // Sculpted octagonal beveled plaque behind each Bagua trigram!
                double hw = 28.0 * sc, hh = 17.5 * sc, ch = 7.0 * sc;
                StreamGeometry pg = new StreamGeometry();
                using (StreamGeometryContext sgc = pg.Open())
                {
                    Point[] pts = new Point[] {
                        new Point(px + tx*(hw-ch) + rx*hh, py + ty*(hw-ch) + ry*hh),
                        new Point(px + tx*hw + rx*(hh-ch), py + ty*hw + ry*(hh-ch)),
                        new Point(px + tx*hw - rx*(hh-ch), py + ty*hw - ry*(hh-ch)),
                        new Point(px + tx*(hw-ch) - rx*hh, py + ty*(hw-ch) - ry*hh),
                        new Point(px - tx*(hw-ch) - rx*hh, py - ty*(hw-ch) - ry*hh),
                        new Point(px - tx*hw - rx*(hh-ch), py - ty*hw - ry*(hh-ch)),
                        new Point(px - tx*hw + rx*(hh-ch), py - ty*hw + ry*(hh-ch)),
                        new Point(px - tx*(hw-ch) + rx*hh, py - ty*(hw-ch) + ry*hh)
                    };
                    sgc.BeginFigure(pts[0], true, true);
                    for (int m = 1; m < pts.Length; m++) sgc.LineTo(pts[m], true, true);
                }
                pg.Freeze();
                dc.DrawGeometry(pPlaqueBg, pPlaqueRim, pg);

                int mask = BaguaMasks[k];
                for (int b = 0; b < 3; b++)
                {
                    double br = radius + (b - 1) * barGap;
                    double bx = cx + rx * br;
                    double by = cy + ry * br;
                    if (((mask >> b) & 1) == 1)
                    {
                        Point p0 = new Point(bx - tx * barHalfW, by - ty * barHalfW);
                        Point p1 = new Point(bx + tx * barHalfW, by + ty * barHalfW);
                        dc.DrawLine(pGlow, p0, p1); dc.DrawLine(pCore, p0, p1);
                    }
                    else
                    {
                        Point a0 = new Point(bx - tx * barHalfW, by - ty * barHalfW);
                        Point a1 = new Point(bx - tx * breakHalf, by - ty * breakHalf);
                        Point b0 = new Point(bx + tx * breakHalf, by + ty * breakHalf);
                        Point b1 = new Point(bx + tx * barHalfW, by + ty * barHalfW);
                        dc.DrawLine(pGlow, a0, a1); dc.DrawLine(pCore, a0, a1);
                        dc.DrawLine(pGlow, b0, b1); dc.DrawLine(pCore, b0, b1);
                    }
                }
            }
        }

        private static void DrawDoubleBezelPolygon(DrawingContext dc, double cx, double cy, double rOut, double rIn, int sides, double rotRad, Color glowCol, Color coreCol, double alpha, double sc)
        {
            DrawRegularPolygonGlow(dc, cx, cy, rOut, sides, rotRad, glowCol, coreCol, alpha, sc);
            DrawRegularPolygonGlow(dc, cx, cy, rIn, sides, rotRad, glowCol, coreCol, alpha * 0.55, sc * 0.6);
        }

        private static void DrawRegularPolygonGlow(DrawingContext dc, double cx, double cy, double r, int sides, double rotRad, Color glowCol, Color coreCol, double alpha, double sc)
        {
            if (alpha <= 0.02 || r < 4.0) return;
            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext sgc = sg.Open())
            {
                for (int i = 0; i < sides; i++)
                {
                    double a = rotRad + i * (2.0 * Math.PI / sides);
                    Point p = new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                    if (i == 0) sgc.BeginFigure(p, false, true);
                    else sgc.LineTo(p, true, true);
                }
            }
            sg.Freeze();
            Pen pg = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 105), glowCol.R, glowCol.G, glowCol.B)), 6.2 * sc); pg.Freeze();
            dc.DrawGeometry(null, pg, sg);
            Pen pc = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 228), coreCol.R, coreCol.G, coreCol.B)), 1.8 * sc); pc.Freeze();
            dc.DrawGeometry(null, pc, sg);
        }

        private static void DrawOrbitingPearlChain(DrawingContext dc, double cx, double cy, double r, int count, double rotRad, Color cPrim, Color cSec, Color cWhite, double alpha, double sc)
        {
            SolidColorBrush bCore = new SolidColorBrush(Color.FromArgb((byte)(alpha * 235), cWhite.R, cWhite.G, cWhite.B)); bCore.Freeze();
            SolidColorBrush bG1 = new SolidColorBrush(Color.FromArgb((byte)(alpha * 120), cPrim.R, cPrim.G, cPrim.B)); bG1.Freeze();
            SolidColorBrush bG2 = new SolidColorBrush(Color.FromArgb((byte)(alpha * 120), cSec.R, cSec.G, cSec.B)); bG2.Freeze();
            for (int i = 0; i < count; i++)
            {
                double a = rotRad + i * (2.0 * Math.PI / count);
                Point p = new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                double rad = ((i % 2 == 0) ? 4.2 : 2.8) * sc;
                dc.DrawEllipse((i % 2 == 0) ? bG2 : bG1, null, p, rad * 1.9, rad * 1.9);
                dc.DrawEllipse(bCore, null, p, rad * 0.72, rad * 0.72);
            }
        }

        private static void DrawCelestialLotusCrown(DrawingContext dc, double cx, double cy, double rBase, double rTip, int petals, double rotRad, Color[] elemCols, Color cWhite, double alpha, double sc)
        {
            double step = (2.0 * Math.PI) / petals;
            for (int i = 0; i < petals; i++)
            {
                double aMid = rotRad + i * step;
                double aL = aMid - step * 0.44;
                double aR = aMid + step * 0.44;
                Color col = elemCols[i % elemCols.Length];

                Point pL = new Point(cx + Math.Cos(aL) * rBase, cy + Math.Sin(aL) * rBase);
                Point pR = new Point(cx + Math.Cos(aR) * rBase, cy + Math.Sin(aR) * rBase);
                Point pTip = new Point(cx + Math.Cos(aMid) * rTip, cy + Math.Sin(aMid) * rTip);
                Point cL = new Point(cx + Math.Cos(aMid - step * 0.24) * (rBase + (rTip - rBase) * 0.65), cy + Math.Sin(aMid - step * 0.24) * (rBase + (rTip - rBase) * 0.65));
                Point cR = new Point(cx + Math.Cos(aMid + step * 0.24) * (rBase + (rTip - rBase) * 0.65), cy + Math.Sin(aMid + step * 0.24) * (rBase + (rTip - rBase) * 0.65));

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext sgc = sg.Open())
                {
                    sgc.BeginFigure(pL, true, true);
                    sgc.QuadraticBezierTo(cL, pTip, true, true);
                    sgc.QuadraticBezierTo(cR, pR, true, true);
                }
                sg.Freeze();

                SolidColorBrush fill = new SolidColorBrush(Color.FromArgb((byte)(alpha * 34), col.R, col.G, col.B)); fill.Freeze();
                Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 135), col.R, col.G, col.B)), 4.6 * sc); pGlow.Freeze();
                Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 225), cWhite.R, cWhite.G, cWhite.B)), 1.4 * sc); pCore.Freeze();
                dc.DrawGeometry(fill, pGlow, sg);
                dc.DrawGeometry(null, pCore, sg);
            }
        }

        private static void DrawGradientGlowBeam(DrawingContext dc, Point pA, Point pB, Color cA, Color cB, Color cWhite, double alpha, double width)
        {
            LinearGradientBrush lg = new LinearGradientBrush(Color.FromArgb((byte)(alpha * 175), cA.R, cA.G, cA.B), Color.FromArgb((byte)(alpha * 175), cB.R, cB.G, cB.B), pA, pB);
            lg.MappingMode = BrushMappingMode.Absolute; lg.Freeze();
            Pen pg = new Pen(lg, width * 2.2); pg.Freeze();
            dc.DrawLine(pg, pA, pB);

            Pen pc = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 238), cWhite.R, cWhite.G, cWhite.B)), Math.Max(1.0, width * 0.48)); pc.Freeze();
            dc.DrawLine(pc, pA, pB);
        }

        private static void DrawElementalMedallion(DrawingContext dc, double cx, double cy, double r, int elemIdx, Color col, Color cWhite, double age, double alpha, double sc)
        {
            // Glowing backdrop orb + concentric double bezel ring
            RadialGradientBrush orb = new RadialGradientBrush(Color.FromArgb((byte)(alpha * 210), col.R, col.G, col.B), Color.FromArgb(0, col.R, col.G, col.B));
            orb.Freeze();
            dc.DrawEllipse(orb, null, new Point(cx, cy), r * 1.45, r * 1.45);
            SolidColorBrush disc = new SolidColorBrush(Color.FromArgb((byte)(alpha * 185), 8, 14, 24)); disc.Freeze();
            dc.DrawEllipse(disc, null, new Point(cx, cy), r * 0.88, r * 0.88);
            DrawGlowRing(dc, cx, cy, r * 0.88, col, cWhite, alpha * 0.95, 2.0 * sc);
            DrawGlowRing(dc, cx, cy, r * 0.64, col, cWhite, alpha * 0.65, 1.0 * sc);

            // Bespoke vector Elemental Crest inside medallion (0=Jade Leaf-Star, 1=Flame, 2=Lightning, 3=Snowflake, 4=Sun)
            Pen pCrest = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 245), cWhite.R, cWhite.G, cWhite.B)), 2.2 * sc);
            pCrest.StartLineCap = PenLineCap.Round; pCrest.EndLineCap = PenLineCap.Round; pCrest.Freeze();
            double cr = r * 0.44;

            if (elemIdx == 0) // Wood / Qingming Jade 4-Petal Star
            {
                DrawMiniStar(dc, cx, cy, cr * 1.15, cr * 0.34, age * 0.8, Color.FromArgb((byte)(alpha * 250), cWhite.R, cWhite.G, cWhite.B), Color.FromArgb((byte)(alpha * 165), col.R, col.G, col.B));
            }
            else if (elemIdx == 1) // Fire / Chixiao Blazing Flame Crest
            {
                StreamGeometry fl = new StreamGeometry();
                using (StreamGeometryContext sgc = fl.Open())
                {
                    sgc.BeginFigure(new Point(cx, cy - cr * 1.1), true, true);
                    sgc.QuadraticBezierTo(new Point(cx + cr * 0.85, cy + cr * 0.1), new Point(cx, cy + cr * 0.95), true, true);
                    sgc.QuadraticBezierTo(new Point(cx - cr * 0.85, cy + cr * 0.1), new Point(cx, cy - cr * 1.1), true, true);
                }
                fl.Freeze();
                SolidColorBrush fb = new SolidColorBrush(Color.FromArgb((byte)(alpha * 235), cWhite.R, cWhite.G, cWhite.B)); fb.Freeze();
                dc.DrawGeometry(fb, null, fl);
            }
            else if (elemIdx == 2) // Thunder / Zidian Crisp Lightning Bolt
            {
                StreamGeometry bolt = new StreamGeometry();
                using (StreamGeometryContext sgc = bolt.Open())
                {
                    sgc.BeginFigure(new Point(cx + cr * 0.25, cy - cr * 1.05), false, false);
                    sgc.LineTo(new Point(cx - cr * 0.45, cy + cr * 0.05), true, true);
                    sgc.LineTo(new Point(cx + cr * 0.32, cy + cr * 0.05), true, true);
                    sgc.LineTo(new Point(cx - cr * 0.28, cy + cr * 1.05), true, true);
                }
                bolt.Freeze();
                dc.DrawGeometry(null, pCrest, bolt);
            }
            else if (elemIdx == 3) // Ice / Shuanghua 6-Point Crystal Snowflake
            {
                for (int k = 0; k < 3; k++)
                {
                    double a = age * 0.6 + k * Math.PI / 3.0;
                    double dx = Math.Cos(a) * cr, dy = Math.Sin(a) * cr;
                    dc.DrawLine(pCrest, new Point(cx - dx, cy - dy), new Point(cx + dx, cy + dy));
                }
            }
            else // Gold / Xuanyuan 8-Ray Imperial Sun Seal
            {
                SolidColorBrush sb = new SolidColorBrush(Color.FromArgb((byte)(alpha * 245), cWhite.R, cWhite.G, cWhite.B)); sb.Freeze();
                dc.DrawEllipse(sb, null, new Point(cx, cy), cr * 0.45, cr * 0.45);
                for (int k = 0; k < 8; k++)
                {
                    double a = -age * 0.7 + k * Math.PI * 0.25;
                    dc.DrawLine(pCrest, new Point(cx + Math.Cos(a) * cr * 0.62, cy + Math.Sin(a) * cr * 0.62), new Point(cx + Math.Cos(a) * cr * 1.08, cy + Math.Sin(a) * cr * 1.08));
                }
            }
        }

        private static void DrawSculptedTaijiCore(DrawingContext dc, double cx, double cy, double r, double rotRad, Color cPrim, Color cSec, Color cWhite, double alpha, double sc)
        {
            if (alpha <= 0.02 || r < 4.0) return;
            dc.PushTransform(new RotateTransform(rotRad * 180.0 / Math.PI, cx, cy));

            // Filled translucent Yang half (luminous gold/secondary tint)
            StreamGeometry yang = new StreamGeometry();
            using (StreamGeometryContext sgc = yang.Open())
            {
                sgc.BeginFigure(new Point(cx, cy - r), true, true);
                sgc.ArcTo(new Point(cx, cy + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
                sgc.ArcTo(new Point(cx, cy), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Clockwise, true, true);
                sgc.ArcTo(new Point(cx, cy - r), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Counterclockwise, true, true);
            }
            yang.Freeze();
            SolidColorBrush bYang = new SolidColorBrush(Color.FromArgb((byte)(alpha * 86), cSec.R, cSec.G, cSec.B)); bYang.Freeze();
            dc.DrawGeometry(bYang, null, yang);

            // Filled translucent Yin half (rich elemental primary tint)
            StreamGeometry yin = new StreamGeometry();
            using (StreamGeometryContext sgc = yin.Open())
            {
                sgc.BeginFigure(new Point(cx, cy - r), true, true);
                sgc.ArcTo(new Point(cx, cy + r), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);
                sgc.ArcTo(new Point(cx, cy), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Clockwise, true, true);
                sgc.ArcTo(new Point(cx, cy - r), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Counterclockwise, true, true);
            }
            yin.Freeze();
            SolidColorBrush bYin = new SolidColorBrush(Color.FromArgb((byte)(alpha * 64), cPrim.R, cPrim.G, cPrim.B)); bYin.Freeze();
            dc.DrawGeometry(bYin, null, yin);

            // Glowing S-curve spine dividing Yin & Yang
            StreamGeometry sCurve = new StreamGeometry();
            using (StreamGeometryContext sgc = sCurve.Open())
            {
                sgc.BeginFigure(new Point(cx, cy - r), false, false);
                sgc.ArcTo(new Point(cx, cy), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Clockwise, true, true);
                sgc.ArcTo(new Point(cx, cy + r), new Size(r * 0.5, r * 0.5), 0, false, SweepDirection.Counterclockwise, true, true);
            }
            sCurve.Freeze();

            Pen pGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 165), cPrim.R, cPrim.G, cPrim.B)), 6.2 * sc); pGlow.Freeze();
            dc.DrawGeometry(null, pGlow, sCurve);
            Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha * 245), cWhite.R, cWhite.G, cWhite.B)), 2.2 * sc); pCore.Freeze();
            dc.DrawGeometry(null, pCore, sCurve);

            // Yin & Yang radiant jewel eyes with ringed halos
            DrawGlowRing(dc, cx, cy - r * 0.5, r * 0.16, cPrim, cWhite, alpha * 0.85, 1.4 * sc);
            DrawMiniStar(dc, cx, cy - r * 0.5, 12.0 * sc, 3.4 * sc, -rotRad,
                Color.FromArgb((byte)(alpha * 248), cWhite.R, cWhite.G, cWhite.B),
                Color.FromArgb((byte)(alpha * 150), cSec.R, cSec.G, cSec.B));

            DrawGlowRing(dc, cx, cy + r * 0.5, r * 0.16, cSec, cWhite, alpha * 0.85, 1.4 * sc);
            DrawMiniStar(dc, cx, cy + r * 0.5, 12.0 * sc, 3.4 * sc, rotRad,
                Color.FromArgb((byte)(alpha * 248), cWhite.R, cWhite.G, cWhite.B),
                Color.FromArgb((byte)(alpha * 150), cPrim.R, cPrim.G, cPrim.B));

            dc.Pop();
            DrawGlowRing(dc, cx, cy, r, cPrim, cWhite, alpha * 0.94, 2.4 * sc);
        }

        private static void DrawMiniStar(DrawingContext dc, double cx, double cy, double rOut, double rIn, double angle, Color core, Color glow)
        {
            SolidColorBrush gb = new SolidColorBrush(glow); gb.Freeze();
            dc.DrawEllipse(gb, null, new Point(cx, cy), rOut * 0.9, rOut * 0.9);
            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext sgc = sg.Open())
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = angle + i * Math.PI * 0.25;
                    double r = (i % 2 == 0) ? rOut : rIn;
                    Point p = new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r);
                    if (i == 0) sgc.BeginFigure(p, true, true);
                    else sgc.LineTo(p, false, false);
                }
            }
            sg.Freeze();
            SolidColorBrush cb = new SolidColorBrush(core); cb.Freeze();
            dc.DrawGeometry(cb, null, sg);
        }

        private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }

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
                    md.DpiX = dx; md.DpiY = dy; md.IsPrimary = (mi.dwFlags & 1) != 0;
                    list.Add(md);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }
    }

    public class VisualHost : FrameworkElement
    {
        private readonly DrawingVisual _visual;
        public VisualHost()
        {
            _visual = new DrawingVisual();
            AddVisualChild(_visual);
            AddLogicalChild(_visual);
            IsHitTestVisible = false;
        }
        public DrawingVisual Visual { get { return _visual; } }
        protected override int VisualChildrenCount { get { return 1; } }
        protected override Visual GetVisualChild(int index) { return _visual; }
    }

    public class TrailOverlayWindow : Window
    {
        public readonly MonitorInfoData Monitor;
        private readonly VisualHost _host;
        private bool _isCleared = true;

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
                if (!_isCleared)
                {
                    using (DrawingContext dc = _host.Visual.RenderOpen()) { }
                    _isCleared = true;
                }
                return;
            }
            _isCleared = false;
            using (DrawingContext dc = _host.Visual.RenderOpen())
            {
                engine.DrawToContext(dc, Monitor.Left, Monitor.Top, 96.0 / Monitor.DpiX, 96.0 / Monitor.DpiY, now);
            }
        }

        public void ClearNow()
        {
            if (!_isCleared)
            {
                using (DrawingContext dc = _host.Visual.RenderOpen()) { }
                _isCleared = true;
            }
        }
    }

    public class SwordTrailEngine
    {
        private readonly object _sync = new object();
        private readonly List<TrailSample> _samples = new List<TrailSample>(256);
        private readonly List<SparkParticle> _particles = new List<SparkParticle>(256);
        private readonly List<ClickRipple> _ripples = new List<ClickRipple>(32);
        private readonly Random _rng = new Random();

        public readonly Dictionary<string, SwordTheme> Themes = SwordTheme.CreateAll();
        public readonly Dictionary<string, BitmapSource> Sprites = new Dictionary<string, BitmapSource>();
        public readonly Dictionary<string, BitmapSource> ArrayBlades = new Dictionary<string, BitmapSource>();
        public readonly CircleGestureDetector CircleDetector = new CircleGestureDetector();
        public readonly SwordArrayEffect ArrayEffect = new SwordArrayEffect();

        public SwordTheme ActiveTheme;
        public ArrayFormation SelectedFormation = ArrayFormation.HeavenCrown;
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
            LoadSprites(baseDir);
            RefreshTailOffset();
        }

        public void LoadSprites(string baseDir)
        {
            for (int i = 0; i < SwordTheme.AllKeys.Length; i++)
            {
                string key = SwordTheme.AllKeys[i];
                string sp = Path.Combine(baseDir, "cursors", key, "sprite.png");
                if (File.Exists(sp))
                {
                    try
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.UriSource = new Uri(sp, UriKind.Absolute);
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.EndInit();
                        bi.Freeze();
                        Sprites[key] = bi;
                    }
                    catch { }
                }
                string bp = Path.Combine(baseDir, "cursors", key, "array_blade.png");
                if (File.Exists(bp))
                {
                    try
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.UriSource = new Uri(bp, UriKind.Absolute);
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.EndInit();
                        bi.Freeze();
                        ArrayBlades[key] = bi;
                    }
                    catch { }
                }
            }
        }

        public void SetStyle(string key)
        {
            if (Themes.ContainsKey(key))
            {
                lock (_sync) { ActiveTheme = Themes[key]; }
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
            int baseSize = 128;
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

        public static double DetectRenderedCursorPx()
        {
            double baseSize = ReadCursorBaseSize();
            double dpiScale = 1.0;
            try
            {
                List<MonitorInfoData> mons = NativeMethods.GetMonitors();
                for (int i = 0; i < mons.Count; i++)
                {
                    if (mons[i].IsPrimary) { dpiScale = mons[i].DpiX / 96.0; break; }
                }
            }
            catch { }
            return baseSize * dpiScale;
        }

        private double GetMaxTrailLife(bool boosted)
        {
            double baseLife = 0.34;
            if (LengthPreset == TrailLengthPreset.Short) baseLife = 0.22;
            else if (LengthPreset == TrailLengthPreset.Long) baseLife = 0.48;
            if (Mode == TrailMode.Turbo) return baseLife * (boosted ? 1.45 : 1.30);
            return boosted ? baseLife * 1.42 : baseLife;
        }

        public void TriggerSwordArrayAt(double cx, double cy, double now)
        {
            List<MonitorInfoData> mons = NativeMethods.GetMonitors();
            lock (_sync)
            {
                ArrayEffect.Trigger(cx, cy, now, SelectedFormation, ActiveTheme, mons);
            }
        }

        public void OnMouseMove(int x, int y, double now)
        {
            bool triggerArray = false;
            double trigX = x, trigY = y;

            lock (_sync)
            {
                // Always feed the 3-circles-in-3s gesture detector (even in DragOnly mode, as long as circle trigger is enabled!)
                if (CircleDetector.Enabled && !ArrayEffect.IsActive)
                {
                    triggerArray = CircleDetector.AddPoint(x, y, now, out trigX, out trigY);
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
                if (_samples.Count > 140) _samples.RemoveRange(0, _samples.Count - 140);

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
                lock (_sync) { _leftDown = lDown; _rightDown = rDown; }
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
                        ArrayEffect.ExpandBounds(ref _minX, ref _minY, ref _maxX, ref _maxY);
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

        public void DrawToContext(DrawingContext dc, double originX, double originY, double scaleX, double scaleY, double now)
        {
            List<TrailSample> samplesCopy;
            List<SparkParticle> particlesCopy;
            List<ClickRipple> ripplesCopy;
            SwordTheme th;
            bool drawCharge;
            double chProg, chCx, chCy, chRad;
            bool drawArray;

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
                drawArray = ArrayEffect.IsActive;
            }

            // 0. Epic Screen-Wide Sword Array (rendered cleanly beneath the cursor trail!)
            if (drawArray)
            {
                ArrayEffect.Draw(dc, originX, originY, scaleX, scaleY, now, Sprites, ArrayBlades, Themes);
            }

            // 0.5. Subtle Gesture Charge Ring while spinning circles #2 -> #3!
            if (drawCharge)
            {
                DrawChargeRing(dc, (chCx - originX) * scaleX, (chCy - originY) * scaleY, chRad * scaleX, chProg, th, now);
            }

            // 1. Multi-Layer Volumetric Sword-Qi Ribbon
            if (samplesCopy.Count >= 2)
            {
                List<SplinePoint> spine = BuildSmoothedSpline(samplesCopy, originX, originY, scaleX, scaleY, now);
                if (spine.Count >= 2) DrawSwordQiRibbon(dc, spine, th, now);
            }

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

                Pen pOuter = new Pen(new SolidColorBrush(Color.FromArgb((byte)(fade * 95), outerCol.R, outerCol.G, outerCol.B)), Math.Max(1.0, (7.0 * (1.0 - 0.55 * t)) * scaleX));
                pOuter.Freeze();
                dc.DrawEllipse(null, pOuter, new Point(cx, cy), rad, rad);

                Pen pCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(fade * 215), innerCol.R, innerCol.G, innerCol.B)), Math.Max(0.8, (2.2 * (1.0 - 0.5 * t)) * scaleX));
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
                    SolidColorBrush bg = new SolidColorBrush(Color.FromArgb((byte)(fade * 95), p.GlowColor.R, p.GlowColor.G, p.GlowColor.B)); bg.Freeze();
                    dc.DrawEllipse(bg, null, new Point(px, py), sz * 1.45, sz * 1.45);
                    SolidColorBrush bc = new SolidColorBrush(Color.FromArgb((byte)(fade * 235), p.CoreColor.R, p.CoreColor.G, p.CoreColor.B)); bc.Freeze();
                    dc.DrawEllipse(bc, null, new Point(px, py), sz * 0.55, sz * 0.55);
                }
            }
        }

        private static void DrawChargeRing(DrawingContext dc, double cx, double cy, double r, double prog, SwordTheme th, double now)
        {
            double a = Clamp(prog * 1.2, 0.15, 0.92);
            // Faint guide circle + bright growing progress arc
            Pen bgPen = new Pen(new SolidColorBrush(Color.FromArgb((byte)(a * 55), th.RunePrimary.R, th.RunePrimary.G, th.RunePrimary.B)), 2.5);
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
            Pen pg = new Pen(new SolidColorBrush(Color.FromArgb((byte)(a * 145), th.RunePrimary.R, th.RunePrimary.G, th.RunePrimary.B)), 7.5);
            pg.StartLineCap = PenLineCap.Round; pg.EndLineCap = PenLineCap.Round; pg.Freeze();
            dc.DrawGeometry(null, pg, sg);

            Pen pc = new Pen(new SolidColorBrush(Color.FromArgb((byte)(a * 235), 248, 255, 252)), 2.4);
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
                    if (d >= 1.2 || i == pts.Count - 1) { arc += d; SplinePoint p = pts[i]; p.ArcLen = arc; clean.Add(p); }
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

        private void DrawSwordQiRibbon(DrawingContext dc, List<SplinePoint> spine, SwordTheme th, double now)
        {
            int n = spine.Count;
            if (n < 2) return;
            double totalArc = Math.Max(1.0, spine[n - 1].ArcLen);
            double maxIntensity = 0.0;
            bool anyDrag = false;
            for (int i = 0; i < n; i++)
            {
                if (spine[i].Intensity > maxIntensity) maxIntensity = spine[i].Intensity;
                if (spine[i].IsDrag) anyDrag = true;
            }

            double[] halfWidths = new double[n];
            double[] alphas = new double[n];
            double[] uVals = new double[n];
            for (int i = 0; i < n; i++)
            {
                double uArc = spine[i].ArcLen / totalArc;
                uVals[i] = uArc;
                double u = Clamp(Math.Min(uArc, spine[i].AgeFrac * 1.15), 0.0, 1.0);
                double headCap = (uArc > 0.88) ? Math.Cos(((uArc - 0.88) / 0.12) * Math.PI * 0.48) : 1.0;
                double shape = Math.Pow(u, 0.82) * headCap;
                double baseW = (6.6 + 4.5 * Clamp(spine[i].Intensity - 0.8, 0.0, 1.4)) * _widthScale;
                halfWidths[i] = Math.Max(0.18, baseW * shape);
                alphas[i] = Math.Pow(u, 1.12) * Clamp(0.75 + 0.25 * (spine[i].Intensity / 1.8), 0.58, 1.0);
            }

            int step = Math.Max(1, n / 24);

            DrawSmoothRibbonPass(dc, spine, halfWidths, alphas, uVals, step, 3.25,
                delegate(double u, double a, bool drag) { Color c = LerpColor(th.HazeStart, th.HazeEnd, u); return Color.FromArgb((byte)Clamp(a * (drag ? 34.0 : 26.0), 0, 255), c.R, c.G, c.B); });
            DrawSmoothRibbonPass(dc, spine, halfWidths, alphas, uVals, step, 2.20,
                delegate(double u, double a, bool drag) { Color c = LerpColor(th.BloomStart, th.BloomEnd, u); return Color.FromArgb((byte)Clamp(a * (drag ? 62.0 : 48.0), 0, 255), c.R, c.G, c.B); });
            DrawSmoothRibbonPass(dc, spine, halfWidths, alphas, uVals, step, 1.42,
                delegate(double u, double a, bool drag) { Color c = LerpColor(th.DepthStart, th.DepthEnd, u); return Color.FromArgb((byte)Clamp(a * (drag ? 128.0 : 108.0), 0, 255), c.R, c.G, c.B); });
            DrawSmoothRibbonPass(dc, spine, halfWidths, alphas, uVals, step, 0.92,
                delegate(double u, double a, bool drag)
                {
                    Color c = (u < 0.62) ? LerpColor(th.BodyStart, th.BodyMid, u / 0.62) : LerpColor(th.BodyMid, th.BodyEnd, (u - 0.62) / 0.38);
                    return Color.FromArgb((byte)Clamp(a * (drag ? 222.0 : 195.0), 0, 255), c.R, c.G, c.B);
                });
            DrawSmoothRibbonPass(dc, spine, halfWidths, alphas, uVals, step, 0.34,
                delegate(double u, double a, bool drag)
                {
                    Color c = LerpColor(th.CoreStart, th.CoreEnd, Math.Pow(u, 0.65));
                    return Color.FromArgb((byte)Clamp(Math.Pow(a, 0.82) * (drag ? 250.0 : 230.0), 0, 255), c.R, c.G, c.B);
                });

            if (maxIntensity > 1.15 && totalArc > 18.0)
            {
                double filamentStrength = Clamp((maxIntensity - 1.15) / 0.60, 0.0, 1.0);
                for (int strand = 0; strand < 2; strand++)
                {
                    double phaseSign = (strand == 0) ? 1.0 : -1.0;
                    for (int i = 0; i < n - 1; i += Math.Max(1, step))
                    {
                        int iEnd = Math.Min(n - 1, i + Math.Max(1, step));
                        int iMid = (i + iEnd) / 2;
                        double u = spine[iMid].ArcLen / totalArc;
                        double env = Math.Sin(u * Math.PI) * alphas[iMid] * filamentStrength;
                        if (env < 0.03) continue;

                        StreamGeometry sg = new StreamGeometry();
                        using (StreamGeometryContext sgc = sg.Open())
                        {
                            bool firstPt = true;
                            for (int k = i; k < iEnd; k++)
                            {
                                for (int sub = 0; sub < 2; sub++)
                                {
                                    double f = sub * 0.5;
                                    double sx = Lerp(spine[k].X, spine[k + 1].X, f);
                                    double sy = Lerp(spine[k].Y, spine[k + 1].Y, f);
                                    double snx = Lerp(spine[k].Nx, spine[k + 1].Nx, f);
                                    double sny = Lerp(spine[k].Ny, spine[k + 1].Ny, f);
                                    double sarc = Lerp(spine[k].ArcLen, spine[k + 1].ArcLen, f);
                                    double shw = Lerp(halfWidths[k], halfWidths[k + 1], f);
                                    double uk = sarc / totalArc;
                                    double wave = Math.Sin(sarc * 0.044 - now * 16.0 + (strand * Math.PI)) * phaseSign;
                                    double lat = wave * (shw * 1.55 + 3.6 * _widthScale * Math.Sin(uk * Math.PI));
                                    Point pt = new Point(sx + snx * lat, sy + sny * lat);
                                    if (firstPt) { sgc.BeginFigure(pt, false, false); firstPt = false; }
                                    else sgc.LineTo(pt, true, true);
                                }
                            }
                            double ukEnd = spine[iEnd].ArcLen / totalArc;
                            double waveEnd = Math.Sin(spine[iEnd].ArcLen * 0.044 - now * 16.0 + (strand * Math.PI)) * phaseSign;
                            double latEnd = waveEnd * (halfWidths[iEnd] * 1.55 + 3.6 * _widthScale * Math.Sin(ukEnd * Math.PI));
                            sgc.LineTo(new Point(spine[iEnd].X + spine[iEnd].Nx * latEnd, spine[iEnd].Y + spine[iEnd].Ny * latEnd), true, true);
                        }
                        sg.Freeze();

                        Color fCol = (strand == 1 && (anyDrag || Mode == TrailMode.Turbo))
                            ? LerpColor(th.FilamentBStart, th.FilamentBEnd, u)
                            : LerpColor(th.FilamentAStart, th.FilamentAEnd, u);

                        Pen penGlow = new Pen(new SolidColorBrush(Color.FromArgb((byte)(env * 92), fCol.R, fCol.G, fCol.B)), Math.Max(1.6, 4.4 * _widthScale * env));
                        penGlow.StartLineCap = PenLineCap.Round; penGlow.EndLineCap = PenLineCap.Round; penGlow.Freeze();
                        dc.DrawGeometry(null, penGlow, sg);

                        Pen penCore = new Pen(new SolidColorBrush(Color.FromArgb((byte)(env * 235), fCol.R, fCol.G, fCol.B)), Math.Max(0.85, 1.65 * _widthScale * env));
                        penCore.StartLineCap = PenLineCap.Round; penCore.EndLineCap = PenLineCap.Round; penCore.Freeze();
                        dc.DrawGeometry(null, penCore, sg);
                    }
                }
            }

            SplinePoint head = spine[n - 1];
            double ha = alphas[n - 1];
            if (ha > 0.12)
            {
                double hr = (6.0 + 3.5 * Clamp(head.Intensity - 0.8, 0.0, 1.2)) * _widthScale;
                RadialGradientBrush orb = new RadialGradientBrush(
                    Color.FromArgb((byte)(ha * 230), th.CoreEnd.R, th.CoreEnd.G, th.CoreEnd.B),
                    Color.FromArgb(0, th.BloomEnd.R, th.BloomEnd.G, th.BloomEnd.B));
                orb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(ha * 165), th.BodyMid.R, th.BodyMid.G, th.BodyMid.B), 0.38));
                orb.Freeze();
                dc.DrawEllipse(orb, null, new Point(head.X, head.Y), hr * 1.9, hr * 1.9);
            }
        }

        private delegate Color RibbonColorFunc(double u, double alpha, bool isDrag);

        private static void DrawSmoothRibbonPass(DrawingContext dc, List<SplinePoint> spine, double[] halfWidths, double[] alphas, double[] uVals, int step, double widthMult, RibbonColorFunc colorFn)
        {
            int n = spine.Count;
            for (int i = 0; i < n - 1; i += step)
            {
                int iEnd = Math.Min(n - 1, i + step);
                if (alphas[i] < 0.015 && alphas[iEnd] < 0.015) continue;
                Color cStart = colorFn(uVals[i], alphas[i], spine[i].IsDrag);
                Color cEnd = colorFn(uVals[iEnd], alphas[iEnd], spine[iEnd].IsDrag);
                if (cStart.A <= 1 && cEnd.A <= 1) continue;

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext sgc = sg.Open())
                {
                    double w0 = halfWidths[i] * widthMult;
                    sgc.BeginFigure(new Point(spine[i].X + spine[i].Nx * w0, spine[i].Y + spine[i].Ny * w0), true, true);
                    for (int k = i + 1; k <= iEnd; k++)
                    {
                        double wk = halfWidths[k] * widthMult;
                        sgc.LineTo(new Point(spine[k].X + spine[k].Nx * wk, spine[k].Y + spine[k].Ny * wk), false, false);
                    }
                    for (int k = iEnd; k >= i; k--)
                    {
                        double wk = halfWidths[k] * widthMult;
                        sgc.LineTo(new Point(spine[k].X - spine[k].Nx * wk, spine[k].Y - spine[k].Ny * wk), false, false);
                    }
                }
                sg.Freeze();

                Point pA = new Point(spine[i].X, spine[i].Y);
                Point pB = new Point(spine[iEnd].X, spine[iEnd].Y);
                Brush br;
                if (Math.Abs(pB.X - pA.X) + Math.Abs(pB.Y - pA.Y) > 0.5)
                {
                    LinearGradientBrush lgb = new LinearGradientBrush(cStart, cEnd, pA, pB);
                    lgb.MappingMode = BrushMappingMode.Absolute; lgb.Freeze(); br = lgb;
                }
                else
                {
                    SolidColorBrush scb = new SolidColorBrush(cEnd); scb.Freeze(); br = scb;
                }
                dc.DrawGeometry(br, null, sg);
            }
        }

        private static void DrawFourPointStar(DrawingContext dc, double cx, double cy, double rOuter, double rInner, double angle, Color coreColor, Color glowColor)
        {
            if (rOuter < 0.8) return;
            SolidColorBrush gb = new SolidColorBrush(glowColor); gb.Freeze();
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
            SolidColorBrush cb = new SolidColorBrush(coreColor); cb.Freeze();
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
            SolidColorBrush gb = new SolidColorBrush(glowColor); gb.Freeze();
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
            SolidColorBrush cb = new SolidColorBrush(coreColor); cb.Freeze();
            dc.DrawGeometry(cb, null, gCore);
        }

        private static double CatmullRom(double p0, double p1, double p2, double p3, double t)
        {
            double t2 = t * t, t3 = t2 * t;
            return 0.5 * ((2.0 * p1) + (-p0 + p2) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2 + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3);
        }
        private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
        private static Color LerpColor(Color a, Color b, double t)
        {
            t = Clamp(t, 0.0, 1.0);
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
    }

    public class FlyingSwordApp : Application
    {
        private readonly string _baseDir;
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
        private Forms.ToolStripMenuItem _miArrBagua, _miArrFive, _miArrCrown;
        private readonly Dictionary<string, Forms.ToolStripMenuItem> _styleItems = new Dictionary<string, Forms.ToolStripMenuItem>();
        private Forms.ToolStripMenuItem _miStartup;

        private double _lastFallbackCheck;
        private double _lastActivityTime;
        private bool _renderLoopActive;
        private System.Windows.Threading.DispatcherTimer _idleFallbackTimer;

        public FlyingSwordApp(string baseDir)
        {
            _baseDir = baseDir;
            _engine = new SwordTrailEngine(baseDir);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            SetupOverlays();
            SetupMouseHook();
            SetupTrayIcon();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            _idleFallbackTimer = new System.Windows.Threading.DispatcherTimer();
            _idleFallbackTimer.Interval = TimeSpan.FromMilliseconds(120);
            _idleFallbackTimer.Tick += delegate
            {
                if (!_renderLoopActive && (_engine.Enabled || _engine.CircleDetector.Enabled))
                {
                    double now = _clock.Elapsed.TotalSeconds;
                    _engine.SyncFallbackCursor(now);
                    _engine.StepPhysics(now);
                    if (_engine.HasActiveContent) WakeRenderLoop(now);
                }
            };
            _idleFallbackTimer.Start();
        }

        private void WakeRenderLoop(double now)
        {
            _lastActivityTime = now;
            if (!_renderLoopActive)
            {
                _renderLoopActive = true;
                CompositionTarget.Rendering += OnRenderFrame;
            }
        }

        private void SleepRenderLoop()
        {
            if (_renderLoopActive)
            {
                _renderLoopActive = false;
                CompositionTarget.Rendering -= OnRenderFrame;
            }
        }

        private void SetupOverlays()
        {
            for (int i = 0; i < _overlays.Count; i++) { try { _overlays[i].Close(); } catch { } }
            _overlays.Clear();
            List<MonitorInfoData> monitors = NativeMethods.GetMonitors();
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
            }));
        }

        private void SetupMouseHook()
        {
            _hookProc = MouseHookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _mouseHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
            }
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
                        WakeRenderLoop(now);
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            if ((_engine.Enabled || _engine.CircleDetector.Enabled) && (now - _lastFallbackCheck > 0.03))
            {
                _lastFallbackCheck = now;
                _engine.SyncFallbackCursor(now);
            }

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
            _miSize48 = new Forms.ToolStripMenuItem("精巧 (48 · 约60px)");
            _miSize64 = new Forms.ToolStripMenuItem("经典 (64 · 约80px)");
            _miSize96 = new Forms.ToolStripMenuItem("威武 (96 · 约120px)");
            _miSize128 = new Forms.ToolStripMenuItem("至尊2倍 (128 · 约160px 推荐)");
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
                UpdateMenuChecks();
            };
            miArray.DropDownItems.Add(_miCircleEnable);

            Forms.ToolStripMenuItem miTriggerNow = new Forms.ToolStripMenuItem("立即在屏幕中央释放剑阵");
            miTriggerNow.Click += delegate { TriggerSwordArrayCenter(); };
            miArray.DropDownItems.Add(miTriggerNow);
            miArray.DropDownItems.Add(new Forms.ToolStripSeparator());

            _miArrBagua = new Forms.ToolStripMenuItem("八卦天罡剑阵 (26剑 · 精雕星盘八卦太极)");
            _miArrFive = new Forms.ToolStripMenuItem("五行圣剑大阵 (25剑 · 十瓣神莲五剑齐聚)");
            _miArrCrown = new Forms.ToolStripMenuItem("大庚剑阵 · 凡人72剑 (青竹蜂云剑+辟邪金雷+落花)");
            _miArrBagua.Click += delegate { _engine.SelectedFormation = ArrayFormation.BaguaTiangang; UpdateMenuChecks(); };
            _miArrFive.Click += delegate { _engine.SelectedFormation = ArrayFormation.FiveElements; UpdateMenuChecks(); };
            _miArrCrown.Click += delegate { _engine.SelectedFormation = ArrayFormation.HeavenCrown; UpdateMenuChecks(); };
            miArray.DropDownItems.Add(_miArrBagua);
            miArray.DropDownItems.Add(_miArrFive);
            miArray.DropDownItems.Add(_miArrCrown);
            menu.Items.Add(miArray);

            menu.Items.Add(new Forms.ToolStripSeparator());

            // 4. Trail Mode & Length & Click Ripple
            Forms.ToolStripMenuItem miModes = new Forms.ToolStripMenuItem("剑尾模式");
            _miModeSmart = new Forms.ToolStripMenuItem("灵动御剑 (移动轻尾 + 拖动爆发)");
            _miModeTurbo = new Forms.ToolStripMenuItem("狂飙剑仙 (全程高能炫酷双丝剑尾)");
            _miModeDragOnly = new Forms.ToolStripMenuItem("仅拖动显示 (按住拖动时触发)");
            _miModeSmart.Click += delegate { _engine.Mode = TrailMode.Smart; UpdateMenuChecks(); };
            _miModeTurbo.Click += delegate { _engine.Mode = TrailMode.Turbo; UpdateMenuChecks(); };
            _miModeDragOnly.Click += delegate { _engine.Mode = TrailMode.DragOnly; UpdateMenuChecks(); };
            miModes.DropDownItems.Add(_miModeSmart);
            miModes.DropDownItems.Add(_miModeTurbo);
            miModes.DropDownItems.Add(_miModeDragOnly);
            menu.Items.Add(miModes);

            Forms.ToolStripMenuItem miLen = new Forms.ToolStripMenuItem("剑尾长度");
            _miLenShort = new Forms.ToolStripMenuItem("短 (轻盈干练)");
            _miLenMed = new Forms.ToolStripMenuItem("中 (平衡推荐)");
            _miLenLong = new Forms.ToolStripMenuItem("长 (飘逸拉风)");
            _miLenShort.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Short; UpdateMenuChecks(); };
            _miLenMed.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Medium; UpdateMenuChecks(); };
            _miLenLong.Click += delegate { _engine.LengthPreset = TrailLengthPreset.Long; UpdateMenuChecks(); };
            miLen.DropDownItems.Add(_miLenShort);
            miLen.DropDownItems.Add(_miLenMed);
            miLen.DropDownItems.Add(_miLenLong);
            menu.Items.Add(miLen);

            _miClickRipple = new Forms.ToolStripMenuItem("点击剑气涟漪");
            _miClickRipple.Checked = true;
            _miClickRipple.Click += delegate
            {
                _engine.ClickRippleEnabled = !_engine.ClickRippleEnabled;
                _miClickRipple.Checked = _engine.ClickRippleEnabled;
            };
            menu.Items.Add(_miClickRipple);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem miRestoreCursor = new Forms.ToolStripMenuItem("一键恢复系统默认鼠标");
            miRestoreCursor.Click += delegate
            {
                RunScript("restore_cursor.ps1");
                _trayIcon.ShowBalloonTip(2200, "仙侠飞剑鼠标", "已恢复为您原来的 Windows 默认鼠标。", Forms.ToolTipIcon.Info);
            };
            menu.Items.Add(miRestoreCursor);

            _miStartup = new Forms.ToolStripMenuItem("开机自动启动飞剑特效");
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

        private void ApplySwordStyle(string styleKey)
        {
            try
            {
                string dir = Path.Combine(_baseDir, "cursors", styleKey);
                if (!Directory.Exists(dir)) return;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (key != null)
                    {
                        key.SetValue("Arrow", Path.Combine(dir, "normal.ani"));
                        key.SetValue("Hand", Path.Combine(dir, "link.ani"));
                        key.SetValue("Wait", Path.Combine(dir, "busy.ani"));
                        key.SetValue("AppStarting", Path.Combine(dir, "working.ani"));
                        key.SetValue("Help", Path.Combine(dir, "help.ani"));
                        key.SetValue("IBeam", Path.Combine(dir, "ibeam.cur"));
                        key.SetValue("Crosshair", Path.Combine(dir, "cross.cur"));
                        key.SetValue("SizeNS", Path.Combine(dir, "ns.cur"));
                        key.SetValue("SizeWE", Path.Combine(dir, "we.cur"));
                        key.SetValue("SizeNWSE", Path.Combine(dir, "nwse.cur"));
                        key.SetValue("SizeNESW", Path.Combine(dir, "nesw.cur"));
                        key.SetValue("SizeAll", Path.Combine(dir, "move.cur"));
                        key.SetValue("UpArrow", Path.Combine(dir, "up.cur"));
                        key.SetValue("No", Path.Combine(dir, "no.cur"));
                        key.SetValue("NWPen", Path.Combine(dir, "normal.ani"));
                        key.SetValue("Person", Path.Combine(dir, "link.ani"));
                        key.SetValue("Pin", Path.Combine(dir, "link.ani"));
                        key.SetValue("", _engine.Themes[styleKey].DisplayName + " (Flying Sword)");
                        key.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                    }
                }
                NativeMethods.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x02);
                _engine.SetStyle(styleKey);
                UpdateTrayIconImage(styleKey);
                UpdateMenuChecks();
            }
            catch { }
        }

        private void ApplySwordSize(int baseSize)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (key != null) key.SetValue("CursorBaseSize", baseSize, RegistryValueKind.DWord);
                }
                NativeMethods.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x02);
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
            _miArrBagua.Checked = (_engine.SelectedFormation == ArrayFormation.BaguaTiangang);
            _miArrFive.Checked = (_engine.SelectedFormation == ArrayFormation.FiveElements);
            _miArrCrown.Checked = (_engine.SelectedFormation == ArrayFormation.HeavenCrown);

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

        private void ToggleStartup()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (IsStartupEnabled()) { key.DeleteValue("FlyingSwordTrail", false); _miStartup.Checked = false; }
                    else { key.SetValue("FlyingSwordTrail", "\"" + Process.GetCurrentProcess().MainModule.FileName + "\""); _miStartup.Checked = true; }
                }
            }
            catch { }
        }

        private void RunScript(string scriptName)
        {
            try
            {
                string path = Path.Combine(_baseDir, scriptName);
                if (!File.Exists(path)) return;
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + path + "\"";
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SleepRenderLoop();
            if (_idleFallbackTimer != null) { _idleFallbackTimer.Stop(); _idleFallbackTimer = null; }
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (_mouseHook != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            for (int i = 0; i < _overlays.Count; i++) { try { _overlays[i].Close(); } catch { } }
            base.OnExit(e);
        }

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

            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                // Deep nocturnal Xianxia sky backdrop (matching the reference frame ambiance!)
                RadialGradientBrush sky = new RadialGradientBrush(
                    Color.FromRgb(10, 26, 22),
                    Color.FromRgb(5, 9, 13));
                sky.Freeze();
                dc.DrawRectangle(sky, null, new Rect(0, 0, W, H));

                SwordArrayEffect arr = new SwordArrayEffect();
                arr.Trigger(W * 0.5, H * 0.5, 0.0, ArrayFormation.HeavenCrown, eng.Themes["qingming"], fakeMons);
                arr.CenterX = W * 0.5;
                arr.CenterY = H * 0.5;
                arr.FitScale = 0.96;
                arr.Draw(dc, 0, 0, 1.0, 1.0, 2.15, eng.Sprites, eng.ArrayBlades, eng.Themes);
            }

            RenderTargetBitmap rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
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

            // 2. Ensure 3 fast circles within 1.8s DO trigger cleanly
            det.Reset();
            bool triggered = false;
            double trigAt = 0.0;
            t = 5.0;
            for (int i = 0; i <= 90; i++)
            {
                t += 0.02; // 1.8 seconds total for 3 full circles
                double ang = (i / 30.0) * 2.0 * Math.PI;
                double x = 960.0 + Math.Cos(ang) * 110.0;
                double y = 540.0 + Math.Sin(ang) * 105.0;
                if (det.AddPoint(x, y, t, out tx, out ty))
                {
                    triggered = true;
                    trigAt = t - 5.0;
                    Console.WriteLine(string.Format("PASS: 3-circle gesture triggered at t={0:F2}s center=({1:F0},{2:F0})", trigAt, tx, ty));
                    break;
                }
            }
            if (!triggered) { Console.WriteLine("FAIL: 3 circles did not trigger!"); return 2; }

            // 3. Ensure 3 slow circles taking 4.5s (> 3.0s) do NOT trigger!
            det.Reset();
            bool slowTrig = false;
            t = 15.0;
            for (int i = 0; i <= 90; i++)
            {
                t += 0.05; // 4.5 seconds total -> should NOT trigger within 3.0s window!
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

    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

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
            if (!createdNew) return;

            try
            {
                FlyingSwordApp app = new FlyingSwordApp(baseDir);
                app.Run();
            }
            finally
            {
                try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                try { _singleInstanceMutex.Dispose(); } catch { }
            }
        }
    }
}

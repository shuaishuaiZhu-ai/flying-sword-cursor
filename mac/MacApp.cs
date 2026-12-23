using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;

namespace FlyingSwordTrail
{
    /// <summary>Choices that Windows keeps in its cursor registry keys.</summary>
    internal static class Settings
    {
        // Size 64 draws the 160 px frames on 80 points, which is exactly sharp on Retina displays.
        public static string Style = "qingming";
        public static int Size = 64;
        public static bool SwordPointer = true;

        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "FlyingSwordTrail", "settings.txt"); }
        }

        public static void Load()
        {
            try
            {
                string[] v = File.ReadAllLines(FilePath);
                if (SwordTheme.AllKeys.Contains(v[0])) Style = v[0];
                Size = Math.Clamp(int.Parse(v[1]), 24, 256);
                SwordPointer = v[2] == "1";
            }
            catch { } // missing or damaged: keep the defaults
        }

        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, new string[] { Style, Size.ToString(), SwordPointer ? "1" : "0" });
        }
    }

    /// <summary>A transparent window that shows one Skia picture and lets every click through.</summary>
    internal class PictureWindow : Window
    {
        private SKPicture _picture;

        public PictureWindow(double width, double height)
        {
            WindowDecorations = WindowDecorations.None;
            TransparencyLevelHint = new WindowTransparencyLevel[] { WindowTransparencyLevel.Transparent };
            Background = null;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            CanResize = false;
            Width = width;
            Height = height;
            Title = "FlyingSwordTrailOverlay";
        }

        /// <summary>null clears the window.</summary>
        public void SetPicture(SKPicture p)
        {
            if (p == null && _picture == null) return;
            // The render thread may still draw the old picture, so the finalizer frees it.
            _picture = p;
            InvalidateVisual();
        }

        public override void Render(DrawingContext dc)
        {
            if (_picture != null) dc.Custom(new PictureOp(_picture, new Rect(Bounds.Size)));
        }

        private class PictureOp : ICustomDrawOperation
        {
            private readonly SKPicture _p;
            public Rect Bounds { get; private set; }
            public PictureOp(SKPicture p, Rect bounds) { _p = p; Bounds = bounds; }
            public bool HitTest(Point p) { return false; }
            public bool Equals(ICustomDrawOperation other) { return ReferenceEquals(this, other); }
            public void Dispose() { }
            public void Render(ImmediateDrawingContext ctx)
            {
                ISkiaSharpApiLeaseFeature skia = ctx.TryGetFeature<ISkiaSharpApiLeaseFeature>();
                using (ISkiaSharpApiLease lease = skia.Lease()) lease.SkCanvas.DrawPicture(_p);
            }
        }
    }

    internal class Overlay : PictureWindow
    {
        private readonly MonitorInfoData _monitor;
        private readonly EffectLayers _layers = new EffectLayers();

        public Overlay(MonitorInfoData m) : base(m.Width, m.Height)
        {
            _monitor = m;
            Show();
            Desktop.MakeOverlay(this, m.Left, m.Top, m.Width, m.Height, false);
        }

        public void RenderFrame(SwordTrailEngine engine, double now)
        {
            if (!engine.IntersectsMonitor(_monitor)) { ClearNow(); return; }
            engine.RenderTo(_layers, _monitor.Left, _monitor.Top, 1.0, 1.0, _monitor.Width, _monitor.Height, now);
            SetPicture(_layers.Snapshot());
        }

        public void ClearNow() { _layers.Clear(); SetPicture(null); }
    }

    /// <summary>The animated sword that takes the place of the system pointer.</summary>
    internal class SwordPointer : PictureWindow
    {
        private readonly List<SKPicture> _frames = new List<SKPicture>();
        private readonly double _frameTime;
        private readonly double _hotX, _hotY;
        private int _shown = -1;
        private double _x = double.NaN, _y;

        /// <summary>size: edge of the square image in points.</summary>
        public SwordPointer(string aniPath, double size) : base(size, size)
        {
            // RIFF 'ACON': the 'anih' chunk has the frame time in 1/60 s, every 'icon' chunk is a complete .cur file.
            byte[] d = File.ReadAllBytes(aniPath);
            int i = 12;
            while (i + 8 <= d.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(d, i, 4);
                int len = BitConverter.ToInt32(d, i + 4);
                if (id == "LIST") { i += 12; continue; }
                if (id == "anih") _frameTime = BitConverter.ToInt32(d, i + 8 + 28) / 60.0;
                if (id == "icon")
                {
                    using (SKBitmap bmp = SKBitmap.Decode(d.AsSpan(i + 8, len)))
                    using (SKImage img = SKImage.FromBitmap(bmp))
                    using (SKPictureRecorder rec = new SKPictureRecorder())
                    {
                        SKRect box = new SKRect(0, 0, (float)size, (float)size);
                        rec.BeginRecording(box).DrawImage(img, box, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                        _frames.Add(rec.EndRecording());
                        _hotX = BitConverter.ToUInt16(d, i + 8 + 10) * size / bmp.Width;
                        _hotY = BitConverter.ToUInt16(d, i + 8 + 12) * size / bmp.Height;
                    }
                }
                i += 8 + len + (len & 1);
            }
            Show();
            Desktop.MakeOverlay(this, 0, 0, size, size, true);
        }

        /// <summary>animate: false keeps the current frame, so a resting mouse costs no drawing.</summary>
        public void Update(double x, double y, double now, bool animate)
        {
            int frame = (int)(now / _frameTime) % _frames.Count;
            if (frame != _shown && (animate || _shown < 0)) { _shown = frame; SetPicture(_frames[frame]); }
            if (x == _x && y == _y) return;
            _x = x; _y = y;
            Desktop.Move(this, x - _hotX, y - _hotY);
        }
    }

    public class MacApp : Application
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<Overlay> _overlays = new List<Overlay>();
        private readonly List<Action> _checks = new List<Action>();
        private IClassicDesktopStyleApplicationLifetime _life;
        private SwordTrailEngine _engine;
        private SwordPointer _pointer;
        private TrayIcon _tray;
        private DispatcherTimer _poll;
        private bool _renderLoopActive;
        private double _x, _y, _lastMove, _lastActivity, _lastPointerCheck;
        private uint _leftPresses, _rightPresses;

        private double Now { get { return _clock.Elapsed.TotalSeconds; } }

        public override void OnFrameworkInitializationCompleted()
        {
            Settings.Load();
            _engine = new SwordTrailEngine(Program.BaseDir);
            _leftPresses = Desktop.Presses(true);
            _rightPresses = Desktop.Presses(false);
            SetupWindows();
            SetupMenu();

            _life = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            _life.Exit += delegate { Desktop.HidePointer(false); };

            // Finds out that the mouse started to move. The render loop takes over from there.
            _poll = new DispatcherTimer(DispatcherPriority.Input);
            _poll.Interval = TimeSpan.FromMilliseconds(15);
            _poll.Tick += delegate { OnPoll(); };
            _poll.Start();
            base.OnFrameworkInitializationCompleted();
        }

        private void SetupWindows()
        {
            List<MonitorInfoData> monitors = NativeMethods.GetMonitors();
            // No active display, for example during sleep. The old overlays stay and report the next change.
            if (monitors.Count == 0 && _overlays.Count > 0) return;
            if (_overlays.Count > 0) _overlays[0].Screens.Changed -= OnScreensChanged;
            List<Window> old = new List<Window>(_overlays);
            _overlays.Clear();
            foreach (MonitorInfoData m in monitors) _overlays.Add(new Overlay(m));
            foreach (Window w in old) w.Close();
            // The render loop runs on the first overlay, so it must start again on the new one.
            _renderLoopActive = false;
            if (_overlays.Count > 0) _overlays[0].Screens.Changed += OnScreensChanged;
            SetupPointer();
        }

        private void OnScreensChanged(object sender, EventArgs e) { Dispatcher.UIThread.Post(SetupWindows); }

        private void SetupPointer()
        {
            if (_pointer != null) { _pointer.Close(); _pointer = null; }
            if (Settings.SwordPointer)
            {
                // Same proportion as Windows: base size 128 shows the 160 px frames unscaled.
                _pointer = new SwordPointer(Path.Combine(Program.BaseDir, "cursors", Settings.Style, "normal.ani"), Settings.Size * 1.25);
                Desktop.CursorPosition(out _x, out _y);
                _pointer.Update(_x, _y, Now, true);
            }
            Desktop.HidePointer(Settings.SwordPointer);
        }

        private bool IsResting(double now) { return now - _lastMove > 5.0; }

        private void OnPoll()
        {
            double now = Now;
            if (now - _lastPointerCheck > 0.5) { _lastPointerCheck = now; Desktop.KeepPointerHidden(); }
            if (!_renderLoopActive && ReadMouse(now)) WakeRenderLoop(now);
            double ms = IsResting(now) ? 50 : 15; // fewer wake-ups
            if (_poll.Interval.TotalMilliseconds != ms) _poll.Interval = TimeSpan.FromMilliseconds(ms);
        }

        /// <summary>Feeds the engine and moves the sword. Returns true if the mouse did anything.</summary>
        private bool ReadMouse(double now)
        {
            double x, y;
            if (!Desktop.CursorPosition(out x, out y)) return false;
            bool active = x != _x || y != _y;
            _x = x; _y = y;
            if (active) _lastMove = now;
            if (_pointer != null) _pointer.Update(x, y, now, !IsResting(now));

            _engine.SyncFallbackCursor(now);
            active |= ReadButton(true, ref _leftPresses, now);
            active |= ReadButton(false, ref _rightPresses, now);
            if (active) _lastActivity = now;
            return active && (_engine.Enabled || _engine.CircleDetector.Enabled);
        }

        private bool ReadButton(bool left, ref uint seen, double now)
        {
            uint n = Desktop.Presses(left);
            if (n == seen) return false;
            seen = n;
            _engine.OnMouseButton(left, true, (int)Math.Round(_x), (int)Math.Round(_y), now);
            // A press that is already over must not count as dragging.
            if (NativeMethods.GetAsyncKeyState(left ? NativeMethods.VK_LBUTTON : NativeMethods.VK_RBUTTON) == 0)
                _engine.OnMouseButton(left, false, (int)Math.Round(_x), (int)Math.Round(_y), now);
            return true;
        }

        private void WakeRenderLoop(double now)
        {
            _lastActivity = now;
            if (_renderLoopActive || _overlays.Count == 0) return;
            _renderLoopActive = true;
            RequestFrame(_overlays[0]);
        }

        private void RequestFrame(Overlay host)
        {
            host.RequestAnimationFrame(delegate { if (_overlays.Contains(host)) OnFrame(host); });
        }

        private void OnFrame(Overlay host)
        {
            double now = Now;
            ReadMouse(now);
            _engine.StepPhysics(now);
            foreach (Overlay o in _overlays) o.RenderFrame(_engine, now);
            if (_engine.HasActiveContent || now - _lastActivity < 0.30) RequestFrame(host);
            else _renderLoopActive = false;
        }

        // ---- menu ----

        private NativeMenuItem Item(NativeMenu menu, string text, Action click, Func<bool> isChecked = null)
        {
            NativeMenuItem item = new NativeMenuItem(text);
            if (isChecked != null)
            {
                item.ToggleType = MenuItemToggleType.CheckBox;
                _checks.Add(delegate { item.IsChecked = isChecked(); });
            }
            item.Click += delegate { click(); foreach (Action a in _checks) a(); };
            menu.Add(item);
            return item;
        }

        private static NativeMenu Sub(NativeMenu menu, string text)
        {
            NativeMenu sub = new NativeMenu();
            menu.Add(new NativeMenuItem(text) { Menu = sub });
            return sub;
        }

        private void SetupMenu()
        {
            NativeMenu menu = new NativeMenu();
            Item(menu, "剑尾特效", ToggleTrail, delegate { return _engine.Enabled; });
            Item(menu, "飞剑指针（代替系统鼠标箭头）", delegate { Settings.SwordPointer = !Settings.SwordPointer; Settings.Save(); SetupPointer(); }, delegate { return Settings.SwordPointer; });

            NativeMenu style = Sub(menu, "切换飞剑类型 (5把神剑)");
            foreach (string key in SwordTheme.AllKeys)
            {
                string k = key;
                Item(style, _engine.Themes[k].DisplayName, delegate { ApplyStyle(k); }, delegate { return Settings.Style == k; });
            }

            NativeMenu size = Sub(menu, "飞剑大小");
            AddSize(size, "精巧 (60pt)", 48);
            AddSize(size, "经典 (80pt · Retina 下最清晰)", 64);
            AddSize(size, "威武 (120pt)", 96);
            AddSize(size, "至尊2倍 (160pt)", 128);

            NativeMenu array = Sub(menu, "霸气剑阵 (3秒画3圈触发)");
            Item(array, "开启「3秒内画三圈」自动触发剑阵", delegate
            {
                _engine.CircleDetector.Enabled = !_engine.CircleDetector.Enabled;
                if (!_engine.CircleDetector.Enabled) _engine.CircleDetector.Reset();
            }, delegate { return _engine.CircleDetector.Enabled; });
            Item(array, "立即在屏幕中央释放剑阵", TriggerCenter);
            array.Add(new NativeMenuItemSeparator());
            AddFormation(array, "八卦天罡剑阵 (60剑 · 精雕星盘八卦太极)", ArrayFormation.BaguaTiangang);
            AddFormation(array, "五行圣剑大阵 (50剑 · 五芒阵盘五剑齐聚)", ArrayFormation.FiveElements);
            AddFormation(array, "大庚剑阵 · 凡人72剑 (青竹蜂云剑+辟邪金雷+落花)", ArrayFormation.HeavenCrown);
            menu.Add(new NativeMenuItemSeparator());

            NativeMenu mode = Sub(menu, "剑尾模式");
            AddMode(mode, "灵动御剑 (移动轻尾 + 拖动爆发)", TrailMode.Smart);
            AddMode(mode, "狂飙剑仙 (全程高能炫酷双丝剑尾)", TrailMode.Turbo);
            AddMode(mode, "仅拖动显示 (按住拖动时触发)", TrailMode.DragOnly);

            NativeMenu length = Sub(menu, "剑尾长度");
            AddLength(length, "短 (轻盈干练)", TrailLengthPreset.Short);
            AddLength(length, "中 (平衡推荐)", TrailLengthPreset.Medium);
            AddLength(length, "长 (飘逸拉风)", TrailLengthPreset.Long);
            Item(menu, "点击剑气涟漪", delegate { _engine.ClickRippleEnabled = !_engine.ClickRippleEnabled; }, delegate { return _engine.ClickRippleEnabled; });
            menu.Add(new NativeMenuItemSeparator());

            Item(menu, "登录时自动启动", LoginItem.Toggle, delegate { return LoginItem.IsEnabled; });
            Item(menu, "退出并恢复系统鼠标", delegate { _life.Shutdown(); });
            foreach (Action a in _checks) a();

            _tray = new TrayIcon { ToolTipText = "仙侠飞剑鼠标 · 剑尾 & 画三圈剑阵", Menu = menu };
            UpdateTrayImage();
            _tray.IsVisible = true;
        }

        private void AddSize(NativeMenu m, string text, int size)
        {
            Item(m, text, delegate { Settings.Size = size; Settings.Save(); _engine.RefreshTailOffset(); SetupPointer(); }, delegate { return Settings.Size == size; });
        }

        private void AddFormation(NativeMenu m, string text, ArrayFormation f)
        {
            Item(m, text, delegate { _engine.SelectedFormation = f; }, delegate { return _engine.SelectedFormation == f; });
        }

        private void AddMode(NativeMenu m, string text, TrailMode mode)
        {
            Item(m, text, delegate { _engine.Mode = mode; }, delegate { return _engine.Mode == mode; });
        }

        private void AddLength(NativeMenu m, string text, TrailLengthPreset length)
        {
            Item(m, text, delegate { _engine.LengthPreset = length; }, delegate { return _engine.LengthPreset == length; });
        }

        private void UpdateTrayImage()
        {
            _tray.Icon = new WindowIcon(Path.Combine(Program.BaseDir, "cursors", Settings.Style, "cursor_160.png"));
        }

        private void ApplyStyle(string key)
        {
            Settings.Style = key;
            Settings.Save();
            _engine.SetStyle(key);
            SetupPointer();
            UpdateTrayImage();
        }

        private void ToggleTrail()
        {
            _engine.Enabled = !_engine.Enabled;
            if (_engine.Enabled) return;
            _engine.ClearAll();
            foreach (Overlay o in _overlays) o.ClearNow();
        }

        internal void TriggerCenter()
        {
            MonitorInfoData m = NativeMethods.GetMonitors().Find(delegate(MonitorInfoData x) { return x.IsPrimary; });
            if (m == null) return;
            _engine.TriggerSwordArrayAt(m.Left + m.Width * 0.5, m.Top + m.Height * 0.5, Now);
            WakeRenderLoop(Now);
        }
    }

    /// <summary>A launch agent in the user's Library opens the app at login.</summary>
    internal static class LoginItem
    {
        private const string Label = "io.github.shuaishuaizhu-ai.flying-sword-cursor";
        private static string PlistPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", Label + ".plist"); }
        }

        public static bool IsEnabled { get { return File.Exists(PlistPath); } }

        public static void Toggle()
        {
            if (IsEnabled) { File.Delete(PlistPath); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(PlistPath));
            File.WriteAllText(PlistPath,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
                "<plist version=\"1.0\"><dict>\n" +
                "<key>Label</key><string>" + Label + "</string>\n" +
                "<key>ProgramArguments</key><array><string>" + System.Security.SecurityElement.Escape(Environment.ProcessPath) + "</string></array>\n" +
                "<key>RunAtLoad</key><true/>\n" +
                "</dict></plist>\n");
        }
    }

    public static class Program
    {
        /// <summary>Folder with cursors/ and effects/.</summary>
        public static string BaseDir { get; private set; }

        [STAThread]
        public static int Main(string[] args)
        {
            // In the .app bundle the program is in Contents/MacOS and its data in Contents/Resources.
            BaseDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources"));
            if (args.Length >= 2 && args[0] == "--preview-array")
            {
                FlyingSwordApp.RenderArrayPreview(args[1], BaseDir);
                return 0;
            }
            if (args.Length >= 1 && args[0] == "--self-test") return FlyingSwordApp.RunSelfTest(BaseDir);
            return BuildApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }

        private static AppBuilder BuildApp()
        {
            return AppBuilder.Configure<MacApp>()
                .UseAvaloniaNative()
                .UseSkia()
                .UseHarfBuzz()
                // No Dock icon. The menu bar item is the whole user interface.
                .With(new MacOSPlatformOptions { ShowInDock = false });
        }
    }
}

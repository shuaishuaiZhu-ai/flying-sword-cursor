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
        public static bool RequireCtrl = false;
        public static int Volume;
        public static ArrayFormation Formation = ArrayFormation.HeavenCrown;

        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "FlyingSwordTrail", "settings.txt"); }
        }

        public static void Load()
        {
            try
            {
                string[] v = File.ReadAllLines(FilePath);
                if (v.Length > 0 && SwordTheme.AllKeys.Contains(v[0])) Style = v[0];
                if (v.Length > 1) Size = Math.Clamp(int.Parse(v[1]), 24, 256);
                if (v.Length > 2) SwordPointer = v[2] == "1";
                if (v.Length > 3) RequireCtrl = v[3] == "1";
                ArrayFormation formation;
                if (v.Length > 4 && Enum.TryParse(v[4], out formation) && Enum.IsDefined(formation)) Formation = formation;
                if (v.Length > 5 && int.TryParse(v[5], out int level) && level >= 0 && level <= 100) Volume = level;
            }
            catch { } // missing or damaged: keep the defaults
        }

        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, new string[] { Style, Size.ToString(), SwordPointer ? "1" : "0", RequireCtrl ? "1" : "0", Formation.ToString(), Volume.ToString() });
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
                using (ISkiaSharpApiLease lease = skia.Lease())
                {
                    lease.SkCanvas.DrawPicture(_p);
                    if (lease.GrContext != null) lease.GrContext.PurgeUnusedResources(10000);
                }
            }
        }
    }

    internal class Overlay : PictureWindow
    {
        private readonly MonitorInfoData _monitor;
        private readonly EffectLayers _layers = new EffectLayers();
        private bool _hidden;

        public Overlay(MonitorInfoData m) : base(m.Width, m.Height)
        {
            _monitor = m;
            Show();
            Desktop.MakeOverlay(this, m.Left, m.Top, m.Width, m.Height, false);
        }

        public void RenderFrame(SwordTrailEngine engine, double now)
        {
            if (!engine.IntersectsMonitor(_monitor)) { ClearNow(); return; }
            engine.RenderTo(_layers, _monitor.Left, _monitor.Top, 1.0, 1.0, _monitor.Width, _monitor.Height, now, _monitor.PixelScale);
            SetPicture(_layers.Snapshot());
            if (_hidden)
            {
                Desktop.SetOverlayVisible(this, true);
                _hidden = false;
            }
        }

        public void HideLastFrame()
        {
            // The compositor may still have full-screen frames queued when Esc is pressed.
            Desktop.SetOverlayVisible(this, false);
            _hidden = true;
        }

        public void ClearNow() { _layers.Clear(); SetPicture(null); }
    }

    /// <summary>The animated sword that takes the place of the system pointer.</summary>
    internal class SwordPointer : PictureWindow
    {
        private readonly List<SKPicture> _frames = new List<SKPicture>();
        private readonly double _frameTime = 0.05;
        private readonly double _hotX, _hotY;
        private int _shown = -1;
        private double _x = double.NaN, _y;

        /// <summary>size: edge of the square image in points.</summary>
        public SwordPointer(string aniPath, double size) : base(size, size)
        {
            // RIFF 'ACON': the 'anih' chunk has the frame time in 1/60 s, every 'icon' chunk is a complete .cur file.
            if (File.Exists(aniPath))
            {
                byte[] d = File.ReadAllBytes(aniPath);
                int i = 12;
                while (i + 8 <= d.Length)
                {
                    string id = System.Text.Encoding.ASCII.GetString(d, i, 4);
                    int len = BitConverter.ToInt32(d, i + 4);
                    if (id == "LIST") { i += 12; continue; }
                    if (id == "anih" && i + 8 + 32 <= d.Length)
                    {
                        int jif = BitConverter.ToInt32(d, i + 8 + 28);
                        if (jif > 0) _frameTime = jif / 60.0;
                    }
                    if (id == "icon" && len > 14 && i + 8 + len <= d.Length)
                    {
                        using (SKBitmap bmp = SKBitmap.Decode(d.AsSpan(i + 8, len)))
                        {
                            if (bmp != null && bmp.Width > 0 && bmp.Height > 0)
                            {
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
                        }
                    }
                    i += 8 + len + (len & 1);
                }
            }
            Show();
            Desktop.MakeOverlay(this, 0, 0, size, size, true);
        }

        /// <summary>animate: false keeps the current frame, so a resting mouse costs no drawing.</summary>
        public void Update(double x, double y, double now, bool animate)
        {
            if (_frames.Count > 0)
            {
                int frame = (int)(now / _frameTime) % _frames.Count;
                if (frame != _shown && (animate || _shown < 0)) { _shown = frame; SetPicture(_frames[frame]); }
            }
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
        private System.Threading.Timer _poll;
        private int _pollQueued;
        private int _pollIntervalMs = 15;
        private bool _shuttingDown;
        private bool _renderLoopActive;
        private bool _rafPending;
        private bool _rafStalled;
        private double _x, _y, _lastMove, _lastActivity, _lastFrameTime;
        private uint _leftPresses, _rightPresses;

        private double Now { get { return _clock.Elapsed.TotalSeconds; } }

        public override void OnFrameworkInitializationCompleted()
        {
            Settings.Load();
            _life = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            if (_life != null)
            {
                _life.Exit += delegate
                {
                    _shuttingDown = true;
                    _engine?.Sound.Stop();
                    if (_poll != null) { _poll.Dispose(); _poll = null; }
                    Desktop.HidePointer(false);
                    Desktop.PreventAppNap(false);
                    TrayIcon.SetIcons(this, null);
                    if (_tray != null) _tray.Dispose();
                };
            }

            Desktop.PreventAppNap(true);
            _engine = new SwordTrailEngine(Program.BaseDir);
            _engine.Sound.Volume = Settings.Volume;
            _engine.CircleDetector.RequireCtrl = Settings.RequireCtrl;
            if (Settings.Formation != _engine.SelectedFormation) _engine.SelectedFormation = Settings.Formation;
            _leftPresses = Desktop.Presses(true);
            _rightPresses = Desktop.Presses(false);
            SetupWindows();
            try { SetupMenu(); }
            catch (Exception ex) { Console.Error.WriteLine("SetupMenu failed: " + ex); }

            // Background timer posts coalesced ticks onto the UI thread so polling never dies from
            // DispatcherTimer re-arm quirks or NSRunLoop throttling on LSUIElement background apps.
            _poll = new System.Threading.Timer(delegate
            {
                if (_shuttingDown) return;
                NativeMethods.SampleEscape(System.Threading.Volatile.Read(ref _engine.ArrayEffect.IsActive));
                if (System.Threading.Interlocked.CompareExchange(ref _pollQueued, 1, 0) != 0) return;
                Dispatcher.UIThread.Post(delegate
                {
                    System.Threading.Interlocked.Exchange(ref _pollQueued, 0);
                    if (!_shuttingDown) OnPoll();
                }, DispatcherPriority.Normal);
            }, null, _pollIntervalMs, _pollIntervalMs);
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
            _rafPending = false;
            _rafStalled = false;
            if (_overlays.Count > 0) _overlays[0].Screens.Changed += OnScreensChanged;
            SetupPointer();
            if (_engine != null && _engine.HasActiveContent) WakeRenderLoop(Now);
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
            try
            {
                Desktop.KeepPointerHidden();

                if (_renderLoopActive)
                {
                    // Faster key polling must not drive extra full-screen frames.
                    double fallback = !_rafStalled ? 0.045 : (_engine.ArrayEffect.IsActive ? 0.015 : 0);
                    if (NativeMethods.EscapePending || now - _lastFrameTime >= fallback)
                    {
                        _rafStalled = true;
                        StepAndRender(now, !_rafPending);
                    }
                }
                else if (ReadMouse(now) || _engine.HasActiveContent)
                {
                    WakeRenderLoop(now);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("OnPoll error: " + ex);
            }

            int targetMs = (IsResting(now) && !_renderLoopActive && !_engine.HasActiveContent) ? 50 : 15;
            if (_engine.ArrayEffect.IsActive) targetMs = 5;
            if (_poll != null && _pollIntervalMs != targetMs)
            {
                _pollIntervalMs = targetMs;
                try { _poll.Change(targetMs, targetMs); } catch { }
            }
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
            _rafStalled = false;
            StepAndRender(now, true);
        }

        private void RequestFrame(Overlay host)
        {
            if (_rafPending) return;
            _rafPending = true;
            host.RequestAnimationFrame(delegate
            {
                _rafPending = false;
                _rafStalled = false;
                if (!_renderLoopActive || !_overlays.Contains(host)) return;
                StepAndRender(Now, true);
            });
        }

        private void StepAndRender(double now, bool scheduleRaf)
        {
            _lastFrameTime = now;
            try
            {
                ReadMouse(now);
                bool playing = _engine.ArrayEffect.IsActive;
                _engine.StepPhysics(now);
                if (playing && !_engine.ArrayEffect.IsActive && !_engine.HasActiveContent)
                    foreach (Overlay o in _overlays) o.HideLastFrame();
                foreach (Overlay o in _overlays) o.RenderFrame(_engine, now);
                if (_engine.HasActiveContent || now - _lastActivity < 0.30)
                {
                    if (scheduleRaf && _overlays.Count > 0) RequestFrame(_overlays[0]);
                }
                else
                {
                    _renderLoopActive = false;
                    _rafStalled = false;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("RenderFrame error: " + ex);
                _renderLoopActive = false;
                _rafStalled = false;
            }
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
            Item(menu, "飞剑指针（代替系统鼠标箭头）", delegate { Settings.SwordPointer = !Settings.SwordPointer; Settings.Save(); _engine.RefreshTailOffset(); SetupPointer(); }, delegate { return Settings.SwordPointer; });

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
            Item(array, "仅按住 Ctrl 键画圈时触发 (防误触)", delegate
            {
                Settings.RequireCtrl = !Settings.RequireCtrl;
                Settings.Save();
                _engine.CircleDetector.RequireCtrl = Settings.RequireCtrl;
                _engine.CircleDetector.Reset();
            }, delegate { return _engine.CircleDetector.RequireCtrl; });
            Item(array, "立即在屏幕中央释放剑阵（Esc 收阵）", TriggerCenter);
            array.Add(new NativeMenuItemSeparator());
            AddFormation(array, "八卦天罡剑阵 (60剑 · 精雕星盘八卦太极)", ArrayFormation.BaguaTiangang);
            AddFormation(array, "五行圣剑大阵 (50剑 · 五芒阵盘五剑齐聚)", ArrayFormation.FiveElements);
            AddFormation(array, "大庚剑阵 · 凡人72剑 (青竹蜂云剑+辟邪金雷+落花)", ArrayFormation.HeavenCrown);
            NativeMenu sound = Sub(array, "一剑开天 · 音量");
            foreach (int level in new[] { 0, 25, 50, 75, 100 })
                Item(sound, level == 0 ? "静音" : level + "%", delegate
                {
                    _engine.Sound.Volume = Settings.Volume = level;
                    Settings.Save();
                }, delegate { return Settings.Volume == level; });
            AddFormation(array, "万剑归宗 · 长版 " + SwordArrayEffect.MyriadDuration + " 秒（大庚剑阵 · 一剑开天）", ArrayFormation.MyriadSwords);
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

            _tray = new TrayIcon { ToolTipText = "仙侠飞剑鼠标 · 剑尾 & 画三圈剑阵", Menu = menu, IsVisible = true };
            UpdateTrayImage();
            TrayIcon.SetIcons(this, new TrayIcons { _tray });
        }

        private void AddSize(NativeMenu m, string text, int size)
        {
            Item(m, text, delegate { Settings.Size = size; Settings.Save(); _engine.RefreshTailOffset(); SetupPointer(); }, delegate { return Settings.Size == size; });
        }

        private void AddFormation(NativeMenu m, string text, ArrayFormation f)
        {
            Item(m, text, delegate
            {
                _engine.SelectedFormation = Settings.Formation = f;
                Settings.Save();
            }, delegate { return _engine.SelectedFormation == f; });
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
            if (_tray == null) return;
            string path = Path.Combine(Program.BaseDir, "cursors", Settings.Style, "cursor_160.png");
            if (!File.Exists(path)) return;
            try
            {
                using (SKBitmap src = SKBitmap.Decode(path))
                {
                    if (src != null)
                    {
                        // 36x36 = 18pt @2x Retina, sized cleanly for the 22pt macOS menu bar.
                        SKImageInfo info = new SKImageInfo(36, 36, SKColorType.Bgra8888, SKAlphaType.Premul);
                        using (SKBitmap dst = new SKBitmap(info))
                        {
                            src.ScalePixels(dst, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                            using (SKImage img = SKImage.FromBitmap(dst))
                            using (SKData data = img.Encode(SKEncodedImageFormat.Png, 100))
                            using (MemoryStream ms = new MemoryStream(data.ToArray()))
                            {
                                _tray.Icon = new WindowIcon(ms);
                                return;
                            }
                        }
                    }
                }
            }
            catch { }
            _tray.Icon = new WindowIcon(path);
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
            // Only delete the file. "launchctl unload" would kill this process if the agent started it.
            if (IsEnabled) { File.Delete(PlistPath); return; }
            string exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(PlistPath));
            File.WriteAllText(PlistPath,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
                "<plist version=\"1.0\"><dict>\n" +
                "<key>Label</key><string>" + Label + "</string>\n" +
                "<key>ProgramArguments</key><array><string>" + System.Security.SecurityElement.Escape(exe) + "</string></array>\n" +
                "<key>RunAtLoad</key><true/>\n" +
                "</dict></plist>\n");
        }
    }

    public static class Program
    {
        /// <summary>Folder with cursors/ and effects/.</summary>
        public static string BaseDir { get; private set; }

        private static string ResolveBaseDir()
        {
            // In the .app bundle the program is in Contents/MacOS and its data in Contents/Resources.
            string res = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources"));
            if (Directory.Exists(Path.Combine(res, "cursors"))) return res;
            // Fallback for local development (`dotnet run` from mac/ or repo root).
            foreach (string start in new string[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
            {
                DirectoryInfo dir = new DirectoryInfo(start);
                for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "cursors")) && Directory.Exists(Path.Combine(dir.FullName, "effects")))
                        return dir.FullName;
                }
            }
            return res;
        }

        [STAThread]
        public static int Main(string[] args)
        {
            BaseDir = ResolveBaseDir();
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
                // A single formation frame can use over 100 MiB of textures.
                .With(new SkiaOptions { MaxGpuResourceSizeBytes = 512L * 1024 * 1024 })
                .UseHarfBuzz()
                // No Dock icon. The menu bar item is the whole user interface.
                // No default application menu: with its Services submenu, an Esc press to the active app
                // makes AppKit query Shortcuts synchronously, which can block the UI thread for seconds.
                .With(new MacOSPlatformOptions { ShowInDock = false, DisableDefaultApplicationMenuItems = true });
        }
    }
}

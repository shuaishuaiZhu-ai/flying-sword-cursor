// Drives the real FlyingSwordApp on a real Windows desktop and measures the system pointer.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Visual = System.Windows.Media.Visual;
using Microsoft.Win32;
using FlyingSwordTrail;
using Forms = System.Windows.Forms;

public static class WinTest
{
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct CURSORINFO { public int cb, flags; public IntPtr h; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)] struct ICONINFO { public bool icon; public int hx, hy; public IntPtr mask, color; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int type, w, h, stride; public short planes, bpp; public IntPtr bits; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO ci);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr h, out ICONINFO ii);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr inst, int id);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(int f, int x, int y, int d, IntPtr e);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint a, int p, IntPtr v, uint w);

    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static int _failed, _shots;
    static bool _trailOnly, _diag;
    [StructLayout(LayoutKind.Sequential)] struct POINT2 { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT2 p);
    static string _out, before, arrowBefore;
    static FlyingSwordApp _app;

    static void Check(string name, bool ok, string detail)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + ": " + detail);
        if (!ok) _failed++;
    }

    static T Field<T>(string name) { return (T)typeof(FlyingSwordApp).GetField(name, Any).GetValue(_app); }
    static void Click(string item) { Field<Forms.ToolStripMenuItem>(item).PerformClick(); }

    static object Reg(string sub, string name)
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(sub)) return k == null ? null : k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
    }

    static string Width(IntPtr cursor)
    {
        ICONINFO ii; BITMAP b;
        if (!GetIconInfo(cursor, out ii)) return "none";
        GetObject(ii.mask, Marshal.SizeOf(typeof(BITMAP)), out b);
        DeleteObject(ii.mask); if (ii.color != IntPtr.Zero) DeleteObject(ii.color);
        return b.w.ToString();
    }

    // GetIconInfo always reports 32 here. Only the desktop duplication shape has the size on screen.
    static string Shape(string name)
    {
        System.Diagnostics.ProcessStartInfo i = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shape.exe"), "\"" + Path.Combine(_out ?? ".", name + ".ptr") + "\"");
        i.UseShellExecute = false; i.RedirectStandardOutput = true; i.CreateNoWindow = true;
        using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(i)) return p.StandardOutput.ReadToEnd();
    }

    static async Task<string> Frame(string name)
    {
        System.Diagnostics.Process p = new System.Diagnostics.Process();
        p.StartInfo = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shape.exe"), "\"" + Path.Combine(_out, name + ".ptr") + "\" frame");
        p.StartInfo.UseShellExecute = false; p.StartInfo.RedirectStandardOutput = true;
        p.Start();
        return await p.StandardOutput.ReadToEndAsync();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadImage(IntPtr i, string n, uint t, int w, int h, uint f);

    // Shows every candidate file as the real system pointer. A file that Windows refuses leaves the white arrow.
    static void Try(string dir, string output)
    {
        _out = output; Directory.CreateDirectory(output);
        MethodInfo reload = typeof(FlyingSwordApp).GetMethod("ReloadCursors", Any);
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
        {
            object original = key.GetValue("Arrow", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            foreach (string f in Directory.GetFiles(dir)) foreach (int size in new int[] { 96, 128, 160, 192, 256 })
            {
                key.SetValue("CursorBaseSize", size, RegistryValueKind.DWord);
                key.SetValue("Arrow", original, RegistryValueKind.ExpandString); reload.Invoke(null, null); System.Threading.Thread.Sleep(150);
                key.SetValue("Arrow", f); reload.Invoke(null, null); System.Threading.Thread.Sleep(350);
                IntPtr h = LoadImage(IntPtr.Zero, f, 2, size, size, 0x10); int err = Marshal.GetLastWin32Error();
                Console.WriteLine("TRY " + Path.GetFileName(f) + " " + size + " LoadImage " + (h != IntPtr.Zero ? "ok" : "error " + err) + " shown " + (size > 96 ? Frame(Path.GetFileNameWithoutExtension(f) + "-" + size).Result : Shape(Path.GetFileNameWithoutExtension(f) + "-" + size)));
            }
            key.SetValue("Arrow", original, RegistryValueKind.ExpandString); key.SetValue("CursorBaseSize", 32); reload.Invoke(null, null);
        }
    }

    [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr h);
    static string Unused()
    {
        CURSORINFO ci = new CURSORINFO(); ci.cb = Marshal.SizeOf(typeof(CURSORINFO));
        GetCursorInfo(ref ci);
        return Width(ci.h);
    }

    static async Task Nudge()
    {
        for (int i = 0; i < 6; i++) { mouse_event(1, i % 2 == 0 ? 3 : -3, 0, 0, IntPtr.Zero); await Task.Delay(40); }
        await Task.Delay(500);
    }

    static string Snapshot()
    {
        List<string> lines = new List<string>();
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
        {
            foreach (string n in k.GetValueNames()) lines.Add(n + "|" + k.GetValueKind(n) + "|" + k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames));
        }
        lines.Sort(StringComparer.Ordinal);
        return string.Join("\n", lines.ToArray());
    }

    static Bitmap Shot(string name)
    {
        Rectangle r = Forms.Screen.PrimaryScreen.Bounds;
        Bitmap bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(0, 0, 0, 0, r.Size);
        bmp.Save(Path.Combine(_out, name + ".png"), ImageFormat.Png);
        return bmp;
    }

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder b, int n);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out int value, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettings(IntPtr mode, uint flags);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    static int changes, triggerAt;
    static string State()
    {
        string t = "hook " + Field<IntPtr>("_mouseHook") + ", samples " + ((System.Collections.ICollection)typeof(SwordTrailEngine).GetField("_samples", Any).GetValue(Field<SwordTrailEngine>("_engine"))).Count + ", loop " + Field<bool>("_renderLoopActive") + ", last frame " + typeof(FlyingSwordApp).GetField("_lastFrameTime", Any).GetValue(_app) + ", tier " + (System.Windows.Media.RenderCapability.Tier >> 16);
        foreach (System.Windows.Window w in _app.Windows)
        {
            IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            int cloaked;
            DwmGetWindowAttribute(h, 14, out cloaked, 4);
            t += ", hwnd " + h + " iconic " + IsIconic(h) + " cloaked " + cloaked + ", window " + w.Left + " " + w.Top + " " + w.ActualWidth + "x" + w.ActualHeight + " visible " + IsWindowVisible(h) + " topmost " + ((GetWindowLong(h, -20) & 8) != 0) + " above it:";
            int c = 0; for (IntPtr u = GetWindow(h, 3); u != IntPtr.Zero && c < 40; u = GetWindow(u, 3), c++) if (IsWindowVisible(u)) { System.Text.StringBuilder b = new System.Text.StringBuilder(99); GetClassName(u, b, 99); t += " " + b; }
        }
        return t;
    }

    // Moves right and compares the screen with an earlier shot. The bright end of the trail must be next to the pointer.
    static async Task Trail(string name)
    {
        await Task.Delay(1200);
        Rectangle s = Forms.Screen.PrimaryScreen.Bounds;
        var engine = Field<SwordTrailEngine>("_engine");
        FieldInfo frame = typeof(FlyingSwordApp).GetField("_lastFrameTime", Any);
        var samples = (System.Collections.ICollection)typeof(SwordTrailEngine).GetField("_samples", Any).GetValue(engine);
        var prior = State(); int priorChanges = changes; int result = -1;
        Bitmap before = Shot(name + "_before");
        int frames = 0, errors = 0, peak = 0, active = 0, misses = 0;
        object last = frame.GetValue(_app);
        long first = -1, prev = 0, gap = 0;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        int x = 0, y = s.Height / 3;
        for (int i = 0; i <= 40; i++)
        {
            x = s.Width / 5 + i * s.Width / 100;
            if (!SetCursorPos(x, y)) errors++;
            mouse_event(1, 0, 0, 0, IntPtr.Zero);
            if (i == triggerAt)
            {
                if (name.StartsWith("reset")) result = ChangeDisplaySettings(IntPtr.Zero, 0x40000000);
                if (name.StartsWith("repeat")) result = SystemParametersInfo(0x9F, 1, IntPtr.Zero, 1) ? 0 : 1;
                if (name.StartsWith("lower")) result = SystemParametersInfo(0x9F, 0, IntPtr.Zero, 1) ? 0 : 1;
                if (name.StartsWith("raise")) result = SystemParametersInfo(0x9F, 1, IntPtr.Zero, 1) ? 0 : 1;
                if (name.StartsWith("notify")) result = PostMessage(new IntPtr(65535), 0x7e, new IntPtr(32), new IntPtr(s.Height << 16 | s.Width)) ? 0 : 1;
            }
            await Task.Delay(8);
            POINT2 observed; if (!GetCursorPos(out observed) || observed.X != x || observed.Y != y) misses++;
            object current = frame.GetValue(_app);
            if (!current.Equals(last)) { last = current; frames++; if (first < 0) first = timer.ElapsedMilliseconds; }
            if (engine.HasActiveContent) active++;
            gap = Math.Max(gap, timer.ElapsedMilliseconds - prev);
            prev = timer.ElapsedMilliseconds;
            peak = Math.Max(samples.Count, peak);
        }
        POINT2 point; GetCursorPos(out point);
        string state = State();
        Bitmap after = Shot(name);
        if (triggerAt != 0) { await Task.Delay(50); using (Shot(name + "_next")) { } }
        Console.WriteLine("TRACE " + name + " result " + result + " events " + (changes - priorChanges) + " pointer " + point.X + "," + point.Y + " errors " + errors + " misses " + misses +
            " frames " + frames + " peak " + peak + " active " + active + " first " + first +
            " elapsed " + prev + " gap " + gap + " mode " + engine.Mode + " prior " + prior + " final " + state);
        int maxX = -1, minX = int.MaxValue, n = 0;
        for (int py = 0; py < s.Height - 60; py += 2) for (int px = 0; px < s.Width; px += 2)
        {
            System.Drawing.Color a = before.GetPixel(px, py), b = after.GetPixel(px, py);
            if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 90) continue;
            n++; if (px > maxX) maxX = px; if (px < minX) minX = px;
        }
        if (n <= 100 && triggerAt == 0)
        {
            for (int j = 0; j < 3; j++) { await Task.Delay(45); Shot(name + "_late" + j); Console.WriteLine("LATE " + timer.ElapsedMilliseconds + " " + State()); }
            Console.WriteLine("INFO nothing drawn: " + state + " | now " + State());
            for (int k = 0; k < 3; k++)
            {
                for (int i = 0; i <= 40; i++) { SetCursorPos(s.Width / 5 + i * s.Width / 100, y); mouse_event(1, 0, 0, 0, IntPtr.Zero); await Task.Delay(8); }
                string st = State(); Shot(name + "_again" + k); Console.WriteLine("INFO again " + k + ": " + st); await Task.Delay(1000);
            }
        }
        double offset = (double)typeof(SwordTrailEngine).GetField("_tailOffsetX", Any).GetValue(Field<SwordTrailEngine>("_engine"));
        Check(name, n > 100 && Math.Abs(maxX - (x + offset)) < 110, "pointer x=" + x + " expected trail head " + (int)(x + offset) + ", drawn " + minX + ".." + maxX + ", changed samples " + n);
    }

    static async Task Run()
    {
        const string cursors = @"Control Panel\Cursors";
        await Task.Delay(3500);
        SetCursorPos(300, 300);
        await Nudge();
        Check("sword applied at launch", ("" + Reg(cursors, "Arrow")).EndsWith(@"FlyingSwordTrail\cursors\qingming\normal.ani"), "" + Reg(cursors, "Arrow"));
        List<MonitorInfoData> mons = (List<MonitorInfoData>)typeof(Program).Assembly.GetType("FlyingSwordTrail.NativeMethods").GetMethod("GetMonitors", Any).Invoke(null, null);
        Visual v = (Visual)Field<List<TrailOverlayWindow>>("_overlays")[0];
        double m11 = System.Windows.PresentationSource.FromVisual(v).CompositionTarget.TransformToDevice.M11;
        Check("window DPI", Math.Abs(mons[0].DpiX / 96.0 - m11) < 0.001, "GetMonitors " + mons[0].DpiX + ", WPF transform " + m11 + ", pointer DPI " + mons[0].PointerDpi);
        if (Environment.GetEnvironmentVariable("CHECK_REFRESH") == "1" && _trailOnly)
        {
            SystemEvents.DisplaySettingsChanged += delegate { System.Threading.Interlocked.Increment(ref changes); };
            using (Forms.Form desktop = new Forms.Form())
            {
                desktop.FormBorderStyle = Forms.FormBorderStyle.None;
                desktop.StartPosition = Forms.FormStartPosition.Manual;
                desktop.Bounds = new Rectangle(0, 0, 2400, 1800);
                desktop.BackColor = Color.FromArgb(30, 30, 30);
                desktop.Show();
                await Trail("control");
                foreach (int t in new int[] {40,39,38})
                {
                    triggerAt = t;
                    foreach (string which in new string[]{"reset", "repeat", "notify", "lower", "raise"})
                        await Trail(which + t);
                }
            }
            typeof(FlyingSwordApp).GetMethod("RestoreCursors", Any).Invoke(_app, null); _app.Shutdown(); return;
        }
        if (_diag)
        {
            for (int k = 0; k < 4; k++)
            {
                await Task.Delay(1200);
                Rectangle s = Forms.Screen.PrimaryScreen.Bounds;
                FieldInfo ft = typeof(FlyingSwordApp).GetField("_lastFrameTime", Any);
                Bitmap b0 = Shot("d" + k + "_before");
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                object last = ft.GetValue(_app); int frames = 0; long first = -1; int x = 0, y = s.Height / 3; long maxGap = 0, prev = 0;
                for (int i = 0; i <= 40; i++)
                {
                    x = s.Width / 5 + i * s.Width / 100; SetCursorPos(x, y); mouse_event(1, 0, 0, 0, IntPtr.Zero);
                    await Task.Delay(8);
                    object f = ft.GetValue(_app); if (!f.Equals(last)) { frames++; last = f; if (first < 0) first = sw.ElapsedMilliseconds; }
                    maxGap = Math.Max(maxGap, sw.ElapsedMilliseconds - prev); prev = sw.ElapsedMilliseconds;
                }
                long moved = sw.ElapsedMilliseconds;
                System.Collections.ICollection smp = (System.Collections.ICollection)typeof(SwordTrailEngine).GetField("_samples", Any).GetValue(Field<SwordTrailEngine>("_engine"));
                int samples = smp.Count; bool loop = Field<bool>("_renderLoopActive");
                POINT2 pt; GetCursorPos(out pt);
                Bitmap b1 = Shot("d" + k); int n = 0;
                long shot = sw.ElapsedMilliseconds;
                for (int py = 0; py < s.Height - 60; py += 2) for (int px = 0; px < s.Width; px += 2)
                { System.Drawing.Color c = b0.GetPixel(px, py), d = b1.GetPixel(px, py); if (Math.Abs(c.R - d.R) + Math.Abs(c.G - d.G) + Math.Abs(c.B - d.B) >= 90) n++; }
                Console.WriteLine("DIAG sweep " + k + " changed " + n + ", samples " + samples + ", loop " + loop + ", frames " + frames + ", first frame ms " + first + ", moved ms " + moved + ", shot ms " + shot + ", max gap ms " + maxGap + ", pointer " + pt.X + "," + pt.Y + " want " + x + "," + y + ", tier " + (System.Windows.Media.RenderCapability.Tier >> 16));
            }
            typeof(FlyingSwordApp).GetMethod("RestoreCursors", Any).Invoke(_app, null); _app.Shutdown(); return;
        }
        if (_trailOnly) { Console.WriteLine("INFO label at this scale: " + Field<Forms.ToolStripMenuItem>("_miSize128").Text); await Trail("scaled_trail"); typeof(FlyingSwordApp).GetMethod("RestoreCursors", Any).Invoke(_app, null); _app.Shutdown(); return; }
        double scale = mons[0].PointerDpi / 96.0;
        string label = Field<Forms.ToolStripMenuItem>("_miSize128").Text;
        Check("menu label", label.Contains("约" + (int)Math.Round(128 * scale) + "px"), label);

        // The old way, as a control: registry and SPI_SETCURSORS only.
        Click("_miSize48");
        await Nudge();
        string w0 = Shape("old48");
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(cursors, true)) k.SetValue("CursorBaseSize", 96, RegistryValueKind.DWord);
        SystemParametersInfo(0x57, 0, IntPtr.Zero, 2);
        await Nudge();
        Console.WriteLine("INFO v1.0.0 way, 48 -> 96: arrow " + w0 + " -> " + Shape("old96"));

        foreach (int size in new int[] { 48, 64, 96, 48 })
        {
            Click("_miSize" + size);
            await Nudge();
            string arrow = Shape("pointer" + _shots++);
            Check("menu size " + size, arrow == ((int)(size * scale)).ToString(), "arrow " + arrow + ", registry " + Reg(cursors, "CursorBaseSize") + ", level " + Reg(@"Software\Microsoft\Accessibility", "CursorSize"));
        }
        Click("_miSize128");
        await Task.Delay(1500);
        Check("menu size 128", (int)Reg(cursors, "CursorBaseSize") == 128, "registry only, the hardware pointer: " + Shape("menu128"));
        _app.Dispatcher.Invoke(new Action(delegate { Field<SwordTrailEngine>("_engine").Enabled = false; Field<SwordTrailEngine>("_engine").CircleDetector.Enabled = false; }));
        await Task.Delay(1500);
        string frame = await Frame("frame128");
        // The sword fills about 0.8 of its image or more, and never more than the whole image.
        int fw; int.TryParse(frame.Split('x')[0], out fw);
        Check("menu size 128 in the desktop image", fw > 96 * scale && fw <= 128 * scale, frame);
        // 256 is what 128 becomes at 200% scale. Compared with the source images afterwards.
        MethodInfo reload = typeof(FlyingSwordApp).GetMethod("ReloadCursors", Any);
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(cursors, true))
        {
            MethodInfo setSize = typeof(FlyingSwordApp).GetMethod("ApplySwordSize", Any);
            foreach (int big in new int[] { 192, 256 })
            {
                setSize.Invoke(_app, new object[] { big }); await Task.Delay(800);
                Check("large files at " + big, ("" + key.GetValue("Arrow")).EndsWith(@"\large\cursors\qingming\normal.ani") && ("" + key.GetValue("Wait")).Contains(@"\large\"), await Frame("new" + big) + " " + key.GetValue("Arrow"));
            }
            object arrowPath = key.GetValue("Arrow");
            key.SetValue("Arrow", Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "old_normal.ani")); reload.Invoke(null, null); await Task.Delay(800);
            Console.WriteLine("INFO v1.0.1 file at 256: " + await Frame("old256"));
            key.SetValue("Arrow", arrowPath);
            setSize.Invoke(_app, new object[] { 128 }); await Task.Delay(500);
            Check("back to the small files at 128", ("" + key.GetValue("Arrow")).EndsWith(@"FlyingSwordTrail\cursors\qingming\normal.ani"), "" + key.GetValue("Arrow"));
            // Display scale raised while the program runs. 150 at 125% is 187 px, so the files must switch without the menu.
            setSize.Invoke(_app, new object[] { 150 }); await Task.Delay(300);
            string smallArrow = "" + key.GetValue("Arrow");
            bool set = SystemParametersInfo(0x9F, 1, IntPtr.Zero, 1); await Task.Delay(3500);
            double now = (double)typeof(SwordTrailEngine).GetMethod("PointerScale", Any).Invoke(null, null);
            Check("scale raised while running", smallArrow.EndsWith(@"FlyingSwordTrail\cursors\qingming\normal.ani") && now > 1.2 && ("" + key.GetValue("Arrow")).Contains(@"\large\"), "scale " + now + ", " + smallArrow + " -> " + key.GetValue("Arrow"));
            Field<SwordTrailEngine>("_engine").Enabled = true;
            Shot("raised"); SetCursorPos(100, 100);
            await Trail("trail_raised");
            SystemParametersInfo(0x9F, 0, IntPtr.Zero, 1); await Task.Delay(3500);
            Check("scale lowered while running", ("" + key.GetValue("Arrow")).EndsWith(@"FlyingSwordTrail\cursors\qingming\normal.ani"), "" + key.GetValue("Arrow"));
            setSize.Invoke(_app, new object[] { 48 });
        }
        Field<SwordTrailEngine>("_engine").Enabled = true; Field<SwordTrailEngine>("_engine").CircleDetector.Enabled = true;
        Click("_miSize48");
        await Nudge();
        typeof(FlyingSwordApp).GetMethod("ApplySwordStyle", Any).Invoke(_app, new object[] { "chixiao" });
        await Nudge();
        string kept = Shape("kept"); Check("size kept after changing sword", kept == ((int)(48 * scale)).ToString(), kept);

        await Trail("trail");
        Click("_miSize128");
        await Trail("trail128");

        SetCursorPos(Forms.Screen.PrimaryScreen.Bounds.Width / 2 + 120, Forms.Screen.PrimaryScreen.Bounds.Height / 2);
        await Task.Delay(700);
        for (int i = 0; i < 130; i++)
        {
            double a = i / 32.0 * 2 * Math.PI;
            SetCursorPos((int)(Forms.Screen.PrimaryScreen.Bounds.Width / 2 + Math.Cos(a) * 120), (int)(Forms.Screen.PrimaryScreen.Bounds.Height / 2 + Math.Sin(a) * 115));
            mouse_event(1, 0, 0, 0, IntPtr.Zero);
            await Task.Delay(12);
            if (Field<SwordTrailEngine>("_engine").ArrayEffect.IsActive) break;
        }
        Check("three circles open the array", Field<SwordTrailEngine>("_engine").ArrayEffect.IsActive, "active=" + Field<SwordTrailEngine>("_engine").ArrayEffect.IsActive);
        await Task.Delay(1800); Shot("array1"); await Task.Delay(2300); Shot("array2"); await Task.Delay(5000); Shot("array_end");
        Check("array ends", !Field<SwordTrailEngine>("_engine").ArrayEffect.IsActive, "");

        var engine = Field<SwordTrailEngine>("_engine");
        foreach (ArrayFormation formation in Enum.GetValues(typeof(ArrayFormation)))
        {
            engine.SelectedFormation = formation;
            typeof(FlyingSwordApp).GetMethod("TriggerSwordArrayCenter", Any).Invoke(_app, null);
            await Task.Delay(1200);
            Check("visible before Esc " + formation, engine.ArrayEffect.IsActive && engine.HasActiveContent, "");
            using (Shot("esc_active_" + formation)) {}
            keybd_event(27, 1, 0, UIntPtr.Zero);
            try { await Task.Delay(70); } finally { keybd_event(27, 1, 2, UIntPtr.Zero); }
            await Task.Delay(200);
            Check("Esc clears " + formation, !engine.ArrayEffect.IsActive && !engine.HasActiveContent, "");
            using (Shot("esc_cleared_" + formation)) {}
        }
        // The long formation, played to its natural end.
        engine.SelectedFormation = ArrayFormation.MyriadSwords;
        FieldInfo stamp = typeof(FlyingSwordApp).GetField("_lastFrameTime", Any);
        Bitmap calm = Shot("long_before");
        typeof(FlyingSwordApp).GetMethod("TriggerSwordArrayCenter", Any).Invoke(_app, null);
        var watch = System.Diagnostics.Stopwatch.StartNew(); object seen = null; int drawn = 0; int next = 0;
        double[] times = { 4.2, 8.6, 14.4, 18.3, 19.0 };
        while (watch.Elapsed.TotalSeconds < 20.0)
        {
            await Task.Delay(5);
            object f = stamp.GetValue(_app); if (!f.Equals(seen)) { seen = f; drawn++; }
            if (next < times.Length && watch.Elapsed.TotalSeconds >= times[next])
            {
                int n = 0; Bitmap b = Shot("long_" + next);
                for (int py = 0; py < b.Height - 60; py += 4) for (int px = 0; px < b.Width; px += 4)
                { System.Drawing.Color c = calm.GetPixel(px, py), d = b.GetPixel(px, py); if (Math.Abs(c.R - d.R) + Math.Abs(c.G - d.G) + Math.Abs(c.B - d.B) >= 60) n++; }
                double share = n / (Math.Ceiling((b.Height - 60) / 4.0) * Math.Ceiling(b.Width / 4.0));
                Check("long formation visible at " + times[next] + " s", engine.ArrayEffect.IsActive && share > 0.5, "changed share " + share.ToString("F2")); next++;
            }
        }
        Console.WriteLine("INFO long formation frames " + drawn + " in 20 s, render tier " + (System.Windows.Media.RenderCapability.Tier >> 16));
        Check("long formation still active at 20 s", engine.ArrayEffect.IsActive, "");
        Check("all long formation snapshots captured", next == times.Length, next.ToString());
        Check("long formation duration", engine.ArrayEffect.Duration == 46.0, engine.ArrayEffect.Duration.ToString());
        foreach (double t in new double[] { 21.1, 22.95, 25.2, 26.2, 29.8, 32.0, 33.1, 34.8, 35.5, 37.7, 37.8, 38.6, 40.0, 41.0, 42.8, 45.0 })
        {
            await Task.Delay(Math.Max(0, (int)(t * 1000 - watch.Elapsed.TotalMilliseconds)));
            using (Bitmap shot = Shot("finale_" + (int)(t * 100)))
            {
                int changed = 0;
                for (int y = 0; y < shot.Height - 60; y += 4) for (int x = 0; x < shot.Width; x += 4)
                {
                    Color a = calm.GetPixel(x, y), b = shot.GetPixel(x, y);
                    if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) >= 60) changed++;
                }
                // At 45 s only the returning sword and its trail remain.
                double total = Math.Ceiling((shot.Height - 60) / 4.0) * Math.Ceiling(shot.Width / 4.0);
                Check("finale visible at " + t + " s", engine.ArrayEffect.IsActive && changed > (t < 44.5 ? total / 2 : 1000.0 / 16), changed.ToString());
            }
        }
        await Task.Delay(3000);
        Check("long formation ends", !engine.ArrayEffect.IsActive && !engine.HasActiveContent, ""); using (Shot("long_after")) {}
        await Trail("trail_after_esc");
        const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        bool hadKey; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(run)) hadKey = k != null;
        Forms.ToolStripMenuItem startup = Field<Forms.ToolStripMenuItem>("_miStartup");
        bool off0 = !startup.Checked && Reg(run, "FlyingSwordTrail") == null;
        Click("_miStartup"); string on = "" + Reg(run, "FlyingSwordTrail"); bool on1 = startup.Checked;
        Click("_miStartup"); bool off2 = !startup.Checked && Reg(run, "FlyingSwordTrail") == null;
        Check("startup menu on and off", off0 && on1 && on.EndsWith("\" --startup") && off2, "Run key existed before: " + hadKey + ", " + on);

        Click("_miModeTurbo"); Click("_miClickRipple");
        Check("settings saved", (int)Reg(@"Software\FlyingSwordTrail", "TrailMode") == 1 && (int)Reg(@"Software\FlyingSwordTrail", "ClickRipple") == 0, "");
        bool ok = (bool)typeof(FlyingSwordApp).GetMethod("RestoreCursors", Any).Invoke(_app, null);
        string after = Snapshot();
        Check("restore: registry identical", ok && after == before, after == before ? "" : "before\n" + before + "\nafter\n" + after);
        await Task.Delay(800);
        string back = Shape("restored"); Check("restore: pointer size", back == arrowBefore, arrowBefore + " -> " + back);
        _app.Shutdown();
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args[0] == "measure") { Console.WriteLine(Shape("pointer" + _shots++)); return 0; }
        if (args[0] == "loadall")
        {
            int n = 0, bad = 0;
            foreach (string f in Directory.GetFiles(args[1], "*.*", SearchOption.AllDirectories))
            {
                if (!f.EndsWith(".ani") && !f.EndsWith(".cur")) continue;
                n++;
                foreach (int size in new int[] { 32, 48, 64, 96, 128, 160, 192, 224, 256 })
                {
                    IntPtr h = LoadImage(IntPtr.Zero, f, 2, size, size, 0x10);
                    if (h == IntPtr.Zero) { bad++; Console.WriteLine("  refused " + f + " at " + size); } else DestroyCursor(h);
                }
            }
            Check("all pointer files load", n == 95 && bad == 0, n + " files, " + bad + " refused");
            return _failed;
        }
        if (args[0] == "try") { Try(args[1], args[2]); return 0; }
        if (args[0] == "scale") { Console.WriteLine("set display scale step " + args[1] + ": " + SystemParametersInfo(0x9F, int.Parse(args[1]), IntPtr.Zero, 1)); return 0; }
        _out = args[0]; _trailOnly = args.Length > 1; _diag = args.Length > 1 && args[1] == "diag";
        Directory.CreateDirectory(_out);
        SetCursorPos(300, 300); System.Threading.Thread.Sleep(300);
        before = Snapshot();
        Console.WriteLine("OS " + Environment.OSVersion.Version + ", interactive " + Environment.UserInteractive + ", screen " + Forms.Screen.PrimaryScreen.Bounds + "");
        arrowBefore = Shape("before"); Console.WriteLine("pointer before " + arrowBefore);
        string dir = (string)typeof(Program).GetMethod("ExtractAssets", Any).Invoke(null, null);
        _app = new FlyingSwordApp(dir, true);
        _app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) { Check("no exception", false, e.Exception.ToString()); e.Handled = true; _app.Shutdown(); };
        _app.Startup += async delegate
        {
            try { await Run(); }
            catch (Exception ex) { Check("no exception", false, ex.ToString()); _app.Shutdown(); }
        };
        _app.Run();

        Console.WriteLine(_failed + " failed");
        Console.Out.Flush();
        Environment.Exit(_failed);
        return 0;
    }
}

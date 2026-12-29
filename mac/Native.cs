using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;

namespace FlyingSwordTrail
{
    /// <summary>
    /// The calls the shared engine makes on Windows, answered by CoreGraphics.
    /// All positions are points with the origin at the top left of the main display. One point counts as one 96 DPI pixel.
    /// </summary>
    internal static class NativeMethods
    {
        public const int VK_LBUTTON = 0x01, VK_RBUTTON = 0x02, VK_CONTROL = 0x11, VK_ESCAPE = 0x1B;
        public struct POINT { public int X, Y; }

        public static List<MonitorInfoData> GetMonitors()
        {
            uint[] ids = new uint[16];
            uint count;
            List<MonitorInfoData> list = new List<MonitorInfoData>();
            if (Mac.CGGetActiveDisplayList((uint)ids.Length, ids, out count) != 0) return list;
            for (int i = 0; i < count; i++)
            {
                Mac.CGRect r = Mac.CGDisplayBounds(ids[i]);
                list.Add(new MonitorInfoData
                {
                    Left = (int)r.X, Top = (int)r.Y, Right = (int)(r.X + r.Width), Bottom = (int)(r.Y + r.Height),
                    DpiX = 96, DpiY = 96, PixelScale = Mac.DisplayScale(ids[i]), IsPrimary = ids[i] == Mac.CGMainDisplayID()
                });
            }
            return list;
        }

        public static bool GetCursorPos(out POINT p)
        {
            double x, y;
            bool ok = Desktop.CursorPosition(out x, out y);
            p = new POINT { X = (int)Math.Round(x), Y = (int)Math.Round(y) };
            return ok;
        }

        private static int _escapePending;
        public static bool EscapePending { get { return System.Threading.Volatile.Read(ref _escapePending) != 0; } }

        // A short press can start and end while the UI thread is drawing a large formation.
        public static void SampleEscape(bool active)
        {
            if (!active || Mac.CGEventSourceKeyState(Mac.CombinedSession, Mac.EscapeKey))
                System.Threading.Interlocked.Exchange(ref _escapePending, active ? 1 : 0);
        }

        public static short GetAsyncKeyState(int vk)
        {
            if (vk == VK_CONTROL)
                return (Mac.CGEventSourceFlagsState(Mac.CombinedSession) & 0x00040000UL) != 0 ? unchecked((short)0x8000) : (short)0;
            if (vk == VK_ESCAPE)
            {
                bool pressed = System.Threading.Interlocked.Exchange(ref _escapePending, 0) != 0 ||
                    Mac.CGEventSourceKeyState(Mac.CombinedSession, Mac.EscapeKey);
                return pressed ? unchecked((short)0x8000) : (short)0;
            }
            return Mac.CGEventSourceButtonState(Mac.CombinedSession, vk == VK_RBUTTON ? 1u : 0u) ? unchecked((short)0x8000) : (short)0;
        }
    }

    /// <summary>What the menu bar app needs from the desktop.</summary>
    internal static class Desktop
    {
        // Above the menu bar, the Dock and full-screen apps.
        private const long OverlayLevel = 1000;

        // Polling needs no privacy permission. An event tap would need one.
        // NSEvent.mouseLocation queries WindowServer live (including CGWarpMouseCursorPosition) without stale CGEvent caches.
        public static bool CursorPosition(out double x, out double y)
        {
            Mac.CGPoint p;
            if (Mac.TryMouseLocation(out p))
            {
                x = p.X;
                y = Flip(p.Y);
                return true;
            }
            x = y = 0.0;
            IntPtr e = Mac.CGEventCreate(IntPtr.Zero);
            if (e == IntPtr.Zero) return false;
            p = Mac.CGEventGetLocation(e);
            Mac.CFRelease(e);
            x = p.X; y = p.Y;
            return true;
        }

        /// <summary>Number of button presses so far. A quick tap can start and end between two polls, but it still counts here.</summary>
        public static uint Presses(bool left) { return Mac.CGEventSourceCounterForEventType(Mac.CombinedSession, left ? 1u : 3u); }

        /// <summary>Call after Show. Avalonia resets some of these while it opens the window.</summary>
        public static void MakeOverlay(Window w, double x, double y, double width, double height, bool isCursor)
        {
            IntPtr win = Handle(w);
            if (win == IntPtr.Zero) return;
            Mac.Send(win, "setIgnoresMouseEvents:", true);
            Mac.Send(win, "setHasShadow:", false);
            Mac.Send(win, "setCanHide:", false);
            Mac.Send(win, "setLevel:", OverlayLevel + (isCursor ? 1 : 0));
            // canJoinAllSpaces | stationary | ignoresCycle | fullScreenAuxiliary
            Mac.Send(win, "setCollectionBehavior:", 1L << 0 | 1L << 4 | 1L << 6 | 1L << 8);
            Mac.SetFrame(win, new Mac.CGRect { X = x, Y = Flip(y + height), Width = width, Height = height });
        }

        public static void SetOverlayVisible(Window window, bool visible)
        {
            IntPtr win = Handle(window);
            if (win != IntPtr.Zero) Mac.SetAlpha(win, visible ? 1.0 : 0.0);
        }

        /// <summary>Moves the top left corner.</summary>
        public static void Move(Window w, double x, double y)
        {
            IntPtr win = Handle(w);
            if (win != IntPtr.Zero) Mac.SetTopLeft(win, new Mac.CGPoint { X = x, Y = Flip(y) });
        }

        // AppKit measures from the bottom of the main display, CoreGraphics from the top.
        private static double Flip(double y) { return Mac.CGDisplayBounds(Mac.CGMainDisplayID()).Height - y; }

        private static IntPtr Handle(Window w)
        {
            IMacOSTopLevelPlatformHandle h = w.TryGetPlatformHandle() as IMacOSTopLevelPlatformHandle;
            return h == null ? IntPtr.Zero : h.NSWindow;
        }

        /// <summary>
        /// Disables macOS App Nap so timers and mouse tracking are not throttled in the background,
        /// while still allowing the Mac to enter idle system sleep normally.
        /// </summary>
        public static void PreventAppNap(bool enable)
        {
            try
            {
                IntPtr cls = Mac.GetClass("NSProcessInfo");
                if (cls == IntPtr.Zero) return;
                IntPtr info = Mac.CallPtr(cls, "processInfo");
                if (info == IntPtr.Zero) return;
                if (enable)
                {
                    if (_appNapActivity != IntPtr.Zero) return;
                    // NSActivityUserInitiatedAllowingIdleSystemSleep (0x00EFFFFF)
                    IntPtr reason = Mac.CFStringCreateWithCString(IntPtr.Zero, "FlyingSwordTrail pointer and overlay tracking", Mac.Utf8);
                    try
                    {
                        IntPtr token = Mac.BeginActivity(info, 0x00EFFFFFUL, reason);
                        if (token != IntPtr.Zero)
                        {
                            Mac.Retain(token);
                            _appNapActivity = token;
                        }
                    }
                    finally { if (reason != IntPtr.Zero) Mac.CFRelease(reason); }
                }
                else if (_appNapActivity != IntPtr.Zero)
                {
                    IntPtr token = _appNapActivity;
                    _appNapActivity = IntPtr.Zero;
                    Mac.EndActivity(info, token);
                    Mac.Release(token);
                }
            }
            catch { }
        }
        private static IntPtr _appNapActivity;

        /// <summary>
        /// Hides or shows the system pointer. macOS has no public way to replace it.
        /// "SetsCursorInBackground" is private. Without it only the frontmost app can hide the pointer.
        /// macOS shows the pointer again by itself when this process ends, even after a crash.
        /// </summary>
        public static void HidePointer(bool hide)
        {
            if (hide == _hidden) return;
            _hidden = hide;
            if (!hide) { Mac.CGDisplayShowCursor(Mac.CGMainDisplayID()); return; }
            EnableBackgroundCursor();
            Mac.CGDisplayHideCursor(Mac.CGMainDisplayID());
        }
        private static bool _hidden;

        private static void EnableBackgroundCursor()
        {
            try
            {
                int cid = Mac.CGSMainConnectionID();
                IntPtr key = Mac.CFStringCreateWithCString(IntPtr.Zero, "SetsCursorInBackground", Mac.Utf8);
                if (key != IntPtr.Zero)
                {
                    try { Mac.CGSSetConnectionProperty(cid, cid, key, Mac.True); }
                    finally { Mac.CFRelease(key); }
                }
            }
            catch (EntryPointNotFoundException) { } // the pointer then stays visible on top of the sword
        }

        private static bool _cursorVisibleApiMissing;

        /// <summary>A click in another app brings the pointer back. Hides it again.</summary>
        public static void KeepPointerHidden()
        {
            if (!_hidden || _cursorVisibleApiMissing) return;
            try
            {
                if (Mac.CGCursorIsVisible() == 0) return;
                // Hide calls are counted. Show first, so that one show is always enough to undo them.
                HidePointer(false);
                HidePointer(true);
            }
            catch (EntryPointNotFoundException)
            {
                _cursorVisibleApiMissing = true;
            }
        }
    }

    internal static class Mac
    {
        private const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        private const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string ObjC = "/usr/lib/libobjc.A.dylib";

        public const int CombinedSession = 0;
        public const ushort EscapeKey = 0x35;
        public const uint Utf8 = 0x08000100;

        [StructLayout(LayoutKind.Sequential)] public struct CGPoint { public double X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct CGRect { public double X, Y, Width, Height; }

        [DllImport(CG)] public static extern int CGGetActiveDisplayList(uint max, [Out] uint[] ids, out uint count);
        [DllImport(CG)] public static extern CGRect CGDisplayBounds(uint display);
        [DllImport(CG)] public static extern uint CGMainDisplayID();
        [DllImport(CG)] public static extern IntPtr CGDisplayCopyDisplayMode(uint display);
        [DllImport(CG)] public static extern ulong CGDisplayModeGetWidth(IntPtr mode);
        [DllImport(CG)] public static extern ulong CGDisplayModeGetPixelWidth(IntPtr mode);
        [DllImport(CG)] public static extern void CGDisplayModeRelease(IntPtr mode);
        [DllImport(CG)] public static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CG)] public static extern CGPoint CGEventGetLocation(IntPtr e);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CGEventSourceButtonState(int state, uint button);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CGEventSourceKeyState(int state, ushort key);
        [DllImport(CG)] public static extern ulong CGEventSourceFlagsState(int state);
        [DllImport(CG)] public static extern uint CGEventSourceCounterForEventType(int state, uint type);
        [DllImport(CG)] public static extern int CGDisplayHideCursor(uint display);
        [DllImport(CG)] public static extern int CGDisplayShowCursor(uint display);
        // boolean_t has 4 bytes. .NET throws on every call if this returns bool marshalled as I4.
        [DllImport(CG)] public static extern int CGCursorIsVisible();
        [DllImport(CG)] public static extern int CGSMainConnectionID();
        [DllImport(CG)] public static extern int CGSSetConnectionProperty(int cid, int target, IntPtr key, IntPtr value);
        [DllImport(CF)] public static extern void CFRelease(IntPtr o);
        [DllImport(CF)] public static extern IntPtr CFStringCreateWithCString(IntPtr alloc, [MarshalAs(UnmanagedType.LPUTF8Str)] string s, uint encoding);

        private static IntPtr _cfTrue;
        /// <summary>kCFBooleanTrue</summary>
        public static IntPtr True
        {
            get
            {
                if (_cfTrue == IntPtr.Zero)
                    _cfTrue = Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CF), "kCFBooleanTrue"));
                return _cfTrue;
            }
        }

        public static double DisplayScale(uint display)
        {
            IntPtr mode = CGDisplayCopyDisplayMode(display);
            if (mode == IntPtr.Zero) return 1.0;
            try
            {
                ulong w = CGDisplayModeGetWidth(mode);
                ulong pw = CGDisplayModeGetPixelWidth(mode);
                if (w > 0 && pw > w) return Math.Clamp((double)pw / w, 1.0, 4.0);
                return 1.0;
            }
            finally { CGDisplayModeRelease(mode); }
        }

        [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
        [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendVoid(IntPtr obj, IntPtr sel);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendVoidPtr(IntPtr obj, IntPtr sel, IntPtr v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr SendRetPtr(IntPtr obj, IntPtr sel);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr SendULongPtrRetPtr(IntPtr obj, IntPtr sel, ulong a, IntPtr b);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern CGPoint SendRetPoint(IntPtr obj, IntPtr sel);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendBool(IntPtr obj, IntPtr sel, [MarshalAs(UnmanagedType.I1)] bool v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendLong(IntPtr obj, IntPtr sel, long v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendDouble(IntPtr obj, IntPtr sel, double v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendPoint(IntPtr obj, IntPtr sel, CGPoint p);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendRect(IntPtr obj, IntPtr sel, CGRect r, [MarshalAs(UnmanagedType.I1)] bool display);

        private static IntPtr _nsEventClass, _selMouseLocation;
        public static bool TryMouseLocation(out CGPoint p)
        {
            p = default(CGPoint);
            IntPtr cls = _nsEventClass;
            if (cls == IntPtr.Zero) cls = _nsEventClass = objc_getClass("NSEvent");
            if (cls == IntPtr.Zero) return false;
            IntPtr sel = _selMouseLocation;
            if (sel == IntPtr.Zero) sel = _selMouseLocation = sel_registerName("mouseLocation");
            p = SendRetPoint(cls, sel);
            return true;
        }

        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern IntPtr InitSound(IntPtr obj, IntPtr sel, IntPtr path, [MarshalAs(UnmanagedType.I1)] bool byReference);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        private static extern void SendFloat(IntPtr obj, IntPtr sel, float value);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SoundCommand(IntPtr obj, IntPtr sel);

        internal static IntPtr OpenSound(string path)
        {
            IntPtr file = CFStringCreateWithCString(IntPtr.Zero, path, Utf8);
            if (file == IntPtr.Zero) return IntPtr.Zero;
            try { return InitSound(CallPtr(GetClass("NSSound"), "alloc"), sel_registerName("initWithContentsOfFile:byReference:"), file, true); }
            finally { CFRelease(file); }
        }

        internal static void SetSound(IntPtr player, float level, bool restart, double offset)
        {
            SendFloat(player, sel_registerName("setVolume:"), level);
            if (!restart) return;
            SoundCommand(player, sel_registerName("stop"));
            SendDouble(player, sel_registerName("setCurrentTime:"), offset);
            if (!SoundCommand(player, sel_registerName("play"))) Console.Error.WriteLine("Unable to play formation audio");
        }

        internal static void CloseSound(IntPtr player)
        {
            SoundCommand(player, sel_registerName("stop"));
            Release(player);
        }

        public static IntPtr GetClass(string name) { return objc_getClass(name); }
        public static IntPtr CallPtr(IntPtr obj, string sel) { return SendRetPtr(obj, sel_registerName(sel)); }
        public static IntPtr BeginActivity(IntPtr info, ulong options, IntPtr reason) { return SendULongPtrRetPtr(info, sel_registerName("beginActivityWithOptions:reason:"), options, reason); }
        public static void EndActivity(IntPtr info, IntPtr token) { SendVoidPtr(info, sel_registerName("endActivity:"), token); }
        public static void Retain(IntPtr obj) { SendRetPtr(obj, sel_registerName("retain")); }
        public static void Release(IntPtr obj) { SendVoid(obj, sel_registerName("release")); }
        public static void Send(IntPtr obj, string sel, bool v) { SendBool(obj, sel_registerName(sel), v); }
        public static void Send(IntPtr obj, string sel, long v) { SendLong(obj, sel_registerName(sel), v); }
        public static void SetAlpha(IntPtr win, double value) { SendDouble(win, sel_registerName("setAlphaValue:"), value); }
        public static void SetTopLeft(IntPtr win, CGPoint p) { SendPoint(win, sel_registerName("setFrameTopLeftPoint:"), p); }
        public static void SetFrame(IntPtr win, CGRect r) { SendRect(win, sel_registerName("setFrame:display:"), r, true); }
    }
}

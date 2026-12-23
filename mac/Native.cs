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
        public const int VK_LBUTTON = 0x01, VK_RBUTTON = 0x02;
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
                    DpiX = 96, DpiY = 96, IsPrimary = ids[i] == Mac.CGMainDisplayID()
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

        public static short GetAsyncKeyState(int vk)
        {
            return Mac.CGEventSourceButtonState(Mac.CombinedSession, vk == VK_RBUTTON ? 1u : 0u) ? unchecked((short)0x8000) : (short)0;
        }
    }

    /// <summary>What the menu bar app needs from the desktop.</summary>
    internal static class Desktop
    {
        // Above the menu bar, the Dock and full-screen apps.
        private const long OverlayLevel = 1000;

        // Polling needs no privacy permission. An event tap would need one.
        public static bool CursorPosition(out double x, out double y)
        {
            x = y = 0.0;
            IntPtr e = Mac.CGEventCreate(IntPtr.Zero);
            if (e == IntPtr.Zero) return false;
            Mac.CGPoint p = Mac.CGEventGetLocation(e);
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
        /// Hides or shows the system pointer. macOS has no public way to replace it.
        /// "SetsCursorInBackground" is private. Without it only the frontmost app can hide the pointer.
        /// macOS shows the pointer again by itself when this process ends, even after a crash.
        /// </summary>
        public static void HidePointer(bool hide)
        {
            if (hide == _hidden) return;
            _hidden = hide;
            if (!hide) { Mac.CGDisplayShowCursor(Mac.CGMainDisplayID()); return; }
            try
            {
                int cid = Mac.CGSMainConnectionID();
                IntPtr key = Mac.CFStringCreateWithCString(IntPtr.Zero, "SetsCursorInBackground", Mac.Utf8);
                Mac.CGSSetConnectionProperty(cid, cid, key, Mac.True);
                Mac.CFRelease(key);
            }
            catch (EntryPointNotFoundException) { } // the pointer then stays visible on top of the sword
            Mac.CGDisplayHideCursor(Mac.CGMainDisplayID());
        }
        private static bool _hidden;

        /// <summary>Other apps and the Dock can bring the pointer back. Hides it again.</summary>
        public static void KeepPointerHidden()
        {
            if (!_hidden || !Mac.CGCursorIsVisible()) return;
            // Hide calls are counted. Show first, so that one show is always enough to undo them.
            HidePointer(false);
            HidePointer(true);
        }
    }

    internal static class Mac
    {
        private const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        private const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string ObjC = "/usr/lib/libobjc.A.dylib";

        public const int CombinedSession = 0;
        public const uint Utf8 = 0x08000100;

        [StructLayout(LayoutKind.Sequential)] public struct CGPoint { public double X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct CGRect { public double X, Y, Width, Height; }

        [DllImport(CG)] public static extern int CGGetActiveDisplayList(uint max, [Out] uint[] ids, out uint count);
        [DllImport(CG)] public static extern CGRect CGDisplayBounds(uint display);
        [DllImport(CG)] public static extern uint CGMainDisplayID();
        [DllImport(CG)] public static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CG)] public static extern CGPoint CGEventGetLocation(IntPtr e);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CGEventSourceButtonState(int state, uint button);
        [DllImport(CG)] public static extern uint CGEventSourceCounterForEventType(int state, uint type);
        [DllImport(CG)] public static extern int CGDisplayHideCursor(uint display);
        [DllImport(CG)] public static extern int CGDisplayShowCursor(uint display);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I4)] public static extern bool CGCursorIsVisible();
        [DllImport(CG)] public static extern int CGSMainConnectionID();
        [DllImport(CG)] public static extern int CGSSetConnectionProperty(int cid, int target, IntPtr key, IntPtr value);
        [DllImport(CF)] public static extern void CFRelease(IntPtr o);
        [DllImport(CF)] public static extern IntPtr CFStringCreateWithCString(IntPtr alloc, [MarshalAs(UnmanagedType.LPUTF8Str)] string s, uint encoding);

        /// <summary>kCFBooleanTrue</summary>
        public static IntPtr True { get { return Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CF), "kCFBooleanTrue")); } }

        [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendBool(IntPtr obj, IntPtr sel, [MarshalAs(UnmanagedType.I1)] bool v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendLong(IntPtr obj, IntPtr sel, long v);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendPoint(IntPtr obj, IntPtr sel, CGPoint p);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void SendRect(IntPtr obj, IntPtr sel, CGRect r, [MarshalAs(UnmanagedType.I1)] bool display);

        public static void Send(IntPtr obj, string sel, bool v) { SendBool(obj, sel_registerName(sel), v); }
        public static void Send(IntPtr obj, string sel, long v) { SendLong(obj, sel_registerName(sel), v); }
        public static void SetTopLeft(IntPtr win, CGPoint p) { SendPoint(win, sel_registerName("setFrameTopLeftPoint:"), p); }
        public static void SetFrame(IntPtr win, CGRect r) { SendRect(win, sel_registerName("setFrame:display:"), r, true); }
    }
}

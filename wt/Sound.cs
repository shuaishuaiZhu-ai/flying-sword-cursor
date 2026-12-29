using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using FlyingSwordTrail;

class Sound
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
#if NET10_0_OR_GREATER
    const string ObjC = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjC)] static extern IntPtr sel_registerName(string selector);
    [DllImport(ObjC, EntryPoint="objc_msgSend")] static extern float Volume(IntPtr player, IntPtr selector);
    [DllImport(ObjC, EntryPoint="objc_msgSend")] static extern double Duration(IntPtr player, IntPtr selector);
#endif
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }

    [STAThread]
    static void Main(string[] args)
    {
#if NET10_0_OR_GREATER
        NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");
#endif
        string root = Path.GetFullPath(args[0]);
        var type = typeof(SwordArrayEffect).Assembly.GetType("FlyingSwordTrail.HeavenSound", true);
        object sound = Activator.CreateInstance(type, All, null, new object[] {root}, null);
        var volume = type.GetField("Volume", All);
        var player = type.GetField("_player", All);
        var effect = new SwordArrayEffect { IsActive = true, StartTime = 1, Formation = ArrayFormation.MyriadSwords };
        Action tick = delegate { type.GetMethod("Update", All).Invoke(sound, new object[] {effect, 1.5}); };
        Func<bool> idle = delegate { return player.GetValue(sound) == null || IntPtr.Zero.Equals(player.GetValue(sound)); };
        tick();
        Check(idle() && (int)volume.GetValue(sound) == 0, "default mute");
        effect.Formation = ArrayFormation.HeavenCrown;
        volume.SetValue(sound, 25);
        tick();
        Check(idle(), "short formation stays silent");
        effect.Formation = ArrayFormation.MyriadSwords;
        foreach (int n in new int[] {25, 50, 75, 100})
        {
            volume.SetValue(sound, n);
            tick();
            Check(!idle(), "long formation owns player");
#if NET10_0_OR_GREATER
            IntPtr p = (IntPtr)player.GetValue(sound);
            Check(Duration(p, sel_registerName("duration")) >= 46, "NSSound duration");
            double actual = Volume(p, sel_registerName("volume"));
#else
            var p = (System.Windows.Media.MediaPlayer)player.GetValue(sound);
            Check(File.Exists(p.Source.LocalPath) && p.Source.LocalPath == Path.Combine(root, "effects", "heaven.mp3"), "WPF source");
            double actual = p.Volume;
#endif
            Check(Math.Abs(actual * 100 - n) < .01, "native volume " + n);
        }
        volume.SetValue(sound, 0);
        tick();
        Check(idle(), "mute releases player");
        volume.SetValue(sound, 50);
        tick();
        Check(!idle(), "resume");
        effect.IsActive = false;
        tick();
        Check(idle(), "dismissal releases player");
    }
}

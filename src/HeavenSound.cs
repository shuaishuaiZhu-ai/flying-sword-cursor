using System;
using System.IO;

namespace FlyingSwordTrail
{
    // The mouse hook can trigger a formation off the UI thread. Only the frame loop owns the player.
    internal sealed class HeavenSound
    {
        private readonly string _path;
        private double _start = double.NaN;
        private int _level;
        internal int Volume;
#if MAC
        private IntPtr _player;
#else
        private System.Windows.Media.MediaPlayer _player;
#endif
        internal HeavenSound(string baseDir) { _path = Path.Combine(baseDir, "effects", "heaven.mp3"); }

        internal void Update(SwordArrayEffect effect, double now)
        {
            if (Volume == 0 || !effect.IsActive || effect.Formation != ArrayFormation.MyriadSwords)
            {
                if (!double.IsNaN(_start)) Stop();
                return;
            }
            bool restart = _start != effect.StartTime;
            if (!restart && Volume == _level) return;
            _start = effect.StartTime;
            _level = Volume;
            double offset = Math.Max(0, now - _start);
            try
            {
#if MAC
                if (_player == IntPtr.Zero) _player = Mac.OpenSound(_path);
                if (_player == IntPtr.Zero) throw new IOException("Cannot open " + _path);
                Mac.SetSound(_player, Volume / 100f, restart, offset);
#else
                if (_player == null)
                {
                    _player = new System.Windows.Media.MediaPlayer();
                    _player.MediaFailed += delegate(object sender, System.Windows.Media.ExceptionEventArgs e)
                    {
                        System.Diagnostics.Trace.WriteLine(e.ErrorException);
                    };
                    _player.Open(new Uri(_path, UriKind.Absolute));
                }
                _player.Volume = Volume / 100.0;
                if (restart)
                {
                    _player.Position = TimeSpan.FromSeconds(offset);
                    _player.Play();
                }
#endif
            }
            catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
        }

        internal void Stop()
        {
            _start = double.NaN;
#if MAC
            if (_player == IntPtr.Zero) return;
            Mac.CloseSound(_player);
            _player = IntPtr.Zero;
#else
            if (_player == null) return;
            _player.Close();
            _player = null;
#endif
        }
    }
}

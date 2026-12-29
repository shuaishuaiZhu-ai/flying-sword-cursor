using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FlyingSwordTrail;

class Timing
{
    static int failures;

    static void Expect(string name, bool ok)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) failures++;
    }

    static void Run(SwordTrailEngine engine, ArrayFormation formation, double start, double duration)
    {
        engine.SelectedFormation = formation;
        engine.TriggerSwordArrayAt(640, 360, start);
        var effect = engine.ArrayEffect;
        string label = formation + " expected " + duration + "s";
        Expect(label + " actual " + effect.Duration, effect.Duration == duration);
        if (duration >= 41)
        {
            var times = new SortedSet<double> { 5.70, 7.15, 19.50, 26.2, 26.23, 33.10, 38.5, 40.5 };
            if (duration > 41)
            {
                for (int t = 21; t < duration; t++) times.Add(t);
                foreach (double left in new[] { 7.9, 6.6, 6.3, 6.0, 5.7, 2.5, .5 }) times.Add(duration - left);
            }
            times.Add(duration - 4.03);
            times.Add(duration - 4);
            for (int j = 0; j < 240; ++j) times.Add(duration-4+j/60.0);
            foreach (double t in times)
            {
                // No mouse hook in this probe. StepPhysics starts polling only in the last four seconds.
                bool before = t == duration - 4.03;
                bool follow = t >= duration - 4;
                double x = effect.PointerX, y = effect.PointerY;
                var position = before ? new Point(140, 180) : new Point(180 + (int)((duration - t) * 80), 240);
                if (before || follow)
                {
                    Cursor.Position = position;
                    System.Threading.Thread.Sleep(8);
                    Expect("OS sample at "+t, Cursor.Position == position);
                }
                engine.StepPhysics(start + t);
                Expect(duration + "s active at " + t, effect.IsActive && engine.HasActiveContent && effect.Duration == duration);
                if (before) Expect("no early pointer poll at " + t, effect.PointerX == x && effect.PointerY == y);
                if (follow)
                {
                    Expect("pointer at " + t, effect.PointerX == position.X && effect.PointerY == position.Y);
                    System.Threading.Thread.Sleep(8);
                }
            }
        }
        engine.StepPhysics(start + duration - .03);
        Expect(label + " active 30ms before end", effect.IsActive && engine.HasActiveContent);
        engine.StepPhysics(start + duration + .03);
        Expect(label + " cleared 30ms after end", !effect.IsActive && !engine.HasActiveContent);
    }

    [STAThread]
    static int Main(string[] args)
    {
        var engine = new SwordTrailEngine(args[0]);
        Expect("default HeavenCrown", engine.SelectedFormation == ArrayFormation.HeavenCrown);
        Run(engine, ArrayFormation.HeavenCrown, 2, 7.15);
        Run(engine, ArrayFormation.MyriadSwords, 12, double.Parse(args[1], CultureInfo.InvariantCulture));
        Console.WriteLine("Timing failures " + failures);
        return failures == 0 ? 0 : 1;
    }
}

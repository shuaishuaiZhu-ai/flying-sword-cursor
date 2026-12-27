// Run from the repository root with dotnet run --project tests -c Release.
using FlyingSwordTrail;
using System.Windows.Media.Media3D;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

static IEnumerable<MeshGeometry3D> Meshes(StripMesh layer)
{
    var scene = (Model3DGroup)layer.Visual.Children.Single().Content;
    return scene.Children.OfType<Model3DGroup>().Single().Children
        .Cast<GeometryModel3D>().Select(batch => batch.Geometry);
}

static MonitorInfoData Screen(int left, int top, int w, int h, int dpi) =>
    new() { Left = left, Top = top, Right = left + w, Bottom = top + h, DpiX = dpi, DpiY = dpi };

var root = Path.GetFullPath(args.FirstOrDefault() ?? ".");
var themes = SwordTheme.CreateAll();
var assets = new ArrayAssets(root);
var effect = new SwordArrayEffect();
var layers = new EffectLayers();
var screens = new[] {
    Screen(0, 0, 1920, 1080, 96), Screen(0, 0, 3440, 1440, 144),
    Screen(-1080, -300, 1080, 1920, 144), Screen(0, 0, 1024, 768, 96),
    Screen(0, 0, 3840, 2160, 192), Screen(0, 0, 1440, 900, 96)
};

void Draw(MonitorInfoData m, double t)
{
    double k = 96 / m.DpiX;
    effect.Draw(layers, m.Left, m.Top, k, k, m.Width * k, m.Height * k, t, assets);
}

foreach (var theme in themes.Values)
{
    Check(File.Exists(Path.Combine(root, "effects", "giant_" + theme.Key + ".png")), "missing blade");
    string blade = Path.Combine(root, "effects", "blade_" + theme.Key);
    Check(File.Exists(blade + ".png"), "missing blade texture for " + theme.Key);
    Check(new FileInfo(blade + ".mesh").Length == 1537 * 36 * sizeof(float), "invalid blade sections for " + theme.Key);
    foreach (var m in screens)
    {
        effect.Trigger(m.Left + m.Width / 2, m.Top + m.Height / 2, 0,
            ArrayFormation.MyriadSwords, theme, themes, new() { m });
        Check(effect.Duration == 46, "long duration");
        // Keep the original checkpoints and cover the slower seals, core strike and return.
        foreach (double t in new[]
        {
            4.25, 6.65, 7.15, 10.3, 13.1, 17.8, 19.4, 21.65320076, 22.45, 22.65, 23.11985673, 24.23, 25.86,
            26.2, 26.21388692, 26.53664874, 27.14761815, 27.6756145, 29.75424152, 29.8, 30.36960405,
            32.26009261, 32.67, 33.1, 33.18409816, 34.00483406, 34.79043349, 34.8, 35.05, 35.07752241,
            35.29, 35.45, 36.75, 36.90137533, 37.36563991, 37.65, 37.68333333, 37.7, 37.71666667,
            37.73333333, 37.75, 37.8, 38.03333333, 38.16368461, 38.47400625, 38.6, 38.8700924, 39.46424571,
            39.8, 39.96854452, 40.35988958, 40.42, 40.99351545, 41.0, 42.6, 43.9, 44.73, 44.8, 45.42, 45.5
        })
        {
            effect.Update(t);
            Draw(m, t);
            Check(effect.IsActive && Meshes(layers.Swords).Any(), "empty scene at " + t);
            Check(Meshes(layers.Lake).Any() == (t == 6.65), "overlap at " + t);
            foreach (var mesh in Meshes(layers.Swords).Concat(Meshes(layers.Lake)))
            {
                Check(mesh.Positions.Count <= 65536 && mesh.Positions.All(p =>
                    double.IsFinite(p.X) && double.IsFinite(p.Y)), "bad vertex at " + t);
                Check(mesh.TriangleIndices.All(i => i >= 0 && i < mesh.Positions.Count), "invalid index at " + t);
            }
        }
        effect.Update(45.999);
        Check(effect.IsActive, "early finish");
        effect.Update(46);
        Draw(m, 46);
        Check(!effect.IsActive && !Meshes(layers.Lake).Any() && !Meshes(layers.Swords).Any(), "residual geometry");
    }
    Console.WriteLine($"PASS {theme.Key} 6 layouts, overlap, geometry and 46 s exit");
}

// Throw the pointer across the seam twice and move again throughout the landing.
var primary = screens[0];
var portrait = screens[2];
foreach (var target in new[] { primary, portrait })
{
    effect.Trigger(960, 540, 0, ArrayFormation.MyriadSwords, themes["qingming"], themes, new() { primary, portrait });
    for (int i = 0; i <= 212; i++)
    {
        double t = 42 + i / 60.0;
        var screen = i < 110 ? primary : i < 145 ? portrait : i < 190 ? primary : target;
        effect.PointerX = screen.Left + 280 + 2 * i;
        effect.PointerY = screen.Top + 640 - i;
        Draw(screen == primary ? portrait : primary, t);
        Draw(screen, t);
        if (t < 45.4) continue;
        // Only the cursor uses a whole 0..1 bitmap on one quad at landing.
        var cursor = Meshes(layers.Swords).Single(m => m.Positions.Count == 4 &&
            m.TextureCoordinates[0].X == 0 && m.TextureCoordinates[2].X == 1);
        var a = cursor.Positions[0];
        var b = cursor.Positions[2];
        double x = screen.Left + (.95 * a.X + .05 * b.X) * screen.DpiX / 96;
        double y = screen.Top - (.95 * a.Y + .05 * b.Y) * screen.DpiY / 96;
        Check(Math.Abs(x - effect.PointerX) < .01 && Math.Abs(y - effect.PointerY) < .01, "cursor hot spot at " + t);
    }
    Console.WriteLine($"PASS moving hot spot, target {target.Left} at {target.DpiX} dpi");
}

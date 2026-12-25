using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    public partial class ArrayAssets
    {
        internal class HeavenArt
        {
            public BitmapSource Gas, Flame, MistWall, Steam, Plume, Smoke, Rift, Haze, Light, Cursor;
            public BitmapSource[] Inscription, ShellHot;
            public BitmapSource[] Lights, Backdrops, Finale;
            public BitmapSource[][] Orrery;
            public double[] Edge;
            public double[,] Leader;
            public BitmapSource Shadow, Furnace, Dust, Wedge, Shade, Slash, ReturnSteel, Mountains;
            public BitmapSource Sky, TopLight, HorizonLight, Bank, BankRim, Cloud, CloudFire, CliffFire, RockFire, CliffGold, RockGold;
            public BitmapSource Thunder, Crack, WhiteCrack, Burst, Wreck, WreckHeat, Stones, Lava, Shield, Mask;
            public BitmapSource Sun, Fire, Jade, Star, Mist, Rays, Ring, Seal, Glint, Dart, Ash;
            public BitmapSource[] Bronze, Runes, Spec, Shell, Steel, Etching, SmallSword, SmallPartner;
        }

        private readonly Dictionary<string, HeavenArt> _heaven = new Dictionary<string, HeavenArt>();
        private readonly Dictionary<BitmapSource, BitmapSource[]> _levels = new Dictionary<BitmapSource, BitmapSource[]>();

        // Box filter premultiplied channels. Tinted masks can be brighter than their alpha.
        private static BitmapSource Reduce(BitmapSource src, int sx, int sy)
        {
            bool premultiplied = src.Format.Equals(PixelFormats.Pbgra32);
            if (!premultiplied) src = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int w = src.PixelWidth / sx, h = src.PixelHeight / sy, count = sx * sy;
            byte[] data = new byte[src.PixelWidth * src.PixelHeight * 4], pixels = new byte[w * h * 4];
            src.CopyPixels(data, src.PixelWidth * 4, 0);
            for (int y = 0, p = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int a = 0, r = 0, g = 0, b = 0;
                    for (int j = 0; j < sy; j++)
                    {
                        int k = ((sy * y + j) * src.PixelWidth + x * sx) * 4;
                        for (int i = 0; i < sx; i++, k += 4)
                        {
                            int weight = premultiplied ? 1 : data[k + 3];
                            b += data[k] * weight; g += data[k + 1] * weight; r += data[k + 2] * weight;
                            a += data[k + 3];
                        }
                    }
                    int d = premultiplied ? count : count * 255;
                    pixels[p++] = (byte)((b + d / 2) / d);
                    pixels[p++] = (byte)((g + d / 2) / d);
                    pixels[p++] = (byte)((r + d / 2) / d);
                    pixels[p++] = (byte)((a + count / 2) / count);
                }
            BitmapSource dst = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
            dst.Freeze();
            return dst;
        }

        private BitmapSource[] Levels(BitmapSource src, bool blade = false)
        {
            if (src == null) return new BitmapSource[3];
            return Cached(_levels, src, delegate
            {
                // The underside of the blade recedes much faster along its length than across it.
                BitmapSource half = Reduce(src, 2, blade ? 8 : 2);
                return new BitmapSource[] { src, half, Reduce(half, blade ? 4 : 2, blade ? 8 : 2) };
            });
        }

        // The white core is small. Only the fringes mix with the sky.
        private static BitmapSource Radiance(BitmapSource src, bool binary, bool gold = false)
        {
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] gray = new byte[w * h];
            new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0).CopyPixels(gray, w, 0);
            Color[] stops = { Color.FromRgb(118, 18, 13), Color.FromRgb(255, 120, 40),
                Color.FromRgb(255, 190, 110), Color.FromRgb(255, 236, 200), SwordArrayEffect.White };
            if (gold) stops = new Color[] { Color.FromRgb(156, 32, 4), Color.FromRgb(255, 112, 10),
                Color.FromRgb(255, 150, 50), Color.FromRgb(255, 195, 80), Color.FromRgb(255, 214, 130) };
            uint[] ramp = new uint[256], output = new uint[gray.Length];
            for (int i = 0; i < 256; i++)
            {
                double a = i / 255.0, at = a * 4;
                int k = Math.Min(3, (int)at);
                Color c = SwordTrailEngine.LerpColor(stops[k], stops[k + 1], at - k);
                if (gold)
                {
                    if (i > 251) c = SwordArrayEffect.White;
                    a = Math.Min(1, a * 1.63);
                }
                ramp[i] = binary ? (i < 60 ? 0 : 0xffffffffu) :
                    ((uint)(i * 0.42) << 24) | ((uint)(c.R * a) << 16) | ((uint)(c.G * a) << 8) | (uint)(c.B * a);
            }
            if (!gold)
            {
                int pitch = w == 2048 ? w / 4 : w;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int p = y * w + x, u = x % pitch;
                        int border = Math.Min(u, pitch - 1 - u);
                        if (pitch == w) border = Math.Min(border, Math.Min(y, h - 1 - y));
                        // The cracks include low-contrast polygon fills inside the alpha border.
                        if (pitch == w && !binary) gray[p] = (byte)(Math.Max(0, gray[p] - 54) * 255 / 201);
                        if (gray[p] < 8) gray[p] = 0;
                        else if (border < 14) gray[p] = (byte)(gray[p] * border / 14);
                    }
            }
            for (int i = 0; i < gray.Length; i++) output[i] = ramp[gray[i]];
            BitmapSource result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, output, w * 4);
            result.Freeze();
            return result;
        }

        // The narrow white filament stays legible through the copper halo.
        private static BitmapSource Filament()
        {
            const int width = 32;
            uint[] pixels = new uint[128 * width];
            for (int j = 0; j < 128; j++)
            {
                double y = Math.Abs(j - 63.5);
                double profile = Math.Min(1, 1.15 * Math.Exp(-y * y / 91) + 0.43 * Math.Exp(-y * y / 680));
                for (int i = 0; i < width; i++)
                {
                    double t = i / (width - 1.0), a = t * profile;
                    double core = Math.Min(1, a * 1.26);
                    pixels[j * width + i] = ((uint)(a * 111) << 24) | ((uint)(a * 255) << 16) |
                        ((uint)(a * (119 + 136 * core)) << 8) | (uint)(a * (33 + 222 * core));
                }
            }
            BitmapSource result = BitmapSource.Create(width, 128, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
            result.Freeze();
            return result;
        }

        // Centre the hot filament on the painted leader. Ignore faint forks.
        private static double[,] Leaders(BitmapSource src)
        {
            int w = src.PixelWidth, h = src.PixelHeight, cell = w / 4;
            byte[] px = new byte[w * h];
            new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0).CopyPixels(px, w, 0);
            double[,] path = new double[4, h];
            for (int i = 0; i < 4; i++)
                for (int y = 0; y < h; y++)
                {
                    double sum = 0, mass = 0;
                    int row = w * y + i * cell;
                    for (int x = 0; x < cell; x++)
                    {
                        int value = px[row + x] - 241;
                        if (value <= 0) continue;
                        sum += value * (x + 0.5);
                        mass += value;
                    }
                    path[i, y] = mass == 0 ? 0 : sum * 2 / (cell * mass) - 1;
                }
            return path;
        }

        // Mix the stored sRGB bytes directly. WPF converts every new Color to linear space.
        private static uint HeatChannel(int baseValue, int red, int amber, bool low, double mix, double white, double alpha)
        {
            int colour = low ? (int)(baseValue + (red - baseValue) * mix)
                : (int)(red + (amber - red) * mix);
            return (uint)((int)(colour + (255 - colour) * white) * alpha);
        }

        // Store colour temperatures instead of fading an opaque white core to grey.
        private static BitmapSource HeatMap(Color hue, bool star, bool gold)
        {
            const int n = 96, w = 4 * n;
            uint[] pixels = new uint[w * w];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    double u = Math.Abs((x + 0.5) * 2 / n - 1), v = Math.Abs((y + 0.5) * 2 / n - 1);
                    double r = Math.Sqrt(u * u + v * v);
                    if (r >= 0.97) continue;
                    double edge = Math.Min(1, (0.97 - r) * 5);
                    double power = star ? 1.7 * Math.Exp(-r * 11) + 0.78 * Math.Exp(-Math.Min(u, v) * 92 - r * 3) :
                        1.32 * Math.Exp(-r * r * 21) + 0.51 * Math.Exp(-r * r * 4.4);
                    for (int k = 0; k < 16; k++)
                    {
                        double t = (k + 1) / 16.0;
                        double heat = t * power;
                        bool low = !gold || heat < 0.34;
                        double mix = !gold ? 0 : low ? heat / 0.34 : Math.Min(1, (heat - 0.34) / 0.48);
                        double white = Math.Min(1, Math.Max(0, (heat - 0.72) * 2.7));
                        double a = Math.Min(1, heat) * edge;
                        pixels[(y + k / 4 * n) * w + x + k % 4 * n] = ((uint)(a * 86) << 24) |
                            (HeatChannel(hue.R, 255, 255, low, mix, white, a) << 16) |
                            (HeatChannel(hue.G, 98, 207, low, mix, white, a) << 8) | HeatChannel(hue.B, 22, 138, low, mix, white, a);
                    }
                }
            BitmapSource result = BitmapSource.Create(w, w, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
            result.Freeze();
            return result;
        }

        // Blur the alpha alone. Leave a transparent border for oblique projections.
        private static BitmapSource Penumbra(BitmapSource src)
        {
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] rgba = new byte[w * h * 4];
            src.CopyPixels(rgba, 4 * w, 0);
            int stride = w + 96, rows = h + 96;
            int[] a = new int[stride * rows], b = new int[a.Length];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    a[(j + 48) * stride + i + 48] = rgba[(j * w + i) * 4 + 3];
            for (int pass = 0; pass < 3; pass++)
            {
                for (int j = 0; j < rows; j++)
                    for (int x = -16, total = 0; x < stride; x++)
                    {
                        int i = j * stride + x;
                        if (x + 16 < stride) total += a[i + 16];
                        if (x >= 17) total -= a[i - 17];
                        if (x >= 0) b[i] = (total + 16) / 33;
                    }
                for (int i = 0; i < stride; i++)
                    for (int y = -16, total = 0; y < rows; y++)
                    {
                        int j = i + y * stride;
                        if (y + 16 < rows) total += b[j + 16 * stride];
                        if (y >= 17) total -= b[j - 17 * stride];
                        if (y >= 0) a[j] = (total + 16) / 33;
                    }
            }
            int width = stride / 3, height = rows / 3;
            uint[] data = new uint[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) data[y * width + x] = (uint)a[3 * (y * stride + x)] << 24;
            BitmapSource result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, data, width * 4);
            result.Freeze();
            return result;
        }

        // Both slopes share a draw on adjacent monitors during the 0.8 second fade.
        private static BitmapSource Slopes(BitmapSource valley, BitmapSource cliffs)
        {
            int w = valley.PixelWidth / 3, h = valley.PixelHeight / 3;
            byte[] px = new byte[w * h * 8];
            Reduce(valley, 3, 3).CopyPixels(px, w * 4, 0);
            Reduce(cliffs, 3, 3).CopyPixels(px, w * 4, w * h * 4);
            BitmapSource result = BitmapSource.Create(w, 2 * h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            result.Freeze();
            return result;
        }

        private static BitmapSource EdgeRamp(bool shadow)
        {
            const int n = 16;
            uint[] data = new uint[n * 2];
            for (int i = 0; i < n; i++)
            {
                uint a = shadow ? (uint)(228 * Math.Pow(1 - i / 15.0, 2.3)) :
                    (uint)(85 * Math.Min(3, Math.Max(0, Math.Min(i, 15 - i) - 1)));
                data[2 * i] = data[2 * i + 1] = shadow ? a << 24 : a * 0x01010101u;
            }
            BitmapSource result = BitmapSource.Create(2, n, 96, 96, PixelFormats.Pbgra32, null, data, 8);
            result.Freeze();
            return result;
        }

        // Bake a soft contact shadow so the return needs only one sword draw on each display.
        private static void ContactShadow(byte[] px, int w, int h)
        {
            int pitch = w / RollFrames;
            int[] mask = new int[w * h];
            for (int i = 0; i < mask.Length; i++) mask[i] = px[4 * i + 3];
            for (int i = 0; i < mask.Length; i++)
            {
                int x = i % pitch, y = i / w, sum = 0;
                if (x < 2 || x >= pitch - 2 || y < 3 || y >= h - 2) continue;
                for (int j = -2; j <= 2; j++)
                    for (int k = -4; k <= 4; k++)
                    {
                        int offset = k - 3;
                        if (x + offset >= 0 && x + offset < pitch)
                            sum += mask[i + offset + (j - 1) * w] * (5 - Math.Abs(k)) * (3 - Math.Abs(j));
                    }
                int a = mask[i], shadow = (255 - a) * (sum / 450) / 255;
                if (shadow <= 0) continue;
                for (int k = 0; k < 3; k++) px[4 * i + k] = (byte)(px[4 * i + k] * a / (a + shadow));
                px[4 * i + 3] = (byte)(a + shadow);
            }
        }

        // Lift the dark bevels before minification.
        private static BitmapSource Polished(BitmapSource src, Color hue, bool white)
        {
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] px = new byte[w * h * 4];
            src.CopyPixels(px, w * 4, 0);
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] == 0) continue;
                bool rim = i >= 4 && i + 7 < px.Length && (px[i - 1] < 156 || px[i + 7] < 156);
                double lift = white ? 0.84 : rim ? 0.42 : 0.03;
                double tint = white ? 0.17 : 0.29;
                px[i] = (byte)Math.Min(255, px[i] * 1.4 + 255 * lift + hue.B * tint);
                px[i + 1] = (byte)Math.Min(255, px[i + 1] * 1.4 + 255 * lift + hue.G * tint);
                px[i + 2] = (byte)Math.Min(255, px[i + 2] * 1.4 + 255 * lift + hue.R * tint);
            }
            if (!white) ContactShadow(px, w, h);
            BitmapSource result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
            result.Freeze();
            return result;
        }

        // Low resolution softens the molten edges during the four launch frames.
        private static BitmapSource HotWreck(BitmapSource wreck)
        {
            BitmapSource small = Reduce(wreck, 8, 8);
            int w = small.PixelWidth, h = small.PixelHeight;
            byte[] pixels = new byte[w * h * 4];
            small.CopyPixels(pixels, w * 4, 0);
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte a = pixels[i + 3];
                pixels[i] = (byte)(0.19 * a + 0.81 * pixels[i]);
                pixels[i + 1] = (byte)(0.57 * a + 0.43 * pixels[i + 1]);
                pixels[i + 2] = a;
                pixels[i + 3] = (byte)(0.24 * a);
            }
            BitmapSource result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
            result.Freeze();
            return result;
        }

        private static double[] EdgeProfile(BitmapSource sword)
        {
            int w = sword.PixelWidth, h = sword.PixelHeight;
            byte[] px = new byte[w * h * 4];
            sword.CopyPixels(px, w * 4, 0);
            double[] edge = new double[h];
            for (int i = 0; i < h; i++)
            {
                int x = w / 2;
                while (x < w && px[4 * (i * w + x) + 3] >= 145) x++;
                edge[i] = (x - w / 2) / (double)h;
            }
            return edge;
        }

        // Only seams should expose white heat. The limb picks up the enemy colour.
        private static BitmapSource Furnace(Color foe)
        {
            uint[] px = new uint[256 * 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    double dx = x - 127.5, dy = y - 127.5;
                    double r = Math.Sqrt(dx * dx + dy * dy) / 128;
                    double a = Math.Min(1, Math.Max(0, (1 - r) * 7));
                    Color c = r < 0.68 ? SwordTrailEngine.LerpColor(SwordArrayEffect.White,
                        Color.FromRgb(255, 142, 52), Math.Min(1, Math.Max(0, (r - 0.34) / 0.34))) :
                        SwordTrailEngine.LerpColor(Color.FromRgb(255, 142, 52), foe, Math.Min(1, (r - 0.68) / 0.25));
                    px[y * 256 + x] = ((uint)(255 * a) << 24) | ((uint)(c.R * a) << 16) | ((uint)(c.G * a) << 8) | (uint)(c.B * a);
                }
            BitmapSource result = BitmapSource.Create(256, 256, 96, 96, PixelFormats.Pbgra32, null, px, 1024);
            result.Freeze();
            return result;
        }

        private static BitmapSource ColdSmoke(BitmapSource plume)
        {
            BitmapSource src = Reduce(plume, 4, 4);
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] px = new byte[w * h * 4];
            src.CopyPixels(px, w * 4, 0);
            for (int i = 0; i < px.Length; i += 4)
            {
                int v = px[i] + px[i + 1] + px[i + 2];
                px[i] = (byte)(v * 0.146);
                px[i + 1] = (byte)(v * 0.081);
                px[i + 2] = (byte)(v * 0.115);
            }
            BitmapSource image = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            image.Freeze();
            return image;
        }

        // Lift only upward-facing wisps. The mask follows the foreground bank as it parts.
        private static BitmapSource CloudRim(BitmapSource bank, Color hue)
        {
            BitmapSource src = Reduce(bank, 4, 4);
            int w = src.PixelWidth, h = src.PixelHeight;
            byte[] px = new byte[w * h * 4];
            src.CopyPixels(px, w * 4, 0);
            for (int i = px.Length - 4; i >= 0; i -= 4)
            {
                int above = Math.Max(i % (4 * w), i - 16 * w);
                double rim = Math.Max(0, px[i + 3] - px[above + 3]) / 255.0;
                double a = Math.Min(1, rim + px[i] * 0.0031);
                px[i] = (byte)(a * (135 + 0.46 * hue.B));
                px[i + 1] = (byte)(a * (135 + 0.46 * hue.G));
                px[i + 2] = (byte)(a * (95 + 0.60 * hue.R));
                px[i + 3] = (byte)(a * 73);
            }
            BitmapSource image = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            image.Freeze();
            return image;
        }

        // Preloading must never join a pending image build.
        internal HeavenArt ReadyHeaven(SwordTheme theme)
        {
            HeavenArt art;
            lock (_sync) return _heaven.TryGetValue(theme.Key, out art) ? art : null;
        }

        internal HeavenArt Heaven(SwordTheme theme)
        {
            return Cached(_heaven, theme.Key, delegate
            {
                BitmapSource[] giant = Giant(theme.Key);
                BitmapSource returning = Sword(theme.Key, 245);
                BitmapSource valley = Picture("valley"), cliffs = Picture("cliffs");
                if (giant == null || returning == null || valley == null || cliffs == null) return null;
                BitmapSource face = giant[0];
                HeavenArt a = new HeavenArt(), shared = null;
                lock (_sync)
                    foreach (HeavenArt art in _heaven.Values)
                        if (art != null) { shared = art; break; }

                Color white = SwordArrayEffect.White, gold = Color.FromRgb(255, 158, 75);
                Color foe = SwordArrayEffect.FoeFor(theme), prim = theme.RunePrimary;
                Color hot = SwordTrailEngine.LerpColor(foe, white, 0.2);
                // Shared fields hold frozen images, never a reference to the previous theme.
                Task lighting = Task.Factory.StartNew(delegate
                {
                    if (shared == null)
                    {
                        BitmapSource haze = Load(EffectPath("haze"));
                        if (haze == null) return;
                        a.TopLight = ColorMask("heaven_sky.jpg", gold, white, true);
                        a.HorizonLight = ColorMask("heaven_core.jpg", gold, white, true);
                        a.CliffGold = ColorMask("cliffs_light", gold, white, true);
                        a.RockGold = ColorMask("valley_light.jpg", gold, white, true);
                        a.Flame = ColorMask("cloudring_glow", gold, white, true);
                        a.Haze = Reduce(haze, 2, 2);
                    }
                    else
                    {
                        a.TopLight = shared.TopLight; a.HorizonLight = shared.HorizonLight;
                        a.CliffGold = shared.CliffGold; a.RockGold = shared.RockGold;
                        a.Flame = shared.Flame; a.Haze = shared.Haze;
                    }
                    a.CliffFire = ColorMask("cliffs_light", foe, hot, true);
                    a.RockFire = ColorMask("valley_light.jpg", foe, hot, true);
                    a.MistWall = ColorMask("cloudring_glow", foe, hot, true);
                    a.Steam = ColorMask("cloudring_glow", prim, white, true);
                    a.Mist = ColorMask("mist", foe, foe, true);
                });
                Task optics = Task.Factory.StartNew(delegate
                {
                    if (shared == null)
                    {
                        var thunder = Load(EffectPath("thunder"), true);
                        var cracks = Load(EffectPath("cracks"), true);
                        if (thunder == null || cracks == null) return;
                        a.Thunder = Radiance(thunder, false);
                        a.Leader = Leaders(thunder);
                        a.Light = Filament();
                        a.Crack = Radiance(cracks, false); a.WhiteCrack = Radiance(cracks, true);
                        a.Mountains = Slopes(valley, cliffs);
                        a.Wedge = EdgeRamp(false);
                        a.Shade = EdgeRamp(true);
                        a.Sun = HeatMap(Color.FromRgb(116, 31, 12), false, true);
                        a.Star = HeatMap(Color.FromRgb(151, 45, 16), true, true);
                        byte[] solid = new byte[16];
                        for (int i = 0; i < solid.Length; i++) solid[i] = 255;
                        a.Mask = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Pbgra32, null, solid, 8);
                        a.Mask.Freeze();
                    }
                    else
                    {
                        a.Thunder = shared.Thunder; a.Leader = shared.Leader; a.Light = shared.Light;
                        a.Crack = shared.Crack; a.WhiteCrack = shared.WhiteCrack; a.Mountains = shared.Mountains;
                        a.Wedge = shared.Wedge; a.Shade = shared.Shade; a.Mask = shared.Mask;
                        a.Sun = shared.Sun; a.Star = shared.Star;
                    }
                    a.Shadow = Penumbra(face);
                    a.Edge = EdgeProfile(face);
                    a.Slash = Polished(Reduce(face, 2, 2), prim, true);
                    a.ReturnSteel = Polished(returning, prim, false);
                    a.Fire = HeatMap(foe, false, false); a.Jade = HeatMap(prim, false, false);
                });
                a.Furnace = Furnace(foe);
                a.Sky = Picture("heaven.jpg");
                a.Bank = Picture("cloudbank");
                if (a.Bank != null) a.BankRim = CloudRim(a.Bank, prim);
                a.Cloud = Picture("vortex"); a.CloudFire = Tinted("vortex_glow", gold, white);
                if (shared == null)
                {
                    BitmapSource seal = Load(EffectPath("seal"), true);
                    if (seal != null) a.Inscription = Levels(Radiance(seal, false, true));
                }
                else a.Inscription = shared.Inscription;
                a.Gas = Picture("cloudring"); a.Plume = Picture("plume"); a.Rift = Picture("rift");
                if (a.Plume != null) a.Smoke = shared == null ? ColdSmoke(a.Plume) : shared.Smoke;
                a.Cursor = Load(System.IO.Path.Combine("cursors", theme.Key, "cursor_160.png"));
                a.Burst = Picture("burst"); a.Wreck = Picture("wreck");
                if (a.Wreck != null) a.WreckHeat = shared == null ? HotWreck(a.Wreck) : shared.WreckHeat;
                a.Stones = Picture("rubble"); a.Lava = Tinted("rubble_hot", foe, white);
                a.Steel = Levels(Picture("belly_" + theme.Key + ".jpg"), true);
                a.Etching = Levels(Tinted("belly_" + theme.Key + "_glow", gold, white), true);
                a.Bronze = Levels(Picture("orrery")); a.Runes = Levels(Tinted("orrery_glyph", foe, hot));
                a.Spec = Levels(Tinted("orrery_spec", Color.FromRgb(255, 153, 69), Color.FromRgb(255, 218, 149)));
                a.Shell = Levels(Picture("shell"));
                a.ShellHot = Levels(Tinted("shell_hot", foe, hot));
                // Distant swords shrink well below the smallest packed view.
                a.SmallSword = Levels(Sword(theme.Key, 0));
                a.SmallPartner = Levels(Sword(SwordArrayEffect.PartnerKey(theme), 0));
                a.Shield = Tinted("barrier", foe, hot);
                Color wheelGold = SwordArrayEffect.GoldFor(ArrayFormation.MyriadSwords, theme);
                a.Dust = Tinted("core", wheelGold, white);
                a.Rays = Tinted("rays", wheelGold, white);
                a.Ring = Solid("dageng_ring", wheelGold); a.Seal = Tinted("corona", prim, white);
                a.Glint = Tinted("streak", gold, white); a.Dart = Tinted("streak", prim, white);
                a.Ash = Tinted("streak", foe, hot);
                Task.WaitAll(lighting, optics);
                if (a.Sky == null || a.Bank == null || a.Plume == null || a.Cloud == null || a.Gas == null ||
                    a.Burst == null || a.Wreck == null || a.Stones == null || a.Rift == null || a.Cursor == null ||
                    a.Thunder == null || a.Inscription == null || a.Haze == null || a.Steel[0] == null ||
                    a.Bronze[0] == null || a.Shell[0] == null || a.SmallPartner[0] == null || a.CloudFire == null ||
                    a.TopLight == null || a.HorizonLight == null || a.CliffGold == null || a.RockGold == null ||
                    a.Flame == null || a.Mist == null || a.Shield == null || a.Etching[0] == null || a.Runes[0] == null ||
                    a.Spec[0] == null || a.ShellHot[0] == null || a.Lava == null || a.Dust == null || a.Rays == null ||
                    a.Ring == null || a.Seal == null || a.Glint == null || a.Dart == null) return null;
                // Reuse frozen images in first-use order. The valley and cliffs are cheapest to send after 8 s.
                a.Lights = new[] { a.Furnace, a.Sun, a.Fire, a.Jade, a.Star, a.Mist };
                a.Orrery = new[] { a.Shell, a.ShellHot, a.Bronze, a.Runes, a.Spec };
                a.Backdrops = new[] { a.Haze, SwordArrayEffect.Clouds(this, theme), valley, cliffs,
                    a.Gas, a.Plume, a.Shield, a.RockFire, a.CliffFire };
                a.Finale = new[] { a.Seal, a.RockGold, a.CliffGold, a.Thunder, a.Bank, a.Sky, a.BankRim,
                    a.Cloud, a.CloudFire, a.TopLight, a.Steel[0], a.Etching[0], a.Inscription[0],
                    a.HorizonLight, a.Rays, a.Crack, a.Wreck, a.Stones, a.Lava, a.WhiteCrack, a.Burst };
                return a;
            });
        }
    }

    public partial class SwordArrayEffect
    {
        internal static Color FoeFor(SwordTheme theme)
        {
            switch (theme.Key)
            {
                case "chixiao": return Color.FromRgb(90, 170, 255);
                case "zidian": return Color.FromRgb(255, 170, 50);
                case "shuanghua": return Color.FromRgb(255, 96, 40);
                case "xuanyuan": return Color.FromRgb(170, 90, 255);
                default: return Color.FromRgb(255, 84, 40);
            }
        }

        private struct Vec
        {
            public double X, Y, Z;      // x right, y down, z towards the viewer
            public Vec(double x, double y, double z = 0) { X = x; Y = y; Z = z; }
            public static Vec operator +(Vec a, Vec b) { return new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
            public static Vec operator -(Vec a, Vec b) { return new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
            public static Vec operator *(Vec a, double k) { return new Vec(a.X * k, a.Y * k, a.Z * k); }
            public Point Point { get { return new Point(X, Y); } }
            public Vec Normal { get { return new Vec(-Y, X); } }
            public double Length { get { return Math.Sqrt(Dot(this)); } }
            public double Dot(Vec b) { return X * b.X + Y * b.Y + Z * b.Z; }
            public Vec Cross(Vec b) { return new Vec(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
            public Vec Unit() { return this * (1.0 / Math.Max(1e-9, Math.Sqrt(Dot(this)))); }
            /// <summary>Turned about a unit axis.</summary>
            public Vec Turn(Vec axis, double angle)
            {
                double c = Math.Cos(angle), s = Math.Sin(angle);
                return this * c + axis.Cross(this) * s + axis * (axis.Dot(this) * (1.0 - c));
            }
        }

        private const double Tau = 2 * Math.PI, CutAngle = -35 * Math.PI / 180;
        private static readonly Vec Cut = Dir(CutAngle), Upstage = new Vec(0, 0, 1);
        private static readonly double[] Sigils = { 0.655, 0.47, 0.20 };

        private static Vec Dir(double angle) { return new Vec(Math.Cos(angle), Math.Sin(angle)); }
        private static double Mix(double a, double b, double u) { return a + (b - a) * u; }
        private static Vec Mix(Vec a, Vec b, double u) { return a + (b - a) * u; }
        private static double Unit(double t) { return Clamp(t, 0, 1); }
        private static double Frac(double x) { return x - Math.Floor(x); }
        private static double Noise(int seed) { return HashInt(seed * 397 + 4139) / 2147483648.0; }
        private static double Step(double t, double start, double end) { return Smooth((t - start) / (end - start)); }
        private static double Window(double t, double a, double b, double c, double d) { return Step(t, a, b) * (1 - Step(t, c, d)); }
        private static double Square(double x) { return x * x; }

        private struct Lens
        {
            public Vec Centre;
            public double F;
            public Lens(Vec centre, double f) { Centre = centre; F = f; }

            // Depth is measured away from the camera. Local Z points towards it.
            public Vec At(Vec p, double depth)
            {
                return Centre + new Vec(p.X, p.Y) * (F / Math.Max(2, depth - p.Z));
            }
        }

        private ArrayAssets.HeavenArt _art;
        private StripMesh _mesh;
        private Vec _origin, _star, _shake;
        private double _size, _unit, _age, _heat, _clock, _zoom, _push, _pointerSize;
        private Lens _lens;
        private Vec Screen(double x, double y) { return _origin + new Vec(_screenW * x, _screenH * y); }
        private BitmapSource Level(BitmapSource[] levels, double ratio)
        {
            double k = ratio * _pixelScale;
            return levels[k > 0.69 ? 0 : k > 0.34 ? 1 : 2];
        }

        private readonly Vec[] _clipA = new Vec[12], _clipB = new Vec[12];
        private readonly Point[] _polygon = new Point[12], _uvs = new Point[12];
        private int _half;
        private Vec _slide, _basis, _tilt;

        // Clip in sky coordinates before moving the two halves, then in display coordinates.
        private static int Clip(Vec[] src, Vec[] dst, int count, Vec normal, double offset)
        {
            if (count == 0) return 0;
            int n = 0;
            Vec last = src[count - 1];
            double d = last.Dot(normal) - offset;
            for (int i = 0; i < count; i++)
            {
                Vec p = src[i];
                double next = p.Dot(normal) - offset;
                if ((d < 0) != (next < 0)) dst[n++] = Mix(last, p, d / (d - next));
                if (next >= 0) dst[n++] = p;
                last = p; d = next;
            }
            return n;
        }

        private Vec RotateSky(Vec v) { return _basis * v.X + _tilt * v.Y; }
        private Vec Carry(Vec p) { return _star + _slide + RotateSky(p - _star); }

        // A sprite and any pieces cut from it share the same UV frame.
        private void Sheet(Vec centre, Vec right, Vec down, double light = 1, int cols = 1, int rows = 1, int cell = 0, int vertices = 0)
        {
            if (vertices == 0)
            {
                _clipA[0] = centre - right - down; _clipA[1] = centre + right - down;
                _clipA[2] = centre + right + down; _clipA[3] = centre - right + down;
                vertices = 4;
            }
            Vec[] p = _clipA, q = _clipB;
            if (_half != 0)
            {
                Vec n = Cut.Normal * _half;
                vertices = Clip(_clipA, _clipB, vertices, n, n.Dot(_star));
                for (int i = 0; i < vertices; i++) _clipA[i] = Carry(_clipB[i]);
                centre = Carry(centre); right = RotateSky(right); down = RotateSky(down);
            }
            if (_age < 24.25 || _half != 0)
            {
                double pad = Math.Abs(_mesh.Roll) * (_screenH + _screenW);
                vertices = Clip(p, q, vertices, new Vec(1, 0), _origin.X - pad);
                vertices = Clip(q, p, vertices, new Vec(-1, 0), -_origin.X - _screenW - pad);
                vertices = Clip(p, q, vertices, new Vec(0, 1), _origin.Y - pad);
                vertices = Clip(q, p, vertices, new Vec(0, -1), -_origin.Y - _screenH - pad);
            }
            double det = right.X * down.Y - right.Y * down.X;
            if (vertices < 3 || Math.Abs(det) < 0.001) return;
            for (int i = 0; i < vertices; i++)
            {
                Vec d = p[i] - centre;
                double u = 0.5 + 0.5 * (d.X * down.Y - d.Y * down.X) / det;
                double v = 0.5 + 0.5 * (d.Y * right.X - d.X * right.Y) / det;
                _polygon[i] = p[i].Point;
                _uvs[i] = new Point((cell % cols + u) / cols, (cell / cols + v) / rows);
            }
            _mesh.AddPolygon(_polygon, _uvs, vertices, light);
        }

        private void Picture(BitmapSource image, Vec p, Vec x, Vec y, double alpha, double light = 1)
        {
            if (alpha < 0.01) return;
            _mesh.BeginBatch(image, alpha);
            Sheet(p, x, y, light);
            _mesh.EndBatch();
        }

        private void Glow(BitmapSource image, Vec p, double radius, double alpha, double flat = 1, double angle = 0)
        {
            if (radius < 0.5 || alpha < 0.01) return;
            Vec x = Dir(angle) * radius;
            if (image == _art.Sun || image == _art.Star || image == _art.Fire || image == _art.Jade)
            {
                double heat = Unit(alpha);
                x *= Math.Pow(heat, 0.39);
                _mesh.BeginBatch(image, Math.Min(1, heat * 16));
                Sheet(p, x, x.Normal * flat, 1, 4, 4, Math.Max(0, (int)Math.Round(heat * 16) - 1));
                _mesh.EndBatch();
            }
            else Picture(image, p, x, x.Normal * flat, alpha);
        }

        private void Row(bool first, Vec p, Vec side, double u, double light = 1)
        {
            _mesh.AddRow(first, p.X, p.Y, side.X, side.Y, new Point(u, 0), new Point(u, 1), light);
        }

        private void Ray(Vec a, Vec b, double halfWidth, double light = 1, double tail = 0.03)
        {
            if (halfWidth < 0.1) return;
            Vec side = (b - a).Normal.Unit() * halfWidth;
            double energy = Math.Min(1, halfWidth * _pixelScale * 0.224);
            side *= 1 / Math.Max(energy, 0.01);
            Row(true, a, side * (tail < 0.1 ? 0.38 : 0.002), tail, light * energy * 0.53);
            Row(false, Mix(a, b, 0.77), side, 0.915, light * energy);
            Row(false, b, side * 0.016, 0.56, light * energy);
        }

        // One column is 512 by 1536. Short discharges use the lower part of the bolt.
        private void Thunder(Vec start, Vec end, double width, int channel, double alpha, double core = 0, double taper = 1)
        {
            double length = (end - start).Length;
            if (alpha < 0.01 || length < 2) return;
            double half = Clamp(Math.Abs(width), length / 6, length / 3.9);
            Vec side = (end - start).Normal.Unit() * (Math.Sign(width) * half);
            double fraction = length / (6 * half);
            _mesh.BeginBatch(_art.Thunder, alpha);
            for (int i = 0; i <= 3; i++)
            {
                double t = i == 0 ? 0 : i == 1 ? 0.073 : i == 2 ? 0.97 : 1;
                Vec p = Mix(start, end, t);
                double v = 1 - (1 - t) * fraction;
                _mesh.AddRow(i == 0, p.X, p.Y, side.X, side.Y,
                    new Point((channel + 0.001) * 0.25, v), new Point((channel + 0.999) * 0.25, v), i == 0 || i == 3 ? 0 : 1);
            }
            _mesh.EndBatch();
            if (core <= 0 || alpha < 0.08) return;
            int count = Math.Max(26, (int)(148 * length / _size));
            _mesh.BeginBatch(_art.Light, 1);
            for (int j = 0; j <= count; j++)
            {
                double t = j / (double)count, v = 1 - fraction * (1 - t);
                int row = (int)(v * (_art.Thunder.PixelHeight - 1));
                Vec p = Mix(start, end, t) + side * _art.Leader[channel, row];
                double radius = core * Mix(1, taper, t) * (2.65 + Noise(row) * 1.03) * (0.88 + 0.12 * Math.Sin(v * 34));
                double heat = Unit(alpha);
                Row(j == 0, p, side.Unit() * (radius * (0.66 + 0.34 * heat) * Window(t, 0, 0.065, 0.961, 1)),
                    heat * (0.94 + (j % 2) * 0.052));
            }
            _mesh.EndBatch();
        }

        // A jagged leader with smooth motion between successive discharges.
        private void Bolt(Vec a, Vec b, double width, double endWidth, int seed, double strength)
        {
            if (strength < 0.02) return;
            Vec n = (b - a).Normal.Unit();
            double span = Math.Min(_size, (a - b).Length);
            int count = Math.Max(17, (int)(span * 86 / _size));
            _mesh.BeginBatch(_art.Light, 1);
            for (int j = 0; j <= count; j++)
            {
                double t = j / (double)count, wave = Math.Sin(Math.PI * t);
                double sway = 0.035 * Math.Sin(t * 15 + seed) + 0.016 * Math.Sin(t * 38 - seed);
                double wiggle = 0.055 * (Noise(j + seed) - 0.5) + 0.018 * (Noise(seed + j / 3) - 0.5);
                Vec p = Mix(a, b, t) + n * (span * (sway * wave + wiggle * Math.Min(1, wave * 4)));
                double size = Mix(width, endWidth, t) * (2.6 + 1.3 * Noise(j + seed + 43));
                Row(j == 0, p, n * (size * Window(t, 0, 0.071, 0.937, 1)), Unit(strength) * (0.86 + 0.13 * (j & 1)));
            }
            _mesh.EndBatch();
        }

        private void CloudWall(Vec p, double radius, double flat, double angle, double age, double power, BitmapSource light, int half = 0)
        {
            if (age < 0 || age >= 1 || power < 0.01) return;
            double u = Unit(age), swell = 1 - Math.Pow(1 - u, 3.25);
            double width = 0.409 - 0.106 * swell + 0.025 * Math.Sin(u * 13);
            Vec x = Dir(angle) * (radius * (0.048 + 0.952 * swell)), y = x.Normal * flat;
            double alpha = power * (1 - Step(u, 0.09, 1));
            bool shock = _age >= BurstAt;
            // A reversed strip fills the three gaps in the cloud texture.
            for (int pass = shock ? -1 : 0; pass < 2; pass++)
            {
                double glow = light == _art.Steam ? 1 - Step(u, 0.065, 0.246) : 1 - 0.66 * u;
                if (shock) glow *= 0.58;
                if (pass == 1 && glow < 0.01) continue;
                _mesh.BeginBatch(pass <= 0 ? _art.Gas : light, alpha * (pass <= 0 ? 0.94 : glow));
                int begin = half < 0 ? 64 : 0;
                int end = half > 0 ? 64 : 128;
                for (int j = begin; j <= end + (pass < 0 ? 1 : 0); j++)
                {
                    // Duplicate the seam so UV interpolation never runs across the atlas.
                    bool wrapped = pass < 0 && j > 91;
                    int i = wrapped ? j - 1 : j;
                    double f = i / 128.0, a = Tau * f + (half == 0 ? 0.31 * u : 0);
                    double s = pass < 0 ? (91 - i) / 128.0 + (wrapped ? 1 : 0) : f;
                    double billow = Math.Sin(11 * a - u * 6) * 0.036 + 0.062 * Math.Sin(a * 4 + 7 * u) + 0.045 * Noise(i % 128);
                    Vec d = x * Math.Cos(a) + y * Math.Sin(a);
                    double outside = 1 + billow * (0.32 + 0.47 * u);
                    double thin = 1 - (shock ? 0.09 : 1) * Step(u, 0.28, 0.90) * Step(billow, -0.03, 0.11);
                    if (pass < 0)
                    {
                        outside -= width * thin * 0.035;
                        thin *= 0.93;
                    }
                    double lit = pass <= 0 ? 0.83 + 0.095 * Math.Cos(a) : 0.9;
                    Vec outer = p + d * outside, inner = p + d * (outside - width * thin);
                    _mesh.Pair(i == begin || (wrapped && j == 92), outer.Point, inner.Point,
                        new Point(s, 0), new Point(s, 1), lit, lit + 0.1);
                }
                _mesh.EndBatch();
            }
        }

        // Feather the moving crack front. An opaque radial crop would cut off live branches.
        private void Fractures(Vec centre, double radius, double angle, double extent, double alpha)
        {
            double feather = Math.Min(0.115, extent);
            for (int layer = 0; layer < 9; layer++)
            {
                double hi = extent - feather * (1 - layer * 0.125);
                double lo = layer == 0 ? 0 : hi - feather * 0.125;
                if (hi <= lo) continue;
                _mesh.BeginBatch(_art.Crack, alpha * (1 - Step(layer, 0.61, 8.46)));
                for (int i = 0; i <= 64; i++)
                {
                    Vec d = Dir(Tau * i / 64), uv = Dir(Tau * i / 64 - angle) * 0.5;
                    Vec mid = new Vec(0.5, 0.5);
                    _mesh.Pair(i == 0, (centre + d * (radius * hi)).Point, (centre + d * (radius * lo)).Point,
                        (mid + uv * hi).Point, (mid + uv * lo).Point, 1, 1);
                }
                _mesh.EndBatch();
            }
        }

        private class Facet
        {
            public Vec Centre, Axis, Mid, Normal;
            public int Cell, Id;
            public double Speed;
            public Vec[] Corner, Rotated;
            public Point[] UV;
        }

        private readonly Facet[] _plates = StarShell();

        // Dual of a subdivided icosahedron. Each triangle centre belongs to three plates.
        private static Facet[] StarShell()
        {
            double g = (1 + Math.Sqrt(5)) / 2;
            List<Vec> v = new List<Vec>();
            for (int i = 0; i < 12; i++)
            {
                double one = (i & 1) == 0 ? 1 : -1, big = (i & 2) == 0 ? g : -g;
                v.Add((i < 4 ? new Vec(0, one, big) : i < 8 ? new Vec(one, big, 0) : new Vec(big, 0, one)).Unit());
            }
            for (int i = 0; i < 12; i++)
                for (int j = 0; j < i; j++)
                    if (v[i].Dot(v[j]) > 0.4) v.Add((v[i] + v[j]).Unit());

            Facet[] plates = new Facet[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                Vec n = v[i], x = (Math.Abs(n.Z) < 0.96 ? Upstage : Cut).Cross(n).Unit(), y = n.Cross(x);
                List<Vec> corners = new List<Vec>();
                for (int j = 0; j < v.Count; j++)
                {
                    if (j == i || n.Dot(v[j]) < 0.8) continue;
                    for (int k = 0; k < j; k++)
                        if (k != i && n.Dot(v[k]) > 0.8 && v[j].Dot(v[k]) > 0.8)
                            corners.Add((n + v[j] + v[k]).Unit());
                }
                corners.Sort(delegate(Vec a, Vec b) {
                    return Math.Atan2(a.Dot(y), a.Dot(x)).CompareTo(Math.Atan2(b.Dot(y), b.Dot(x)));
                });
                int count = corners.Count;
                Facet f = plates[i] = new Facet();
                f.Centre = n; f.Id = i; f.Cell = count == 5 ? 3 : HashInt(i * 413) % 3;
                f.Speed = 0.47 + Noise(i * 17 + 6) * 0.86;
                f.Axis = (x + y * (Noise(i + 9) - 0.5) * 2 + n * 0.43).Unit();
                f.Rotated = new Vec[count]; f.Corner = corners.ToArray(); f.UV = new Point[count];
                for (int j = 0; j < count; j++)
                {
                    Vec uv = Dir(Tau * j / count - Math.PI / 2) * 121.5;
                    f.UV[j] = new Point((128 + f.Cell * 256 + uv.X) / 1024, (128 + uv.Y) / 320);
                }
            }
            return plates;
        }

        private Vec Metal(Vec p)
        {
            return _star + new Vec(p.X, p.Y) * (_unit * 11 / Math.Max(1.5, 11 - p.Z));
        }

        private static int ByDepth(Facet a, Facet b)
        {
            int order = a.Mid.Z.CompareTo(b.Mid.Z);
            return order == 0 ? a.Id.CompareTo(b.Id) : order;
        }

        private double BlastTime()
        {
            double t = Math.Max(0, _age - BurstAt);
            double ramp = Clamp(t - 0.19, 0, 0.16);
            return Math.Min(0.35, t) - 2.75 * ramp * ramp + 0.12 * Math.Max(0, t - 0.35);
        }

        private static double Charge(double t)
        {
            return Window(t, 13.19, 13.385, 13.395, 13.465) - 0.42 * Window(t, 13.385, 13.45, 13.49, 13.81);
        }

        private void Shell(double alpha, bool silhouette)
        {
            double time = Math.Min(_age, 22.20), dt = BlastTime() * Step(_age, 22.446, 22.55);
            double turn = 0.28 * (Math.Min(time, 20.1) - ChaseAt) + 0.19 * Step(time, 20.1, 20.55);
            double stress = 0, charge = Charge(time);
            for (int k = 0; k < 3; k++) stress += Step(time, Release(k) + 0.078, Release(k) + 0.18);
            Vec axis = new Vec(0.24, 0.91, 0.34).Unit();
            double scatter = Math.Max(0, _age - 22.895);
            double vent = Window(time, 13.448, 13.51, 13.571, 13.724);
            foreach (Facet f in _plates)
            {
                Vec pole = f.Centre.Turn(axis, turn);
                double speed = f.Speed, reach = dt * (4.6 + 14.5 * speed * speed);
                double shift = stress * (0.026 + 0.059 * Noise(f.Id + 129)) + 0.105 * charge;
                // The pressure opens the seams before the plates settle back into place.
                shift += 0.129 * vent * Unit(pole.Z);
                f.Mid = pole * (1 + shift + reach);
                f.Mid += new Vec(f.Axis.X * reach * 0.56, 3.4 * dt * dt + (f.Axis.Y * 0.41 - 0.39) * reach
                    + 366 * scatter * scatter, (speed - 0.44) * reach * 0.67);
                double spin = 10 * speed * dt + stress * 0.094 * Math.Sin(time * 24 + 14 * speed);
                f.Normal = pole.Turn(f.Axis, spin);
                for (int i = 0; i < f.Corner.Length; i++)
                    f.Rotated[i] = f.Mid + (f.Corner[i] - f.Centre).Turn(axis, turn).Turn(f.Axis, spin) * (0.938 - 0.106 * Noise(f.Id + 214));
            }
            Array.Sort(_plates, ByDepth);
            if (dt < 0.105 && !silhouette)
            {
                double breath = Step(_age, 11.56, 11.95) - 0.94 * Window(_age, 22.19, 22.298, 22.449, 22.492);
                Glow(_art.Fire, _star, _unit * 3.25, alpha * 0.56 * breath);
                Glow(_art.Fire, _star, _unit * 2.13, alpha * 0.81 * breath);
                double r = _unit * (0.98 + 0.061 * stress + 0.096 * charge + vent * 0.05) * (1 - Step(dt, 0.035, 0.105));
                Picture(_art.Furnace, _star, new Vec(r, 0), new Vec(0, r), 1, breath);
                if (_age < 11.95) Glow(_art.Sun, _star, 2.31 * r, 0.31 * (1 - breath));
            }
            for (int pass = 0; pass <= (silhouette ? 0 : 1); pass++)
            {
                double glow = (0.19 + 0.38 * Step(_age, 11.24, 11.94) + 0.43 * _heat + 0.16 * stress + 0.41 * charge) * (1 - Step(dt, 0.02, 0.32));
                if (pass == 1 && glow < 0.02) break;
                _mesh.BeginBatch(Level(pass == 0 ? _art.Shell : _art.ShellHot, _unit / 385), alpha * (pass == 0 ? 1 : glow));
                foreach (Facet f in _plates)
                {
                    if ((dt == 0 && f.Mid.Z < 0.025) || f.Mid.Z > 10) continue;
                    Vec n = f.Normal, down = n * -0.105, toEye = Upstage * 11 - f.Mid;
                    bool back = n.Dot(toEye) < 0;
                    double light = silhouette ? 0 : pass == 0 ? (1 - Step(f.Mid.Z, 2, 7) * 0.81) * (1 - 0.65 * Step(scatter, 0, 0.174)) : 1;
                    int count = f.Corner.Length;
                    for (int j = 0; j < count; j++)
                    {
                        Vec p = f.Rotated[j], q = f.Rotated[(j + 1) % count];
                        _polygon[j] = Metal(back ? p + down : p).Point;
                        Vec side = (q - p).Cross(n).Unit();
                        if (side.Dot(toEye) <= 0) continue;
                        double u = f.Cell * 0.25;
                        double lit = light * (pass == 0 ? 0.18 + 0.77 * Unit(-side.Dot(f.Mid.Unit())) : 1);
                        _mesh.Pair(true, Metal(p).Point, Metal(p + down).Point, new Point(u, 0.806), new Point(u, 0.994), lit, lit);
                        _mesh.Pair(false, Metal(q).Point, Metal(q + down).Point, new Point(u + 0.249, 0.806), new Point(u + 0.249, 0.994), lit, lit);
                    }
                    if (pass == 0) light *= 0.22 + 0.39 * Unit(n.Dot(new Vec(-0.58, -0.56, 0.56))) + 0.36 * _heat + 0.26 * Unit(n.Y);
                    _mesh.AddPolygon(_polygon, f.UV, count, light);
                }
                _mesh.EndBatch();
            }
            if (dt == 0 && !silhouette)
                Glow(_art.Fire, _star, _unit * 1.25, alpha * (0.055 + 0.23 * _heat));
        }

        private static readonly double[] Inner = { 1.98, 1.58, 1.27, 2.65 };
        private static readonly double[] Outer = { 2.55, 1.92, 1.53, 2.72 };
        private static readonly int[] RowStart = { 0, 160, 256, 432 }, RowEnd = { 160, 256, 336, 480 };

        private struct Sector
        {
            public Vec X, Y, Z, Origin;
            public double A, B, Depth, Fly, Light;
            public int Ring;
            public Vec Radius(double a) { return X * Math.Cos(a) + Y * Math.Sin(a); }
        }

        private readonly List<Sector> _bands = new List<Sector>(48);
        private static int ByDepth(Sector a, Sector b) { return a.Depth.CompareTo(b.Depth); }
        private static double Release(int k) { return 21.35 + k * 0.30; }
        private static double LockAt(int k) { return 20.24 + 0.1 * k; }

        private void SetBands()
        {
            _bands.Clear();
            for (int k = 0; k < 4; k++)
            {
                double time = Math.Min(_age, 22.20);
                double fly = Math.Max(0, time - Release(k) - 0.101) + BlastTime();
                if (k == 3)
                {
                    if (time >= 20.47) continue;
                    fly = 0;
                }
                if (fly > 0.96) continue;
                double tick = Math.Min(time, Release(k) + 0.101) - 12.4;
                double lockIn = Square(Step(time, 20.02 + k * 0.067, LockAt(k)));
                double kick = 0;
                for (int j = 0; j < 3; j++)
                    kick += 0.062 * Step(time - Release(j), 0.085, 0.16) + 0.13 * Pulse(time, Release(j) + 0.11, 0.14);
                double roll = k == 3 ? -0.42 : (k == 0 ? 0.23 : k == 1 ? -0.94 : 0.91) + 0.19 * Math.Sin(tick * 0.94 + k);
                double tilt = k == 3 ? 1.18 : 1.08 + 0.245 * Math.Sin(tick * (0.86 + k * 0.19) + k * 2.4);
                tilt *= 1 - lockIn;
                tilt += 0.087 * Pulse(time, ImpactAt, 0.21) + kick - 0.027 * Pulse(time, LockAt(k), 0.087);
                Vec x = Dir(roll), y = x.Normal * Math.Cos(tilt) + Upstage * Math.Sin(tilt);
                double spin = k == 3 ? 0 : (k == 1 ? -1 : 1) * (0.31 * tick + 0.17 * k + 0.32 * lockIn + 1.7 * Step(time, 13.20, 13.65));
                int pieces = k == 0 ? 12 : k == 1 ? 10 : 8;
                double prev = 0;
                for (int j = 0; j < pieces; j++)
                {
                    int seed = k * 413 + j * 31;
                    Sector s = new Sector();
                    s.Ring = k; s.Fly = fly;
                    s.A = prev;
                    s.B = prev = Tau * (j + 1 + ((j + 1) % (pieces / 2) == 0 ? 0 : (Noise(seed + 13) - 0.5) * 0.52)) / pieces;
                    s.X = x * Math.Cos(spin) + y * Math.Sin(spin);
                    s.Y = y * Math.Cos(spin) - x * Math.Sin(spin);
                    Vec r = s.Radius(0.5 * (s.A + s.B)), centre = r * (0.5 * (Inner[k] + Outer[k]));
                    s.Light = 1;
                    if (k == 3)
                    {
                        double fold = 1 - Step(time, 20.09, 20.47);
                        s.X = s.X * fold; s.Y = s.Y * fold;
                    }
                    if (fly > 0)
                    {
                        double speed = 3.1 + 7.7 * Noise(seed + 9);
                        Vec axis = new Vec(Noise(seed) - 0.5, Noise(seed + 1) - 0.5, 0.31 - Noise(seed + 2) * 0.44).Unit();
                        double spinOut = (4 + 6 * Noise(seed + 4)) * fly;
                        s.X = s.X.Turn(axis, spinOut); s.Y = s.Y.Turn(axis, spinOut);
                        Vec v = r * speed + r.Normal * (Noise(seed + 5) - 0.5) * 2.7;
                        v.Z = j % 4 == 0 ? 18 + 11 * Noise(seed + 3) : -2.0 + 13.0 * Noise(seed + 6);
                        Vec travel = v * fly + new Vec(0, 3.2 * fly * fly + 322 * Square(Math.Max(0, _age - 22.98)));
                        if (centre.Z + travel.Z > 10) continue;
                        s.Origin = centre + travel - centre.Turn(axis, spinOut);
                        centre += travel;
                        s.Light = 1 - Step(fly, 0.03, 0.4) * Unit(0.14 + 0.12 * centre.Z);
                    }
                    s.Z = s.X.Cross(s.Y);
                    if (s.Z.Dot(Upstage * 11 - centre) < 0) s.Z = s.Z * -1;
                    s.Depth = centre.Z;
                    _bands.Add(s);
                }
            }
            _bands.Sort(ByDepth);
        }

        private Vec _lamp;
        private double _power;

        // The inner wall sees the star. Grazing sunlight reaches the opposite edge.
        private double BronzeLight(Vec p, Vec n, Vec dir, int pass, double flash, Sector s)
        {
            if (pass == 3) return 0;
            if (_age >= 21 && _age < 22.2) flash *= 0.55;
            double inv = 1 / Math.Max(0.55, p.Dot(p));
            double core = (0.46 + 1.35 * Unit(-n.Dot(p) * Math.Sqrt(inv))) * inv;
            if (pass == 1)
                return (0.18 + core * 1.2 + _heat * 0.37 + flash + 0.21 * Unit(n.Z)) * (1 - Step(s.Fly, 0, 0.51));
            double rim = Unit(0.24 * n.X + 0.89 * n.Y - 0.38 * n.Z);
            double sun = (0.08 + 0.92 * Unit(0.38 + 0.4 * dir.Y)) * rim;
            Vec l = _lamp - p;
            double square = 0.35 + l.Dot(l);
            double hit = _power * (0.26 + 1.3 * Unit(n.Dot(l) / Math.Sqrt(square))) * 3.6 / square;
            if (s.Fly > 0) hit += Unit(n.Dot(l) / Math.Sqrt(square)) * (1 - Step(s.Fly, 0.09, 0.42)) * (_age < BurstAt ? 0.97 : 1.62);
            double facing = Unit(n.Z);
            if (_age < 20.1) hit += _power * Unit(-dir.X - 0.15) * 0.95;
            double level = 0.116 + 0.223 * facing + 0.13 * Unit(0.5 - dir.X * 0.5) + 0.16 * dir.Z;
            if (pass == 2)
            {
                double phase = 0.76 * Math.Sin(s.Ring * 1.2 + _age * 1.76);
                double sweep = Square(Unit(1 - 14 * Square(dir.X * 0.82 + dir.Y * 0.57 - phase)));
                return (0.52 * sweep + 0.34 * sun + hit * 0.54 + 0.18 * flash) * s.Light;
            }
            return (level + sun * 0.68 + core * 0.48 + hit + flash * 0.15) * s.Light;
        }

        // Engraving runs twice around the rim. Each break is a rigid piece with its own pivot.
        private void BronzeArc(Sector s, int pass)
        {
            int k = s.Ring;
            double half = 0.085 - 0.01 * k;
            Vec front = s.Z * half;
            double start = Math.Floor((s.A + s.B) / Tau);
            double flash = Pulse(_age, LockAt(k), 0.16) + Pulse(_age, Release(k) + 0.04, 0.2);
            int steps = Math.Max(8, (int)Math.Ceiling((s.B - s.A) * (_age < 18.3 ? 99 : 128) / Tau));
            for (int face = 0; face <= (k == 3 || pass == 1 ? 0 : 1); face++)
            {
                bool opened = false, outside = false;
                for (int i = 0; i < steps; i++)
                {
                    double a = Mix(s.A, s.B, (i + 0.5) / steps);
                    bool outer = face == 1 && s.Radius(a).Dot(Upstage * 11 - s.Origin) > Outer[k];
                    if (face == 1 && outer != outside) opened = false;
                    outside = outer;
                    for (int j = opened ? 1 : 0; j < 2; j++)
                    {
                        double angle = Mix(s.A, s.B, (i + j) / (double)steps);
                        Vec dir = s.Radius(angle);
                        double u = Clamp(angle / Math.PI - start, 0.0003, 0.9997);
                        Vec p = s.Origin + dir * Outer[k] + front;
                        Vec q = s.Origin + dir * Inner[k] + front;
                        int row = RowStart[k], end = RowEnd[k];
                        if (face == 1)
                        {
                            p = outer ? p : q; q = p - front * 2;
                            row = outer ? 336 : 384; end = row + 48;
                        }
                        Vec n = face == 0 ? s.Z : (outer ? dir : dir * -1);
                        double left = BronzeLight(p, n, dir, pass, flash, s);
                        double right = BronzeLight(q, n, dir, pass, flash, s);
                        _mesh.Pair(!opened, Metal(p).Point, Metal(q).Point,
                            new Point(u, (row + 1.5) / 512), new Point(u, (end - 1.5) / 512), left, right);
                        opened = true;
                    }
                }
            }
        }

        // Map the exposed lava on the right-hand wreck to both dimensions of the cut.
        private void BrokenEnds(Sector s, bool silhouette)
        {
            Vec front = s.Z * (0.085 - 0.01 * s.Ring);
            for (int side = 0; side < 2; side++)
            {
                double angle = side == 0 ? s.A : s.B;
                Vec normal = s.Radius(angle + (side == 0 ? -1 : 1) * Math.PI / 2);
                if (normal.Dot(Upstage * 11 - s.Origin) <= 0) continue;
                double heat = silhouette ? 0 : 1 - Step(s.Fly, 0.11, 0.71) * 0.83;
                for (int j = 0; j <= 1; j++)
                {
                    Vec p = s.Origin + s.Radius(angle) * (j == 0 ? Inner[s.Ring] : Outer[s.Ring]);
                    double u = j == side ? 0.81 : 0.966, v = j == side ? 0.714 : 0.613;
                    _mesh.Pair(j == 0, Metal(p + front).Point, Metal(p - front).Point,
                        new Point(u, v), new Point(u + 0.011, v + 0.096), heat, heat);
                }
            }
        }

        private void Rims(int layer, double alpha, bool silhouette)
        {
            if (alpha < 0.01) return;
            double ratio = _unit / 335;
            // Finish the lettering on each ring before laying the next ring over it.
            for (int k = 3; k >= 0; k--)
            {
                for (int pass = silhouette ? 3 : 0; pass <= (silhouette ? 3 : 2); pass++)
                {
                    bool open = false;
                    foreach (Sector s in _bands)
                    {
                        if (s.Ring != k) continue;
                        int plane = s.Depth < 0 ? -1 : s.Fly > 0.05 ? 1 : 0;
                        if (plane != layer) continue;
                        if (!open)
                        {
                            BitmapSource[] tex = pass == 1 ? _art.Runes : pass == 2 ? _art.Spec : _art.Bronze;
                            _mesh.BeginBatch(Level(tex, ratio), alpha);
                            open = true;
                        }
                        BronzeArc(s, pass);
                    }
                    if (open) _mesh.EndBatch();
                }
                if (_age < 21.45 || k == 3) continue;
                _mesh.BeginBatch(silhouette ? _art.Mask : _art.Wreck, 1);
                foreach (Sector s in _bands)
                {
                    if (s.Ring != k || s.Fly <= 0) continue;
                    if ((s.Depth < 0 ? -1 : s.Fly > 0.05 ? 1 : 0) == layer) BrokenEnds(s, silhouette);
                }
                _mesh.EndBatch();
            }
        }

        private void Orrery(double alpha)
        {
            if (alpha < 0.01) return;
            SetBands();
            Glow(_art.Mist, _star, _unit * 4.6, alpha * (0.135 + 0.073 * _heat));
            Rims(-1, alpha, false);
            Shell(alpha, false);
            Rims(0, alpha, false);
            Glow(_art.Fire, _star, _unit * 2.45, alpha * (0.045 + 0.095 * _heat));
        }

        // Pause the scene, then repay the delay before the next cue. Sparks keep wall time.
        private static double Hold(double t, double at, double duration)
        {
            double elapsed = t - at;
            if (elapsed < 0 || elapsed >= 0.225) return t;
            if (elapsed <= duration) return at;
            return t - duration * (1 - Step(elapsed, duration, 0.225));
        }

        // One texture per time slot, even when frames are skipped or displays have different scales.
        private void PreloadValley(StripMesh mesh, ArrayAssets.HeavenArt art, double age)
        {
            if (art == null) return;
            if (age < 6)
                mesh.Preload(art.Lights[(int)((age - 4.5) * 4)]);
            else if (age < 7.25)
            {
                int i = (int)((age - 6) * 4);
                double unit = Math.Min(_screenH, 0.62 * _screenW) * 0.174 * 0.93;
                mesh.Preload(Level(art.Orrery[i], unit / (i < 2 ? 385 : 335)));
            }
            else
            {
                int i = (int)((age - 7.25) * art.Backdrops.Length / (ChaseAt - 7.25));
                if (i < art.Backdrops.Length) mesh.Preload(art.Backdrops[i]);
            }
        }

        private void HeavenFrame(EffectLayers layers, ArrayAssets assets, double t, double originX, double originY,
            double scaleX, double scaleY, double width, double height)
        {
            layers.Back.Clear(); layers.ArrayFront.Clear();
            _origin = new Vec((CenterX - _monW * 0.5 - originX) * scaleX, (CenterY - _monH * 0.5 - originY) * scaleY);
            bool here = _origin.X < width - 0.01 && _origin.X + _screenW > 0.01 &&
                _origin.Y < height - 0.01 && _origin.Y + _screenH > 0.01;
            _mesh = layers.Swords;
            RecordPointer(t);
            if (!here && t >= 23.90 && t < 24.25) { _mesh.Clear(); return; }
            _mesh.Begin(width, height);
            _half = 0;
            _clock = t;
            t = Hold(Hold(t, 13.45, 1.0 / 30), ImpactAt, 2.0 / 30);
            for (int k = 0; k < 3; k++) t = Hold(t, Release(k) + 0.075, 0.042);
            _age = t;
            _zoom = 1;
            _push = 0;
            Vec impulse = new Vec(0, 0);
            _size = Math.Min(_screenH, 0.62 * _screenW);
            _heat = 0;
            _lamp = new Vec(-0.4, -0.35, 1.1);
            _power = 0;
            double kick = 0.017 * Pulse(t, 18.42, 0.31) + 0.027 * Pulse(t, 13.45, 0.38) + 0.007 * Pulse(t, 23.20, 0.109) + 0.019 * Pulse(t, ImpactAt, 0.35) + 0.009 * Window(t, 20.55, 20.965, 21, 21.16);
            // Hold the cut still between the thrust and the detonation.
            kick += 0.018 * Pulse(t, BurstAt, 0.34) * (1 - Window(t, 22.34, 22.36, 22.446, 22.502));
            for (int k = 0; k < 3; k++)
            {
                double since = t - Release(k);
                _zoom += (0.05 + 0.01 * k) * Step(since, 0.084, 0.157) + 0.012 * Window(since, 0.084, 0.14, 0.145, 0.243);
                double bang = Pulse(since, 0.102, 0.21);
                kick += 0.0045 * Pulse(t, LockAt(k), 0.09);
                kick += (0.0028 + 0.0009 * k) * bang;
                double bolt = t - (18.85 + 0.35 * k);
                _push += (0.05 + 0.01 * k) * (0.78 * Step(bolt, 0.012, 0.129) + 0.22 * Step(bolt, 0.028, 0.35));
                if (bolt >= 0 && bolt < 0.079)
                    impulse += new Vec(k == 1 ? -0.56 : 0.56, 1) * ((0.013 + k * 0.003) * Math.Cos(bolt * 94) * (1 - Step(bolt, 0.026, 0.079)));
                _mesh.Roll += (k == 1 ? -1 : 1) * (0.032 * Window(since, 0.075, 0.138, 0.139, 0.22)
                    - 0.006 * Window(since, 0.21, 0.245, 0.249, 0.30));
                // Each break feeds the next. Only the recoil falls away between strikes.
                if (t < 22.2) _heat += 0.276 * Step(since, -0.028, 0.046) + 0.057 * bang;
            }
            _shake = new Vec(Math.Sin(t * 53) + 0.22 * Math.Sin(33 * t), Math.Cos(t * 49)) * (_size * kick);
            _shake += impulse * _size;
            _push *= 1 - Step(t, 19.994, 20.38);
            double pan = Step(t, 20.01, 20.53);
            _star = Screen(Mix(0.745, 0.60, pan) + 0.103 * _push, Mix(0.461, 0.45, pan)) + _shake;
            if (t >= 18.30 && t < 18.84)
                _star.Y += (0.311 * _screenH + 0.237 * _size) * Math.Pow(Unit((18.84 - t) / 0.38), 2.36);
            _mesh.Pivot = _star.Point;
            _unit = _size * Mix(0.131, 0.175, pan) * _zoom * (1 + 0.57 * _push);
            _lens = new Lens(_star, 0.9 * _size * _zoom);
            if (here)
            {
                if (t < 11.51)
                    using (DrawingContext dc = layers.ArrayFront.Open())
                        DrawPetals(dc, assets, t, 1 - Step(t, ChaseAt, 11.51));
                if (t < 18.3)
                {
                    Valley(assets);
                    if (t >= 12.4 && t < 17.4)
                        _mesh.Preload(_art.Finale[(int)((t - 12.4) * _art.Finale.Length / 5)]);
                }
                else if (t < 22.2) Firmament(assets);
                else if (t < BurstAt) Freeze();
                else if (t < 24.5) OpenSky();
                if (t > 18.155 && t < 18.365) Banks();
                if (t >= 22.62 && t < 24.52) Scar();
            }
            else if (t < 23.90)
            {
                if (t < 11.90 || (t >= 13.45 && t < 13.96)) Valley(assets, true);
                using (DrawingContext dc = layers.Back.Open()) SideLight(dc, width, height);
            }
            if (t >= 24.25)
            {
                Vec pointer = _history[_history.Count - 1].Position;
                Return(new Vec((pointer.X - originX) * scaleX, (pointer.Y - originY) * scaleY), _pointerSize * scaleX);
            }
        }

        // The painted horizon stays registered to both relighting passes throughout the dolly.
        private void Skyline(double sun, double impact, double light, out Vec p, out Vec right, out Vec down)
        {
            double pan = Step(_age, 20.01, 20.53), rise = Step(_age, 18.25, 18.51);
            double width = Math.Max(1.09 * _screenW, 1.77 * _screenH);
            double horizon = (0.736 + 0.064 * (1 - rise) + 0.028 * pan) * _screenH;
            p = Screen(0.5, 0) + new Vec(width * (0.023 - pan * 0.05), horizon - 0.075 * width) + _shake * 0.18;
            p = _star + (p - _star) * _zoom;
            width *= _zoom * (1 + 0.24 * _push + 1.6 * Math.Abs(_mesh.Roll));
            right = new Vec(0.5 * width, 0); down = new Vec(0, 0.375 * width);
            Picture(_art.Sky, p, right, down, 1, light);
            Picture(_art.TopLight, p, right, down, sun);
            Picture(_art.HorizonLight, p, right, down, impact);
        }

        private void ForeCloud(double light, double pressure)
        {
            double w = Math.Max(1.35 * _screenW, 2.7 * _screenH) * (1 + 1.23 * _push);
            double phase = Math.Min(_age, BurstAt) - 18.3 + BlastTime();
            double lift = 1 - Step(_age, 20.0, 20.4);
            double h = Mix(0.3125 * w, 0.49 * _screenH, lift);
            Vec p = Screen(0.5, 0.694 + 0.27 * pressure + 0.076 * Window(_age, 18.62, 19.03, 19.96, 20.36)) + _shake + new Vec(w * (0.09 - 0.038 * phase), h * 0.5);
            double part = Window(_age, 18.38, 18.57, 18.61, 19.17);
            double shine = Window(_age, 18.308, 18.401, 18.462, 18.585);
            if (part + shine == 0)
            {
                Picture(_art.Bank, p, new Vec(w * 0.5, 0), new Vec(0, h * 0.5), 0.91 + 0.09 * lift, light);
                return;
            }
            for (int pass = 0; pass < (shine > 0 ? 2 : 1); pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Bank : _art.BankRim, pass == 0 ? 1 : shine);
                for (int i = 0; i <= 88; i++)
                {
                    double u = i / 88.0, x = p.X + w * (u - 0.5), s = (x - Screen(0.32, 0).X) / _size;
                    double curl = Math.Exp(-9 * s * s) * part;
                    x += _size * s * curl * 0.92;
                    double y = p.Y - 0.051 * _size * curl * Math.Sin(Math.Abs(s) * 8);
                    double rim = Math.Exp(-11 * s * s);
                    _mesh.Pair(i == 0, new Point(x, y - h * 0.5), new Point(x, y + h * 0.5),
                        new Point(u, 0), new Point(u, 1), pass == 0 ? light + 0.19 * curl : rim, pass == 0 ? light : 0);
                }
                _mesh.EndBatch();
            }
            Glow(_art.Jade, Screen(0.32, 0.763) + _shake, 0.79 * _size, 0.376 * shine, 0.295);
        }

        // Sample the feathered sides of the streak around the entire circumference.
        private void Ripple(Vec centre, double radius, double flat, double width, double energy)
        {
            if (radius < 1 || energy <= 0.01) return;
            _mesh.BeginBatch(_art.Dart, energy);
            for (int i = 0; i <= 112; i++)
            {
                Vec d = Dir(Tau * i / 112);
                d.Y *= flat;
                Row(i == 0, centre + d * radius, d * width, 0.82 + 0.10 * Math.Sin(i * Tau / 28), 1);
            }
            _mesh.EndBatch();
        }

        private void Firmament(ArrayAssets assets)
        {
            double dark = Window(_age, 20.03, 20.21, 20.93, 21.08);
            double thunder = 0;
            for (int k = 0; k < 3; k++) thunder += (0.70 + 0.24 * k) * Flash(_age - 18.85 - 0.35 * k);
            double exit = Window(_age, 19.97, 20.042, 20.072, 20.167);
            double still = Window(_age, 18.666, 18.75, 18.85, 19.067);
            _heat += 0.155 * Step(_age, 20.99, 21.04) + 0.34 * Pulse(_age, ImpactAt, 0.33);
            double light = 0.9 - 0.145 * still - 0.45 * dark - 0.36 * Step(_age, 20.75, 21.15);
            Vec p, x, y;
            // The clouds hold a warm afterglow across all three breaks.
            double afterglow = Step(_age, 20.97, 21.1) * (0.06 + 0.05 * Step(_age, 21.75, 22.2));
            Skyline(thunder * 0.236 + 0.62 * exit, 0.13 * _heat + afterglow, light, out p, out x, out y);
            _power = 1.4 * thunder + _heat * 0.27;
            if (_age < 20.1) DistantThunder(false);
            if (_age < 20.23) _lamp = new Vec(-3.65, -1.6, 1.54);
            double red = Window(_age, 18.315, 18.442, 18.494, 18.681);
            Vec under = new Vec(_star.X, Screen(0, 0.73).Y + _shake.Y);
            if (_age < 18.84)
            {
                Glow(_art.Fire, under, 0.95 * _size, 0.38 * red, 0.33);
                Glow(_art.Mist, under, 0.51 * _size, 0.28 * red, 0.29);
                if (_age >= 18.46) Orrery(1);
                WakeOfRings();
            }
            else Orrery(1);
            if (_age < 20.26) Ascent(assets, thunder, exit);
            ForeCloud(light + 0.075 * thunder + 0.116 * _heat, -0.11 * Window(_age, 18.368, 18.41, 18.54, 18.97));
            Glow(_art.Fire, under + new Vec(0, 0.083 * _size), 0.81 * _size, 0.35 * red, 0.37);
            double sweep = Unit((_age - 18.42) / 0.385);
            if (sweep > 0 && sweep < 1)
            {
                double r = 0.76 * _screenW * EaseOut(sweep);
                Vec anchor = Screen(0.32, 0.804) + _shake;
                double flat = 0.095 * _screenH / _screenW;
                Ripple(anchor, r, flat, 0.062 * r, 0.61 * (1 - sweep));
                Ripple(anchor, r, flat, 0.39 * r, 0.39 * (1 - sweep));
            }
            Glow(_art.Sun, Screen(0.32, 0.845), _size * 0.32, 0.11 * thunder, 0.36);
            if (_age >= 20.20 && _age < 21.31) Shadow(light + 0.116 * _heat);
            if (_age >= 20.55) FlyOver();
        }

        // Clouds ride the rising rims for a moment, then slip back into the bank.
        private void WakeOfRings()
        {
            double dt = _age - 18.46;
            double strength = Window(dt, 0, 0.069, 0.198, 0.38);
            if (strength < 0.01) return;
            _mesh.BeginBatch(_art.Plume, 0.86 * strength);
            foreach (Sector ring in _bands)
            {
                if (ring.Ring != 0 && ring.Ring != 3) continue;
                double mid = (ring.A + ring.B) * 0.5;
                Vec spoke = ring.Radius(mid);
                int id = (int)(mid * 24) + ring.Ring;
                double slip = Math.Max(0, dt - 0.074 - 0.10 * Noise(id));
                Vec edge = Metal(spoke * (Outer[ring.Ring] - 0.21));
                double r = (0.066 + 0.062 * Noise(id + 241)) * _size * (1 + slip);
                Vec right = Dir(spoke.X * 0.36) * r;
                Vec at = edge + new Vec(spoke.X * 0.57, 0.09 + 4.2 * slip) * (slip * _size);
                Sheet(at, right, right.Normal * (0.55 + slip * 1.86), 0.53, 5, 3, 9 + id % 4);
            }
            _mesh.EndBatch();
            Vec foot = new Vec(_star.X, Screen(0, 0.763).Y + _shake.Y);
            for (int side = -1; side <= 1; side += 2)
            {
                double u = Unit((dt - (side + 1) * 0.01) / 0.35);
                double frame = 2.2 + u * 10.5;
                Vec x = Dir(side * -0.22) * (_size * (0.171 + 0.18 * u));
                Vec pos = foot + new Vec(side * (0.172 + 0.247 * u), 0.068 - 0.089 * Math.Sin(u * Math.PI)) * _size;
                for (int j = (int)frame; j <= (int)frame + 1; j++)
                {
                    _mesh.BeginBatch(_art.Plume, strength * (1 - Math.Abs(j - frame)));
                    Sheet(pos, x, x.Normal * 0.62, 0.62, 5, 3, j);
                    _mesh.EndBatch();
                }
            }
        }

        private void Shadow(double light)
        {
            double t = Unit((_age - 20.22) / 0.51);
            double shade = Window(_age, 20.23, 20.43, 20.59, 20.78);
            if (shade > 0.01)
            {
                Vec tip = Mix(Screen(-0.18, 1.02), Screen(0.80, 0.04), Step(t, 0, 0.98));
                Vec along = (Mix(Screen(-1.42, 1.4), Screen(-0.37, 1.19), t) - tip) * 0.5;
                Vec normal = along.Normal.Unit() * (0.38 * _size);
                Picture(_art.Shadow, tip + along, normal * 1.22, along * 1.08, shade * 0.83);
            }
            for (int k = 0; k < 3; k++)
            {
                double dt = _age - LockAt(k);
                if (dt < 0 || dt > 0.425) continue;
                _mesh.BeginBatch(_art.Ash, 0.83 * (1 - Step(dt, 0.06, 0.425)));
                for (int j = 0; j < 144; j++)
                {
                    int seed = j * 27 + k * 539;
                    Vec dir = Dir(2.4 * j);
                    Vec p = _star + dir * (_unit * (Mix(Inner[k], Outer[k], Noise(seed)) + dt * Noise(seed + 1) * 2.6));
                    p.Y += _unit * dt * dt * (3 + 7 * Noise(seed + 2));
                    Ray(p - dir * (_size * 0.003) - new Vec(0, dt * _size * 0.052), p, _size * 0.0039);
                }
                _mesh.EndBatch();
            }
            if (_age < 20.53) return;
            double u = Unit((_age - 20.53) / 0.56);
            Vec foot = Mix(Screen(0.18, 1.06), Screen(0.59, 0.785), EaseOut(u));
            double wake = Window(u, 0, 0.184, 0.69, 1);
            // Shape the bow wave from the same cloud band as the pressure rings.
            for (int pass = 0; pass < 3; pass++)
            {
                BitmapSource tex = pass == 0 ? _art.Gas : pass == 1 ? _art.Flame : _art.Steam;
                _mesh.BeginBatch(tex, wake * (pass == 0 ? 0.76 : 0.79));
                for (int side = -1; side <= 1; side += 2)
                {
                    // Settle the wake before the impact freezes the scene.
                    double spread = side == 1 ? Window(_age, 20.60, 20.665, 20.941, ImpactAt) : 0;
                    for (int j = 0; j <= 48; j++)
                    {
                        double q = j / 48.0;
                        double span = 0.036 + 0.49 * q + 0.34 * q * q + 0.086 * u;
                        double lift = (0.092 + 0.008 * side) * Window(q, 0, 0.45, 0.47, 0.94);
                        Vec p = foot + new Vec(span * side - 0.30 * q, 0.056 + 0.242 * q + 0.17 * q * q - lift) * _size;
                        Vec n = new Vec(side * (0.088 + 0.31 * q), -1) * (_size * (0.068 + 0.202 * q) * (1 - Step(q, 0.69, 1)));
                        double s = (side == 1 ? 0.137 : 0.728) + q * (side == 1 ? 0.204 - u * 0.056 : 0.277 - u * 0.082);
                        // Keep the short right wake in proportion to its cloud texture.
                        if (spread > 0)
                        {
                            double crest = Math.Sin(18 * q - 1.2 * u) * 0.014 + Math.Sin(34 * q + u) * 0.009;
                            p.X += _size * (0.39 * q - 0.086) * spread;
                            p.Y += _size * (crest + 0.059 - 0.056 * q + 0.055 * u) * spread;
                            n = Mix(n, new Vec(0.23 - 0.37 * q, -1) * (n.Length * 0.76), spread);
                            s = Mix(s, 0.728 + q * (0.241 - 0.047 * u), spread);
                        }
                        double high = pass == 0 ? light : pass == 1 ? 2.04 * light : 0.04 * light;
                        double low = pass == 0 ? light * 0.66 : pass == 1 ? 0 : 1.14 * light;
                        if (pass == 1) p += n * 0.18;
                        if (pass == 2) p -= n * 0.14;
                        _mesh.Pair(j == 0, (p - n).Point, (p + n).Point,
                            new Point(s, 0), new Point(s, 1), low, high);
                    }
                }
                _mesh.EndBatch();
            }
        }

        private double TipDepth()
        {
            double t = Unit((_age - 20.55) / 0.45);
            double z = Mix(3.65 * _lens.F / (0.45 * _screenH), 75, t * (0.28 + 0.72 * t));
            for (int i = 0; i < 3; i++)
            {
                double since = _age - Release(i);
                z += 10 * Step(since, 0.078, 0.156) - 0.72 * Window(since, -0.078, 0.004, 0.05, 0.091);
            }
            return z;
        }

        private Vec BladeAxis()
        {
            double t = Math.Min(_age, 22.20);
            double tremor = Step(t, 21, 21.035) * (_age < 22.2 ? 0.009 + 0.006 * _heat : 0.013);
            return new Vec(-3.35 + tremor * Math.Sin(t * 161), -3.65 + tremor * Math.Cos(t * 143));
        }

        // End a strip at each bamboo seam. Equal depth ratios bound the perspective error near the eye.
#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void Blade(double tip, Vec axis, double alpha, bool shadow)
        {
            double pierce = Step(_age, BurstAt, 22.356);
            double bottom = 2 / (1 - pierce * (1 - 2 / tip));
            // The bevel must project wider per unit length than the straight sides.
            double shift = 0.947 * (1 - Step(_age, 22.325, 22.35));
            for (int pass = 0; pass < (shadow ? 1 : 3); pass++)
            {
                for (int level = 0; level < 3; level++)
                {
                    double near = Math.Max(bottom, level == 0 ? 2 : level == 1 ? 9 : 22);
                    double far = Math.Min(tip, level == 0 ? 9 : level == 1 ? 22 : tip);
                    if (near >= far) continue;
                    BitmapSource img = pass == 0 ? _art.Steel[level] : pass == 1 ? _art.Etching[level] : _art.Dart;
                    _mesh.BeginBatch(img, alpha * (pass == 1 ? 0.88 : 1));
                    for (int edge = pass == 2 ? -1 : 0; edge <= (pass == 2 ? 1 : 0); edge += 2)
                    {
                        int j = 0;
                        // Integer seam indices avoid a zero-length step when a UV rounds to one.
                        const double pitch = 105 * 0.154;
                        double guard = tip - 105 * 0.728;
                        int first = (int)Math.Floor((guard - far) / pitch);
                        int last = (int)Math.Ceiling((guard - near) / pitch);
                        for (int tile = first; tile < last; tile++)
                        {
                            double z = Math.Min(far, guard - tile * pitch);
                            double end = Math.Max(near, guard - (tile + 1) * pitch);
                            if (end >= z - 0.00001) continue;
                            double start = (guard - z) / pitch - tile;
                            int count = Math.Max(2, (int)Math.Ceiling(28 * Math.Log(z / end)));
                            if (tip - z < 10.5) count = Math.Max(count, (int)Math.Ceiling((z - end) * 1.9));
                            for (int i = 0; i <= count; i++, j++)
                            {
                                double depth = z * Math.Pow(end / z, i / (double)count);
                                double u = (tip - depth) / 105, v = Unit(start + (z - depth) / (105 * 0.154));
                                double bevel = Unit(u / 0.10);
                                Vec p = _lens.At(axis, depth) + axis * (_lens.F * shift * bevel / tip);
                                Vec w = Cut * (3.95 * _lens.F * (1 / depth - (1 - bevel) / tip));
                                if (_age >= BurstAt)
                                {
                                    w *= 1 - 0.97 * Step(pierce, 0.12, 0.88);
                                    p += axis.Unit() * (_size * 0.05 * (1 - pierce));
                                }
                                double hot = Square(1 - Math.Abs(Frac(2.1 * _age + u * 3.3) * 2 - 1));
                                for (int k = 0; k < 3; k++)
                                {
                                    double d = (_age - Release(k)) / 0.072;
                                    if (d >= 0 && d <= 1.22) hot += 2 * Unit(1 - Math.Abs(u - (1 - d) * Sigils[k]) / 0.15);
                                }
                                if (pass == 2)
                                    Row(i == 0, p + w * edge, (p - _star + w * edge).Normal.Unit() * (2 + _lens.F * 0.17 / depth), 0.89 + (j % 2) * 0.076, 0.92);
                                else
                                {
                                    double lit = pass == 0 ? 0.796 + 0.083 * hot + 0.09 * _heat : 0.18 + 0.22 * hot + 0.071 * _heat;
                                    if (_age >= BurstAt) lit = pass == 0 ? 0.49 + 0.44 * pierce : 0.13;
                                    _mesh.AddWideRow(i == 0, p.Point, w.Point, v, level == 0 ? 36 : level == 1 ? 18 : 10, shadow ? 0 : lit);
                                }
                            }
                        }
                    }
                    _mesh.EndBatch();
                }
            }
        }

        // The recoil throws the next seal back toward the camera.
        private double SealDepth(double tip, int k)
        {
            double depth = tip - Sigils[k] * 105;
            if (k == 0) return depth;
            return Mix(depth, k == 1 ? 7.48 : 9.36, Step(_age - Release(k), -0.24, -0.048));
        }

        private void FlyingSigils(double tip, Vec axis, bool front)
        {
            Vec contact = _lens.At(axis, tip);
            for (int k = 2; k >= 0; k--)
            {
                double z = SealDepth(tip, k), dt = _age - Release(k);
                if (z < 2 || dt > 0.208) continue;
                double dark = Window(dt, -0.118, -0.044, -0.032, 0.009);
                double ignite = Window(dt, -0.048, -0.001, 0.009, 0.051);
                Vec p = _lens.At(axis, z);
                double r = _lens.F * 6.55 / z * (1 + 0.031 * ignite);
                double spin = (k == 1 ? -1 : 1) * (_age * 0.48 + 0.096 * ignite);
                double near = k == 0 ? 1 : 1 - 0.91 * Step(z, k == 1 ? 7.48 : 9.36, 15);
                double a = Step(z, 2, 5) * near * (1 - 0.28 * dark) * (front ? 0.68 : 0.46) * (1 + 0.23 * ignite);
                double start = front ? CutAngle : CutAngle + Math.PI;
                if (dt < 0.09)
                    SealArc(p, r, k == 2 ? 0.816 : 1, start, spin, a, ignite, dt);
                if (!front || dt < -0.03) continue;
                Glow(_art.Sun, p, r * 1.22, 0.23 * ignite);
                _mesh.BeginBatch(_art.Glint, 0.66 * (1 - Step(dt, 0.047, 0.171)));
                for (int j = 0; j < 166; j++)
                {
                    double angle = j * 2.39996;
                    double u = Unit((dt - 0.037 * Noise(j)) / (0.051 + Noise(j + 17) * 0.131));
                    if (u <= 0 || u >= 1) continue;
                    Vec dir = Dir(angle + u * 0.37);
                    Vec launch = p + dir * (r * (0.72 + Noise(j + 53) * 0.35));
                    Vec edge = contact + dir * (_size * (0.01 + 0.14 * Noise(j + 47)));
                    double tail = Math.Max(0, u - 0.032 - 0.198 * Noise(j + 11));
                    Vec fall = new Vec(0, _size * 0.039);
                    Ray(Mix(launch, edge, tail) + fall * (tail * tail), Mix(launch, edge, u) + fall * (u * u),
                        _size * (0.0017 + 0.0064 * Square(Noise(j + 7))) * (1 - u * 0.88));
                }
                _mesh.EndBatch();
            }
        }

        private void Wind(double tip, Vec axis)
        {
            double t = _age - 20.55;
            _mesh.BeginBatch(_art.Dart, Window(t, 0, 0.11, 0.44, 0.55) * 0.76);
            for (int j = 0; j < 126; j++)
            {
                double z = 2 + 20 * Frac(Noise(j) - t * (2.4 + 2.5 * Noise(j + 42)));
                if (z > tip) continue;
                Vec p = axis + Dir(2.39996 * j) * (3.4 + Noise(j + 78) * 4.9);
                Ray(_lens.At(p, z + 4), _lens.At(p, z), _size * 0.048 / z * Step(z, 2, 4) * Step(tip - z, 0, 4));
            }
            _mesh.EndBatch();
        }

        // Perspective trails get wider and longer as sparks overtake the camera.
        private void Sparks(Vec centre, double t, int count, double reach, double spread, int seed, BitmapSource image, double alpha)
        {
            if (t < 0 || t > spread + 0.69 || alpha < 0.01) return;
            Lens camera = new Lens(centre, _size * 0.90);
            _mesh.BeginBatch(image, alpha);
            for (int j = 0; j < count; j++)
            {
                int id = seed + j * 13;
                double dt = t - Noise(id) * spread, age = dt / (0.19 + 0.49 * Noise(id + 1));
                if (age < 0 || age > 1) continue;
                double speed = reach * (0.17 + Square(Noise(id + 3)));
                Vec v = Dir(j * 2.39996 + Noise(id + 4) * 0.5) * speed;
                double vz = 0.45 + 1.25 * Noise(id + 5);
                double d = Math.Max(0, dt - 0.006 - 0.044 * Square(Noise(id + 6)));
                double z = 32 * (1 - dt * vz);
                if (z < 2) continue;
                Vec a = camera.At(v * (32 * dt) + new Vec(0, 13 * dt * dt), z);
                Vec b = camera.At(v * (32 * d) + new Vec(0, 13 * d * d), 32 * (1 - d * vz));
                double size = _size * (0.0015 + 0.0078 * Square(Noise(id + 7))) * (32 / z) * (1 - age);
                double m = Mix(d, dt, 0.71);
                Vec mid = camera.At(v * (32 * m) + new Vec(0, 13 * m * m), 32 * (1 - m * vz));
                // Shrink the luminous core inside a soft envelope to avoid subpixel gaps.
                double energy = Math.Min(1, size * _pixelScale * 0.171);
                Vec n = (a - b).Unit().Normal * Math.Max(size, 5.85 / _pixelScale);
                double hot = 0.994 - 0.46 * Step(age, 0.29, 0.98);
                Row(true, b, n * 0.55, 0.046, energy * 0.37);
                Row(false, mid, n, hot, energy);
                Row(false, a, n * 0.218, 0.235, energy * 0.67);
            }
            _mesh.EndBatch();
        }

        private void Chips(int k, double alpha)
        {
            double t = Math.Min(_age, 22.20) - Release(k) - 0.101 + BlastTime();
            if (t <= 0 || alpha <= 0.01) return;
            for (int pass = 0; pass < 2; pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Stones : _art.Lava, pass == 0 ? 1 : alpha * (1 - Step(t, 0.07, 0.68)));
                for (int i = 0; i < 53; i++)
                {
                    int id = 370 * k + i * 7;
                    double a = 2.39996 * i + k, age = t - 0.095 * Noise(id);
                    if (age <= 0) continue;
                    double z = 11 - age * (2 + Noise(id + 1) * 14);
                    if (z < 1.4) continue;
                    double speed = 1.24 + Noise(id + 2) * 6.6;
                    Vec p = Dir(a + 0.48 * age) * (Outer[k] + speed * age) + new Vec(0, age * age * 3.3);
                    double r = 11 * _unit / z * (0.035 + Square(Noise(id + 3)) * 0.23) * Step(age, 0, 0.046) * (1 - Step(age, 0.55, 1.05)) * alpha;
                    Vec x = Dir(a + (Noise(id + 5) - 0.5) * 13 * age) * r;
                    int index = (i % 4) * 16 + (int)(16 * Frac(Noise(id + 6) + age * (0.76 + 1.61 * Noise(id + 4))));
                    Sheet(_star + p * (11 * _unit / z), x, x.Normal, pass == 0 ? 0.51 + 0.44 * Unit(z / 11) : 1, 8, 8, index);
                }
                _mesh.EndBatch();
            }
        }

        private void Current(double tip, Vec axis)
        {
            double feed = Window(_age, 20.88, 21.02, 22.141, 22.18);
            if (feed < 0.01) return;
            Vec contact = _lens.At(axis, tip);
            for (int i = 0; i < 4; i++)
            {
                double phase = _age * 2.93 + i * 0.738, life = Frac(phase);
                int sign = i % 2 == 0 ? 1 : -1;
                Vec edge = axis + Cut * (sign * (i < 2 ? 3.53 : 2.1));
                // Keep the near end of each bolt in the camera plane as the tip recoils.
                Vec root = _star - _shake + edge.Turn(new Vec(0, 0, 1), -_mesh.Roll) * (0.9 * _size / (i < 2 ? 4.95 : 4.08));
                double power = feed * (0.411 + 0.04 * _heat + 0.110 * Math.Sin(Math.PI * life));
                Thunder(root, contact, sign * _size * 0.164, i, power, _size * 0.016, 0.074);
                Vec branch = _lens.At(axis - Cut * (sign * 1.9), 22 + 6 * Math.Sin(phase * Tau));
                Thunder(Mix(root, contact, 0.23), branch, sign * 0.105 * _size, i % 2, power * 0.67);
                double u = Frac(_age * 2.61 + 0.37 * i);
                Vec p = Mix(root, contact, u);
                Glow(_art.Sun, p, (0.16 - u * 0.08) * _size, power * 0.43);
                _mesh.BeginBatch(_art.Glint, power);
                Ray(Mix(root, contact, Math.Max(0, u - 0.26)), p, _size * 0.032 * (1 - 0.82 * u));
                _mesh.EndBatch();
            }
            for (int k = 0; k < 3; k++)
            {
                double dt = _age - Release(k);
                if (dt < -0.02 || dt >= 0.18) continue;
                double energy = Window(dt, -0.02, 0.008, 0.075, 0.166);
                Vec root = _lens.At(axis, SealDepth(tip, k));
                Vec point = Mix(root, contact, Unit(dt / 0.075));
                Glow(_art.Sun, point, _size * 0.216, energy);
                Glow(_art.Star, point, _size * 0.34, energy, 1, CutAngle);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vec p = root + Cut * (sign * 3.1 * _lens.F / SealDepth(tip, k));
                    Thunder(p, point, sign * 0.115 * _size, k % 2, energy * 0.83, _size * 0.011);
                }
            }
        }

        private void Shatter(Vec tip, double dt)
        {
            double radius = 2.78 * _unit;
            double flash = 1 - Step(dt, 0.02, 0.17);
            if (flash > 0)
            {
                Glow(_art.Shield, _star, radius, flash);
                Glow(_art.Shield, _star, radius, flash * 0.90);
                Glow(_art.Fire, _star, radius * 1.18, flash * 0.50);
            }
            if (dt < 0.338)
            {
                _mesh.BeginBatch(_art.Shield, 1 - Step(dt, 0.053, 0.325));
                for (int i = 0; i < 38; i++)
                {
                    double t = Math.Max(0, dt - Noise(i) * 0.052), angle = Tau * i / 38;
                    Vec dir = Dir(angle + 0.081);
                    double magnify = 1 / Math.Max(0.23, 1 - t * (0.64 + 3.7 * Noise(i + 41)));
                    Vec p = _star + dir * (radius * (0.95 + t * (1 + Noise(i + 11) * 5)) * magnify);
                    Vec x = Dir(t * (Noise(i + 751) - 0.5) * 22) * (radius * magnify);
                    for (int j = 0; j <= 3; j++)
                    {
                        Vec a = Dir(angle + j * (Tau / 114));
                        Vec q = x * a.X + x.Normal * a.Y, c = p - (x * dir.X + x.Normal * dir.Y) * 0.95;
                        double cut = 0.45 + 0.4 * Noise(i * 3 + j);
                        _mesh.Pair(j == 0, (c + q).Point, (c + q * cut).Point,
                            (new Vec(0.5, 0.5) + a * 0.5).Point, (new Vec(0.5, 0.5) + a * (0.5 * cut)).Point, 1, 1);
                    }
                }
                _mesh.EndBatch();
            }
            double extent = 0.25 * EaseOut(dt / 1.1) + 0.14 * Step(dt, 0.45, 0.61) +
                0.17 * Step(dt, 0.75, 0.92) + 0.44 * Step(dt, 1.0, 1.17);
            for (int j = 0; j < 2; j++)
            {
                double span = (j == 0 ? 0.93 : 0.717) * _size;
                Fractures(tip - _shake * 0.85, span, 0.2 + j * 2.68 - _mesh.Roll, extent, Step(dt, 0, 0.15) * (0.621 + 0.316 * _heat - 0.395 * j));
            }
            CloudWall(tip, 0.59 * _size, 0.94, 0, dt / 0.52, 0.62, _art.Flame);
        }

        private void BreakSparks()
        {
            foreach (Sector s in _bands)
            {
                if (s.Fly <= 0 || s.Fly >= 0.42) continue;
                Vec edge = Metal(s.Origin + s.Radius(s.A) * (0.5 * (Inner[s.Ring] + Outer[s.Ring])));
                double heat = 1 - Step(s.Fly, 0.05, 0.42);
                Glow(_art.Sun, edge, _unit * (0.15 + Noise((int)(s.A * 81)) * 0.27), heat * 0.65);
                Sparks(edge, s.Fly, 21, 0.51, 0.13, (int)(s.A * 519), _art.Glint, heat);
                _mesh.BeginBatch(_art.Plume, 0.57 * heat);
                Vec x = Dir(s.A) * (_unit * (0.14 + 1.3 * s.Fly));
                Sheet(edge + x.Normal * 0.51, x, x.Normal, 0.75, 5, 3, 1 + (int)(s.Fly * 31));
                _mesh.EndBatch();
            }
        }

        private void FlyOver()
        {
            double z = TipDepth(), dt = _age - ImpactAt;
            Vec axis = BladeAxis(), tip = _lens.At(axis, z);
            if (dt < 0.13) Wind(z, axis);
            if (dt >= 0) Shatter(tip, dt);
            FlyingSigils(z, axis, false);
            Blade(z, axis, 1, false);
            Current(z, axis);
            FlyingSigils(z, axis, true);
            Glow(_art.Jade, tip, _size * 0.089, 0.33 * Window(dt, -0.39, -0.21, -0.03, 0.06));
            if (dt < 0) return;
            double strike = 0.693 + 0.16 * _heat;
            Glow(_art.Rays, tip, _size * 0.48, 0.28 * strike, 1, dt * 0.32);
            Glow(_art.Sun, tip, _size * 0.295, strike);
            Glow(_art.Star, tip, _size * 0.36, 1, 1, 0.25 * dt);
            Glow(_art.Sun, tip, _size * 0.49, strike * 0.74, 0.14, -0.07);
            Sparks(tip, _clock - ImpactAt + 0.022, 411, 2.57, 0.045, 613, _art.Glint, 1);
            Sparks(tip, _clock - ImpactAt, 173, 1.65, 0.085, 876, _art.Glint, 1);
            Sparks(tip, dt, 372, 0.72, 1.11, 56, _art.Dart, 0.93);
            for (int k = 0; k < 3; k++)
            {
                double time = _age - Release(k) - 0.101;
                if (time < 0) continue;
                CloudWall(_star, _unit * Outer[k] * 2.3, 0.97, 0, time / 0.49, 0.18, _art.Flame);
                Sparks(tip, time, 145, 1.5, 0.081, 733 * k, _art.Glint, 0.76);
                Chips(k, 1);
            }
            Rims(1, 1, false);
            BreakSparks();
            Glow(_art.Sun, tip, _size * 0.142, 1);
            if (dt > 1.155)
            {
                double collapse = Step(dt, 1.155, 1.18);
                Picture(_art.Mask, Screen(0.5, 0.5), new Vec(_screenW, 0), new Vec(0, _screenH), collapse, 0);
                Glow(_art.Sun, tip, _size * (0.32 - 0.30 * collapse), collapse);
                Glow(_art.Star, tip, _size * (0.73 - 0.61 * collapse), collapse, 1, CutAngle);
                _mesh.BeginBatch(_art.Glint, collapse);
                for (int i = 0; i < 148; i++)
                {
                    Vec dir = Dir(i * 2.4) * (_size * (1 - collapse) * Noise(i));
                    Ray(tip + dir, tip + dir * 0.66, _size * 0.004);
                }
                _mesh.EndBatch();
            }
        }

        private static double Flash(double t)
        {
            return 0.105 * Window(t, -0.06, -0.012, 0, 0.02) + Window(t, -0.006, 0, 0.047, 0.236);
        }

        // Each window receives the same flash in desktop coordinates, scaled to its own DPI.
        private void SideLight(DrawingContext dc, double width, double height)
        {
            double t = _clock;
            if (t < 11.90)
            {
                // Crossfade the old vignette and the new veil in one draw, including outside the mountains.
                Vec centre = Screen(0.5, 0.5);
                double rx = 1.05 * _screenW, ry = 1.15 * _screenH;
                double extent = Math.Max(Math.Max(Math.Abs(centre.X), Math.Abs(width - centre.X)) / rx,
                    Math.Max(Math.Abs(centre.Y), Math.Abs(height - centre.Y)) / ry) + 1;
                double u = Step(t, ChaseAt, 11.90);
                rx *= extent; ry *= extent;
                dc.DrawRectangle(Veil(1 - u, 158 * u, extent), null, new Rect(centre.X - rx, centre.Y - ry, 2 * rx, 2 * ry));
                return;
            }
            double shade = (0.62 + 0.18 * Window(t, 20.04, 20.127, 20.55, 20.81)) * (1 - Step(t, 23.20, 23.90));
            dc.DrawRectangle(FxCache.Solid(Color.FromArgb((byte)Math.Round(255 * shade), 9, 12, 20)), null,
                new Rect(0, 0, width, height));
            if (t < 13.45 || (t >= 22.20 && t < BurstAt)) return;
            bool repel = t < 18;
            Vec source = _star;
            double light = 0.31 * Window(t, 13.45, 13.505, 13.529, 13.91);
            for (int i = 0; i < 3; i++)
            {
                double bolt = t - (18.85 + 0.35 * i);
                if (bolt > 0 && bolt < 0.346)
                {
                    source = Screen(0.32, 0.20 - 0.59 * _push) + _shake;
                    light = (0.145 + 0.051 * i) * Window(bolt, 0, 0.038, 0.067, 0.346);
                }
                double hit = t - Release(i);
                if (hit > 0 && hit < 0.29)
                {
                    source = _lens.At(BladeAxis(), TipDepth());
                    light = (0.20 + 0.054 * i) * Window(hit, 0, 0.049, 0.105, 0.29);
                }
            }
            light += 0.45 * Window(t, BurstAt, 22.373, 22.515, 23.14);
            if (light < 0.004) return;
            Color c = repel ? FoeFor(Theme) : Color.FromRgb(255, 222, 164);
            RadialGradientBrush spill = new RadialGradientBrush();
            spill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * light), c.R, c.G, c.B), 0));
            spill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(113 * light), c.R, c.G, c.B), 0.47));
            spill.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
            spill.Freeze();
            double radius = 1.63 * Math.Max(_screenW, _screenH);
            dc.DrawEllipse(spill, null, source.Point, radius, radius);
        }

        private void Valley(ArrayAssets assets, bool adjacent = false)
        {
            double t = _age, w = _screenW, h = _screenH;
            double turn = Math.Sin(Math.PI * Smooth((t - 9.25) / 3.10));
            double bank = 0.21 * turn - 0.064 * Window(t, 11.91, 12.75, 13.30, 13.95)
                + 0.042 * Window(t, 13.48, 14.05, 14.74, 16.6);
            double climb = Square(Unit((t - 17.94) / 0.32));
            double aside = Step(t, 13.65, 15.63), ease = Step(t, 11.10, 12.19);
            double drift = 0.85 * turn + 0.11 * Math.Sin(t) + 0.09 * aside;
            double alt = h * (-0.07 * turn + 0.047 * aside);
            Vec u = Dir(bank), v = u.Normal, focus = Screen(0.5, 0.5) + _shake;
            double size = Math.Max(1.12 * h + Math.Abs(u.Y) * w + 2.0 * Math.Abs(alt), 0.68 * w);
            double retreat = Window(t, 13.45, 13.69, 13.78, 14.53);
            size *= 1 - 0.074 * retreat;
            double ridge = size * (1.53 + 0.13 * turn - 0.41 * ease + 0.22 * aside + 0.35 * climb);
            // Keep the skyline above the frame during the upward whip.
            size = Math.Max(size, 1.065 * h + 2 * (alt + h * climb * 0.91));
            Vec valley = focus + new Vec(-size * 0.11 * drift, alt + h * climb * 0.91);
            Vec rocks = focus + new Vec(-ridge * 0.26 * drift, alt - 0.03 * h + h * climb * 1.36);
            rocks += new Vec(w * 0.062, h * 0.044) * (ease * (1 - aside));
            double show = Step(t, 11.10, 12.04), repel = Pulse(t, 13.45, 0.52);
            double storm = Window(t, 11.1, 11.47, 13.46, 14.41);
            double hit = Window(t, 12.25, 12.65, 13.45, 13.79);
            _heat = hit * (0.39 + 0.11 * Math.Sin(34 * t)) + 0.61 * Window(t, 13.22, 13.42, 13.5, 13.72) + repel;
            double forge = Window(t, 15.18, 16.68, 17.86, 18.21);
            double gold = forge * (0.21 + 0.11 * Math.Sin(6.1 * (t - 16.98)) + 0.27 * Window(t, 17.14, 17.73, 17.79, 18.08));
            double light = 1 - 0.38 * storm - 0.29 * aside - 0.14 * Window(t, 17.77, 17.947, 17.96, 18.21);
            _unit = _size * (0.174 + 0.021 * aside - 0.027 * retreat) * (0.93 + 0.07 * show);
            _star = valley + u * (w * (0.20 + 0.135 * aside)) + v * (h * (-0.10 - 0.187 * aside + 0.26 * (1 - show)));
            _star.Y += 0.19 * h * climb;
            if (adjacent)
            {
                if (t >= 11.90) return;
                double fade = 1 - Step(t, ChaseAt, 11.90);
                _mesh.BeginBatch(_art.Mountains, fade);
                for (int layer = 0; layer < 2; layer++)
                {
                    Vec centre = layer == 0 ? valley : rocks;
                    Vec dx = u * (layer == 0 ? size : ridge), dy = dx.Normal * 0.5;
                    double y = layer * 0.5;
                    _mesh.Pair(true, (centre - dy - dx).Point, (centre - dy + dx).Point,
                        new Point(0, y + 0.001), new Point(1, y + 0.001), light, light);
                    _mesh.Pair(false, (centre + dy - dx).Point, (centre + dy + dx).Point,
                        new Point(0, y + 0.499), new Point(1, y + 0.499), light, light);
                }
                _mesh.EndBatch();
                _cx = Screen(0.27, 0.50).X;
                double lap = t + 2.38 * Square(t - ChaseAt);
                ProjectMyriad(lap);
                _mesh.BeginBatch(_art.SmallSword[0], fade * (1 - 0.49 * Step(t, ChaseAt, 11.32)));
                foreach (Drawn blade in _drawn) AddSword(_mesh, blade, lap);
                _mesh.EndBatch();
                return;
            }
            Picture(assets.Picture("valley"), valley, u * size, v * (0.5 * size), 1, light);
            Picture(_art.RockFire, valley, u * size, v * (0.5 * size), 0.55 * _heat + 0.64 * repel);
            Picture(_art.RockGold, valley, u * size, v * (0.5 * size), gold);
            _lamp = new Vec(-1.72, 0.07, 0.76);
            _power = _heat * 0.9 + gold * 0.59;
            // Reveal solid plates through the same valley that covered them on the previous frame.
            Orrery(1);
            double veil = 1 - Step(t, 11.155, 11.811);
            Picture(assets.Picture("valley"), valley, u * size, v * (0.5 * size), veil, light);
            Picture(_art.Haze, valley + v * (_unit * 0.54 * show), u * size, v * (0.5 * size),
                Window(t, 11.10, 11.26, 11.49, 11.94), light);
            Vec haze = _star + (new Vec(0, 1.75) - v) * (_unit * (1 - Window(t, 13.15, 13.39, 13.78, 14.01)));
            BitmapSource fog = Clouds(assets, Theme);
            Picture(_art.Haze, valley, u * size, v * (0.5 * size), show * 0.71, light + 0.2);
            Glow(_art.Fire, haze, _unit * 3.1, show * (0.13 + 0.25 * _heat) * (1 - 0.365 * Window(t, 13.49, 13.531, 13.659, 13.791)), 0.67, bank);
            Picture(assets.Picture("cliffs"), rocks, u * ridge, v * (0.5 * ridge), 1, light);
            Picture(_art.CliffFire, rocks, u * ridge, v * (0.5 * ridge), 0.67 * _heat + 0.72 * repel);
            Picture(_art.CliffGold, rocks, u * ridge, v * (0.5 * ridge), gold);
            Picture(fog, focus + new Vec(size * (0.012 * t - 0.14), alt + climb * h), u * size, v * (0.5 * size), 0.19 + 0.12 * turn);
            if (t < 12.81) LastGather(assets);
            if (t >= 11.95 && t < RingAt) Rivers(assets);
            double recall = Window(t, 14.66, RingAt, RingAt + 0.21, RingAt + 0.69);
            if (recall > 0)
            {
                Vec p = new Vec(_ringX, _ringY);
                double rim = (RecallRadius + RecallLength * 0.235) * _recallSize / ArrayAssets.DiscFill;
                Glow(_art.Ring, p, rim, recall, 1, RingAngle(0, t));
                Glow(_art.Seal, p, rim, recall * 0.65, 1, -t);
            }
            if (t >= RingAt && t <= 17.77) DrawPiercer(_mesh, assets, t);
            if (t > 17.77) LiftBlade(assets);
            _mesh.BeginBatch(_art.Dust, 0.42 * Window(t, 11.10, 11.44, 17.93, 18.19));
            for (int i = 0; i < 318; i++)
            {
                double life = Frac(Noise(i) + 0.078 * t);
                Vec p = Screen(Noise(i + 472) + 0.019 * Math.Sin(i + t * 1.24), 1 - life);
                double r = _size * (0.0023 + 0.0069 * Square(Noise(i + 22))) * Math.Sin(life * Math.PI);
                Sheet(p, new Vec(r, 0), new Vec(0, r), 0.65 + 0.35 * Noise(i + 7));
            }
            _mesh.EndBatch();
        }

        private void LastGather(ArrayAssets assets)
        {
            double t = _age, age = t - ChaseAt;
            _cx = Screen(0.27, 0.50).X;
            double shrink = 1 - 0.6 * Smooth((t - GatherAt) / 2.8);
            double pull = 1 - Step(t, 11.57, 11.946);
            Vec p = new Vec(_cx, _cy), core = p - new Vec(0, 0.02 * _screenH);
            double radius = _screenH * shrink * (0.09 + 0.91 * pull);
            double spin = t - GatherAt;
            Color prim = Theme.RunePrimary, gold = GoldFor(Formation, Theme);
            Glow(assets.Tinted("dageng_arcs", prim, White), p, 0.90 * radius, pull * 0.55, 1, spin * (1.5 + spin));
            Glow(assets.Tinted("dageng_arcs", gold, White), p, 0.62 * radius, pull * 0.65, 1, -spin * (2 + 1.2 * spin));
            Glow(assets.Tinted("mist", prim, prim), p, 0.75 * radius, pull * 0.50);

            // Keep every incoming path. Accelerate the final lap into the launch point.
            double lap = t + 2.38 * age * age;
            if (lap < 13.2)
            {
                // The retreating blades enter the mist before the new wave arrives.
                _mesh.Gain = 1 - 0.49 * Step(t, ChaseAt, 11.32);
                MyriadSwordsMesh(_mesh, assets, lap, 0, 0, _screenW, _screenH);
                _mesh.Gain = 1;
            }
            double gather = Smooth((t - GatherAt - 0.7) / 1.8);
            double r = (0.08 + 0.18 * gather) * _screenH * (1 + 0.06 * Math.Sin(t * 31));
            r *= 1 - 0.91 * Step(t, 11.765, 11.943) + 0.18 * EaseOut((t - 11.95) / 0.085) + 0.56 * Window(t, 11.95, 12.028, 12.075, 12.402);
            double light = gather * (1 - Step(t, 12.53, 12.81));
            Glow(_art.Jade, core, r, light);
            Glow(_art.Sun, core, r * 0.5, light);
            Glow(_art.Star, core, r * 1.4, 0.9 * light, 1, t * 0.7);
            double fire = t - 11.95;
            double ignition = Window(fire, -0.106, -0.019, 0.058, 0.23);
            double size = _size * (0.139 + 0.29 * EaseOut(fire / 0.09));
            Glow(_art.Sun, core, size, ignition, 0.89);
            Glow(_art.Star, core, size * 1.86, ignition, 0.77, -0.16);
            if (fire >= 0)
            {
                double gust = EaseOut(fire / 0.58);
                CloudWall(core, 0.43 * _size, 0.78, -0.13, fire / 0.47, 0.50 * Step(fire, 0, 0.064), _art.Steam);
                _mesh.BeginBatch(_art.Plume, 0.72 * Window(fire, 0, 0.059, 0.23, 0.57));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    bool left = sign < 0;
                    Vec x = Dir(left ? -0.094 : 0.146) * (_size * (left ? -0.322 : 0.258));
                    Vec p1 = core + new Vec((left ? -0.46 : 0.515) * gust, left ? 0.156 : 0.194) * _size;
                    int cell = left ? 1 + (int)(10 * gust) : 3 + (int)(11 * gust);
                    Sheet(p1, x, x.Normal * (left ? -0.55 : 0.79), left ? 0.8 : 0.68, 5, 3, cell);
                }
                _mesh.EndBatch();
            }
            Sparks(core, fire, 126, 0.72, 0.08, 80, _art.Dart, 0.91);
        }

        private struct Flight
        {
            public int Id, Stream;
            public Vec Hit, From, Centre;
            public double Start, Span, Angle, Length, Roll, Spark, Scale, Time, Distance;
            public bool Partner;
        }

        private readonly List<Flight> _river = new List<Flight>(352);
        private static int ByDistance(Flight a, Flight b)
        {
            int order = a.Distance.CompareTo(b.Distance);
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        }

        private Vec RiverPoint(Flight f, double age, out double depth)
        {
            double u = Unit((age - f.Start) / f.Span);
            double start = f.Stream == 0 ? (f.Id % 19 == 0 ? 2.26 : 7.5 + Noise(f.Id + 711) * 4.3) : 1.5;
            depth = start * Math.Pow(60 / start, u * (0.83 + 0.17 * u));
            double use = (depth - start) / (60 - start);
            // Bend the centre line towards the camera to keep a long run-up on screen.
            Vec point = (Mix(f.From, f.Hit, Mix(use * 60 / depth, u, 0.62)) - _star) * (depth / _lens.F);
            double spin = 3.12 * u + f.Start * 12 + Noise(f.Id) * 4.1;
            double wave = Math.Sin(Math.PI * u);
            Vec cross = Dir(spin) * (wave * (0.20 + Noise(f.Id + 291) * 0.41));
            double bow = f.Stream == 0 ? -0.047 : f.Stream == 1 ? -0.056 : 0.063;
            if (f.Stream == 0)
            {
                double mouth = Math.Sin(Math.PI * Math.Pow(u, 0.77)) * (1 - Step(u, 0.31, 0.81));
                double spread = 0.31 * (Noise(f.Id + 477) - 0.5);
                if (f.Id % 19 == 0) spread *= 1.52;
                cross += new Vec(0.15 * Noise(f.Id + 247) - 0.075, spread) * (depth * mouth);
            }
            point += cross + new Vec(0, bow * wave * depth);
            return _lens.At(point, depth);
        }

        private static double Seat(int i) { return 1.039 + 0.61 * i / (WheelCount - 1); }

        private void Scatter(ref Flight f, double dt)
        {
            int i = f.Id;
            bool keep = _defs[i].Wheel;
            double radius = Noise(i + 911), side = Noise(i + 251) - 0.5;
            double a = Math.PI + 3.32 * side + 0.27 * Math.Sin(5.4 * dt + i);
            double thrown = 1 - Math.Pow(1 - Unit(dt / (0.52 + 0.21 * radius)), 2.65);
            Vec launch = f.Centre;
            Vec recoil = Dir(a) * (_size * (0.21 + 0.91 * radius) * thrown);
            recoil.Y += _size * (0.27 * Square(Unit(dt / 0.86)) - 0.09 * thrown);
            double reach = _size * (keep ? 0.071 + 0.132 * radius : 0.008 + 0.073 * Square(radius));
            bool close = !keep && (i - WheelCount) % 23 == 0;
            if (close)
            {
                double peak = 0.116 + 0.023 * ((i - WheelCount) / 23);
                Vec across = Screen(0.23 + 0.27 * Noise(93 + i), 0.08 + 0.84 * Noise(i + 134));
                double u = dt / peak;
                recoil = (across - launch) * Math.Min(1.8, u * (0.57 + 0.43 * u));
                reach = Math.Min(_screenH, _screenW) * (0.54 + 0.34 * radius) / (1 + 4.2 * Square(u - 1));
            }
            double at = keep ? Seat(i) : 1.02 + 0.55 * radius;
            double flow = Step(dt, 0.297 + 0.118 * radius, 0.699 + 0.079 * radius);
            double seat = Step(dt, at - 0.247, at);
            double join = Step(dt, 0.41, at);
            double target = RingAngle(i % WheelCount, _age);
            double angle = target - (1 - join) * (3.34 + 1.45 * radius);
            double orbit = RecallRadius + (keep ? RecallLength * 0.5 : 0);
            orbit += (0.131 + 0.28 * radius) * (1 - join);
            Vec pivot = new Vec(_ringX, _ringY);
            Vec goal = pivot + Dir(angle) * (orbit * _recallSize);
            f.Centre = Mix(launch + recoil, goal, flow);
            double tumble = (i % 2 == 0 ? 1 : -1) * Tau * EaseOut(dt / (0.44 + 0.09 * radius));
            double align = Step(dt, 0.348, 0.77);
            double turn = angle + (Math.PI * 0.5 + 0.165) * (1 - seat);
            Vec dir = Mix(Dir(f.Angle + tumble), Dir(turn), align);
            f.Angle = Math.Atan2(dir.Y, dir.X);
            f.Roll = (f.Roll + 11.1 * dt * (1 + side)) * (1 - align) + 0.61 * Math.Sin(angle) * align * (1 - seat);
            f.Length = Mix(f.Length, reach, Step(dt, 0, close ? 0.11 : 0.161 + 0.13 * radius));
            if (keep)
            {
                f.Length = Mix(f.Length, _recallSize * RecallLength, join);
                f.Scale = 1 - seat;
            }
            else
            {
                f.Spark = Step(dt, (close ? 0.434 : 0.078) + 0.185 * radius, (close ? 0.554 : 0.27) + 0.281 * radius);
                f.Length *= 1 - f.Spark;
                f.Scale = 1 - seat;
            }
        }

        private void SortRivers()
        {
            _river.Clear();
            _lens = new Lens(_star, 0.90 * _size);
            for (int i = 0; i < _defs.Count; i++)
            {
                Flight f = new Flight();
                f.Id = i;
                int n = i < WheelCount ? 280 + i : ((i - WheelCount) * 137) % 280;
                f.Stream = n < 110 ? 0 : n < 226 ? 1 : 2;
                double rank = f.Stream == 0 ? n / 110.0 : f.Stream == 1 ? (n - 110) / 116.0 : (n - 226) / 126.0;
                f.Start = (f.Stream == 0 ? 11.95 : f.Stream == 1 ? 12.09 : 12.25)
                    + rank * (f.Stream == 0 ? 0.060 : 0.699) + 0.024 * Noise(i + 410);
                f.Span = (f.Stream == 0 ? 0.393 + 0.228 * rank : 0.314) + 0.061 * Noise(i + 527);
                f.Time = _age - f.Start - f.Span;
                if (_age < f.Start) continue;
                double u = Unit((_age - f.Start) / f.Span), angle = f.Stream == 0 ? -0.13 : f.Stream == 1 ? 0.57 : -0.71;
                angle += (Noise(i + 135) - 0.5) * (f.Stream == 0 ? 0.72 : 0.59);
                bool front = n % 5 < 2;
                double edge = 1.75 * _unit;
                double spread = f.Stream == 0 ? Step(u, 0.12, 0.96) : 1;
                double yaw = front ? n * 2.39996 : Math.PI + angle * 1.36;
                Vec hit = Dir(yaw) * (front ? 0.138 + Math.Sqrt(Noise(i + 41)) * 0.654 : 0.887 + 0.107 * Noise(i + 99));
                f.Hit = _star + Mix(new Vec(-0.96, 0), hit, spread) * edge;
                f.From = f.Stream == 0 ? Screen(0.27, 0.48) :
                    f.Stream == 1 ? Screen(-0.255, -0.134 + Noise(i + 51) * 0.33) :
                    Screen(-0.39 + Noise(i + 77) * 0.59, 1.13 + 0.27 * Noise(i + 51));
                double depth, prior;
                Vec p = RiverPoint(f, _age, out depth);
                Vec prev = RiverPoint(f, f.Start + f.Span * (u - 0.014), out prior);
                f.Angle = Math.Atan2(p.Y - prev.Y, p.X - prev.X);
                f.Roll = 0.41 * Math.Sin(6.7 * u + i);
                f.Partner = _defs[i].Layer == -1;
                double length = (i % 9 == 0 ? 1.65 : 0.79 + Noise(i + 140) * 0.59) * Step(u, 0, 0.073);
                if (f.Stream == 0 && i % 19 == 0) length *= Step(u, 0, 0.14) * (1 + 0.36 * (1 - Step(u, 0.18, 0.52)));
                f.Length = _size * length * (f.Partner ? 0.62 : 1) / Math.Max(2, depth);
                f.Scale = 1;
                if (f.Time > 0)
                {
                    double hold = Math.Min(13.45, _age);
                    f.Angle += (_defs[i].Wheel ? 0.103 : 0.042) * Math.Sin(hold * 122 + i);
                    f.Length *= 1 + Step(f.Time, 0, 0.079) * (0.60 + 0.22 * Math.Sin(hold * 94 + i));
                    p += Dir(f.Angle) * (_size * ((_defs[i].Wheel ? 0.0047 : 0.002) * Math.Cos(hold * 158 + i) + 0.004));
                    if (_defs[i].Wheel) f.Length *= 1.47;
                }
                f.Centre = p - Dir(f.Angle) * (0.5 * f.Length);
                if (_age > 13.45) Scatter(ref f, _age - 13.45);
                // Keep the nearest blades in front without changing material for every distant sword.
                f.Distance = Math.Floor(f.Length * 18 / _size) * 2 + (f.Partner ? 1 : 0);
                _river.Add(f);
            }
            _river.Sort(ByDistance);
        }

        private void RiverTrail(Flight f)
        {
            if (f.Scale <= 0.01) return;
            double dt = _age - 13.45;
            Vec d = Dir(f.Angle);
            if (dt > 0)
            {
                if (dt < 0.695 && f.Spark < 0.99) return;
                Vec velocity = d;
                if (f.Spark > 0.99)
                {
                    Vec wheel = new Vec(_ringX, _ringY);
                    velocity = ((wheel - f.Centre).Unit() * 0.46 + (f.Centre - wheel).Normal.Unit()).Unit();
                }
                double reach = _size * (0.05 + 0.114 * Noise(f.Id)) * (1 - 0.32 * f.Spark);
                double width = 0.0042 + 0.002 * Step(dt, 0.045, 0.16) - 0.002 * f.Spark;
                Ray(f.Centre - velocity * reach, f.Centre, _size * width * f.Scale *
                    (f.Spark > 0.99 ? Step(f.Spark, 0.99, 1) : Step(dt, 0.695, 0.79)));
                return;
            }
            double t = Math.Min(_age, f.Start + f.Span);
            double pin = Step(f.Time, 0, 0.088);
            double length = _size * (0.079 + 0.17 * Noise(f.Id + 400));
            double strain = Window(_age, 13.14, 13.405, 13.45, 13.49);
            length *= 1 + strain * 0.42;
            if (pin >= 1)
            {
                double jet = _defs[f.Id].Wheel ? 1.73 : 0.72;
                Ray(f.Hit - d * (length * jet), f.Hit, _size * (0.0038 + 0.0013 * strain) * jet, 0.74);
                return;
            }
            // Ease the wake into both ends. The near stream runs through shadow above the cliffs.
            for (int j = 0; j <= 8; j++)
            {
                double depth, u = j / 8.0;
                Vec p = RiverPoint(f, t - u * (f.Stream == 0 ? 0.232 : 0.132), out depth);
                p = Mix(p, f.Hit - d * (length * u), pin);
                double width = _size * (0.0043 + 0.027 / depth) * Step(_age - f.Start, 0, 0.051);
                double shade = f.Stream == 1 ? 0.54 + 0.46 * Step(depth, 4.3, 14) : 1;
                Row(j == 0, p, d.Normal * (width * Window(u, -0.03, 0.235, 0.72, 1.03)), 0.978 - 0.944 * u, shade);
            }
        }

        private static readonly Vec[] _circle = Array.ConvertAll(new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 0 },
            delegate(int i) { return Dir(Tau * i / 12); });

        // Project a small circle on the hit hemisphere. Grazing ripples wrap behind the limb.
        private void HitPatch(Vec at, double radius, double age, bool rim)
        {
            Vec n = (at - _star) * (1 / radius);
            n.Z = Math.Sqrt(Math.Max(0, 1 - n.Dot(n)));
            Vec x = n.Normal.Unit(), y = n.Cross(x);
            double r = 0.023 + 0.247 * EaseOut(age / 0.24);
            Vec edge = n * Math.Cos(r), basePoint = rim ? n * Math.Cos(r * 0.56) : n;
            double outside = Math.Sin(r), insideRadius = rim ? Math.Sin(r * 0.56) : 0;
            for (int i = 0; i <= 12; i++)
            {
                Vec d = x * _circle[i].X + y * _circle[i].Y;
                Vec outer = edge + d * outside;
                Vec inside = basePoint + d * insideRadius;
                if (outer.Z < 0) outer = inside;
                Point u = rim ? new Point(i / 12.0, 0) : new Point(0.5 + outer.X * 0.48, 0.5 + outer.Y * 0.48);
                Point v = rim ? new Point(i / 12.0, 1) : new Point(0.5 + n.X * 0.48, 0.5 + n.Y * 0.48);
                _mesh.Pair(i == 0, (_star + outer * radius).Point, (_star + inside * radius).Point, u, v, 1, 1);
            }
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void Shield()
        {
            double dt = _age - 13.45, radius = 1.75 * _unit;
            double hold = Window(_age, 12.22, 12.51, 13.45, 13.71);
            if (hold <= 0.01 && dt < 0) return;
            double flash = Window(dt, -0.19, -0.016, 0.013, 0.218);
            Glow(_art.Shield, _star, radius / 0.96, hold * (0.54 + 0.46 * flash));
            Glow(_art.Fire, _star, radius, hold * (0.12 + 0.23 * flash));
            if (dt < 0.21)
            {
                for (int group = 0; group <= 6; group++)
                {
                    int pass = group / 3;
                    double fade = (1 + group % 3) / 3.0;
                    _mesh.BeginBatch(pass == 0 ? _art.Shield : pass == 1 ? _art.MistWall : _art.Glint,
                        hold * (pass == 0 ? 0.95 * fade : pass == 1 ? 0.71 * fade : 1));
                    foreach (Flight f in _river)
                    {
                        double t = f.Time;
                        if (t < 0 || t > 0.23) continue;
                        double a = 1 - Step(t, 0.027, 0.189);
                        if (pass < 2)
                        {
                            if (Math.Round(a * 3) == fade * 3) HitPatch(f.Hit, radius, t, pass == 1);
                            continue;
                        }
                        bool front = (f.Hit - _star).Length < 0.82 * radius;
                        for (int j = 0; j < (front ? 6 : 3); j++)
                        {
                            double theta = front ? 2.4 * j + f.Id : j * 0.85 + Noise(333 * j + f.Id) + 1.83;
                            Vec speed = Dir(theta) * (0.25 + 0.52 * Noise(377 * j + f.Id));
                            double scale = (front ? 1.24 : 0.89) / (1 - t * 1.94);
                            Vec p = f.Hit + speed * (scale * t * _size);
                            Ray(p - speed * (Math.Min(t, 0.033) * scale * _size), p, 0.0036 * _size * a * scale);
                        }
                    }
                    _mesh.EndBatch();
                }
            }
            if (dt >= 0 && dt < 0.62)
            {
                double zoom = EaseOut(dt / 0.57), r = radius + zoom * (_screenW + _screenH) * 0.55;
                Glow(_art.Shield, _star, r, 0.16 * (1 - zoom * zoom));
                CloudWall(_star, 0.81 * _screenW + _unit, 0.87, 0, 0.057 + dt / 0.61, 1.1, _art.MistWall);
                Glow(_art.Fire, _star, _size * (0.67 + 0.34 * zoom), Pulse(dt, 0, 0.38) * (1 - 0.355 * Step(dt, 0.042, 0.116)));
            }
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void Rivers(ArrayAssets assets)
        {
            SortRivers();
            Shield();
            double dt = _age - 13.45;
            for (int group = 0; group < 2; group++)
            {
                _mesh.BeginBatch(group == 0 ? _art.Dart : _art.Glint, 0.76 + 0.19 * Step(dt, -0.11, 0));
                foreach (Flight f in _river) if (f.Partner == (group == 1)) RiverTrail(f);
                _mesh.EndBatch();
            }
            BitmapSource sheet = null;
            foreach (Flight f in _river)
            {
                if (f.Length < 0.75) continue;
                double res = _age > 14.7 ? 0.22 * Math.Min(_screenW, _screenH) : f.Length;
                BitmapSource[] small = f.Partner ? _art.SmallPartner : _art.SmallSword;
                BitmapSource next = res * _pixelScale < small[0].PixelHeight ?
                    Level(small, res / small[0].PixelHeight) : assets.Sword(_defs[f.Id].Theme.Key, res * _pixelScale);
                if (next != sheet)
                {
                    if (sheet != null) _mesh.EndBatch();
                    sheet = next;
                    _mesh.BeginBatch(sheet, 1);
                }
                Vec dir = Dir(f.Angle), side = dir.Normal * (ArrayAssets.SwordHalfWidth * f.Length);
                Vec hilt = f.Centre - dir * (0.5 * f.Length);
                int frame = ViewOf(f.Roll);
                double silver = f.Id % 9 == 0 ? 1 : 1 - 0.29 * Step(f.Length / _size, 0.04, 0.17) * (1 - Step(dt, 0, 0.11));
                double close = Step(f.Length / _size, 0.091, 0.22);
                if (f.Stream == 1 && dt < 0) silver *= 1 - 0.158 * close;
                silver *= 1 - 0.138 * close * Window(dt, 0.048, 0.126, 0.45, 0.78);
                for (int j = 0; j <= 1; j++)
                {
                    Vec p = hilt + dir * (f.Length * (1.02 - 1.05 * j));
                    _mesh.AddRow(j == 0, p.X, p.Y, -side.X, -side.Y, new Point((frame + 0.004) / 16, j), new Point((frame + 0.996) / 16, j), silver);
                }
            }
            if (sheet != null) _mesh.EndBatch();
            _mesh.BeginBatch(_art.Dust, 1);
            foreach (Flight f in _river)
            {
                if (dt > 0 && dt < 0.65 && f.Length > 0.009 * _size)
                {
                    double flash = Pulse(dt, 0.053 + 0.517 * Noise(f.Id + 140), 0.049);
                    if (flash > 0)
                    {
                        Vec bevel = f.Centre + Dir(f.Angle) * (0.19 * f.Length);
                        Vec light = Dir(f.Angle) * (Math.Min(f.Length * 0.37, 0.055 * _size) * flash);
                        Sheet(bevel, light, light.Normal * 0.32);
                    }
                }
                if (f.Time >= 0 && dt < 0.11)
                {
                    double flare = 0.044 * Pulse(f.Time, 0, 0.143) + (_defs[f.Id].Wheel ? 0.021 : 0.008);
                    Vec x = new Vec(_size * flare * (1 - Step(dt, 0, 0.096)), 0);
                    Sheet(f.Hit, x, x.Normal);
                }
                if (!_defs[f.Id].Wheel) continue;
                double click = Pulse(dt, Seat(f.Id), 0.089) * (1 - Step(dt, 1.65, 1.70));
                if (click <= 0) continue;
                Vec edge = f.Centre - Dir(f.Angle) * (0.44 * f.Length);
                Vec ray = new Vec(_size * 0.084 * click, 0);
                Sheet(edge, ray, ray.Normal);
            }
            _mesh.EndBatch();
            if (_age < 12.167)
            {
                Vec mouth = Screen(0.27, 0.48);
                Glow(_art.Jade, mouth, _size * 0.32, 0.94 * Window(_age, 11.95, 11.995, 12.047, 12.166), 0.65);
            }
            Sparks(_star - new Vec(1.35 * _unit, 0), dt, 197, 1.39, 0.091, 328, _art.Ash, 1);
        }

        private void Banks()
        {
            double t = _age, h = _screenH;
            for (int i = 0; i < 4; i++)
            {
                double at = 18.155 + i * 0.026;
                double u = Unit((t - at) / (0.20 - 0.017 * i));
                double rush = u * (0.43 + 0.57 * u);
                double w = Math.Max(1.35 * _screenW, (3.8 + 4.5 * rush) * h);
                Vec p = Screen(0.5, i == 3 ? Math.Min(0.82, -0.38 + 4.3 * rush) : -0.65 + 2.14 * rush);
                p.X += (0.17 - i * 0.1) * w;
                double cover = i == 3 ? Window(t, 18.243, 18.285, 18.309, 18.365)
                    : Window(t, at, at + 0.078, 18.26, 18.327) * (0.62 + 0.16 * i);
                Picture(_art.Bank, p, new Vec(w * (i % 2 == 1 ? -0.5 : 0.5), 0),
                    new Vec(0, -w * 0.15625), cover, 0.92);
            }
            double shine = Window(t, 18.18, 18.24, 18.275, 18.347);
            Vec rim = Screen(0.32, 0.146 + 0.47 * Step(t, 18.205, 18.324)) + _shake;
            double w0 = 2.14 * _size;
            Picture(_art.Bank, rim - new Vec(0, w0 * 0.175), new Vec(w0, 0), new Vec(0, -0.3125 * w0), shine, 0.67);
            CloudWall(rim, 0.367 * _size, 0.219, 0, (t - 18.19) / 0.191, shine, _art.Steam);
            Glow(_art.Jade, rim - new Vec(0, 0.079 * h), 0.52 * _size, 0.34 * shine, 1.15);
            double r = _size * (0.061 + 0.24 * Step(t, 18.184, 18.318));
            Ripple(rim, r, 0.21, 0.55 * r, 0.44 * shine);
        }

        private void LiftBlade(ArrayAssets assets)
        {
            double t = _age, swing = Step(t, 17.947, 18.077);
            double coil = Window(t, 17.77, 17.947, 17.95, 18.09);
            double launch = Step(t, 17.93, 18.083);
            Vec mid = new Vec(_tipX, _tipY) - Dir(_axis) * (0.5 * _length);
            _axis = Mix(_axis - 0.054 * coil, -Math.PI / 2, swing)
                - 0.043 * Window(t, 18.07, 18.11, 18.12, 18.212);
            _length = Mix(_length, 0.88 * _screenH, launch);
            Vec centre = Mix(mid, Screen(0.32, 0.576 - 0.63 * Step(t, 18.235, 18.34)), launch) + _shake;
            centre += new Vec(-0.028, 0.054) * (_size * coil);
            Vec axis = Dir(_axis), tip = centre + axis * (0.5 * _length);
            _tipX = tip.X; _tipY = tip.Y;
            double flow = Step(t, 17.95, 18.084);
            if (flow > 0)
            {
                Vec basePoint = tip - axis * (_length * 0.86);
                _mesh.BeginBatch(_art.Dart, flow);
                for (int j = 0; j <= 22; j++)
                {
                    double u = j / 22.0;
                    Row(j == 0, basePoint - axis * (_screenH * (1 - u)), axis.Normal * (_size * 0.19 * (1 - 0.99 * u)),
                        0.05 + 0.91 * u, 1 - Step(u, 0.91, 1));
                }
                for (int i = 0; i < 72; i++)
                {
                    double along = Frac((t - 17.95) * (2.7 + flow) + Noise(i));
                    Vec p = tip + axis.Normal * ((Noise(2 * i) - 0.5) * 0.51 * _size) - axis * (_length * along);
                    Ray(p - axis * (0.34 * _screenH), p, _size * 0.0045 * Math.Sin(Math.PI * along));
                }
                _mesh.EndBatch();
                Glow(_art.Jade, tip, 0.154 * _size, 0.72 * flow * (1 - Step(t, 18.165, 18.211)));
                Sonic(tip, axis, -1);
            }
            DrawPiercer(_mesh, assets, t);
            RisingCurrent(assets, tip, axis);
            if (flow > 0) Sonic(tip, axis, 1);
        }

        // The wave travels along the steel even as the sword pivots.
        private void RisingCurrent(ArrayAssets assets, Vec tip, Vec axis)
        {
            double t = _age, time = t - 17.77;
            double heat = Window(t, 17.77, 17.903, 18.252, 18.293);
            if (heat <= 0.001) return;
            double close = Step(t, 17.785, 17.922);
            double swing = Step(t, 17.94, 18.075);
            double climb = Step(t, 18.154, 18.245);
            Vec side = axis.Normal;
            BitmapSource gold = assets.Tinted("streak", GoldFor(Formation, Theme), White);
            for (int arc = 0; arc < 4; arc++)
            {
                int sign = (arc & 1) == 0 ? -1 : 1;
                double wave = 0.74 - 0.86 * Step(t - 0.009 * arc, 17.918, 18.07);
                double width = _size * (arc < 2 ? 0.0114 : 0.0072) * (0.99 + 0.25 * swing + 1.05 * climb);
                double phase = 2.37 * arc + time * (arc < 2 ? 7 : 11);
                double loop = arc < 2 ? 0.008 : 0.019;
                double spread = arc < 2 ? 0.038 : 0.062;
                Vec fork = tip;
                const int steps = 168;
                for (int pass = 0; pass < 3; pass++)
                {
                    _mesh.BeginBatch(pass == 0 ? _art.Thunder : gold, heat * (pass == 0 ? 0.59 : pass == 1 ? 0.78 : 1));
                    for (int i = 0; i <= steps; i++)
                    {
                        double v = i / (double)steps, u = 0.703 * (1 - v);
                        double surge = 1 - Step(Math.Abs(u - wave), 0.013, 0.119);
                        double air = loop * Math.Sin(phase + u * (14 + 3 * arc)) + 0.005 * Math.Cos(u * 52 + phase);
                        double envelope = Window(u, 0, 0.085, 0.658, 0.703);
                        double bevel = EdgeAt(u) * (arc < 2 ? 1.05 : 0.61);
                        double offset = bevel + envelope * (air + 0.031 * (1 - close));
                        Vec basePoint = tip - axis * (_length * u) + side * (sign * _length * offset);
                        Vec cross = side * (sign * _length * spread * envelope);
                        double taper = Window(v, 0, 0.035, 0.963, 1);
                        if (pass == 0)
                        {
                            _mesh.Pair(i == 0, (basePoint - cross).Point, (basePoint + cross).Point,
                                new Point((arc + 0.001) * 0.25, v), new Point((arc + 0.999) * 0.25, v), taper, taper);
                            continue;
                        }
                        int row = (int)((_art.Thunder.PixelHeight - 1) * v);
                        Vec p = basePoint + cross * _art.Leader[arc, row];
                        double core = width * taper * (0.64 + 0.72 * Noise(133 * arc + i) + 1.38 * surge);
                        Row(i == 0, p, side * (core * (pass == 1 ? 3.25 : 1)), (pass == 1 ? 0.69 : 0.948) + (i % 2) * 0.043);
                        if (i == 31 + 29 * arc) fork = p;
                    }
                    _mesh.EndBatch();
                }
                Vec split = fork + (axis * (0.079 * Math.Sin(phase)) + side * (sign * (0.081 + 0.032 * Math.Cos(phase)))) * _size;
                Thunder(fork, split, sign * _size * 0.026, arc, heat * 0.76, 0.0036 * _size, 0.14);
                if (wave > 0 && wave < 0.703)
                {
                    Vec head = tip - axis * (wave * _length) + side * (sign * 0.95 * _length * EdgeAt(wave));
                    Glow(_art.Dust, head, _size * 0.18, 0.43 * heat * Window(wave, 0, 0.06, 0.58, 0.703), 0.29, _axis);
                }
            }
            double point = Window(t, 18.026, 18.075, 18.107, 18.21);
            Glow(_art.Sun, tip, _size * 0.136, 0.83 * point);
            Glow(_art.Star, tip, _size * 0.336, 0.88 * point, 0.72, _axis);
        }

        // Keep the discharge on the moving bevels. The leader texture supplies the fine bends.
        private void BladeCharge(ArrayAssets assets, Vec tip, Vec down, double breadth)
        {
            double time = _age, seed = time - 17.90;
            if (time >= 20.081) return;
            double first = Step(time, 18.852, 18.988);
            double second = Step(time, 19.203, 19.351);
            double third = Step(time, 19.553, 19.698);
            double heat = (0.30 + 0.05 * first + 0.20 * second + 0.30 * third)
                * (1 - Step(time, 20.001, 20.081));
            double reach = 0.228 * (1 + second + third);
            double draw = Step(time, 19.917, 20.071);
            Vec side = down.Normal;
            BitmapSource gold = assets.Tinted("streak", GoldFor(Formation, Theme), White);
            for (int i = 0; i < (first == 0 ? 2 : 6); i++)
            {
                double phase = seed * 3.32 + (i * 5 % 6) / 6.0;
                double life = Frac(phase), beat = Window(life, 0, 0.21, 0.785, 1);
                double live = heat * Mix(i < 2 ? 1 : 0, beat, first);
                if (live < 0.012) continue;
                int sign = (i & 1) == 0 ? -1 : 1, channel = (i + (int)phase) % 4;
                double head = (i / 2 + 0.29 * (life - 0.5)) / 3;
                double start = reach * Math.Max(0, head - 0.069);
                if (i < 2) start = Mix(0.094 + 0.11 * i + 0.079 * Math.Sin(9 * seed + i), start, first);
                double end = reach * Math.Min(1, head + 0.431);
                if (i < 2) end = Mix(start + 0.36, end, first);
                double width = _size * (0.0049 + 0.0054 * live) * (1 - 0.45 * draw);
                double sweep = 0.49 + 0.29 * Math.Sin(7 * seed + i * 2.89);
                double turn = 0.26 + first * (0.34 + 0.86 * Noise(72 * i + (int)phase));
                double curl = Math.Min(_size * 0.055, (end - start) * _length * 0.31);
                Vec fork = tip;
                for (int pass = 0; pass < 2; pass++)
                {
                    _mesh.BeginBatch(gold, live * (pass == 0 ? 0.82 : 1));
                    for (int j = 0; j <= 72; j++)
                    {
                        double v = j / 72.0, u = Mix(start, end, v);
                        int row = (int)((_art.Thunder.PixelHeight - 1) * v);
                        double bend = Mix(_art.Leader[i % 2, row], _art.Leader[channel, row], first);
                        // A short loop crosses the spine before rejoining the same cutting edge.
                        double roll = 0.94 + 0.19 * Math.Sin(18 * u + 9 * seed + i)
                            - turn * Step(0.22 - Math.Abs(v - sweep), 0, 0.22);
                        double edge = EdgeAt(u) * breadth * roll + curl * bend;
                        Vec p = tip + down * (_length * u * (1 + 0.43 * draw)) + side * (sign * edge * (1 - 0.82 * draw));
                        double taper = Window(v, 0, 0.09, 0.914, 1);
                        double r = width * (0.66 + 0.57 * Noise(131 * i + j)) * taper;
                        Row(j == 0, p, side * (r * (pass == 0 ? 4.3 : 1)), (pass == 0 ? 0.71 : 0.94) + (j & 1) * 0.046);
                        if (j == 29) fork = p;
                    }
                    _mesh.EndBatch();
                }
                if (first <= 0) continue;
                double grow = Step(life, 0, 0.37);
                Vec fling = side * (sign * (0.052 + 0.064 * Noise(i + 53 * (int)phase))) + down * (0.058 - 0.115 * life - 0.26 * draw);
                Vec split = fork + fling * (_size * grow);
                Thunder(fork, split, sign * _size * 0.026, channel, live * 0.82, width * 0.29, 0.19);
                Glow(_art.Dust, fork, 0.056 * _size, live * 0.65);
            }
        }

        private void Sonic(Vec tip, Vec axis, int half)
        {
            for (int j = 0; j < 3; j++)
            {
                double t = (_age - 18.016 - 0.076 * j) / 0.197;
                Vec p = tip - axis * (_length * (1.14 * t - 0.027));
                CloudWall(p, _size * (0.24 + 0.073 * j), 0.25, _axis + Math.PI / 2,
                    t, 0.94, _art.Steam, half);
            }
        }

        // Split the half-turn repeat rather than wrapping a UV across a rune.
        private void SealArc(Vec at, double radius, double flat, double start, double spin, double alpha, double burn, double dt = -1)
        {
            if (radius <= 2 || alpha < 0.015) return;
            BitmapSource image = Level(_art.Inscription, radius / 700);
            double gild = _age < 20.3 ? 0.4 : 0;
            for (int pass = 0; pass < (burn + gild > 0.01 ? 2 : 1); pass++)
            {
                _mesh.BeginBatch(image, alpha * (pass == 0 ? 1 : Unit(gild + burn * 2)));
                double offset = Frac((start - spin) / Math.PI);
                for (int j = 0; j < 2; j++)
                {
                    double a = j == 0 ? offset : 0, b = j == 0 ? 1 : offset;
                    if (b - a < 0.0001) continue;
                    int steps = Math.Max(8, (int)Math.Ceiling((b - a) * 80));
                    for (int i = 0; i <= steps; i++)
                    {
                        double u = Mix(a, b, i / (double)steps);
                        double consumed = Step(dt - Noise((int)(u * 16)) * 0.025, 0.002, 0.029);
                        double width = _age < 20.3 ? 0.29 : flat < 1 ? 0.293 : 0.199;
                        Vec r = Dir(start + (u - offset + j) * Math.PI) * (radius * (1 - 0.1 * consumed));
                        r.Y *= flat;
                        double heat = Unit(0.8 + gild + 1.6 * burn + 0.2 * Math.Sin(28 * u - _age * 6));
                        _mesh.Pair(i == 0, (at + r).Point, (at + r * (1 - width * (1 - consumed))).Point, new Point(u, 0), new Point(u, 1), heat, heat);
                    }
                }
                _mesh.EndBatch();
            }
        }

        private void SwordSeals(Vec tip, bool front)
        {
            for (int k = 0; k < 3; k++)
            {
                double dt = _age - (18.85 + 0.35 * k);
                double u = dt - 0.087;
                if (u < 0) continue;
                Vec at = tip + new Vec(0, 0.812 * _length * Sigils[k]);
                double collapse = Step(_age, 19.89, 20.015);
                double lockIn = Step(u, 0.071, 0.163);
                double swell = EaseOut(u / 0.077) * (1.171 - 0.181 * lockIn + 0.01 * Step(u, 0.17, 0.25));
                double radius = _size * (k == 1 ? 0.24 : 0.209) * (1 + _push) * swell * (1 - collapse * 0.63);
                double spin = (k == 1 ? -1 : 1) * (0.86 * u + 1.64 * EaseOut(u / 0.23));
                double power = Pulse(u, 0.158, 0.23);
                if (!front)
                {
                    Glow(_art.Sun, at - new Vec(0, radius * 0.2), radius * 1.12, 0.18 + power * 0.18, 0.42);
                    _mesh.BeginBatch(_art.Glint, 0.50);
                    for (int j = 0; j < 44; j++)
                    {
                        Vec edge = Dir(j * 2.4 + spin) * radius * 0.76;
                        edge.Y *= 0.28;
                        Ray(at + edge - new Vec(0, radius * (0.15 + 0.5 * Noise(j))), at + edge, radius * 0.047);
                    }
                    _mesh.EndBatch();
                }
                SealArc(at, radius, 0.28, front ? 0 : Math.PI, spin, front ? 1 : 0.78, power + Pulse(u, 0, 0.16));
                if (!front) continue;
                // The front of the nearest live seal catches a fork from the charged section.
                double bridge = Window(u, 0.072, 0.113, 0.287, 0.368) * (1 - collapse);
                if (bridge > 0.01)
                {
                    int sign = k == 1 ? -1 : 1;
                    double hotEdge = Math.Min(0.812 * Sigils[k], 0.228 * (k + 1));
                    Vec source = tip + new Vec(sign * EdgeAt(hotEdge) * 1.16, hotEdge) * _length;
                    Vec contact = at + new Vec(sign * Math.Cos(0.25 + u * 2.8), 0.28 * Math.Sin(0.25 + u * 2.8)) * (radius * 0.86);
                    Thunder(source, contact, sign * _size * 0.05, k, bridge * (0.47 + k * 0.115), _size * 0.0032, 0.67);
                    Glow(_art.Dust, contact, _size * 0.083, bridge * 0.85);
                }
                Glow(_art.Sun, at, radius * 0.75, 0.2 + power * 0.84, 0.137);
                Sparks(at, u, 54, 0.92, 0.07, 1795 + k, _art.Glint, 0.86);
            }
        }

        private double EdgeAt(double u)
        {
            return _art.Edge[(int)(Unit(0.02 + 0.95 * u) * (_art.Edge.Length - 1))];
        }

        // Each strike tempers another third of the edge. Follow the actual theme silhouette.
        private void Temper(Vec tip, double scale)
        {
            double edge = 0, glow = 0;
            for (int k = 0; k < 3; k++)
            {
                double t = _age - (18.85 + 0.35 * k);
                edge += 0.228 * Step(t, 0, 0.179);
                glow += Window(t, 0, 0.023, 0.175, 0.266);
            }
            if (edge <= 0) return;
            for (int pass = 0; pass < 2; pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Steel[1] : _art.Etching[1], pass == 0 ? 0.89 : 0.52 + 0.41 * glow);
                for (int turn = -5; turn < 0; turn++)
                {
                    double origin = 0.728 + 0.154 * turn;
                    double a = Math.Max(origin, 0.001), b = Math.Min(edge, origin + 0.154);
                    if (b <= a) continue;
                    for (int i = 0; i <= 22; i++)
                    {
                        double u = Mix(a, b, i / 22.0);
                        Vec p = tip + new Vec(0, u * _length);
                        double width = EdgeAt(u) * scale * 0.957;
                        _mesh.AddWideRow(i == 0, p.Point, new Point(width, 0), (u - origin) / 0.154, 4, 1);
                    }
                }
                _mesh.EndBatch();
            }
            Vec at = tip + new Vec(0, edge * _length);
            double hw = EdgeAt(edge) * scale;
            if (glow <= 0.01) return;
            Glow(_art.Sun, at, 3.3 * hw, glow * 0.91, 0.41);
            _mesh.BeginBatch(_art.Light, 1);
            Vec narrow = new Vec(0, _size * 0.017 * glow);
            for (int j = -6; j <= 6; j++)
            {
                double v = j / 6.0, fade = 1 - Math.Abs(v);
                Row(j == -6, at + new Vec(hw * v, 0), narrow * (0.16 + 0.84 * fade), Unit(glow) * fade);
            }
            _mesh.EndBatch();
        }

#if MAC
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
#endif
        private void Maelstrom(Vec eye, double flash)
        {
            const int bands = 10, steps = 104;
            double appear = Window(_age, 18.32, 18.79, 20.055, 20.255);
            double seal = Step(_age, 19.95, 20.185);
            double radius = 0.98 * _size * (1 + _push * 0.82) * (0.77 + 0.23 * appear) * (1 - 0.90 * seal);
            double t = _age - 18.4 + 1.13 * Step(_age, 19.92, 20.167);
            Glow(_art.Sun, eye, _size * 0.268, appear * (0.31 + 0.65 * flash), 0.39);
            for (int pass = 0; pass < (flash > 0.06 ? 3 : 2); pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Cloud : _art.CloudFire, pass == 0 ? appear : (pass == 1 ? 0.32 + 0.68 * flash : 0.70 * flash) * appear);
                for (int j = 0; j < bands; j++)
                {
                    double v = j / (double)bands, end = (j + 1) / (double)bands;
                    for (int i = 0; i <= steps; i++)
                    {
                        double u = i / (double)steps;
                        double spin = Tau * u + 0.52 * t + 0.6 * seal;
                        Vec a = Dir(spin + v * v * t * 0.64) * (radius * (1 - v * (0.87 + 0.128 * seal)));
                        Vec b = Dir(spin + end * end * t * 0.64) * (radius * (1 - end * (0.87 + 0.128 * seal)));
                        a.Y *= 0.26; b.Y *= 0.26;
                        double light = pass == 0 ? 0.83 + 0.17 * v : 0.34 + 0.58 * flash + 0.42 * Square(Math.Cos(2.5 * spin - 10 * t));
                        _mesh.Pair(i == 0, (eye + a).Point, (eye + b).Point, new Point(u, v), new Point(u, end), light, light);
                    }
                }
                _mesh.EndBatch();
            }
        }

        // Let two cloud silhouettes part over the guard.
        private void BreakFoam(Vec foot, double dt)
        {
            if (dt >= 0.422) return;
            double rise = Window(dt, 0, 0.124, 0.19, 0.388);
            double part = Step(dt, 0.03, 0.377);
            _mesh.BeginBatch(_art.Plume, Window(dt, 0, 0.064, 0.312, 0.422));
            for (int side = -1; side <= 1; side += 2)
            {
                double angle = side * (0.08 - 0.43 * part);
                double width = (0.19 + 0.028 * side + 0.107 * part) * _size;
                Vec p = foot + new Vec(side * (0.02 + 0.229 * part), 0.019 - 0.146 * rise + side * 0.016) * _size;
                Vec x = Dir(angle) * width;
                Sheet(p, x, x.Normal * 0.82, 0.49 + 0.088 * (1 - part), 5, 3, side < 0 ? 2 : 3);
            }
            _mesh.EndBatch();
        }

        private void Plume(Vec foot, double dt, bool front)
        {
            double frame = dt * 23;
            if (frame < 0 || frame >= 15) return;
            double span = _size * (0.67 + 0.29 * EaseOut(dt / 0.63));
            if (front && _age < 18.90)
            {
                BreakFoam(foot, dt);
                // The first strike stirs the last low wisp.
                if (_age > 18.872)
                {
                    _mesh.BeginBatch(_art.Plume, Step(_age, 18.872, 18.90));
                    Sheet(foot - new Vec(0, span * 0.30), new Vec(0.5 * span, 0), new Vec(0, 0.5 * span), 0.81, 5, 3, 11);
                    _mesh.EndBatch();
                }
                return;
            }
            for (int k = (int)frame; k <= (int)frame + 1 && k < 15; k++)
            {
                double fade = 1 - Math.Abs(k - frame);
                double top = front ? 0.49 : 0;
                double u = (k % 5) * 0.2;
                int bands = front ? 9 : 1;
                for (int b = 0; b < bands; b++)
                {
                    double low = b < 8 ? top + 0.032 * b : 0.746;
                    double high = b == bands - 1 ? 1 : low + 0.032;
                    _mesh.BeginBatch(_art.Plume, fade * (front ? Step(low + 0.016, top, 0.72) : 1));
                    for (int j = 0; j < 2; j++)
                    {
                        double v = j == 0 ? low : high;
                        Vec p = foot + new Vec(0, span * (v - 0.8));
                        double y = (k / 5 + v) / 3;
                        _mesh.AddRow(j == 0, p.X, p.Y, 0.5 * span, 0, new Point(u, y), new Point(u + 0.2, y), 0.81);
                    }
                    _mesh.EndBatch();
                }
            }
        }

        private void DistantThunder(bool cloud)
        {
            for (int k = 0; k < 3; k++)
            {
                double since = _age - (18.85 + 0.35 * k);
                if (since < 0 || since > 0.29) continue;
                double flash = Flash(since), width = (0.014 + k * 0.0026) * _size;
                for (int j = 0; j < 1 << k; j++)
                {
                    double x = j == 0 ? 0.092 : j == 1 ? 0.891 : j == 2 ? 0.471 : 0.675;
                    Vec far = Screen(x + 0.013 * (k - 1), j == 0 || j == 1 ? 0.693 : 0.754) + _shake;
                    Vec origin = Screen(0.32 + (x - 0.32) * 0.67, 0.029) + _shake;
                    origin.X = far.X + Clamp(origin.X - far.X, -0.323 * _screenH, 0.323 * _screenH);
                    double offset = Math.Abs(origin.X - Screen(0.32, 0).X) / _size;
                    origin.Y += (offset > 0.80 ? -0.11 : -0.01 + 0.04 * Noise(j + k * 5)) * _size;
                    if (cloud)
                    {
                        Vec root = origin + (far - origin).Unit() * (0.092 * _size);
                        Glow(_art.Sun, root, _size * 0.25, flash * 0.32, 0.57);
                        continue;
                    }
                    Thunder(origin, far, _size * 0.127 * (j % 2 == 1 ? 1 : -1), (k + j) % 2, flash * 0.93, width * 0.54);
                    Sparks(far, since, 71, 1.09, 0.055, j * 933 + k, _art.Glint, 1);
                    Glow(_art.Sun, far, _size * 0.215, flash * 0.91, 0.33);
                    Glow(_art.Star, far, _size * 0.187, flash);
                }
            }
        }

        private void Ascent(ArrayAssets assets, double thunder, double exit)
        {
            double t = _age, h = _screenH, dt = t - 18.42;
            Vec eye = Screen(0.32, 0.029) + _shake;
            Vec foot = Screen(0.32, 0.785) + _shake;
            Maelstrom(eye, 0.69 * thunder + 0.26 * exit + 0.27 * Window(t, 18.73, 18.771, 18.78, 18.85));
            DistantThunder(true);
            double heave = Window(t, 18.297, 18.42, 18.463, 18.72);
            if (heave > 0)
            {
                Vec ridge = foot - new Vec(0, 0.065 * _size * heave);
                _mesh.BeginBatch(_art.Plume, heave);
                Sheet(ridge - new Vec(0, 0.075 * _size), new Vec(0.46 * _size, 0),
                    new Vec(0, 0.234 * _size), 0.87, 5, 3, 0);
                _mesh.EndBatch();
                double pressure = Window(t, 18.302, 18.391, 18.427, 18.507);
                _mesh.BeginBatch(_art.Dart, 0.94 * pressure);
                for (int i = 0; i < 9; i++)
                {
                    Vec shaft = Dir((i - 4) * 0.33 - 1.57 + 0.19 * Noise(i));
                    double reach = (0.17 + 0.25 * Noise(i + 13)) * _size * pressure;
                    Vec root = ridge + new Vec((i - 4) * _size * 0.026, 0.073 * _size);
                    for (int j = 0; j <= 8; j++)
                    {
                        double s = j / 8.0;
                        Row(j == 0, root + shaft * (reach * s), shaft.Normal * (_size * (0.015 + 0.081 * s)),
                            0.87 - 0.83 * s, (1 - s) * Step(s, 0, 0.14));
                    }
                }
                _mesh.EndBatch();
                Glow(_art.Jade, ridge, (0.27 + 0.41 * pressure) * _size, Math.Max(0.69 * pressure, heave * (0.87 - 0.28 * pressure)), 0.393);
                Glow(_art.Star, ridge, (0.25 + 0.24 * pressure) * _size, heave);
            }
            Plume(foot, dt, false);
            double flick = 0;
            for (int k = 0; k < 3; k++)
            {
                double lockIn = t - (19.095 + 0.35 * k);
                flick += Pulse(lockIn, 0, 0.10) * Math.Cos(83 * lockIn);
            }
            double rise = Unit(dt / 0.14);
            double y = 0.80 - 0.59 * _push - 0.701 * (1 - Square(1 - rise)) + 0.101 * Step(dt, 0.14, 0.3);
            double leave = Square(Unit((t - 19.942) / 0.144));
            y += 0.029 * Window(t, 19.865, 19.941, 19.944, 20.035) - 1.42 * leave;
            Vec tip = Screen(0.32, y) + _shake + new Vec(0.005, 0.006) * (flick * _size);
            _length = h * (1.073 - 0.262 * Step(dt, 0.142, 0.365) - 0.13 * leave) * (1 + _push);
            _tipX = tip.X; _tipY = tip.Y;
            if (dt >= 0 && t < 20.1)
            {
                var image = assets.Giant(Theme.Key)[0];
                double scale = _length * 1.05;
                double breadth = scale * (1 + 0.142 * Step(dt, 0.14, 0.365));
                Vec half = new Vec(breadth * image.PixelWidth * 0.5 / image.PixelHeight, 0);
                SwordSeals(tip, false);
                Glow(_art.Jade, tip + new Vec(0, 0.30 * _length), 0.139 * _size, 0.33 + 0.37 * thunder, 3.75);
                Picture(image, tip + new Vec(0, _length * 0.505), half, new Vec(0, scale * 0.5), 1, 0.78 + 0.21 * thunder);
                Temper(tip, breadth);
                _mesh.BeginBatch(_art.Dart, 0.85);
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int j = 0; j <= 98; j++)
                    {
                        double u = 0.00696 * j;
                        Vec p = tip + new Vec(sign * EdgeAt(u) * breadth, u * _length);
                        Row(j == 0, p, new Vec(_size * 0.0047, 0), 0.90 + 0.067 * (j % 2));
                    }
                _mesh.EndBatch();
                BladeCharge(assets, tip, new Vec(0, 1), breadth);
                SwordSeals(tip, true);
            }
            Plume(foot, dt, true);
            Sparks(foot, dt, 196, 1.94, 0.11, 738, _art.Dart, 1);
            if (dt >= 0 && dt < 0.31)
            {
                Glow(_art.Sun, tip, _size * 0.17, 0.60 * Pulse(dt, 0, 0.23));
                _mesh.BeginBatch(_art.Dart, 0.87 * (1 - Step(dt, 0.13, 0.31)));
                for (int i = 0; i < 54; i++)
                {
                    Vec p = tip + new Vec((Noise(i) - 0.5) * _size * 0.27, _size * 0.70 * Noise(i + 732));
                    Ray(p + new Vec(0, 0.28 * _size), p, _size * 0.0044);
                }
                _mesh.EndBatch();
            }
            if (t < 18.68) return;
            for (int k = 0; k < 3; k++)
            {
                double since = t - (18.85 + 0.35 * k);
                if (since < -0.09 || since > 0.292) continue;
                double flash = Flash(since);
                double approach = Window(since, -0.09, -0.033, 0, 0.035);
                Vec start = eye + new Vec((k - 1) * 0.068, -0.041) * _size;
                double width = (0.019 + k * 0.0024) * _size;
                Thunder(start, tip, _size * 0.049, since < 0 ? 2 : k % 2, flash + 0.46 * approach, width);
                if (since < 0) continue;
                Glow(_art.Sun, tip, 0.19 * _size, flash);
                Glow(_art.Star, tip, 0.39 * _size, flash, 1, 0.4);
                Sparks(tip, since, 119, 0.97, 0.039, k * 703 + 47, _art.Glint, 0.95);
                Vec guard = tip + new Vec(0, _length * 0.699);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vec root = tip + new Vec(sign * 0.028 * _size, 0);
                    Vec tail = guard + new Vec(sign * _size * 0.067, 0);
                    Thunder(root, tail, sign * _size * 0.108, sign < 0 ? 0 : 1, flash * 0.93, width * 0.42);
                }
                Glow(_art.Sun, guard, _size * 0.214, flash * 0.67, 0.38);
                Glow(_art.Sun, tip, _size * 0.134, flash);
            }
            double cord = Window(t, 19.627, 19.696, 19.976, 20.013);
            if (cord > 0 && tip.Y > eye.Y)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vec root = eye + new Vec(side * (0.042 + 0.011 * Math.Sin(t * 26)), -0.009) * _size;
                    Thunder(root, tip, side * _size * 0.026, side > 0 ? 2 : 1, 0.81 * cord, _size * 0.0033, 0.76);
                }
                Glow(_art.Sun, eye, 0.14 * _size, 0.45 * cord, 0.41);
                Glow(_art.Dust, tip, 0.115 * _size, 0.82 * cord);
            }
            if (exit > 0)
            {
                double span = 1 - Step(t, 20.046, 20.171);
                // Short rows keep the two halves symmetric under affine UV interpolation.
                _mesh.BeginBatch(_art.Dart, exit);
                for (int pass = 0; pass < 3; pass++)
                {
                    double width = span * _size * (pass == 0 ? 0.29 : pass == 1 ? 0.092 : 0.025);
                    for (int i = 0; i <= 40; i++)
                    {
                        double u = i / 40.0;
                        Vec at = eye + new Vec(0, h * (1 - 1.061 * u));
                        double w = width * (0.025 + u * (0.35 + 0.625 * u));
                        Row(i == 0, at, new Vec(w, 0), 0.12 + 0.81 * u, Step(u, 0, 0.32));
                    }
                }
                _mesh.EndBatch();
                Glow(_art.Sun, eye, _size * 0.284 * (0.3 + span), exit, 0.42);
                CloudWall(eye, _size, 0.26, 0, (t - 20.018) / 0.22, exit * 0.61, _art.Flame);
            }
        }

        private void Freeze()
        {
            bool white = _age < 22.25;
            Vec axis = BladeAxis(), tip = _lens.At(axis, TipDepth());
            Picture(_art.Mask, Screen(0.5, 0.5), new Vec(_screenW, 0), new Vec(0, _screenH), 1, white ? 1 : 0);
            _mesh.BeginBatch(_art.Wedge, 1);
            for (int i = 0; i < 174; i++)
            {
                Vec r = Dir(Noise(i) * Tau);
                double near = (0.45 + 0.61 * Noise(i + 403)) * _size;
                double point = 1.58 / _pixelScale;
                double width = point + _size * (0.002 + 0.016 * Math.Pow(Noise(i + 107), 4));
                Row(true, tip + r * near, r.Normal * point, 0.25, white ? 0 : 1);
                Row(false, tip + r * (_screenW + _screenH), r.Normal * width, 0.75, white ? 0 : 1);
            }
            _mesh.EndBatch();
            SetBands();
            if (white)
            {
                Rims(-1, 1, true);
                Shell(1, true);
                Blade(TipDepth(), axis, 1, true);
                Rims(1, 1, true);
            }
            _mesh.BeginBatch(_art.Mask, 1);
            for (int k = 0; k < 3; k++)
            {
                for (int i = 0; i <= 144; i++)
                {
                    double q = Tau * i / 144;
                    Vec r = Dir(q);
                    double w = Math.Max(0.86 / _pixelScale, (white ? 0.072 : 0.012) * _unit * (1 + Math.Sin(3 * q + k)));
                    Row(i == 0, _star + r * Outer[k] * _unit, r * w, 0.43 + (i % 2) * 0.1, white ? 0 : 1);
                }
            }
            if (!white)
            {
                for (int i = -1; i <= 1; i++)
                    Ray(tip, _lens.At(axis + Cut * (3.95 * i), 2), 0.003 * _size, 1, 0.4);
            }
            for (int i = 0; i < 24; i++)
            {
                Vec r = Dir(i * 2.39996);
                Row(true, tip, r.Normal * (1.04 / _pixelScale + _size * Noise(i + 17) * 0.003), 0.01);
                Row(false, tip + r * _size * (0.041 + 0.19 * Noise(i + 52)), r.Normal * (0.86 / _pixelScale), 0.99);
            }
            _mesh.EndBatch();
            Glow(_art.WhiteCrack, tip, 0.82 * _size, 1, 1, 0.20);
        }

        // The blade exits along the optical axis. The core holds for two frames before it opens.
        private void Pierce(double dt)
        {
            Vec axis = BladeAxis(), forward = axis.Unit() * -1;
            if (dt < 0.056) Blade(TipDepth(), axis, 1, false);
            if (dt < 0.060)
            {
                double drive = Square(Unit(dt / 0.084));
                Vec start = _star - forward * (_size * (0.44 - 0.41 * Step(dt, 0, 0.05)));
                Vec tip = _star + forward * (_screenH * 1.74 * drive);
                Vec tail = Mix(start, tip, Step(dt, 0.033, 0.060));
                double width = _size * (0.009 + 0.109 * Step(dt, 0.009, 0.052));
                _mesh.BeginBatch(_art.Dart, Step(dt, 0, 0.029));
                Ray(tail, tip, width, 1, 0.36);
                Ray(tail, tip, width * 0.47, 1, 0.49);
                _mesh.EndBatch();
                Glow(_art.Jade, tip, _size * 0.19, Step(dt, 0.019, 0.054));
                Glow(_art.Sun, _star, _size * 0.36, 0.44 * (1 - Step(dt, 0.036, 0.060)));
            }
            double slice = Window(dt, 0.034, 0.060, 0.15, 0.185);
            if (slice < 0.01) return;
            Vec half = Cut * (_unit * (1.04 + 0.42 * Step(dt, 0.14, 0.18)));
            _mesh.BeginBatch(_art.Glint, slice);
            Ray(_star - half, _star + half, 0.014 * _size, 1, 0.75);
            Ray(_star + half, _star - half, 0.014 * _size, 1, 0.75);
            _mesh.EndBatch();
            Picture(_art.Mask, _star, half, Cut.Normal * (1.24 * slice / _pixelScale), 1);
        }

        private void Fireball(double dt)
        {
            double open = Step(_age, 22.446, 22.525);
            if (open <= 0) return;
            double phase = 24 * Unit((Math.Min(_age, 23.2) - 22.446) / 0.734);
            int frame = (int)phase;
            double cool = Step(_age, 22.91, 23.084);
            double r = _size * (0.25 + 0.51 * EaseOut(dt / 0.41)) * open * (1 - 0.986 * cool);
            Vec x = Dir(0.12) * r;
            for (int i = 0; i < 2 && frame + i <= 24; i++)
            {
                _mesh.BeginBatch(_art.Burst, (1 - Step(cool, 0.88, 1)) * (i == 0 ? 1 - Frac(phase) : Frac(phase)));
                Sheet(_star, x, x.Normal, 1 - 0.86 * cool, 5, 5, frame + i);
                _mesh.EndBatch();
            }
            double hot = open * (1 - Step(_age, 22.56, 22.92));
            Glow(_art.Rays, _star, _size * 1.21, 0.42 * hot, 1, dt * 0.68);
            Glow(_art.Sun, _star, r * 1.24, 0.61 * hot);
            Glow(_art.Sun, _star, r * 1.91, 0.72 * hot, 0.16, -0.03);
            Glow(_art.Star, _star, r * 0.77, hot, 1, 0.46);
        }

        private void Wreckage(double dt)
        {
            if (_age <= 22.446) return;
            double launch = Unit((_age - 22.446) * 7.5);
            double flight = (1 - Math.Pow(1 - launch, 6)) * Step(launch, 0, 0.34);
            double heat = 1 - 0.84 * Step(launch, 0.115, 0.43) - 0.16 * Step(launch, 0.28, 1);
            for (int k = 0; k < 2; k++)
            {
                double t = dt - 0.052 * k;
                double z = 1 - (2.33 + k * 0.29) * t;
                if (z <= 0.068) continue;
                double mag = 1 / z;
                Vec v = k == 0 ? new Vec(-0.75, 0.39) : new Vec(0.64, -0.37);
                Vec p = _star + v * (_size * mag * (0.092 + t * 0.33) * flight);
                double r = _size * 0.121 * mag * flight;
                Vec x = Dir((k == 0 ? 0.52 : 0.17) + (k == 0 ? -3.2 : 3.3) * t) * r;
                Vec y = x.Normal * (0.64 + 0.11 * Math.Sin(17 * t));
                _mesh.BeginBatch(_art.Wreck, 1);
                Sheet(p, x, y, 0.43 + 0.50 * z, 2, 1, k);
                _mesh.EndBatch();
                if (heat > 0.01)
                {
                    _mesh.BeginBatch(_art.WreckHeat, heat);
                    Sheet(p, x, y, 1, 2, 1, k);
                    _mesh.EndBatch();
                }
            }
        }

        private void Detonation()
        {
            double dt = BlastTime(), fall = 1 - Step(_age, 22.68, 23.19);
            double wave = 0.77 * Window(dt, 0, 0.133, 0.157, 0.316) - 0.24 * Window(dt, 0.163, 0.321, 0.338, 0.416);
            ForeCloud(0.71 + 0.21 * fall, wave);
            if (fall > 0)
            {
                SetBands();
                // Quads use Sheet. The meshes need the same split with interpolated UVs.
                _mesh.CutNormal = (Cut.Normal * _half).Point;
                _mesh.CutOrigin = _star.Point;
                _mesh.CutOffset = _slide.Point;
                _mesh.CutX = _basis.Point;
                _mesh.CutY = _tilt.Point;
                Rims(-1, 1, false);
                Vec foot = Screen(0.60, 0.737 + 0.068 * wave) + _shake;
                CloudWall(foot, 1.35 * _size, 0.28, 0, dt / 0.51, 1, _art.Flame);
                CloudWall(foot, 0.99 * _size, 0.26, 0, (dt - 0.071) / 0.48, 0.88, _art.Flame);
                Shell(1, false);
                double sparks = dt - 0.146 + 0.008 * Step(dt, 0.146, 0.186);
                Sparks(_star, sparks, 532, 3.08, 0.108, 353, _art.Glint, fall);
                Sparks(_star, sparks, 184, 1.31, 0.13, 2789, _art.Ash, fall);
                Rims(1, 1, false);
                _mesh.CutNormal = new Point();
            }
            if (_age < 23.17)
            {
                double dust = Window(_age, 22.45, 22.62, 22.94, 23.17);
                double cool = Step(_age, 22.847, 22.99);
                double drift = Math.Max(0, _age - 22.847);
                for (int pass = 0; pass < 2; pass++)
                {
                    double opacity = pass == 0 ? 0.64 * (1 - cool) : 0.48 * cool;
                    if (opacity < 0.01) continue;
                    _mesh.BeginBatch(pass == 0 ? _art.Plume : _art.Smoke, dust * opacity);
                    for (int i = 0; i < 11; i++)
                    {
                        Vec dir = Dir(i * 2.4 + drift * 0.21);
                        double spread = _size * (0.19 + Noise(i + 813) * 0.24) * EaseOut(dt / 0.382) * (1 + drift * 2.6);
                        Vec p = _star + dir * (spread * (0.58 + drift * 0.76));
                        int frame = 5 + (int)(Math.Min(dt, 0.34) * 14 + 2 * Noise(i));
                        Sheet(p, dir.Normal * spread, dir * (-spread * 0.93), pass == 0 ? 0.44 : 1, 5, 3, frame);
                    }
                    _mesh.EndBatch();
                }
                double fire = 1 - Step(_age, 22.847, 23.077);
                Glow(_art.Rays, _star, 1.16 * _size * fire, dust * 0.41 * (1 - cool), 0.87, 0.57 + dt * 0.42);
                Glow(_art.Sun, _star, 0.48 * _size * fire, dust * 0.55 * fire);
                // Short red spokes cool with the core. No rays survive the cut.
                if (cool > 0 && fire > 0.02)
                {
                    _mesh.BeginBatch(_art.Sun, 0.63 * cool * fire);
                    for (int i = 0; i < 28; i++)
                    {
                        Vec x = Dir(2.4 * i + dt * 0.42) * (_size * (0.24 + Noise(i) * 0.47) * fire);
                        Sheet(_star + x * 0.49, x, x.Normal * (0.038 * fire), 1, 4, 4, (int)(fire * 6));
                    }
                    _mesh.EndBatch();
                }
            }
            if (_age > 22.86 && _age < 23.66)
            {
                double t = _age - 22.86;
                _mesh.BeginBatch(_art.Glint, Window(t, 0, 0.135, 0.41, 0.80));
                for (int i = 0; i < 125; i++)
                {
                    Vec p = _star + Dir(i * 2.4) * (_size * (0.13 + 0.78 * Noise(i)));
                    Vec driftDown = new Vec(0.022 * Math.Sin(i + t * 4), (0.14 + 0.16 * Noise(i + 37)) * (t + t * t));
                    double r = _size * (0.002 + 0.01 * Square(Noise(i + 16)));
                    Sheet(p + driftDown * _size, new Vec(-0.123 * r, -r), new Vec(0.47 * r, 0), 0.64 + 0.32 * Math.Sin(t * 14 + i));
                }
                _mesh.EndBatch();
            }
            Fireball(dt);
            double embers = 1 - Step(_age, 22.877, 23.154);
            for (int i = 0; i < 3; i++) Chips(i, embers);
            double blaze = Window(dt, 0.146, 0.194, 0.26, 0.323);
            Glow(_art.Sun, _star, _size * 0.64, blaze);
            Glow(_art.Sun, _star, _size * 0.46, blaze);
            Wreckage(dt);
            if (dt < 0.185) Pierce(dt);
        }

        private void OpenSky()
        {
            double t = _age - 23.2;
            int halves = _age < 22.65 ? 1 : 2;
            Vec centre = new Vec(), x = new Vec(), y = new Vec();
            double flare = 0.06 + 0.94 * Step(_age, 22.446, 22.535);
            flare *= 1 - Step(_age, 22.52, 22.92);
            double drop = Math.Pow(Unit((t - 0.142) / 1.128), 2.12);
            double shear = Step(_age, 22.65, 22.735), click = Step(t, 0.06, 0.093);
            for (int i = 0; i < halves; i++)
            {
                int sign = i * 2 - 1;
                _half = halves == 1 ? 0 : sign;
                double side = sign < 0 ? 0.60 : 0.40;
                double reach = Cut.Normal.Dot(new Vec(_screenW * side, _screenH * (sign < 0 ? 0.45 : 0.55)));
                _basis = Dir(drop * (sign < 0 ? -0.061 : 0.068));
                _tilt = _basis.Normal * (1 - drop * 0.18) - _basis * (sign * 0.075 * drop);
                _slide = Cut.Normal * (sign * (0.0037 * click * _size + drop * reach * 1.22))
                    + Cut * (sign * _size * (0.0041 * shear + 0.0038 * click + 0.254 * drop));
                double terrain = 0.63 + 0.21 * Step(_age, 22.61, 23.14);
                Skyline(0, 0.43 * flare, terrain, out centre, out x, out y);
                Detonation();
                if (halves == 1) return;
                for (int j = 0; j < 9; j++)
                {
                    double place = ((j + Noise(103 * j + 2) * 0.79) / 9 - 0.56) * 1.93;
                    double spark = t - 0.061 - Noise(j * 13 + 2) * 0.271;
                    double power = Window(spark, 0, 0.047, 0.075, 0.351);
                    if (power < 0.01) continue;
                    double scale = (0.126 + 0.279 * Noise(97 * j + 2)) * _size * EaseOut(spark / 0.183);
                    Vec p = _star + Cut * (place * _size);
                    Vec arm = Dir(Noise(19 * j) * Tau) * scale;
                    Picture(_art.Crack, p, arm, arm.Normal * (j % 2 == 0 ? -0.73 : 0.84), power);
                }
                _half = 0;
                if (t > 0) Rift(_star + _slide, RotateSky(Cut).Unit(), sign, t, drop);
            }
            if (t > 0.12) Glass(centre, x, y, t);
            double hush = Window(t, -0.006, 0.009, 0.06, 0.107);
            if (hush > 0) Picture(_art.Mask, Screen(0.5, 0.5), new Vec(_screenW, 0), new Vec(0, _screenH), 0.84 * hush, 0);
        }

        private void Rift(Vec p, Vec d, int sign, double t, double drop)
        {
            double reveal = Step(t, 0.19, 0.57);
            double depth = (sign < 0 ? 0.075 : 0.055) * _size;
            Vec n = d.Normal * -sign;
            Vec lip = p + n * (depth * reveal);
            double span = _screenW + _screenH;
            // The two shadows must leave the middle of even a narrow opening clear.
            double gap = Math.Max(0, 1.22 * drop * Cut.Normal.Dot(new Vec(_screenW, _screenH)) +
                0.0074 * _size - 0.13 * reveal * _size);
            Vec shade = n * Math.Min(0.175 * gap, 0.064 * _size);
            Picture(_art.Shade, lip + shade, d * (span * 1.3), shade, reveal);
            double tile = depth * 2048 / 192;
            int count = (int)Math.Ceiling(span * 0.57 / tile);
            if (reveal > 0)
            {
                _mesh.BeginBatch(_art.Rift, 1);
                for (int i = -count; i <= count; i++)
                {
                    Vec centre = Mix(p, lip, 0.5) + d * ((i + sign * 0.39) * tile);
                    Sheet(centre, d * (0.5001 * tile), n * (0.5 * reveal * depth), 1 - drop * 0.49);
                }
                _mesh.EndBatch();
            }
            EdgeLight(p, d, Step(t, 0.06, 0.11) * (1 - 0.45 * drop), 0.78);
        }

        private void EdgeLight(Vec p, Vec dir, double alpha, double size)
        {
            if (alpha < 0.01) return;
            double span = _screenW + _screenH;
            double r = Math.Max(0.8, _size * 0.0013) * size;
            _mesh.BeginBatch(_art.Glint, 0.69 * alpha);
            Ray(p - dir * span, p + dir * span, 42 * r, 1, 0.67);
            Ray(p + dir * span, p - dir * span, 13 * r, 1, 0.89);
            _mesh.EndBatch();
            Picture(_art.Mask, p, dir * span, dir.Normal * r, alpha);
        }

        // The front keeps its patch of sky. The back reflects the cloud deck.
        private void Glass(Vec centre, Vec x, Vec y, double t)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Rift : pass == 1 ? _art.Sky : _art.Glint, 1);
                for (int j = 0; j < 61; j++)
                {
                    int id = j * 11;
                    double u = t - 0.135 - 0.372 * Noise(id);
                    if (u <= 0) continue;
                    int sign = j % 2 == 0 ? -1 : 1;
                    double along = (Noise(id + 1) * 2.1 - 1.13) * Math.Min(_screenW * 0.61, _screenH * 0.93);
                    Vec pivot = _star + Cut * along;
                    double r = _size * (0.0075 + 0.0525 * Math.Pow(Noise(id + 3), 0.74)) * Step(u, 0, 0.052);
                    Vec v = new Vec(Noise(id + 5) * 0.52 - 0.26, sign * (0.08 + 0.42 * Noise(id + 7)) + 2.29 * u);
                    Vec p = pivot + v * (u * _screenH) + Cut.Normal * (sign * _size * 0.073 * Step(t, 0.16, 0.56));
                    if (p.Y > _origin.Y + _screenH + r * 2) continue;
                    double angle = sign * u * (2.1 + 6 * Noise(id + 6));
                    double twist = u * (6 + 8 * Noise(id + 2));
                    Vec a = Dir(angle), b = a.Normal * Math.Cos(twist);
                    Vec l = a * Cut.X + b * Cut.Y, n = b * Cut.X - a * Cut.Y;
                    _clipA[0] = p - l * r; _clipA[1] = p + l * r;
                    _clipA[2] = p + (l * (0.46 - 0.42 * Noise(id + 4)) + n * (sign * (0.57 + 0.67 * Noise(id + 8)))) * r;
                    _clipA[3] = p + (l * (-0.33 - 0.5 * Noise(id + 9)) + n * (sign * (0.17 + 0.51 * Noise(id + 10)))) * r;
                    if (pass == 0)
                    {
                        Vec h = l.Normal.Unit() * (r * 0.123 * Math.Sin(twist));
                        Sheet(p + h, l * r, h, 1);
                    }
                    else if (pass == 1 && Math.Cos(twist) < 0)
                    {
                        double w = _size * (0.37 + 0.23 * Noise(id + 8));
                        Vec d = a * (0.32 - 0.64 * Noise(id + 7)) - b * (0.128 + 0.033 * Math.Sin(twist));
                        Sheet(p + d * w, a * (0.5 * w), b * (0.375 * w), 0.94, 1, 1, 0, 4);
                    }
                    else if (pass == 1)
                    {
                        Vec d = centre - pivot;
                        Sheet(p + a * d.X + b * d.Y, a * x.X, b * y.Y, 0.64 + 0.36 * Math.Abs(Math.Cos(twist)), 1, 1, 0, 4);
                    }
                    else
                    {
                        Ray(_clipA[0], _clipA[1], 0.099 * r, 1, 0.7);
                        Ray(_clipA[1], _clipA[2], 0.055 * r, 0.68, 0.69);
                    }
                }
                _mesh.EndBatch();
            }
        }

        private void Scar()
        {
            double left = Math.Min(0.60 * _screenW / Cut.X, -0.55 * _screenH / Cut.Y);
            double right = Math.Min(0.40 * _screenW / Cut.X, -0.45 * _screenH / Cut.Y);
            double length = 0.35 * _screenW;
            double head = Mix(-left, right + 1.12 * length, Unit((_age - 22.62) / 0.08));
            double edge = Math.Min(head, Mix(right, -left, Unit((_age - 24.303) / 0.267)));
            Vec d = Cut * (0.5 * (left + edge));
            Vec centre = _star + Cut * (0.5 * (edge - left));
            double glow = 1 - Step(_age, 24.48, 24.592);
            double strength = 1 - Window(_age, 23.133, 23.203, 24.08, 24.29);
            if (_age < 22.70)
            {
                Vec front = _star + Cut * head;
                Vec h = Cut * (length * 0.525);
                Glow(_art.Jade, front - h, length * 0.79, 0.77, 0.165, CutAngle);
                Picture(_art.Slash, front - h, h.Normal * (_art.Slash.PixelWidth / (double)_art.Slash.PixelHeight), h * -1, 1);
                Glow(_art.Star, front, 0.279 * _size, 1, 1, CutAngle);
            }
            _mesh.BeginBatch(_art.Glint, glow * strength);
            for (int i = -1; i <= 1; i += 2)
            {
                Ray(centre, centre + d * i, _size * 0.046, 1, 0.61);
                Ray(centre + d * i, centre, _size * 0.013, 1, 0.90);
            }
            _mesh.EndBatch();
            Picture(_art.Mask, centre, d, Cut.Normal * Math.Max(0.8, _size * 0.00124), glow * strength);
            double stroke = Window(_age, 22.65, 22.7, 22.79, 23.21);
            if (stroke > 0.01)
            {
                _mesh.BeginBatch(_art.Glint, stroke);
                for (int j = 0; j < 218; j++)
                {
                    Vec at = _star + Cut * (_size * (2.1 * Noise(j + 1) - 1.14));
                    double t = _age - 22.62 - 0.08 * ((at - _star).Dot(Cut) + left) / (right + left + 1.12 * length) - Noise(j + 2) * 0.19;
                    if (t <= 0 || t > 0.26) continue;
                    Vec speed = Dir(j * 2.4) * (_size * (0.03 + Noise(j) * 0.41));
                    Ray(at + speed * (t * 0.75), at + speed * t, _size * 0.003 * (1 - t / 0.26));
                }
                _mesh.EndBatch();
            }
            Glow(_art.Sun, _star, _size * 0.48, 0.63 * stroke, 0.47, CutAngle);
            Glow(_art.Star, _star, _size * 0.29, stroke, 1, CutAngle);
        }

        private struct PointerSample
        {
            public double Time;
            public Vec Position;
        }

        private readonly List<PointerSample> _history = new List<PointerSample>(96);

        // All windows share a desktop sample. Rewinding starts a new path.
        private void RecordPointer(double time)
        {
            int last = _history.Count - 1;
            if (last >= 0 && time == _history[last].Time) return;
            if (last >= 0 && time < _history[last].Time) _history.Clear();
            if (time < 23.62) return;
            while (_history.Count > 1 && _history[1].Time < time - 0.6) _history.RemoveAt(0);
            _history.Add(new PointerSample { Time = time, Position = new Vec(PointerX, PointerY) });
        }

        // Integrate a delayed interval of the path. A fast flick must not move the whole train at once.
        private Vec Follow(double phase)
        {
            int last = _history.Count - 1;
            // Keep the full path window through the last turn, then close it at the hot spot.
            double span = 0.36 * (1 - Step(phase, 0.58, 0.691));
            if (last == 0 || span < 0.0001) return _history[last].Position;
            double end = _age - 0.216 * (1 - Unit(phase / 0.692));
            double start = end - span;
            Vec sum = new Vec();
            for (int i = last; i > 0; i--)
            {
                PointerSample a = _history[i - 1], b = _history[i];
                if (a.Time >= end) continue;
                double lo = Math.Max(start, a.Time), hi = Math.Min(end, b.Time);
                double u = (0.5 * (lo + hi) - a.Time) / (b.Time - a.Time);
                sum += Mix(a.Position, b.Position, u) * (hi - lo);
                if (lo == start) return sum * (1 / span);
            }
            return (sum + _history[0].Position * (Math.Min(end, _history[0].Time) - start)) * (1 / span);
        }

        // Spread each pointer movement over the time left when it occurred.
        // A single shrinking window would compress a late flick into two frames.
        private Vec Land(double phase)
        {
            int last = _history.Count - 1;
            double remaining = Math.Max(0, 0.692 - phase) / 1.19;
            Vec p = _history[last].Position;
            for (int i = last; i > 0; i--)
            {
                PointerSample a = _history[i - 1], b = _history[i];
                double since = _age - 0.5 * (a.Time + b.Time);
                double total = remaining + since, room = Math.Min(1, total / 0.55);
                double start = Math.Min(0.216, 0.27 * total * room * room);
                double end = Math.Min(0.576, Math.Min(total * (0.6 + 0.148 * room), 0.27 * total + 0.263));
                if (since >= end) break;
                p -= (b.Position - a.Position) * (1 - Unit((since - start) / (end - start)));
            }
            return p;
        }

        private struct Homeward
        {
            public Vec Start, Out, Bend, Tangent, In, End, Pointer, Inset;
            public double Run, Angle, Radius;

            public Vec At(double phase)
            {
                if (phase < 0) return Start + Cut * (phase * Run);
                if (phase < 0.339)
                {
                    bool peel = phase < 0.093;
                    double u = peel ? phase / 0.093 : (phase - 0.093) / 0.246, v = 1 - u;
                    Vec a = peel ? Start : Bend, b = peel ? Out : Bend + Tangent;
                    Vec c = peel ? Bend - Tangent * 0.36 : In, d = peel ? Bend : End;
                    return a * (v * v * v) + b * (3 * v * v * u) + c * (3 * v * u * u) + d * (u * u * u);
                }
                double q = Unit((phase - 0.339) / 0.353);
                double turn = Angle + 0.75 * Tau * q * (0.61 + 0.39 * q);
                return Pointer + Inset * (1 - q * q * q) + Dir(turn) * (Radius * (1 - q * q * (1.48 - 0.48 * q)));
            }
        }

        private void Return(Vec pointer, double cursorSize)
        {
            double t = _age - 24.25;
            double left = Math.Min(0.6 * _screenW / Cut.X, -0.55 * _screenH / Cut.Y);
            double right = Math.Min(0.4 * _screenW / Cut.X, -0.45 * _screenH / Cut.Y);
            double length = _size * 0.15;
            BitmapSource sheet = _art.ReturnSteel;
            // The leading end stays put when the pointer crosses the bisector.
            Homeward path = new Homeward();
            path.Start = _star + Cut * (right - _size * 0.204);
            path.Radius = 0.26 * _size;
            path.Run = (right + left - _size * 0.336) / 0.576;
            path.Out = path.Start + Cut * (_size * 0.151);
            path.Bend = path.Start + new Vec(0.135, 0.218) * _size;
            path.Tangent = new Vec(-0.067, 0.435) * _size;
            // The turn travels with the flash. The formation launches together after the last tip turns.
            double advance = 1.19 * (t <= 0.724 ? 0.032 * Square(Unit((t - 0.66) / 0.064))
                : t - 0.692 + 0.072 * Step(t, 0.724, 1.05));
            Vec final = new Vec(), face = new Vec();
            double finalSize = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                _mesh.BeginBatch(pass == 0 ? _art.Dart : sheet, 1);
                for (int i = WheelCount - 1; i >= 0; i--)
                {
                    int lane = i % 3 - 1;
                    double rank = (i / 3 + 0.33 * (lane + 1) + 0.113 * Noise(i + 23)) / 23.78;
                    double born = Step(t - rank * 0.267, 0, 0.093);
                    if (born < 0.01) continue;
                    double phase = advance - 0.576 * rank;
                    bool last = i == WheelCount - 1;
                    if (last && phase > 0) phase *= 0.692 / (1.19 * 1.08 - 0.576 * rank);
                    if (phase >= 0.692) continue;
                    double fly = Step(phase, 0, 0.13);
                    double bend = Window(phase, -0.015, 0.032, 0.057, 0.135);
                    double curl = Step(phase, 0.337, 0.692);
                    Vec now = _history[_history.Count - 1].Position;
                    Vec target = pointer + (Follow(phase) - now) * (_screenW / _monW);
                    path.Angle = 1.38 + 1.69 * Step(target.X - _origin.X, _screenW * 0.54, _screenW * 0.95);
                    // Keep the original turn angle on the last approach.
                    if (last) target = pointer + (Land(phase) - now) * (_screenW / _monW);
                    path.Pointer = target;
                    Vec incoming = Dir(path.Angle);
                    // Bring the wide turn inside the display. The last sword still lands on the hot spot.
                    double pad = _size * 0.336;
                    Vec local = target - _origin;
                    path.Inset = new Vec(Math.Max(0, pad - Math.Abs(local.X)) - Math.Max(0, pad - Math.Abs(_screenW - local.X)),
                        Math.Max(0, pad - Math.Abs(local.Y)) - Math.Max(0, 0.38 * _size - Math.Abs(_screenH - local.Y)));
                    path.End = target + path.Inset + incoming * path.Radius;
                    path.In = path.End - incoming.Normal * (_size * 0.417);
                    double turn = Step(t - rank * 0.111, 0.48, 0.549);
                    Vec dir = (path.At(phase + 0.009) - path.At(phase - 0.009)).Unit();
                    double separation = (lane * (0.051 + (1 - turn) * 0.027 + fly * 0.010 * Math.Sin(19 * phase))
                        + 0.011 * (1 - 0.27 * fly) * Math.Sin(i * 5.7 + phase * 17) + turn * 0.012 * (Noise(i * 7) - 0.5)) * born * (1 - 0.21 * bend);
                    Vec p = path.At(phase) + dir.Normal * (separation * _size * (1 - curl));
                    double fan = (0.84 + 0.51 * rank) * (1 - turn) * born;
                    double twist = Math.Atan2(dir.Y, dir.X) + fan + 0.124 * Math.Sin(i * 2.6 + phase * 15) * turn;
                    Vec aim = Dir(twist);
                    // Foreshorten the blades as they bank into the first turn.
                    double depth = 1 + 0.35 * fly * Math.Sin(phase * 13 + lane * 0.7 - 0.9)
                        - (0.16 * turn + 0.16 * bend) * (1 - fly);
                    double shrink = 1 - (last ? 0.29 : 1) * curl;
                    double len = length * (0.79 + 0.41 * Noise(i + 99)) * depth * born * shrink;
                    if (len < 0.5) continue;
                    double scan = Window(t - rank * 0.27, 0.011, 0.072, 0.118, 0.243);
                    double bank = Math.Sin(phase * 15 + 0.87 * lane) * fly;
                    if (pass == 0)
                    {
                        double light = Step(curl, 0.25, 0.59);
                        if (last) len *= 1 - Step(phase, 0.44, 0.57);
                        if (light < 1)
                        {
                            Vec halo = aim.Normal * (len * (0.111 + 0.17 * scan));
                            for (int j = 0; j <= 12; j++)
                            {
                                double u = j / 12.0;
                                double intensity = Window(u, 0, 0.64, 0.84, 1);
                                Row(j == 0, p + aim * ((1.22 * u - 0.63) * len),
                                    halo * Window(u, -0.16, 0.51, 0.68, 1.08), 0.75 * intensity, 1 - light);
                            }
                        }
                        double spark = Window(t - rank * 0.111, 0.521, 0.549, 0.557, 0.608);
                        if (spark > 0)
                        {
                            Vec point = p + aim * (0.48 * len);
                            for (int k = 0; k < 2; k++)
                            {
                                Vec arm = (k == 0 ? aim.Normal : aim) * (_size * (k == 0 ? 0.061 : 0.032) * spark);
                                for (int j = -4; j <= 4; j++)
                                {
                                    double u = j / 4.0;
                                    Row(j == -4, point + arm * u, arm.Normal * (0.54 - 0.28 * Math.Abs(u)),
                                        0.958 - 0.86 * Math.Abs(u), spark);
                                }
                            }
                        }
                        if (advance <= 0) continue;
                        // Join the individual wakes into three smooth strands before the steel dissolves.
                        double span = length * (0.095 + 0.087 * light) * (1 - Step(curl, 0.77, 1));
                        double offset = Mix(separation, lane * 0.048, light);
                        for (int j = 0; j <= 16; j++)
                        {
                            double f = j / 16.0;
                            double u = phase + Math.Min(0.069, advance) * (0.23 - f);
                            Vec heading = (path.At(u + 0.004) - path.At(u - 0.004)).Unit();
                            Vec q = path.At(u) + heading.Normal * (offset * _size * (1 - Step(u, 0.337, 0.692)));
                            double taper = Window(f, -0.084, 0.222, 0.405, 1.116);
                            double pulse = Window(f, 0, 0.247, 0.285, 1);
                            // Feather below a pixel instead of dropping isolated samples.
                            double width = Math.Max(7 / _pixelScale, span * taper);
                            Row(j == 0, q, heading.Normal * width, 0.90 * Math.Sqrt(pulse), span * taper / width);
                        }
                        continue;
                    }
                    if (last && phase > 0.44)
                    {
                        double settle = Step(phase, 0.47, 0.688);
                        double angle = Math.Atan2(aim.Y, aim.X);
                        double heading = path.Angle + 2.23 + 5.2 * Unit((phase - 0.339) / 0.353);
                        angle += Tau * Math.Round((heading - angle) / Tau);
                        face = Dir(Mix(angle, Math.PI * 1.25, settle));
                        final = Mix(p + face * (0.5 * len * (1 - settle)), pointer, Step(phase, 0.637, 0.689));
                        finalSize = Mix(len / (0.90 * Math.Sqrt(2)), cursorSize, settle);
                        continue;
                    }
                    if (shrink < 0.4 || (curl > 0 && len < 0.4 * length)) continue;
                    Vec hilt = p - aim * len * 0.5;
                    AddFlatSword(_mesh, sheet, hilt.X, hilt.Y, aim.X, aim.Y, len, ViewOf(0.78 * bank), 1, len * 1.02);
                }
                _mesh.EndBatch();
            }
            if (t < 0.49)
            {
                double lead = Unit((t - 0.054) / 0.267);
                Vec p = path.At(-0.576 * lead);
                Glow(_art.Star, p, 0.18 * _size, Window(t, 0, 0.076, 0.329, 0.49), 1, CutAngle);
            }
            double power = Window(t, 0.83, 1.061, 1.358, 1.466);
            Glow(_art.Jade, pointer, 0.066 * _size, power);
            double dt = t - 1.70;
            if (dt >= 0)
            {
                face = Dir(-Math.PI * 0.75);
                final = pointer;
                finalSize = cursorSize;
            }
            if (finalSize <= 0) return;
            // All five normal.ani files put the hot spot at (8,8) on a 160px frame.
            Vec anchor = final - face * (0.45 * Math.Sqrt(2) * finalSize);
            FlatSprite(_mesh, _art.Cursor, anchor.X, anchor.Y, finalSize * 0.5,
                Math.Atan2(face.Y, face.X) + 0.75 * Math.PI, 1 - Step(dt, 0.067, 0.187));
            if (dt < 0) return;
            Vec glint = pointer - face * (0.98 * cursorSize * (1 - Step(dt, 0, 0.104)));
            Glow(_art.Star, glint, _size * 0.13, 1 - Step(dt, 0.106, 0.235), 1, -0.4);
            double ring = EaseOut(dt / 0.20);
            Ripple(pointer, _screenW * 0.061 * ring, 1, _screenW * 0.0052, 0.92 * (1 - Step(dt, 0.036, 0.20)));
        }
    }
}

using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FlyingSwordTrail
{
    public partial class ArrayAssets
    {
        internal sealed class HeavenArt
        {
            // Opaque plates and cutouts.
            public BitmapSource Lake, Relief, Blade, Cursor, Vortex, VortexFar, Vault, Shelf, Scud, Horizon,
                Tear, Wave, DawnSky, Fragments, Shreds, Gust, Seaway, Shore,
                Curtain, Ledge, Bowl, Whole, Chunks, HighBank, Edict, Sancai;
            // The original sword model up close: its blade from the point to the guard, folded into three columns.
            public string Theme;
            public BitmapSource BladeNear, BladeFar, Grip;
            public double BladeHalf, BladeScale, BladeRows, BladePad;
            public float[] Sections;        // Original Blender cross sections, sampled every 1/2048 of the sword length.
            // Light only: black is transparent.
            public BitmapSource Light, VortexGold, Rift, CrimsonWake, Thunder, Maw, Filigree, Spray, Impact, Pillar, Veil,
                Wake, Foam, Mist, Crown, Ripples, HorizonGold, Cascade;
            // Shadow beneath the luminous veins.
            public BitmapSource FiligreeCut;
            public BitmapSource[] Upload;
        }

        private readonly System.Collections.Generic.Dictionary<string, HeavenArt> _heaven =
            new System.Collections.Generic.Dictionary<string, HeavenArt>();

        internal HeavenArt Heaven(SwordTheme theme)
        {
            return Cached(_heaven, theme.Key, delegate
            {
                HeavenArt art = new HeavenArt
                {
                    Lake = Picture("skylake"), Relief = Picture("relief"),
                    Blade = Picture("giant_" + theme.Key),
                    Cursor = Load(Path.Combine("cursors", theme.Key, "cursor_160.png")),
                    Vault = Picture("vault"), Shelf = Picture("shelf"), Scud = Picture("scud"),
                    Vortex = Picture("vortex.jpg"), Horizon = Picture("horizon"),
                    Tear = Picture("tear"), Wave = Picture("wave"), DawnSky = Picture("ceiling"),
                    Fragments = Picture("fragments"), Shreds = Picture("shreds"),
                    Gust = Picture("gust"), Seaway = Picture("seaway.jpg"),
                    Shore = Picture("shore.jpg"), Curtain = Picture("curtain"), Ledge = Picture("ledge"),
                    Bowl = Picture("bowl.jpg"), Whole = Picture("whole.jpg"),
                    Chunks = Picture("chunks"), HighBank = Picture("cloudbank"), Edict = SealAtlas("edict"), Sancai = SealAtlas("sancai"),
                    Light = Cached(_tinted, "heaven-light", HeavenScene.MakeLight),
                    VortexGold = Burn("vortex_gold", 0), Filigree = Burn("filigree", .55),
                    Spray = Burn("spray", .5), Impact = Burn("impact", .15), Pillar = Burn("pillar", .3),
                    Rift = Burn("rift", .35), CrimsonWake = Burn("rift", .35, true),
                    Thunder = Burn("thunder", .35), Maw = Burn("maw", .9),
                    Veil = Burn("veil", .5), Wake = Burn("wake", .8), Crown = Burn("crown", .8), Ripples = Burn("ripples", .5),
                    Foam = Burn("wake", 0), Mist = Burn("spray", 0),
                    HorizonGold = Burn("horizon_gold", 0), Cascade = Burn("cascade", .5)
                };
                art.VortexFar = Shrink("vortex.jpg", 4);
                art.Theme = theme.Key;
                art.BladeNear = Picture("blade_" + theme.Key);
                art.BladeFar = Shrink("blade_" + theme.Key, 3);
                bool bamboo = theme.Key == "qingming";
                art.BladeHalf = bamboo ? .040 : .061;
                art.BladeScale = bamboo ? 10000 : 8000;
                art.Grip = bamboo ? Picture("grip_qingming") : art.Blade;
                art.BladePad = bamboo ? 128 : 32;
                art.BladeRows = art.BladeNear.PixelHeight - 2 * art.BladePad;
                byte[] shape = File.ReadAllBytes(Path.Combine(_baseDir, "effects", "blade_" + theme.Key + ".mesh"));
                art.Sections = new float[shape.Length / sizeof(float)];
                Buffer.BlockCopy(shape, 0, art.Sections, 0, shape.Length);
                art.FiligreeCut = Cut("filigree");
                art.Upload = new[]
                {
                    art.Gust, art.Lake, art.Seaway, art.Light, art.Relief, art.Blade, art.Tear, art.Wake, art.Foam, art.Mist, art.Shore, art.Spray,
                    art.Impact, art.Veil, art.Crown, art.Ripples, art.Curtain, art.Ledge, art.HorizonGold,
                    art.Shreds, art.Cursor, art.Vortex, art.VortexFar, art.Vault, art.Shelf, art.Scud, art.VortexGold, art.Horizon, art.BladeNear,
                    art.BladeFar, art.Grip, art.Maw, art.Edict, art.Sancai, art.Rift, art.CrimsonWake, art.Thunder, art.Filigree, art.FiligreeCut, art.Pillar,
                    art.Wave, art.DawnSky, art.Fragments,
                    art.Bowl, art.Chunks, art.Whole, art.HighBank, art.Cascade
                };
                return art;
            });
        }

        // Separate the shared gold rim and seals once at warm-up. The moving layers still use two textures.
        private BitmapSource SealAtlas(string name)
        {
            return Cached(_tinted, name, delegate
            {
                BitmapSource image = Load(EffectPath(name));
                if (image == null) return null;
                const int width = 4096, stride = width * 4;
                int h = image.PixelHeight;
                byte[] px = new byte[stride * h];
                new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0).CopyPixels(px, stride, 0);
                if (name == "edict")
                {
                    // Row 9 belongs to the dragon too. Give the eight gates a copy in unused row 7.
                    Buffer.BlockCopy(px, 9 * 160 * stride, px, 7 * 160 * stride, 160 * stride);
                    SealInk(px, 0, 4 * 160, width, 4 * 160, false);
                    SealInk(px, 548, 1776, width - 548, 512, false);
                }
                else
                {
                    // Copy both cool rims before tinting the original rim for the human seal.
                    for (int y = 0; y < 2048; y++)
                        Buffer.BlockCopy(px, (y % 1024) * stride + 2048 * 4, px, y * stride + 3072 * 4, 1024 * 4);
                    SealInk(px, 3072, 0, 1024, 1024, true);
                    SealInk(px, 3072, 1024, 1024, 1024, false);
                    SealInk(px, 2048, 1024, 512, 512, true);
                    SealInk(px, 2560, 1024, 512, 1024, false);
                    CrimsonInk(px, 0, 1024);
                    CrimsonInk(px, 1536, 512);
                }
                BitmapSource result = BitmapSource.Create(width, h, 96, 96, PixelFormats.Bgra32, null, px, stride);
                result.Freeze();
                return result;
            });
        }

        // The blue channel isolates the pale cores of the gold strokes. Keep those brighter than their halos.
        private static void SealInk(byte[] px, int x, int y, int w, int h, bool cyan)
        {
            for (int row = y; row < y + h; row++)
            for (int i = (row * 4096 + x) * 4, end = i + w * 4; i < end; i += 4)
            {
                int b = px[i], g = px[i + 1], r = px[i + 2];
                px[i] = (byte)r;
                px[i + 1] = (byte)(cyan ? (3 * r + g) / 4 : (6 * g + 9 * b) / 16);
                px[i + 2] = (byte)(cyan ? (g + 6 * b) / 8 : (4 * r + g + 3 * b) / 8);
            }
        }

        // The human seal occupies the top rim and lower left glyph of the small seal column.
        // Keep the inner highlights pale so the fine strokes survive against the red halo.
        private static void CrimsonInk(byte[] px, int y, int size)
        {
            // Bilinear filtering on the next tile samples one pixel across the seam.
            for (int row = y + 1; row < y + size - 1; row++)
            for (int i = (row * 4096 + 2049) * 4, end = i + (size - 2) * 4; i < end; i += 4)
            {
                int b = px[i], g = px[i + 1], r = px[i + 2];
                int hot = Math.Max(0, b - 116);
                px[i] = (byte)Math.Min(255, (b + g) / 8 + hot * 5 / 4);
                px[i + 1] = (byte)Math.Min(255, g / 4 + hot * 3 / 2);
                px[i + 2] = (byte)Math.Min(255, r * 9 / 8);
            }
        }

        private delegate void Recolor(byte[] pixels, int i);

        // Every derived picture is premultiplied, so light can keep its colour at zero alpha.
        private BitmapSource Derive(string id, string file, Recolor change)
        {
            return Cached(_tinted, id, delegate
            {
                BitmapSource image = Load(Path.Combine("effects", file + ".jpg"));
                if (image == null) return null;
                int w = image.PixelWidth, h = image.PixelHeight;
                byte[] px = new byte[w * h * 4];
                new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0);
                for (int i = 0; i < px.Length; i += 4) change(px, i);
                BitmapSource result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
                result.Freeze();
                return result;
            });
        }

        // A picture on black becomes light. cover is how much of the background a full highlight hides.
        private BitmapSource Burn(string name, double cover, bool crimson = false)
        {
            return Derive(name + (crimson ? "-crimson" : cover == 0 ? "-add" : "-burn"), name, delegate(byte[] px, int i)
            {
                // JPEG noise in the black would add up to a visible box.
                int b = Math.Max(0, px[i] - 5), g = Math.Max(0, px[i + 1] - 5), r = Math.Max(0, px[i + 2] - 5);
                px[i] = (byte)(crimson ? b / 5 : b);
                px[i + 1] = (byte)(crimson ? (g + b) / 6 : g);
                px[i + 2] = (byte)(crimson ? (3 * r + b) / 4 : r);
                px[i + 3] = (byte)(Math.Max(r, Math.Max(g, b)) * cover);
            });
        }

        private BitmapSource Cut(string name)
        {
            return Derive(name + "-cut", name, delegate(byte[] px, int i)
            {
                int light = Math.Max(px[i + 2], px[i + 1]);
                px[i] = px[i + 1] = px[i + 2] = 0;
                px[i + 3] = (byte)Math.Min(255, Math.Max(0, light - 24) * 2);
            });
        }

        // WPF has no mipmaps. The distant sky and a distant blade use an averaged copy, otherwise they glitter.
        private BitmapSource Shrink(string id, int k)
        {
            return Cached(_tinted, id + "/" + k, delegate
            {
                BitmapSource image = Picture(id);
                if (image == null) return null;
                int w = image.PixelWidth, h = image.PixelHeight, sw = w / k, sh = h / k;
                byte[] px = new byte[w * h * 4], small = new byte[sw * sh * 4];
                new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0);
                for (int i = 0; i < px.Length; i += 4)
                    for (int c = 0; c < 3; c++) px[i + c] = (byte)(px[i + c] * px[i + 3] / 255);
                for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                for (int c = 0; c < 4; c++)
                {
                    int sum = 0;
                    for (int j = 0; j < k; j++)
                        for (int i = 0; i < k; i++) sum += px[((y * k + j) * w + x * k + i) * 4 + c];
                    small[(y * sw + x) * 4 + c] = (byte)(sum / (k * k));
                }
                BitmapSource result = BitmapSource.Create(sw, sh, 96, 96, PixelFormats.Pbgra32, null, small, sw * 4);
                result.Freeze();
                return result;
            });
        }
    }
}

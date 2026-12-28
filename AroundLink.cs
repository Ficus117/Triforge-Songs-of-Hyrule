using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The songs at work, seen on Link: red sparks winding up around him (Healing), yellow images of him left behind as he moves
/// (Swiftfoot), a blue outline and a shimmer (Fortitude). Drawn in the game's picture, pixel by pixel, from Link as the game
/// drew him: any look of his will do.
/// </summary>
internal sealed class AroundLink(SongEffects effects)
{
    private const int MenuOrText = 0x0e;    // the game's module of the item menu, the map and the text box
    private const float Blinks = 0.12f;     // of a song's time: it is about to end

    private int _clock;

    /// <summary>A frame of the game later: what is drawn lasts one.</summary>
    public void Draw()
    {
        bool healing = false;
        float swift = 0, fortitude = 0;
        foreach (var (song, left) in effects.Running)
        {
            healing |= song == Songs.Healing;
            if (song == Songs.Swiftfoot) swift = left;
            if (song == Songs.Fortitude) fortitude = left;
        }
        if (swift == 0) _trail.Clear();
        if (!healing && swift == 0 && fortitude == 0) return;
        bool playing = Game.World.IsPlaying;
        if (!playing && Game.Memory.main_module_index != MenuOrText)
        {
            _trail.Clear();
            return;
        }
        if (playing) _clock++;
        int priority = Game.Memory.oam_priority_value >> 12 & 3;    // as the game draws him: under a bridge too
        var picture = swift != 0 || fortitude != 0 ? Game.Link.Picture() : null;
        if (swift != 0) DrawTrail(picture, priority, playing);
        if (fortitude != 0 && picture != null && (fortitude >= Blinks || (_clock & 8) == 0)) DrawGuard(picture, priority);
        if (healing) DrawSparks(priority);
    }

    public void Forget() => _trail.Clear();

    // ---- Swiftfoot

    private const int Images = 3, Apart = 4, TooFar = 24;    // how many he leaves, the frames between them; further than that he was put elsewhere

    private readonly List<(ActorPicture Picture, int X, int Y, int Born)> _trail = new();    // the oldest first

    private void DrawTrail(ActorPicture picture, int priority, bool playing)
    {
        int x = Game.Link.X, y = Game.Link.Y - Game.Link.Z;
        if (_trail.Count != 0 && (Math.Abs(x - _trail[^1].X) > TooFar || Math.Abs(y - _trail[^1].Y) > TooFar)) _trail.Clear();
        foreach (var (left, atX, atY, born) in _trail)
        {
            int age = (_clock - born) / Apart;
            if (age >= Images || (atX == x && atY == y)) continue;
            Game.Graphics.DrawWorld(Faded(left.Image, age), 0, atX + left.OffsetX, atY + left.OffsetY, priority);
        }
        if (!playing) return;
        _trail.RemoveAll(t => _clock - t.Born >= Images * Apart);
        if (picture == null || _clock % Apart != 0) return;
        _trail.Add((picture with { OffsetY = picture.OffsetY + Game.Link.Z }, x, y, _clock));
    }

    // In yellows, and the older the more holes: the game's picture knows no half transparent pixel.
    private static ModImage Faded(ModImage image, int age)
    {
        var pixels = image.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % image.Width, y = i / image.Width;
            bool hole = age switch { 0 => false, 1 => (x & 1) == 0 && (y & 1) == 0, _ => ((x + y) & 1) == 0 };
            if (pixels[i] >> 24 < 128 || hole) { pixels[i] = 0; continue; }
            int light = Light(pixels[i]);
            pixels[i] = Recolor.Rgb(152 + light * 160 / 255, 92 + light * 240 / 255, light * 160 / 255);
        }
        return new ModImage(image.Width, image.Height, pixels);
    }

    // ---- Fortitude

    private const int ShimmerEvery = 84, ShimmerWidth = 6;
    private static readonly uint[] s_blues = { Recolor.Rgb(40, 88, 216), Recolor.Rgb(64, 128, 240), Recolor.Rgb(112, 176, 255), Recolor.Rgb(64, 128, 240) };

    private void DrawGuard(ActorPicture picture, int priority)
    {
        const int edge = 1;
        var from = picture.Image;
        int w = from.Width, h = from.Height, wide = w + 2 * edge, high = h + 2 * edge;
        var link = from.GetPixels();
        bool Is(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && link[y * w + x] >> 24 >= 128;

        // the outline, a pixel wide all around him
        uint blue = s_blues[_clock / 10 % s_blues.Length];
        var outline = new uint[wide * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int lx = x - edge, ly = y - edge;
                if (!Is(lx, ly) && (Is(lx - 1, ly) || Is(lx + 1, ly) || Is(lx, ly - 1) || Is(lx, ly + 1))) outline[y * wide + x] = blue;
            }
        int left = Game.Link.X + picture.OffsetX, top = Game.Link.Y + picture.OffsetY;
        Game.Graphics.DrawWorld(new ModImage(wide, high, outline), 0, left - edge, top - edge, priority);

        // the shimmer, a slanted band of light that passes over him
        int band = _clock % ShimmerEvery * 2 - ShimmerWidth;
        if (band > w + h) return;
        var shimmer = new uint[w * h];
        for (int i = 0; i < link.Length; i++)
        {
            int at = i % w + (h - 1 - i / w) - band;
            if (at is < 0 or >= ShimmerWidth || link[i] >> 24 < 128) continue;
            int much = at is 0 or ShimmerWidth - 1 ? 35 : 65;    // in 100
            shimmer[i] = Recolor.Rgb(Mix(Recolor.Red(link[i]), 176, much), Mix(Recolor.Green(link[i]), 224, much), Mix(Recolor.Blue(link[i]), 255, much));
        }
        Game.Graphics.DrawWorldInFront(new ModImage(w, h, shimmer), 0, left, top, priority);
    }

    // ---- Healing

    private const int Sparks = 12, Rise = 60;    // the frames a spark takes from his feet to above his head
    private const int Feet = 23, Height = 34, RadiusX = 12, RadiusY = 4;

    private static readonly ModImage s_spark = SparkPicture();    // three sizes, from big to small

    private void DrawSparks(int priority)
    {
        for (int i = 0; i < Sparks; i++)
        {
            double up = (_clock + i * Rise / (double)Sparks) % Rise / Rise;
            double angle = (up * 1.5 + (i & 1) * 0.5) * 2 * Math.PI;    // two strands, one turn and a half each
            int size = up < 0.7 ? 0 : up < 0.9 ? 1 : 2;
            int x = Game.Link.X + 8 + (int)Math.Round(Math.Cos(angle) * RadiusX) - 2;
            int y = Game.Link.Y - Game.Link.Z + Feet + (int)Math.Round(Math.Sin(angle) * RadiusY - up * Height) - 2;
            if (Math.Sin(angle) >= 0) Game.Graphics.DrawWorldInFront(s_spark, size, x, y, priority);
            else Game.Graphics.DrawWorld(s_spark, size, x, y, priority);
        }
    }

    private static ModImage SparkPicture()
    {
        string[] rows =
        {
            "..r.. ..... .....",
            ".rpr. ..r.. .....",
            "rpwpr .rpr. ..p..",
            ".rpr. ..r.. .....",
            "..r.. ..... .....",
        };
        const int size = 5, count = 3;
        var pixels = new uint[size * count * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size * count; x++)
                pixels[y * size * count + x] = rows[y][x + x / size] switch
                {
                    'r' => Recolor.Rgb(216, 24, 40), 'p' => Recolor.Rgb(255, 88, 88), 'w' => Recolor.Rgb(255, 216, 208), _ => 0,
                };
        return new ModImage(size * count, size, pixels, size, size);
    }

    private static int Light(uint c) => (Recolor.Red(c) * 3 + Recolor.Green(c) * 6 + Recolor.Blue(c)) / 10;

    private static int Mix(int from, int to, int much) => from + (to - from) * much / 100;
}

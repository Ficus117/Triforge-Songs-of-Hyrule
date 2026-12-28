using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SongsOfHyrule;

/// <summary>What the flute screen and the songbook both draw.</summary>
internal static class Drawing
{
    /// <summary>
    /// A note's button: an arrow for a direction; for the others the controller's own button that plays it, as that controller
    /// shows it, or the console's letter in its color (a keyboard's keys are written under the notes of the flute).
    /// </summary>
    public static void Button(UiPainter p, Buttons button, Vector2 center, float radius, float bright = 1, float? scale = null)
    {
        float s = scale ?? p.S, zoom = s / p.S;    // (the letter grows with its button)
        string letter = Keys.OnButton(button);
        bool face = letter is "A" or "B" or "X" or "Y", shape = face && Keys.ByController && Keys.IsPlayStation;
        var color = shape ? new Color(46, 42, 50) : face && Keys.ByController && Keys.IsNintendo ? new Color(64, 62, 70)
            : Keys.ByController ? letter switch
            {
                "A" => new Color(80, 166, 58), "B" => new Color(214, 62, 52),
                "X" => new Color(52, 112, 214), "Y" => new Color(222, 172, 24), _ => new Color(112, 104, 128),
            }
            : button switch
            {
                Buttons.A => new Color(208, 48, 48), Buttons.B => new Color(222, 172, 24),
                Buttons.X => new Color(56, 100, 208), Buttons.Y => new Color(56, 152, 64), _ => new Color(112, 104, 128),
            };
        p.Circle(center, radius, new Color(16, 12, 8));
        p.Circle(center, radius * 0.88f, Color.Lerp(new Color(16, 12, 8), color, bright));
        var ink = Color.White * (0.35f + 0.65f * bright);
        var (dx, dy) = button switch { Buttons.Left => (-1, 0), Buttons.Right => (1, 0), Buttons.Up => (0, -1), Buttons.Down => (0, 1), _ => (0, 0) };
        if (dx == 0 && dy == 0)
        {
            if (shape) { Shape(p, letter, center, radius * 0.44f, bright); return; }
            var size = radius >= 13 * s ? UiTextSize.Normal : UiTextSize.Small;
            var m = p.Measure(letter, size);
            zoom = Math.Min(zoom, 1.3f * radius / m.X);    // ("LT", "L3": within the button)
            m *= zoom;
            p.Text(letter, center.X - m.X / 2, center.Y - m.Y / 2, ink, size, zoom);
            return;
        }
        int length = Math.Max(4, (int)(radius * 0.95f));
        for (int i = 0; i < length; i++)    // from the tip to the base
        {
            int half = (int)(i * 0.62f), at = length / 2 - i;
            p.Fill(dx != 0
                ? new Rectangle((int)(center.X + dx * at), (int)center.Y - half, 1, 2 * half + 1)
                : new Rectangle((int)center.X - half, (int)(center.Y + dy * at), 2 * half + 1, 1), ink);
        }
    }

    // A PlayStation button's shape, by the letter at its place: cross, circle, square, triangle.
    private static void Shape(UiPainter p, string letter, Vector2 c, float h, float bright)
    {
        float t = Math.Max(1.5f, h * 0.32f);
        var ink = (letter switch { "A" => new Color(124, 178, 232), "B" => new Color(255, 104, 104), "X" => new Color(220, 146, 210), _ => new Color(70, 222, 164) }) * (0.35f + 0.65f * bright);
        void Lines(params (float X, float Y)[] points)
        {
            for (int i = 1; i < points.Length; i++)
                p.Line(c + new Vector2(points[i - 1].X, points[i - 1].Y) * h, c + new Vector2(points[i].X, points[i].Y) * h, t, ink);
        }
        switch (letter)
        {
            case "A": Lines((-1, -1), (1, 1)); Lines((-1, 1), (1, -1)); break;
            case "X": Lines((-0.9f, -0.9f), (0.9f, -0.9f), (0.9f, 0.9f), (-0.9f, 0.9f), (-0.9f, -0.9f)); break;
            case "Y": Lines((0, -1), (1, 0.75f), (-1, 0.75f), (0, -1)); break;
            default:
                p.Circle(c, h + t / 2, ink);
                p.Circle(c, h - t / 2, new Color(46, 42, 50));
                break;
        }
    }

    /// <summary>The same for a note as it is played, with L or R (or the player's own button) at its corner where that is held to lower or raise it.</summary>
    public static void Button(UiPainter p, Played note, Vector2 center, float radius, float bright = 1, float? scale = null)
    {
        Button(p, note.Note.Button, center, radius, bright, scale);
        if (note.Bend == 0) return;
        float small = radius * 0.62f;
        var corner = center + new Vector2(radius * 0.8f, -radius * 0.8f);
        string letter = Pitch.Mark(note.Bend < 0 ? Buttons.L : Buttons.R);
        float zoom = small * 1.7f / p.LineHeight(UiTextSize.Small);
        var m = p.Measure(letter, UiTextSize.Small) * zoom;
        float half = letter.Length > 1 ? Math.Max(0, m.X / 2 - small * 0.55f) : 0;    // a longer disc for two letters
        Disc(small, new Color(16, 12, 8));
        Disc(small * 0.86f, Color.Lerp(new Color(16, 12, 8), new Color(214, 206, 190), bright));
        p.Text(letter, corner.X - m.X / 2, corner.Y - m.Y / 2, new Color(30, 22, 14), UiTextSize.Small, zoom);

        void Disc(float r, Color color)
        {
            p.Circle(corner - new Vector2(half, 0), r, color);
            if (half == 0) return;
            p.Circle(corner + new Vector2(half, 0), r, color);
            p.Fill(new Rectangle((int)(corner.X - half), (int)MathF.Round(corner.Y - r), (int)MathF.Ceiling(2 * half), (int)MathF.Round(2 * r)), color);
        }
    }

    /// <summary>The known songs, a line for each: its name (and its effect where there is room), its notes, its cost.</summary>
    public static void Songbook(UiPainter p, Rectangle area, float? scale = null)
    {
        float s = scale ?? p.S, zoom = s / p.S;
        float row = area.Height / (float)Songs.Count, y = area.Y, small = p.LineHeight(UiTextSize.Small) * zoom, normal = p.LineHeight(UiTextSize.Normal) * zoom;
        float radius = Math.Min(row * 0.3f, area.Width * 0.024f), step = radius * 2.3f, notes = area.X + area.Width * 0.47f;
        foreach (var song in Songs.All.Where(one => one.IsKnown))
        {
            float middle = y + row / 2;
            bool both = row >= normal + small;    // room for the effect under the name
            p.Text(p.Ellipsis(song.Name, (notes - area.X - 2 * radius) / zoom, UiTextSize.Normal), area.X, middle - (both ? normal + small : normal) / 2, UiTheme.Gold, UiTextSize.Normal, zoom);
            if (both) p.Text(p.Ellipsis(song.Effect, (notes - area.X - 2 * radius) / zoom, UiTextSize.Small), area.X, middle - (normal + small) / 2 + normal, UiTheme.Text, UiTextSize.Small, zoom);
            for (int i = 0; i < song.Notes.Length; i++)
                Button(p, song.Notes[i], new Vector2(notes + radius + i * step, middle), radius, scale: s);
            p.Text(song.Cost, area.Right - p.Measure(song.Cost, UiTextSize.Small).X * zoom, middle - small / 2, UiTheme.Teal, UiTextSize.Small, zoom);
            y += row;
            p.Fill(new Rectangle(area.X, (int)y, area.Width, Math.Max(1, (int)s)), UiTheme.PanelLine);
        }
    }
}

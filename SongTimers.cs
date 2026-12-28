using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SongsOfHyrule;

/// <summary>The time left of the songs at work: a small bar each under the item box, the player free to move them (Move the HUD).</summary>
internal static class SongTimers
{
    private const int MenuOrText = 0x0e;    // the game's module of the item menu, the map and the text box
    private const float Blinks = 0.12f;    // of its time: it is about to end

    public static void Draw(UiPainter p, SongEffects effects)
    {
        if (Game.Memory.main_module_index == MenuOrText) return;
        var box = Game.Ui.Hud.PlaceOf(HudPart.ItemBox);
        float y = box.Y + box.Height + 6, unit = p.GameScale;
        foreach (var (song, left) in effects.Running)
        {
            if (left < Blinks && (int)(p.Time * 5) % 2 == 0) { y += 8; continue; }
            var color = song == Songs.Healing ? new Color(224, 64, 80) : song == Songs.Fortitude ? new Color(72, 128, 232) : new Color(240, 192, 48);
            var at = p.GamePoint(box.X, y);
            float width = (box.Width - 9) * unit;
            p.Fill(new Rectangle((int)(at.X + 8.4f * unit), (int)(at.Y + 0.8f * unit), (int)(width + 1.2f * unit), (int)(4.4f * unit)), new Color(16, 12, 8));
            p.Fill(new Rectangle((int)(at.X + 9 * unit), (int)(at.Y + 1.4f * unit), Math.Max(1, (int)(width * left)), (int)(3.2f * unit)), color);
            Note(p, at, unit, new Color(16, 12, 8), 0.6f);
            Note(p, at, unit, color, 0);
            y += 8;
        }
    }

    // A quaver, six of the game's pixels high.
    private static void Note(UiPainter p, Vector2 at, float unit, Color color, float edge)
    {
        p.Circle(at + new Vector2(2, 5) * unit, (1.6f + edge) * unit, color);
        void Part(float x, float y, float w, float h) =>
            p.Fill(new Rectangle((int)(at.X + (x - edge) * unit), (int)(at.Y + (y - edge) * unit), (int)((w + 2 * edge) * unit), (int)((h + 2 * edge) * unit)), color);
        Part(2.8f, -0.4f, 0.9f, 5.4f);
        Part(3.6f, -0.4f, 2, 1.4f);
    }
}
